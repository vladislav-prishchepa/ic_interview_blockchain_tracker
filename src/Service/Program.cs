using System.Numerics;
using IC.Interview.BlockchainTracker.Infrastructure;
using IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;
using IC.Interview.BlockchainTracker.Service.BlockCypher;
using IC.Interview.BlockchainTracker.Service.Models;
using IC.Interview.BlockchainTracker.Service.Observability;
using IC.Interview.BlockchainTracker.Service.Services;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.UsePlatform();
builder.UsePostgreSql();

builder.Services.AddSingleton<IApplicationMetrics, ApplicationMetrics>();
builder.AddBlockCypherTracking();

builder.Services.AddSingleton<IBlockchainManualTracker, BlockchainManualTracker>();
builder.Services.AddSingleton<IBlockchainHistoryProvider, BlockchainHistoryProvider>();
builder.Services.AddHostedService<ObservableMetricsPublisher>();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "IC blockchain tracker API",
        Version = "1.0"
    });
    options.MapType<ChainId>(() => new OpenApiSchema
    {
        Type = JsonSchemaType.String
    });
    options.MapType<BlockHash>(() => new OpenApiSchema
    {
        Type = JsonSchemaType.String
    });
    options.MapType<BlockHeight>(() => new OpenApiSchema
    {
        Type = JsonSchemaType.Integer
    });
    options.MapType<BigInteger>(() => new OpenApiSchema
    {
        Type = JsonSchemaType.Integer
    });
});

using var app = builder.Build();

app.ConfigureApplicationEndpoints(static endpoints =>
{
    endpoints.MapDefaultControllerRoute();
});

app.Run();
