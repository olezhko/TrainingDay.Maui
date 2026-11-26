using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Services;
using TrainingDay.Maui.Views;

namespace TrainingDay.Maui.ViewModels.Pages;

/// <summary>List of exercises with how their main metric changed over the selected period.</summary>
public class ProgressPageViewModel : BaseViewModel
{
    private readonly IProgressService progressService;
    private IReadOnlyList<ExerciseProgress> allProgress = [];
    private ProgressPeriod selectedPeriod = ProgressPeriod.ThreeMonths;
    private string searchText = string.Empty;
    private bool isEmpty;

    public ProgressPageViewModel(IProgressService progressService)
    {
        this.progressService = progressService;
        ItemSelectedCommand = new AsyncRelayCommand<ExerciseProgressItemViewModel>(OpenItem);
    }

    public ObservableCollection<ExerciseProgressItemViewModel> Items { get; } = [];

    public IAsyncRelayCommand<ExerciseProgressItemViewModel> ItemSelectedCommand { get; }

    public ProgressPeriod SelectedPeriod
    {
        get => selectedPeriod;
        set
        {
            if (SetProperty(ref selectedPeriod, value))
                RefreshItems();
        }
    }

    public string SearchText
    {
        get => searchText;
        set
        {
            if (SetProperty(ref searchText, value ?? string.Empty))
                RefreshItems();
        }
    }

    /// <summary>True only after loading found nothing to show, so the empty state doesn't flash while loading.</summary>
    public bool IsEmpty
    {
        get => isEmpty;
        set => SetProperty(ref isEmpty, value);
    }

    public async Task LoadDataAsync()
    {
        IsBusy = true;
        try
        {
            // Parses the whole history; keep it off the UI thread
            allProgress = await Task.Run(progressService.GetAll);
            RefreshItems();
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

    private void RefreshItems()
    {
        var search = SearchText.Trim();
        var items = allProgress
            .Where(item => search.Length == 0 || item.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase))
            .Select(item => new { Progress = item, Points = item.PointsIn(SelectedPeriod) })
            .Where(item => item.Points.Count >= 2)
            .OrderByDescending(item => item.Progress.LastDate)
            .Select(item => new ExerciseProgressItemViewModel(item.Progress, item.Points))
            .ToList();

        Items.Clear();
        foreach (var item in items)
        {
            Items.Add(item);
        }

        // A search with no matches is not "no data": keep the empty state for a truly empty period
        IsEmpty = items.Count == 0 && search.Length == 0;
    }

    private static async Task OpenItem(ExerciseProgressItemViewModel? item)
    {
        if (item == null)
            return;

        await Shell.Current.GoToAsync(nameof(ExerciseProgressPage), new Dictionary<string, object>
        {
            [ExerciseProgressPageViewModel.KeyParameter] = item.Key,
        });
    }
}
