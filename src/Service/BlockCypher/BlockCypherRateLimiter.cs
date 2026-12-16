using System.Diagnostics;
using System.Threading.RateLimiting;
using IC.Interview.BlockchainTracker.Service.Observability;
using Microsoft.Extensions.Options;

namespace IC.Interview.BlockchainTracker.Service.BlockCypher;

public sealed class BlockCypherRateLimiter : IBlockCypherRateLimiter, IAsyncDisposable
{
    private readonly IApplicationMetrics _applicationMetrics;
    private readonly TimeProvider _timeProvider;
    private readonly SlidingWindowRateLimiter _perSecondLimiter;
    private readonly FixedWindowRateLimiter _perHourLimiter;
    private readonly RateLimiter _compositeLimiter;
    private readonly ITimer _perSecondReplenishmentTimer;
    private readonly ITimer _perHourReplenishmentTimer;

    private readonly Lock _retryAfterSyncRoot = new();
    private DateTime? _retryAfter;

    public BlockCypherRateLimiter(
        IOptions<BlockCypherOptions> options,
        IApplicationMetrics applicationMetrics,
        TimeProvider timeProvider)
    {
        _applicationMetrics = applicationMetrics;
        _timeProvider = timeProvider;

        // use manual replenishment to support correct behaviour with custom TimeProvider
        
        _perSecondLimiter = new SlidingWindowRateLimiter(new()
        {
            Window = TimeSpan.FromSeconds(1),
            PermitLimit = options.Value.MaxRequestsPerSecond,
            AutoReplenishment = false,
            SegmentsPerWindow = 10,
            QueueLimit = int.MaxValue
        });
        _perHourLimiter = new FixedWindowRateLimiter(new()
        {
            Window = TimeSpan.FromHours(1),
            PermitLimit = options.Value.MaxRequestsPerHour,
            AutoReplenishment = false,
            QueueLimit = int.MaxValue
        });

        _perSecondReplenishmentTimer = _timeProvider.CreateTimer(
            _ => _perSecondLimiter.TryReplenish(),
            null,
            _perSecondLimiter.ReplenishmentPeriod,
            _perSecondLimiter.ReplenishmentPeriod);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        _perHourReplenishmentTimer = _timeProvider.CreateTimer(
            _ => _perHourLimiter.TryReplenish(),
            null,
            new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0, 0, 0, DateTimeKind.Utc).AddHours(1) - now,
            _perHourLimiter.ReplenishmentPeriod);

        _compositeLimiter = RateLimiter.CreateChained(_perSecondLimiter, _perHourLimiter);
    }

    public async Task WaitForNextCallAsync(CancellationToken cancellationToken)
    {
        using var activity = ApplicationTracing.ActivitySource.StartActivity(ActivityKind.Internal);
        try
        {
            // ReSharper disable once InconsistentlySynchronizedField - thread-safe call
            var startWaitTimestamp = _timeProvider.GetTimestamp();
            TimeSpan? retryAfterDelay = null;
            lock (_retryAfterSyncRoot)
            {
                if (_retryAfter.HasValue)
                {
                    var now = _timeProvider.GetUtcNow().UtcDateTime;
                    if (now > _retryAfter)
                    {
                        _retryAfter = null;
                    }
                    else
                    {
                        retryAfterDelay = _retryAfter.Value - now;
                    }
                }
            }
            if (retryAfterDelay.HasValue)
            {
                // ReSharper disable once InconsistentlySynchronizedField - thread-safe call
                await Task.Delay(retryAfterDelay.Value, _timeProvider, cancellationToken);
            }

            using var lease = await _compositeLimiter.AcquireAsync(cancellationToken: cancellationToken);

            if (!lease.IsAcquired)
                throw new InvalidOperationException();

            // ReSharper disable once InconsistentlySynchronizedField - thread-safe call
            var waitDuration = _timeProvider.GetElapsedTime(startWaitTimestamp);

            _applicationMetrics.OnBlockCypherRateLimiterWaitComplete(waitDuration);

            activity?.SetStatus(ActivityStatusCode.Ok);
        }
        catch
        {
            activity?.SetStatus(ActivityStatusCode.Error);
            throw;
        }
    }

    public void SetRetryAfter(TimeSpan retryAfter)
    {
        if (retryAfter > TimeSpan.Zero)
        {
            lock (_retryAfterSyncRoot)
            {
                var newValue = _timeProvider.GetUtcNow().UtcDateTime.Add(retryAfter);
                if (_retryAfter is null || _retryAfter < newValue)
                    _retryAfter = newValue;
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _perHourReplenishmentTimer.DisposeAsync();
        await _perSecondReplenishmentTimer.DisposeAsync();
        await _compositeLimiter.DisposeAsync();
        await _perHourLimiter.DisposeAsync();
        await _perSecondLimiter.DisposeAsync();
    }
}
