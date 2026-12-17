using System.Text.Json;
using TrainingDay.Common.Models;
using TrainingDay.Maui.Mappers;
using TrainingDay.Maui.Models.Serialize;
using TrainingDay.Maui.ViewModels;

namespace TrainingDay.Maui.Tests.ViewModels;

[TestFixture]
public class UnfinishedWorkoutTests
{
    [Test]
    public void SaveAndResume_KeepsTickedSetsAndExerciseState()
    {
        var exercise = new ImplementTrainingExerciseViewModel
        {
            Name = "Bench",
            Tags = [ExerciseTags.ExerciseByRepsAndWeight],
            WeightAndRepsItems = [new(40, 10), new(45, 8), new(50, 6)],
            IsNotFinished = false,
            IsSkipped = true,
        };
        exercise.WeightAndRepsItems[0].IsFinished = true;
        exercise.WeightAndRepsItems[2].IsFinished = true;

        var json = JsonSerializer.Serialize(TrainingExerciseMapper.ToSerialize(exercise, 1));
        var restored = TrainingExerciseMapper.FromSerialize(JsonSerializer.Deserialize<TrainingExerciseSerialize>(json)!);
        var resumed = MapBaseSuperSetToImplementMapper.Map(restored);

        Assert.That(resumed.WeightAndRepsItems.Select(set => set.IsFinished), Is.EqualTo(new[] { true, false, true }));
        Assert.That(resumed.IsNotFinished, Is.False);
        Assert.That(resumed.IsSkipped, Is.True);
    }

    [Test]
    public void Resume_FileWithoutWorkoutState_StartsWithNothingDone()
    {
        var restored = TrainingExerciseMapper.FromSerialize(new TrainingExerciseSerialize
        {
            Name = "Bench",
            Muscles = string.Empty,
            IsNotFinished = false,
        });

        Assert.That(restored.IsNotFinished, Is.True);
    }
}
