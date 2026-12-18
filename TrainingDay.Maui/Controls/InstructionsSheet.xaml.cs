using TrainingDay.Maui.ViewModels;

namespace TrainingDay.Maui.Controls;

/// <summary>Bottom sheet with an exercise's starting position, execution and advice.</summary>
public partial class InstructionsSheet : BottomSheet
{
    private const double ContentHeightShare = 0.6; // keeps a part of the workout visible above the sheet

    public InstructionsSheet()
    {
        InitializeComponent();
        SizeChanged += (_, _) => UpdateContentHeight();
    }

    public void Open(ImplementTrainingExerciseViewModel exercise)
    {
        if (Show(exercise))
        {
            _ = ContentScroll.ScrollToAsync(0, 0, false);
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
