using TrainingDay.Maui.Models;
using TrainingDay.Maui.Resources.Strings;

namespace TrainingDay.Maui.ViewModels;

/// <summary>A body area on the filter page: a header that selects / clears the whole group plus its muscle chips.</summary>
public sealed class MuscleGroupItem : BaseViewModel
{
    public MuscleGroupItem(MuscleGroup group, IReadOnlyList<MuscleCheckItem> muscles)
    {
        Group = group;
        Muscles = muscles;
        Title = group switch
        {
            MuscleGroup.Chest => AppResources.MuscleGroupChest,
            MuscleGroup.Back => AppResources.MuscleGroupBack,
            MuscleGroup.Shoulders => AppResources.MuscleGroupShoulders,
            MuscleGroup.Arms => AppResources.MuscleGroupArms,
            MuscleGroup.Abdominals => AppResources.MuscleGroupAbs,
            MuscleGroup.Legs => AppResources.MuscleGroupLegs,
            _ => AppResources.MuscleGroupOther,
        };
    }

    public MuscleGroup Group { get; }

    public string Title { get; }

    public IReadOnlyList<MuscleCheckItem> Muscles { get; }

    /// <summary>A group with one muscle is selected via its header alone, so no chips are shown.</summary>
    public bool HasSeveralMuscles => Muscles.Count > 1;

    public int SelectedCount => Muscles.Count(muscle => muscle.IsChecked);

    public bool IsAllSelected => SelectedCount == Muscles.Count;

    public bool IsPartiallySelected => SelectedCount > 0 && !IsAllSelected;

    public bool HasSelection => SelectedCount > 0;

    /// <summary>"2 of 5"; only shown for groups with several muscles.</summary>
    public string SelectionText => string.Format(AppResources.MuscleGroupSelectedFormat, SelectedCount, Muscles.Count);

    public string SemanticDescription => HasSeveralMuscles ? $"{Title}, {SelectionText}" : Title;

    /// <summary>Call after any of <see cref="Muscles"/> changed its <see cref="MuscleCheckItem.IsChecked"/>.</summary>
    public void Refresh()
    {
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(IsAllSelected));
        OnPropertyChanged(nameof(IsPartiallySelected));
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(SelectionText));
        OnPropertyChanged(nameof(SemanticDescription));
    }
}
