using Microcharts;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Resources.Strings;

namespace TrainingDay.Maui.ViewModels;

/// <summary>A row on the progress list: latest value, change over the period and a sparkline.</summary>
public sealed class ExerciseProgressItemViewModel
{
    public ExerciseProgressItemViewModel(ExerciseProgress progress, IReadOnlyList<ExerciseProgressPoint> points)
    {
        var metric = progress.MainMetric;
        var first = points[0].GetValue(metric);
        var last = points[^1].GetValue(metric);
        var delta = last - first;

        Key = progress.Key;
        Name = progress.Name;
        MetricName = ProgressFormatter.GetMetricName(metric);
        LatestText = ProgressFormatter.FormatValue(metric, last);
        DeltaText = ProgressFormatter.FormatDelta(metric, delta);
        IsImproved = delta > 0.01;
        IsDeclined = delta < -0.01;
        SessionsText = string.Format(AppResources.ProgressSessionsFormat, points.Count);
        Chart = ProgressChartBuilder.BuildSparkline(points, metric);
    }

    public string Key { get; }

    public string Name { get; }

    public string MetricName { get; }

    public string LatestText { get; }

    public string DeltaText { get; }

    public bool IsImproved { get; }

    public bool IsDeclined { get; }

    public string SessionsText { get; }

    public LineChart? Chart { get; }
}
