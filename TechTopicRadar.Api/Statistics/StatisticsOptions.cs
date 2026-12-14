using System.ComponentModel.DataAnnotations;

namespace TechTopicRadar.Api.Statistics;

public class StatisticsOptions : IValidatableObject
{
    public const string SectionName = "Statistics";

    [Range(1, int.MaxValue)]
    public int FastThresholdMs { get; set; } = 100;

    public int SlowThresholdMs { get; set; } = 200;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SlowThresholdMs < FastThresholdMs)
        {
            yield return new ValidationResult(
                "Statistics:SlowThresholdMs must not be smaller than Statistics:FastThresholdMs.",
                [nameof(SlowThresholdMs)]);
        }
    }
}
