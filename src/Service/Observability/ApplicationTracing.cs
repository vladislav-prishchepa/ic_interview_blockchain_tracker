using System.Diagnostics;

namespace IC.Interview.BlockchainTracker.Service.Observability;

public static class ApplicationTracing
{
    public static ActivitySource ActivitySource { get; } = new("Application");
}
