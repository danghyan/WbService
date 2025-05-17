using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

public class WbProcessingWorker : BackgroundService
{
    private readonly ILogger<WbProcessingWorker> _logger;
    private readonly AuthService _authService;
    private readonly TokenService _tokenService;
    private readonly SuzApiClient _suzClient;

    public WbProcessingWorker(
        ILogger<WbProcessingWorker> logger,
        AuthService authService,
        TokenService tokenService,
        SuzApiClient suzClient)
    {
        _logger = logger;
        _authService = authService;
        _tokenService = tokenService;
        _suzClient = suzClient;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("WbProcessingWorker запущен");

        var lastStatusUpdate = DateTime.MinValue;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                string token = await _tokenService.GetOrRefreshToken(_authService.SignIn);

                await _suzClient.ProcessRequestsAsync(token);
                await _suzClient.FetchAndSaveDataMatrixCodesAsync(token);

                if ((DateTime.UtcNow - lastStatusUpdate).TotalMinutes >= 10)
                {
                    await _suzClient.UpdateOrderStatusesAsync(token);
                    lastStatusUpdate = DateTime.UtcNow;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка в рабочем цикле");
            }

            await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);
        }

        _logger.LogInformation("WbProcessingWorker остановлен");
    }
}
