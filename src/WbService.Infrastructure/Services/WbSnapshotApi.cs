using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fwb.Core.Entities;
using WbService.Infrastructure.Data;

namespace WbService.Infrastructure.Services;

public sealed class WbSnapshotApi(HttpClient http)
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public const int SalesPageLimit = 80_000;
    private const string SuppliesHost = "https://supplies-api.wildberries.ru/";
    private const string StatisticsHost = "https://statistics-api.wildberries.ru/";
    private const int SupplyPageSize = 1000;
    private const int StockPageSize = 250_000;
    private static readonly TimeSpan MoscowOffset = TimeSpan.FromHours(3);

    public async Task<List<WbStock>> GetStocksAsync(string token, CancellationToken ct)
    {
        var stocks = new List<WbStock>();
        while (true)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post,
                "https://seller-analytics-api.wildberries.ru/api/analytics/v1/stocks-report/wb-warehouses")
            {
                Content = JsonContent.Create(new { nmIds = Array.Empty<long>(), limit = StockPageSize, offset = stocks.Count })
            };
            var json = await ReadAsync(request, token, ct, allowNoContent: true);
            if (json is null) return stocks;

            var page = json.Value.GetProperty("data").GetProperty("items").EnumerateArray().ToArray();
            stocks.AddRange(page.Select(item =>
            {
                var stock = item.Deserialize<WbStock>(JsonOptions)!;
                stock.Payload = item.GetRawText();
                return stock;
            }));
            if (page.Length < StockPageSize) return stocks;
            await Task.Delay(TimeSpan.FromSeconds(21), ct);
        }
    }

    public Task<List<JsonElement>> GetSuppliesAsync(string token, TimeSpan interval, CancellationToken ct) =>
        GetSupplyPagesAsync(offset => new HttpRequestMessage(HttpMethod.Post,
            $"{SuppliesHost}api/v1/supplies?limit={SupplyPageSize}&offset={offset}")
        {
            Content = JsonContent.Create(new { })
        }, token, interval, ct);

    public Task<List<JsonElement>> GetGoodsAsync(long id, bool preorder, string token, TimeSpan interval, CancellationToken ct) =>
        GetSupplyPagesAsync(offset => new HttpRequestMessage(HttpMethod.Get,
            $"{SupplyUrl(id, preorder, "/goods")}&limit={SupplyPageSize}&offset={offset}"), token, interval, ct);

    public async Task<JsonElement> GetSupplyDetailsAsync(long id, bool preorder, string token, CancellationToken ct)
    {
        var response = await ReadSupplyAsync(() => new HttpRequestMessage(HttpMethod.Get, SupplyUrl(id, preorder, "")), token, ct);
        if (response.ValueKind != JsonValueKind.Object)
            throw new JsonException("Invalid WB supply details.");
        return response;
    }

    public async Task<JsonElement> GetPackagesAsync(long id, string token, CancellationToken ct)
    {
        var response = await ReadSupplyAsync(
            () => new HttpRequestMessage(HttpMethod.Get, $"{SuppliesHost}api/v1/supplies/{id}/package"), token, ct);
        if (response.ValueKind != JsonValueKind.Array)
            throw new JsonException("Invalid WB supply packages.");
        return response;
    }

    public async Task<List<SalePageRow>> GetSalesPageAsync(string token, string cursor, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"{StatisticsHost}api/v1/supplier/sales?flag=0&dateFrom={Uri.EscapeDataString(cursor)}");
        var response = (await ReadAsync(request, token, ct))!.Value;
        return response.EnumerateArray().Select(row =>
        {
            var sale = row.Deserialize<Sale>(JsonOptions)!;
            var date = row.GetProperty("date").GetString()!;
            var changed = row.GetProperty("lastChangeDate").GetString()!;
            sale.Date = MoscowWallClock(ParseStatisticsDate(date));
            var changedAt = ParseStatisticsDate(changed);
            sale.LastChangeDate = MoscowWallClock(changedAt);
            if (string.IsNullOrWhiteSpace(sale.SaleId)) throw new JsonException("Missing WB saleID.");
            return new SalePageRow(sale, changed, changedAt);
        }).ToList();
    }

    public static DateTimeOffset ParseStatisticsDate(string value)
    {
        if (DateTime.TryParseExact(value, ["yyyy-MM-dd", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF"],
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
            return new DateTimeOffset(local, MoscowOffset);
        return DateTimeOffset.Parse(value, CultureInfo.InvariantCulture);
    }

    private static DateTime MoscowWallClock(DateTimeOffset value) =>
        DateTime.SpecifyKind(value.ToOffset(MoscowOffset).DateTime, DateTimeKind.Utc);

    private static string SupplyUrl(long id, bool preorder, string suffix) =>
        $"{SuppliesHost}api/v1/supplies/{id}{suffix}?isPreorderID={(preorder ? "true" : "false")}";

    private async Task<List<JsonElement>> GetSupplyPagesAsync(Func<int, HttpRequestMessage> makeRequest,
        string token, TimeSpan interval, CancellationToken ct)
    {
        var rows = new List<JsonElement>();
        while (true)
        {
            var response = await ReadSupplyAsync(() => makeRequest(rows.Count), token, ct);
            rows.AddRange(response.EnumerateArray());
            if (response.GetArrayLength() < SupplyPageSize) return rows;
            await Task.Delay(interval, ct);
        }
    }

    private async Task<JsonElement> ReadSupplyAsync(Func<HttpRequestMessage> makeRequest, string token, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            using var request = makeRequest();
            try
            {
                return (await ReadAsync(request, token, ct))!.Value;
            }
            catch (WbRateLimitException exception) when (attempt < 2)
            {
                await Task.Delay(TimeSpan.FromSeconds(exception.RetryAfterSeconds + 1L), ct);
            }
        }
    }

    private async Task<JsonElement?> ReadAsync(HttpRequestMessage request, string token, CancellationToken ct,
        bool allowNoContent = false)
    {
        request.Headers.TryAddWithoutValidation("Authorization", token);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            var retry = response.Headers.TryGetValues("X-Ratelimit-Retry", out var values) &&
                        int.TryParse(values.FirstOrDefault(), out var seconds) && seconds > 0
                ? seconds : (int)(response.Headers.RetryAfter?.Delta?.TotalSeconds ?? 60);
            throw new WbRateLimitException(Math.Max(1, retry));
        }
        response.EnsureSuccessStatusCode();
        if (allowNoContent && response.StatusCode == HttpStatusCode.NoContent) return null;
        return await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions, ct);
    }

    public sealed record SalePageRow(Sale Sale, string Cursor, DateTimeOffset ChangedAt);

    public sealed record Supply(long? SupplyId, long PreorderId, int StatusId,
        DateTimeOffset? CreateDate, DateTimeOffset? SupplyDate, DateTimeOffset? FactDate, DateTimeOffset? UpdatedDate);
}

public sealed class WbRateLimitException(int retryAfterSeconds)
    : HttpRequestException("WB API rate limit.", null, HttpStatusCode.TooManyRequests)
{
    public int RetryAfterSeconds { get; } = retryAfterSeconds;
}
