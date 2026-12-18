using TrainingDay.Maui.ViewModels.Pages;

namespace TrainingDay.Maui.Views;

public partial class PreparedWorkoutPreviewPage : ContentPage
{
    public PreparedWorkoutPreviewPage(PreparedWorkoutPreviewPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
