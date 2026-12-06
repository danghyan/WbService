using System.Globalization;
using System.Net;
using System.Text.Json;
using Fwb.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WbService.Infrastructure.Data;
using WbService.Infrastructure.Services;

namespace WbService.Workers;

public abstract class WbSnapshotWorker(
    IServiceScopeFactory scopes, IConfiguration configuration, ILogger logger, string name, int defaultMinutes,
    WbStockSyncStatus? stockStatus = null)
    : BackgroundService
{
    protected IConfiguration Configuration => configuration;
    protected ILogger Logger => logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        if (!configuration.GetValue<bool>("WbSync:Enabled")) return;

        var minutes = Math.Max(1, configuration.GetValue($"WbSync:{name}Minutes", defaultMinutes));
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = TimeSpan.FromMinutes(minutes);
            var status = "Выгрузка завершена.";
            stockStatus?.Update("Загружаем остатки из WB…");
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var api = scope.ServiceProvider.GetRequiredService<WbSnapshotApi>();
                await db.Database.OpenConnectionAsync(stoppingToken);
                try
                {
                    if (await LockAsync(db, acquire: true, stoppingToken))
                    {
                        try
                        {
                            await ImportAsync(db, api, stoppingToken);
                        }
                        finally
                        {
                            await LockAsync(db, acquire: false, CancellationToken.None);
                        }
                    }
                    else
                    {
                        status = "Выгрузку выполняет другой экземпляр приложения.";
                    }
                }
                finally
                {
                    await db.Database.CloseConnectionAsync();
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (WbRateLimitException exception)
            {
                delay = TimeSpan.FromSeconds(Math.Max(5, exception.RetryAfterSeconds + 1L));
                status = "WB ограничил частоту запросов (429).";
                logger.LogWarning("WB {Job}: retry in {Seconds}s", name, delay.TotalSeconds);
            }
            catch (HttpRequestException exception) when (stockStatus is not null)
            {
                status = exception.StatusCode switch
                {
                    HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                        $"WB отклонил запрос ({(int)exception.StatusCode}). Проверьте токен категории «Аналитика».",
                    HttpStatusCode.PaymentRequired => "WB сообщил, что для запроса требуется оплата (402).",
                    { } code => $"WB вернул ошибку ({(int)code}).",
                    _ => "Не удалось подключиться к WB."
                };
                logger.LogError(exception, "WB {Job}: synchronization failed", name);
            }
            catch (Exception exception)
            {
                status = "Выгрузка не завершилась. Подробности в журнале приложения: WB Stocks.";
                logger.LogError(exception, "WB {Job}: synchronization failed", name);
            }
            stockStatus?.Update(status, DateTimeOffset.UtcNow.Add(delay));
            await Task.Delay(delay, stoppingToken);
        }
    }

    private async Task<bool> LockAsync(AppDbContext db, bool acquire, CancellationToken ct)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = acquire
            ? "SELECT pg_try_advisory_lock(840527, hashtext(@name))"
            : "SELECT pg_advisory_unlock(840527, hashtext(@name))";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "name";
        parameter.Value = name;
        command.Parameters.Add(parameter);
        return await command.ExecuteScalarAsync(ct) is true;
    }

    protected string Token(string key)
    {
        var token = configuration[key];
        if (string.IsNullOrWhiteSpace(token)) token = configuration["WbToken"];
        return !string.IsNullOrWhiteSpace(token) ? token.Trim() :
            throw new InvalidOperationException($"Configure {key} or WbToken for WB {name}.");
    }

    protected async Task SetStateAsync(AppDbContext db, string? cursor, CancellationToken ct)
    {
        var state = await db.WbSyncStates.FindAsync([name], ct);
        if (state is null)
        {
            state = new WbSyncState { Name = name };
            db.WbSyncStates.Add(state);
        }
        state.Cursor = cursor;
        state.SyncedAt = DateTimeOffset.UtcNow;
    }

    protected abstract Task ImportAsync(AppDbContext db, WbSnapshotApi api, CancellationToken ct);
}

public sealed class WbStockWorker(IServiceScopeFactory scopes, IConfiguration config, ILogger<WbStockWorker> logger,
    WbStockSyncStatus status) : WbSnapshotWorker(scopes, config, logger, "Stocks", 30, status)
{
    protected override async Task ImportAsync(AppDbContext db, WbSnapshotApi api, CancellationToken ct)
    {
        var rows = await api.GetStocksAsync(Token("WbAnalyticsToken"), ct);
        if (rows.Any(row => row.WarehouseId == 0 || row.NmId <= 0))
            throw new JsonException("Missing key in WB stock snapshot.");
        if (rows.Select(row => (row.WarehouseId, row.NmId, row.ChrtId)).Distinct().Count() != rows.Count)
            throw new JsonException("Duplicate key in WB stock snapshot.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.WbStocks.ExecuteDeleteAsync(ct);
        db.WbStocks.AddRange(rows);
        await SetStateAsync(db, null, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        logger.LogInformation("WB Stocks: synced {Count} rows", rows.Count);
    }
}

public sealed class WbSupplyWorker(IServiceScopeFactory scopes, IConfiguration config, ILogger<WbSupplyWorker> logger)
    : WbSnapshotWorker(scopes, config, logger, "Supplies", 360)
{
    protected override async Task ImportAsync(AppDbContext db, WbSnapshotApi api, CancellationToken ct)
    {
        var token = Token("WbSuppliesToken");
        var interval = TimeSpan.FromSeconds(Math.Max(3, Configuration.GetValue("WbSync:SupplyRequestSeconds", 3)));
        var headers = await api.GetSuppliesAsync(token, interval, ct);
        var known = await db.WbSupplies.AsNoTracking()
            .Select(s => new { s.IsPreorder, s.WbId, s.StatusId, s.SourceUpdatedAt, s.SyncedAt })
            .ToDictionaryAsync(s => (s.IsPreorder, s.WbId), ct);
        var started = DateTimeOffset.UtcNow;
        var pending = headers.Select(json => (Json: json, Supply: json.Deserialize<WbSnapshotApi.Supply>(WbSnapshotApi.JsonOptions)!))
            .Where(item => item.Supply.SupplyId > 0 || item.Supply.PreorderId > 0)
            .DistinctBy(item => Key(item.Supply))
            .Where(item => !known.TryGetValue(Key(item.Supply), out var saved) ||
                saved.StatusId != item.Supply.StatusId ||
                saved.SourceUpdatedAt != item.Supply.UpdatedDate ||
                (item.Supply.StatusId != 5 && saved.SyncedAt < started.AddHours(-6)))
            .OrderBy(item => known.TryGetValue(Key(item.Supply), out var saved) ? saved.SyncedAt : DateTimeOffset.MinValue)
            .ThenByDescending(item => item.Supply.CreateDate);

        foreach (var (header, supply) in pending)
        {
            var (isPreorder, id) = Key(supply);
            await Task.Delay(interval, ct);
            JsonElement details;
            List<JsonElement> goods;
            var packages = "[]";
            try
            {
                details = await api.GetSupplyDetailsAsync(id, isPreorder, token, ct);
                await Task.Delay(interval, ct);
                goods = await api.GetGoodsAsync(id, isPreorder, token, interval, ct);
                if (!isPreorder)
                {
                    await Task.Delay(interval, ct);
                    packages = (await api.GetPackagesAsync(id, token, ct)).GetRawText();
                }
            }
            catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.NotFound ||
                (isPreorder && exception.StatusCode == HttpStatusCode.BadRequest))
            {
                Logger.LogWarning("WB Supplies: {Id} changed or disappeared during sync", id);
                continue;
            }

            var saved = await db.WbSupplies.FindAsync([isPreorder, id], ct);
            if (saved is null)
            {
                saved = new WbSupplySnapshot { IsPreorder = isPreorder, WbId = id };
                db.WbSupplies.Add(saved);
            }
            saved.PreorderId = supply.PreorderId;
            saved.StatusId = supply.StatusId;
            saved.SourceUpdatedAt = supply.UpdatedDate?.ToUniversalTime();
            saved.SyncedAt = DateTimeOffset.UtcNow;
            saved.Header = header.GetRawText();
            saved.Details = details.GetRawText();
            saved.Goods = JsonSerializer.Serialize(goods);
            saved.Packages = packages;
            if (!isPreorder && supply.PreorderId > 0 &&
                await db.WbSupplies.FindAsync([true, supply.PreorderId], ct) is { } draft)
                db.WbSupplies.Remove(draft);

            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
        }

        await SetStateAsync(db, null, ct);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("WB Supplies: checked {Count} headers", headers.Count);
    }

    private static (bool IsPreorder, long Id) Key(WbSnapshotApi.Supply supply) =>
        supply.SupplyId is > 0 ? (false, supply.SupplyId.Value) : (true, supply.PreorderId);
}

public sealed class WbSalesWorker(IServiceScopeFactory scopes, IConfiguration config, ILogger<WbSalesWorker> logger)
    : WbSnapshotWorker(scopes, config, logger, "Sales", 30)
{
    protected override async Task ImportAsync(AppDbContext db, WbSnapshotApi api, CancellationToken ct)
    {
        var token = Token("WbStatisticsToken");
        var state = await db.WbSyncStates.AsNoTracking().SingleOrDefaultAsync(s => s.Name == "Sales", ct);
        var windowStart = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(3)).Date.AddDays(-89);
        var earliest = windowStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var cursor = state?.Cursor is { } last &&
            WbSnapshotApi.ParseStatisticsDate(last) >= WbSnapshotApi.ParseStatisticsDate(earliest) ? last : earliest;
        var interval = TimeSpan.FromSeconds(Math.Max(61, Configuration.GetValue("WbSync:SalesRequestSeconds", 61)));
        var started = DateTimeOffset.UtcNow;

        while (true)
        {
            var page = await api.GetSalesPageAsync(token, cursor, ct);
            var latest = page.MaxBy(row => row.ChangedAt);
            var advanced = latest is not null && latest.ChangedAt > WbSnapshotApi.ParseStatisticsDate(cursor);
            if (!advanced && page.Count >= WbSnapshotApi.SalesPageLimit)
                throw new JsonException("WB sales cursor did not advance.");

            await using (var transaction = await db.Database.BeginTransactionAsync(ct))
            {
                foreach (var batch in page.GroupBy(row => row.Sale.SaleId)
                    .Select(group => group.MaxBy(row => row.ChangedAt)!.Sale).Chunk(1000))
                    await SaveSalesAsync(db, batch, ct);

                await SetStateAsync(db, advanced ? latest!.Cursor : cursor, ct);
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            }
            db.ChangeTracker.Clear();
            logger.LogInformation("WB Sales: synced {Count} rows", page.Count);
            if (!advanced || (page.Count < WbSnapshotApi.SalesPageLimit && latest!.ChangedAt >= started)) return;

            cursor = latest!.Cursor;
            await Task.Delay(interval, ct);
        }
    }

    private static async Task SaveSalesAsync(AppDbContext db, Sale[] rows, CancellationToken ct)
    {
        var ids = rows.Select(row => row.SaleId).ToArray();
        var barcodes = rows.Select(row => row.Barcode).Distinct().ToArray();
        var existing = await db.Sales.Where(row => ids.Contains(row.SaleId)).ToDictionaryAsync(row => row.SaleId, ct);
        var sizes = await db.ProductSizes.Where(size => barcodes.Contains(size.Sku))
            .GroupBy(size => size.Sku).Select(group => new { Sku = group.Key, Id = group.Min(size => size.Id) })
            .ToDictionaryAsync(row => row.Sku, row => row.Id, ct);
        foreach (var row in rows)
        {
            if (existing.TryGetValue(row.SaleId, out var saved) && saved.LastChangeDate > row.LastChangeDate) continue;
            row.ProductSizeId = sizes.TryGetValue(row.Barcode ?? "", out var id) ? id : saved?.ProductSizeId;
            if (row.IncomeId is null && saved is not null) row.IncomeId = saved.IncomeId;
            if (saved is null)
                db.Sales.Add(row);
            else
            {
                row.Id = saved.Id;
                row.IsNotified = saved.IsNotified;
                db.Entry(saved).CurrentValues.SetValues(row);
            }
        }
        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();
    }
}
