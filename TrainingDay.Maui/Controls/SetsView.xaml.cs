using TrainingDay.Maui.ViewModels;

namespace TrainingDay.Maui.Controls;

/// <summary>An exercise's sets, one per line. The binding context is a <see cref="TrainingExerciseViewModel"/>.</summary>
public partial class SetsView : ContentView
{
    public static readonly BindableProperty CanMarkDoneProperty =
        BindableProperty.Create(nameof(CanMarkDone), typeof(bool), typeof(SetsView), false);

    public SetsView()
    {
        InitializeComponent();
    }

    public event EventHandler<SetEditRequest>? EditRequested;

    /// <summary>Shows the "mark as done" button; only a running workout has something to mark.</summary>
    public bool CanMarkDone
    {
        get => (bool)GetValue(CanMarkDoneProperty);
        set => SetValue(CanMarkDoneProperty, value);
    }

    private void EditButton_Clicked(object? sender, EventArgs e)
    {
        if (sender is BindableObject { BindingContext: WeightAndRepsViewModel set } && BindingContext is TrainingExerciseViewModel exercise)
        {
            EditRequested?.Invoke(this, new SetEditRequest(exercise, set));
        }
    }
}
