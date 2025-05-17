using System;
using System.Text;
using System.Threading.Tasks;
using System.Linq;
using System.Threading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Net.Http;
using System.Net.Http.Json;
using WbService.Infrastructure.Data;

class Program
{
    static async Task Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        var host = Host.CreateDefaultBuilder(args)
            .ConfigureServices((context, services) =>
            {
                services.AddDbContext<AppDbContext>(options =>
                    options.UseNpgsql("Host=176.57.214.224:5432;Database=WBDb;Username=WbService;Password=SR4h$s|v%GJ5=X"));

                services.AddSingleton<AuthService>();
                services.AddSingleton<TokenService>();
                services.AddSingleton<CryptoProSigner>(_ => new CryptoProSigner("Дангян Гегам"));
                services.AddScoped<SuzApiClient>();
            })
            .Build();

        using var scope = host.Services.CreateScope();
        var services = scope.ServiceProvider;

        var authService = services.GetRequiredService<AuthService>();
        var signer = services.GetRequiredService<CryptoProSigner>();
        var tokenService = services.GetRequiredService<TokenService>();
        var suzClient = services.GetRequiredService<SuzApiClient>();

        var lastStatusUpdate = DateTime.MinValue;

        while (true)
        {
            try
            {
                string token = await tokenService.GetOrRefreshToken(authService.SignIn);

                await suzClient.ProcessRequestsAsync(token);
                await suzClient.FetchAndSaveDataMatrixCodesAsync(token);

                if ((DateTime.UtcNow - lastStatusUpdate).TotalMinutes >= 10)
                {
                    await suzClient.UpdateOrderStatusesAsync(token);
                    lastStatusUpdate = DateTime.UtcNow;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Внутренняя ошибка: {ex.InnerException.Message}");
                }
            }

            await Task.Delay(TimeSpan.FromSeconds(20));
        }
    }
}
