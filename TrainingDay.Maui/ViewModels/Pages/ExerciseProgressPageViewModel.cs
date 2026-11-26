using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Microcharts;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Services;

namespace TrainingDay.Maui.ViewModels.Pages;

/// <summary>A metric chip on the detail page.</summary>
public sealed class ProgressMetricOption : BaseViewModel
{
    private bool isSelected;

    public ProgressMetricOption(ProgressMetric metric)
    {
        Metric = metric;
        Name = ProgressFormatter.GetMetricName(metric);
    }

    public ProgressMetric Metric { get; }

    public string Name { get; }

    public bool IsSelected
    {
        get => isSelected;
        set => SetProperty(ref isSelected, value);
    }
}

/// <summary>A personal record: the best value of a metric over the whole history.</summary>
public sealed record ProgressRecord(string Name, string Value, string Date);

/// <summary>Chart, first / latest / change summary and personal records of one exercise.</summary>
public class ExerciseProgressPageViewModel : BaseViewModel, IQueryAttributable
{
    public const string KeyParameter = "Key";

    private readonly IProgressService progressService;
    private ExerciseProgress? progress;
    private ProgressPeriod selectedPeriod = ProgressPeriod.ThreeMonths;
    private ProgressMetric selectedMetric;
    private string name = string.Empty;
    private LineChart? chart;
    private string firstText = string.Empty;
    private string latestText = string.Empty;
    private string changeText = string.Empty;
    private bool isImproved;
    private bool isDeclined;
    private bool hasPeriodData;

    public ExerciseProgressPageViewModel(IProgressService progressService)
    {
        this.progressService = progressService;
        SelectMetricCommand = new RelayCommand<ProgressMetricOption>(option =>
        {
            if (option != null)
                SelectMetric(option.Metric);
        });
    }

    public ObservableCollection<ProgressMetricOption> Metrics { get; } = [];

    public ObservableCollection<ProgressRecord> Records { get; } = [];

    public IRelayCommand<ProgressMetricOption> SelectMetricCommand { get; }

    public string Name { get => name; set => SetProperty(ref name, value); }

    public LineChart? Chart { get => chart; set => SetProperty(ref chart, value); }

    public string FirstText { get => firstText; set => SetProperty(ref firstText, value); }

    public string LatestText { get => latestText; set => SetProperty(ref latestText, value); }

    public string ChangeText { get => changeText; set => SetProperty(ref changeText, value); }

    public bool IsImproved { get => isImproved; set => SetProperty(ref isImproved, value); }

    public bool IsDeclined { get => isDeclined; set => SetProperty(ref isDeclined, value); }

    /// <summary>False when the period has no workouts for this exercise: the page shows a hint instead of the chart.</summary>
    public bool HasPeriodData { get => hasPeriodData; set => SetProperty(ref hasPeriodData, value); }

    public bool ShowMetrics => Metrics.Count > 1;

    public bool HasRecords => Records.Count > 0;

    public ProgressPeriod SelectedPeriod
    {
        get => selectedPeriod;
        set
        {
            if (SetProperty(ref selectedPeriod, value))
                RefreshChart();
        }
    }

    public async void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue(KeyParameter, out var value) || value is not string key)
            return;

        IsBusy = true;
        try
        {
            progress = await Task.Run(() => progressService.Get(key));
            if (progress == null)
                return;

            Name = progress.Name;
            Metrics.Clear();
            foreach (var metric in progress.Metrics)
            {
                Metrics.Add(new ProgressMetricOption(metric));
            }

            OnPropertyChanged(nameof(ShowMetrics));
            FillRecords(progress);
            SelectMetric(progress.MainMetric);
        }
        catch (Exception ex)
        {
            LoggingService.TrackError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void SelectMetric(ProgressMetric metric)
    {
        selectedMetric = metric;
        foreach (var option in Metrics)
        {
            option.IsSelected = option.Metric == metric;
        }

        RefreshChart();
    }

    private void RefreshChart()
    {
        if (progress == null)
            return;

        var points = progress.PointsIn(SelectedPeriod);
        HasPeriodData = points.Count > 0;
        Chart = ProgressChartBuilder.BuildDetail(points, selectedMetric);
        if (!HasPeriodData)
            return;

        var first = points[0].GetValue(selectedMetric);
        var last = points[^1].GetValue(selectedMetric);
        var delta = last - first;

        FirstText = ProgressFormatter.FormatValue(selectedMetric, first);
        LatestText = ProgressFormatter.FormatValue(selectedMetric, last);
        ChangeText = points.Count > 1 ? ProgressFormatter.FormatDelta(selectedMetric, delta) : "—";
        IsImproved = points.Count > 1 && delta > 0.01;
        IsDeclined = points.Count > 1 && delta < -0.01;
    }

    private void FillRecords(ExerciseProgress item)
    {
        Records.Clear();
        foreach (var metric in item.Metrics)
        {
            // Earliest point with the best value: the day the record was set
            var best = item.Points
                .OrderByDescending(point => point.GetValue(metric))
                .ThenBy(point => point.Date)
                .First();

            if (best.GetValue(metric) <= 0)
                continue;

            Records.Add(new ProgressRecord(
                ProgressFormatter.GetMetricName(metric),
                ProgressFormatter.FormatValue(metric, best.GetValue(metric)),
                ProgressFormatter.FormatDate(best.Date)));
        }

        OnPropertyChanged(nameof(HasRecords));
    }
}
