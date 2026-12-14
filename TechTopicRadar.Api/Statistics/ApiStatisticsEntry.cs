using TechTopicRadar.Api.Models;

namespace TechTopicRadar.Api.Statistics;

// One request changes several numbers that belong together, so every change and every read takes the lock.
internal sealed class ApiStatisticsEntry
{
    private readonly Lock _lock = new();
    private readonly string _name;
    private readonly double _fastThresholdMs;
    private readonly double _slowThresholdMs;
    private readonly TimeSpan _recentWindow;
    private readonly TimeProvider _timeProvider;

    private readonly Bucket _fast = new();
    private readonly Bucket _average = new();
    private readonly Bucket _slow = new();
    private long _failedCount;

    private readonly Queue<(DateTimeOffset RecordedAt, double DurationMs)> _recentSamples = new();

    public ApiStatisticsEntry(string name, StatisticsOptions options, TimeSpan recentWindow, TimeProvider timeProvider)
    {
        _name = name;
        _fastThresholdMs = options.FastThresholdMs;
        _slowThresholdMs = options.SlowThresholdMs;
        _recentWindow = recentWindow;
        _timeProvider = timeProvider;
    }

    public void Record(TimeSpan duration, bool succeeded)
    {
        var durationMs = duration.TotalMilliseconds;

        lock (_lock)
        {
            var bucket = ChooseBucket(durationMs);
            bucket.Count++;
            bucket.TotalMs += durationMs;

            // A failed request still took time, so it is in a bucket like any other.
            if (!succeeded)
            {
                _failedCount++;
            }

            // The clock is read inside the lock, so the samples are queued in the order of their times.
            var now = _timeProvider.GetUtcNow();
            _recentSamples.Enqueue((now, durationMs));
            RemoveOldSamples(now);
        }
    }

    public ApiStatistics ToSnapshot()
    {
        lock (_lock)
        {
            // The totals are calculated from the buckets, so they always add up.
            var totalCount = _fast.Count + _average.Count + _slow.Count;
            var totalMs = _fast.TotalMs + _average.TotalMs + _slow.TotalMs;

            return new ApiStatistics(
                Name: _name,
                TotalRequests: totalCount,
                FailedRequests: _failedCount,
                AverageResponseMs: AverageMs(totalMs, totalCount),
                Buckets: new PerformanceBuckets(
                    Fast: new BucketStatistics(_fast.Count, AverageMs(_fast.TotalMs, _fast.Count)),
                    Average: new BucketStatistics(_average.Count, AverageMs(_average.TotalMs, _average.Count)),
                    Slow: new BucketStatistics(_slow.Count, AverageMs(_slow.TotalMs, _slow.Count))));
        }
    }

    public RecentPerformance ToRecentPerformance()
    {
        lock (_lock)
        {
            // Without new requests nothing else removes the samples that have become too old.
            RemoveOldSamples(_timeProvider.GetUtcNow());

            var totalCount = _fast.Count + _average.Count + _slow.Count;
            var totalMs = _fast.TotalMs + _average.TotalMs + _slow.TotalMs;
            var recentMs = _recentSamples.Sum(sample => sample.DurationMs);

            return new RecentPerformance(
                Name: _name,
                RecentRequests: _recentSamples.Count,
                RecentAverageMs: AverageMs(recentMs, _recentSamples.Count),
                OverallAverageMs: AverageMs(totalMs, totalCount));
        }
    }

    // The oldest sample is at the front, so the loop can stop at the first one that is recent enough.
    private void RemoveOldSamples(DateTimeOffset now)
    {
        while (_recentSamples.TryPeek(out var oldest) && now - oldest.RecordedAt >= _recentWindow)
        {
            _recentSamples.Dequeue();
        }
    }

    private Bucket ChooseBucket(double durationMs)
    {
        if (durationMs < _fastThresholdMs)
        {
            return _fast;
        }

        if (durationMs > _slowThresholdMs)
        {
            return _slow;
        }

        return _average;
    }

    private static double AverageMs(double totalMs, long count) =>
        count == 0 ? 0 : Math.Round(totalMs / count, 2, MidpointRounding.AwayFromZero);

    // Only touched inside the entry's lock.
    private sealed class Bucket
    {
        public long Count { get; set; }

        public double TotalMs { get; set; }
    }
}
