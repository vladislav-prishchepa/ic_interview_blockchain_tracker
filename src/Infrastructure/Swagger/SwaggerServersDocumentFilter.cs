using IC.Interview.BlockchainTracker.Infrastructure.Options;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace IC.Interview.BlockchainTracker.Infrastructure.Swagger;

internal sealed class SwaggerServersDocumentFilter : IDocumentFilter
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly int _applicationPort;

    public SwaggerServersDocumentFilter(
        IOptions<PlatformPortsOptions> portOptions,
        IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
        _applicationPort = portOptions.Value.ApplicationPort;
    }

    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
    {
        var servers = new List<OpenApiServer>();

        OpenApiServer? resolvedByRequest = null;
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext is not null)
        {
            resolvedByRequest = new OpenApiServer
            {
                Url = $"http://{httpContext.Request.Host.Host}:{_applicationPort}",
                Description = "resolved by request"
            };
        }

        if (resolvedByRequest is not null)
        {
            servers.Add(resolvedByRequest);
        }

        swaggerDoc.Servers = servers;
    }
}
