using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TechTopicRadar.Api.Models;
using TechTopicRadar.Tests.Fakes;

namespace TechTopicRadar.Tests.Integration;

public class AggregationEndpointTests
{
    private static readonly DateTimeOffset Dec11 = new(2026, 12, 11, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Dec12 = new(2026, 12, 12, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Dec13 = new(2026, 12, 13, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task HappyPath_Returns200WithTheCombinedList()
    {
        using var factory = new TestApiFactory(
            TestData.ClientReturning("GitHub",
                TestData.Item("moby/moby", "GitHub", Category.Code, "The engine behind Docker", Dec11, popularity: 70000)),
            TestData.ClientReturning("HackerNews",
                TestData.Item("Docker 1.0", "HackerNews", Category.Discussion, date: Dec12, popularity: 709)),
            TestData.ClientReturning("News",
                TestData.Item("Docker images, smaller", "News", Category.News, "Five habits.", Dec13)));
        using var http = await factory.CreateAuthenticatedClientAsync();

        using var response = await http.GetAsync("/api/aggregation?topic=docker");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        string?[] expectedTitles = ["Docker images, smaller", "Docker 1.0", "moby/moby"];
        Assert.Equal(expectedTitles, body.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("title").GetString()));
        Assert.Equal(3, body.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, body.GetProperty("page").GetInt32());
        Assert.Equal(20, body.GetProperty("pageSize").GetInt32());
        Assert.True(body.TryGetProperty("generatedAt", out _));

        var repository = body.GetProperty("items")[2];
        Assert.Equal("GitHub", repository.GetProperty("source").GetString());
        Assert.Equal("Code", repository.GetProperty("category").GetString());
        Assert.Equal("The engine behind Docker", repository.GetProperty("description").GetString());
        Assert.Equal(70000, repository.GetProperty("popularity").GetInt64());

        // The topic is only in the description, which counts half.
        Assert.Equal(0.5, repository.GetProperty("relevance").GetDouble());

        var sources = body.GetProperty("sources").EnumerateArray().ToList();
        string?[] expectedNames = ["GitHub", "HackerNews", "News"];
        Assert.Equal(expectedNames, sources.Select(source => source.GetProperty("name").GetString()));
        Assert.All(sources, source => Assert.Equal("Live", source.GetProperty("status").GetString()));
        Assert.All(sources, source => Assert.Equal(1, source.GetProperty("itemCount").GetInt32()));
    }

    [Theory]
    [InlineData("", "topic")]
    [InlineData("topic=d", "topic")]
    [InlineData("topic=%20%20%20", "topic")]
    [InlineData("topic=docker&category=Foo", "category")]
    [InlineData("topic=docker&category=7", "category")]
    [InlineData("topic=docker&sortBy=Nope", "sortBy")]
    [InlineData("topic=docker&from=yesterday", "from")]
    [InlineData("topic=docker&from=2026-12-14&to=2026-12-13", "from", "to")]
    [InlineData("topic=docker&page=0", "page")]
    [InlineData("topic=docker&pageSize=101", "pageSize")]
    public async Task InvalidInput_Returns400NamingTheParameters(string queryString, params string[] expectedErrorKeys)
    {
        using var factory = new TestApiFactory(TestData.ClientReturning("GitHub", TestData.Item()));
        using var http = await factory.CreateAuthenticatedClientAsync();

        using var response = await http.GetAsync($"/api/aggregation?{queryString}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var errorKeys = body.GetProperty("errors").EnumerateObject().Select(error => error.Name);
        Assert.Equal(expectedErrorKeys, errorKeys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task AllSourcesFailedOrNotConfigured_Returns503WithTheSourceStatuses()
    {
        using var factory = new TestApiFactory(
            TestData.ClientThrowing("GitHub", new HttpRequestException("Could not reach internal-host:8080")),
            TestData.ClientThrowing("HackerNews", new TaskCanceledException("The request timed out.")),
            TestData.ClientNotConfigured("News"));
        using var http = await factory.CreateAuthenticatedClientAsync();

        using var response = await http.GetAsync("/api/aggregation?topic=docker");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var text = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("internal-host", text);

        var body = JsonSerializer.Deserialize<JsonElement>(text);
        Assert.True(body.TryGetProperty("type", out _));
        Assert.True(body.TryGetProperty("traceId", out _));
        Assert.False(body.TryGetProperty("items", out _));

        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        jsonOptions.Converters.Add(new JsonStringEnumConverter());

        var problem = JsonSerializer.Deserialize<SourcesUnavailableProblemDetails>(text, jsonOptions);

        Assert.NotNull(problem);
        Assert.Equal(503, problem.Status);
        Assert.Equal("No source is available", problem.Title);

        string[] expectedNames = ["GitHub", "HackerNews", "News"];
        SourceState[] expectedStates = [SourceState.Failed, SourceState.Failed, SourceState.NotConfigured];
        string?[] expectedErrors = ["Network error", "Timeout", "API key not configured"];
        Assert.Equal(expectedNames, problem.Sources.Select(source => source.Name));
        Assert.Equal(expectedStates, problem.Sources.Select(source => source.Status));
        Assert.Equal(expectedErrors, problem.Sources.Select(source => source.Error));
    }
}
