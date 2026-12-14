using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TechTopicRadar.Api.Models;
using TechTopicRadar.Api.Services;

namespace TechTopicRadar.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly ITokenService _tokenService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(ITokenService tokenService, ILogger<AuthController> logger)
    {
        _tokenService = tokenService;
        _logger = logger;
    }

    /// <summary>
    /// Exchanges the demo user's name and password for an access token.
    /// </summary>
    /// <remarks>
    /// Send the token with every other request as "Authorization: Bearer {accessToken}".
    /// One client address may ask a few times per minute only; after that the answer is 429.
    /// </remarks>
    /// <param name="request">The username and the password.</param>
    /// <response code="200">The token and the moment it expires.</response>
    /// <response code="400">The username or the password is missing.</response>
    /// <response code="401">The username or the password is wrong.</response>
    /// <response code="429">Too many token requests from this client. Try again in a minute.</response>
    [HttpPost("token")]
    [AllowAnonymous]
    [EnableRateLimiting(TokenRateLimitOptions.PolicyName)]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public ActionResult<TokenResponse> CreateToken([FromBody] TokenRequest request)
    {
        var token = _tokenService.CreateToken(request.Username, request.Password);

        if (token is null)
        {
            // The name is not logged either: a mistyped password often ends up in the name field.
            _logger.LogWarning("A token request with wrong credentials was rejected");

            // One response for a wrong name and a wrong password, so it does not reveal which was right.
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid username or password");
        }

        return Ok(token);
    }
}
