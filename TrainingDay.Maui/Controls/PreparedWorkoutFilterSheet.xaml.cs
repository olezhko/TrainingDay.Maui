using TrainingDay.Maui.Models.PreparedWorkouts;
using TrainingDay.Maui.ViewModels;

namespace TrainingDay.Maui.Controls;

/// <summary>Bottom sheet with the filters of the prepared workouts. Closing it without the main button changes nothing.</summary>
public partial class PreparedWorkoutFilterSheet : BottomSheet
{
    private const double ContentHeightShare = 0.6; // keeps a part of the list visible above the sheet

    public PreparedWorkoutFilterSheet()
    {
        InitializeComponent();
        SizeChanged += (_, _) => UpdateContentHeight();
    }

    public event Action<PreparedWorkoutFilter>? Applied;

    public void Open(PreparedWorkoutFilterViewModel draft)
    {
        if (Show(draft))
        {
            _ = ContentScroll.ScrollToAsync(0, 0, false);
        }
    }

    private void ShowButton_Clicked(object? sender, EventArgs e)
    {
        if (IsOpen && BindingContext is PreparedWorkoutFilterViewModel draft)
        {
            Close();
            Applied?.Invoke(draft.ToFilter());
        }
    }

    private void UpdateContentHeight()
    {
        if (Height > 0)
        {
            ContentScroll.MaximumHeightRequest = Height * ContentHeightShare;
        }
    }
}
