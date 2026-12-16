using System.Net.Http.Headers;
using IC.Interview.BlockchainTracker.Service.Repositories;
using Microsoft.Extensions.Options;

namespace IC.Interview.BlockchainTracker.Service.BlockCypher;

internal static class BlockCypherStartupExtensions
{
    extension(IHostApplicationBuilder applicationBuilder)
    {
        public void AddBlockCypherTracking()
        {
            applicationBuilder.Services
                .AddOptions<BlockCypherOptions>()
                .BindConfiguration("BlockCypher")
                .ValidateDataAnnotations()
                .ValidateOnStart();

            applicationBuilder.Services.AddSingleton<IBlockCypherRateLimiter, BlockCypherRateLimiter>();

            applicationBuilder.Services.AddTransient<BlockCypherAuthHandler>();
            applicationBuilder.Services.AddTransient<BlockCypherRateLimitFeedbackHandler>();
            applicationBuilder.Services
                .AddHttpClient<IBlockCypherClient, BlockCypherClient>(static (provider, client) =>
                {
                    var baseUri = provider.GetRequiredService<IOptions<BlockCypherOptions>>().Value.BaseUri;
                    client.BaseAddress = new Uri(baseUri, UriKind.Absolute);
                    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                })
                .AddHttpMessageHandler<BlockCypherAuthHandler>()
                .AddHttpMessageHandler<BlockCypherRateLimitFeedbackHandler>();

            applicationBuilder.Services.AddSingleton<IBlockchainDataRepository, BlockchainDataRepository>();

            // using the same instance for both interfaces
            applicationBuilder.Services.AddSingleton<BlockCypherTracker>();
            applicationBuilder.Services.AddSingleton<IHostedService>(static provider => provider.GetRequiredService<BlockCypherTracker>());
            applicationBuilder.Services.AddSingleton<IBlockCypherTracker>(static provider => provider.GetRequiredService<BlockCypherTracker>());
        }
    }
}
