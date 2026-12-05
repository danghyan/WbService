using System.Globalization;
using System.Net;
using System.Net.Http.Json;

namespace WbService.Infrastructure.Services;

public sealed class WbSupplyHistoryApi(HttpClient httpClient)
{
    public const string SuppliesHost = "https://supplies-api.wildberries.ru/";
    public const string StatisticsHost = "https://statistics-api.wildberries.ru/";
    public const int StatisticsDays = 90;
    private const int PageSize = 1000;

    public Task<List<Supply>> GetSuppliesAsync(string token, CancellationToken cancellationToken) =>
        GetPagesAsync<Supply>(offset => new HttpRequestMessage(HttpMethod.Post,
            $"{SuppliesHost}api/v1/supplies?limit={PageSize}&offset={offset}")
        {
            Content = JsonContent.Create(new { })
        }, token, cancellationToken);

    public Task<List<SupplyGood>> GetGoodsAsync(long id, bool preorder, string token, CancellationToken cancellationToken) =>
        GetPagesAsync<SupplyGood>(offset => new HttpRequestMessage(HttpMethod.Get,
            $"{SuppliesHost}api/v1/supplies/{id}/goods?limit={PageSize}&offset={offset}&isPreorderID={(preorder ? "true" : "false")}"),
            token, cancellationToken);

    public async Task<Dictionary<string, long>> GetSaleLinksAsync(string token, CancellationToken cancellationToken)
    {
        var moscowToday = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(3)).Date;
        var cursor = moscowToday.AddDays(1 - StatisticsDays).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var links = new Dictionary<string, long>(StringComparer.Ordinal);

        while (true)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get,
                $"{StatisticsHost}api/v1/supplier/sales?flag=0&dateFrom={Uri.EscapeDataString(cursor)}");
            var page = await ReadPageAsync<SaleLink>(request, token, cancellationToken);
            foreach (var row in page)
            {
                if (row.IncomeId > 0 && !string.IsNullOrEmpty(row.SaleId))
                    links[row.SaleId] = row.IncomeId;
            }

            if (page.Count < 80_000) return links;
            var nextCursor = page[^1].LastChangeDate;
            if (string.IsNullOrWhiteSpace(nextCursor) || nextCursor == cursor)
                throw new HttpRequestException("WB statistics pagination did not advance.");

            await Task.Delay(TimeSpan.FromMinutes(1), cancellationToken);
            cursor = nextCursor;
        }
    }

    private async Task<List<T>> GetPagesAsync<T>(
        Func<int, HttpRequestMessage> makeRequest, string token, CancellationToken cancellationToken)
    {
        var rows = new List<T>();
        while (true)
        {
            using var request = makeRequest(rows.Count);
            var page = await ReadPageAsync<T>(request, token, cancellationToken);
            rows.AddRange(page);
            if (page.Count < PageSize) return rows;
        }
    }

    private async Task<List<T>> ReadPageAsync<T>(
        HttpRequestMessage request, string token, CancellationToken cancellationToken)
    {
        request.Headers.TryAddWithoutValidation("Authorization", token);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            var retryAfter = response.Headers.TryGetValues("X-Ratelimit-Retry", out var values) &&
                             int.TryParse(values.FirstOrDefault(), out var seconds)
                ? Math.Max(1, seconds)
                : 60;
            throw new WbRateLimitException(retryAfter);
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<T>>(cancellationToken) ?? [];
    }

    public sealed record Supply(long? SupplyId, long PreorderId, int StatusId,
        DateTimeOffset? CreateDate, DateTimeOffset? SupplyDate, DateTimeOffset? FactDate);

    public sealed record SupplyGood(long NmId, string? VendorCode, string? Barcode, string? TechSize,
        int Quantity, int? AcceptedQuantity);

    private sealed record SaleLink(string? SaleId, long IncomeId, string? LastChangeDate);
}

public sealed class WbRateLimitException(int retryAfterSeconds)
    : HttpRequestException("WB API rate limit.", null, HttpStatusCode.TooManyRequests)
{
    public int RetryAfterSeconds { get; } = retryAfterSeconds;
}
