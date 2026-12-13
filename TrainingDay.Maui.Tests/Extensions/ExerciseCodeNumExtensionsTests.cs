using TrainingDay.Maui.Extensions;
using TrainingDay.Maui.Models.Database;

namespace TrainingDay.Maui.Tests.Extensions
{
    [TestFixture]
    public class ExerciseCodeNumExtensionsTests
    {
        [TestCase(0, false)]
        [TestCase(-1, false)] // custom exercises from shared workout files up to 1.3.5
        [TestCase(1, true)]
        [TestCase(ConstantKeys.ExerciseMaxCodeNum, true)]
        public void IsBaseExercise_IsTrueOnlyForLibraryExercises(int codeNum, bool expected)
        {
            var exercise = new ExerciseEntity { CodeNum = codeNum };

            Assert.That(exercise.IsBaseExercise(), Is.EqualTo(expected));
        }

        [Test]
        public void MarkAsCustomExercise_FixesLegacyCode_AndReturnsSameObject()
        {
            var exercise = new LastTrainingExerciseEntity { CodeNum = -1 };

            var result = exercise.MarkAsCustomExercise();

            Assert.That(result, Is.SameAs(exercise));
            Assert.That(exercise.IsBaseExercise(), Is.False);
            Assert.That(exercise.CodeNum, Is.EqualTo(new ExerciseEntity().MarkAsCustomExercise().CodeNum));
        }
    }
}
