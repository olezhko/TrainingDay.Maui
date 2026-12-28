using System.Text.Json;
using TrainingDay.Common.Extensions;
using TrainingDay.Common.Models;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Models.Database;
using TrainingDay.Maui.Models.PreparedWorkouts;
using TrainingDay.Maui.Models.Questions;

namespace TrainingDay.Maui.Services;

public interface IPreparedWorkoutService
{
    /// <summary>The catalogue with exercises from the library, in catalogue order.</summary>
    Task<IReadOnlyList<PreparedWorkout>> GetWorkoutsAsync();

    /// <summary>Saves the exercises as a new training.</summary>
    /// <returns>Id of the created training.</returns>
    int CreateTraining(string name, IReadOnlyList<GeneratedWorkoutExercise> exercises);
}

public sealed class PreparedWorkoutService(IRepository repository) : IPreparedWorkoutService
{
    /// <summary>
    /// The level weights are calibrated for men and the questionnaire uses 0.6 of them for women.
    /// The gender is unknown here, so the middle is suggested.
    /// </summary>
    private const double SuggestedWeightFactor = 0.8;

    private const int DefaultRepetitions = 12;
    private const int DefaultSeconds = 30;

    public async Task<IReadOnlyList<PreparedWorkout>> GetWorkoutsAsync()
    {
        var levels = await ExerciseLevelValuesProvider.LoadAsync();
        var weightUnit = (MeasureWeightTypes)Settings.WeightMeasureType;

        return await Task.Run(() =>
        {
            var workouts = Build(PreparedWorkoutCatalog.Workouts, repository.GetExerciseItems(), levels, weightUnit);
            foreach (var workout in workouts.Where(item => item.Exercises.Count != item.Definition.CodeNums.Count))
            {
                LoggingService.TrackEvent($"{nameof(PreparedWorkoutService)}: exercises missing in {workout.Definition.NameKey}");
            }

            return workouts;
        });
    }

    public int CreateTraining(string name, IReadOnlyList<GeneratedWorkoutExercise> exercises) =>
        WorkoutWriter.Save(repository, name, exercises);

    /// <summary>Combines the definitions with the library. Exercises that aren't in the library are left out.</summary>
    /// <param name="levels">Per-level values by <c>CodeNum</c>; weights are in kg.</param>
    /// <param name="weightUnit">Unit the suggested weights are written in.</param>
    public static IReadOnlyList<PreparedWorkout> Build(
        IEnumerable<PreparedWorkoutDefinition> definitions,
        IEnumerable<ExerciseEntity> exercises,
        IReadOnlyDictionary<int, ExerciseLevels> levels,
        MeasureWeightTypes weightUnit)
    {
        // custom exercises all share CodeNum 0
        var library = exercises
            .Where(exercise => exercise.CodeNum != 0)
            .DistinctBy(exercise => exercise.CodeNum)
            .ToDictionary(exercise => exercise.CodeNum);

        return definitions
            .Select(definition => Build(definition, library, levels, weightUnit))
            .Where(workout => workout.Exercises.Count > 0)
            .ToList();
    }

    private static PreparedWorkout Build(
        PreparedWorkoutDefinition definition,
        Dictionary<int, ExerciseEntity> library,
        IReadOnlyDictionary<int, ExerciseLevels> levels,
        MeasureWeightTypes weightUnit)
    {
        var equipment = new HashSet<WorkoutEquipment>();
        var exercises = new List<GeneratedWorkoutExercise>();
        foreach (var codeNum in definition.CodeNums)
        {
            if (!library.TryGetValue(codeNum, out var exercise))
            {
                continue;
            }

            var tags = ExerciseExtensions.ConvertTagIntToList(exercise.TagsValue).ToList();
            equipment.UnionWith(ExerciseEquipment.FromTags(tags));

            var values = ExerciseLevelValuesProvider.GetValues(levels, codeNum, definition.Level);
            exercises.Add(new GeneratedWorkoutExercise(
                exercise,
                GetSets(definition, tags, values, weightUnit),
                GetSuperSetNumber(definition, codeNum)));
        }

        return new PreparedWorkout(definition, equipment, exercises);
    }

    private static string GetSets(PreparedWorkoutDefinition definition, List<ExerciseTags> tags, ExerciseLevelValues? values, MeasureWeightTypes weightUnit)
    {
        if (tags.Contains(ExerciseTags.ExerciseByTime))
        {
            return JsonSerializer.Serialize(TimeSpan.FromSeconds(values is { Seconds: > 0 } ? values.Seconds : DefaultSeconds));
        }

        double weight = tags.Contains(ExerciseTags.ExerciseByRepsAndWeight) ? (values?.Weight ?? 0) * SuggestedWeightFactor : 0;
        var set = new WeightAndRepsSet(
            WeightRounding.FromKilograms(weight, weightUnit),
            values is { Repetitions: > 0 } ? values.Repetitions : DefaultRepetitions);

        return JsonSerializer.Serialize(Enumerable.Repeat(set, definition.Sets));
    }

    /// <returns>1-based number of the superset the exercise belongs to, or 0.</returns>
    private static int GetSuperSetNumber(PreparedWorkoutDefinition definition, int codeNum)
    {
        for (int i = 0; i < definition.SuperSets.Count; i++)
        {
            if (definition.SuperSets[i].Contains(codeNum))
            {
                return i + 1;
            }
        }

        return 0;
    }
}
