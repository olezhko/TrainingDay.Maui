using TrainingDay.Maui.ViewModels;

namespace TrainingDay.Maui.Tests.ViewModels;

[TestFixture]
public class TrainingExerciseSetsTests
{
    [Test]
    public void RemoveSet_RemovesThatSet_AndRenumbersTheRest()
    {
        var exercise = new TrainingExerciseViewModel
        {
            WeightAndRepsItems = [new(10, 5), new(20, 5), new(30, 5)],
        };

        exercise.RemoveSetCommand.Execute(exercise.WeightAndRepsItems[1]);

        Assert.That(exercise.WeightAndRepsItems.Select(set => set.Weight), Is.EqualTo(new[] { 10.0, 30.0 }));
        Assert.That(exercise.WeightAndRepsItems.Select(set => set.Number), Is.EqualTo(new[] { 1, 2 }));
    }

    [Test]
    public void AddSet_CopiesTheLastSet()
    {
        var exercise = new TrainingExerciseViewModel();

        exercise.AddSetCommand.Execute(null);
        exercise.WeightAndRepsItems[0].Weight = 42.5;
        exercise.AddSetCommand.Execute(null);

        Assert.That(exercise.WeightAndRepsItems[1].Weight, Is.EqualTo(42.5));
        Assert.That(exercise.WeightAndRepsItems[1].Number, Is.EqualTo(2));
    }
}
