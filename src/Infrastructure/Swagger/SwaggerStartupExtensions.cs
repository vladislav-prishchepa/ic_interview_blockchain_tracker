using Microsoft.Extensions.DependencyInjection;

namespace IC.Interview.BlockchainTracker.Infrastructure.Swagger;

internal static class SwaggerStartupExtensions
{
    extension(IServiceCollection services)
    {
        public void ConfigurePlatformSwagger()
        {
            services.ConfigureSwaggerGen(static options =>
            {
                options.EnableAnnotations();
                options.DocumentFilter<SwaggerServersDocumentFilter>();

                // require explicit group names
                options.DocInclusionPredicate(static (doc, apiDescription) => apiDescription.GroupName == doc);
            });
        }
    }
}
