using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WbService.Infrastructure.Data;

public class PriceAlertService
{
    private readonly AppDbContext _db;
    private readonly TelegramService _telegram;
    private readonly ILogger<PriceAlertService> _logger;

    public PriceAlertService(AppDbContext db, TelegramService telegram, ILogger<PriceAlertService> logger)
    {
        _db = db;
        _telegram = telegram;
        _logger = logger;
    }

    public  async Task SendAlerts(CancellationToken stoppingToken)
    {

        var minPriceSetting = await _db.Settings.FirstOrDefaultAsync(s => s.Key == "MinPrice", stoppingToken);
        if (minPriceSetting == null || !decimal.TryParse(minPriceSetting.Value, out var minPrice))
        {
            _logger.LogWarning("MinPrice не найден или некорректен");
            await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
            return;
        }

        var twoDaysAgo = DateTime.UtcNow.AddDays(-2);


        var sales = await _db.Sales
            .Include(s => s.ProductSize)
            .ThenInclude(ps => ps.Product)
            .Where(s => s.Date >= twoDaysAgo && !s.IsNotified && s.FinishedPrice < minPrice)
            .ToListAsync();

        foreach (var sale in sales)
        {
            var message = $"❗ Продажа ниже минимальной цены:\n" +
                          $"Товар: {sale.SupplierArticle}\n" +
                          $"Размер: {sale.TechSize}\n" +
                          $"Цена: {sale.FinishedPrice} ₽\n" +
                          $"Дата: {sale.Date:dd.MM.yyyy HH:mm}";

            await _telegram.BroadcastAsync(message);
            sale.IsNotified = true;
        }

        var orders = await _db.Orders
            .Include(o => o.ProductSize)
            .ThenInclude(ps => ps.Product)
            .Where(s => s.Date >= twoDaysAgo && !s.IsNotified && s.FinishedPrice < minPrice)
            .ToListAsync();

        foreach (var order in orders)
        {
            var message = $"❗ Продажа ниже минимальной цены:\n" +
                          $"Товар: {order.SupplierArticle}\n" +
                          $"Размер: {order.TechSize}\n" +
                          $"Цена: {order.FinishedPrice} ₽\n" +
                          $"Дата: {order.Date:dd.MM.yyyy HH:mm}";

            await _telegram.BroadcastAsync(message);
            order.IsNotified = true;
        }

        await _db.SaveChangesAsync(stoppingToken);
        _logger.LogInformation("Обработано {Count} продаж", sales.Count);
    }
}
