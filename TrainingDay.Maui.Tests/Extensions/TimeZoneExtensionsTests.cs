using TrainingDay.Maui.Extensions;

namespace TrainingDay.Maui.Tests.Extensions
{
    [TestFixture]
    public class TimeZoneExtensionsTests
    {
        [TestCase(180, "+03:00")]
        [TestCase(0, "+00:00")]
        [TestCase(-300, "-05:00")]
        [TestCase(-210, "-03:30")]
        [TestCase(345, "+05:45")]
        public void ToZoneString_ReturnsSignedOffset(int minutes, string expected)
        {
            Assert.That(TimeSpan.FromMinutes(minutes).ToZoneString(), Is.EqualTo(expected));
        }
    }
}
