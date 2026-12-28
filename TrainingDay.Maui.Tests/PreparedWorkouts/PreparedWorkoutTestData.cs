using TrainingDay.Common.Extensions;
using TrainingDay.Common.Models;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Models.Database;
using TrainingDay.Maui.Models.PreparedWorkouts;
using TrainingDay.Maui.Services;

namespace TrainingDay.Maui.Tests.PreparedWorkouts;

/// <summary>The shipped exercise library and the catalogue built from it.</summary>
internal static class PreparedWorkoutTestData
{
    public static async Task<List<ExerciseEntity>> LoadLibraryAsync() =>
        (await ResourceExtension.LoadResourceAsync<BaseExercise>("exercises", "en"))
            .Select(item => new ExerciseEntity
            {
                Id = 1000 + item.CodeNum,
                CodeNum = item.CodeNum,
                Name = item.Name,
                MusclesString = item.MusclesString,
                TagsValue = ExerciseExtensions.ConvertTagListToInt(item.Tags.Split(',').Select(Enum.Parse<ExerciseTags>).ToList()),
            })
            .ToList();

    public static async Task<IReadOnlyList<PreparedWorkout>> BuildAsync(MeasureWeightTypes unit = MeasureWeightTypes.Kilograms) =>
        PreparedWorkoutService.Build(
            PreparedWorkoutCatalog.Workouts,
            await LoadLibraryAsync(),
            await ExerciseLevelValuesProvider.LoadAsync(),
            unit);
}
