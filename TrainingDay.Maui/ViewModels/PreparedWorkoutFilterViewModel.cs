using CommunityToolkit.Mvvm.Input;
using System.Globalization;
using System.Windows.Input;
using TrainingDay.Maui.Extensions;
using TrainingDay.Maui.Models.PreparedWorkouts;
using TrainingDay.Maui.Models.Questions;
using TrainingDay.Maui.Resources.Strings;

namespace TrainingDay.Maui.ViewModels;

/// <summary>Draft of the prepared workout filter, edited in the filter sheet. Nothing is applied until the sheet says so.</summary>
public sealed class PreparedWorkoutFilterViewModel : BaseViewModel
{
    private static readonly WorkoutEquipment[] EquipmentOptions =
    [
        WorkoutEquipment.Dumbbells,
        WorkoutEquipment.Barbell,
        WorkoutEquipment.Bench,
        WorkoutEquipment.Machines,
        WorkoutEquipment.PullUpBar,
        WorkoutEquipment.ResistanceBand,
    ];

    private readonly IReadOnlyList<PreparedWorkout> workouts;
    private readonly PreparedWorkoutGoal? goal;

    public PreparedWorkoutFilterViewModel(IReadOnlyList<PreparedWorkout> workouts, PreparedWorkoutFilter filter)
    {
        this.workouts = workouts;
        goal = filter.Goal;

        // null stands for "no equipment"
        Equipment =
        [
            new(null, AppResources.FilterNoEquipment, ToggleEquipment) { IsSelected = filter.IsNoEquipment },
            .. EquipmentOptions.Select(item => new SelectableChipViewModel<WorkoutEquipment?>(item, PreparedWorkoutFormatter.GetName(item), ToggleEquipment)
            {
                IsSelected = !filter.IsNoEquipment && filter.Equipment.Contains(item),
            }),
        ];
        Lengths = CreateChips(filter.Lengths, PreparedWorkoutFormatter.GetName);
        Levels = CreateChips(filter.Levels, PreparedWorkoutFormatter.GetName);
        Targets = CreateChips(filter.Targets, PreparedWorkoutFormatter.GetName);
        ResetCommand = new RelayCommand(Reset);
    }

    public IReadOnlyList<SelectableChipViewModel<WorkoutEquipment?>> Equipment { get; }

    public IReadOnlyList<SelectableChipViewModel<PreparedWorkoutLength>> Lengths { get; }

    public IReadOnlyList<SelectableChipViewModel<WorkoutLevel>> Levels { get; }

    public IReadOnlyList<SelectableChipViewModel<PreparedWorkoutTarget>> Targets { get; }

    public ICommand ResetCommand { get; }

    public int MatchCount => workouts.Count(ToFilter().Matches);

    public string ShowText => MatchCount.ToPluralString(
        AppResources.Culture ?? CultureInfo.CurrentUICulture, AppResources.ShowWorkoutsOne, AppResources.ShowWorkoutsFew, AppResources.ShowWorkoutsMany);

    public bool HasSelection => ToFilter().ActiveCount > 0;

    /// <summary>The filter as currently selected, with the goal it was opened with.</summary>
    public PreparedWorkoutFilter ToFilter() => new()
    {
        Goal = goal,
        IsNoEquipment = Equipment.Any(chip => chip.Value is null && chip.IsSelected),
        Equipment = GetSelected(Equipment).OfType<WorkoutEquipment>().ToList(),
        Lengths = GetSelected(Lengths),
        Levels = GetSelected(Levels),
        Targets = GetSelected(Targets),
    };

    private static List<T> GetSelected<T>(IEnumerable<SelectableChipViewModel<T>> chips) =>
        chips.Where(chip => chip.IsSelected).Select(chip => chip.Value).ToList();

    private List<SelectableChipViewModel<T>> CreateChips<T>(IReadOnlyCollection<T> selected, Func<T, string> getName)
        where T : struct, Enum =>
        Enum.GetValues<T>()
            .Select(value => new SelectableChipViewModel<T>(value, getName(value), Toggle) { IsSelected = selected.Contains(value) })
            .ToList();

    private void Toggle(SelectableChipViewModel chip)
    {
        chip.IsSelected = !chip.IsSelected;
        NotifyChanged();
    }

    private void ToggleEquipment(SelectableChipViewModel<WorkoutEquipment?> chip)
    {
        chip.IsSelected = !chip.IsSelected;
        if (chip.IsSelected)
        {
            // "No equipment" and actual equipment exclude each other
            foreach (var other in Equipment.Where(item => item.Value.HasValue != chip.Value.HasValue))
            {
                other.IsSelected = false;
            }
        }

        NotifyChanged();
    }

    private void Reset()
    {
        foreach (var chip in Equipment.Cast<SelectableChipViewModel>().Concat(Lengths).Concat(Levels).Concat(Targets))
        {
            chip.IsSelected = false;
        }

        NotifyChanged();
    }

    private void NotifyChanged()
    {
        OnPropertyChanged(nameof(MatchCount));
        OnPropertyChanged(nameof(ShowText));
        OnPropertyChanged(nameof(HasSelection));
    }
}
