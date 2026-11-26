using TrainingDay.Maui.Models;

namespace TrainingDay.Maui.Controls;

/// <summary>Month / 3 months / Year / All switch used by the progress pages.</summary>
public partial class ProgressPeriodSelector : ContentView
{
    public static readonly BindableProperty SelectedPeriodProperty = BindableProperty.Create(
        nameof(SelectedPeriod), typeof(ProgressPeriod), typeof(ProgressPeriodSelector), ProgressPeriod.ThreeMonths, BindingMode.TwoWay);

    public ProgressPeriodSelector()
    {
        InitializeComponent();
    }

    public ProgressPeriod SelectedPeriod
    {
        get => (ProgressPeriod)GetValue(SelectedPeriodProperty);
        set => SetValue(SelectedPeriodProperty, value);
    }

    private void Period_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: ProgressPeriod period })
        {
            SelectedPeriod = period;
        }
    }
}
