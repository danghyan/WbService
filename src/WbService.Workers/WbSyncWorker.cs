using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using WbService.Workers.Services;

namespace WbService.Workers;

public class WbSyncWorker : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<WbSyncWorker> _logger;

    public WbSyncWorker(IServiceProvider services, ILogger<WbSyncWorker> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("WbSyncWorker запущен");

        var nextProductsSync = DateTime.UtcNow;
        var nextSalesSync = DateTime.UtcNow;

        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope = _services.CreateScope();
            var importer = scope.ServiceProvider.GetRequiredService<WbImporter>();

            var now = DateTime.UtcNow;

            try
            {
                if (now >= nextProductsSync)
                {
                    _logger.LogInformation("Синк товаров");
                    await importer.ImportAsync(); // товары
                    nextProductsSync = now.AddHours(12);
                }

                if (now >= nextSalesSync)
                {
                    _logger.LogInformation("Синк продаж");
                    await importer.ImportOrdersAsync(); // продажи

                    _logger.LogInformation("Синк продаж");
                    await importer.ImportSalesAsync(); // продажи

                    nextSalesSync = now.AddMinutes(20);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при выполнении импорта данных");
            }

            // Проверяем раз в 5 минут, можно и чаще
            await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
        }
    }

}