using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace TechTopicRadar.Api.Services;

public class JwtOptions : IValidatableObject
{
    public const string SectionName = "Jwt";

    // HMAC-SHA256 needs a key of at least 256 bits.
    public const int MinimumSigningKeyBytes = 32;

    [Required]
    public string Issuer { get; set; } = "";

    [Required]
    public string Audience { get; set; } = "";

    public string SigningKey { get; set; } = "";

    [Range(1, 1440)]
    public int TokenLifetimeMinutes { get; set; } = 60;

    public SymmetricSecurityKey CreateSigningKey() => new(Encoding.UTF8.GetBytes(SigningKey));

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SigningKey is null || Encoding.UTF8.GetByteCount(SigningKey) < MinimumSigningKeyBytes)
        {
            yield return new ValidationResult(
                $"Jwt:SigningKey is missing or shorter than {MinimumSigningKeyBytes} bytes. Set it as a user secret " +
                "(dotnet user-secrets set \"Jwt:SigningKey\" \"<at least 32 characters>\") " +
                "or as the environment variable Jwt__SigningKey.",
                [nameof(SigningKey)]);
        }
    }
}
