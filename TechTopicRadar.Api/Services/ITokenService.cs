using TechTopicRadar.Api.Models;

namespace TechTopicRadar.Api.Services;

public interface ITokenService
{
    TokenResponse? CreateToken(string username, string password);
}
