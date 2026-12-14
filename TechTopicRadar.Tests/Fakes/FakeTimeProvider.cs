namespace TechTopicRadar.Tests.Fakes;

public class FakeTimeProvider : TimeProvider
{
    private DateTimeOffset _utcNow;

    public FakeTimeProvider(DateTimeOffset start)
    {
        _utcNow = start;
    }

    public override DateTimeOffset GetUtcNow() => _utcNow;

    // The stopwatch side of TimeProvider follows the same clock, so measured durations move with it.
    public override long GetTimestamp() => _utcNow.Ticks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public void Advance(TimeSpan amount)
    {
        _utcNow += amount;
    }
}
