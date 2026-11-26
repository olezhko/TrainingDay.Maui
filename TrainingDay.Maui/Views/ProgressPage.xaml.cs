using TrainingDay.Maui.ViewModels.Pages;

namespace TrainingDay.Maui.Views;

public partial class ProgressPage : ContentPage
{
    private readonly ProgressPageViewModel viewModel;

    public ProgressPage(ProgressPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = this.viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await viewModel.LoadDataAsync();
    }
}
