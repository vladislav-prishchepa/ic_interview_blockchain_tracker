namespace IC.Interview.BlockchainTracker.Infrastructure.AppVersion;

public interface IApplicationVersionProvider
{
    string? Version { get; }
    string? Sha { get; }
    string? Commit { get; }
    DateTime? CommitDate { get; }
}
