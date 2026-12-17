using CommunityToolkit.Maui.Alerts;
using TrainingDay.Maui.Extensions;
using TrainingDay.Maui.Mappers;
using TrainingDay.Maui.Resources.Strings;
using TrainingDay.Maui.ViewModels;

namespace TrainingDay.Maui.Views;

[QueryProperty(nameof(Item),"Item")]
public partial class TrainingExerciseItemPage : ContentPage
{
    private TrainingExerciseViewModel item;

    public TrainingExerciseViewModel Item
    {
        get => item;
        set
        {
            item = value;
            ExerciseView.BindingContext = value;
            ExerciseView.CurrentExercise.TimeString = value.Time.ToString(@"hh\:mm\:ss");
        }
    }

    public TrainingExerciseItemPage()
    {
        InitializeComponent();
    }

    protected override bool OnBackButtonPressed()
    {
        if (SetEditSheetControl.IsOpen)
        {
            SetEditSheetControl.Close();
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private async void Save_clicked(object sender, EventArgs e)
    {
        if (!ExerciseView.CurrentExercise.Name.IsNotNullOrEmpty())
            return;

        ExerciseView.CurrentExercise.Time = TimeSpan.TryParse(ExerciseView.CurrentExercise.TimeString, out var newTime) ? newTime : TimeSpan.Zero;
        App.Database.SaveTrainingExerciseItem(TrainingExerciseMapper.ToEntity(ExerciseView.CurrentExercise));

		await Toast.Make(AppResources.SavedString).Show();
		await Shell.Current.GoToAsync("..");
    }

    private void ExerciseView_SetEditRequested(object sender, SetEditRequest e) => SetEditSheetControl.Open(e);

    private void ExerciseView_OnImageTappedEvent(object sender, ImageSource e)
    {
        FullscreenImage.Source = e;
        ImageFrame.IsVisible = true;
    }

    private void FullscreenImageTapped(object sender, EventArgs e)
    {
        ImageFrame.IsVisible = false;
    }
}