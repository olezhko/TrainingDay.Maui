using CommunityToolkit.Mvvm.Input;
using System.Globalization;
using System.Text.Json.Serialization;
using System.Windows.Input;

namespace TrainingDay.Maui.ViewModels;

public class WeightAndRepsViewModel : BaseViewModel
{
    public const double DefaultWeight = 0;
    public const int DefaultRepetitions = 15;

    public WeightAndRepsViewModel() { }

    /// <summary>A new set with the app-wide default weight and repetitions.</summary>
    public static WeightAndRepsViewModel CreateDefault() => new(DefaultWeight, DefaultRepetitions);

    public WeightAndRepsViewModel(double weight, int repetitions)
    {
        Weight = weight;
        Repetitions = repetitions;
    }

    private void ChangeFinished()
    {
        IsFinished = !IsFinished;
        OnPropertyChanged(nameof(IsFinished));
    }

    [JsonIgnore]
    public ICommand ChangeFinishedCommand => field ??= new RelayCommand(ChangeFinished);

    [JsonIgnore]
    private int number;

    [JsonIgnore]
    private int repetitions;

    [JsonIgnore]
    private double weight;

    /// <summary>1-based position in the exercise, kept up to date by <see cref="TrainingExerciseViewModel"/>.</summary>
    [JsonIgnore]
    public int Number
    {
        get => number;
        set => SetProperty(ref number, value);
    }

    public int Repetitions
    {
        get => repetitions;
        set
        {
            repetitions = value;
            OnPropertyChanged(nameof(Repetitions));
        }
    }

    public double Weight
    {
        get => weight;
        set
        {
            weight = value;
            OnPropertyChanged(nameof(Weight));
            OnPropertyChanged(nameof(WeightString));
        }
    }

    [JsonIgnore]
    public string WeightString => Weight.ToString(CultureInfo.CurrentCulture);

    [JsonIgnore]
    public bool IsFinished { get; set; }
}