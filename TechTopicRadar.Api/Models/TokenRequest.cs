using System.ComponentModel.DataAnnotations;

namespace TechTopicRadar.Api.Models;

/// <summary>
/// The body of POST /api/auth/token.
/// </summary>
public record TokenRequest
{
    /// <summary>
    /// The user's name.
    /// </summary>
    [Required]
    [StringLength(256)]
    public string Username { get; init; } = "";

    /// <summary>
    /// The user's password.
    /// </summary>
    [Required]
    [StringLength(256)]
    public string Password { get; init; } = "";
}
