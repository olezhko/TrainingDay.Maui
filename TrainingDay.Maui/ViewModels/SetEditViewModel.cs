using CommunityToolkit.Mvvm.Input;
using System.Globalization;
using System.Windows.Input;

namespace TrainingDay.Maui.ViewModels;

/// <summary>Draft of one set's repetitions and weight; the set itself only changes in <see cref="Apply"/>.</summary>
public class SetEditViewModel : BaseViewModel
{
    private const int MinRepetitions = 1;
    private const int MaxRepetitions = 999;
    private const double MaxWeight = 9999;
    private const double WeightStep = 2.5;

    private readonly WeightAndRepsViewModel set;
    private string repetitionsText;
    private string weightText;

    public SetEditViewModel(WeightAndRepsViewModel set, bool hasWeight)
    {
        this.set = set;
        HasWeight = hasWeight;
        repetitionsText = set.Repetitions.ToString(CultureInfo.CurrentCulture);
        weightText = set.WeightString;
    }

    public int Number => set.Number;

    public bool HasWeight { get; }

    public string RepetitionsText
    {
        get => repetitionsText;
        set
        {
            if (SetProperty(ref repetitionsText, value))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    }

    public string WeightText
    {
        get => weightText;
        set
        {
            if (SetProperty(ref weightText, value))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    }

    public bool IsValid => ParseRepetitions() != null && (!HasWeight || ParseWeight() != null);

    public ICommand IncreaseRepetitionsCommand => field ??= new RelayCommand(() => ChangeRepetitions(1));

    public ICommand DecreaseRepetitionsCommand => field ??= new RelayCommand(() => ChangeRepetitions(-1));

    public ICommand IncreaseWeightCommand => field ??= new RelayCommand(() => ChangeWeight(WeightStep));

    public ICommand DecreaseWeightCommand => field ??= new RelayCommand(() => ChangeWeight(-WeightStep));

    /// <returns>False, leaving the set as it was, when a value isn't valid.</returns>
    public bool Apply()
    {
        if (!IsValid)
        {
            return false;
        }

        set.Repetitions = ParseRepetitions()!.Value;
        if (HasWeight)
        {
            set.Weight = ParseWeight()!.Value;
        }

        return true;
    }

    private void ChangeRepetitions(int delta)
    {
        var value = Math.Clamp((ParseRepetitions() ?? 0) + delta, MinRepetitions, MaxRepetitions);
        RepetitionsText = value.ToString(CultureInfo.CurrentCulture);
    }

    private void ChangeWeight(double delta)
    {
        var value = Math.Clamp((ParseWeight() ?? 0) + delta, 0, MaxWeight);
        WeightText = value.ToString(CultureInfo.CurrentCulture);
    }

    private int? ParseRepetitions() =>
        int.TryParse(RepetitionsText, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
        && value is >= MinRepetitions and <= MaxRepetitions
            ? value
            : null;

    // a numeric keyboard may offer only one of the separators, whatever the app's language is
    private double? ParseWeight() =>
        double.TryParse(WeightText?.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
        && value <= MaxWeight
            ? value
            : null;
}
