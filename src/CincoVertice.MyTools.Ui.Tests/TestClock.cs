namespace CincoVertice.MyTools.Ui.Tests;

/// <summary>
///     A clock that stands still until a test moves it (<see cref="Advance" />, <see cref="Now" />), in UTC, so what it
///     gives never depends on the computer. Timestamps follow it too.
/// </summary>
internal sealed class TestClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override DateTimeOffset GetUtcNow() => Now;

    public override long GetTimestamp() => Now.UtcTicks;

    public void Advance(TimeSpan time) => Now += time;
}
