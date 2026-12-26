using TrainingDay.Maui.Resources.Strings;
using TrainingDay.Maui.Services;

namespace TrainingDay.Maui.Controls;

/// <summary>
/// Rest timer shown over the whole workout page. It isn't a popup page on purpose: a modal per set would re-run the
/// page's appearing / navigated handlers in the middle of a workout.
/// </summary>
public partial class RestOverlay : ContentView
{
    private const int AdjustSeconds = 15;
    private const int LastSeconds = 3;
    private const double MinRingSize = 160;
    private const double MaxRingSize = 280;
    private const double RingHeightShare = 0.34; // leaves room for the buttons on small screens
    private const double MaxTimeFontSize = 80;
    private const double HorizontalSpacing = 72; // card margin + padding on both sides

    private static readonly TimeSpan AdjustStep = TimeSpan.FromSeconds(AdjustSeconds);

    private readonly RestTimer restTimer = new(TimeProvider.System);
    private readonly RingDrawable ringDrawable = new();
    private readonly IRestSoundPlayer? soundPlayer;
    private IDispatcherTimer? ticker;

    public RestOverlay()
    {
        InitializeComponent();

        // resolved here, not on the first beep, so the sound is loaded in time
        soundPlayer = IPlatformApplication.Current?.Services.GetService<IRestSoundPlayer>();

        Ring.Drawable = ringDrawable;
        SubtractButton.Text = string.Format(AppResources.RestSubtractSecondsFormat, AdjustSeconds);
        AddButton.Text = string.Format(AppResources.RestAddSecondsFormat, AdjustSeconds);
        SemanticProperties.SetDescription(SubtractButton, string.Format(AppResources.RestSubtractSecondsDescription, AdjustSeconds));
        SemanticProperties.SetDescription(AddButton, string.Format(AppResources.RestAddSecondsDescription, AdjustSeconds));
        SizeChanged += (_, _) => UpdateRingSize();
    }

    /// <summary>Raised once per rest when the time is up or the user ends it, but not after <see cref="Stop"/>.</summary>
    public event EventHandler? RestEnded;

    public bool IsRunning => restTimer.IsRunning;

    public string RemainingText
    {
        get
        {
            // rounded up, so 0:00 is only reached when the rest is really over
            var seconds = (int)Math.Ceiling(restTimer.Remaining.TotalSeconds);
            return $"{seconds / 60}:{seconds % 60:D2}";
        }
    }

    /// <returns>False when a rest is already running or the duration is zero.</returns>
    public bool Start(TimeSpan duration, string nextUpText)
    {
        if (!restTimer.Start(duration))
        {
            return false;
        }

        NextUpLabel.Text = nextUpText;
        NextUpLabel.IsVisible = !string.IsNullOrEmpty(nextUpText);
        UpdateTime();
        IsVisible = true;

        if (ticker == null)
        {
            ticker = Dispatcher.CreateTimer();
            ticker.Interval = TimeSpan.FromMilliseconds(250);
            ticker.Tick += Ticker_Tick;
        }

        ticker.Start();
        SemanticScreenReader.Announce($"{AppResources.Rest} {RemainingText}. {nextUpText}");
        return true;
    }

    /// <summary>Closes the rest without <see cref="RestEnded"/>, e.g. when the workout ends.</summary>
    public void Stop() => Close();

    private void Ticker_Tick(object? sender, EventArgs e) => Refresh();

    private void SubtractButton_Clicked(object? sender, EventArgs e)
    {
        if (restTimer.Remaining <= AdjustStep)
        {
            End();
            return;
        }

        restTimer.Adjust(-AdjustStep);
        Refresh();
    }

    private void AddButton_Clicked(object? sender, EventArgs e)
    {
        restTimer.Adjust(AdjustStep);
        Refresh();
    }

    private void FinishButton_Clicked(object? sender, EventArgs e) => End();

    private void Refresh()
    {
        if (restTimer.IsRunning && restTimer.Remaining <= TimeSpan.Zero)
        {
            End();
            return;
        }

        if (restTimer.TryTakeCountdownSecond() && Settings.IsRestSoundEnabled)
        {
            soundPlayer?.PlayBeep();
        }

        UpdateTime();
    }

    private void End()
    {
        if (!Close())
        {
            return;
        }

        SemanticScreenReader.Announce(AppResources.RestFinishedAnnouncement);
        RestEnded?.Invoke(this, EventArgs.Empty);
    }

    // The only way out of a rest: the timer and a tap can come at the same moment, the second one finds nothing to close
    private bool Close()
    {
        if (!restTimer.IsRunning)
        {
            return false;
        }

        restTimer.Stop();
        ticker?.Stop();
        IsVisible = false;
        return true;
    }

    private void UpdateTime()
    {
        TimeLabel.Text = RemainingText;

        var isLastSeconds = restTimer.Remaining <= TimeSpan.FromSeconds(LastSeconds);
        if (isLastSeconds)
        {
            TimeLabel.TextColor = Colors.Red;
        }
        else
        {
            TimeLabel.SetAppThemeColor(Label.TextColorProperty, Colors.Black, Colors.White);
        }

        ringDrawable.Progress = (float)restTimer.Progress;
        ringDrawable.Color = isLastSeconds ? Colors.Red : Colors.Orange;
        Ring.Invalidate();
    }

    private void UpdateRingSize()
    {
        if (Width <= 0 || Height <= 0)
        {
            return;
        }

        var size = Math.Clamp(Math.Min(Width - HorizontalSpacing, Height * RingHeightShare), MinRingSize, MaxRingSize);
        RingContainer.WidthRequest = RingContainer.HeightRequest = size;
        TimeLabel.FontSize = MaxTimeFontSize * size / MaxRingSize;
    }

    private sealed class RingDrawable : IDrawable
    {
        private const float Thickness = 10;

        public float Progress { get; set; }

        public Color Color { get; set; } = Colors.Orange;

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var bounds = dirtyRect.Inflate(-Thickness, -Thickness);
            canvas.StrokeSize = Thickness;
            canvas.StrokeLineCap = LineCap.Round;

            canvas.StrokeColor = Colors.Gray.WithAlpha(0.3f);
            canvas.DrawEllipse(bounds);

            if (Progress <= 0)
            {
                return;
            }

            canvas.StrokeColor = Color;
            if (Progress >= 1)
            {
                canvas.DrawEllipse(bounds); // a 360° arc would start and end at the same point and draw nothing
            }
            else
            {
                canvas.DrawArc(bounds, 90, 90 - (360 * Progress), true, false);
            }
        }
    }
}
