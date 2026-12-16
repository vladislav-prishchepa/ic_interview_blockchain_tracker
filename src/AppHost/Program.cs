using System.Globalization;

var builder = DistributedApplication.CreateBuilder(args);

var dbName = "ic_blockchain_tracker";
var pgPort = 15432;

var pgPassword = builder.AddParameter(
    "pg-password",
    "e3cce466261f4e50b48b1e91c11af36b",
    secret: true);
var pgDatabase = builder.AddParameter(
    "pg-database-name",
    "ic_blockchain_tracker");

var postgres = builder
    .AddPostgres(
        "postgres",
        port: pgPort,
        password: pgPassword)
    .WithDataVolume();

var database = postgres
    .AddDatabase("pg-database", databaseName: dbName);

var migrator = builder
    .AddDotnetProject(
        "migrator",
        "../DbMigrator/DbMigrator.csproj")
    .WithReference(database)
    .WaitFor(database);

builder
    .AddDotnetProject(
        "service",
        "../Service/Service.csproj",
        static options => options.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(5000, 5000, "application", isProxied: false)
    .WithHttpEndpoint(5002, 5002, "management", isProxied: false)
    .WithExternalHttpEndpoints()
    .WithEnvironment("Platform__PostgreSql__Primary__Port", pgPort.ToString(CultureInfo.InvariantCulture))
    .WithEnvironment("Platform__PostgreSql__Primary__Password", pgPassword)
    .WithEnvironment("Platform__PostgreSql__Primary__Database", pgDatabase)
    .WithReference(database)
    .WaitFor(database)
    .WaitForCompletion(migrator);

builder.Build().Run();
