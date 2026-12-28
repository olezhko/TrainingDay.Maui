using System.Globalization;
using System.Resources;
using TrainingDay.Common.Extensions;
using TrainingDay.Common.Models;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Models.PreparedWorkouts;

namespace TrainingDay.Maui.Tests.PreparedWorkouts;

[TestFixture]
public class PreparedWorkoutCatalogTests
{
    private static IReadOnlyList<PreparedWorkoutDefinition> Workouts => PreparedWorkoutCatalog.Workouts;

    [Test]
    public void NameKeys_AreUnique()
    {
        Assert.That(Workouts, Has.Count.EqualTo(30));
        Assert.That(Workouts.Select(item => item.NameKey), Is.Unique);
    }

    [TestCaseSource(nameof(Workouts))]
    public async Task Exercises_ExistInTheLibrary_Once(PreparedWorkoutDefinition workout)
    {
        var library = (await PreparedWorkoutTestData.LoadLibraryAsync()).Select(item => item.CodeNum).ToHashSet();

        Assert.That(workout.CodeNums, Is.Unique);
        Assert.That(workout.CodeNums.Where(codeNum => !library.Contains(codeNum)), Is.Empty);
    }

    [TestCaseSource(nameof(Workouts))]
    public async Task EveryTarget_IsWorked(PreparedWorkoutDefinition workout)
    {
        var library = (await PreparedWorkoutTestData.LoadLibraryAsync()).ToDictionary(item => item.CodeNum);
        var worked = workout.CodeNums
            .SelectMany(codeNum => ExerciseExtensions.ConvertMuscleStringToList(library[codeNum].MusclesString))
            .ToHashSet();

        foreach (var target in workout.Targets.Where(item => item != PreparedWorkoutTarget.FullBody))
        {
            var muscles = MuscleGroupCatalog.MusclesOf(Enum.Parse<MuscleGroup>(target.ToString()));
            Assert.That(muscles.Any(worked.Contains), Is.True, target.ToString());
        }
    }

    [TestCaseSource(nameof(Workouts))]
    public void SuperSets_AreNeighbours(PreparedWorkoutDefinition workout)
    {
        foreach (var superSet in workout.SuperSets)
        {
            int start = workout.CodeNums.ToList().IndexOf(superSet[0]);
            Assert.That(workout.CodeNums.Skip(start).Take(superSet.Count), Is.EqualTo(superSet));
        }
    }

    [Test]
    public void Texts_ExistInEveryLanguage([Values("", "ru", "de", "es", "pt")] string language)
    {
        var resources = new ResourceManager("TrainingDay.Maui.Resources.Strings.AppResources", typeof(PreparedWorkoutCatalog).Assembly)
            .GetResourceSet(CultureInfo.GetCultureInfo(language), createIfNotExists: true, tryParents: false);

        Assert.That(resources, Is.Not.Null);
        var missing = Workouts
            .SelectMany(item => new[] { item.NameKey, item.DescriptionKey })
            .Where(key => string.IsNullOrWhiteSpace(resources!.GetString(key)));
        Assert.That(missing, Is.Empty);
    }

    [TestCaseSource(nameof(Workouts))]
    public void Photo_IsEmbedded(PreparedWorkoutDefinition workout)
    {
        Assert.That(typeof(PreparedWorkoutCatalog).Assembly.GetManifestResourceNames(), Does.Contain(workout.ImageResource));
    }
}
