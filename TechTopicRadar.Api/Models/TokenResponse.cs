namespace TechTopicRadar.Api.Models;

/// <summary>
/// A freshly issued access token.
/// </summary>
/// <param name="AccessToken">The token. Send it as "Authorization: Bearer {token}" with every other request.</param>
/// <param name="ExpiresAt">The moment the token stops being accepted.</param>
public record TokenResponse(string AccessToken, DateTimeOffset ExpiresAt);
