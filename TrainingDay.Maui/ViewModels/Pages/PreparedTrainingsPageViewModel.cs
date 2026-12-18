using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System.Windows.Input;
using TrainingDay.Common.Extensions;
using TrainingDay.Maui.Extensions;
using TrainingDay.Maui.Mappers;
using TrainingDay.Maui.Models.Messages;
using TrainingDay.Maui.Models.PreparedWorkouts;
using TrainingDay.Maui.Models.Questions;
using TrainingDay.Maui.Resources.Strings;
using TrainingDay.Maui.Services;
using TrainingDay.Maui.Views;

namespace TrainingDay.Maui.ViewModels.Pages;

public sealed class PreparedTrainingsPageViewModel : BaseViewModel
{
    private readonly IPreparedWorkoutService preparedWorkoutService;
    private IReadOnlyList<PreparedTrainingViewModel> allWorkouts = [];
    private IReadOnlyList<PreparedTrainingViewModel> workouts = [];
    private PreparedWorkoutFilter filter = new();
    private bool isLoaded;
    private string newTrainingName = string.Empty;

    public PreparedTrainingsPageViewModel(IPreparedWorkoutService preparedWorkoutService)
    {
        this.preparedWorkoutService = preparedWorkoutService;

        // null stands for "all"
        Goals =
        [
            new(null, AppResources.PreparedGoalAll, SelectGoal) { IsSelected = true },
            .. Enum.GetValues<PreparedWorkoutGoal>().Select(goal => new SelectableChipViewModel<PreparedWorkoutGoal?>(goal, PreparedWorkoutFormatter.GetName(goal), SelectGoal)),
        ];

        CreateNewTrainingCommand = new AsyncRelayCommand(AddNewTraining);
        NavigateToQuestionsCommand = new AsyncRelayCommand(NavigateToQuestions);
        ItemSelectedCommand = new AsyncRelayCommand<PreparedTrainingViewModel>(ItemSelected);
        ResetFiltersCommand = new RelayCommand(ResetFilters);
    }

    public ICommand CreateNewTrainingCommand { get; }

    public ICommand NavigateToQuestionsCommand { get; }

    public ICommand ItemSelectedCommand { get; }

    public ICommand ResetFiltersCommand { get; }

    public IReadOnlyList<SelectableChipViewModel<PreparedWorkoutGoal?>> Goals { get; }

    /// <summary>Workouts matching the goal and the filter.</summary>
    public IReadOnlyList<PreparedTrainingViewModel> Workouts
    {
        get => workouts;
        private set => SetProperty(ref workouts, value);
    }

    public int ActiveFilterCount => filter.ActiveCount;

    public bool HasActiveFilters => filter.ActiveCount > 0;

    public bool IsNothingFound => isLoaded && Workouts.Count == 0;

    public string FilterAccessibleText => HasActiveFilters ? $"{AppResources.FilterString}, {ActiveFilterCount}" : AppResources.FilterString;

    /// <summary>Loads the catalogue once; coming back from another page keeps the list and the filters.</summary>
    public async Task LoadAsync()
    {
        if (isLoaded)
        {
            return;
        }

        try
        {
            var items = await preparedWorkoutService.GetWorkoutsAsync();
            allWorkouts = items.Select(item => new PreparedTrainingViewModel(item)).ToList();
            isLoaded = true;
            UpdateWorkouts();
        }
        catch (Exception e)
        {
            LoggingService.TrackError(e);
        }
    }

    public PreparedWorkoutFilterViewModel CreateFilterDraft() => new(allWorkouts.Select(item => item.Workout).ToList(), filter);

    public void ApplyFilter(PreparedWorkoutFilter newFilter)
    {
        filter = newFilter;
        LoggingService.TrackEvent($"{nameof(PreparedTrainingsPage)}: filter applied, equipment {filter.IsNoEquipment || filter.Equipment.Count > 0}, length {filter.Lengths.Count > 0}, level {filter.Levels.Count > 0}, muscles {filter.Targets.Count > 0}");
        UpdateWorkouts();
    }

    private void SelectGoal(SelectableChipViewModel<PreparedWorkoutGoal?> selected)
    {
        if (selected.IsSelected)
        {
            return;
        }

        SetGoal(selected.Value);
        LoggingService.TrackEvent($"{nameof(PreparedTrainingsPage)}: goal {selected.Value?.ToString() ?? "All"}");
        UpdateWorkouts();
    }

    private void SetGoal(PreparedWorkoutGoal? goal)
    {
        foreach (var chip in Goals)
        {
            chip.IsSelected = chip.Value == goal;
        }

        filter = filter with { Goal = goal };
    }

    private void ResetFilters()
    {
        filter = new PreparedWorkoutFilter();
        SetGoal(null);
        UpdateWorkouts();
    }

    private void UpdateWorkouts()
    {
        Workouts = allWorkouts.Where(item => filter.Matches(item.Workout)).ToList();
        OnPropertyChanged(nameof(ActiveFilterCount));
        OnPropertyChanged(nameof(HasActiveFilters));
        OnPropertyChanged(nameof(FilterAccessibleText));
        OnPropertyChanged(nameof(IsNothingFound));
        if (IsNothingFound)
        {
            LoggingService.TrackEvent($"{nameof(PreparedTrainingsPage)}: nothing found");
        }
    }

    private static async Task NavigateToQuestions()
    {
        await Shell.Current.GoToAsync(nameof(WorkoutQuestinariumPage));
    }

    private static async Task ItemSelected(PreparedTrainingViewModel? selected)
    {
        if (selected is null)
        {
            return;
        }

        await Shell.Current.GoToAsync(nameof(PreparedWorkoutPreviewPage), new ShellNavigationQueryParameters
        {
            [nameof(PreparedWorkout)] = selected.Workout,
        });
    }

    #region Create new
    private async Task AddNewTraining()
    {
        var result = await MessageManager.DisplayPromptAsync(AppResources.CreateNewString, AppResources.EnterTrainingName,
            AppResources.OkString, AppResources.CancelString, AppResources.NameString);
        if (result.IsNotNullOrEmpty())
        {
            newTrainingName = result;
            SubscribeMessages();

            await Shell.Current.GoToAsync(nameof(ExerciseListPage));

            await MessageManager.DisplayAlert(AppResources.AdviceString,
                AppResources.MarkTheRequiredExercisesAndPressFormat.Fill(AppResources.SelectString), AppResources.OkString);
            LoggingService.TrackEvent($"{GetType().Name}: Training Created");
        }
    }

    private void SubscribeMessages()
    {
        UnsubscribeMessages();
        WeakReferenceMessenger.Default.Register<ExercisesSelectFinishedMessage>(this, (_, args) =>
        {
            var exercises = args.Selected
                .Select(item => item.GetExercise())
                .Select(exercise => new GeneratedWorkoutExercise(
                    exercise,
                    TrainingExerciseMapper.ToWeightAndRepsString(TrainingExerciseViewModel.Create(exercise)),
                    SuperSetNumber: 0))
                .ToList();

            // synchronous: the trainings page reloads right after this message
            preparedWorkoutService.CreateTraining(newTrainingName, exercises);

            UnsubscribeMessages();
            LoggingService.TrackEvent("PreparedTrainingsPageViewModel: AddExercises finished");
        });
    }

    private void UnsubscribeMessages()
    {
        WeakReferenceMessenger.Default.Unregister<ExercisesSelectFinishedMessage>(this);
    }
    #endregion
}
