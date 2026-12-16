using System.ComponentModel.DataAnnotations;

namespace IC.Interview.BlockchainTracker.Infrastructure.Options;

public sealed class PlatformPortsOptions : IValidatableObject
{
    [Range(1, 65535)]
    public required int ApplicationPort { get; set; } = 5000;

    [Range(1, 65535)]
    public required int ManagementPort { get; set; } = 5002;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ApplicationPort == ManagementPort)
        {
            yield return new(
                "Application and Management ports cannot be the same.",
                [nameof(ApplicationPort), nameof(ManagementPort)]);
        }
    }
}
