using TechTopicRadar.Api.Models;

namespace TechTopicRadar.Api.Services;

public static class ResultShaper
{
    // topic is the normalised one; query.Topic is still as the caller wrote it.
    public static (IReadOnlyList<AggregatedItem> Items, int TotalCount) Shape(
        IEnumerable<AggregatedItem> items,
        AggregationQuery query,
        string topic)
    {
        var topicWords = SplitIntoWords(topic);
        var scored = items.Select(item => item with { Relevance = CalculateRelevance(item, topicWords) });

        // The APIs also match on text that is not shown here, so an item that scores 0 would look unrelated.
        var relevant = scored.Where(item => item.Relevance > 0);

        var filtered = Filter(relevant, query);
        var sorted = Sort(filtered, query.SortBy, query.Descending).ToList();

        return (TakePage(sorted, query.Page, query.PageSize), sorted.Count);
    }

    private static string[] SplitIntoWords(string topic)
    {
        // A null separator means "split on any whitespace".
        var words = topic.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        return words.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static double CalculateRelevance(AggregatedItem item, string[] topicWords)
    {
        if (topicWords.Length == 0)
        {
            return 0;
        }

        double points = 0;

        foreach (var word in topicWords)
        {
            if (item.Title.Contains(word, StringComparison.OrdinalIgnoreCase))
            {
                points += 1;
            }
            else if (item.Description is not null && item.Description.Contains(word, StringComparison.OrdinalIgnoreCase))
            {
                points += 0.5;
            }
        }

        // The default would round an exact half to the nearest even digit, not up.
        return Math.Round(points / topicWords.Length, 2, MidpointRounding.AwayFromZero);
    }

    private static IEnumerable<AggregatedItem> Filter(IEnumerable<AggregatedItem> items, AggregationQuery query)
    {
        var from = query.GetFromUtc();
        var to = query.GetToUtc();

        return items.Where(item =>
            (query.Category is null || item.Category == query.Category) &&
            (from is null || item.Date >= from) &&
            (to is null || item.Date <= to));
    }

    // OrderBy is stable, so items that compare equal keep the order they arrived in.
    private static IEnumerable<AggregatedItem> Sort(IEnumerable<AggregatedItem> items, SortField sortBy, bool descending)
    {
        switch (sortBy)
        {
            case SortField.Relevance:
                var byRelevance = descending
                    ? items.OrderByDescending(item => item.Relevance)
                    : items.OrderBy(item => item.Relevance);

                // Ties go to the most popular, then the newest item, whatever the direction.
                return byRelevance
                    .ThenByDescending(item => item.Popularity)
                    .ThenByDescending(item => item.Date);

            case SortField.Popularity:
                // false sorts before true, so items without a popularity come last in both directions.
                var knownPopularityFirst = items.OrderBy(item => item.Popularity is null);

                return descending
                    ? knownPopularityFirst.ThenByDescending(item => item.Popularity)
                    : knownPopularityFirst.ThenBy(item => item.Popularity);

            case SortField.Source:
                // Ordinal, so the order does not depend on the machine's culture.
                return descending
                    ? items.OrderByDescending(item => item.Source, StringComparer.Ordinal)
                    : items.OrderBy(item => item.Source, StringComparer.Ordinal);

            default:
                return descending
                    ? items.OrderByDescending(item => item.Date)
                    : items.OrderBy(item => item.Date);
        }
    }

    private static IReadOnlyList<AggregatedItem> TakePage(IReadOnlyList<AggregatedItem> items, int page, int pageSize)
    {
        // A long: for a very large page number the product does not fit in an int.
        long skip = (page - 1L) * pageSize;

        if (skip >= items.Count)
        {
            return [];
        }

        return items.Skip((int)skip).Take(pageSize).ToList();
    }
}
