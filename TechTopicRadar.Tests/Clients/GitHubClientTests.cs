using System.Net;
using Microsoft.Extensions.Options;
using TechTopicRadar.Api.Clients.GitHub;
using TechTopicRadar.Api.Models;
using TechTopicRadar.Tests.Fakes;

namespace TechTopicRadar.Tests.Clients;

public class GitHubClientTests
{
    [Fact]
    public async Task FetchAsync_MapsTheSampleResponse()
    {
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, SampleFile.Read("github-search.json"));
        var client = CreateClient(handler);

        var items = await client.FetchAsync("docker", CancellationToken.None);

        string[] expectedTitles = ["ohmyzsh/ohmyzsh", "dockur/windows", "docker/compose"];
        Assert.Equal(expectedTitles, items.Select(item => item.Title));

        var compose = items[2];
        Assert.Equal("GitHub", compose.Source);
        Assert.Equal(Category.Code, compose.Category);
        Assert.Equal("Define and run multi-container applications with Docker", compose.Description);
        Assert.Equal("https://github.com/docker/compose", compose.Url);
        Assert.Equal(new DateTimeOffset(2013, 12, 9, 11, 40, 58, TimeSpan.Zero), compose.Date);
        Assert.Equal(39201L, compose.Popularity);
        Assert.Equal(0, compose.Relevance);
    }

    [Fact]
    public async Task FetchAsync_ServerError_ThrowsHttpRequestException()
    {
        var client = CreateClient(new FakeHttpMessageHandler(HttpStatusCode.InternalServerError));

        var exception = await Assert.ThrowsAsync<HttpRequestException>(
            () => client.FetchAsync("docker", CancellationToken.None));

        Assert.Equal(HttpStatusCode.InternalServerError, exception.StatusCode);
    }

    private static GitHubClient CreateClient(FakeHttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.github.test/") };

        return new GitHubClient(httpClient, Options.Create(new GitHubOptions()));
    }
}
