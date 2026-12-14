using TechTopicRadar.Api.Models;
using TechTopicRadar.Api.Services;
using TechTopicRadar.Tests.Fakes;

namespace TechTopicRadar.Tests.Services;

public class ResultShaperTests
{
    [Fact]
    public void CategoryFilter_KeepsOnlyThatCategory()
    {
        var (items, _) = Shape(
            new AggregationQuery { Topic = "docker", Category = Category.News },
            TestData.Item("repository", category: Category.Code),
            TestData.Item("story", category: Category.Discussion),
            TestData.Item("article", category: Category.News));

        Assert.Equal("article", Assert.Single(items).Title);
    }

    [Fact]
    public void FromAndToFilters_AreInclusive()
    {
        var query = new AggregationQuery
        {
            Topic = "docker",
            From = new DateTime(2026, 12, 11, 8, 0, 0),
            To = new DateTime(2026, 12, 12, 8, 0, 0),
            Descending = false
        };

        var (items, _) = Shape(
            query,
            TestData.Item("one second before from", date: Utc(2026, 12, 11, 7, 59, 59)),
            TestData.Item("exactly at from", date: Utc(2026, 12, 11, 8, 0, 0)),
            TestData.Item("exactly at to", date: Utc(2026, 12, 12, 8, 0, 0)),
            TestData.Item("one second after to", date: Utc(2026, 12, 12, 8, 0, 1)));

        string[] expectedTitles = ["exactly at from", "exactly at to"];
        Assert.Equal(expectedTitles, items.Select(item => item.Title));
    }

    [Theory]
    [InlineData(true, new[] { "newest", "middle", "oldest" })]
    [InlineData(false, new[] { "oldest", "middle", "newest" })]
    public void SortByDate(bool descending, string[] expectedTitles)
    {
        var (items, _) = Shape(
            new AggregationQuery { Topic = "docker", Descending = descending },
            TestData.Item("middle", date: Utc(2026, 12, 11, 0, 0, 0)),
            TestData.Item("newest", date: Utc(2026, 12, 12, 0, 0, 0)),
            TestData.Item("oldest", date: Utc(2026, 12, 10, 0, 0, 0)));

        Assert.Equal(expectedTitles, items.Select(item => item.Title));
    }

    [Theory]
    [InlineData(true, new[] { "Docker Compose guide", "Docker: 900 stars", "Docker: 50 stars, newer", "Docker: 50 stars, older", "Docker: no popularity", "Kubernetes" })]
    [InlineData(false, new[] { "Kubernetes", "Docker: 900 stars", "Docker: 50 stars, newer", "Docker: 50 stars, older", "Docker: no popularity", "Docker Compose guide" })]
    public void SortByRelevance_BreaksTiesByPopularityThenDate(bool descending, string[] expectedTitles)
    {
        // For "docker compose" the guide scores 1, the four "Docker:" items 0.5 and Kubernetes 0.25.
        var (items, _) = Shape(
            new AggregationQuery { Topic = "docker compose", SortBy = SortField.Relevance, Descending = descending },
            TestData.Item("Docker: 50 stars, older", popularity: 50, date: Utc(2026, 12, 10, 0, 0, 0)),
            TestData.Item("Kubernetes", description: "Unlike Docker", popularity: 5000),
            TestData.Item("Docker: no popularity", popularity: null, date: Utc(2026, 12, 13, 0, 0, 0)),
            TestData.Item("Docker: 900 stars", popularity: 900, date: Utc(2026, 12, 1, 0, 0, 0)),
            TestData.Item("Docker Compose guide", popularity: 1),
            TestData.Item("Docker: 50 stars, newer", popularity: 50, date: Utc(2026, 12, 12, 0, 0, 0)));

        Assert.Equal(expectedTitles, items.Select(item => item.Title));
    }

    private static DateTimeOffset Utc(int year, int month, int day, int hour, int minute, int second) =>
        new(year, month, day, hour, minute, second, TimeSpan.Zero);

    // The service passes the topic in lower case, which every query here already is.
    private static (IReadOnlyList<AggregatedItem> Items, int TotalCount) Shape(
        AggregationQuery query,
        params AggregatedItem[] items)
    {
        return ResultShaper.Shape(items, query, query.Topic);
    }
}
