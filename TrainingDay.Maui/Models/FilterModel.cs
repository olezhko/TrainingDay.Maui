using CommunityToolkit.Mvvm.ComponentModel;
using TrainingDay.Common.Models;

namespace TrainingDay.Maui.Models;

public sealed class FilterModel : ObservableObject
{
    private string? nameFilter = null;
    private List<MusclesEnum> currentMuscles;
    private bool isNoEquipmentFilter;
    private bool isBarbellExists;
    private bool isDumbbellExists;
    private bool isResistanceBandExists;
    private int difficultyLevel;

    public string? NameFilter { get => nameFilter; set => SetProperty(ref nameFilter, value); }
    public List<MusclesEnum> Muscles { get => currentMuscles; set => SetProperty(ref currentMuscles, value); }

    public bool IsNoEquipmentFilter { get => isNoEquipmentFilter; set => SetProperty(ref isNoEquipmentFilter, value); }
    public bool IsBarbellExists { get => isBarbellExists; set => SetProperty(ref isBarbellExists, value); }
    public bool IsDumbbellExists { get => isDumbbellExists; set => SetProperty(ref isDumbbellExists, value); }
    public bool IsResistanceBandExists { get => isResistanceBandExists; set => SetProperty(ref isResistanceBandExists, value); }
    public int DifficultyLevel { get => difficultyLevel; set => SetProperty(ref difficultyLevel, value); }

    public FilterModel()
    {
        Muscles = [];
    }

    public FilterModel Clone() => new()
    {
        NameFilter = NameFilter,
        Muscles = [.. Muscles],
        IsNoEquipmentFilter = IsNoEquipmentFilter,
        IsBarbellExists = IsBarbellExists,
        IsDumbbellExists = IsDumbbellExists,
        IsResistanceBandExists = IsResistanceBandExists,
        DifficultyLevel = DifficultyLevel,
    };
}