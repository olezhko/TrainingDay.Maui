namespace TrainingDay.Maui.Models;

/// <summary>How an exercise is measured, which decides the metrics its progress can show.</summary>
public enum ExerciseProgressKind
{
    RepsAndWeight,
    Reps,
    Time,
}

/// <summary>A value that can be charted for an exercise.</summary>
public enum ProgressMetric
{
    MaxWeight,
    OneRepMax,
    Volume,
    MaxReps,
    TotalReps,
    Time,
}

/// <summary>Time window shown on the progress screens.</summary>
public enum ProgressPeriod
{
    Month,
    ThreeMonths,
    Year,
    All,
}

/// <summary>
/// The result of one exercise in one completed workout. When an exercise is done several times in one workout,
/// its sets are merged into one point.
/// </summary>
public sealed record ExerciseProgressPoint(
    int LastTrainingId,
    DateTime Date,
    double MaxWeight,
    double OneRepMax,
    double Volume,
    int MaxReps,
    int TotalReps,
    TimeSpan Time)
{
    public double GetValue(ProgressMetric metric) => metric switch
    {
        ProgressMetric.MaxWeight => MaxWeight,
        ProgressMetric.OneRepMax => OneRepMax,
        ProgressMetric.Volume => Volume,
        ProgressMetric.MaxReps => MaxReps,
        ProgressMetric.TotalReps => TotalReps,
        ProgressMetric.Time => Time.TotalSeconds,
        _ => 0,
    };
}

/// <summary>A personal record set in a just-finished workout, with the best value before it.</summary>
public sealed record NewPersonalRecord(string ExerciseName, ProgressMetric Metric, double Value, double PreviousBest);

/// <summary>Every recorded result of one exercise, oldest first.</summary>
/// <param name="Key">Stable id: the library code for built-in exercises, the name for custom ones.</param>
public sealed record ExerciseProgress(
    string Key,
    string Name,
    ExerciseProgressKind Kind,
    IReadOnlyList<ExerciseProgressPoint> Points)
{
    /// <summary>The metric used for the list badge and as the detail page default.</summary>
    public ProgressMetric MainMetric => Kind switch
    {
        ExerciseProgressKind.RepsAndWeight => ProgressMetric.MaxWeight,
        ExerciseProgressKind.Reps => ProgressMetric.MaxReps,
        _ => ProgressMetric.Time,
    };

    public IReadOnlyList<ProgressMetric> Metrics => Kind switch
    {
        ExerciseProgressKind.RepsAndWeight => [ProgressMetric.MaxWeight, ProgressMetric.OneRepMax, ProgressMetric.Volume, ProgressMetric.MaxReps],
        ExerciseProgressKind.Reps => [ProgressMetric.MaxReps, ProgressMetric.TotalReps],
        _ => [ProgressMetric.Time],
    };

    /// <summary>
    /// Metrics that count as a personal record, most important first. Volume and total reps are left out:
    /// they grow with the number of sets, not with strength.
    /// </summary>
    public IReadOnlyList<ProgressMetric> RecordMetrics => Kind switch
    {
        ExerciseProgressKind.RepsAndWeight => [ProgressMetric.MaxWeight, ProgressMetric.OneRepMax],
        ExerciseProgressKind.Reps => [ProgressMetric.MaxReps],
        _ => [ProgressMetric.Time],
    };

    public DateTime LastDate => Points[^1].Date;

    /// <summary>Points inside the period, oldest first.</summary>
    public IReadOnlyList<ExerciseProgressPoint> PointsIn(ProgressPeriod period)
    {
        var start = ProgressPeriodExtensions.GetStartDate(period);
        return [.. Points.Where(point => point.Date >= start)];
    }
}

public static class ProgressPeriodExtensions
{
    public static DateTime GetStartDate(ProgressPeriod period) => period switch
    {
        ProgressPeriod.Month => DateTime.Now.AddMonths(-1),
        ProgressPeriod.ThreeMonths => DateTime.Now.AddMonths(-3),
        ProgressPeriod.Year => DateTime.Now.AddYears(-1),
        _ => DateTime.MinValue,
    };
}
