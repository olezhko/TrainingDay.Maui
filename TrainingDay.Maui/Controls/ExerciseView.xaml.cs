using TrainingDay.Maui.ViewModels;

namespace TrainingDay.Maui.Controls;

public partial class ExerciseView : ContentView
{
    public TrainingExerciseViewModel CurrentExercise
    {
        get => (TrainingExerciseViewModel)BindingContext;
    }

    public event EventHandler<ImageSource> ImageTappedEvent;

    public event EventHandler<SetEditRequest> SetEditRequested;

    public ExerciseView()
    {
        InitializeComponent();
    }

    private void ImageTapped(object sender, EventArgs e)
    {
        ImageTappedEvent?.Invoke(this, ImageControl.Source);
    }

    private void SetsView_EditRequested(object sender, SetEditRequest e) => SetEditRequested?.Invoke(this, e);
}
