using TrainingDay.Maui.ViewModels;

namespace TrainingDay.Maui.Tests.ViewModels;

[TestFixture]
public class RestRulesTests
{
    [Test] // R1
    public void SingleExercise_WithSetsLeft_RestsBeforeTheNextSet()
    {
        var bench = Exercise("Bench", 3, finished: 1);

        Assert.That(AfterSet(bench, Step(bench)), Is.EqualTo(new RestNextUp("Bench", 2)));
    }

    [Test] // R1
    public void SingleExercise_TickedOutOfOrder_PointsAtTheFirstUnfinishedSet()
    {
        var bench = Exercise("Bench", 3);
        bench.WeightAndRepsItems[1].ChangeFinishedCommand.Execute(null);

        Assert.That(AfterSet(bench, Step(bench)), Is.EqualTo(new RestNextUp("Bench", 1)));
    }

    [Test] // R2
    public void SuperSet_MidRound_DoesNotRest()
    {
        var a = Exercise("A", 3, finished: 1);

        Assert.That(AfterSet(a, Step(a, Exercise("B", 3))), Is.Null);
    }

    [Test] // R3
    public void SuperSet_RoundFinished_RestsBeforeTheFirstExercise()
    {
        var a = Exercise("A", 3, finished: 1);
        var b = Exercise("B", 3, finished: 1);

        Assert.That(AfterSet(b, Step(a, b)), Is.EqualTo(new RestNextUp("A", 2)));
    }

    [Test] // R3
    public void SuperSet_WithUnequalSetCounts_RestsAfterEachSetOfTheLongerOne()
    {
        var a = Exercise("A", 4, finished: 3);
        var b = Exercise("B", 2, finished: 2);

        Assert.That(AfterSet(a, Step(a, b)), Is.EqualTo(new RestNextUp("A", 4)));
    }

    [Test]
    public void SuperSet_IgnoresTimedExerciseWithoutSets()
    {
        var a = Exercise("A", 3, finished: 1);

        Assert.That(AfterSet(a, Step(a, Exercise("Plank", 0))), Is.EqualTo(new RestNextUp("A", 2)));
    }

    [Test] // R4
    public void LastSet_WithOtherExercisesLeft_RestsBeforeThem()
    {
        var bench = Exercise("Bench", 2, finished: 2);

        Assert.That(
            AfterSet(bench, Step(bench), Step(Exercise("Squat", 3), Exercise("Row", 3))),
            Is.EqualTo(new RestNextUp("Squat - Row", null)));
    }

    [Test] // R4
    public void LastSet_FindsAPendingExerciseBeforeTheCurrentOne()
    {
        var bench = Exercise("Bench", 2, finished: 2);
        var steps = Steps(Step(Exercise("Squat", 3)), Step(bench));

        Assert.That(RestRules.AfterSetFinished(steps, 1, bench), Is.EqualTo(new RestNextUp("Squat", null)));
    }

    [Test] // R5
    public void LastSet_OfTheWorkout_DoesNotRest()
    {
        var bench = Exercise("Bench", 2, finished: 2);
        var done = Exercise("Done", 1, finished: 1);
        done.IsNotFinished = false;
        var skipped = Exercise("Skipped", 1);
        skipped.IsSkipped = true;

        Assert.That(AfterSet(bench, Step(bench), Step(done), Step(skipped)), Is.Null);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void SetTickedInAClosedExercise_DoesNotRest(bool isSkipped)
    {
        var bench = Exercise("Bench", 3, finished: 1);
        bench.IsSkipped = isSkipped;
        bench.IsNotFinished = isSkipped;

        Assert.That(AfterSet(bench, Step(bench), Step(Exercise("Squat", 3))), Is.Null);
    }

    [TestCase(0)] // a timed exercise
    [TestCase(3)]
    public void Finish_WithoutTickedSets_Rests(int sets) // R6
    {
        var exercise = Exercise("First", sets);
        exercise.IsNotFinished = false;

        Assert.That(
            RestRules.AfterExerciseFinished(Steps(Step(exercise), Step(Exercise("Squat", 3))), 0),
            Is.EqualTo(new RestNextUp("Squat", null)));
    }

    [Test] // R6
    public void Finish_OfTheLastExercise_DoesNotRest()
    {
        var plank = Exercise("Plank", 0);
        plank.IsNotFinished = false;

        Assert.That(RestRules.AfterExerciseFinished(Steps(Step(plank)), 0), Is.Null);
    }

    [Test] // R7
    public void Finish_AfterTickingSets_DoesNotRestAgain()
    {
        var bench = Exercise("Bench", 3, finished: 1);
        bench.IsNotFinished = false;

        Assert.That(RestRules.AfterExerciseFinished(Steps(Step(bench), Step(Exercise("Squat", 3))), 0), Is.Null);
    }

    [Test]
    public void ManualRest_InASuperSet_PointsAtTheExerciseThatIsBehind()
    {
        var steps = Steps(Step(Exercise("A", 3, finished: 2), Exercise("B", 3, finished: 1)));

        Assert.That(RestRules.ForManualRest(steps, 0), Is.EqualTo(new RestNextUp("B", 2)));
    }

    [Test]
    public void ManualRest_OnATimedExercise_PointsAtIt()
    {
        var steps = Steps(Step(Exercise("Plank", 0)), Step(Exercise("Squat", 3)));

        Assert.That(RestRules.ForManualRest(steps, 0), Is.EqualTo(new RestNextUp("Plank", null)));
    }

    [Test]
    public void ManualRest_WithAllSetsDone_PointsAtTheNextExercise()
    {
        var steps = Steps(Step(Exercise("Bench", 2, finished: 2)), Step(Exercise("Squat", 3)));

        Assert.That(RestRules.ForManualRest(steps, 0), Is.EqualTo(new RestNextUp("Squat", null)));
    }

    [Test]
    public void FindFirstPendingStep_ReturnsMinusOne_WhenNothingIsLeft()
    {
        Assert.That(RestRules.FindFirstPendingStep(Steps(Step(Exercise("Bench", 1))), excludedIndex: 0), Is.EqualTo(-1));
    }

    private static RestNextUp? AfterSet(
        ImplementTrainingExerciseViewModel exercise,
        params SuperSetViewModel<ImplementTrainingExerciseViewModel>[] steps)
    {
        return RestRules.AfterSetFinished(steps, 0, exercise);
    }

    private static SuperSetViewModel<ImplementTrainingExerciseViewModel>[] Steps(
        params SuperSetViewModel<ImplementTrainingExerciseViewModel>[] steps) => steps;

    private static SuperSetViewModel<ImplementTrainingExerciseViewModel> Step(params ImplementTrainingExerciseViewModel[] exercises)
    {
        var step = new SuperSetViewModel<ImplementTrainingExerciseViewModel>();
        foreach (var exercise in exercises)
        {
            step.Add(exercise);
        }

        return step;
    }

    private static ImplementTrainingExerciseViewModel Exercise(string name, int sets, int finished = 0)
    {
        var exercise = new ImplementTrainingExerciseViewModel { Name = name, WeightAndRepsItems = [] };
        for (int i = 0; i < sets; i++)
        {
            exercise.WeightAndRepsItems.Add(new WeightAndRepsViewModel(10, 10) { IsFinished = i < finished });
        }

        return exercise;
    }
}
