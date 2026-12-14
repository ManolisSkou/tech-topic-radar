using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using TechTopicRadar.Api.Infrastructure;
using TechTopicRadar.Api.Models;

namespace TechTopicRadar.Api.Statistics;

// The dictionary only makes finding and adding an entry thread-safe; each entry guards its own numbers.
public class StatisticsService : IStatisticsService
{
    private readonly ConcurrentDictionary<string, ApiStatisticsEntry> _entries = new(StringComparer.Ordinal);
    private readonly StatisticsOptions _options;
    private readonly TimeSpan _recentWindow;
    private readonly TimeProvider _timeProvider;

    public StatisticsService(
        IEnumerable<ExternalApiRegistration> registrations,
        IOptions<StatisticsOptions> options,
        IOptions<PerformanceMonitorOptions> monitorOptions,
        TimeProvider timeProvider)
    {
        _options = options.Value;
        _recentWindow = monitorOptions.Value.Window;
        _timeProvider = timeProvider;

        // Every registered API gets its entry right away, so it is listed before its first request.
        foreach (var registration in registrations)
        {
            _entries.TryAdd(registration.Name, CreateEntry(registration.Name));
        }
    }

    public void Record(string apiName, TimeSpan duration, bool succeeded)
    {
        // Threads that ask for the same new name at once all get the one entry that ends up in the dictionary.
        var entry = _entries.GetOrAdd(apiName, CreateEntry);

        entry.Record(duration, succeeded);
    }

    public IReadOnlyList<ApiStatistics> GetSnapshot()
    {
        return _entries.Values
            .Select(entry => entry.ToSnapshot())
            .OrderBy(statistics => statistics.Name, StringComparer.Ordinal)
            .ToList();
    }

    public IReadOnlyList<RecentPerformance> GetRecentPerformance()
    {
        return _entries.Values
            .Select(entry => entry.ToRecentPerformance())
            .OrderBy(performance => performance.Name, StringComparer.Ordinal)
            .ToList();
    }

    private ApiStatisticsEntry CreateEntry(string name) => new(name, _options, _recentWindow, _timeProvider);
}
