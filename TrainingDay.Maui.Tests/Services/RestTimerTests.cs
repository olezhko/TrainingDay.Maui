using TrainingDay.Maui.Services;

namespace TrainingDay.Maui.Tests.Services;

[TestFixture]
public class RestTimerTests
{
    private FakeTime time = new();
    private RestTimer timer = null!;

    [SetUp]
    public void SetUp()
    {
        time = new FakeTime();
        timer = new RestTimer(time);
    }

    [Test]
    public void Start_CountsDown()
    {
        Assert.That(timer.Start(TimeSpan.FromSeconds(120)), Is.True);

        time.Advance(30);

        Assert.That(timer.IsRunning, Is.True);
        Assert.That(timer.Remaining, Is.EqualTo(TimeSpan.FromSeconds(90)));
        Assert.That(timer.Progress, Is.EqualTo(0.75).Within(0.001));
    }

    [Test]
    public void Start_IsRefused_WhileRunning()
    {
        timer.Start(TimeSpan.FromSeconds(60));

        Assert.That(timer.Start(TimeSpan.FromSeconds(10)), Is.False);
        Assert.That(timer.Remaining, Is.EqualTo(TimeSpan.FromSeconds(60)));
    }

    [TestCase(0)]
    [TestCase(-5)]
    public void Start_IsRefused_WithoutDuration(int seconds)
    {
        Assert.That(timer.Start(TimeSpan.FromSeconds(seconds)), Is.False);
        Assert.That(timer.IsRunning, Is.False);
    }

    [Test]
    public void JumpPastTheEnd_LeavesNothingRemaining()
    {
        timer.Start(TimeSpan.FromSeconds(60));

        time.Advance(300);

        Assert.That(timer.Remaining, Is.EqualTo(TimeSpan.Zero));
        Assert.That(timer.Progress, Is.EqualTo(0));
    }

    [Test]
    public void Adjust_MovesTheEnd_AndKeepsProgressInRange()
    {
        timer.Start(TimeSpan.FromSeconds(60));

        timer.Adjust(TimeSpan.FromSeconds(15));
        Assert.That(timer.Remaining, Is.EqualTo(TimeSpan.FromSeconds(75)));
        Assert.That(timer.Progress, Is.EqualTo(1));

        timer.Adjust(TimeSpan.FromSeconds(-30));
        Assert.That(timer.Remaining, Is.EqualTo(TimeSpan.FromSeconds(45)));
    }

    [Test]
    public void Adjust_IsCappedAtTheMaximum()
    {
        timer.Start(RestTimer.MaxRemaining - TimeSpan.FromSeconds(5));

        timer.Adjust(TimeSpan.FromSeconds(15));

        Assert.That(timer.Remaining, Is.EqualTo(RestTimer.MaxRemaining));
    }

    [Test]
    public void Stop_AllowsANewStart()
    {
        timer.Start(TimeSpan.FromSeconds(60));
        timer.Stop();

        Assert.That(timer.IsRunning, Is.False);
        Assert.That(timer.Remaining, Is.EqualTo(TimeSpan.Zero));
        Assert.That(timer.Start(TimeSpan.FromSeconds(10)), Is.True);
        Assert.That(timer.Remaining, Is.EqualTo(TimeSpan.FromSeconds(10)));
    }

    [Test]
    public void Countdown_IsTakenOncePerSecond_InTheLastFive()
    {
        timer.Start(TimeSpan.FromSeconds(8));

        Assert.That(CountCountdownSeconds(8), Is.EqualTo(5));
    }

    [Test]
    public void Countdown_HappensAgain_WhenTheRestIsMadeLonger()
    {
        timer.Start(TimeSpan.FromSeconds(5));
        Assert.That(CountCountdownSeconds(3), Is.EqualTo(3));

        timer.Adjust(TimeSpan.FromSeconds(15));

        Assert.That(CountCountdownSeconds(17), Is.EqualTo(5));
    }

    [Test]
    public void Countdown_IsSilent_WhenNotRunningOrOver()
    {
        Assert.That(timer.TryTakeCountdownSecond(), Is.False);

        timer.Start(TimeSpan.FromSeconds(60));
        time.Advance(300);

        Assert.That(timer.TryTakeCountdownSecond(), Is.False);
    }

    // polls four times a second, like the rest overlay
    private int CountCountdownSeconds(int seconds)
    {
        var count = 0;
        for (var i = 0; i < seconds * 4; i++)
        {
            if (timer.TryTakeCountdownSecond())
            {
                count++;
            }

            time.Advance(0.25);
        }

        return count;
    }

    private sealed class FakeTime : TimeProvider
    {
        private DateTimeOffset now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => now;

        public void Advance(double seconds) => now += TimeSpan.FromSeconds(seconds);
    }
}
