using System.Text.Json;
using TrainingDay.Common.Extensions;
using TrainingDay.Common.Models;
using TrainingDay.Maui.Extensions;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Models.Database;

namespace TrainingDay.Maui.Services;

/// <summary>Builds per-exercise progress (weight, reps, time) from the workout history.</summary>
public interface IProgressService
{
    /// <summary>All exercises with at least one recorded result. Reads the whole history: call it off the UI thread.</summary>
    IReadOnlyList<ExerciseProgress> GetAll();

    /// <summary>Progress of one exercise, or null when it has no history.</summary>
    ExerciseProgress? Get(string key);

    /// <summary>
    /// Personal records set in the given (just saved) workout, one per exercise. Reads the whole history: call it off the UI thread.
    /// </summary>
    IReadOnlyList<NewPersonalRecord> GetNewRecords(int lastTrainingId);
}

public class ProgressService : IProgressService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly IRepository repository;

    private sealed record StoredSet(double Weight, int Repetitions);

    private sealed record HistoryEntry(DateTime Date, int LastTrainingId, LastTrainingExerciseEntity Exercise);

    public ProgressService(IRepository repository)
    {
        this.repository = repository;
    }

    public IReadOnlyList<ExerciseProgress> GetAll() =>
        Build(repository.GetLastTrainingItems(), repository.GetLastTrainingExerciseItems(), repository.GetExerciseItems());

    public ExerciseProgress? Get(string key) => GetAll().FirstOrDefault(item => item.Key == key);

    public IReadOnlyList<NewPersonalRecord> GetNewRecords(int lastTrainingId) => FindNewRecords(GetAll(), lastTrainingId);

    /// <summary>
    /// For each exercise of the workout, the first record metric whose value beats every earlier workout.
    /// The first time an exercise is done is not a record: there is nothing to beat yet.
    /// </summary>
    public static IReadOnlyList<NewPersonalRecord> FindNewRecords(IEnumerable<ExerciseProgress> progress, int lastTrainingId)
    {
        var records = new List<NewPersonalRecord>();
        foreach (var item in progress)
        {
            var current = item.Points.FirstOrDefault(point => point.LastTrainingId == lastTrainingId);
            if (current == null)
                continue;

            var previous = item.Points
                .Where(point => point.LastTrainingId != lastTrainingId && point.Date <= current.Date)
                .ToList();
            if (previous.Count == 0)
                continue;

            foreach (var metric in item.RecordMetrics)
            {
                var value = current.GetValue(metric);
                var previousBest = previous.Max(point => point.GetValue(metric));

                // Tiny differences (e.g. 1RM rounding) are not worth celebrating
                if (value > 0 && value - previousBest > 0.01)
                {
                    records.Add(new NewPersonalRecord(item.Name, metric, value, previousBest));
                    break;
                }
            }
        }

        return records;
    }

    /// <summary>Pure part of <see cref="GetAll"/>, separate so it can be tested without a database.</summary>
    public static IReadOnlyList<ExerciseProgress> Build(
        IEnumerable<LastTrainingEntity> trainings,
        IEnumerable<LastTrainingExerciseEntity> trainingExercises,
        IEnumerable<ExerciseEntity> library)
    {
        var trainingDates = trainings.ToDictionary(item => item.Id, item => item.Time);
        if (trainingDates.Count == 0)
            return [];

        // Built-in exercises are shown under their current (localized) name, not the one saved at workout time
        var libraryNames = library
            .Where(item => item.IsBaseExercise())
            .GroupBy(item => item.CodeNum)
            .ToDictionary(group => group.Key, group => group.First().Name);

        return trainingExercises
            .Where(item => trainingDates.ContainsKey(item.LastTrainingId))
            .Select(item => new HistoryEntry(trainingDates[item.LastTrainingId], item.LastTrainingId, item))
            .GroupBy(entry => GetKey(entry.Exercise))
            .Select(group => Build(group.Key, group.OrderBy(entry => entry.Date).ToList(), libraryNames))
            .OfType<ExerciseProgress>()
            .ToList();
    }

    /// <summary>Library exercises keep the same code across languages and renames; custom ones only have their name.</summary>
    private static string GetKey(LastTrainingExerciseEntity exercise) =>
        exercise.IsBaseExercise() ? $"code:{exercise.CodeNum}" : $"name:{exercise.ExerciseName?.Trim()}";

    private static ExerciseProgress? Build(string key, List<HistoryEntry> entries, IReadOnlyDictionary<int, string> libraryNames)
    {
        var latest = entries[^1].Exercise;
        var isTime = ExerciseExtensions.ConvertTagIntToList(latest.TagsValue).Contains(ExerciseTags.ExerciseByTime);

        // One point per workout: an exercise repeated inside a workout counts as one session
        var points = entries
            .GroupBy(entry => entry.LastTrainingId)
            .Select(session => isTime ? BuildTimePoint(session.ToList()) : BuildSetsPoint(session.ToList()))
            .OfType<ExerciseProgressPoint>()
            .OrderBy(point => point.Date)
            .ToList();

        if (points.Count == 0)
            return null;

        var kind = isTime
            ? ExerciseProgressKind.Time
            : points.Any(point => point.MaxWeight > 0) ? ExerciseProgressKind.RepsAndWeight : ExerciseProgressKind.Reps;

        var name = latest.IsBaseExercise() && libraryNames.TryGetValue(latest.CodeNum, out var libraryName)
            ? libraryName
            : latest.ExerciseName;

        return new ExerciseProgress(key, name ?? string.Empty, kind, points);
    }

    private static ExerciseProgressPoint? BuildSetsPoint(List<HistoryEntry> session)
    {
        var sets = session
            .SelectMany(entry => ParseSets(entry.Exercise.WeightAndRepsString))
            .Where(set => set.Repetitions > 0)
            .ToList();

        if (sets.Count == 0)
            return null;

        return new ExerciseProgressPoint(
            session[0].LastTrainingId,
            session[0].Date,
            MaxWeight: sets.Max(set => set.Weight),
            OneRepMax: sets.Max(set => EstimateOneRepMax(set)),
            Volume: sets.Sum(set => set.Weight * set.Repetitions),
            MaxReps: sets.Max(set => set.Repetitions),
            TotalReps: sets.Sum(set => set.Repetitions),
            Time: TimeSpan.Zero);
    }

    private static ExerciseProgressPoint? BuildTimePoint(List<HistoryEntry> session)
    {
        var time = session.Select(entry => ParseTime(entry.Exercise.WeightAndRepsString)).Max();
        if (time <= TimeSpan.Zero)
            return null;

        return new ExerciseProgressPoint(session[0].LastTrainingId, session[0].Date, 0, 0, 0, 0, 0, time);
    }

    /// <summary>Epley formula; a single rep is the weight itself.</summary>
    private static double EstimateOneRepMax(StoredSet set)
    {
        if (set.Weight <= 0)
            return 0;

        return set.Repetitions == 1 ? set.Weight : set.Weight * (1 + set.Repetitions / 30.0);
    }

    private static IEnumerable<StoredSet> ParseSets(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];

        try
        {
            return JsonSerializer.Deserialize<List<StoredSet>>(json, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            // The entry was saved as another type (e.g. a timed exercise later switched to sets)
            return [];
        }
    }

    private static TimeSpan ParseTime(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return TimeSpan.Zero;

        try
        {
            return JsonSerializer.Deserialize<TimeSpan>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return TimeSpan.Zero;
        }
    }
}
