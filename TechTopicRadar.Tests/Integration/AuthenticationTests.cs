using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using NSubstitute;
using TechTopicRadar.Api.Models;
using TechTopicRadar.Tests.Fakes;

namespace TechTopicRadar.Tests.Integration;

public class AuthenticationTests
{
    [Theory]
    [InlineData("/api/aggregation?topic=docker")]
    [InlineData("/api/statistics")]
    public async Task WithoutAToken_Returns401(string url)
    {
        var client = TestData.ClientReturning("GitHub", TestData.Item());
        using var factory = new TestApiFactory(client);
        using var http = factory.CreateClient();

        using var response = await http.GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Bearer", Assert.Single(response.Headers.WwwAuthenticate).Scheme);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(401, body.GetProperty("status").GetInt32());
        Assert.Equal("Unauthorized", body.GetProperty("title").GetString());

        await client.DidNotReceive().FetchAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("/api/aggregation?topic=docker")]
    [InlineData("/api/statistics")]
    public async Task WithAValidToken_Returns200(string url)
    {
        using var factory = new TestApiFactory(TestData.ClientReturning("GitHub", TestData.Item()));
        using var http = await factory.CreateAuthenticatedClientAsync();

        using var response = await http.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task WrongCredentials_Return401(bool rightUsername, bool rightPassword)
    {
        using var factory = new TestApiFactory();
        using var http = factory.CreateClient();
        var credentials = new TokenRequest
        {
            Username = rightUsername ? factory.DemoUsername : "someone-else",
            Password = rightPassword ? factory.DemoPassword : factory.DemoPassword + "x"
        };

        using var response = await http.PostAsJsonAsync("/api/auth/token", credentials);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var text = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("accessToken", text);
        Assert.DoesNotContain(credentials.Username, text);
        Assert.DoesNotContain(credentials.Password, text);

        var body = JsonSerializer.Deserialize<JsonElement>(text);
        Assert.Equal(401, body.GetProperty("status").GetInt32());
        Assert.Equal("Invalid username or password", body.GetProperty("title").GetString());
    }
}
