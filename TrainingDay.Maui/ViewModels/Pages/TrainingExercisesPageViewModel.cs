using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using TrainingDay.Maui.Controls.PopUp;
using TrainingDay.Maui.Extensions;
using TrainingDay.Maui.Mappers;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Models.Database;
using TrainingDay.Maui.Models.Messages;
using TrainingDay.Maui.Resources.Strings;
using TrainingDay.Maui.Services;
using TrainingDay.Maui.Views;

namespace TrainingDay.Maui.ViewModels.Pages;

[QueryProperty(nameof(ItemId), nameof(ItemId))]
public sealed class TrainingExercisesPageViewModel : BaseViewModel
{
    private int itemId;

    public ObservableCollection<TrainingViewModel> TrainingItems { get; set; } = new ObservableCollection<TrainingViewModel>();

    public string ExerciseActionString { get; set; } = Resources.Strings.AppResources.TrainingString;

    public bool IsExercisesCheckBoxVisible { get => isExercisesCheckBoxVisible; set => SetProperty(ref isExercisesCheckBoxVisible, value); }

    public ExerciseCheckBoxAction CurrentAction { get => currentAction; set => SetProperty(ref currentAction, value); }

    private bool IsSuperSetMode => CurrentAction == ExerciseCheckBoxAction.SuperSet;

    private int SelectedCount => Training.Exercises.Count(item => item.IsSelected);

    /// <summary>In the superset mode removing is saved at once, so there is nothing to cancel.</summary>
    public string CloseActionString => IsSuperSetMode ? AppResources.DoneString : AppResources.CancelString;

    /// <summary>A superset can be created only from 2 exercises, until then the mode has just "Done".</summary>
    public bool IsStartActionVisible => !IsSuperSetMode || SelectedCount >= MinSuperSetSize;

    /// <summary>Line above the buttons of the superset mode: what was just removed (with Undo), or what to do.</summary>
    public string SuperSetStatus
    {
        get
        {
            if (!IsSuperSetMode)
            {
                return string.Empty;
            }

            if (lastRemoval != null)
            {
                return lastRemoval.IsDissolved ? AppResources.SuperSetRemovedMessage : AppResources.LeftSuperSetMessage;
            }

            return IsStartActionVisible ? string.Empty : AppResources.SupersetInvalidMessage;
        }
    }

    public bool CanUndoRemoval => lastRemoval != null;

    private ICommand _leaveSuperSetCommand;
    public ICommand LeaveSuperSetCommand => _leaveSuperSetCommand ??= new RelayCommand<TrainingExerciseViewModel>(LeaveSuperSet);

    private ICommand _undoRemovalCommand;
    public ICommand UndoRemovalCommand => _undoRemovalCommand ??= new RelayCommand(UndoRemoval);

    public int TappedExerciseIndex { get; set; } = -1;

    public TrainingViewModel Training { get; set; }

    private ICommand _deleteExerciseCommand;
    public ICommand DeleteExerciseCommand => _deleteExerciseCommand ??= new AsyncRelayCommand<TrainingExerciseViewModel>(DeleteExercise);

    private ICommand _makeTrainingCommand;
    public ICommand MakeTrainingCommand => _makeTrainingCommand ??= new AsyncRelayCommand(MakeTraining);

    private ICommand _itemTappedCommand;
    public ICommand ItemTappedCommand => _itemTappedCommand ??= new AsyncRelayCommand<object>(TrainingExerciseTapped);

    private ICommand _showTrainingSettingsPageCommand;
    public ICommand ShowTrainingSettingsPageCommand => _showTrainingSettingsPageCommand ??= new AsyncRelayCommand(ShowTrainingSettingsPage);

    private ICommand _addExercisesCommand;
    public ICommand AddExercisesCommand => _addExercisesCommand ??= new AsyncRelayCommand(AddExercises);

    private ICommand _cancelActionCommand;
    public ICommand CancelActionCommand => _cancelActionCommand ??= new RelayCommand(() => StopAction());

    private ICommand _startMoveExerciseCommand;
    public ICommand StartMoveExerciseCommand => _startMoveExerciseCommand ??= new RelayCommand(StartMoveExercises);

    private ICommand _startActionCommand;
    public ICommand StartActionCommand => _startActionCommand ??= new AsyncRelayCommand(StartAction);

    public TrainingViewModel? SelectedTrainingForCopyOrMove { get; set; } = null;
    private ICommand _acceptTrainingForMoveOrCopyCommand;
    public ICommand AcceptTrainingForMoveOrCopyCommand => _acceptTrainingForMoveOrCopyCommand ??= new AsyncRelayCommand(AcceptTrainingForMoveOrCopy);

    private ICommand _createTrainingFromSelectedExercisesCommand;
    public ICommand CreateTrainingFromSelectedExercisesCommand => _createTrainingFromSelectedExercisesCommand ??= new AsyncRelayCommand(CreateTrainingFromSelectedExercises);

    public int ItemId
    {
        get => itemId;
        set
        {
            itemId = value;
            _ = LoadItemIdAsync(value);
        }
    }

    private bool isExercisesCheckBoxVisible;
    private ExerciseCheckBoxAction currentAction;
    private const int MinSuperSetSize = 2;
    private SuperSetRemoval? lastRemoval;
    private string actionName = AppResources.TrainingString;

    public TrainingExercisesPageViewModel()
    {
        Training = new TrainingViewModel();
    }

    #region Load
    private async Task LoadItemIdAsync(int id)
    {
        var trVm = await Task.Run(() => TrainingViewModel.LoadWithExercises(id));
        Load(trVm);
    }

    private void Load(TrainingViewModel trVm)
    {
        if (trVm == null)
        {
            return;
        }

        Training.Title = trVm.Title;
        OnPropertyChanged(nameof(Training.Title));

        Training.Id = trVm.Id;
        Training.Exercises.Clear();
        foreach (var item in trVm.Exercises)
        {
            Training.AddExercise(item);
        }

        OnPropertyChanged(nameof(Training.Exercises));
    }
    #endregion

    private async Task AddExercises()
    {
        WeakReferenceMessenger.Default.Unregister<ExercisesSelectFinishedMessage>(this);
        WeakReferenceMessenger.Default.Register<ExercisesSelectFinishedMessage>(this, (r, m) =>
        {
            AddSelectedExercises(m.Selected.Select(item => TrainingExerciseViewModel.Create(item.GetExercise())));
            WeakReferenceMessenger.Default.Unregister<ExercisesSelectFinishedMessage>(this);
            LoggingService.TrackEvent($"{GetType().Name}: AddExercises finished");
        });

        Dictionary<string, object> param = new Dictionary<string, object> { { "ExistedExercises", Training.Exercises } };

        await Shell.Current.GoToAsync(nameof(ExerciseListPage), param);
        LoggingService.TrackEvent($"{GetType().Name}: AddExercises started");
    }

    private void AddSelectedExercises(IEnumerable<TrainingExerciseViewModel> args)
    {
        args.ForEach(a => a.IsSelected = false);
        int orderNumber = Training.Exercises.Count == 0 ? 1 : Training.Exercises.Last().OrderNumber + 1;
        foreach (var exerciseItem in args)
        {
            exerciseItem.TrainingId = Training.Id;
            exerciseItem.OrderNumber = orderNumber;
            var id = App.Database.SaveTrainingExerciseItem(TrainingExerciseMapper.ToEntity(exerciseItem));
            exerciseItem.TrainingExerciseId = id;
            Training.AddExercise(exerciseItem);
            UpdateItemMode(exerciseItem);
            OnPropertyChanged(nameof(Training.Exercises));
            orderNumber += 1;
        }

        LoggingService.TrackEvent($"{GetType().Name}: AddExercises finished");
    }

    private async Task DeleteExercise(TrainingExerciseViewModel sender)
    {
        LoggingService.TrackEvent($"{GetType().Name}: DeleteExercise {CurrentAction} started");
        var result = await MessageManager.DisplayAlert(Resources.Strings.AppResources.DeleteExercise, sender.Name, Resources.Strings.AppResources.OkString, Resources.Strings.AppResources.CancelString);
        if (result)
        {
            LoggingService.TrackEvent($"{GetType().Name}: DeleteExercise {CurrentAction} finished");
            Training.DeleteExercise(sender);
            if (sender.SuperSetId != 0)
                CheckSuperSetExist(sender.SuperSetId);

            App.Database.DeleteTrainingExerciseItem(sender.TrainingExerciseId);
        }
    }

    /// <summary>Takes the exercise out of its superset and saves it at once; <see cref="UndoRemoval"/> brings it back.</summary>
    private void LeaveSuperSet(TrainingExerciseViewModel? exercise)
    {
        if (exercise == null || exercise.SuperSetId <= 0)
        {
            return;
        }

        LoggingService.TrackEvent($"{GetType().Name}: LeaveSuperSet");
        lastRemoval = Training.LeaveSuperSet(exercise);
        SaveSuperSetMembers(lastRemoval.Exercises);
        if (lastRemoval.IsDissolved)
        {
            App.Database.DeleteSuperSetItem(lastRemoval.SuperSetId);
        }

        UpdateActionMode();
    }

    private void UndoRemoval()
    {
        if (lastRemoval == null)
        {
            return;
        }

        LoggingService.TrackEvent($"{GetType().Name}: UndoRemoval");
        var id = lastRemoval.IsDissolved ? AddSuperSet(lastRemoval.Exercises.Count) : lastRemoval.SuperSetId;
        Training.RestoreSuperSet(lastRemoval, id);
        SaveSuperSetMembers(lastRemoval.Exercises);

        // they may have been selected for a new superset meanwhile
        lastRemoval.Exercises.ForEach(item => item.IsSelected = false);
        lastRemoval = null;
        UpdateActionMode();
    }

    private static void SaveSuperSetMembers(IEnumerable<TrainingExerciseViewModel> exercises) =>
        exercises.ForEach(item => App.Database.SaveTrainingExerciseItem(TrainingExerciseMapper.ToEntity(item)));

    private int AddSuperSet(int count) => App.Database.SaveSuperSetItem(new SuperSetEntity()
    {
        Count = count,
        TrainingId = Training.Id,
    });

    private async Task TrainingExerciseTapped(object item)
    {
        IsBusy = true;
        if (item is not TrainingExerciseViewModel selectedExercise)
        {
            IsBusy = false;
            return;
        }

        TappedExerciseIndex = Training.Exercises.IndexOf(selectedExercise);
        if (CurrentAction != ExerciseCheckBoxAction.None) // while selecting for an action, the item's checkbox handles selection
        {
            IsBusy = false;
            return;
        }
        
        var param = new Dictionary<string, object> { { "Item", selectedExercise } };
        IsBusy = false;
        await Shell.Current.GoToAsync(nameof(TrainingExerciseItemPage), param);
    }

    private void CheckSuperSetExist(int supersetId)
    {
        var list = new List<TrainingExerciseViewModel>();
        foreach (var item in Training.Exercises)
        {
            if (item.SuperSetId == supersetId)
            {
                list.Add(item);
            }
        }

        if (list.Count == 1)
        {
            var item = list.First();
            item.SuperSetId = 0;
            UpdateItemMode(item);
            App.Database.SaveTrainingExerciseItem(TrainingExerciseMapper.ToEntity(item));
            App.Database.DeleteSuperSetItem(supersetId);
        }

        Training.UpdateSuperSetMarks();
    }

    private async Task MakeTraining()
    {
        if (Training.Exercises.Count == 0)
        {
            await Toast.Make(AppResources.NoExercisesNeedAddNewString, CommunityToolkit.Maui.Core.ToastDuration.Long).Show();
            return;
        }

        if (Settings.IsShowAdvicesOnImplementing)
        {
            await Shell.Current.ShowPopupAsync(
                PopupBuilders.BuildAdvicePopup(AppResources.AdviceBeforeTrainingMessage),
                PopupBuilders.DefaultPopupOptions);
        }

        LoggingService.TrackEvent($"{GetType().Name}: Training Implementing started");

        Dictionary<string, object> param = new Dictionary<string, object> { { "TrainingItem", Training } };
        await Shell.Current.GoToAsync(nameof(TrainingImplementPage), param);
    }

    private async Task InitSuperSetModeAsync()
    {
        CurrentAction = ExerciseCheckBoxAction.SuperSet;

        await MessageManager.DisplayAlert(AppResources.AdviceString, AppResources.SupersetAdvice, AppResources.OkString);

        PrepareAction(Resources.Strings.AppResources.CreateSuperSetString);
    }

    /// <summary>Creates a superset from the selected exercises; returns false (and creates nothing) when fewer than 2 are selected.</summary>
    private async Task<bool> CreateSuperSet()
    {
        var selected = Training.Exercises.Where(item => item.IsSelected).ToList();
        if (selected.Count < MinSuperSetSize)
        {
            await MessageManager.DisplayAlert(Resources.Strings.AppResources.Denied, Resources.Strings.AppResources.SupersetInvalidMessage, Resources.Strings.AppResources.OkString);
            return false;
        }

        LoggingService.TrackEvent($"{GetType().Name}: CreateSuperSet finished");
        var id = AddSuperSet(selected.Count);
        Training.JoinIntoSuperSet(selected, id);
        selected.ForEach(item => item.IsSelected = false);
        SaveNewExerciseOrder();

        return true;
    }

    private void StartMoveExercises()
    {
        CurrentAction = ExerciseCheckBoxAction.Move;
        OnPropertyChanged(nameof(CurrentAction));
        PrepareAction(Resources.Strings.AppResources.MoveString);
    }

    private void StartCopyExercise()
    {
        CurrentAction = ExerciseCheckBoxAction.Copy;
        OnPropertyChanged(nameof(CurrentAction));
        PrepareAction(Resources.Strings.AppResources.CopyString);
    }

    private void PrepareAction(string action)
    {
        IsExercisesCheckBoxVisible = true;
        OnPropertyChanged(nameof(IsExercisesCheckBoxVisible));

        actionName = action;
        UpdateActionMode();
    }

    /// <summary>Updates the cards and the bottom bar after the mode or the supersets changed.</summary>
    private void UpdateActionMode()
    {
        Training.Exercises.ForEach(UpdateItemMode);
        UpdateActionBar();
    }

    /// <summary>Picks what the card shows on the right: checkbox, "remove from superset" or delete.</summary>
    private void UpdateItemMode(TrainingExerciseViewModel item)
    {
        var isSelecting = CurrentAction != ExerciseCheckBoxAction.None;
        item.IsLeaveSuperSetVisible = IsSuperSetMode && item.SuperSetId > 0;
        item.IsCheckBoxVisible = isSelecting && !item.IsLeaveSuperSetVisible;

        item.PropertyChanged -= OnExercisePropertyChanged;
        if (isSelecting)
        {
            item.PropertyChanged += OnExercisePropertyChanged;
        }
    }

    private void OnExercisePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TrainingExerciseViewModel.IsSelected))
        {
            UpdateActionBar();
        }
    }

    private void UpdateActionBar()
    {
        ExerciseActionString = IsSuperSetMode && IsStartActionVisible ? $"{actionName} ({SelectedCount})" : actionName;
        OnPropertyChanged(nameof(ExerciseActionString));
        OnPropertyChanged(nameof(CloseActionString));
        OnPropertyChanged(nameof(IsStartActionVisible));
        OnPropertyChanged(nameof(SuperSetStatus));
        OnPropertyChanged(nameof(CanUndoRemoval));
    }

    private void StopAction(bool result = false)
    {
        LoggingService.TrackEvent($"{GetType().Name}: StopAction {CurrentAction} Started");

        if (result)
        {
            switch (CurrentAction)
            {
                case ExerciseCheckBoxAction.SuperSet:
                    Toast.Make(Resources.Strings.AppResources.SuperSetCreatedMessage).Show();
                    break;
                case ExerciseCheckBoxAction.Move:
                    Toast.Make(Resources.Strings.AppResources.MoveExercisesFinishedMessage).Show();
                    break;
                case ExerciseCheckBoxAction.Copy:
                    Toast.Make(Resources.Strings.AppResources.CopyExercisesFinishedMessage).Show();
                    break;
            }
        }

        Training.Exercises.ForEach(item => item.IsSelected = false);
        
        CurrentAction = ExerciseCheckBoxAction.None;
        OnPropertyChanged(nameof(CurrentAction));

        IsExercisesCheckBoxVisible = false;
        OnPropertyChanged(nameof(IsExercisesCheckBoxVisible));

        lastRemoval = null;
        actionName = AppResources.TrainingString;
        UpdateActionMode();
    }

    private async Task StartAction()
    {
        LoggingService.TrackEvent($"{GetType().Name}: StartAction {CurrentAction} Started");
        if (CurrentAction == ExerciseCheckBoxAction.Copy || CurrentAction == ExerciseCheckBoxAction.Move)
        {
            UpdateTrainingListToMoveOrCopy();

            // Dismissing the popup keeps the selection mode, so the user can pick again or cancel from the page
            await Shell.Current.ShowPopupAsync(new MoveOrCopyExercisesPopup { BindingContext = this }, new PopupOptions
            {
                Shape = new Microsoft.Maui.Controls.Shapes.RoundRectangle
                {
                    CornerRadius = new CornerRadius(20),
                    StrokeThickness = 0,
                },
            });
        }
        else
        {
            // too few selected: keep the selection mode, so the user can add more or cancel
            if (await CreateSuperSet())
            {
                StopAction(true);
            }
        }
    }

    private void UpdateTrainingListToMoveOrCopy()
    {
        var trainingsItems = App.Database.GetTrainingItems();
        if (trainingsItems != null && trainingsItems.Any())
        {
            TrainingItems = trainingsItems.Where(item => item.Id != Training.Id)
                .Select(item => new TrainingViewModel(item)
                {
                    Title = item.Title,
                })
                .ToObservableCollection();
        }

        OnPropertyChanged(nameof(TrainingItems));
    }

    private async Task AcceptTrainingForMoveOrCopy()
    {
        await Shell.Current.ClosePopupAsync();

        var selectedItems = Training.Exercises.Where(item => item.IsSelected).Select(item => item.Clone()).ToList();
        if (SelectedTrainingForCopyOrMove != null && SelectedTrainingForCopyOrMove.Id != 0)
        {
            while (selectedItems.Count != 0)
            {
                var model = selectedItems[0];
                var ex1 = TrainingExerciseMapper.ToEntity(model);
                if (CurrentAction == ExerciseCheckBoxAction.Move)
                {
                    App.Database.DeleteTrainingExerciseItem(ex1.Id);
                    Training.DeleteExercise(model.TrainingExerciseId);
                    if (model.SuperSetId != 0)
                    {
                        CheckSuperSetExist(model.SuperSetId);
                    }
                }

                ex1.SuperSetId = 0;
                ex1.TrainingId = SelectedTrainingForCopyOrMove.Id;
                ex1.Id = 0;
                ex1.OrderNumber = -1;
                App.Database.SaveTrainingExerciseItem(ex1);
                selectedItems.Remove(model);
            }

            SelectedTrainingForCopyOrMove = null;
        }

        StopAction(true);
        LoggingService.TrackEvent($"{GetType().Name}: AcceptTrainingForMoveOrCopy {CurrentAction} Finished");
    }

    private async Task CreateTrainingFromSelectedExercises()
    {
        await Shell.Current.ClosePopupAsync();

        var result = await MessageManager.DisplayPromptAsync(Resources.Strings.AppResources.CreateNewString, Resources.Strings.AppResources.EnterTrainingName, Resources.Strings.AppResources.OkString, Resources.Strings.AppResources.CancelString, Resources.Strings.AppResources.NameString);
        if (result.IsNotNullOrEmpty())
        {
            var id = App.Database.SaveTrainingItem(new TrainingEntity()
            {
                Title = result,
            });

            var selectedItems = Training.Exercises.Where(item => item.IsSelected).Select(item => item.Clone()).ToList();
            while (selectedItems.Count != 0)
            {
                var model = selectedItems[0];
                var ex1 = TrainingExerciseMapper.ToEntity(model);
                if (CurrentAction == ExerciseCheckBoxAction.Move)
                {
                    App.Database.DeleteTrainingExerciseItem(ex1.Id);
                    Training.DeleteExercise(model.TrainingExerciseId);
                    if (model.SuperSetId != 0)
                    {
                        CheckSuperSetExist(model.SuperSetId);
                    }
                }

                ex1.SuperSetId = 0;
                ex1.TrainingId = id;
                ex1.Id = 0;
                ex1.OrderNumber = -1;
                App.Database.SaveTrainingExerciseItem(ex1);
                selectedItems.Remove(model);
            }

            StopAction(true);
            LoggingService.TrackEvent($"{GetType().Name}: CreateTrainingFromSelectedExercises");
        }
    }

    private async void ShareTraining()
    {
        LoggingService.TrackEvent($"{GetType().Name}: ShareTraining");

        string filename = Path.Combine(FileSystem.CacheDirectory, $"{AppResources.TrainingString}_{Training.Title}.trday");

        Training.SaveToFile(filename);

        await Share.RequestAsync(new ShareFileRequest()
        {
            Title = AppResources.ShareTrainingString,
            File = new ShareFile(filename, "application/trday"),
        });

        await Toast.Make(AppResources.SharedString).Show();
    }

    private async Task ShowTrainingSettingsPage()
    {
        LoggingService.TrackEvent($"{GetType().Name}: ShowTrainingSettingsPage");

        var action = await MessageManager.DisplayActionSheet(AppResources.ChoseAction, AppResources.CancelString,
            new ActionSheetOption<TrainingSettingsAction>(TrainingSettingsAction.Share, AppResources.ShareTrainingString),
            new ActionSheetOption<TrainingSettingsAction>(TrainingSettingsAction.SuperSet, AppResources.SuperSetControl),
            new ActionSheetOption<TrainingSettingsAction>(TrainingSettingsAction.Move, AppResources.MoveString),
            new ActionSheetOption<TrainingSettingsAction>(TrainingSettingsAction.Copy, AppResources.CopyString));

        LoggingService.TrackEvent($"{GetType().Name}: ShowTrainingSettingsPage finished with {action}");
        switch (action)
        {
            case TrainingSettingsAction.Share:
                ShareTraining();
                break;
            case TrainingSettingsAction.SuperSet:
                await InitSuperSetModeAsync();
                break;
            case TrainingSettingsAction.Move:
                StartMoveExercises();
                break;
            case TrainingSettingsAction.Copy:
                StartCopyExercise();
                break;
        }
    }

    private enum TrainingSettingsAction
    {
        Share,
        SuperSet,
        Move,
        Copy,
    }

    private void SaveNewExerciseOrder()
    {
        int order = 0;
        foreach (var item in Training.Exercises)
        {
            order++;
            item.OrderNumber = order; // later saves of a single exercise reuse it
            App.Database.SaveTrainingExerciseItem(TrainingExerciseMapper.ToEntity(item, Training.Id, order));
        }
    }

    #region Drag & Drop
    private ICommand _itemDragged;
    public ICommand ItemDragged => _itemDragged ??= new RelayCommand<TrainingExerciseViewModel>(OnItemDragged);

    private ICommand _itemDraggedOver;
    public ICommand ItemDraggedOver => _itemDraggedOver ??= new RelayCommand<TrainingExerciseViewModel>(OnItemDraggedOver);

    private ICommand _itemDragLeave;
    public ICommand ItemDragLeave => _itemDragLeave ??= new RelayCommand<TrainingExerciseViewModel>(OnItemDragLeave);

    private ICommand _itemDropped;
    public ICommand ItemDropped => _itemDropped ??= new RelayCommand<TrainingExerciseViewModel>(i => OnItemDropped(i));
    private void OnItemDragged(TrainingExerciseViewModel item)
    {
        Training.Exercises.ForEach(i => i.IsBeingDragged = item == i);
    }

    private void OnItemDraggedOver(TrainingExerciseViewModel item)
    {
        var itemBeingDragged = Training.Exercises.FirstOrDefault(i => i.IsBeingDragged);
        Training.Exercises.ForEach(i => i.IsBeingDraggedOver = item == i && item != itemBeingDragged);
    }

    private void OnItemDragLeave(TrainingExerciseViewModel item)
    {
        Training.Exercises.ForEach(i => i.IsBeingDraggedOver = false);
    }

    private void OnItemDropped(TrainingExerciseViewModel item)
    {
        var itemToMove = Training.Exercises.First(i => i.IsBeingDragged);
        var oldIndex = Training.Exercises.IndexOf(itemToMove);
        var itemToInsertBefore = item;

        if (itemToMove == null || itemToInsertBefore == null || itemToMove == itemToInsertBefore)
            return;

        var insertAtIndex = Training.Exercises.IndexOf(itemToInsertBefore);
        Training.Exercises.Move(oldIndex, insertAtIndex);
        itemToMove.IsBeingDragged = false;
        itemToInsertBefore.IsBeingDraggedOver = false;
        SaveNewExerciseOrder();
    }

    #endregion
}

public enum ExerciseCheckBoxAction
{
    None,
    SuperSet,
    Move,
    Copy,
}