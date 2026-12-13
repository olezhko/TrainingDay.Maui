using SQLite;
using System.Text.Json;
using TrainingDay.Common.Extensions;
using System.Collections.Concurrent;
using TrainingDay.Common.Models;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Models.Database;
using TrainingDay.Maui.Extensions;

namespace TrainingDay.Maui.Services;

public interface IRepository
{
    IEnumerable<ExerciseEntity> GetExerciseItems();
    int SaveExerciseItem(ExerciseEntity item);

    IEnumerable<TrainingEntity> GetTrainingItems();
    int SaveTrainingItem(TrainingEntity item);

    IEnumerable<TrainingUnionEntity> GetTrainingsGroups();
    int SaveTrainingGroup(TrainingUnionEntity item);

    IEnumerable<SuperSetEntity> GetSuperSetItems();
    int SaveSuperSetItem(SuperSetEntity item);

    IEnumerable<TrainingExerciseEntity> GetTrainingExerciseItems();
    int SaveTrainingExerciseItem(TrainingExerciseEntity item);

    IEnumerable<LastTrainingEntity> GetLastTrainingItems();
    int SaveLastTrainingItem(LastTrainingEntity item);

    IEnumerable<LastTrainingExerciseEntity> GetLastTrainingExerciseItems();
    int SaveLastTrainingExerciseItem(LastTrainingExerciseEntity item);

    IEnumerable<WeightNoteEntity> GetWeightNotesItems();
    int SaveItem(object item, int id = 0);

    /// <summary>Runs the action in one transaction: if it throws, every change it made is rolled back.</summary>
    void RunInTransaction(Action action);
}

public class Repository : IRepository
{
    SQLiteConnection database;

    public Repository(string filename)
    {
        try
        {
#if ANDROID
            string documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var path = Path.Combine(documentsPath, filename);
            database = new SQLiteConnection(path);
#elif IOS
            string documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.Personal);
            string libraryPath = Path.Combine(documentsPath, "..", "Library");
            var path = Path.Combine(libraryPath, filename);
            database = new SQLiteConnection(path);
#endif
        }
        catch (Exception e)
        {
            Console.WriteLine($"Database Error: {e}");
            return;
        }

        InitBasic();
    }

    private async void InitBasic()
    {
        try
        {
            database.CreateTable<ExerciseEntity>();
            database.CreateTable<TrainingExerciseEntity>();
            database.CreateTable<TrainingEntity>();
            database.CreateTable<LastTrainingEntity>();
            database.CreateTable<WeightNoteEntity>();
            database.CreateTable<LastTrainingExerciseEntity>();
            database.CreateTable<SuperSetEntity>();
            database.CreateTable<TrainingUnionEntity>();
            database.CreateTable<ImageEntity>();
            database.CreateTable<BlogEntity>();
            database.CreateTable<SocialWorkoutCacheEntity>();

            var initExercises = await ResourceExtension.LoadResourceAsync<BaseExercise>("exercises", Settings.GetLanguage().TwoLetterISOLanguageName);
            var dbExercises = GetExerciseItems();

            foreach (var exercise in initExercises)
            {
                AddorUpdateExercise(exercise, dbExercises);
            }

            DeleteBaseDuplicatedExercisesThatUnused(dbExercises);

            DeleteBrokenBlogs();
        }
        catch (Exception e)
        {
            LoggingService.TrackError(e);
        }
    }

    private void DeleteBrokenBlogs()
    {
        var blogs = GetBlogItems();
        foreach (var blog in blogs)
        {
            if (string.IsNullOrEmpty(blog.Title) || blog.ServerId == 0)
            {
                database.Delete<BlogEntity>(blog.Id);
            }
        }
    }

    #region Update Exercises
    private void DeleteBaseDuplicatedExercisesThatUnused(IEnumerable<ExerciseEntity> dbExercises)
    {
        // only library exercises are deduplicated; custom ones all share the same CodeNum
        var dbGroups = dbExercises
            .Where(item => item.IsBaseExercise())
            .GroupBy(item => item.CodeNum)
            .ToList();

        foreach (var group in dbGroups)
        {
            int count = group.Count();
            if (count > 1)
            {
                var etalon = group.First();
                for (int i = 1; i < count; i++)
                {
                    var idForDelete = group.ElementAt(i).Id;

                    var itemsToFix = GetTrainingExerciseItemsByExerciseId(idForDelete);
                    foreach (var item in itemsToFix)
                    {
                        item.ExerciseId = etalon.Id;
                        SaveTrainingExerciseItem(item);
                    }

                    DeleteExerciseItem(idForDelete);
                }
            }
        }
    }
    
    private void AddorUpdateExercise(BaseExercise newExercise, IEnumerable<ExerciseEntity> dbExercises)
    {
        if (newExercise.CodeNum > ConstantKeys.ExerciseMaxCodeNum)
        {
            return;
        }

        try
        {
            var dbExercise = dbExercises.FirstOrDefault(item => item.CodeNum == newExercise.CodeNum) ?? new ExerciseEntity
            {
                CodeNum = newExercise.CodeNum
            };

            dbExercise.DifficultType = newExercise.DifficultLevel;
			dbExercise.Description = JsonSerializer.Serialize(newExercise.Description);
			dbExercise.MusclesString = newExercise.MusclesString;
			dbExercise.Name = newExercise.Name;
			dbExercise.TagsValue = ExerciseExtensions.ConvertTagStringToInt(newExercise.Tags);
			SaveExerciseItem(dbExercise);
		}
		catch (Exception e)
        {
			LoggingService.TrackError(e);
		}
    }

    #endregion

    private int GetLastInsertId() => (int)SQLite3.LastInsertRowid(database.Handle);

    #region Weight Save And Load

    public int SaveWeightNotesItem(WeightNoteEntity item)
    {
        if (item.Id != 0)
        {
            database.Update(item);
            return item.Id;
        }

        return database.Insert(item);
    }

    public IEnumerable<WeightNoteEntity> GetWeightNotesItems()
    {
        return (from i in database.Table<WeightNoteEntity>() select i).ToList();
    }

    #endregion

    #region LastTrainings

    public IEnumerable<LastTrainingEntity> GetLastTrainingItems()
    {
        return (from i in database.Table<LastTrainingEntity>() select i).ToList();
    }

    public int SaveLastTrainingItem(LastTrainingEntity item)
    {
        if (item.Id != 0)
        {
            database.Update(item);
            return item.Id;
        }
        return database.Insert(item);
    }

    public int DeleteLastTraining(int lastId)
    {
        return database.Delete<LastTrainingEntity>(lastId);
    }

    public int SaveLastTrainingExerciseItem(LastTrainingExerciseEntity item)
    {
        if (item.Id != 0)
        {
            database.Update(item);
            return item.Id;
        }
        return database.Insert(item);
    }
    
    public IEnumerable<LastTrainingExerciseEntity> GetLastTrainingExerciseItems()
    {
        return (from i in database.Table<LastTrainingExerciseEntity>() select i).ToList();
    }

    public int DeleteLastTrainingExercise(int lastId)
    {
        return database.Delete<LastTrainingExerciseEntity>(lastId);
    }
    #endregion

    #region Exercise Methods
    public IEnumerable<ExerciseEntity> GetExerciseItems()
    {
        return (from i in database.Table<ExerciseEntity>() select i).ToList();
    }

    public ExerciseEntity GetExerciseItem(int id)
    {
        return database.Get<ExerciseEntity>(id);
    }

    public int DeleteExerciseItem(int id)
    {
        return database.Delete<ExerciseEntity>(id);
    }

    public int SaveExerciseItem(ExerciseEntity item)
    {
        if (item.Id != 0)
        {
            database.Update(item);
            return item.Id;
        }

        database.Insert(item);
        return GetLastInsertId();
    }
    #endregion

    #region TrainingExerciseComm Methods
    public IEnumerable<TrainingExerciseEntity> GetTrainingExerciseItems()
    {
        return database.Table<TrainingExerciseEntity>();
    }

    public IEnumerable<TrainingExerciseEntity> GetTrainingExerciseItemsByExerciseId(int exerciseId)
    {
        return database.Table<TrainingExerciseEntity>().Where(item => item.ExerciseId == exerciseId);
    }

    public int DeleteTrainingExerciseItem(int id)
    {
        return database.Delete<TrainingExerciseEntity>(id);
    }

    public int SaveTrainingExerciseItem(TrainingExerciseEntity item)
    {
        if (item.Id != 0)
        {
            database.Update(item);
            return item.Id;
        }
        database.Insert(item);
        return GetLastInsertId();
    }

    public List<TrainingExerciseData> GetTrainingExercisesByTrainingId(int trainingId)
    {
        var trainingExercises = database.Table<TrainingExerciseEntity>()
            .Where(item => item.TrainingId == trainingId)
            .OrderBy(item => item.OrderNumber)
            .ToList();

        if (trainingExercises.Count == 0)
        {
            return [];
        }

        var exerciseIds = trainingExercises.Select(item => item.ExerciseId).Distinct().ToList();
        var exercises = database.Table<ExerciseEntity>()
            .Where(item => exerciseIds.Contains(item.Id))
            .ToDictionary(item => item.Id);

        // rows pointing to a deleted exercise are skipped
        return trainingExercises
            .Where(item => exercises.ContainsKey(item.ExerciseId))
            .Select(item => new TrainingExerciseData(item, exercises[item.ExerciseId]))
            .ToList();
    }

    public void DeleteTrainingExerciseItemByTrainingId(int trainingId)
    {
        database.Table<TrainingExerciseEntity>().Delete(item => item.TrainingId == trainingId);
    }
    #endregion

    #region Training Methods
    public IEnumerable<TrainingEntity> GetTrainingItems()
    {
        return (from i in database.Table<TrainingEntity>() select i).ToList();
    }

    public TrainingEntity GetTrainingItem(int id)
    {
        try
        {
            return database.Get<TrainingEntity>(id);
        }
        catch
        {
            return new TrainingEntity();
        }
    }

    public int DeleteTrainingItem(int id)
    {
        return database.Delete<TrainingEntity>(id);
    }

    public int SaveTrainingItem(TrainingEntity item)
    {
        if (item.Id != 0)
        {
            database.Update(item);
            return item.Id;
        }
        database.Insert(item);
        return GetLastInsertId();
    }
    #endregion

    #region SuperSet
    public IEnumerable<SuperSetEntity> GetSuperSetItems()
    {
        return (from i in database.Table<SuperSetEntity>() select i).ToList();
    }

    public int SaveSuperSetItem(SuperSetEntity item)
    {
        if (item.Id != 0)
        {
            database.Update(item);
            return item.Id;
        }
        database.Insert(item);
        return GetLastInsertId();
    }

    public int DeleteSuperSetItem(int id)
    {
        return database.Delete<SuperSetEntity>(id);
    }

    public void DeleteSuperSetsByTrainingId(int trainingId)
    {
        database.Table<SuperSetEntity>().Delete(item => item.TrainingId == trainingId);
    }
    #endregion

    #region Image
    // image bytes by url (null = no image), so list cells don't hit SQLite on every scroll
    private readonly ConcurrentDictionary<string, byte[]?> imageDataCache = new();

    public ImageEntity GetImage(string imageUrl)
    {
        return database.Find<ImageEntity>(a => a.Url == imageUrl);
    }

    public bool TryGetCachedImageData(string imageUrl, out byte[]? data) => imageDataCache.TryGetValue(imageUrl, out data);

    public byte[]? GetImageData(string imageUrl) => imageDataCache.GetOrAdd(imageUrl, url => GetImage(url)?.Data);

    public int SaveImage(ImageEntity item)
    {
        imageDataCache.TryRemove(item.Url, out _);

        if (item.Id != 0)
        {
            database.Update(item);
            return item.Id;
        }
        database.Insert(item);
        return GetLastInsertId();
    }
    #endregion

    public IEnumerable<TrainingUnionEntity> GetTrainingsGroups()
    {
        return (from i in database.Table<TrainingUnionEntity>() select i).ToList();
    }

    public int SaveTrainingGroup(TrainingUnionEntity item)
    {
        if (item.Id != 0)
        {
            database.Update(item);
            return item.Id;
        }

        database.Insert(item);
        return GetLastInsertId();
    }

    public TrainingUnionEntity GetTrainingGroup(int id)
    {
        return database.Get<TrainingUnionEntity>(id);
    }

    public int DeleteTrainingGroup(int id)
    {
        return database.Delete<TrainingUnionEntity>(id);
    }

    public int SaveItem(object item, int id = 0)
    {
        if (id != 0)
        {
            database.Update(item);
            return id;
        }

        database.Insert(item);
        return GetLastInsertId();
    }

    public void RunInTransaction(Action action)
    {
        database.RunInTransaction(action);
    }

    public void DeleteTrainingExerciseItemByExerciseId(int itemExerciseId)
    {
        database.Table<TrainingExerciseEntity>().Delete(item => item.ExerciseId == itemExerciseId);
    }

    public IEnumerable<BlogEntity> GetBlogItems()
    {
        return [.. (from i in database.Table<BlogEntity>() select i)];
    }

    #region SocialWorkoutsCache
    public IEnumerable<SocialWorkoutCacheEntity> GetSocialWorkoutCacheItems()
    {
        return (from i in database.Table<SocialWorkoutCacheEntity>() select i).OrderByDescending(item => item.Date).ToList();
    }

    public void SaveSocialWorkoutCacheItems(IEnumerable<SocialWorkoutCacheEntity> items)
    {
        database.RunInTransaction(() =>
        {
            database.DeleteAll<SocialWorkoutCacheEntity>();
            foreach (var item in items.Take(10))
            {
                database.Insert(item);
            }
        });
    }
    #endregion
}