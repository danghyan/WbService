using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using WbService.Workers.Services;

namespace WbService.Workers;

public class TgWorker : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<WbSyncWorker> _logger;

    public TgWorker(IServiceProvider services, ILogger<WbSyncWorker> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Запуск TelegramListener...");
        _ = Task.Run(async () =>
        {
            using var scope = _services.CreateScope();
            var telegram = scope.ServiceProvider.GetRequiredService<TelegramService>();
            await telegram.ListenForNewUsersAsync(stoppingToken);
        }, stoppingToken);

        _logger.LogInformation("TgWorker запущен");

        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope = _services.CreateScope();
            var priceAlertService = scope.ServiceProvider.GetRequiredService<PriceAlertService>();

            var now = DateTime.UtcNow;

            try
            {
                await priceAlertService.SendAlerts(stoppingToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при выполнении импорта данных");
            }

            // Проверяем раз в 5 минут, можно и чаще
            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }

}