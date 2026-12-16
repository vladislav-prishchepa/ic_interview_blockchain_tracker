using Microsoft.Extensions.Options;

namespace IC.Interview.BlockchainTracker.Service.BlockCypher;

internal sealed class BlockCypherAuthHandler : DelegatingHandler
{
    private readonly IOptions<BlockCypherOptions> _options;
    public BlockCypherAuthHandler(IOptions<BlockCypherOptions> options) => _options = options;

    protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        SetAuthToken(request);
        return base.Send(request, cancellationToken);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        SetAuthToken(request);
        return base.SendAsync(request, cancellationToken);
    }

    private void SetAuthToken(HttpRequestMessage request)
    {
        var token = _options.Value.Token;
        if (string.IsNullOrEmpty(token))
            return;

        if (request.RequestUri is null)
            throw new InvalidOperationException();

        var uriBuilder = new UriBuilder(request.RequestUri);

        if (string.IsNullOrEmpty(uriBuilder.Query))
        {
            uriBuilder.Query = $"?token={token}";
        }
        else
        {
            uriBuilder.Query += $"&token={token}";
        }

        request.RequestUri = uriBuilder.Uri;
    }
}
