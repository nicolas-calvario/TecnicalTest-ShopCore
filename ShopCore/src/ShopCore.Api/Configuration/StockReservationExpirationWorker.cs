using ShopCore.Application.Reservations;

namespace ShopCore.Api.Configuration;

internal sealed class StockReservationExpirationWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<StockReservationExpirationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<IStockReservationService>();
                var expired = await service.ExpireDueAsync(50, stoppingToken);
                if (expired > 0)
                    logger.LogInformation("Expired {ReservationCount} stock reservations.", expired);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception exception)
            {
                logger.LogError(exception, "Stock reservation expiration cycle failed.");
            }
            if (!await timer.WaitForNextTickAsync(stoppingToken))
                break;
        }
    }
}
