using System.ComponentModel.DataAnnotations;

namespace TechTopicRadar.Api.Statistics;

public class PerformanceMonitorOptions : IValidatableObject
{
    public const string SectionName = "PerformanceMonitor";

    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(1);

    public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(5);

    [Range(1, 1000)]
    public int ThresholdPercent { get; set; } = 50;

    // The average of a few requests says little, so an API with fewer recent ones is not judged.
    [Range(1, int.MaxValue)]
    public int MinimumSamples { get; set; } = 5;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // The timer behind the monitor refuses a period of zero and one of more than about 49 days.
        if (Interval < TimeSpan.FromSeconds(1) || Interval > TimeSpan.FromDays(1))
        {
            yield return new ValidationResult(
                "PerformanceMonitor:Interval must be between one second and one day.",
                [nameof(Interval)]);
        }

        if (Window <= TimeSpan.Zero)
        {
            yield return new ValidationResult(
                "PerformanceMonitor:Window must be longer than zero.",
                [nameof(Window)]);
        }
    }
}
