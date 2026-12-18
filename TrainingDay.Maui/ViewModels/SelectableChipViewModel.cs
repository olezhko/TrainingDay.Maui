using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;
using TrainingDay.Maui.Extensions;
using TrainingDay.Maui.Resources.Strings;

namespace TrainingDay.Maui.ViewModels;

/// <summary>A chip that can be selected, shown with <c>SelectableChipTemplate</c>.</summary>
public abstract class SelectableChipViewModel : BaseViewModel
{
    private bool isSelected;

    protected SelectableChipViewModel(string text)
    {
        Text = text;
        TapCommand = new RelayCommand(OnTapped);
    }

    public string Text { get; }

    /// <summary>Text for screen readers; the colour alone doesn't tell them the state.</summary>
    public string AccessibleText => IsSelected ? AppResources.SelectedStateFormat.Fill(Text) : Text;

    public ICommand TapCommand { get; }

    public bool IsSelected
    {
        get => isSelected;
        set
        {
            if (SetProperty(ref isSelected, value))
            {
                OnPropertyChanged(nameof(AccessibleText));
            }
        }
    }

    protected abstract void OnTapped();
}

public sealed class SelectableChipViewModel<T>(T value, string text, Action<SelectableChipViewModel<T>> tapped) : SelectableChipViewModel(text)
{
    public T Value { get; } = value;

    protected override void OnTapped() => tapped(this);
}
