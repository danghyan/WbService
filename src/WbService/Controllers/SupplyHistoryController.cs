using System.Net;
using System.Text.Json;
using Fwb.Core.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using WbService.Application.Services;
using WbService.Infrastructure.Data;
using WbService.Infrastructure.Services;

namespace WbService.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SupplyHistoryController(
    WbSupplyHistoryApi api, AppDbContext db, IConfiguration configuration, IMemoryCache cache) : Controller
{
    private static readonly SemaphoreSlim SuppliesGate = new(1);
    private static readonly SemaphoreSlim StatisticsGate = new(1);

    public IActionResult Index() => View();

    [HttpGet]
    public Task<IActionResult> List(CancellationToken cancellationToken) => ReadAsync(async () =>
        Json(await api.GetSuppliesAsync(SupplyToken(), cancellationToken)));

    [HttpGet]
    public Task<IActionResult> Goods(long id, bool preorder, CancellationToken cancellationToken) => ReadAsync(async () =>
    {
        if (id <= 0) return BadRequest();
        return Json(await api.GetGoodsAsync(id, preorder, SupplyToken(), cancellationToken));
    });

    [HttpGet]
    public async Task<IActionResult> Sales(CancellationToken cancellationToken)
    {
        var token = Token("WbStatisticsToken");
        Dictionary<string, long> links;
        await StatisticsGate.WaitAsync(cancellationToken);
        try
        {
            links = (await cache.GetOrCreateAsync("SupplyHistory.SaleLinks", async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
                return await api.GetSaleLinksAsync(token, cancellationToken);
            }))!;
        }
        catch (Exception exception) when (IsWbFailure(exception, cancellationToken))
        {
            return WbError(exception, "Статистика");
        }
        finally
        {
            StatisticsGate.Release();
        }

        var totals = new Dictionary<(long SupplyId, long NmId, string Barcode), (int Sold, int Returned, decimal ForPay)>();
        foreach (var ids in links.Keys.Chunk(4000))
        {
            var sales = await db.Sales.AsNoTracking().Where(sale => ids.Contains(sale.SaleId))
                .Select(sale => new Sale
                {
                    SaleId = sale.SaleId,
                    Barcode = sale.Barcode,
                    NmId = sale.NmId,
                    FinishedPrice = sale.FinishedPrice,
                    ForPay = sale.ForPay
                }).ToListAsync(cancellationToken);

            foreach (var sale in sales)
            {
                var key = (links[sale.SaleId], sale.NmId, sale.Barcode?.Trim() ?? "");
                var current = totals.GetValueOrDefault(key);
                var isReturn = SaleAmounts.IsReturn(sale);
                totals[key] = (current.Sold + (isReturn ? 0 : 1), current.Returned + (isReturn ? 1 : 0),
                    current.ForPay + sale.ForPay);
            }
        }

        return Json(totals.Select(row => new
        {
            row.Key.SupplyId, row.Key.NmId, row.Key.Barcode, row.Value.Sold, row.Value.Returned, row.Value.ForPay
        }));
    }

    private string SupplyToken() => Token("WbSuppliesToken");

    private string Token(string name) =>
        (configuration[name] ?? configuration["WbToken"] ?? "").Trim();

    private async Task<IActionResult> ReadAsync(Func<Task<IActionResult>> read)
    {
        var cancellationToken = HttpContext.RequestAborted;
        await SuppliesGate.WaitAsync(cancellationToken);
        try
        {
            return await read();
        }
        catch (Exception exception) when (IsWbFailure(exception, cancellationToken))
        {
            return WbError(exception, "Поставки");
        }
        finally
        {
            SuppliesGate.Release();
        }
    }

    private static bool IsWbFailure(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException or JsonException || exception is OperationCanceledException && !cancellationToken.IsCancellationRequested;

    private IActionResult WbError(Exception exception, string category)
    {
        if (exception is WbRateLimitException rateLimit)
        {
            Response.Headers.RetryAfter = rateLimit.RetryAfterSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return StatusCode(429, new { message = "Достигнут лимит запросов WB." });
        }

        var status = (exception as HttpRequestException)?.StatusCode;
        var message = status switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => $"WB отклонил запрос. Проверьте токен категории «{category}».",
            HttpStatusCode.PaymentRequired => $"WB требует оплату доступа к категории «{category}».",
            _ => $"Не удалось получить данные WB категории «{category}»."
        };
        return StatusCode(502, new { message });
    }
}
