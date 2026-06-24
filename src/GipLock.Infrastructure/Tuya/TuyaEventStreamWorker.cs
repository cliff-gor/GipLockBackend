using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GipLock.Infrastructure.Tuya;

public class TuyaEventStreamWorker : BackgroundService
{
    private readonly ILogger<TuyaEventStreamWorker> _logger;

    public TuyaEventStreamWorker(ILogger<TuyaEventStreamWorker> logger)
    {
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Tuya Event Stream Worker starting");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                _logger.LogInformation("Tuya Event Stream Worker running at: {Time}", DateTimeOffset.Now);
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Tuya Event Stream Worker");
            }
        }

        _logger.LogInformation("Tuya Event Stream Worker stopping");
    }
}
