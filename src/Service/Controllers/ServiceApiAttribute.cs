using Microsoft.AspNetCore.Mvc.Filters;

namespace IC.Interview.BlockchainTracker.Service.Controllers;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class ServiceApiAttribute : Attribute, IFilterFactory
{
    public IFilterMetadata CreateInstance(IServiceProvider serviceProvider) => ActivatorUtilities.CreateInstance<ServiceApiFilter>(serviceProvider);
    public bool IsReusable => true;
}
