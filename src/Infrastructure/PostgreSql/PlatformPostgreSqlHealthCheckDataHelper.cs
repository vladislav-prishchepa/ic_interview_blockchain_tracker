namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

internal static class PlatformPostgreSqlHealthCheckDataHelper
{
    public static Dictionary<string, object> CreateHealthCheckData(PlatformPostgreSqlTargetInfo targetInfo) => new()
    {
        ["host"] = targetInfo.Host,
        ["port"] = targetInfo.Port,
        ["database"] = targetInfo.Database,
        ["username"] = targetInfo.Username
    };
}
