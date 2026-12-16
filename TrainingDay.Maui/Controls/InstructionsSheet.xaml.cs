using TrainingDay.Maui.ViewModels;

namespace TrainingDay.Maui.Controls;

/// <summary>
/// Bottom sheet with an exercise's starting position, execution and advice. It's part of the workout page and not a popup
/// page for the same reason as <see cref="RestOverlay"/>: a modal would re-run the page's lifecycle handlers.
/// </summary>
public partial class InstructionsSheet : ContentView
{
    private const double ContentHeightShare = 0.6; // keeps a part of the workout visible above the sheet
    private const uint FadeLength = 150;

    public InstructionsSheet()
    {
        InitializeComponent();
        SizeChanged += (_, _) => UpdateContentHeight();
    }

    public event EventHandler? Closed;

    public bool IsOpen { get; private set; }

    public void Open(ImplementTrainingExerciseViewModel exercise)
    {
        if (IsOpen)
        {
            return;
        }

        IsOpen = true;
        BindingContext = exercise;
        Opacity = 0;
        IsVisible = true;
        _ = ContentScroll.ScrollToAsync(0, 0, false);
        _ = this.FadeToAsync(1, FadeLength);
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        IsVisible = false;
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void Backdrop_Tapped(object? sender, TappedEventArgs e) => Close();

    private void CloseButton_Clicked(object? sender, EventArgs e) => Close();

    private void UpdateContentHeight()
    {
        if (Height > 0)
        {
            ContentScroll.MaximumHeightRequest = Height * ContentHeightShare;
        }
    }
}
