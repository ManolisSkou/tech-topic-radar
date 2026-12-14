using System.ComponentModel.DataAnnotations;

namespace TechTopicRadar.Api.Services;

public class DemoUserOptions : IValidatableObject
{
    public const string SectionName = "DemoUser";

    [Required]
    public string Username { get; set; } = "";

    public string Password { get; set; } = "";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Password))
        {
            yield return new ValidationResult(
                "DemoUser:Password is missing. Set it as a user secret " +
                "(dotnet user-secrets set \"DemoUser:Password\" \"<a password>\") " +
                "or as the environment variable DemoUser__Password.",
                [nameof(Password)]);
        }
    }
}
