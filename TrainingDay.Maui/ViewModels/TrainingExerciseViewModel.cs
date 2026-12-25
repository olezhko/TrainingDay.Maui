using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Text.Json;
using System.Windows.Input;
using TrainingDay.Common.Extensions;
using TrainingDay.Common.Models;
using TrainingDay.Maui.Extensions;
using TrainingDay.Maui.Mappers;
using TrainingDay.Maui.Services;
using ExerciseEntity = TrainingDay.Maui.Models.Database.ExerciseEntity;
using TrainingExerciseEntity = TrainingDay.Maui.Models.Database.TrainingExerciseEntity;

namespace TrainingDay.Maui.ViewModels;

public class TrainingExerciseViewModel : ExerciseViewModel
{
    private bool isSelected;
    private ObservableCollection<WeightAndRepsViewModel> weightAndRepsItems = [];
    private int superSetId = -1;
    private int superSetNum;
    private TimeSpan time;

    public TrainingExerciseViewModel()
    {
        weightAndRepsItems.CollectionChanged += OnWeightAndRepsItemsChanged;
    }

    public TrainingExerciseViewModel(ExerciseEntity exercise, TrainingExerciseEntity comm) : this()
    {
        try
        {
            Id = comm.Id;
            TrainingExerciseId = comm.Id;
            ExerciseId = exercise.Id;
            Muscles = new ObservableCollection<MuscleViewModel>(MuscleViewModelExtensions.ConvertFromStringToList(exercise.MusclesString));
            Name = exercise.Name;
            TrainingId = comm.TrainingId;
            OrderNumber = comm.OrderNumber;
            SuperSetId = comm.SuperSetId;
            Tags = [.. ExerciseExtensions.ConvertTagIntToList(exercise.TagsValue)];
            CodeNum = exercise.CodeNum;
            TrainingExerciseViewModelExtensions.ConvertJsonBack(this, comm.WeightAndRepsString);
            Description = DescriptionViewModel.ConvertFromJson(exercise.Description);
        }
        catch (Exception e)
        {
            LoggingService.TrackError(e);
        }
    }

    public bool IsSelected
    {
        get => isSelected;
        set
        {
            isSelected = value;
            OnPropertyChanged();
        }
    }

    public int TrainingExerciseId { get; set; }

    public int ExerciseId { get; set; }

    public int TrainingId { get; set; }

    public int OrderNumber { get; set; }

    public int SuperSetId
    {
        get => superSetId;
        set
        {
            superSetId = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsCheckBoxVisible));
        }
    }

    public int SuperSetNum
    {
        get => superSetNum;
        set
        {
            superSetNum = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsCheckBoxVisible));
        }
    }

    private string superSetBadge = string.Empty;

    /// <summary>Superset number and the exercise's letter in it, e.g. "1A"; empty outside a superset. Set by <see cref="TrainingViewModel.UpdateSuperSetMarks"/>.</summary>
    public string SuperSetBadge { get => superSetBadge; set => SetProperty(ref superSetBadge, value); }

    private string superSetDescription = string.Empty;

    /// <summary>The badge for screen readers, e.g. "Superset 1, A".</summary>
    public string SuperSetDescription { get => superSetDescription; set => SetProperty(ref superSetDescription, value); }

    private bool isFirstInSuperSet;
    public bool IsFirstInSuperSet { get => isFirstInSuperSet; set => SetProperty(ref isFirstInSuperSet, value); }

    private bool isJoinedWithPrevious;

    /// <summary>The exercise right above belongs to the same superset.</summary>
    public bool IsJoinedWithPrevious { get => isJoinedWithPrevious; set => SetProperty(ref isJoinedWithPrevious, value); }

    private bool isJoinedWithNext;

    /// <summary>The exercise right below belongs to the same superset.</summary>
    public bool IsJoinedWithNext { get => isJoinedWithNext; set => SetProperty(ref isJoinedWithNext, value); }

    public ObservableCollection<WeightAndRepsViewModel> WeightAndRepsItems
    {
        get => weightAndRepsItems;
        set
        {
            if (weightAndRepsItems != null)
            {
                weightAndRepsItems.CollectionChanged -= OnWeightAndRepsItemsChanged;
            }

            weightAndRepsItems = value;
            if (value != null)
            {
                value.CollectionChanged += OnWeightAndRepsItemsChanged;
                UpdateSetNumbers();
            }

            OnPropertyChanged();
        }
    }

    public ICommand AddSetCommand => field ??= new RelayCommand(AddSet);

    public ICommand RemoveSetCommand => field ??= new RelayCommand<WeightAndRepsViewModel>(set => WeightAndRepsItems.Remove(set));

    /// <summary>Adds a copy of the last set, or a default one when there are no sets.</summary>
    protected virtual void AddSet()
    {
        var lastItem = WeightAndRepsItems.LastOrDefault() ?? WeightAndRepsViewModel.CreateDefault();
        WeightAndRepsItems.Add(new WeightAndRepsViewModel(lastItem.Weight, lastItem.Repetitions));
    }

    private void OnWeightAndRepsItemsChanged(object sender, NotifyCollectionChangedEventArgs e) => UpdateSetNumbers();

    private void UpdateSetNumbers()
    {
        for (int i = 0; i < weightAndRepsItems.Count; i++)
        {
            weightAndRepsItems[i].Number = i + 1;
        }
    }

    public TimeSpan Time
    {
        get => time;
        set
        {
            time = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(TimeString));
        }
    }

    private string timeString;
    public string TimeString
    {
        get => timeString;
        set
        {
            timeString = value;

            if (TimeSpan.TryParse(value, out var ts))
            {
                Time = ts;
            }

            OnPropertyChanged();
        }
    }

    public override ExerciseEntity GetExercise()
    {
        return new ExerciseEntity()
        {
            Id = ExerciseId,
            Description = JsonSerializer.Serialize(Description?.Model),
            Name = Name,
            MusclesString = MuscleViewModelExtensions.ConvertFromListToString([.. Muscles]),
            TagsValue = ExerciseExtensions.ConvertTagListToInt(Tags),
            CodeNum = CodeNum,
        };
    }

    public TrainingExerciseViewModel Clone()
    {
        return new TrainingExerciseViewModel(GetExercise(), TrainingExerciseMapper.ToEntity(this));
    }

    private bool isBeingDragged;
    public bool IsBeingDragged
    {
        get { return isBeingDragged; }
        set { SetProperty(ref isBeingDragged, value); }
    }

    private bool isBeingDraggedOver;
    public bool IsBeingDraggedOver
    {
        get { return isBeingDraggedOver; }
        set { SetProperty(ref isBeingDraggedOver, value); }
    }

    private bool isCheckBoxVisible = false;

    public bool IsCheckBoxVisible
    {
        get => isCheckBoxVisible;
        set => SetProperty(ref isCheckBoxVisible, value, onChanged: () => OnPropertyChanged(nameof(IsDeleteVisible)));
    }

    private bool isLeaveSuperSetVisible;

    /// <summary>The card shows "remove from superset" instead of the checkbox or delete.</summary>
    public bool IsLeaveSuperSetVisible
    {
        get => isLeaveSuperSetVisible;
        set => SetProperty(ref isLeaveSuperSetVisible, value, onChanged: () => OnPropertyChanged(nameof(IsDeleteVisible)));
    }

    public bool IsDeleteVisible => !IsCheckBoxVisible && !IsLeaveSuperSetVisible;

    public static TrainingExerciseViewModel Create(ExerciseEntity exercise)
    {
        return new TrainingExerciseViewModel(exercise, new TrainingExerciseEntity()
        {
            WeightAndRepsString = GetDefaultWeightAndRepsString(exercise.TagsValue)
        });
    }

    private static string GetDefaultWeightAndRepsString(int tagsValue)
    {
        var tagsList = ExerciseExtensions.ConvertTagIntToList(tagsValue);
        string weightAndReps = string.Empty;
        if (tagsList.Contains(ExerciseTags.ExerciseByRepsAndWeight) || tagsList.Contains(ExerciseTags.ExerciseByReps))
        {
            weightAndReps = JsonSerializer.Serialize(
                new List<WeightAndRepsViewModel>
                {
                    WeightAndRepsViewModel.CreateDefault(),
                    WeightAndRepsViewModel.CreateDefault(),
                    WeightAndRepsViewModel.CreateDefault(),
                }
            );
        }

        return weightAndReps;
    }
}