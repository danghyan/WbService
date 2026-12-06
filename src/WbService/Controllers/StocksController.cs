using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WbService.Infrastructure.Data;
using WbService.Workers;

namespace WbService.Web.Controllers;

[Authorize]
public sealed class StocksController(AppDbContext db, IConfiguration configuration, WbStockSyncStatus status) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? q, int p, CancellationToken ct)
    {
        const int pageSize = 50;
        var syncedAt = await db.WbSyncStates.AsNoTracking().Where(state => state.Name == "Stocks")
            .Select(state => (DateTimeOffset?)state.SyncedAt).SingleOrDefaultAsync(ct);
        var stocks = db.WbStocks.AsNoTracking();

        q = q?.Trim();
        if (!string.IsNullOrEmpty(q))
        {
            var search = "%" + q.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            var nmId = long.TryParse(q, out var number) ? number : 0;
            stocks = stocks.Where(stock => stock.NmId == nmId ||
                EF.Functions.ILike(db.Products.Where(product => product.NmId == stock.NmId)
                    .OrderBy(product => product.Id).Select(product => product.VendorCode).FirstOrDefault() ?? "",
                    search, "\\"));
        }

        var count = await stocks.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(count / (double)pageSize));
        var page = Math.Clamp(p, 1, totalPages);
        var rows = await stocks.OrderBy(stock => stock.NmId).ThenBy(stock => stock.ChrtId)
            .ThenBy(stock => stock.WarehouseId).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(stock => new StockRow(
                stock.NmId, stock.ChrtId, stock.WarehouseId, stock.WarehouseName,
                db.Products.Where(product => product.NmId == stock.NmId).OrderBy(product => product.Id)
                    .Select(product => product.VendorCode).FirstOrDefault(),
                db.ProductSizes.Where(size => size.ChrtID == stock.ChrtId && size.Product.NmId == stock.NmId)
                    .OrderBy(size => size.Id).Select(size => size.TechSize).FirstOrDefault(),
                stock.Quantity, stock.InWayToClient, stock.InWayFromClient))
            .ToListAsync(ct);

        var syncEnabled = configuration.GetValue<bool>("WbSync:Enabled");
        var hasToken = !string.IsNullOrWhiteSpace(configuration["WbAnalyticsToken"]) ||
            !string.IsNullOrWhiteSpace(configuration["WbToken"]);
        return View(new StockPage(rows, q, page, totalPages, count, syncedAt, syncEnabled, hasToken, status.Current));
    }

    public sealed record StockRow(long NmId, long ChrtId, long WarehouseId, string? Warehouse,
        string? Article, string? Size, int Quantity, int ToClient, int FromClient);

    public sealed record StockPage(IReadOnlyList<StockRow> Rows, string? Search, int Page, int TotalPages,
        int Count, DateTimeOffset? SyncedAt, bool SyncEnabled, bool HasToken, WbStockSyncStatus.Attempt Sync);
}
