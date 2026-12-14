using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using TechTopicRadar.Api.Clients;
using TechTopicRadar.Api.Models;
using TechTopicRadar.Tests.Fakes;

namespace TechTopicRadar.Tests.Integration;

public class TestApiFactory : WebApplicationFactory<Program>
{
    private readonly IExternalApiClient[] _clients;
    private readonly string _signingKey = TestData.NewSecret();

    public TestApiFactory(params IExternalApiClient[] clients)
    {
        _clients = clients;
    }

    public string DemoUsername { get; } = "demo";

    public string DemoPassword { get; } = TestData.NewSecret();

    public async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        var client = CreateClient();

        var credentials = new TokenRequest { Username = DemoUsername, Password = DemoPassword };
        using var response = await client.PostAsJsonAsync("/api/auth/token", credentials);
        response.EnsureSuccessStatusCode();

        var token = await response.Content.ReadFromJsonAsync<TokenResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);

        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Tests make sources fail on purpose, and the application's log lines would bury the test result.
        builder.ConfigureLogging(logging => logging.ClearProviders());

        // Added after every other configuration source, so these values win over user secrets.
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SigningKey"] = _signingKey,
                ["DemoUser:Username"] = DemoUsername,
                ["DemoUser:Password"] = DemoPassword
            }));

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IExternalApiClient>();

            foreach (var client in _clients)
            {
                services.AddSingleton(client);
            }
        });
    }
}
