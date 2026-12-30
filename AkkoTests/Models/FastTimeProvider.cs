namespace AkkoTests.Models;

/// <summary>
/// A clock that advances one minute every time it is read and whose timers don't wait.
/// </summary>
internal sealed class FastTimeProvider : TimeProvider
{
    private static readonly TimeSpan _timerPeriod = TimeSpan.FromMilliseconds(1);
    private long _timestamp;

    /// <inheritdoc />
    public override long TimestampFrequency { get; } = TimeSpan.TicksPerSecond;

    /// <inheritdoc />
    public override long GetTimestamp()
        => Interlocked.Add(ref _timestamp, TimeSpan.TicksPerMinute);

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        return base.CreateTimer(
            callback,
            state,
            (dueTime == Timeout.InfiniteTimeSpan) ? dueTime : _timerPeriod,
            (period == Timeout.InfiniteTimeSpan) ? period : _timerPeriod
        );
    }
}
