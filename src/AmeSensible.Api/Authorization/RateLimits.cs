using System.Globalization;
using System.Threading.RateLimiting;

namespace AmeSensible.Api.Authorization;

/// <summary>Protection of the API against abuse, per user (or per IP when anonymous).</summary>
public static class RateLimits
{
    /// <summary>Taking charge of a need discloses an exact position: prevents collecting them by taking and releasing in a loop.</summary>
    public const string TakeCharge = nameof(TakeCharge);

    /// <summary>Publishing content (reports, needs, offers).</summary>
    public const string Publish = nameof(Publish);

    /// <summary>Confirming a handover: prevents guessing the code (a million possibilities, valid for 72 hours).</summary>
    public const string HandOver = nameof(HandOver);

    public static IServiceCollection AddAmeSensibleRateLimits(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(c => Limit(c, 300, TimeSpan.FromMinutes(1)));
            options.AddPolicy(TakeCharge, c => Limit(c, 20, TimeSpan.FromDays(1)));
            options.AddPolicy(HandOver, c => Limit(c, 30, TimeSpan.FromHours(1)));
            options.AddPolicy(Publish, c => Limit(c, 30, TimeSpan.FromHours(1)));
            options.OnRejected = async (context, cancellationToken) =>
            {
                var response = context.HttpContext.Response;
                var code = "too-many-requests";
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                    if (retryAfter > TimeSpan.FromMinutes(1))
                        code = "action-limit-reached";
                }

                await context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>().TryWriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context.HttpContext,
                    ProblemDetails = { Status = response.StatusCode, Title = "Too many requests.", Extensions = { ["code"] = code } },
                });
            };
        });

    private static RateLimitPartition<string> Limit(HttpContext context, int permits, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirst("sub")?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = window });
}
