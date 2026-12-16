using System.ComponentModel.DataAnnotations;
using IC.Interview.BlockchainTracker.Service.Models;
using JetBrains.Annotations;

namespace IC.Interview.BlockchainTracker.Service.BlockCypher;

[PublicAPI]
public sealed class BlockCypherOptions : IValidatableObject
{
    public required string BaseUri { get; set; } = "https://api.blockcypher.com";
    public string? Token { get; set; }

    [Range(1, int.MaxValue)]
    public int MaxRequestsPerSecond { get; set; } = 3;

    [Range(1, int.MaxValue)]
    public int MaxRequestsPerHour { get; set; } = 100;

    [Range(1, int.MaxValue)]
    public int FetchIntervalSeconds { get; set; } = 300;

    public ChainId[]? BitcoinChainIds { get; set; }
    public ChainId[]? DashChainIds { get; set; }
    public ChainId[]? LitecoinChainIds { get; set; }
    public ChainId[]? EthereumChainIds { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Uri.IsWellFormedUriString(BaseUri, UriKind.Absolute))
            yield return new("Invalid absolute URI format.", [nameof(BaseUri)]);
    }
}
