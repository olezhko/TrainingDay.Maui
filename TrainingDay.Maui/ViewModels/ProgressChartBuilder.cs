using Microcharts;
using SkiaSharp;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Services;

namespace TrainingDay.Maui.ViewModels;

/// <summary>Line charts for exercise progress: a tiny sparkline for list rows and a full chart for the detail page.</summary>
public static class ProgressChartBuilder
{
    private const int MaxLabels = 5;

    // Same as the app's "Main" color
    private static readonly SKColor LineColor = SKColor.Parse("#FFA500");

    private static SKColor TextColor => Application.Current?.RequestedTheme == AppTheme.Dark ? SKColors.White : SKColors.Black;

    public static LineChart? BuildSparkline(IReadOnlyList<ExerciseProgressPoint> points, ProgressMetric metric)
    {
        if (points.Count < 2)
            return null;

        var entries = points.Select(point => new ChartEntry((float)point.GetValue(metric))).ToList();
        var values = entries.Select(entry => entry.Value ?? 0).ToList();

        return new LineChart
        {
            IsAnimated = false,
            Margin = 6,
            LineSize = 4,
            PointSize = 0,
            PointMode = PointMode.None,
            LineMode = LineMode.Straight,
            LabelTextSize = 0,
            ValueLabelTextSize = 0,
            MinValue = values.Min(),
            MaxValue = Math.Max(values.Max(), values.Min() + 1),
            BackgroundColor = SKColors.Transparent,
            Series = [new ChartSerie { Color = LineColor, Entries = entries }],
        };
    }

    public static LineChart? BuildDetail(IReadOnlyList<ExerciseProgressPoint> points, ProgressMetric metric)
    {
        if (points.Count == 0)
            return null;

        var datePattern = Settings.GetLanguage().DateTimeFormat.ShortDatePattern.Replace("yyyy", "").Trim('.').Trim('/').Trim('-');
        var labeledIndexes = GetLabeledIndexes(points.Count);
        var textColor = TextColor;

        var entries = points.Select((point, index) =>
        {
            var value = point.GetValue(metric);
            var isLabeled = labeledIndexes.Contains(index);
            return new ChartEntry((float)value)
            {
                Label = isLabeled ? point.Date.ToString(datePattern) : string.Empty,
                ValueLabel = isLabeled ? ProgressFormatter.FormatShort(metric, value) : string.Empty,
                ValueLabelColor = textColor,
                TextColor = textColor,
            };
        }).ToList();

        var values = entries.Select(entry => entry.Value ?? 0).ToList();
        var min = values.Min();
        var max = values.Max();
        var padding = Math.Max((max - min) * 0.1f, 1);

        return new LineChart
        {
            IsAnimated = false,
            Margin = 30,
            LabelOrientation = Orientation.Horizontal,
            ValueLabelOrientation = Orientation.Horizontal,
            ValueLabelOption = ValueLabelOption.TopOfElement,
            ValueLabelTextSize = 36,
            LabelTextSize = 36,
            SerieLabelTextSize = 0,
            LineSize = 5,
            PointSize = points.Count > 30 ? 10 : 18,
            PointMode = PointMode.Circle,
            LineMode = LineMode.Straight,
            ShowYAxisLines = true,
            ShowYAxisText = true,
            MinValue = Math.Max(0, min - padding),
            MaxValue = max + padding,
            BackgroundColor = SKColors.Transparent,
            YAxisPosition = Position.Left,
            YAxisTextPaint = new SKPaint { Color = textColor, IsAntialias = true, Style = SKPaintStyle.StrokeAndFill },
            YAxisTextFont = new SKFont { Size = 36 },
            YAxisLinesPaint = new SKPaint { Color = textColor.WithAlpha(60), IsAntialias = true, Style = SKPaintStyle.Stroke },
            LabelColor = textColor,
            Series = [new ChartSerie { Color = LineColor, Entries = entries }],
        };
    }

    /// <summary>Spreads up to <see cref="MaxLabels"/> labels evenly, always including the first and last point.</summary>
    private static HashSet<int> GetLabeledIndexes(int count)
    {
        if (count <= MaxLabels)
            return [.. Enumerable.Range(0, count)];

        var step = (count - 1) / (double)(MaxLabels - 1);
        return [.. Enumerable.Range(0, MaxLabels).Select(i => (int)Math.Round(i * step))];
    }
}
