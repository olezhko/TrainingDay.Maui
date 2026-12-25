using System.Globalization;
using TrainingDay.Common.Models;
using TrainingDay.Maui.Converters;

namespace TrainingDay.Maui.Tests.Converters
{
    [TestFixture]
    public class ExerciseTagExistsConverterTests
    {
        private ExerciseTagExistsConverter _converter;

        [SetUp]
        public void SetUp()
        {
            _converter = new ExerciseTagExistsConverter();
        }

        [TestCase(ExerciseTags.CanDoAtHome, new ExerciseTags[] { ExerciseTags.CanDoAtHome }, true)]
        [TestCase(ExerciseTags.CanDoAtHome, new ExerciseTags[] { }, false)]
        [TestCase(ExerciseTags.BarbellExist, new ExerciseTags[] { ExerciseTags.CanDoAtHome }, false)]
        [TestCase(ExerciseTags.BarbellExist, new ExerciseTags[] { ExerciseTags.CanDoAtHome, ExerciseTags.BarbellExist }, true)]
        public void Convert_ReturnsWhetherListContainsTag(ExerciseTags tag, ExerciseTags[] tags, bool expected)
        {
            var result = Convert(new List<ExerciseTags>(tags), tag);

            Assert.That(result, Is.EqualTo(expected));
        }

        // The type selector on ExerciseItemPage and the time / sets blocks depend on telling these three apart.
        [TestCase(ExerciseTags.ExerciseByReps)]
        [TestCase(ExerciseTags.ExerciseByRepsAndWeight)]
        [TestCase(ExerciseTags.ExerciseByTime)]
        public void Convert_MatchesOnlyTheExerciseTypeInTheList(ExerciseTags exerciseType)
        {
            var types = new[] { ExerciseTags.ExerciseByReps, ExerciseTags.ExerciseByRepsAndWeight, ExerciseTags.ExerciseByTime };
            var tags = new List<ExerciseTags> { ExerciseTags.DatabaseExercise, exerciseType };

            var matched = types.Where(type => (bool)Convert(tags, type)).ToList();

            Assert.That(matched, Is.EqualTo(new[] { exerciseType }));
        }

        [Test]
        public void Convert_ReturnsFalse_WhenTagsAreNull()
        {
            Assert.That(Convert(null, ExerciseTags.CanDoAtHome), Is.EqualTo(false));
        }

        [Test]
        public void Convert_ReturnsFalse_WhenValueIsNotATagList()
        {
            Assert.That(Convert("CanDoAtHome", ExerciseTags.CanDoAtHome), Is.EqualTo(false));
        }

        [Test]
        public void Convert_DoesNotChangeTheList()
        {
            var tags = new List<ExerciseTags> { ExerciseTags.CanDoAtHome };

            Convert(tags, ExerciseTags.BarbellExist);

            Assert.That(tags, Is.EqualTo(new[] { ExerciseTags.CanDoAtHome }));
        }

        // ConvertBack gets only the checked state, never the exercise's current tags,
        // so its result can't include them. Bindings must stay OneWay.
        [TestCase(ExerciseTags.CanDoAtHome)]
        [TestCase(ExerciseTags.BarbellExist)]
        public void ConvertBack_ReturnsOnlyTheTag_WhenChecked(ExerciseTags tag)
        {
            Assert.That(ConvertBack(true, tag), Is.EqualTo(new[] { tag }));
        }

        [TestCase(ExerciseTags.CanDoAtHome)]
        [TestCase(ExerciseTags.BarbellExist)]
        public void ConvertBack_ReturnsEmptyList_WhenUnchecked(ExerciseTags tag)
        {
            Assert.That(ConvertBack(false, tag), Is.Empty);
        }

        [Test]
        public void ConvertBack_ReturnsANewListEachTime()
        {
            var first = ConvertBack(true, ExerciseTags.CanDoAtHome);
            var second = ConvertBack(true, ExerciseTags.CanDoAtHome);

            Assert.That(second, Is.Not.SameAs(first));
        }

        private object Convert(object? value, ExerciseTags tag) =>
            _converter.Convert(value!, typeof(bool), tag, CultureInfo.InvariantCulture);

        private List<ExerciseTags> ConvertBack(bool isChecked, ExerciseTags tag) =>
            (List<ExerciseTags>)_converter.ConvertBack(isChecked, typeof(List<ExerciseTags>), tag, CultureInfo.InvariantCulture);
    }
}
