using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;
using TrainingDay.Maui.Models.PreparedWorkouts;
using TrainingDay.Maui.Resources.Strings;
using TrainingDay.Maui.Services;
using TrainingDay.Maui.Views;

namespace TrainingDay.Maui.ViewModels.Pages;

public sealed class PreparedWorkoutPreviewPageViewModel : BaseViewModel, IQueryAttributable
{
    private readonly IPreparedWorkoutService preparedWorkoutService;
    private PreparedWorkout? workout;

    public PreparedWorkoutPreviewPageViewModel(IPreparedWorkoutService preparedWorkoutService)
    {
        this.preparedWorkoutService = preparedWorkoutService;
        AddCommand = new AsyncRelayCommand(AddAsync);
    }

    public ICommand AddCommand { get; }

    public string Name => workout?.Definition.Name ?? string.Empty;

    public string Description => workout?.Definition.Description ?? string.Empty;

    public ImageSource? Image { get; private set; }

    public string Facts { get; private set; } = string.Empty;

    public string EquipmentText { get; private set; } = string.Empty;

    public string TargetsText { get; private set; } = string.Empty;

    public bool HasSuggestedWeights { get; private set; }

    public IReadOnlyList<PreparedWorkoutExerciseViewModel> Exercises { get; private set; } = [];

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(nameof(PreparedWorkout), out var value) && value is PreparedWorkout preparedWorkout)
        {
            Load(preparedWorkout);
        }
    }

    private void Load(PreparedWorkout preparedWorkout)
    {
        workout = preparedWorkout;
        var definition = preparedWorkout.Definition;
        Image = ImageSource.FromResource(definition.ImageResource, typeof(PreparedWorkoutPreviewPageViewModel).Assembly);
        Facts = PreparedWorkoutFormatter.FormatFacts(definition);
        EquipmentText = PreparedWorkoutFormatter.FormatEquipment(preparedWorkout.Equipment);
        TargetsText = string.Join(", ", definition.Targets.Select(PreparedWorkoutFormatter.GetName));

        var weightUnit = ProgressFormatter.WeightUnit;
        var openedSuperSets = new HashSet<int>();
        Exercises = preparedWorkout.Exercises
            .Select(item => new PreparedWorkoutExerciseViewModel(
                item,
                item.SuperSetNumber != 0 && openedSuperSets.Add(item.SuperSetNumber)
                    ? preparedWorkout.Exercises.Count(other => other.SuperSetNumber == item.SuperSetNumber)
                    : 0,
                weightUnit))
            .ToList();
        HasSuggestedWeights = Exercises.Any(item => item.HasWeight);

        OnPropertyChanged(string.Empty);
        LoggingService.TrackEvent($"{nameof(PreparedWorkoutPreviewPage)}: opened {definition.NameKey}");
    }

    private async Task AddAsync()
    {
        if (workout is null)
        {
            return;
        }

        try
        {
            var trainingId = await Task.Run(() => preparedWorkoutService.CreateTraining(workout.Definition.Name, workout.Exercises));
            LoggingService.TrackEvent($"{nameof(PreparedWorkoutPreviewPage)}: added {workout.Definition.NameKey}");
            await Shell.Current.GoToAsync($"//workouts/{nameof(TrainingExercisesPage)}?{nameof(TrainingExercisesPageViewModel.ItemId)}={trainingId}");
        }
        catch (Exception e)
        {
            LoggingService.TrackError(e);
            await MessageManager.DisplayAlert(AppResources.AddToMyTrainings, AppResources.GenericErrorString, AppResources.OkString);
        }
    }
}
