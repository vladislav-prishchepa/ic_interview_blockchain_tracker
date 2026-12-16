namespace IC.Interview.BlockchainTracker.Infrastructure.AppVersion;

public interface IApplicationVersionProvider
{
    string? Sha { get; }
    string? Commit { get; }
    DateTime? CommitDate { get; }
}
