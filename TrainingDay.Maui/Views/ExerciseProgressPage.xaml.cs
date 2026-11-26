using TrainingDay.Maui.ViewModels.Pages;

namespace TrainingDay.Maui.Views;

/// <summary>Progress chart and personal records of one exercise. Receives the exercise key as a Shell query parameter.</summary>
public partial class ExerciseProgressPage : ContentPage
{
    public ExerciseProgressPage(ExerciseProgressPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
