using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific;
using TrainingDay.Maui.ViewModels;
using Application = Microsoft.Maui.Controls.Application;
using Entry = Microsoft.Maui.Controls.Entry;

namespace TrainingDay.Maui.Controls;

/// <summary>Bottom sheet for editing the repetitions and weight of one set.</summary>
public partial class SetEditSheet : BottomSheet
{
    private WindowSoftInputModeAdjust previousInputMode;

    public SetEditSheet()
    {
        InitializeComponent();
    }

    public void Open(SetEditRequest request)
    {
        if (!Show(new SetEditViewModel(request.Set, request.Exercise.HasWeight)))
        {
            return;
        }

        // Android's default only pans the focused entry into view, which leaves the Ok button behind the keyboard
        var androidConfig = Application.Current!.On<Microsoft.Maui.Controls.PlatformConfiguration.Android>();
        previousInputMode = androidConfig.GetWindowSoftInputModeAdjust();
        androidConfig.UseWindowSoftInputModeAdjust(WindowSoftInputModeAdjust.Resize);
    }

    public override void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        HideKeyboard(RepetitionsEntry);
        HideKeyboard(WeightEntry);
        Application.Current!.On<Microsoft.Maui.Controls.PlatformConfiguration.Android>().UseWindowSoftInputModeAdjust(previousInputMode);
        base.Close();
    }

    // taking the focus away isn't enough on Android: the keyboard stays open
    private static void HideKeyboard(Entry entry)
    {
        if (entry.IsFocused)
        {
            _ = entry.HideSoftInputAsync(CancellationToken.None);
            entry.Unfocus();
        }
    }

    private void OkButton_Clicked(object? sender, EventArgs e)
    {
        if (BindingContext is SetEditViewModel draft && draft.Apply())
        {
            Close();
        }
    }

    private void Entry_Focused(object? sender, FocusEventArgs e)
    {
        if (sender is not Entry entry)
        {
            return;
        }

        // after the platform has placed the cursor; typing then replaces the old value
        Dispatcher.Dispatch(() =>
        {
            entry.CursorPosition = 0;
            entry.SelectionLength = entry.Text?.Length ?? 0;
        });
    }
}
