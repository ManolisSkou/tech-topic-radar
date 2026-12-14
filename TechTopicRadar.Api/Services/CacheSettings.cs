using System.ComponentModel.DataAnnotations;

namespace TechTopicRadar.Api.Services;

public class CacheSettings : IValidatableObject
{
    public const string SectionName = "Cache";

    public TimeSpan FreshDuration { get; set; } = TimeSpan.FromMinutes(5);

    public TimeSpan StaleDuration { get; set; } = TimeSpan.FromHours(24);

    [Range(1, int.MaxValue)]
    public int SizeLimit { get; set; } = 1000;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (FreshDuration <= TimeSpan.Zero)
        {
            yield return new ValidationResult(
                "Cache:FreshDuration must be longer than zero.",
                [nameof(FreshDuration)]);
        }

        // A fallback copy that disappears before the fresh copy does would never be used.
        if (StaleDuration < FreshDuration)
        {
            yield return new ValidationResult(
                "Cache:StaleDuration must not be shorter than Cache:FreshDuration.",
                [nameof(StaleDuration)]);
        }
    }
}
