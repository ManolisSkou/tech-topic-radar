using System.ComponentModel.DataAnnotations;

namespace TechTopicRadar.Api.Services;

public class TokenRateLimitOptions
{
    public const string SectionName = "TokenRateLimit";

    public const string PolicyName = "token";

    [Range(1, int.MaxValue)]
    public int PermitLimit { get; set; } = 5;

    [Range(1, 86400)]
    public int WindowSeconds { get; set; } = 60;
}
