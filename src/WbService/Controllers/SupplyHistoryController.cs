using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WbService.Infrastructure.Data;
using WbService.Infrastructure.Services;

namespace WbService.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SupplyHistoryController(AppDbContext db) : Controller
{
    public IActionResult Index() => View();

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var rows = await db.WbSupplies.AsNoTracking().Select(supply => supply.Header).ToListAsync(ct);
        return Json(rows.Select(header => JsonSerializer.Deserialize<WbSnapshotApi.Supply>(header, WbSnapshotApi.JsonOptions)!)
            .OrderByDescending(supply => supply.FactDate ?? supply.SupplyDate ?? supply.CreateDate));
    }

    [HttpGet]
    public async Task<IActionResult> Goods(long id, bool preorder, CancellationToken ct)
    {
        if (id <= 0) return BadRequest();
        var goods = await db.WbSupplies.AsNoTracking()
            .Where(supply => supply.WbId == id && supply.IsPreorder == preorder)
            .Select(supply => supply.Goods).SingleOrDefaultAsync(ct);
        return goods is null ? NotFound() : Content(goods, "application/json");
    }

    [HttpGet]
    public async Task<IActionResult> Sales(CancellationToken ct)
    {
        var rows = await db.Sales.AsNoTracking().Where(s => s.IncomeId > 0)
            .Select(s => new { s.IncomeId, s.NmId, s.Barcode, s.FinishedPrice, s.ForPay, SaleId = s.SaleId.ToUpper() })
            .GroupBy(s => new { SupplyId = s.IncomeId, s.NmId, Barcode = (s.Barcode ?? "").Trim() })
            .Select(group => new
            {
                group.Key.SupplyId,
                group.Key.NmId,
                group.Key.Barcode,
                Sold = group.Count(s => s.FinishedPrice >= 0 && s.ForPay >= 0 && !s.SaleId.StartsWith("R")),
                Returned = group.Count(s => s.FinishedPrice < 0 || s.ForPay < 0 || s.SaleId.StartsWith("R")),
                ForPay = group.Sum(s => s.ForPay)
            }).ToListAsync(ct);
        return Json(rows);
    }
}
