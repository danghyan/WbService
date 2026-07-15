using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Globalization;
using WbService.Infrastructure.Data;

public class PriceAlertService
{
    private static readonly CultureInfo RuCulture = CultureInfo.GetCultureInfo("ru-RU");

    private readonly AppDbContext _db;
    private readonly TelegramService _telegram;
    private readonly ILogger<PriceAlertService> _logger;

    public PriceAlertService(AppDbContext db, TelegramService telegram, ILogger<PriceAlertService> logger)
    {
        _db = db;
        _telegram = telegram;
        _logger = logger;
    }

    private static string Money(decimal value)
    {
        return value.ToString("N2", RuCulture) + " \u20BD";
    }

    private static string ProductLink(long nmId)
    {
        return nmId > 0 ? $"https://www.wildberries.ru/catalog/{nmId}/detail.aspx" : string.Empty;
    }

    private static string BuildPriceAlertMessage(
        string eventType,
        string article,
        string size,
        long nmId,
        decimal finishedPrice,
        decimal forPay,
        decimal minPrice,
        DateTime date)
    {
        var diff = forPay - minPrice;
        var diffText = diff.ToString("+#,##0.00;-#,##0.00;0.00", RuCulture) + " \u20BD";
        var link = ProductLink(nmId);

        return $"\u2757 {eventType} \u043D\u0438\u0436\u0435 \u043C\u0438\u043D\u0438\u043C\u0430\u043B\u044C\u043D\u043E\u0439 \u0446\u0435\u043D\u044B:\n" +
               $"\u0422\u043E\u0432\u0430\u0440: {article}\n" +
               $"\u0420\u0430\u0437\u043C\u0435\u0440: {size}\n" +
               $"\u0426\u0435\u043D\u0430: {Money(finishedPrice)}\n" +
               $"\u041A \u043F\u043E\u043B\u0443\u0447\u0435\u043D\u0438\u044E: {Money(forPay)}\n" +
               $"\u041C\u0438\u043D: {Money(minPrice)} ({diffText})\n" +
               (string.IsNullOrWhiteSpace(link) ? string.Empty : $"{link}\n") +
               $"\u0414\u0430\u0442\u0430: {date:dd.MM.yyyy HH:mm}";
    }

    public async Task SendAlerts(CancellationToken stoppingToken)
    {
        var minPriceSetting = await _db.Settings.FirstOrDefaultAsync(s => s.Key == "MinPrice", stoppingToken);
        if (minPriceSetting == null || !decimal.TryParse(minPriceSetting.Value, out var minPrice))
        {
            _logger.LogWarning("MinPrice not found or invalid");
            await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
            return;
        }

        var twoDaysAgo = DateTime.UtcNow.AddDays(-2);

        var sales = await _db.Sales
            .Include(s => s.ProductSize)
            .ThenInclude(ps => ps.Product)
            .Where(s => s.Date >= twoDaysAgo && !s.IsNotified && s.ForPay < minPrice)
            .ToListAsync();

        foreach (var sale in sales)
        {
            var message = BuildPriceAlertMessage(
                "\u041F\u0440\u043E\u0434\u0430\u0436\u0430",
                sale.SupplierArticle,
                sale.TechSize,
                sale.NmId,
                sale.FinishedPrice,
                sale.ForPay,
                minPrice,
                sale.Date);

            await _telegram.BroadcastAsync(message);
            sale.IsNotified = true;
        }

        var orders = await _db.Orders
            .Include(o => o.ProductSize)
            .ThenInclude(ps => ps.Product)
            .Where(s => s.Date >= twoDaysAgo && !s.IsNotified && s.ForPay < minPrice)
            .ToListAsync();

        foreach (var order in orders)
        {
            var message = BuildPriceAlertMessage(
                "\u0417\u0430\u043A\u0430\u0437",
                order.SupplierArticle,
                order.TechSize,
                order.NmId,
                order.FinishedPrice,
                order.ForPay,
                minPrice,
                order.Date);

            await _telegram.BroadcastAsync(message);
            order.IsNotified = true;
        }

        await _db.SaveChangesAsync(stoppingToken);
        _logger.LogInformation("Processed {SalesCount} sales and {OrdersCount} orders", sales.Count, orders.Count);
    }
}
