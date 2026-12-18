using System.ComponentModel;
using TrainingDay.Maui.Models.PreparedWorkouts;
using TrainingDay.Maui.Resources.Strings;
using TrainingDay.Maui.ViewModels.Pages;

namespace TrainingDay.Maui.Views;

public partial class PreparedTrainingsPage : ContentPage
{
    private readonly PreparedTrainingsPageViewModel viewModel;

    public PreparedTrainingsPage(PreparedTrainingsPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = this.viewModel = viewModel;
        viewModel.PropertyChanged += ViewModel_PropertyChanged;
        NavigationPage.SetBackButtonTitle(this, AppResources.AddTrainingString);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await viewModel.LoadAsync();
    }

    /// <summary>Android back closes the open sheet first.</summary>
    protected override bool OnBackButtonPressed()
    {
        if (FilterSheet.IsOpen)
        {
            FilterSheet.Close();
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private void FilterButton_Clicked(object? sender, EventArgs e) => FilterSheet.Open(viewModel.CreateFilterDraft());

    private void FilterSheet_Applied(PreparedWorkoutFilter filter) => viewModel.ApplyFilter(filter);

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // a new result starts at the top
        if (e.PropertyName == nameof(PreparedTrainingsPageViewModel.Workouts) && viewModel.Workouts.Count > 0)
        {
            WorkoutsCollection.ScrollTo(0, position: ScrollToPosition.Start, animate: false);
        }
    }
}
