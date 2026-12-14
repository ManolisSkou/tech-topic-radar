using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TechTopicRadar.Api.Infrastructure;
using TechTopicRadar.Api.Statistics;
using TechTopicRadar.Tests.Fakes;

namespace TechTopicRadar.Tests.Statistics;

public class PerformanceMonitorTests
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero));
    private readonly FakeLogger<PerformanceMonitor> _logger = new();
    private readonly StatisticsService _statistics;
    private readonly PerformanceMonitor _monitor;

    public PerformanceMonitorTests()
    {
        var options = Options.Create(new PerformanceMonitorOptions());

        _statistics = new StatisticsService(
            [new ExternalApiRegistration("GitHub")],
            Options.Create(new StatisticsOptions()),
            options,
            _clock);
        _monitor = new PerformanceMonitor(_statistics, options, _clock, _logger);

        // The history every test starts from: 20 requests of 100 ms, older than the 5 minute window.
        RecordRequests(count: 20, milliseconds: 100);
        _clock.Advance(TimeSpan.FromMinutes(10));
    }

    [Fact]
    public void RecentAverageFarAboveTheOverallAverage_LogsAWarning()
    {
        RecordRequests(count: 5, milliseconds: 400);

        _monitor.CheckOnce();

        // 20 requests of 100 ms and 5 of 400 ms give an overall average of 160 ms.
        var entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains("GitHub", entry.Message);
        Assert.Contains("400 ms", entry.Message);
        Assert.Contains("160 ms", entry.Message);
    }

    [Fact]
    public void RecentAverageALittleAboveTheOverallAverage_LogsNothing()
    {
        RecordRequests(count: 5, milliseconds: 120);

        _monitor.CheckOnce();

        Assert.Empty(_logger.Entries);
    }

    private void RecordRequests(int count, double milliseconds)
    {
        for (var i = 0; i < count; i++)
        {
            _statistics.Record("GitHub", TimeSpan.FromMilliseconds(milliseconds), succeeded: true);
        }
    }
}
