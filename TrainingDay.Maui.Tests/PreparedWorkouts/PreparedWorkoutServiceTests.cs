using System.Text.Json;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Models.PreparedWorkouts;
using TrainingDay.Maui.Models.Questions;
using TrainingDay.Maui.Services;
using TrainingDay.Maui.Tests.ViewModels;
using TrainingDay.Maui.ViewModels;

namespace TrainingDay.Maui.Tests.PreparedWorkouts;

[TestFixture]
public class PreparedWorkoutServiceTests
{
    [Test]
    public async Task Build_UsesSetsOfTheWorkout_AndRepetitionsOfTheLevel()
    {
        var workout = await GetAsync("PreparedBarbellStrength");
        var levels = await ExerciseLevelValuesProvider.LoadAsync();

        foreach (var exercise in workout.Exercises)
        {
            var sets = Sets(exercise);
            Assert.That(sets, Has.Count.EqualTo(5));
            Assert.That(sets.Select(set => set.Repetitions), Has.All.EqualTo(levels[exercise.Exercise.CodeNum].Profi!.Repetitions));
        }
    }

    [TestCase(MeasureWeightTypes.Kilograms, 1.0)]
    [TestCase(MeasureWeightTypes.Lbs, 2.20462)]
    public async Task Build_SuggestsEightyPercentOfTheLevelWeight(MeasureWeightTypes unit, double unitsInKilogram)
    {
        var workout = await GetAsync("PreparedBarbellStrength", unit);
        var levels = await ExerciseLevelValuesProvider.LoadAsync();

        foreach (var exercise in workout.Exercises)
        {
            double expected = levels[exercise.Exercise.CodeNum].Profi!.Weight * 0.8 * unitsInKilogram;
            Assert.That(expected, Is.Positive);
            Assert.That(Sets(exercise)[0].Weight, Is.EqualTo(expected).Within(2.5), "rounded to a plate step");
        }
    }

    [Test]
    public async Task Build_BodyweightExercises_HaveNoWeight_AndTimedOnesADuration()
    {
        var workout = await GetAsync("PreparedHomeString");

        var plank = workout.Exercises.Single(item => item.Exercise.CodeNum == 126);
        Assert.That(JsonSerializer.Deserialize<TimeSpan>(plank.WeightAndRepsString), Is.GreaterThan(TimeSpan.Zero));
        Assert.That(workout.Exercises.Where(item => item != plank).Select(item => Sets(item)[0].Weight), Has.All.Zero);
        Assert.That(workout.Equipment, Is.Empty);
    }

    [Test]
    public async Task Build_LeavesOutExercisesMissingInTheLibrary()
    {
        var library = (await PreparedWorkoutTestData.LoadLibraryAsync()).Where(item => item.CodeNum == 66);
        var workouts = PreparedWorkoutService.Build(PreparedWorkoutCatalog.Workouts, library, await ExerciseLevelValuesProvider.LoadAsync(), MeasureWeightTypes.Kilograms);

        Assert.That(workouts, Is.Not.Empty);
        Assert.That(workouts.Select(item => item.Exercises.Count), Has.All.EqualTo(1));
    }

    [Test]
    public async Task CreateTraining_SavesExercisesInOrder_WithSuperSets()
    {
        var workout = await GetAsync("PreparedBicepsTricepsSuperSet");
        var repository = new FakeRepository();

        int trainingId = new PreparedWorkoutService(repository).CreateTraining("My training", workout.Exercises);

        Assert.That(repository.Trainings.Single().Id, Is.EqualTo(trainingId));
        Assert.That(repository.Trainings.Single().Title, Is.EqualTo("My training"));
        Assert.That(repository.SuperSets.Select(item => item.Count), Is.EqualTo(new[] { 2, 2, 2 }));

        var saved = repository.TrainingExercises;
        Assert.That(saved.Select(item => item.TrainingId), Has.All.EqualTo(trainingId));
        Assert.That(saved.Select(item => item.OrderNumber), Is.EqualTo(Enumerable.Range(0, 6)));
        Assert.That(saved.Select(item => item.ExerciseId - 1000), Is.EqualTo(workout.Definition.CodeNums));
        var ids = repository.SuperSets.Select(item => item.Id).ToList();
        Assert.That(saved.Select(item => item.SuperSetId), Is.EqualTo(new[] { ids[0], ids[0], ids[1], ids[1], ids[2], ids[2] }));
    }

    [Test]
    public async Task PreviewRow_ShowsSetsWeightAndTime()
    {
        var strength = new PreparedWorkoutExerciseViewModel((await GetAsync("PreparedBarbellStrength")).Exercises[0], 0, "kg ");
        Assert.That(strength.SetsText, Does.StartWith("5 × ").And.EndsWith(" kg"));
        Assert.That(strength.HasWeight, Is.True);

        var squat = new PreparedWorkoutExerciseViewModel((await GetAsync("PreparedHomeString")).Exercises[0], 0, "kg ");
        Assert.That(squat.SetsText, Does.Match(@"^2 × \d+$"));

        var bike = new PreparedWorkoutExerciseViewModel((await GetAsync("PreparedCardioMachines")).Exercises[0], 0, "kg ");
        Assert.That(bike.SetsText, Does.Match(@"^\d+ \S+$"));
    }

    private static async Task<PreparedWorkout> GetAsync(string nameKey, MeasureWeightTypes unit = MeasureWeightTypes.Kilograms) =>
        (await PreparedWorkoutTestData.BuildAsync(unit)).Single(item => item.Definition.NameKey == nameKey);

    private static List<WeightAndRepsSet> Sets(GeneratedWorkoutExercise exercise) =>
        JsonSerializer.Deserialize<List<WeightAndRepsSet>>(exercise.WeightAndRepsString)!;
}
