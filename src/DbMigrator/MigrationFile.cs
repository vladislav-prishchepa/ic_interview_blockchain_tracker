namespace IC.Interview.BlockchainTracker.DbMigrator;

internal sealed record MigrationFile(long Version, string FilePath, string FileName);
