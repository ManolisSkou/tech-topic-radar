using System.Security.Cryptography;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TechTopicRadar.Api.Clients;
using TechTopicRadar.Api.Models;

namespace TechTopicRadar.Tests.Fakes;

public static class TestData
{
    private static readonly DateTimeOffset DefaultDate = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    // Tests make up their secrets at runtime, so none is written in the repository.
    public static string NewSecret() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

    // The default description mentions "docker", so an item with any title survives a search for it.
    public static AggregatedItem Item(
        string title = "Docker tips",
        string source = "GitHub",
        Category category = Category.Code,
        string? description = "Something about Docker",
        DateTimeOffset? date = null,
        long? popularity = null)
    {
        return new AggregatedItem(
            Source: source,
            Category: category,
            Title: title,
            Description: description,
            Url: "https://example.com/item",
            Date: date ?? DefaultDate,
            Popularity: popularity,
            Relevance: 0);
    }

    public static IExternalApiClient ClientReturning(string name, params AggregatedItem[] items)
    {
        IReadOnlyList<AggregatedItem> result = items;

        var client = CreateClient(name, isConfigured: true);
        client.FetchAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(result);

        return client;
    }

    public static IExternalApiClient ClientThrowing(string name, Exception exception)
    {
        var client = CreateClient(name, isConfigured: true);
        client.FetchAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        return client;
    }

    public static IExternalApiClient ClientReturningThenThrowing(
        string name,
        Exception exception,
        params AggregatedItem[] items)
    {
        IReadOnlyList<AggregatedItem> result = items;

        var client = CreateClient(name, isConfigured: true);
        client.FetchAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(
            _ => Task.FromResult(result),
            _ => Task.FromException<IReadOnlyList<AggregatedItem>>(exception));

        return client;
    }

    public static IExternalApiClient ClientNotConfigured(string name)
    {
        var client = CreateClient(name, isConfigured: false);
        client.FetchAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Not configured."));

        return client;
    }

    private static IExternalApiClient CreateClient(string name, bool isConfigured)
    {
        var client = Substitute.For<IExternalApiClient>();
        client.Name.Returns(name);
        client.IsConfigured.Returns(isConfigured);

        return client;
    }
}
