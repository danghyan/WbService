//using Microsoft.Extensions.DependencyInjection;
//using Microsoft.Extensions.Logging;
//using Microsoft.Extensions.Hosting;

//namespace WbService.Workers;

//public class WbSyncWorker : BackgroundService
//{
//    private readonly IServiceProvider _services;
//    private readonly ILogger<WbSyncWorker> _logger;

//    public WbSyncWorker(IServiceProvider services, ILogger<WbSyncWorker> logger)
//    {
//        _services = services;
//        _logger = logger;
//    }

//    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
//    {
//        _logger.LogInformation("WbSyncWorker запущен");

//        while (!stoppingToken.IsCancellationRequested)
//        {
//            using var scope = _services.CreateScope();
//            var importer = scope.ServiceProvider.GetRequiredService<WbImporter>();

//            try
//            {
//                await importer.ImportAsync();
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Ошибка импорта");
//            }

//            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
//        }
//    }
//}