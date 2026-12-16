using System.ComponentModel.DataAnnotations;

namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

public sealed class PlatformPostgreSqlOptions : IValidatableObject
{
    public required PlatformPostgreSqlConnectionSettings Primary { get; set; }
    public PlatformPostgreSqlConnectionSettings? Replica { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Replica is not null)
        {
            if (!string.Equals(Replica.Database, Primary.Database, StringComparison.Ordinal))
            {
                yield return new ValidationResult(
                    "Replica database must match primary database.",
                    [nameof(Replica), nameof(Primary)]);
            }
        }
    }
}
