using System.Globalization;
using System.Net;
using IC.Interview.BlockchainTracker.Service.Observability;

namespace IC.Interview.BlockchainTracker.Service.BlockCypher;

public sealed class BlockCypherRateLimitFeedbackHandler : DelegatingHandler
{
    private readonly IBlockCypherRateLimiter _rateLimiter;
    private readonly IApplicationMetrics _applicationMetrics;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<BlockCypherRateLimitFeedbackHandler> _logger;

    public BlockCypherRateLimitFeedbackHandler(
        IBlockCypherRateLimiter rateLimiter,
        IApplicationMetrics applicationMetrics,
        TimeProvider timeProvider,
        ILogger<BlockCypherRateLimitFeedbackHandler> logger)
    {
        _rateLimiter = rateLimiter;
        _applicationMetrics = applicationMetrics;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);
        HandleResponse(response);
        return response;
    }

    protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = base.Send(request, cancellationToken);
        HandleResponse(response);
        return response;
    }

    private void HandleResponse(HttpResponseMessage response)
    {
        if (response.StatusCode is HttpStatusCode.TooManyRequests)
        {
            var retryAfter = response.Headers.RetryAfter;
            switch (retryAfter)
            {
                case { Delta: not null }:
                    _logger.LogWarning(
                        "A BlockCypher's rate limits violation detected on provider's side, requested delay for {BlockCypherApiRetryAfterSeconds} seconds",
                        retryAfter.Delta.Value.TotalSeconds);
                    _rateLimiter.SetRetryAfter(retryAfter.Delta.Value);
                    break;
                case { Date: not null }:
                    _logger.LogWarning(
                        "A BlockCypher's rate limits violation detected on provider's side, requested delay until {BlockCypherApiRetryAfterDate}",
                        retryAfter.Date.Value.UtcDateTime);
                    var delay = retryAfter.Date.Value.UtcDateTime - _timeProvider.GetUtcNow().UtcDateTime;
                    _rateLimiter.SetRetryAfter(delay);
                    break;

            }
        }

        if (response.Headers.TryGetValues("X-Ratelimit-Remaining", out var remainingLimitHeaders) &&
            remainingLimitHeaders.FirstOrDefault() is { Length: > 0 } remainingLimitHeader &&
            int.TryParse(remainingLimitHeader, NumberStyles.None, CultureInfo.InvariantCulture, out var remainingLimit))
        {
            _applicationMetrics.OnBlockCypherServerLimitRemainingReceived(remainingLimit);
        }
    }
}
