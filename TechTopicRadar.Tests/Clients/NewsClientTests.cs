using System.Net;
using Microsoft.Extensions.Options;
using TechTopicRadar.Api.Clients.News;
using TechTopicRadar.Api.Models;
using TechTopicRadar.Tests.Fakes;

namespace TechTopicRadar.Tests.Clients;

public class NewsClientTests
{
    [Fact]
    public async Task FetchAsync_MapsTheSampleResponseAndSkipsRemovedArticles()
    {
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, SampleFile.Read("news-everything.json"));
        var client = CreateClient(handler);

        var items = await client.FetchAsync("docker", CancellationToken.None);

        string[] expectedTitles =
        [
            "Five ways to shrink your Docker images",
            "Why Docker image scanning belongs in every pipeline",
            "Kubernetes or Docker Swarm: choosing an orchestrator for a small team"
        ];
        Assert.Equal(expectedTitles, items.Select(item => item.Title));

        var first = items[0];
        Assert.Equal("News", first.Source);
        Assert.Equal(Category.News, first.Category);
        Assert.Equal(
            "Smaller images build faster and start sooner. Five habits that make the difference.",
            first.Description);
        Assert.Equal("https://example.com/news/shrink-docker-images", first.Url);
        Assert.Equal(new DateTimeOffset(2026, 12, 13, 9, 30, 0, TimeSpan.Zero), first.Date);
        Assert.Null(first.Popularity);
        Assert.Equal(0, first.Relevance);

        Assert.Null(items[1].Description);
    }

    [Fact]
    public async Task FetchAsync_Unauthorized_ThrowsHttpRequestException()
    {
        var client = CreateClient(new FakeHttpMessageHandler(HttpStatusCode.Unauthorized));

        var exception = await Assert.ThrowsAsync<HttpRequestException>(
            () => client.FetchAsync("docker", CancellationToken.None));

        Assert.Equal(HttpStatusCode.Unauthorized, exception.StatusCode);
    }

    private static NewsClient CreateClient(FakeHttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://newsapi.test/v2/") };
        var options = Options.Create(new NewsOptions { ApiKey = "test-key" });

        return new NewsClient(httpClient, options);
    }
}
