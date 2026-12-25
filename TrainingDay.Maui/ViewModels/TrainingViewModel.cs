using System.Collections.ObjectModel;
using System.Collections.Specialized;
using TrainingDay.Maui.Extensions;
using TrainingDay.Maui.Mappers;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Models.Database;
using TrainingDay.Maui.Models.Serialize;
using TrainingDay.Maui.Resources.Strings;

namespace TrainingDay.Maui.ViewModels;

public class TrainingViewModel : BaseViewModel
{
    public int Id { get; set; }
    private TrainingUnion? groupName;
    private string _title;

    public string Title
    {
        get => _title;
        set
        {
            _title = value;
            OnPropertyChanged();
        }
    }

    public string LastImplementedDateTime { get; set; } = AppResources.NotExecutedYet;

    /// <summary>
    /// Short card subtitle, e.g. "Exercises: 8 · Chest, Triceps".
    /// </summary>
    public string Summary { get; set; } = string.Empty;

    public bool HasSummary => !string.IsNullOrEmpty(Summary);

    private bool isNextUp;
    public bool IsNextUp { get => isNextUp; set => SetProperty(ref isNextUp, value); }

    public string AccessibilityDescription => string.Join(". ",
        new[] { Title, IsNextUp ? AppResources.NextUpString : null, AppResources.LastImplementedFormatString.Fill(LastImplementedDateTime), Summary }
            .Where(part => !string.IsNullOrEmpty(part)));

    public string StartAccessibilityDescription => AppResources.StartTrainingFormat.Fill(Title);

    public TrainingUnion? Group
    {
        get => groupName;
        set
        {
            groupName = value;
            OnPropertyChanged();
        }
    }

    public ObservableCollection<SuperSetViewModel<TrainingExerciseViewModel>> ExercisesBySuperSet => PrepareSuperSets();

    private ObservableCollection<TrainingExerciseViewModel> exercises = [];

    public ObservableCollection<TrainingExerciseViewModel> Exercises
    {
        get => exercises;
        set
        {
            exercises.CollectionChanged -= OnExercisesChanged;
            exercises = value;
            exercises.CollectionChanged += OnExercisesChanged;
            UpdateSuperSetMarks();
        }
    }

    public TrainingViewModel()
    {
        Exercises = new ObservableCollection<TrainingExerciseViewModel>();
    }

    public TrainingViewModel(TrainingEntity tr)
        : this()
    {
        Title = tr.Title;
        Id = tr.Id;
    }

    /// <summary>
    /// Loads a training with its exercises in order. Synchronous DB access — call off the UI thread.
    /// </summary>
    public static TrainingViewModel LoadWithExercises(int id)
    {
        var vm = new TrainingViewModel(App.Database.GetTrainingItem(id));
        var trainingExerciseItems = App.Database.GetTrainingExerciseItems();
        var exerciseItems = App.Database.GetExerciseItems();
        var trainingExercises = trainingExerciseItems.Where(ex => ex.TrainingId == vm.Id);
        var unOrderedItems = trainingExercises.Where(a => a.OrderNumber < 0);

        trainingExercises = trainingExercises.OrderBy(a => a.OrderNumber).Where(a => a.OrderNumber >= 0).ToList();
        int index = 0;
        foreach (var trainingExercise in trainingExercises)
        {
            var exercise = exerciseItems.First(ex => ex.Id == trainingExercise.ExerciseId);
            var trEx = new TrainingExerciseViewModel(exercise, trainingExercise)
            {
                TrainingExerciseId = trainingExercise.Id,
            };
            index++;

            vm.AddExercise(trEx);
        }

        foreach (var trainingExercise in unOrderedItems)
        {
            if (trainingExercise.OrderNumber == -1)
            {
                trainingExercise.OrderNumber = index;
                App.Database.SaveTrainingExerciseItem(trainingExercise);
            }
            var exercise = exerciseItems.First(ex => ex.Id == trainingExercise.ExerciseId);
            var trEx = new TrainingExerciseViewModel(exercise, trainingExercise)
            {
                TrainingExerciseId = trainingExercise.Id,
            };
            index++;
            vm.AddExercise(trEx);
        }

        return vm;
    }

    private ObservableCollection<SuperSetViewModel<TrainingExerciseViewModel>> PrepareSuperSets()
    {
        ObservableCollection<SuperSetViewModel<TrainingExerciseViewModel>> res = [];
        foreach (var exercise in Exercises)
        {
            if (exercise.SuperSetId != 0)
            {
                var first = res.FirstOrDefault(a => a.Id == exercise.SuperSetId);
                if (first != null)
                {
                    first.Add(exercise);
                }
                else
                {
                    res.Add(new SuperSetViewModel<TrainingExerciseViewModel>() { TrainingId = exercise.TrainingId, Id = exercise.SuperSetId });
                    res.Last().Add(exercise);
                }
            }
            else
            {
                res.Add(new SuperSetViewModel<TrainingExerciseViewModel>() { TrainingId = exercise.TrainingId });
                res.Last().Add(exercise);
            }
        }

        return res;
    }

    public void SaveToFile(string filename) => SaveToFile(filename, Exercises);

    /// <summary>Saves the training with other exercises than its own, e.g. the ones of the running workout.</summary>
    public void SaveToFile(string filename, IEnumerable<TrainingExerciseViewModel> exercises)
    {
        TrainingSerialize serialize = new()
        {
            Title = Title,
            Id = Id
        };
        foreach (var trainingExerciseViewModel in exercises)
        {
            serialize.Items.Add(TrainingExerciseMapper.ToSerialize(trainingExerciseViewModel, Id));
        }

        DataManageViewModel.SaveToFile(serialize, filename);
    }

    public void AddExercise(TrainingExerciseViewModel exercise)
    {
        Exercises.Add(exercise);
    }

    public void DeleteTrainingsItemsFromBase()
    {
        App.Database.DeleteTrainingItem(Id);
        App.Database.DeleteTrainingExerciseItemByTrainingId(Id);
        App.Database.DeleteSuperSetsByTrainingId(Id);
    }

    public void DeleteExercise(int id)
    {
        Exercises.Remove(Exercises.FirstOrDefault(item => item.TrainingExerciseId == id));
    }

    public void DeleteExercise(TrainingExerciseViewModel exercise)
    {
        Exercises.Remove(exercise);
    }

    private void OnExercisesChanged(object? sender, NotifyCollectionChangedEventArgs e) => UpdateSuperSetMarks();

    /// <summary>Puts the exercises into a superset and moves them together, right after the first of them, keeping their order.</summary>
    public void JoinIntoSuperSet(IReadOnlyList<TrainingExerciseViewModel> selected, int superSetId)
    {
        var members = selected.OrderBy(Exercises.IndexOf).ToList();
        foreach (var exercise in members)
        {
            exercise.SuperSetId = superSetId;
        }

        for (int i = 1; i < members.Count; i++)
        {
            var index = Exercises.IndexOf(members[i]);
            var target = Exercises.IndexOf(members[i - 1]) + 1;
            if (index != target)
            {
                Exercises.Move(index, target);
            }
        }

        UpdateSuperSetMarks();
    }

    /// <summary>Takes the exercise out of its superset; the superset is dissolved when only one exercise would remain.</summary>
    public SuperSetRemoval LeaveSuperSet(TrainingExerciseViewModel exercise)
    {
        var superSetId = exercise.SuperSetId;
        var members = Exercises.Where(item => item.SuperSetId == superSetId).ToList();
        var isDissolved = members.Count <= 2;
        var removal = new SuperSetRemoval(superSetId, isDissolved ? members : [exercise], isDissolved);
        SetSuperSet(removal.Exercises, 0);
        return removal;
    }

    /// <summary>Undoes <see cref="LeaveSuperSet"/>. A dissolved superset comes back under a new id.</summary>
    public void RestoreSuperSet(SuperSetRemoval removal, int superSetId) => SetSuperSet(removal.Exercises, superSetId);

    private void SetSuperSet(IEnumerable<TrainingExerciseViewModel> members, int superSetId)
    {
        foreach (var exercise in members)
        {
            exercise.SuperSetId = superSetId;
        }

        UpdateSuperSetMarks();
    }

    /// <summary>
    /// Recalculates superset numbers, letters and joins from the current order. Runs by itself when
    /// <see cref="Exercises"/> changes; call it after changing an exercise's <see cref="TrainingExerciseViewModel.SuperSetId"/>.
    /// </summary>
    public void UpdateSuperSetMarks()
    {
        var superSetIds = new List<int>();
        var memberCounts = new Dictionary<int, int>();
        for (int i = 0; i < Exercises.Count; i++)
        {
            var exercise = Exercises[i];
            var id = exercise.SuperSetId;
            if (id <= 0)
            {
                exercise.SuperSetNum = 0;
                exercise.SuperSetBadge = string.Empty;
                exercise.SuperSetDescription = string.Empty;
                exercise.IsFirstInSuperSet = false;
                exercise.IsJoinedWithPrevious = false;
                exercise.IsJoinedWithNext = false;
                continue;
            }

            if (!superSetIds.Contains(id))
            {
                superSetIds.Add(id);
            }

            var position = memberCounts.GetValueOrDefault(id);
            memberCounts[id] = position + 1;
            var letter = (char)('A' + position);

            exercise.SuperSetNum = superSetIds.IndexOf(id) + 1;
            exercise.SuperSetBadge = $"{exercise.SuperSetNum}{letter}";
            exercise.SuperSetDescription = $"{AppResources.SuperSetString} {exercise.SuperSetNum}, {letter}";
            exercise.IsFirstInSuperSet = position == 0;
            exercise.IsJoinedWithPrevious = i > 0 && Exercises[i - 1].SuperSetId == id;
            exercise.IsJoinedWithNext = i < Exercises.Count - 1 && Exercises[i + 1].SuperSetId == id;
        }
    }
}