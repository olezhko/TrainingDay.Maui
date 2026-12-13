using System.Collections.ObjectModel;
using System.Text.Json;
using TrainingDay.Common.Extensions;
using TrainingDay.Common.Models;
using TrainingDay.Maui.Extensions;
using TrainingDay.Maui.Mappers;
using TrainingDay.Maui.Models;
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
    }

    public TrainingExerciseViewModel(ExerciseEntity exercise, TrainingExerciseEntity comm)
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

    public ObservableCollection<WeightAndRepsViewModel> WeightAndRepsItems
    {
        get => weightAndRepsItems;
        set
        {
            weightAndRepsItems = value;
            OnPropertyChanged();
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
        set => SetProperty(ref isCheckBoxVisible, value);
    }

    public static TrainingExerciseViewModel Create(ExerciseEntity exercise)
    {
        return new TrainingExerciseViewModel(exercise, new TrainingExerciseEntity()
        {
            WeightAndRepsString = GetDefaultWeightAndRepsString(exercise.TagsValue)
        });
    }

    /// <summary>
    /// Creates the exercise with a template's starting values. Falls back to the generic defaults
    /// when the values don't match the exercise type, so a broken WeightAndRepsString is never saved.
    /// </summary>
    public static TrainingExerciseViewModel Create(ExerciseEntity exercise, PreparedExercise defaults)
    {
        var item = Create(exercise);
        if (defaults.Time is { } time)
        {
            if (item.Tags.Contains(ExerciseTags.ExerciseByTime))
            {
                item.Time = time;
            }
        }
        else if (defaults.Sets > 0 && defaults.Repetitions > 0
            && (item.Tags.Contains(ExerciseTags.ExerciseByReps) || item.Tags.Contains(ExerciseTags.ExerciseByRepsAndWeight)))
        {
            item.WeightAndRepsItems = new ObservableCollection<WeightAndRepsViewModel>(Enumerable.Range(0, defaults.Sets)
                .Select(_ => new WeightAndRepsViewModel(WeightAndRepsViewModel.DefaultWeight, defaults.Repetitions)));
        }

        return item;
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