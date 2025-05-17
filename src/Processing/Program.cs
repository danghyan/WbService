using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using NLog.Extensions.Logging;
using WbService.Infrastructure.Data;
using NLog;
using System.Text;

class Program
{
    static async Task Main(string[] args)
    {
        var logger = NLog.LogManager.Setup()
            .LoadConfigurationFromFile("nlog.config", optional: false)
            .GetCurrentClassLogger();

        try
        {
            logger.Info("Сервис запускается...");

            var host = Host.CreateDefaultBuilder(args)
                .UseWindowsService()
                .ConfigureLogging(logging =>
                {
                    logging.ClearProviders();
                    logging.SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Information);
                    logging.AddNLog();
                })
                .ConfigureServices((context, services) =>
                {
                    services.AddDbContext<AppDbContext>(options =>
                        options.UseNpgsql("Host=176.57.214.224;Database=WBDb;Username=WbService;Password=SR4h$s|v%GJ5=X"));

                    services.AddSingleton<AuthService>();
                    services.AddSingleton<TokenService>();
                    services.AddSingleton<CryptoProSigner>(_ => new CryptoProSigner("Дангян Гегам"));
                    services.AddScoped<SuzApiClient>();
                    services.AddHostedService<WbProcessingWorker>();
                })
                .Build();

            await host.RunAsync();
        }
        catch (Exception ex)
        {
            logger.Fatal(ex, "Фатальная ошибка сервиса");
        }
        finally
        {
            NLog.LogManager.Shutdown();
        }
    }
}
