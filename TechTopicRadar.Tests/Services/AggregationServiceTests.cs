using System.Net;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using TechTopicRadar.Api.Clients;
using TechTopicRadar.Api.Models;
using TechTopicRadar.Api.Services;
using TechTopicRadar.Tests.Fakes;

namespace TechTopicRadar.Tests.Services;

public sealed class AggregationServiceTests : IDisposable
{
    private static readonly AggregationQuery DockerQuery = new() { Topic = "docker" };

    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 13, 10, 0, 0, TimeSpan.Zero));
    private readonly FakeLogger<SourceFetcher> _logger = new();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions { SizeLimit = 1000 });

    public void Dispose() => _cache.Dispose();

    [Fact]
    public async Task CallsAllSourcesInParallel()
    {
        var started = 0;
        var allStarted = new TaskCompletionSource();

        // A stand-in answers only once all three were called, so a sequential service would hang here.
        async Task<IReadOnlyList<AggregatedItem>> AnswerOnceAllHaveStarted()
        {
            if (Interlocked.Increment(ref started) == 3)
            {
                allStarted.SetResult();
            }

            await allStarted.Task;

            return [TestData.Item()];
        }

        IExternalApiClient CreateWaitingClient(string name)
        {
            var client = Substitute.For<IExternalApiClient>();
            client.Name.Returns(name);
            client.IsConfigured.Returns(true);
            client.FetchAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(_ => AnswerOnceAllHaveStarted());

            return client;
        }

        var service = CreateService(
            CreateWaitingClient("GitHub"),
            CreateWaitingClient("HackerNews"),
            CreateWaitingClient("News"));

        var response = await service
            .AggregateAsync(DockerQuery, CancellationToken.None)
            .WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(3, response.Items.Count);
    }

    [Fact]
    public async Task AllSourcesSucceed_CombinesTheirItems()
    {
        var service = CreateService(
            TestData.ClientReturning("GitHub", TestData.Item("moby/moby"), TestData.Item("docker/compose")),
            TestData.ClientReturning("HackerNews", TestData.Item("Docker 1.0", source: "HackerNews")));

        var response = await service.AggregateAsync(DockerQuery, CancellationToken.None);

        Assert.Equal(3, response.Items.Count);
        Assert.Equal(3, response.TotalCount);

        SourceStatus[] expectedSources =
        [
            new("GitHub", SourceState.Live, ItemCount: 2, DurationMs: 0, Error: null),
            new("HackerNews", SourceState.Live, ItemCount: 1, DurationMs: 0, Error: null)
        ];
        Assert.Equal(expectedSources, response.Sources);
        Assert.Equal(_clock.GetUtcNow(), response.GeneratedAt);
    }

    [Fact]
    public async Task OneSourceFails_TheOthersAreStillReturned()
    {
        var service = CreateService(
            TestData.ClientReturning("GitHub", TestData.Item("moby/moby")),
            TestData.ClientThrowing("HackerNews", new HttpRequestException("Server error", null, HttpStatusCode.BadGateway)),
            TestData.ClientReturning("News", TestData.Item("Docker news", source: "News")));

        var response = await service.AggregateAsync(DockerQuery, CancellationToken.None);

        string[] expectedTitles = ["moby/moby", "Docker news"];
        Assert.Equal(expectedTitles, response.Items.Select(item => item.Title));

        SourceStatus[] expectedSources =
        [
            new("GitHub", SourceState.Live, ItemCount: 1, DurationMs: 0, Error: null),
            new("HackerNews", SourceState.Failed, ItemCount: 0, DurationMs: 0, Error: "HTTP 502"),
            new("News", SourceState.Live, ItemCount: 1, DurationMs: 0, Error: null)
        ];
        Assert.Equal(expectedSources, response.Sources);
    }

    [Fact]
    public async Task FailingSource_FallsBackToItsStaleCopy()
    {
        var unavailable = new HttpRequestException("Unavailable", null, HttpStatusCode.ServiceUnavailable);
        var client = TestData.ClientReturningThenThrowing(
            "GitHub", unavailable, TestData.Item("moby/moby"), TestData.Item("docker/compose"));
        var service = CreateService(client);

        var first = await service.AggregateAsync(DockerQuery, CancellationToken.None);
        _clock.Advance(TimeSpan.FromMinutes(6));
        var second = await service.AggregateAsync(DockerQuery, CancellationToken.None);

        Assert.Equal(
            new SourceStatus("GitHub", SourceState.Stale, ItemCount: 2, DurationMs: 0, Error: "HTTP 503"),
            Assert.Single(second.Sources));
        Assert.Equal(first.Items, second.Items);

        var entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Same(unavailable, entry.Exception);
    }

    [Fact]
    public async Task SecondIdenticalRequest_IsServedFromTheCache()
    {
        var client = TestData.ClientReturning("GitHub", TestData.Item("moby/moby"), TestData.Item("docker/compose"));
        var service = CreateService(client);

        var first = await service.AggregateAsync(DockerQuery, CancellationToken.None);
        var second = await service.AggregateAsync(DockerQuery, CancellationToken.None);

        Assert.Equal(SourceState.Live, Assert.Single(first.Sources).Status);
        Assert.Equal(
            new SourceStatus("GitHub", SourceState.Cached, ItemCount: 2, DurationMs: 0, Error: null),
            Assert.Single(second.Sources));
        Assert.Equal(first.Items, second.Items);

        await client.Received(1).FetchAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(4, 59, SourceState.Cached, 1)]
    [InlineData(5, 0, SourceState.Live, 2)]
    public async Task FreshCopy_ExpiresAfterFiveMinutes(int minutes, int seconds, SourceState expectedState, int expectedCalls)
    {
        var client = TestData.ClientReturning("GitHub", TestData.Item());
        var service = CreateService(client);

        await service.AggregateAsync(DockerQuery, CancellationToken.None);
        _clock.Advance(new TimeSpan(0, minutes, seconds));
        var second = await service.AggregateAsync(DockerQuery, CancellationToken.None);

        Assert.Equal(expectedState, Assert.Single(second.Sources).Status);
        await client.Received(expectedCalls).FetchAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    private AggregationService CreateService(params IExternalApiClient[] clients)
    {
        var sourceFetcher = new SourceFetcher(_cache, Options.Create(new CacheSettings()), _clock, _logger);

        return new AggregationService(clients, sourceFetcher, _clock);
    }
}
