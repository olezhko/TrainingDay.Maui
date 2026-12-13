using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Mvvm.Messaging;
using System.Collections.ObjectModel;
using System.Text;
using TrainingDay.Common.Models;
using TrainingDay.Maui.Extensions;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Models.Messages;
using TrainingDay.Maui.Resources.Strings;
using TrainingDay.Maui.Services;
using TrainingDay.Maui.ViewModels;
using static TrainingDay.Maui.Models.Messages.ExerciseChangedMessage;

namespace TrainingDay.Maui.Views;

public partial class ExerciseItemPage : ContentPage
{
    public ExerciseItemPage()
    {
        InitializeComponent();
        FillMuscleLookup();
        ExerciseByRepsCheckBox.Content = $"{AppResources.ExerciseForTypeString}{AppResources.RepsString}";
        ExerciseByRepsAndWeightCheckBox.Content = $"{AppResources.ExerciseForTypeString}{AppResources.RepsAndWeightString}";
        ExerciseByTimeCheckBox.Content = $"{AppResources.ExerciseForTypeString}{AppResources.TimeString}";
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        ExerciseViewModel item = BindingContext as ExerciseViewModel;

        if (item.LoadId == 0) // new exercise
        {
            TitleLabel.Text = AppResources.CreateNewString;
            DeleteExerciseToolbarItem.IsVisible = false;
        }
        else
        {
            TitleLabel.Text = item.Name;
            // library exercises are restored on every launch, so deleting one would not stick
            DeleteExerciseToolbarItem.IsVisible = !item.IsBase;
        }

        DifficultyLevelLabel.Text = $"{AppResources.Difficulty}: {GetDifficultyLevelLabel((int)item.DifficultType)}";
    }

    private async void Save_clicked(object sender, EventArgs e)
    {
        try
        {
            ExerciseViewModel ex = BindingContext as ExerciseViewModel;
            ex.Tags.Clear();

            if (ExerciseByRepsAndWeightCheckBox.IsChecked)
                ex.Tags.Add(ExerciseTags.ExerciseByRepsAndWeight);

            if (ExerciseByTimeCheckBox.IsChecked)
                ex.Tags.Add(ExerciseTags.ExerciseByTime);

            if (ExerciseByRepsCheckBox.IsChecked)
                ex.Tags.Add(ExerciseTags.ExerciseByReps);

            if (ex.Name.IsNotNullOrEmpty())
            {
                var exercise = ex.GetExercise();
                exercise.Id = ex.LoadId;
                var action = ex.LoadId == 0 ? ExerciseAction.Added : ExerciseAction.Changed;
                var id = App.Database.SaveExerciseItem(exercise);
                exercise.Id = id;

                if (ex.ImageData != null && ex.ImageData.Any())
                {
                    App.Database.SaveImage(new Models.Database.ImageEntity()
                    {
                        Data = ex.ImageData,
                        Url = $"new_{exercise.Id}"
                    });
                }

                WeakReferenceMessenger.Default.Send(new ExerciseChangedMessage(exercise, action));

                await Toast.Make(AppResources.SavedString).Show();
                await Shell.Current.GoToAsync("..");
            }
        }
        catch (Exception ex)
        {
            LoggingService.TrackError(ex);
        }
    }

    private async void Remove_clicked(object sender, EventArgs e)
    {
        ExerciseViewModel ex = BindingContext as ExerciseViewModel;
        if (ex.LoadId != 0 && !ex.IsBaseExercise())
        {
            var trainingIdsWithThisExercise = App.Database.GetTrainingExerciseItemsByExerciseId(ex.LoadId)
                .Select(item => item.TrainingId)
                .ToHashSet();

            var trainings = App.Database.GetTrainingItems()
                .Where(item => trainingIdsWithThisExercise.Contains(item.Id))
                .Select(training => training.Title)
                .ToList();
            StringBuilder questionBuilder = new ();
            if (trainings.Any())
            {
                questionBuilder.Append("\n");
                var trainingNames = string.Join(", ", trainings);
                questionBuilder.Append(AppResources.ExerciseInTrainings + "\n" + trainingNames);
            }

            var result = await MessageManager.DisplayAlert(AppResources.DeleteExercise, questionBuilder.ToString(), AppResources.OkString, AppResources.CancelString);
            if (result)
            {
                App.Database.DeleteExerciseItem(ex.LoadId);
                App.Database.DeleteTrainingExerciseItemByExerciseId(ex.LoadId);
                await Toast.Make(AppResources.DeletedString).Show();

                WeakReferenceMessenger.Default.Send(new ExerciseChangedMessage(ex.GetExercise(), ExerciseAction.Removed));

                await Shell.Current.GoToAsync("..");
            }
        }
    }

    private void ShowMusclesLookup_Click(object sender, EventArgs e)
    {
        AcceptMuscleLookup();
        MuscleSelectorView.IsVisible = true;
    }

    private void FillMuscleLookup()
    {
        var lookupItems = new List<MuscleCheckItem>();
        foreach (MusclesEnum value in Enum.GetValues<MusclesEnum>())
        {
            var muscle = new MuscleViewModel(value);
            lookupItems.Add(new MuscleCheckItem()
            {
                Muscle = value,
                Text = muscle.Name,
            });
        }

        MuscleSelectorList.ItemsSource = lookupItems;
    }

    private void AcceptMuscleLookup()
    {
        ExerciseViewModel item = BindingContext as ExerciseViewModel;

        foreach (MuscleCheckItem muscle in MuscleSelectorList.ItemsSource)
        {
            muscle.IsChecked = item.Muscles.Any(model => model.Id == (int)muscle.Muscle);
        }
    }

    private void MuscleSelectorViewCancel_OnClicked(object sender, EventArgs e)
    {
        MuscleSelectorView.IsVisible = false;
    }

    private void MuscleSelectorViewApprove_OnClicked(object sender, EventArgs e)
    {
        MuscleSelectorView.IsVisible = false;
        var selected = (MuscleSelectorList.ItemsSource as List<MuscleCheckItem>)
            .Where(item => item.IsChecked)
            .Select(item => new MuscleViewModel(item.Muscle));

        ExerciseViewModel exercise = BindingContext as ExerciseViewModel;
        exercise.Muscles = new ObservableCollection<MuscleViewModel>(selected);
    }

    private void RatingView_RatingChanged(object sender, CommunityToolkit.Maui.Core.RatingChangedEventArgs e)
    {
        SetDifficultyLevel((int)Math.Round(e.Rating));
    }

    private void SetDifficultyLevel(int newValue)
    {
        ExerciseViewModel exercise = BindingContext as ExerciseViewModel;
        exercise.DifficultType = (DifficultTypes)newValue;
        DifficultyLevelLabel.Text = $"{AppResources.Difficulty}: {GetDifficultyLevelLabel(newValue)}";
    }

    private string GetDifficultyLevelLabel(object value)
    {
        if (value is int difficultyLevel)
        {
            return difficultyLevel switch
            {
                1 => AppResources.DifficultyEasy,
                2 => AppResources.DifficultyMedium,
                3 => AppResources.DifficultyHard,
                _ => AppResources.DifficultyAny
            };
        }
        return AppResources.DifficultyAny;
    }

    private async void Button_Clicked(object sender, EventArgs e)
    {
        var action = await MessageManager.DisplayActionSheet(AppResources.AddImage, AppResources.CancelString,
            new ActionSheetOption<ImageSourceAction>(ImageSourceAction.Gallery, AppResources.Gallery),
            new ActionSheetOption<ImageSourceAction>(ImageSourceAction.Photo, AppResources.Photo));

        FileResult? result = null;
        if (action == null)
            return;

        var isGranted = await RequestPermissionsAsync(action.Value);
        if (!isGranted)
        {
            return;
        }
        if (action == ImageSourceAction.Gallery)
        {
            var files = await MediaPicker.PickPhotosAsync(new MediaPickerOptions
            {
                SelectionLimit = 1,
                CompressionQuality = 85,
                RotateImage = true,
            });
            result = files.FirstOrDefault();
        }

        if (action == ImageSourceAction.Photo)
        {
            result = await MediaPicker.CapturePhotoAsync(new MediaPickerOptions
            {
                SelectionLimit = 1,
                CompressionQuality = 85,
                RotateImage = true,
            });
        }

        if (result == null)
            return;

        await using var stream = await result.OpenReadAsync();
        using MemoryStream ms = new MemoryStream();
        await stream.CopyToAsync(ms);
        var imageData = ms.ToArray();
        imageData = ResizeImageService.ResizeImage(imageData, 600, 600, false);
        ExerciseViewModel exercise = BindingContext as ExerciseViewModel;
        exercise.ImageData = imageData;

        ExerciseImage.Behaviors.Clear();
        ExerciseImage.Source = ImageSource.FromStream(() => new MemoryStream(imageData));
    }

    private enum ImageSourceAction
    {
        Gallery,
        Photo,
    }

    private async Task<bool> RequestPermissionsAsync(ImageSourceAction action)
    {
        if (action == ImageSourceAction.Photo)
        {
            var statusCamera = await Permissions.CheckStatusAsync<Permissions.Camera>();
            if (statusCamera != PermissionStatus.Granted)
                statusCamera = await Permissions.RequestAsync<Permissions.Camera>();
            return statusCamera == PermissionStatus.Granted;
        }

        // Gallery on Android 13+ (API 33+): system photo picker requires no storage permission
#if ANDROID
        if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.Tiramisu)
            return true;
#endif

        var storageStatus = await Permissions.CheckStatusAsync<Permissions.StorageRead>();
        if (storageStatus != PermissionStatus.Granted)
            storageStatus = await Permissions.RequestAsync<Permissions.StorageRead>();
        return storageStatus == PermissionStatus.Granted;
    }
}