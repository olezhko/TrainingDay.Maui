using TrainingDay.Common.Extensions;
using TrainingDay.Common.Models;
using TrainingDay.Maui.Models.Questions;

namespace TrainingDay.Maui.Services;

/// <summary>Per-level weights (kg), repetitions and times of the library exercises.</summary>
public static class ExerciseLevelValuesProvider
{
    /// <summary>Language-neutral resource with per-level values of the base exercises.</summary>
    private const string ExerciseLevelsResource = "exercise_levels";

    /// <returns>Level values by <c>CodeNum</c>.</returns>
    public static async Task<IReadOnlyDictionary<int, ExerciseLevels>> LoadAsync() =>
        (await ResourceExtension.LoadResourceAsync<ExerciseLevels>(ExerciseLevelsResource))
            .DistinctBy(item => item.CodeNum)
            .ToDictionary(item => item.CodeNum);

    /// <summary>Values of the exercise for the level, or null for exercises without them (e.g. user-created).</summary>
    public static ExerciseLevelValues? GetValues(IReadOnlyDictionary<int, ExerciseLevels> levels, int codeNum, WorkoutLevel level)
    {
        if (!levels.TryGetValue(codeNum, out var exerciseLevels))
        {
            return null;
        }

        return level switch
        {
            WorkoutLevel.Beginner => exerciseLevels.Beginner,
            WorkoutLevel.Intermediate => exerciseLevels.Medium,
            _ => exerciseLevels.Profi,
        };
    }
}
