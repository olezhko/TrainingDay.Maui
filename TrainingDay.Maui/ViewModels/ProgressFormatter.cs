using System.Globalization;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Resources.Strings;
using TrainingDay.Maui.Services;

namespace TrainingDay.Maui.ViewModels;

/// <summary>Display text for progress values: weight with the unit, reps, time as m:ss.</summary>
public static class ProgressFormatter
{
    public static string WeightUnit =>
        MeasureWeightOption.GetAll().FirstOrDefault(item => (int)item.Type == Settings.WeightMeasureType)?.Name ?? string.Empty;

    public static string FormatValue(ProgressMetric metric, double value) => metric switch
    {
        ProgressMetric.MaxWeight or ProgressMetric.OneRepMax or ProgressMetric.Volume => $"{FormatNumber(value)} {WeightUnit}",
        ProgressMetric.MaxReps or ProgressMetric.TotalReps => $"{FormatNumber(value)} {AppResources.RepetitionsShort}",
        ProgressMetric.Time => FormatTime(value),
        _ => FormatNumber(value),
    };

    /// <summary>Signed change, e.g. "+12.5 kg" or "−2 reps"; empty when nothing changed.</summary>
    public static string FormatDelta(ProgressMetric metric, double delta)
    {
        if (Math.Abs(delta) < 0.01)
            return "0";

        var sign = delta > 0 ? "+" : "−";
        return sign + FormatValue(metric, Math.Abs(delta));
    }

    /// <summary>Short value for chart points, without the unit.</summary>
    public static string FormatShort(ProgressMetric metric, double value) =>
        metric == ProgressMetric.Time ? FormatTime(value) : FormatNumber(value);

    public static string GetMetricName(ProgressMetric metric) => metric switch
    {
        ProgressMetric.MaxWeight => AppResources.ProgressMetricMaxWeight,
        ProgressMetric.OneRepMax => AppResources.ProgressMetricOneRepMax,
        ProgressMetric.Volume => AppResources.ProgressMetricVolume,
        ProgressMetric.MaxReps => AppResources.ProgressMetricMaxReps,
        ProgressMetric.TotalReps => AppResources.ProgressMetricTotalReps,
        ProgressMetric.Time => AppResources.ProgressMetricTime,
        _ => string.Empty,
    };

    public static string FormatDate(DateTime date) =>
        date.ToString("d", Settings.GetLanguage());

    private static string FormatNumber(double value) =>
        Math.Round(value, value >= 100 ? 0 : 1).ToString("0.#", CultureInfo.CurrentCulture);

    private static string FormatTime(double seconds)
    {
        var time = TimeSpan.FromSeconds(seconds);
        return time.TotalHours >= 1 ? time.ToString(@"h\:mm\:ss") : time.ToString(@"m\:ss");
    }
}
