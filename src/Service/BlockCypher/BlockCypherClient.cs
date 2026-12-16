using System.Diagnostics;
using System.Text.Json;
using IC.Interview.BlockchainTracker.Service.BlockCypher.ApiModels;
using IC.Interview.BlockchainTracker.Service.Models;

namespace IC.Interview.BlockchainTracker.Service.BlockCypher;

public sealed class BlockCypherClient : IBlockCypherClient
{
    private readonly HttpClient _httpClient;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<BlockCypherClient> _logger;

    public BlockCypherClient(
        HttpClient httpClient,
        TimeProvider timeProvider,
        ILogger<BlockCypherClient> logger)
    {
        _httpClient = httpClient;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public Task<BlockCypherCallResult<BlockCypherEthereumBlockchainResponse>> GetEthereumBlockchainInfoAsync(ChainId chain, CancellationToken cancellationToken)
        => GetAsync<BlockCypherEthereumBlockchainResponse>(new Uri($"v1/eth/{chain.Value}", UriKind.Relative), cancellationToken);

    public Task<BlockCypherCallResult<BlockCypherBitcoinBlockchainResponse>> GetBitcoinBlockchainInfoAsync(ChainId chain, CancellationToken cancellationToken)
        => GetAsync<BlockCypherBitcoinBlockchainResponse>(new Uri($"v1/btc/{chain.Value}", UriKind.Relative), cancellationToken);

    public Task<BlockCypherCallResult<BlockCypherLitecoinBlockchainResponse>> GetLitecoinBlockchainInfoAsync(ChainId chain, CancellationToken cancellationToken)
        => GetAsync<BlockCypherLitecoinBlockchainResponse>(new Uri($"v1/ltc/{chain.Value}", UriKind.Relative), cancellationToken);

    public Task<BlockCypherCallResult<BlockCypherDashBlockchainResponse>> GetDashBlockchainInfoAsync(ChainId chain, CancellationToken cancellationToken)
        => GetAsync<BlockCypherDashBlockchainResponse>(new Uri($"v1/dash/{chain.Value}", UriKind.Relative), cancellationToken);

    private async Task<BlockCypherCallResult<TResponse>> GetAsync<TResponse>(Uri requestUri, CancellationToken cancellationToken)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, requestUri);
        using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(10), _timeProvider);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(timeoutCts.Token, cancellationToken);
        try
        {
            using var httpResponse = await _httpClient.SendAsync(httpRequest, cts.Token);
            var statusCode = (int)httpResponse.StatusCode;
            switch (statusCode)
            {
                case 200:
                    var parsedResponse = await httpResponse.Content.ReadFromJsonAsync<TResponse>(cts.Token);

                    if (parsedResponse is null)
                    {
                        _logger.LogError("Unexpected empty successful BlockCypher response");
                        return new BlockCypherCallError(BlockCypherCallErrorKind.ApiProtocolError, "Unexpected empty successful BlockCypher response.");
                    }

                    return parsedResponse;
                case 404:
                    var contentSting = await httpResponse.Content.ReadAsStringAsync(cancellationToken);
                    if (contentSting.StartsWith("Endpoint not found.", StringComparison.Ordinal))
                    {
                        return new BlockCypherCallError(
                            BlockCypherCallErrorKind.UnsupportedChain,
                            "BlockCypher doesn't support requested blockchain.");
                    }

                    goto default;
                case 429:
                    // BlockCypher responds with special rate limit error instead of explicit authorization-related error
                    if (httpResponse.Headers.TryGetValues("X-Ratelimit-Remaining", out var remainingLimitValues) &&
                        remainingLimitValues.FirstOrDefault() is { } remainingLimitStringValue &&
                        string.Equals(remainingLimitStringValue, "-1", StringComparison.Ordinal))
                    {
                        return new BlockCypherCallError(
                            BlockCypherCallErrorKind.Unauthorized,
                            "Invalid BlockCypher API token.");
                    }

                    return new BlockCypherCallError(
                        BlockCypherCallErrorKind.RateLimit,
                        "BlockCypher API rate limits reached.");
                case >= 500 and < 600:
                    // it isn't a server state mutation call, so no need to divide possible delivered (like 500 or 504) and
                    // non-delivered (like 502 or 530) requests, just map any 5xx to generic server-side error

                    return new BlockCypherCallError(
                        BlockCypherCallErrorKind.ServerError,
                        $"BlockCypher server error (HTTP {statusCode}).");
                default:
                    // unexpected API behavior, most likely a broken invariant
                    return new BlockCypherCallError(
                        BlockCypherCallErrorKind.ApiProtocolError,
                        $"Unexpected response HTTP status code {statusCode}.");
            }
        }
        catch (HttpRequestException exception)
        {
            Debug.Assert(exception.StatusCode is null);

            switch (exception.HttpRequestError)
            {
                case HttpRequestError.NameResolutionError:
                case HttpRequestError.ConnectionError:
                case HttpRequestError.SecureConnectionError:
                case HttpRequestError.ExtendedConnectNotSupported:
                case HttpRequestError.ProxyTunnelError:
                case HttpRequestError.UserAuthenticationError:
                    // most likely it's an infrastructure error
                    return new BlockCypherCallError(BlockCypherCallErrorKind.NetworkIssue, "");
                case HttpRequestError.VersionNegotiationError:
                case HttpRequestError.HttpProtocolError:
                case HttpRequestError.InvalidResponse:
                case HttpRequestError.ResponseEnded:
                    // again, no need to divide possible delivered (like HttpRequestError.ResponseEnded) and
                    // non-delivered (like HttpRequestError.VersionNegotiationError) requests
                    return new BlockCypherCallError(BlockCypherCallErrorKind.ServerError, "");
                case HttpRequestError.ConfigurationLimitExceeded:
                case HttpRequestError.Unknown:
                default:
                    return new BlockCypherCallError(BlockCypherCallErrorKind.Unknown, "");
            }

        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return new BlockCypherCallError(BlockCypherCallErrorKind.Timeout, "API call timed out.");
        }
        catch (JsonException exception)
        {
            _logger.LogError(exception, "BlockCypher response parsing error");
            return new BlockCypherCallError(BlockCypherCallErrorKind.ApiProtocolError, "BlockCypher response parsing error.");
        }
    }
}
