using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Polly.Timeout;
using TechTopicRadar.Api.Clients.GitHub;
using TechTopicRadar.Api.Infrastructure;
using TechTopicRadar.Api.Statistics;
using TechTopicRadar.Tests.Fakes;

namespace TechTopicRadar.Tests.Infrastructure;

public class ResilienceTests
{
    private const string NoBody = "";

    [Fact]
    public async Task ServerErrorThenSuccess_SucceedsThroughARetry()
    {
        var handler = new SequenceHttpMessageHandler(
            (HttpStatusCode.ServiceUnavailable, NoBody),
            (HttpStatusCode.OK, SampleFile.Read("github-search.json")));
        using var provider = BuildProvider(handler, maxRetries: 2);
        var client = provider.GetRequiredService<GitHubClient>();

        var items = await client.FetchAsync("docker", CancellationToken.None);

        Assert.Equal(3, items.Count);
        Assert.Equal(2, handler.RequestCount);
    }

    [Fact]
    public async Task ClientError_IsNotRetried()
    {
        var handler = new SequenceHttpMessageHandler((HttpStatusCode.Unauthorized, NoBody));
        using var provider = BuildProvider(handler, maxRetries: 2);
        var client = provider.GetRequiredService<GitHubClient>();

        var exception = await Assert.ThrowsAsync<HttpRequestException>(
            () => client.FetchAsync("docker", CancellationToken.None));

        Assert.Equal(HttpStatusCode.Unauthorized, exception.StatusCode);
        Assert.Equal(1, handler.RequestCount);
    }

    [Fact]
    public async Task EveryAttemptTooSlow_FailsWithATimeout()
    {
        var handler = new NeverAnsweringHandler();
        using var provider = BuildProvider(handler, maxRetries: 1, attemptTimeout: "00:00:00.02");
        var client = provider.GetRequiredService<GitHubClient>();

        await Assert.ThrowsAsync<TimeoutRejectedException>(
            () => client.FetchAsync("docker", CancellationToken.None));

        Assert.Equal(2, handler.RequestCount);
    }

    // The real GitHub client on its real registration; only the network is replaced.
    private static ServiceProvider BuildProvider(HttpMessageHandler handler, int maxRetries, string? attemptTimeout = null)
    {
        const string section = "ExternalApis:GitHub:Resilience:";

        var settings = new Dictionary<string, string?>
        {
            ["ExternalApis:GitHub:BaseUrl"] = "https://api.github.test/",
            [section + "Retry:MaxRetryAttempts"] = maxRetries.ToString(),
            // A 1 ms delay, so no test waits for a retry.
            [section + "Retry:Delay"] = "00:00:00.001"
        };

        if (attemptTimeout is not null)
        {
            settings[section + "AttemptTimeout:Timeout"] = attemptTimeout;
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        var services = new ServiceCollection();
        services.AddExternalApi<GitHubClient, GitHubOptions>(configuration, GitHubClient.ApiName);

        // The timing handler that AddExternalApi puts on the HttpClient needs these two.
        services.AddSingleton(Substitute.For<IStatisticsService>());
        services.AddSingleton(TimeProvider.System);

        services.AddHttpClient(GitHubClient.ApiName).ConfigurePrimaryHttpMessageHandler(() => handler);

        return services.BuildServiceProvider();
    }

    private sealed class NeverAnsweringHandler : HttpMessageHandler
    {
        private int _requestCount;

        public int RequestCount => _requestCount;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _requestCount);

            await Task.Delay(Timeout.Infinite, cancellationToken);

            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }
}
