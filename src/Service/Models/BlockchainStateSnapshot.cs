namespace IC.Interview.BlockchainTracker.Service.Models;

public abstract record BlockchainStateSnapshot
{
    public required DateTime RequestedAt { get; init; }
    public required BlockchainType BlockchainType { get; init; }
    public required ChainId ChainId { get; init; }
    public required BlockHeight BlockHeight { get; init; }
    public required BlockHash BlockHash { get; init; }

    public abstract object GetRawResponseUntyped();
}

public sealed record BlockchainStateSnapshot<TResponse> : BlockchainStateSnapshot where TResponse : class
{
    public required TResponse RawResponse { get; init; }
    public override object GetRawResponseUntyped() => RawResponse;
}
