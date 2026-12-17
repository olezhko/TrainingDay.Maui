using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using SkiaSharp.Extended.UI.Controls;
using System.Collections.ObjectModel;
using System.Windows.Input;
using TrainingDay.Common.Models;
using TrainingDay.Maui.Controls;
using TrainingDay.Maui.Controls.PopUp;
using TrainingDay.Maui.Extensions;
using TrainingDay.Maui.Mappers;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Models.Database;
using TrainingDay.Maui.Models.Messages;
using TrainingDay.Maui.Models.Notifications;
using TrainingDay.Maui.Resources.Strings;
using TrainingDay.Maui.Services;
using TrainingDay.Maui.ViewModels;

namespace TrainingDay.Maui.Views;

[QueryProperty(nameof(TrainingItem), "TrainingItem")]
public partial class TrainingImplementPage : ContentPage
{
    // the real save happens when the app goes to background; this is only a fallback in case the app crashes
    private const int SaveEveryTicks = 15;

    // lets the user see the set turn green before the rest covers the page
    private static readonly TimeSpan RestStartDelay = TimeSpan.FromMilliseconds(350);

    private readonly TimeSpan _previousElapsedTime;
    private readonly DateTime _startTrainingDateTime;
    private Window? watchedWindow;
    private int ticksSinceSave;
    private bool enabledTimer;
    private bool isPageVisible;
    private int restRequestId;
    private readonly IDispatcherTimer _timer;
    private IPushNotification notificator;
    private IDataService dataService;
    private ISocialWorkoutsService socialWorkoutsService;
    private TrainingViewModel trainingItem;
    private SuperSetViewModel<ImplementTrainingExerciseViewModel> currentSuperSet;

    public TrainingImplementPage()
    {
        InitializeComponent();
        Items = new ObservableCollection<SuperSetViewModel<ImplementTrainingExerciseViewModel>>();
        BindingContext = this;
        enabledTimer = true;
        StepProgressBarControl.PropertyChanged += StepProgressBarControl_PropertyChanged;
        StepProgressBarControl.CurrentItemChanged += StepProgressBarControl_CurrentItemChanged;
        Settings.IsTrainingNotFinished = true;

        _timer = Shell.Current.Dispatcher.CreateTimer();
        _timer.Tick += Timer_Tick;
        _timer.Interval = TimeSpan.FromSeconds(1);

        if (!TimeSpan.TryParse(Settings.IsTrainingNotFinishedTime, out var startTime))
        {
            _previousElapsedTime = TimeSpan.Zero;
        }
        else
        {
            _previousElapsedTime = startTime;
        }
        _startTrainingDateTime = DateTime.Now;
    }

    private async void StepProgressBarControl_CurrentItemChanged(object? sender, StepProgressBarCurrentItemChangedEventArgs e)
    {
        if (IsLoaded)
        {
            var currentSuperSet = e.CurrentItem as SuperSetViewModel<ImplementTrainingExerciseViewModel>;
            await LoadVideoItemsAsync(currentSuperSet);
        }
    }

    private void StepProgressBarControl_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(StepProgressBar.StepSelected))
        {
            UpdateActionButtons();
        }
    }

    private void UpdateActionButtons()
    {
        SkipButton.IsVisible = FinishButton.IsVisible = Items[StepProgressBarControl.StepSelected].Any(item => item.IsNotFinished);
    }

    private void TrackExercise(ImplementTrainingExerciseViewModel exercise)
    {
        exercise.PropertyChanged += OnExercisePropertyChanged;
        exercise.SetFinished += OnSetFinished;
    }

    /// <summary>
    /// Adding a set reopens a finished exercise, so its step and the action buttons have to follow.
    /// </summary>
    private void OnExercisePropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ImplementTrainingExerciseViewModel.IsNotFinished)
            || sender is not ImplementTrainingExerciseViewModel { IsNotFinished: true, IsSkipped: false } exercise
            || !Items[StepProgressBarControl.StepSelected].Contains(exercise))
        {
            return;
        }

        StepProgressBarControl.SkipElement(false);
        UpdateActionButtons();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        isPageVisible = true;

        HandlerChanged += OnHandlerChanged;

        var isFirstAppearing = StepProgressBarControl.ItemsSource == null;
        if (isFirstAppearing)
        {
            Items = TrainingItem.ExercisesBySuperSet
                .Select(MapBaseSuperSetToImplementMapper.Map)
                .ToObservableCollection<SuperSetViewModel<ImplementTrainingExerciseViewModel>>();

            StepProgressBarControl.ItemsSource = Items;
            OnPropertyChanged(nameof(Items));

            DeviceDisplay.KeepScreenOn = Settings.IsDisplayOnImplement;

            int index = 0;
            foreach (var item in Items)
            {
                if (index == 0)
                {
                    currentSuperSet = item;
                }

                item.ForEach(TrackExercise);

                if (!item.SuperSetItems.First().IsNotFinished)
                {
                    StepProgressBarControl.DeselectElement();
                }

                if (item.SuperSetItems.First().IsSkipped)
                {
                    StepProgressBarControl.SkipElement();
                }

                index++;
                StepProgressBarControl.NextElement(index);
            }

            StepProgressBarControl.NextElement(FirstIndexIsNotFinished());
        }

        WatchWindow();

        if (isFirstAppearing)
        {
            await ToolTipCancelImplementingTraining.Show();
        }

        _timer.Start();

        await RequestNotificationPermissionAsync();
    }

    /// <summary>
    /// The workout timer is shown as a notification; Android 13+ blocks it until the user allows notifications.
    /// </summary>
    private static async Task RequestNotificationPermissionAsync()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.PostNotifications>();
        if (status != PermissionStatus.Granted)
            await Permissions.RequestAsync<Permissions.PostNotifications>();
    }

    private void WatchWindow()
    {
        // the page's own Window is still null while it appears, the Shell already has it
        var window = Window ?? Shell.Current?.Window;
        if (watchedWindow != null || window == null)
        {
            return;
        }

        watchedWindow = window;
        watchedWindow.Stopped += OnWindowStopped;
        watchedWindow.Destroying += OnWindowStopped; // Android back button can skip Stopped
    }

    private void StopWatchingWindow()
    {
        if (watchedWindow == null)
        {
            return;
        }

        watchedWindow.Stopped -= OnWindowStopped;
        watchedWindow.Destroying -= OnWindowStopped;
        watchedWindow = null;
    }

    private void OnWindowStopped(object? sender, EventArgs e)
    {
        if (enabledTimer)
        {
            SaveNotFinishedTraining();
        }
    }

    private async Task LoadVideoItemsAsync(SuperSetViewModel<ImplementTrainingExerciseViewModel> item)
    {
        if (dataService == null)
        {
            return;
        }

        IsVideoLoading = true;

        foreach (var exercise in item.SuperSetItems)
        {
            if (exercise.VideoItems.Any())
            {
                continue;
            }

            try
            {
                var videoUrls = await dataService.GetVideosAsync(exercise.Name);

                exercise!.VideoItems = videoUrls.Select(item => new ExerciseVideo()
                {
                    VideoUrl = item.VideoUrl
                }).ToObservableCollection();
            }
            catch
            {

            }
        }

        IsVideoLoading = false;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        isPageVisible = false;
        HandlerChanged -= OnHandlerChanged;
    }

    protected override void OnNavigatedFrom(NavigatedFromEventArgs args)
    {
        base.OnNavigatedFrom(args);

        // the page left the stack (finish, cancel, error, iOS swipe back) - nothing is left to resume;
        // only an app killed mid-workout keeps the unfinished state
        if (args.NavigationType is NavigationType.Pop or NavigationType.PopToRoot or NavigationType.Remove)
        {
            enabledTimer = false;
            StopRest();
            StopWatchingWindow();
            ClearNotFinishedTraining();
        }
    }

    private static void ClearNotFinishedTraining()
    {
        Settings.IsTrainingNotFinished = false;
        Settings.IsTrainingNotFinishedTime = string.Empty;
        try
        {
            File.Delete(Path.Combine(FileSystem.CacheDirectory, ConstantKeys.NotFinishedTrainingName));
        }
        catch (Exception e)
        {
            LoggingService.TrackError(e);
        }
    }

    private async void OnHandlerChanged(object sender, EventArgs e)
    {
        if (Handler != null)
        {
            notificator = Handler.MauiContext.Services.GetRequiredService<IPushNotification>();
            dataService = Handler.MauiContext.Services.GetRequiredService<IDataService>();
            socialWorkoutsService = Handler.MauiContext.Services.GetRequiredService<ISocialWorkoutsService>();
            await LoadVideoItemsAsync(currentSuperSet);
        }
    }

    protected override bool OnBackButtonPressed()
    {
        InstructionsSheetControl.Close();
        SetEditSheetControl.Close();
        return true; // the workout is left only with its own buttons
    }

    #region Timer
    private void Timer_Tick(object? sender, EventArgs e)
    {
        CurrentTime = GetElapsedTime().ToString(@"hh\:mm\:ss");
        OnPropertyChanged(nameof(CurrentTime));

        UpdateExerciseTime();
        // save to restore if not finish; the first tick saves too, so the file exists before the restore check can see IsTrainingNotFinished
        if (enabledTimer && ticksSinceSave++ % SaveEveryTicks == 0)
        {
            SaveNotFinishedTraining();
        }

        UpdateNotifyTimer();

        if (!enabledTimer)
        {
            _timer.Stop();
        }
    }

    private TimeSpan GetElapsedTime()
    {
        return DateTime.Now - _startTrainingDateTime + _previousElapsedTime;
    }

    private void SaveNotFinishedTraining()
    {
        Settings.IsTrainingNotFinishedTime = CurrentTime;
        var filename = Path.Combine(FileSystem.CacheDirectory, ConstantKeys.NotFinishedTrainingName);

        // the training itself only has the exercises as they were at the start
        TrainingItem.SaveToFile(filename, Items.SelectMany(step => step));
    }

    private void UpdateNotifyTimer()
    {
        if (enabledTimer)
        {
            if (Items.Count > 0)
            {
                var name = string.Join(" - ", Items[StepProgressBarControl.StepSelected].Select(a => a.Name));
                notificator.Show(new PushMessage()
                {
                    Id = PushMessagesExtensions.TrainingImplementTimeId,
                    Title = name,
                    Message = RestOverlayControl.IsRunning
                        ? string.Format(AppResources.RestNotificationFormat, RestOverlayControl.RemainingText)
                        : CurrentTime,
                    IsDisableSwipe = false,
                    IsSilent = true,
                    IsUpdateCurrent = true,
                    Data = null
                });
            }
        }
    }

    private void UpdateExerciseTime()
    {
        try
        {
            var exercises = Items[StepProgressBarControl.StepSelected];
            foreach (var item in exercises)
            {
                if (item.Tags.Contains(ExerciseTags.ExerciseByTime) && item.IsTimeCalculating && item.IsNotFinished)
                {
                    item.Time = DateTime.Now - item.StartCalculateDateTime;
                }
            }
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }
    #endregion

    #region Finish
    private async void FinishButtonClicked(object sender, TappedEventArgs e)
    {
        if (!enabledTimer)
        {
            return; // already finishing (confetti is playing)
        }

        try
        {
            var finishedStep = StepProgressBarControl.StepSelected;
            Items[finishedStep].ForEach(item => item.IsNotFinished = false);
            Items[finishedStep].ForEach(item => item.IsSkipped = false);

            if (!Items.Any(RestRules.IsPending) && enabledTimer)
            {
                await FinishAndSave();
                LoggingService.TrackEvent($"{GetType().Name}: Training Implementing Finished");
            }
            else
            {
                StepProgressBarControl.DeselectElement();
                StepProgressBarControl.NextElement(FirstIndexIsNotFinished());
                StartAutoRest(RestRules.AfterExerciseFinished(Items, finishedStep));
            }
        }
        catch (Exception ex)
        {
            await LeaveAfterFinishErrorAsync(ex);
        }
    }

    /// <summary>Ends the workout now: everything that isn't finished yet, the current exercise included, is skipped.</summary>
    private async void FinishWorkoutClicked(object? sender, EventArgs e)
    {
        CancelRequestedRest();
        var isConfirmed = await MessageManager.DisplayAlert(
            AppResources.FinishWorkoutQuestion, AppResources.FinishWorkoutMessage, AppResources.YesString, AppResources.NoString);
        if (!isConfirmed || !enabledTimer)
        {
            return; // declined, or already finishing (confetti is playing)
        }

        try
        {
            foreach (var exercise in Items.SelectMany(step => step).Where(item => item.IsNotFinished))
            {
                exercise.IsSkipped = true;
            }

            await FinishAndSave();
            LoggingService.TrackEvent($"{GetType().Name}: Training Implementing Finished Early");
        }
        catch (Exception ex)
        {
            await LeaveAfterFinishErrorAsync(ex);
        }
    }

    private async Task LeaveAfterFinishErrorAsync(Exception ex)
    {
        LoggingService.TrackError(ex);
        StopRest();
        StopWatchingWindow();
        ClearNotFinishedTraining();
        await Shell.Current.GoToAsync("..");
    }

    private int FirstIndexIsNotFinished()
    {
        var index = RestRules.FindFirstPendingStep(Items);
        return index < 0 ? Items.Count : index;
    }

    private async Task FinishAndSave()
    {
        enabledTimer = false;
        StopRest();
        StopWatchingWindow();
        notificator.Cancel(PushMessagesExtensions.TrainingImplementTimeId);
        ClearNotFinishedTraining();

        // confetti starts right away; DB writes run off the UI thread meanwhile, sharing never blocks the finish
        var confettiTask = ShowConfettiAsync();
        var elapsedTime = GetElapsedTime();
        var lastTrainingId = 0;
        await Task.Run(() => App.Database.RunInTransaction(() =>
        {
            lastTrainingId = SaveLastTrainingWithExercises(elapsedTime);
            SaveChangedExercises();
        }));
        _ = ShareToSocialFeedIfEnabled(elapsedTime);

        var newRecords = await FindNewRecordsAsync(lastTrainingId);

        await confettiTask;

        if (newRecords.Count > 0)
        {
            LoggingService.TrackEvent($"{GetType().Name}: New Personal Records");
            await Shell.Current.ShowPopupAsync(PopupBuilders.BuildNewRecordsPopup(newRecords), PopupBuilders.DefaultPopupOptions);
        }

        if (Settings.IsShowAdvicesOnImplementing)
        {
            await Shell.Current.ShowPopupAsync(
                PopupBuilders.BuildAdvicePopup(AppResources.AdviceAfterTrainingMessage),
                PopupBuilders.DefaultPopupOptions);
        }

        notificator.Cancel(PushMessagesExtensions.TrainingNotificationId);
        Shell.SetNavBarIsVisible(this, true);
        await Shell.Current.GoToAsync("//workouts");

        _ = PostWorkoutActionAsync();
    }

    // Records are a bonus: a failure here must never block finishing the workout
    private async Task<IReadOnlyList<NewPersonalRecord>> FindNewRecordsAsync(int lastTrainingId)
    {
        try
        {
            var progressService = Handler?.MauiContext?.Services.GetService<IProgressService>();
            if (progressService == null || lastTrainingId == 0)
                return [];

            return await Task.Run(() => progressService.GetNewRecords(lastTrainingId));
        }
        catch (Exception ex)
        {
            LoggingService.TrackError(ex);
            return [];
        }
    }

    private async Task PostWorkoutActionAsync()
    {
        try
        {
            await dataService.PostActionAsync(Settings.Token, Common.Communication.MobileActions.Workout);
        }
        catch (Exception ex)
        {
            LoggingService.TrackError(ex);
        }
    }

    private async Task ShowConfettiAsync()
    {
        var confetti = new SKLottieView
        {
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
            Source = new SKFileLottieImageSource { File = "confetti.json" },
            RepeatCount = 0,
            RepeatMode = SKLottieRepeatMode.Restart,
            IsAnimationEnabled = true,
        };
        Grid.SetRowSpan(confetti, 3);
        Grid.SetColumnSpan(confetti, 3);
        MainGrid.Add(confetti);

        await Task.Delay(1500);

        MainGrid.Remove(confetti);
    }

    /// <returns>Id of the saved history entry.</returns>
    private int SaveLastTrainingWithExercises(TimeSpan elapsedTime)
    {
        var id = App.Database.SaveItem(new LastTrainingEntity()
        {
            ElapsedTime = elapsedTime,
            Time = _startTrainingDateTime,
            Title = TrainingItem.Title,
            TrainingId = TrainingItem.Id,
        });

        foreach (var superSet in Items)
        {
            foreach (var item in superSet)
            {
                if (item.IsSkipped)
                {
                    continue;
                }

                App.Database.SaveLastTrainingExerciseItem(TrainingExerciseMapper.ToLastTrainingExercise(item, id));
            }
        }

        return id;
    }

    private void SaveChangedExercises()
    {
        int order = 0;
        foreach (var superSet in Items)
        {
            foreach (var trainingExerciseViewModel in superSet)
            {
                order++;
                App.Database.SaveTrainingExerciseItem(TrainingExerciseMapper.ToEntity(trainingExerciseViewModel, TrainingItem.Id, order));
            }
        }
    }

    private async Task ShareToSocialFeedIfEnabled(TimeSpan elapsedTime)
    {
        if (!Settings.ShareCompletedWorkouts || socialWorkoutsService == null)
        {
            return;
        }

        try
        {
            var request = new ShareSocialWorkoutRequest
            {
                WorkoutName = TrainingItem.Title,
                Date = _startTrainingDateTime,
                Duration = elapsedTime,
            };

            foreach (var superSet in Items)
            {
                foreach (var item in superSet)
                {
                    if (item.IsSkipped)
                    {
                        continue;
                    }

                    var weightAndRepsString = TrainingExerciseMapper.ToWeightAndRepsString(item);

                    if (item.IsBaseExercise())
                    {
                        request.BaseExercises.Add(new SocialWorkoutBaseExerciseDto
                        {
                            CodeNum = item.CodeNum,
                            WeightAndRepsString = weightAndRepsString,
                        });
                    }
                    else
                    {
                        request.CustomExercises.Add(new SocialWorkoutExerciseDto
                        {
                            ExerciseName = item.Name,
                            MusclesString = [.. item.Muscles.Select(muscle => ((MusclesEnum)muscle.Id).ToString())],
                            TagsValue = [.. item.Tags.Select(tag => tag.ToString())],
                            WeightAndRepsString = weightAndRepsString,
                        });
                    }
                }
            }

            await socialWorkoutsService.ShareWorkoutAsync(request);
            LoggingService.TrackEvent("Workout Shared");
        }
        catch (Exception ex)
        {
            LoggingService.TrackError(ex);
        }
    }

    #endregion

    private void SubscribeMessages()
    {
        UnsubscribeMessages();
        WeakReferenceMessenger.Default.Register<ExercisesSelectFinishedMessage>(this, (r, args) =>
        {
            AddExercises(args.Selected.Select(item => TrainingExerciseViewModel.Create(item.GetExercise())));

            UnsubscribeMessages();
            LoggingService.TrackEvent($"TrainingImplementPage: AddExercises finished");
        });
    }

    private void UnsubscribeMessages()
    {
        WeakReferenceMessenger.Default.Unregister<ExercisesSelectFinishedMessage>(this);
    }

    private async Task AddExercisesRequest()
    {
        SubscribeMessages();
        Dictionary<string, object> param = new Dictionary<string, object> { { "ExistedExercises", TrainingItem.Exercises } };

        await Shell.Current.GoToAsync(nameof(ExerciseListPage), param);
    }

    private void AddExercises(IEnumerable<TrainingExerciseViewModel> selectedItems)
    {
        selectedItems.ForEach(a => a.IsSelected = false);
        foreach (var exerciseItem in selectedItems)
        {
            var newSuperSet = new SuperSetViewModel<ImplementTrainingExerciseViewModel>() { TrainingId = TrainingItem.Id };
            var superSetExercise = MapBaseSuperSetToImplementMapper.Map(exerciseItem);
            newSuperSet.Add(superSetExercise);
            TrackExercise(superSetExercise);

            Items.Add(newSuperSet);
            superSetExercise.TrainingId = TrainingItem.Id;
            superSetExercise.OrderNumber = Items.Count - 1;
            TrainingItem.AddExercise(superSetExercise);
            var id = App.Database.SaveTrainingExerciseItem(TrainingExerciseMapper.ToEntity(superSetExercise));
            superSetExercise.TrainingExerciseId = id;
        }

        OnPropertyChanged(nameof(Items));
    }

    private async void CancelTrainingClicked(object? sender, EventArgs e)
    {
        var result = await MessageManager.DisplayAlert(AppResources.CancelTrainingQuestion, TrainingItem.Title, AppResources.YesString, AppResources.NoString);
        if (result)
        {
            enabledTimer = false;
            StopRest();
            StopWatchingWindow();
            notificator.Cancel(PushMessagesExtensions.TrainingImplementTimeId);
            ClearNotFinishedTraining();

            Shell.SetNavBarIsVisible(this, true);
            await Shell.Current.GoToAsync("..");
        }
    }

    private async void SkipButtonClicked(object sender, TappedEventArgs e)
    {
        CancelRequestedRest();
        Items[StepProgressBarControl.StepSelected].ForEach(item => item.IsSkipped = !item.IsSkipped); // reverse skipped in exercise

        // if ex or superset not skipped
        if (Items[StepProgressBarControl.StepSelected].First().IsSkipped)
        {
            StepProgressBarControl.SkipElement(); // make it skipped in step
            StepProgressBarControl.NextElement(FirstIndexIsNotFinished());
            if (!Items.Any(RestRules.IsPending) && enabledTimer)
            {
                await FinishAndSave();
            }
        }
        else
        {
            StepProgressBarControl.SkipElement(false);
        }
    }

    #region Rest
    private void OnSetFinished(object? sender, WeightAndRepsViewModel set)
    {
        var stepIndex = StepProgressBarControl.StepSelected;
        if (!Settings.IsAutoRestEnabled
            || sender is not ImplementTrainingExerciseViewModel exercise
            || !Items[stepIndex].Contains(exercise))
        {
            return;
        }

        var nextUp = RestRules.AfterSetFinished(Items, stepIndex, exercise);
        if (nextUp == null)
        {
            return;
        }

        var requestId = ++restRequestId;
        Dispatcher.DispatchDelayed(RestStartDelay, () =>
        {
            if (requestId == restRequestId && set.IsFinished)
            {
                StartAutoRest(nextUp);
            }
        });
    }

    private void RestButtonClicked(object? sender, TappedEventArgs e)
    {
        StartRest(RestRules.ForManualRest(Items, StepProgressBarControl.StepSelected));
    }

    private void StartAutoRest(RestNextUp? nextUp)
    {
        if (Settings.IsAutoRestEnabled && nextUp != null)
        {
            StartRest(nextUp);
        }
    }

    private void StartRest(RestNextUp? nextUp)
    {
        CancelRequestedRest();
        if (!enabledTimer || !isPageVisible || MainGrid.IsShowingToolTips)
        {
            return;
        }

        if (RestOverlayControl.Start(TimeSpan.FromSeconds(Settings.RestSeconds), GetNextUpText(nextUp)))
        {
            UpdateWorkoutAccessibility();
        }
    }

    private static string GetNextUpText(RestNextUp? nextUp)
    {
        if (nextUp == null)
        {
            return string.Empty;
        }

        return nextUp.SetNumber == null
            ? string.Format(AppResources.RestNextExerciseFormat, nextUp.ExerciseName)
            : string.Format(AppResources.RestNextSetFormat, nextUp.ExerciseName, nextUp.SetNumber);
    }

    private void RestOverlayControl_RestEnded(object? sender, EventArgs e)
    {
        UpdateWorkoutAccessibility();
    }

    /// <summary>Drops a rest that waits for <see cref="RestStartDelay"/>.</summary>
    private void CancelRequestedRest() => restRequestId++;

    private void StopRest()
    {
        CancelRequestedRest();
        RestOverlayControl.Stop();
        UpdateWorkoutAccessibility();
    }

    /// <summary>The page behind the rest timer or a bottom sheet takes no taps and isn't read by the screen reader.</summary>
    private void UpdateWorkoutAccessibility()
    {
        var isAccessible = !RestOverlayControl.IsRunning && !InstructionsSheetControl.IsOpen && !SetEditSheetControl.IsOpen;
        MainGrid.InputTransparent = !isAccessible;
        AutomationProperties.SetExcludedWithChildren(MainGrid, !isAccessible);
    }
    #endregion

    #region Bottom sheets
    private void SuperSetControl_InstructionsRequested(object? sender, ImplementTrainingExerciseViewModel exercise)
    {
        InstructionsSheetControl.Open(exercise);
        UpdateWorkoutAccessibility();
    }

    private void SuperSetControl_SetEditRequested(object? sender, SetEditRequest request)
    {
        SetEditSheetControl.Open(request);
        UpdateWorkoutAccessibility();
    }

    private void Sheet_Closed(object? sender, EventArgs e) => UpdateWorkoutAccessibility();
    #endregion

    #region Properties
    public ICommand AddExercisesCommand => field ??= new AsyncRelayCommand(AddExercisesRequest);

    public string CurrentTime { get; set; }

    public ObservableCollection<SuperSetViewModel<ImplementTrainingExerciseViewModel>> Items { get; set; }

    public TrainingViewModel TrainingItem
    {
        get => trainingItem;
        set
        {
            trainingItem = value;
        }
    }

    public bool IsVideoLoading { get => field; set => field = value; }

    #endregion
}