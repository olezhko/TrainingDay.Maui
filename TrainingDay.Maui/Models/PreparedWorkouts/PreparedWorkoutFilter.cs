using TrainingDay.Maui.Models.Questions;

namespace TrainingDay.Maui.Models.PreparedWorkouts;

/// <summary>Criteria for the prepared workouts. An empty criterion doesn't limit; different ones are combined with AND.</summary>
public sealed record PreparedWorkoutFilter
{
    public PreparedWorkoutGoal? Goal { get; init; }

    /// <summary>Only workouts without equipment; <see cref="Equipment"/> is ignored then.</summary>
    public bool IsNoEquipment { get; init; }

    /// <summary>Equipment the user has. A workout must not need anything else.</summary>
    public IReadOnlyCollection<WorkoutEquipment> Equipment { get; init; } = [];

    public IReadOnlyCollection<PreparedWorkoutLength> Lengths { get; init; } = [];

    public IReadOnlyCollection<WorkoutLevel> Levels { get; init; } = [];

    public IReadOnlyCollection<PreparedWorkoutTarget> Targets { get; init; } = [];

    /// <summary>Number of criteria in use, without the goal, which has its own chips.</summary>
    public int ActiveCount =>
        (IsNoEquipment || Equipment.Count > 0 ? 1 : 0)
        + (Lengths.Count > 0 ? 1 : 0)
        + (Levels.Count > 0 ? 1 : 0)
        + (Targets.Count > 0 ? 1 : 0);

    public bool Matches(PreparedWorkout workout)
    {
        var definition = workout.Definition;
        return (Goal is null || Goal == definition.Goal)
            && IsEquipmentAvailable(workout)
            && (Lengths.Count == 0 || Lengths.Contains(definition.Length))
            && (Levels.Count == 0 || Levels.Contains(definition.Level))
            && (Targets.Count == 0 || definition.Targets.Any(Targets.Contains));
    }

    private bool IsEquipmentAvailable(PreparedWorkout workout)
    {
        if (IsNoEquipment)
        {
            return workout.Equipment.Count == 0;
        }

        return Equipment.Count == 0 || workout.Equipment.All(Equipment.Contains);
    }
}
