using AmeSensible.Application.Commands.SoulsInNeed;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AmeSensible.Infrastructure.Services;

/// <summary>
/// Periodically expires the Soul In Need reports without activity (privacy: their exact position is erased).
/// </summary>
internal sealed class SoulInNeedExpirationWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<SoulInNeedExpirationWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Period = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Period, timeProvider);
        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var sender = scope.ServiceProvider.GetRequiredService<ISender>();

                int expired;
                var total = 0;
                do
                {
                    expired = await sender.Send(new ExpireInactiveSoulsInNeedCommand(), stoppingToken);
                    total += expired;
                } while (expired > 0 && !stoppingToken.IsCancellationRequested);

                if (total > 0)
                    logger.LogInformation("{Count} inactive Soul In Need report(s) expired.", total);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Failed to expire inactive Soul In Need reports.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
