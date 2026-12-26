namespace TrainingDay.Maui.Services;

/// <summary>
/// Countdown of one rest between sets. Based on the end time instead of counted ticks, so it stays correct after
/// the app was suspended. It raises no events; the caller polls it.
/// </summary>
public sealed class RestTimer
{
    public const int CountdownSeconds = 5;

    public static readonly TimeSpan MaxRemaining = new(0, 59, 59);

    // wall clock on purpose: Android's monotonic clock stops in deep sleep
    private readonly TimeProvider timeProvider;
    private DateTimeOffset endsAt;
    private TimeSpan total;
    private int lastCheckedSecond;

    public RestTimer(TimeProvider timeProvider)
    {
        this.timeProvider = timeProvider;
    }

    public bool IsRunning { get; private set; }

    public TimeSpan Remaining
    {
        get
        {
            var untilEnd = IsRunning ? endsAt - timeProvider.GetUtcNow() : TimeSpan.Zero;
            return untilEnd > TimeSpan.Zero ? untilEnd : TimeSpan.Zero;
        }
    }

    /// <summary>Remaining part of the rest, from 1 (just started) to 0 (time is up).</summary>
    public double Progress => total > TimeSpan.Zero ? Math.Clamp(Remaining / total, 0, 1) : 0;

    /// <returns>False when a rest is already running or the duration is zero.</returns>
    public bool Start(TimeSpan duration)
    {
        if (IsRunning || duration <= TimeSpan.Zero)
        {
            return false;
        }

        total = duration < MaxRemaining ? duration : MaxRemaining;
        endsAt = timeProvider.GetUtcNow() + total;
        lastCheckedSecond = 0;
        IsRunning = true;
        return true;
    }

    /// <summary>
    /// True once for each of the last <see cref="CountdownSeconds"/> seconds, however often it is polled.
    /// Making the rest longer lets the countdown happen again.
    /// </summary>
    public bool TryTakeCountdownSecond()
    {
        var second = (int)Math.Ceiling(Remaining.TotalSeconds);
        if (second == lastCheckedSecond)
        {
            return false;
        }

        lastCheckedSecond = second;
        return second is > 0 and <= CountdownSeconds;
    }

    /// <summary>
    /// Makes the running rest longer or shorter. The total changes by the same amount, so the elapsed part stays.
    /// </summary>
    public void Adjust(TimeSpan delta)
    {
        if (!IsRunning)
        {
            return;
        }

        var allowed = MaxRemaining - Remaining;
        if (delta > allowed)
        {
            delta = allowed;
        }

        endsAt += delta;
        total += delta;
    }

    public void Stop()
    {
        IsRunning = false;
        total = TimeSpan.Zero;
    }
}
