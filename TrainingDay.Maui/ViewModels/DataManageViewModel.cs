using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System.Text;
using System.Text.Json;
using System.Windows.Input;
using TrainingDay.Maui.Extensions;
using TrainingDay.Maui.Models.Database;
using TrainingDay.Maui.Models.Messages;
using TrainingDay.Maui.Models.Serialize;
using TrainingDay.Maui.Resources.Strings;
using TrainingDay.Maui.Services;

namespace TrainingDay.Maui.ViewModels;

public class RepositoryData
{
    public IEnumerable<TrainingEntity> Trainings { get; set; }
    public IEnumerable<TrainingExerciseEntity> TrainingExercises { get; set; }
    public IEnumerable<TrainingUnionEntity> Groups { get; set; }
    public IEnumerable<ExerciseEntity> Exercises { get; set; }
    public IEnumerable<WeightNoteEntity> WeightNotes { get; set; }
    public IEnumerable<SuperSetEntity> SuperSets { get; set; }
    public IEnumerable<LastTrainingEntity> LastTrainings { get; set; }
    public IEnumerable<LastTrainingExerciseEntity> LastTrainingExercises { get; set; }
}

public class DataManageViewModel : BaseViewModel
{
    private readonly IRepository _repository;

    public DataManageViewModel() : this(App.Database)
    {
    }

    public DataManageViewModel(IRepository repository)
    {
        _repository = repository;
    }

    public ICommand ExportDataCommand => field ??= new AsyncRelayCommand(ExportData);
    public ICommand ImportDataCommand => field ??= new AsyncRelayCommand(ImportData);

    private async Task ImportData()
    {
        // import merges, so a second import of the same backup duplicates everything
        var confirmed = await MessageManager.DisplayAlert(AppResources.ImportData, AppResources.ImportMergeWarning, AppResources.OkString, AppResources.CancelString);
        if (!confirmed)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var file = await FilePicker.PickAsync();
            if (file == null)
            {
                return;
            }

            var content = await File.ReadAllTextAsync(file.FullPath, Encoding.UTF8);
            if (!ApplyImportJson(content))
            {
                await Toast.Make(AppResources.ImportFailedString).Show();
                return;
            }

            WeakReferenceMessenger.Default.Send<IncomingTrainingAddedMessage>();
            await Toast.Make(AppResources.ImportSucceededString).Show();
        }
        catch (Exception ex)
        {
            LoggingService.TrackError(ex);
            await Toast.Make(AppResources.ImportFailedString).Show();
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Deserializes previously exported repository data and merges it into the current database,
    /// remapping foreign-key ids as it goes. Runs in one transaction, so a broken file changes nothing.
    /// Returns false when nothing was imported. Pure w.r.t. MAUI platform APIs so it can be unit tested.
    /// </summary>
    public bool ApplyImportJson(string content)
    {
        try
        {
            var data = JsonSerializer.Deserialize<RepositoryData>(content)
                ?? throw new JsonException("Backup file is empty.");
            _repository.RunInTransaction(() => SetRepositoryData(data));
            return true;
        }
        catch (Exception ex)
        {
            LoggingService.TrackError(ex);
            return false;
        }
    }

    private void SetRepositoryData(RepositoryData data)
    {
        var baseExercises = _repository.GetExerciseItems().ToList();
        foreach (var item in data.WeightNotes ?? [])
        {
            _repository.SaveItem(item);
        }

        Dictionary<int, int> exercisePairs = new Dictionary<int, int>(); // old, new
        foreach (var exercise in data.Exercises ?? [])
        {
            int oldId = exercise.Id;
            exercise.Id = 0;
            // backups from versions up to 1.3.5 may hold custom exercises with CodeNum -1
            if (!exercise.IsBaseExercise())
            {
                exercise.MarkAsCustomExercise();
                int newId = _repository.SaveExerciseItem(exercise);
                exercisePairs.Add(oldId, newId);
            }
            else
            {
                var baseExercise = baseExercises.FirstOrDefault(be => be.CodeNum == exercise.CodeNum);
                if (baseExercise != null)
                {
                    exercisePairs.Add(oldId, baseExercise.Id);
                }
            }
        }

        Dictionary<int, int> trainingPairs = new Dictionary<int, int>(); // old, new
        foreach (var item in data.Trainings ?? [])
        {
            int oldId = item.Id;
            item.Id = 0;
            int newId = _repository.SaveTrainingItem(item);
            trainingPairs.Add(oldId, newId);
        }

        foreach (var item in data.Groups ?? [])
        {
            int oldId = item.Id;
            item.Id = 0;
            var TrainingIDs = JsonSerializer.Deserialize<List<int>>(item.TrainingIDsString)
                .Where(id => trainingPairs.ContainsKey(id))
                .Select(id => trainingPairs[id]);
            item.TrainingIDsString = JsonSerializer.Serialize(TrainingIDs);
            int newId = _repository.SaveTrainingGroup(item);
        }

        Dictionary<int, int> superSetPairs = new Dictionary<int, int>(); // old, new
        foreach (var item in data.SuperSets ?? [])
        {
            if (!trainingPairs.TryGetValue(item.TrainingId, out int newTrainingId))
            {
                continue;
            }

            int oldId = item.Id;
            item.Id = 0;
            item.TrainingId = newTrainingId;
            int newId = _repository.SaveSuperSetItem(item);
            superSetPairs.Add(oldId, newId);
        }

        foreach (var item in data.TrainingExercises ?? [])
        {
            // a library exercise this app version doesn't have, or a row of a deleted training: nothing to attach it to
            if (!exercisePairs.TryGetValue(item.ExerciseId, out int newExerciseId)
                || !trainingPairs.TryGetValue(item.TrainingId, out int newTrainingId))
            {
                continue;
            }

            item.Id = 0;
            item.ExerciseId = newExerciseId;
            item.TrainingId = newTrainingId;
            // keep the exercise even if its superset was lost
            item.SuperSetId = item.SuperSetId != 0 && superSetPairs.TryGetValue(item.SuperSetId, out int newSuperSetId)
                ? newSuperSetId
                : 0;

            _repository.SaveTrainingExerciseItem(item);
        }

        Dictionary<int, int> lastTrainingPairs = new Dictionary<int, int>(); // old, new
        foreach (var item in data.LastTrainings ?? [])
        {
            int oldId = item.Id;
            item.Id = 0;
            // history outlives its training: 0 means "no training", and Start Again rebuilds it from the history rows
            item.TrainingId = trainingPairs.TryGetValue(item.TrainingId, out int newTrainingId) ? newTrainingId : 0;
            int newId = _repository.SaveLastTrainingItem(item);
            lastTrainingPairs.Add(oldId, newId);
        }

        foreach (var item in data.LastTrainingExercises ?? [])
        {
            if (!lastTrainingPairs.TryGetValue(item.LastTrainingId, out int newLastTrainingId))
            {
                continue;
            }

            int oldId = item.Id;
            item.Id = 0;
            item.LastTrainingId = newLastTrainingId;
            if (!item.IsBaseExercise())
            {
                item.MarkAsCustomExercise(); // -1 marked custom exercises up to 1.3.5
            }

            int newId = _repository.SaveLastTrainingExerciseItem(item);
        }
    }

    private async Task ExportData()
    {
        IsBusy = true;
        try
        {
            var content = BuildExportJson();
            var filename = Path.Combine(FileSystem.CacheDirectory, "RepositoryData.trday");
            await File.WriteAllTextAsync(filename, content, Encoding.UTF8);

            // no "Saved" toast: the share sheet doesn't say whether the user saved the file or cancelled
            await Share.Default.RequestAsync(new ShareFileRequest()
            {
                Title = AppResources.BackupShareTitle,
                File = new ShareFile(filename, "application/trday"),
            });
        }
        catch (Exception ex)
        {
            LoggingService.TrackError(ex);
            await Toast.Make(AppResources.GenericErrorString).Show();
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Reads the current database into a <see cref="RepositoryData"/> snapshot and serializes it.
    /// Pure w.r.t. MAUI platform APIs so it can be unit tested.
    /// </summary>
    public string BuildExportJson()
    {
        RepositoryData repositoryData = new()
        {
            Trainings = _repository.GetTrainingItems(),
            TrainingExercises = _repository.GetTrainingExerciseItems(),
            Groups = _repository.GetTrainingsGroups(),
            Exercises = _repository.GetExerciseItems(),
            WeightNotes = _repository.GetWeightNotesItems(),
            SuperSets = _repository.GetSuperSetItems(),
            LastTrainings = _repository.GetLastTrainingItems(),
            LastTrainingExercises = _repository.GetLastTrainingExerciseItems()
        };

        return JsonSerializer.Serialize(repositoryData);
    }


    /// <summary>
    /// Saves a workout received as a shared file as a new training. Library exercises are matched by CodeNum,
    /// others are added as custom exercises. Runs in one transaction. Returns the new training id.
    /// </summary>
    public int ImportTraining(TrainingSerialize training)
    {
        int trainingId = 0;
        _repository.RunInTransaction(() =>
        {
            var exercises = _repository.GetExerciseItems().ToList();
            trainingId = _repository.SaveTrainingItem(new TrainingEntity { Title = training.Title });

            // the file carries the sender's superset ids (0, or -1 when missing, means none); map them to new rows of this training
            var superSetIds = training.Items
                .Where(item => item.SuperSetId > 0)
                .GroupBy(item => item.SuperSetId)
                .ToDictionary(group => group.Key, group => _repository.SaveSuperSetItem(new SuperSetEntity
                {
                    TrainingId = trainingId,
                    Count = group.Count(),
                }));

            foreach (var item in training.Items)
            {
                // only library exercises are matched; files from older versions may carry -1 for custom ones
                var exercise = item.IsBaseExercise() ? exercises.FirstOrDefault(a => a.CodeNum == item.CodeNum) : null;
                if (exercise == null)
                {
                    exercise = new ExerciseEntity
                    {
                        Description = item.Description,
                        Name = item.Name,
                        MusclesString = item.Muscles,
                        TagsValue = item.TagsValue,
                    }.MarkAsCustomExercise();
                    exercise.Id = _repository.SaveExerciseItem(exercise);
                    exercises.Add(exercise);
                }

                _repository.SaveTrainingExerciseItem(new TrainingExerciseEntity
                {
                    OrderNumber = item.OrderNumber,
                    TrainingId = trainingId,
                    SuperSetId = item.SuperSetId > 0 ? superSetIds[item.SuperSetId] : 0,
                    ExerciseId = exercise.Id,
                    WeightAndRepsString = item.WeightAndRepsString,
                });
            }
        });

        return trainingId;
    }

    public static void SaveToFile(TrainingSerialize training, string filename)
    {
        var content = JsonSerializer.Serialize(training);
        File.WriteAllText(filename, content, Encoding.UTF8);
    }

    public static TrainingSerialize LoadFromData(string data)
    {
        try
        {
            var training = JsonSerializer.Deserialize<TrainingSerialize>(data);
            return training;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static TrainingSerialize LoadFromFile(string filename)
    {
        try
        {
            var content = File.ReadAllText(filename);
            return LoadFromData(content);
        }
        catch (Exception)
        {
            return null;
        }
    }
}