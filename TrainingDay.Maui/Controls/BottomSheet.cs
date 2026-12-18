namespace TrainingDay.Maui.Controls;

/// <summary>
/// Base for sheets shown over a page. They are part of the page and not a popup page for the same reason as
/// <see cref="RestOverlay"/>: a modal would re-run the page's lifecycle handlers.
/// </summary>
public abstract class BottomSheet : ContentView
{
    private const uint FadeLength = 150;

    protected BottomSheet()
    {
        IsVisible = false;
    }

    public event EventHandler? Closed;

    public bool IsOpen { get; private set; }

    /// <returns>False when the sheet is already open.</returns>
    protected bool Show(object content)
    {
        if (IsOpen)
        {
            return false;
        }

        IsOpen = true;
        BindingContext = content;
        Opacity = 0;
        IsVisible = true;
        _ = this.FadeToAsync(1, FadeLength);
        return true;
    }

    public virtual void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        IsVisible = false;
        Closed?.Invoke(this, EventArgs.Empty);
    }

    protected void Backdrop_Tapped(object? sender, TappedEventArgs e) => Close();

    protected void CloseButton_Clicked(object? sender, EventArgs e) => Close();
}
