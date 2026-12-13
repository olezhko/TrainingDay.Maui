using TrainingDay.Maui.Services;

namespace TrainingDay.Maui.Tests.Services
{
    [TestFixture]
    public class ExerciseImageServiceTests
    {
        [TestCase(5, 42, "5")]
        [TestCase(0, 42, "new_42")]
        [TestCase(-1, 42, "new_42")] // custom exercises from shared workout files up to 1.3.5
        public void GetImageKey_UsesCodeForLibraryAndIdForCustomExercises(int codeNum, int exerciseId, string expected)
        {
            // GetImageKey doesn't touch the repository
            var service = new ExerciseImageService(null!);

            Assert.That(service.GetImageKey(codeNum, exerciseId), Is.EqualTo(expected));
        }
    }
}
