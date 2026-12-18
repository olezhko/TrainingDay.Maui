using TrainingDay.Maui.Models.Questions;

namespace TrainingDay.Maui.Models.PreparedWorkouts;

/// <summary>A catalogue entry combined with the exercise library: ready to show, filter and save.</summary>
/// <param name="Equipment">Everything its exercises need; empty when no equipment is needed.</param>
public sealed record PreparedWorkout(
    PreparedWorkoutDefinition Definition,
    IReadOnlySet<WorkoutEquipment> Equipment,
    IReadOnlyList<GeneratedWorkoutExercise> Exercises);
