using IC.Interview.BlockchainTracker.DbMigrator;
using Npgsql;

var migrationFiles = GetMigrationFiles("postgres/migrations");
if (migrationFiles.Length < 1)
    throw new InvalidOperationException("Unable to find any migration file.");

var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__pg_database");
if (string.IsNullOrEmpty(connectionString))
    throw new InvalidOperationException("PostgreSQL connection string is not specified in 'ConnectionStrings__pg_database' environment variable.");

var connectionStringBuilder = new NpgsqlConnectionStringBuilder(connectionString)
{
    Pooling = false
};

await using var dataSource = NpgsqlDataSource.Create(connectionStringBuilder);
await using var connection = await dataSource.OpenConnectionAsync();

await using (var batch = connection.CreateBatch())
{
    var ensureSchemaCreatedCommand = batch.CreateBatchCommand();
    ensureSchemaCreatedCommand.CommandText =
        """
        CREATE SCHEMA IF NOT EXISTS ic_platform
        """;
    batch.BatchCommands.Add(ensureSchemaCreatedCommand);

    var ensureMigrationsTableCreatedCommand = batch.CreateBatchCommand();
    ensureMigrationsTableCreatedCommand.CommandText =
        """
        CREATE TABLE IF NOT EXISTS ic_platform.migrations_history
        (
            id SERIAL NOT NULL PRIMARY KEY,
            version BIGINT NOT NULL UNIQUE,
            file_name VARCHAR(255) NOT NULL,
            migration_text TEXT NOT NULL,
            error TEXT NULL DEFAULT NULL,
            started_at TIMESTAMP(3) WITH TIME ZONE NOT NULL,
            finished_at TIMESTAMP(3) WITH TIME ZONE NULL DEFAULT NULL
        )
        """;
    batch.BatchCommands.Add(ensureMigrationsTableCreatedCommand);

    await batch.ExecuteNonQueryAsync();
}

long? dbVersion = null;
await using (var command = connection.CreateCommand())
{
    command.CommandText =
        """
        SELECT MAX(version)
        FROM ic_platform.migrations_history
        WHERE finished_at IS NOT NULL
        """;

    await using var reader = await command.ExecuteReaderAsync();

    if (await reader.ReadAsync())
        dbVersion = await reader.IsDBNullAsync(0) ? null : reader.GetInt64(0);
}

dbVersion ??= -1;

foreach (var migrationFile in migrationFiles.OrderBy(f => f.Version))
{
    if (migrationFile.Version <= dbVersion)
        continue;

    Console.WriteLine($"Pending migration found: '{migrationFile.FileName}'");

    var sql = await File.ReadAllTextAsync(migrationFile.FilePath);

    Console.WriteLine($"  migration '{migrationFile.FileName}' text:");
    Console.WriteLine(sql);
    Console.WriteLine();

    await using var transaction = await connection.BeginTransactionAsync();

    Console.WriteLine($"Migration '{migrationFile.FileName}' started");

    long historyRowId;
    await using (var command = connection.CreateCommand())
    {
        command.Transaction = transaction;
        command.CommandText =
            """
            INSERT INTO ic_platform.migrations_history
                (version, file_name, migration_text, started_at)
            VALUES ($1, $2, $3, $4)
            RETURNING id
            """;
        command.Parameters.AddWithValue(migrationFile.Version);
        command.Parameters.AddWithValue(migrationFile.FileName);
        command.Parameters.AddWithValue(sql);
        command.Parameters.AddWithValue(DateTime.UtcNow);

        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        historyRowId = reader.GetInt64(0);
    }

    await using (var command = connection.CreateCommand())
    {
        command.Transaction = transaction;
#pragma warning disable CA2100
        // demo migration tool, skip SQL query validation
        command.CommandText = sql;
#pragma warning restore CA2100

        await command.ExecuteNonQueryAsync();
    }

    await using (var command = connection.CreateCommand())
    {
        command.Transaction = transaction;
        command.CommandText =
            """
            UPDATE ic_platform.migrations_history
            SET finished_at = $1
            WHERE id = $2
            """;
        command.Parameters.AddWithValue(DateTime.UtcNow);
        command.Parameters.AddWithValue(historyRowId);
        await command.ExecuteNonQueryAsync();
    }

    await transaction.CommitAsync();

    Console.WriteLine($"Migration '{migrationFile.FileName}' applied");
    Console.WriteLine();
}

Console.WriteLine("All migrations applied");
return;

static MigrationFile[] GetMigrationFiles(string directoryPath)
{

    var assemblyDirectory = Path.GetDirectoryName(typeof(Program).Assembly.Location);
    if (!Directory.Exists(assemblyDirectory))
        throw new InvalidOperationException();

    var filePaths = Directory.GetFiles(directoryPath, "*.sql");

    var migrations = filePaths
        .Select(ParseMigrationVersionOrThrow)
        .OrderBy(static m => m.Version)
        .ToArray();

    var duplicateVersions = migrations
        .GroupBy(static m => m.Version)
        .FirstOrDefault(static g => g.Count() > 1);

    if (duplicateVersions is not null)
    {
        throw new InvalidOperationException(
            $"Duplicate migration version '{duplicateVersions.Key}' found in multiple files: {string.Join(", ", duplicateVersions.Select(m => m.FileName))}");
    }

    return migrations;
}
static MigrationFile ParseMigrationVersionOrThrow(string filePath)
{
    var fileName = Path.GetFileName(filePath);
    var split = fileName.Split('_', StringSplitOptions.RemoveEmptyEntries);
    if (split.Length < 2 || !long.TryParse(split[0], out var version) || Path.GetExtension(fileName) != ".sql")
    {
        throw new FormatException(
            $"Migration name should follow format {{version}}_{{name}}.sql, where version is number. {fileName} provided");
    }

    return new(version, filePath, fileName);
}