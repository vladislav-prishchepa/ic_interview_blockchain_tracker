using System.ComponentModel.DataAnnotations;

namespace IC.Interview.BlockchainTracker.Infrastructure.Options;

public sealed class PlatformServiceOptions
{
    [Required(AllowEmptyStrings = false)]
    public required string Name { get; set; }
}
