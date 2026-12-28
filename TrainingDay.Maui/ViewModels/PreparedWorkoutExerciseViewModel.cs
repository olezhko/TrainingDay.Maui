using System.Globalization;
using System.Text.Json;
using TrainingDay.Common.Extensions;
using TrainingDay.Common.Models;
using TrainingDay.Maui.Extensions;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Models.Questions;
using TrainingDay.Maui.Resources.Strings;

namespace TrainingDay.Maui.ViewModels;

/// <summary>Row of the prepared workout preview.</summary>
public sealed class PreparedWorkoutExerciseViewModel
{
    /// <param name="superSetSize">Exercises in the superset when this one opens it, otherwise 0.</param>
    public PreparedWorkoutExerciseViewModel(GeneratedWorkoutExercise exercise, int superSetSize, string weightUnit)
    {
        Name = exercise.Exercise.Name;
        CodeNum = exercise.Exercise.CodeNum;
        ExerciseId = exercise.Exercise.Id;
        IsInSuperSet = exercise.SuperSetNumber != 0;
        SuperSetTitle = superSetSize == 0 ? string.Empty : AppResources.SuperSetExercisesCount.Fill(superSetSize);

        if (ExerciseExtensions.ConvertTagIntToList(exercise.Exercise.TagsValue).Contains(ExerciseTags.ExerciseByTime))
        {
            SetsText = FormatTime(JsonSerializer.Deserialize<TimeSpan>(exercise.WeightAndRepsString));
            return;
        }

        // every set of a prepared workout is the same
        var sets = JsonSerializer.Deserialize<List<WeightAndRepsSet>>(exercise.WeightAndRepsString) ?? [];
        if (sets.Count > 0)
        {
            HasWeight = sets[0].Weight > 0;
            SetsText = FormatSets(sets.Count, sets[0], weightUnit);
        }
    }

    public string Name { get; }

    public int CodeNum { get; }

    public int ExerciseId { get; }

    /// <summary>E.g. "3 × 12 · 16 kg" or "45 sec".</summary>
    public string SetsText { get; } = string.Empty;

    public bool HasWeight { get; }

    public bool IsInSuperSet { get; }

    public string SuperSetTitle { get; }

    private static string FormatSets(int count, WeightAndRepsSet set, string weightUnit)
    {
        var text = $"{count} × {set.Repetitions}";
        return set.Weight > 0
            ? $"{text} · {set.Weight.ToString("0.#", CultureInfo.CurrentCulture)} {weightUnit.Trim()}"
            : text;
    }

    private static string FormatTime(TimeSpan time) => time.TotalMinutes < 1 || time.Seconds != 0
        ? $"{(int)time.TotalSeconds} {AppResources.SecondString}"
        : $"{(int)time.TotalMinutes} {AppResources.MinuteString}";
}
