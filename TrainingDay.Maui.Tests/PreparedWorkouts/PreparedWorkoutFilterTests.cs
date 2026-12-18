using TrainingDay.Maui.Models.PreparedWorkouts;
using TrainingDay.Maui.Models.Questions;
using TrainingDay.Maui.ViewModels;

namespace TrainingDay.Maui.Tests.PreparedWorkouts;

[TestFixture]
public class PreparedWorkoutFilterTests
{
    private static readonly PreparedWorkout Bodyweight = Workout(PreparedWorkoutGoal.GeneralFitness, WorkoutLevel.Beginner, 20, [PreparedWorkoutTarget.FullBody]);
    private static readonly PreparedWorkout Bench = Workout(PreparedWorkoutGoal.StrengthAndMuscle, WorkoutLevel.Intermediate, 45, [PreparedWorkoutTarget.Chest, PreparedWorkoutTarget.Arms], WorkoutEquipment.Dumbbells, WorkoutEquipment.Bench);
    private static readonly PreparedWorkout Gym = Workout(PreparedWorkoutGoal.StrengthAndMuscle, WorkoutLevel.Advanced, 46, [PreparedWorkoutTarget.Legs], WorkoutEquipment.Machines);
    private static readonly PreparedWorkout[] All = [Bodyweight, Bench, Gym];

    [Test]
    public void EmptyFilter_MatchesEverything()
    {
        Assert.That(Filter(new PreparedWorkoutFilter()), Is.EqualTo(All));
        Assert.That(new PreparedWorkoutFilter().ActiveCount, Is.Zero);
    }

    [Test]
    public void Equipment_WorkoutMustNotNeedAnythingElse()
    {
        Assert.That(Filter(new() { Equipment = [WorkoutEquipment.Dumbbells] }), Is.EqualTo(new[] { Bodyweight }));
        Assert.That(Filter(new() { Equipment = [WorkoutEquipment.Dumbbells, WorkoutEquipment.Bench] }), Is.EqualTo(new[] { Bodyweight, Bench }));
    }

    [Test]
    public void NoEquipment_MatchesOnlyBodyweight()
    {
        Assert.That(Filter(new() { IsNoEquipment = true }), Is.EqualTo(new[] { Bodyweight }));
    }

    [TestCase(20, PreparedWorkoutLength.Short)]
    [TestCase(21, PreparedWorkoutLength.Medium)]
    [TestCase(45, PreparedWorkoutLength.Medium)]
    [TestCase(46, PreparedWorkoutLength.Long)]
    public void Length_Limits(int minutes, PreparedWorkoutLength expected)
    {
        Assert.That((Bodyweight.Definition with { Minutes = minutes }).Length, Is.EqualTo(expected));
    }

    [Test]
    public void SelectionsInOneFilter_AreAlternatives()
    {
        Assert.That(Filter(new() { Levels = [WorkoutLevel.Beginner, WorkoutLevel.Advanced] }), Is.EqualTo(new[] { Bodyweight, Gym }));
        Assert.That(Filter(new() { Targets = [PreparedWorkoutTarget.Arms, PreparedWorkoutTarget.Legs] }), Is.EqualTo(new[] { Bench, Gym }));
    }

    [Test]
    public void DifferentFilters_AreCombined()
    {
        var filter = new PreparedWorkoutFilter
        {
            Goal = PreparedWorkoutGoal.StrengthAndMuscle,
            Lengths = [PreparedWorkoutLength.Medium, PreparedWorkoutLength.Short],
        };

        Assert.That(Filter(filter), Is.EqualTo(new[] { Bench }));
        Assert.That(filter.ActiveCount, Is.EqualTo(1), "the goal isn't counted");
    }

    [Test]
    public async Task EverySingleOption_FindsSomethingInTheCatalog()
    {
        var workouts = await PreparedWorkoutTestData.BuildAsync();
        var filters = Enum.GetValues<PreparedWorkoutGoal>().Select(item => new PreparedWorkoutFilter { Goal = item })
            .Concat(Enum.GetValues<PreparedWorkoutLength>().Select(item => new PreparedWorkoutFilter { Lengths = [item] }))
            .Concat(Enum.GetValues<WorkoutLevel>().Select(item => new PreparedWorkoutFilter { Levels = [item] }))
            .Concat(Enum.GetValues<PreparedWorkoutTarget>().Select(item => new PreparedWorkoutFilter { Targets = [item] }))
            .Append(new PreparedWorkoutFilter { IsNoEquipment = true });

        Assert.That(filters.Where(filter => !workouts.Any(filter.Matches)), Is.Empty);
    }

    [TestCase(WorkoutEquipment.ResistanceBand)]
    [TestCase(WorkoutEquipment.Dumbbells)]
    [TestCase(WorkoutEquipment.PullUpBar)]
    [TestCase(WorkoutEquipment.Machines)]
    public async Task CommonEquipment_FindsAtLeastTenWorkouts(WorkoutEquipment equipment)
    {
        var filter = new PreparedWorkoutFilter { Equipment = [equipment] };
        var found = (await PreparedWorkoutTestData.BuildAsync()).Where(filter.Matches).ToList();

        Assert.That(found, Has.Count.GreaterThanOrEqualTo(10));
        Assert.That(found.Any(item => item.Equipment.Contains(equipment)), Is.True, "and one that uses it");
    }

    [Test]
    public void Draft_NoEquipment_AndEquipment_SwitchEachOtherOff()
    {
        var draft = new PreparedWorkoutFilterViewModel(All, new PreparedWorkoutFilter { Equipment = [WorkoutEquipment.Dumbbells] });
        var none = draft.Equipment.Single(chip => chip.Value is null);
        var bench = draft.Equipment.Single(chip => chip.Value == WorkoutEquipment.Bench);

        none.TapCommand.Execute(null);
        Assert.That(draft.ToFilter().IsNoEquipment, Is.True);
        Assert.That(draft.ToFilter().Equipment, Is.Empty);

        bench.TapCommand.Execute(null);
        Assert.That(draft.ToFilter().IsNoEquipment, Is.False);
        Assert.That(draft.ToFilter().Equipment, Is.EqualTo(new[] { WorkoutEquipment.Bench }));
    }

    [Test]
    public void Draft_KeepsGoal_CountsLive_AndResets()
    {
        var draft = new PreparedWorkoutFilterViewModel(All, new PreparedWorkoutFilter { Goal = PreparedWorkoutGoal.StrengthAndMuscle });
        Assert.That(draft.MatchCount, Is.EqualTo(2));

        draft.Levels.Single(chip => chip.Value == WorkoutLevel.Advanced).TapCommand.Execute(null);
        Assert.That(draft.MatchCount, Is.EqualTo(1));
        Assert.That(draft.HasSelection, Is.True);

        draft.ResetCommand.Execute(null);
        Assert.That(draft.MatchCount, Is.EqualTo(2));
        Assert.That(draft.HasSelection, Is.False);
        Assert.That(draft.ToFilter().Goal, Is.EqualTo(PreparedWorkoutGoal.StrengthAndMuscle));
    }

    private static PreparedWorkout[] Filter(PreparedWorkoutFilter filter) => All.Where(filter.Matches).ToArray();

    private static PreparedWorkout Workout(PreparedWorkoutGoal goal, WorkoutLevel level, int minutes, PreparedWorkoutTarget[] targets, params WorkoutEquipment[] equipment) =>
        new(new PreparedWorkoutDefinition("id", "name", "description", "image.png", goal, level, 3, minutes, targets, []), equipment.ToHashSet(), []);
}
