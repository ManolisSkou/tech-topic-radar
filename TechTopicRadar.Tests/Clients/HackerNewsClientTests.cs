using System.Net;
using TechTopicRadar.Api.Clients.HackerNews;
using TechTopicRadar.Api.Models;
using TechTopicRadar.Tests.Fakes;

namespace TechTopicRadar.Tests.Clients;

public class HackerNewsClientTests
{
    [Fact]
    public async Task FetchAsync_MapsTheSampleResponse()
    {
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, SampleFile.Read("hackernews-search.json"));
        var client = CreateClient(handler);

        var items = await client.FetchAsync("docker", CancellationToken.None);

        string[] expectedTitles =
        [
            "Docker cannot be downloaded without logging into Docker Store",
            "Tell HN: Docker pull fails in Spain due to football Cloudflare block",
            "Docker 1.0"
        ];
        Assert.Equal(expectedTitles, items.Select(item => item.Title));

        var first = items[0];
        Assert.Equal("HackerNews", first.Source);
        Assert.Equal(Category.Discussion, first.Category);
        Assert.Null(first.Description);
        Assert.Equal("https://github.com/docker/docker.github.io/issues/6910", first.Url);
        Assert.Equal(new DateTimeOffset(2018, 8, 20, 23, 3, 22, TimeSpan.Zero), first.Date);
        Assert.Equal(1620L, first.Popularity);
        Assert.Equal(0, first.Relevance);

        // The second story has no "url" in the sample.
        Assert.Equal("https://news.ycombinator.com/item?id=47738883", items[1].Url);
    }

    [Fact]
    public async Task FetchAsync_ServerError_ThrowsHttpRequestException()
    {
        var client = CreateClient(new FakeHttpMessageHandler(HttpStatusCode.InternalServerError));

        var exception = await Assert.ThrowsAsync<HttpRequestException>(
            () => client.FetchAsync("docker", CancellationToken.None));

        Assert.Equal(HttpStatusCode.InternalServerError, exception.StatusCode);
    }

    private static HackerNewsClient CreateClient(FakeHttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://hn.algolia.test/api/v1/") };

        return new HackerNewsClient(httpClient);
    }
}
