using AmeSensible.Application.Commands.Offers;
using AmeSensible.Application.Commands.SoulsInNeed;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AmeSensible.Infrastructure.Services;

/// <summary>
/// Periodic maintenance of the Soul In Need reports and of the offers:
/// <list type="bullet">
/// <item>expires the reports without activity (privacy: their exact position is erased);</item>
/// <item>releases the needs whose taking charge is overdue, so that someone else can help;</item>
/// <item>releases the offers reserved but not collected in time.</item>
/// </list>
/// </summary>
internal sealed class MaintenanceWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<MaintenanceWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Period = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Period, timeProvider);
        do
        {
            await RunInBatches(new ExpireInactiveSoulsInNeedCommand(), "{Count} inactive Soul In Need report(s) expired.", stoppingToken);
            await RunInBatches(new ReleaseOverdueTakenChargesCommand(), "{Count} overdue taken charge need(s) released.", stoppingToken);
            await RunInBatches(new ReleaseOverdueReservationsCommand(), "{Count} overdue offer reservation(s) released.", stoppingToken);
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>Sends the command until it has nothing left to process.</summary>
    private async Task RunInBatches(IRequest<int> command, string message, CancellationToken stoppingToken)
    {
        try
        {
            int processed;
            var total = 0;
            do
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                processed = await scope.ServiceProvider.GetRequiredService<ISender>().Send(command, stoppingToken);
                total += processed;
            } while (processed > 0 && !stoppingToken.IsCancellationRequested);

            if (total > 0)
                logger.LogInformation(message, total);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Maintenance failed ({Command}).", command.GetType().Name);
        }
    }
}
