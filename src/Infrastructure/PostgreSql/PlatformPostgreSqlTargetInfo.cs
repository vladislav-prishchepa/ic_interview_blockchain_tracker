namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

internal sealed record PlatformPostgreSqlTargetInfo
{
    public required string Host { get; init; }
    public required int Port { get; init; }
    public required string Database { get; init; }
    public required string Username { get; init; }
}
