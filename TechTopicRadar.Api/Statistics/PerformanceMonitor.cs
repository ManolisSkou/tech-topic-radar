using Microsoft.Extensions.Options;

namespace TechTopicRadar.Api.Statistics;

public class PerformanceMonitor : BackgroundService
{
    private readonly IStatisticsService _statistics;
    private readonly PerformanceMonitorOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<PerformanceMonitor> _logger;

    public PerformanceMonitor(
        IStatisticsService statistics,
        IOptions<PerformanceMonitorOptions> options,
        TimeProvider timeProvider,
        ILogger<PerformanceMonitor> logger)
    {
        _statistics = statistics;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public void CheckOnce()
    {
        foreach (var api in _statistics.GetRecentPerformance())
        {
            if (api.RecentRequests < _options.MinimumSamples)
            {
                continue;
            }

            var limitMs = api.OverallAverageMs * (1 + _options.ThresholdPercent / 100.0);

            if (api.RecentAverageMs > limitMs)
            {
                var requestWord = api.RecentRequests == 1 ? "request" : "requests";

                _logger.LogWarning(
                    "{Api} is slower than usual: its last {RecentRequests} {RequestWord} took {RecentAverageMs} ms on average, its overall average is {OverallAverageMs} ms",
                    api.Name,
                    api.RecentRequests,
                    requestWord,
                    api.RecentAverageMs,
                    api.OverallAverageMs);
            }
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_options.Interval, _timeProvider);

        // On shutdown the wait throws OperationCanceledException, which the host treats as a normal stop.
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                CheckOnce();
            }
            catch (Exception exception)
            {
                // An exception that leaves a background service stops the whole application by default.
                _logger.LogError(exception, "The performance check failed");
            }
        }
    }
}
