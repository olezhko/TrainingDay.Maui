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

    private sealed class FakeTime : TimeProvider
    {
        private DateTimeOffset now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => now;

        public void Advance(int seconds) => now += TimeSpan.FromSeconds(seconds);
    }
}
