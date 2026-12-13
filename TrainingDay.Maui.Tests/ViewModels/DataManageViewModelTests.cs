using System.Globalization;
using TrainingDay.Maui.Models.Database;
using TrainingDay.Maui.Models.Serialize;
using TrainingDay.Maui.ViewModels;

namespace TrainingDay.Maui.Tests.ViewModels;

[TestFixture]
public class DataManageViewModelTests
{
    private CultureInfo _originalCulture;
    private CultureInfo _originalUiCulture;

    [SetUp]
    public void SetUp()
    {
        _originalCulture = CultureInfo.CurrentCulture;
        _originalUiCulture = CultureInfo.CurrentUICulture;
    }

    [TearDown]
    public void TearDown()
    {
        CultureInfo.CurrentCulture = _originalCulture;
        CultureInfo.CurrentUICulture = _originalUiCulture;
    }

    private static void WithCulture(string cultureName, Action action)
    {
        var culture = new CultureInfo(cultureName);
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        action();
    }

    [Test]
    public void ExportThenImport_RoundTripsWeightAndDate_WhenExportedUnderRuAndImportedUnderEn()
    {
        var sourceRepository = new FakeRepository();
        var date = new DateTime(2026, 3, 15, 8, 30, 0, DateTimeKind.Utc);
        sourceRepository.WeightNotes.Add(new WeightNoteEntity { Weight = 82.5, Date = date, Type = 1 });

        string json = null;
        WithCulture("ru-RU", () =>
        {
            var exportViewModel = new DataManageViewModel(sourceRepository);
            json = exportViewModel.BuildExportJson();
        });

        // The exported number must use an invariant decimal point, not the ru-RU comma.
        Assert.That(json, Does.Contain("82.5"));
        Assert.That(json, Does.Not.Contain("82,5"));

        var targetRepository = new FakeRepository();
        WithCulture("en-US", () =>
        {
            var importViewModel = new DataManageViewModel(targetRepository);
            importViewModel.ApplyImportJson(json);
        });

        Assert.That(targetRepository.WeightNotes, Has.Count.EqualTo(1));
        Assert.That(targetRepository.WeightNotes[0].Weight, Is.EqualTo(82.5));
        Assert.That(targetRepository.WeightNotes[0].Date, Is.EqualTo(date));
    }

    [Test]
    public void ExportThenImport_RoundTripsElapsedTime_WhenExportedUnderRuAndImportedUnderEn()
    {
        var sourceRepository = new FakeRepository();
        var training = new TrainingEntity { Title = "Leg day" };
        sourceRepository.SaveTrainingItem(training);
        var trainingTime = new DateTime(2026, 5, 1, 18, 0, 0, DateTimeKind.Utc);
        var elapsed = new TimeSpan(0, 1, 23, 45);
        sourceRepository.LastTrainings.Add(new LastTrainingEntity
        {
            Title = training.Title,
            Time = trainingTime,
            ElapsedTime = elapsed,
            TrainingId = training.Id,
        });

        string json = null;
        WithCulture("ru-RU", () =>
        {
            var exportViewModel = new DataManageViewModel(sourceRepository);
            json = exportViewModel.BuildExportJson();
        });

        var targetRepository = new FakeRepository();
        WithCulture("en-US", () =>
        {
            var importViewModel = new DataManageViewModel(targetRepository);
            importViewModel.ApplyImportJson(json);
        });

        Assert.That(targetRepository.LastTrainings, Has.Count.EqualTo(1));
        Assert.That(targetRepository.LastTrainings[0].Time, Is.EqualTo(trainingTime));
        Assert.That(targetRepository.LastTrainings[0].ElapsedTime, Is.EqualTo(elapsed));
    }

    [Test]
    public void ExportThenImport_RemapsTrainingAndExerciseIds()
    {
        var sourceRepository = new FakeRepository();
        var exercise = new ExerciseEntity { Name = "Squat", CodeNum = 0 };
        sourceRepository.SaveExerciseItem(exercise);
        var training = new TrainingEntity { Title = "Leg day" };
        sourceRepository.SaveTrainingItem(training);
        var superSet = new SuperSetEntity { Count = 2, TrainingId = training.Id };
        sourceRepository.SaveSuperSetItem(superSet);
        var trainingExercise = new TrainingExerciseEntity
        {
            TrainingId = training.Id,
            ExerciseId = exercise.Id,
            SuperSetId = superSet.Id,
            OrderNumber = 1,
            WeightAndRepsString = "[]",
        };
        sourceRepository.SaveTrainingExerciseItem(trainingExercise);

        var exportViewModel = new DataManageViewModel(sourceRepository);
        var json = exportViewModel.BuildExportJson();

        var targetRepository = new FakeRepository();
        // Simulate the target phone already having its own data with clashing ids.
        targetRepository.SaveExerciseItem(new ExerciseEntity { Name = "Existing", CodeNum = 0 });
        targetRepository.SaveTrainingItem(new TrainingEntity { Title = "Existing" });

        var importViewModel = new DataManageViewModel(targetRepository);
        importViewModel.ApplyImportJson(json);

        Assert.That(targetRepository.Exercises, Has.Count.EqualTo(2));
        Assert.That(targetRepository.Trainings, Has.Count.EqualTo(2));
        Assert.That(targetRepository.TrainingExercises, Has.Count.EqualTo(1));

        var importedExercise = targetRepository.Exercises.Last();
        var importedTraining = targetRepository.Trainings.Last();
        var importedSuperSet = targetRepository.SuperSets.Single();
        var importedTrainingExercise = targetRepository.TrainingExercises.Single();

        Assert.That(importedTrainingExercise.ExerciseId, Is.EqualTo(importedExercise.Id));
        Assert.That(importedTrainingExercise.TrainingId, Is.EqualTo(importedTraining.Id));
        Assert.That(importedTrainingExercise.SuperSetId, Is.EqualTo(importedSuperSet.Id));
        Assert.That(importedSuperSet.TrainingId, Is.EqualTo(importedTraining.Id));
    }

    [Test]
    public void ApplyImportJson_SkipsOrphanedSuperSet_AndKeepsHistoryOfDeletedTraining()
    {
        // Reproduces a real exported file where a SuperSet and several LastTrainings
        // referenced a TrainingId whose Training row no longer existed (deleted on the
        // source phone without cleaning up its dependents).
        var validTraining = new TrainingEntity { Id = 1, Title = "Leg day" };
        var orphanedSuperSet = new SuperSetEntity { Id = 1, Count = 2, TrainingId = 8 };
        var validLastTraining = new LastTrainingEntity { Id = 1, Title = "Leg day", TrainingId = 1, Time = DateTime.UtcNow, ElapsedTime = TimeSpan.FromMinutes(30) };
        var orphanedLastTraining = new LastTrainingEntity { Id = 2, Title = "Deleted training", TrainingId = 8, Time = DateTime.UtcNow, ElapsedTime = TimeSpan.FromMinutes(10) };

        var data = new RepositoryData
        {
            Trainings = new[] { validTraining },
            TrainingExercises = Array.Empty<TrainingExerciseEntity>(),
            Groups = Array.Empty<TrainingUnionEntity>(),
            Exercises = Array.Empty<ExerciseEntity>(),
            WeightNotes = Array.Empty<WeightNoteEntity>(),
            SuperSets = new[] { orphanedSuperSet },
            LastTrainings = new[] { validLastTraining, orphanedLastTraining },
            LastTrainingExercises = Array.Empty<LastTrainingExerciseEntity>(),
        };
        var json = System.Text.Json.JsonSerializer.Serialize(data);

        var targetRepository = new FakeRepository();
        var importViewModel = new DataManageViewModel(targetRepository);

        Assert.That(importViewModel.ApplyImportJson(json), Is.True);

        Assert.That(targetRepository.Trainings, Has.Count.EqualTo(1));
        Assert.That(targetRepository.SuperSets, Is.Empty);
        // history of a deleted training is kept, unlinked (TrainingId 0), so Statistics and Progress keep it
        Assert.That(targetRepository.LastTrainings, Has.Count.EqualTo(2));
        Assert.That(targetRepository.LastTrainings[0].TrainingId, Is.EqualTo(targetRepository.Trainings[0].Id));
        var orphan = targetRepository.LastTrainings.Single(item => item.Title == "Deleted training");
        Assert.That(orphan.TrainingId, Is.Zero);
    }

    [TestCase("not json")]
    [TestCase("null")]
    public void ApplyImportJson_ReturnsFalse_ForBrokenFile(string content)
    {
        var targetRepository = new FakeRepository();
        var importViewModel = new DataManageViewModel(targetRepository);

        Assert.That(importViewModel.ApplyImportJson(content), Is.False);
    }

    [Test]
    public void ApplyImportJson_RollsBackEverything_WhenItFailsHalfway()
    {
        // weight notes are saved first; the group's broken training list then throws
        var data = new RepositoryData
        {
            WeightNotes = new[] { new WeightNoteEntity { Weight = 80, Date = DateTime.UtcNow, Type = 1 } },
            Trainings = new[] { new TrainingEntity { Id = 1, Title = "Leg day" } },
            Groups = new[] { new TrainingUnionEntity { Id = 1, TrainingIDsString = "{broken" } },
        };
        var json = System.Text.Json.JsonSerializer.Serialize(data);

        var targetRepository = new FakeRepository();
        var importViewModel = new DataManageViewModel(targetRepository);

        Assert.That(importViewModel.ApplyImportJson(json), Is.False);
        Assert.That(targetRepository.WeightNotes, Is.Empty);
        Assert.That(targetRepository.Trainings, Is.Empty);
    }

    [Test]
    public void ApplyImportJson_KeepsExercise_WhenItsSuperSetIsMissing()
    {
        var data = new RepositoryData
        {
            Trainings = new[] { new TrainingEntity { Id = 1, Title = "Leg day" } },
            Exercises = new[] { new ExerciseEntity { Id = 1, Name = "Side plank" } },
            TrainingExercises = new[]
            {
                new TrainingExerciseEntity { Id = 1, TrainingId = 1, ExerciseId = 1, SuperSetId = 99, WeightAndRepsString = "[]" },
            },
        };
        var json = System.Text.Json.JsonSerializer.Serialize(data);

        var targetRepository = new FakeRepository();
        var importViewModel = new DataManageViewModel(targetRepository);

        Assert.That(importViewModel.ApplyImportJson(json), Is.True);
        Assert.That(targetRepository.TrainingExercises, Has.Count.EqualTo(1));
        Assert.That(targetRepository.TrainingExercises[0].SuperSetId, Is.Zero);
    }

    [Test]
    public void ApplyImportJson_SkipsUnmatchedLibraryExercise_InsteadOfThrowing()
    {
        // A library exercise (CodeNum != 0) whose CodeNum has no match in the target's
        // base exercise list previously threw a NullReferenceException from
        // FirstOrDefault(...).Id, aborting the whole import.
        var unmatchedExercise = new ExerciseEntity { Id = 1, Name = "Retired exercise", CodeNum = 999 };
        var trainingExerciseForUnmatched = new TrainingExerciseEntity
        {
            Id = 1,
            TrainingId = 1,
            ExerciseId = 1,
            OrderNumber = 1,
            WeightAndRepsString = "[]",
        };
        var matchedExercise = new ExerciseEntity { Id = 2, Name = "Squat", CodeNum = 42 };
        var trainingExerciseForMatched = new TrainingExerciseEntity
        {
            Id = 2,
            TrainingId = 1,
            ExerciseId = 2,
            OrderNumber = 2,
            WeightAndRepsString = "[]",
        };
        var training = new TrainingEntity { Id = 1, Title = "Leg day" };

        var data = new RepositoryData
        {
            Trainings = new[] { training },
            TrainingExercises = new[] { trainingExerciseForUnmatched, trainingExerciseForMatched },
            Groups = Array.Empty<TrainingUnionEntity>(),
            Exercises = new[] { unmatchedExercise, matchedExercise },
            WeightNotes = Array.Empty<WeightNoteEntity>(),
            SuperSets = Array.Empty<SuperSetEntity>(),
            LastTrainings = Array.Empty<LastTrainingEntity>(),
            LastTrainingExercises = Array.Empty<LastTrainingExerciseEntity>(),
        };
        var json = System.Text.Json.JsonSerializer.Serialize(data);

        var targetRepository = new FakeRepository();
        // Target's base library only has the CodeNum 42 exercise; CodeNum 999 doesn't exist here.
        var baseExercise = new ExerciseEntity { Name = "Squat", CodeNum = 42 };
        targetRepository.SaveExerciseItem(baseExercise);

        var importViewModel = new DataManageViewModel(targetRepository);

        Assert.That(importViewModel.ApplyImportJson(json), Is.True);

        Assert.That(targetRepository.Trainings, Has.Count.EqualTo(1));
        Assert.That(targetRepository.TrainingExercises, Has.Count.EqualTo(1));
        Assert.That(targetRepository.TrainingExercises[0].ExerciseId, Is.EqualTo(baseExercise.Id));
    }

    [Test]
    public void ExportThenImport_MatchesBaseExerciseByCodeNum_InsteadOfDuplicating()
    {
        var sourceRepository = new FakeRepository();
        var exercise = new ExerciseEntity { Name = "Bench press", CodeNum = 42 };
        sourceRepository.SaveExerciseItem(exercise);

        var exportViewModel = new DataManageViewModel(sourceRepository);
        var json = exportViewModel.BuildExportJson();

        var targetRepository = new FakeRepository();
        var baseExercise = new ExerciseEntity { Name = "Bench press", CodeNum = 42 };
        targetRepository.SaveExerciseItem(baseExercise);

        var importViewModel = new DataManageViewModel(targetRepository);
        importViewModel.ApplyImportJson(json);

        Assert.That(targetRepository.Exercises, Has.Count.EqualTo(1));
        Assert.That(targetRepository.Exercises[0].Id, Is.EqualTo(baseExercise.Id));
    }

    [Test]
    public void ApplyImportJson_KeepsLegacyCustomExercisesWithNegativeCodeNum_Separate()
    {
        // Up to 1.3.5 custom exercises from shared workout files were saved with CodeNum -1
        var training = new TrainingEntity { Id = 1, Title = "Shared" };
        var plank = new ExerciseEntity { Id = 1, Name = "Side plank", CodeNum = -1 };
        var hold = new ExerciseEntity { Id = 2, Name = "Wall sit", CodeNum = -1 };
        var lastTraining = new LastTrainingEntity { Id = 1, Title = "Shared", TrainingId = 1, Time = DateTime.UtcNow };
        var data = new RepositoryData
        {
            Trainings = new[] { training },
            TrainingExercises = new[]
            {
                new TrainingExerciseEntity { Id = 1, TrainingId = 1, ExerciseId = 1, OrderNumber = 0 },
                new TrainingExerciseEntity { Id = 2, TrainingId = 1, ExerciseId = 2, OrderNumber = 1 },
            },
            Groups = Array.Empty<TrainingUnionEntity>(),
            Exercises = new[] { plank, hold },
            WeightNotes = Array.Empty<WeightNoteEntity>(),
            SuperSets = Array.Empty<SuperSetEntity>(),
            LastTrainings = new[] { lastTraining },
            LastTrainingExercises = new[] { new LastTrainingExerciseEntity { Id = 1, LastTrainingId = 1, ExerciseName = "Side plank", CodeNum = -1 } },
        };
        var json = System.Text.Json.JsonSerializer.Serialize(data);

        var targetRepository = new FakeRepository();
        new DataManageViewModel(targetRepository).ApplyImportJson(json);

        Assert.That(targetRepository.Exercises.Select(item => item.Name), Is.EquivalentTo(new[] { "Side plank", "Wall sit" }));
        Assert.That(targetRepository.Exercises.Select(item => item.CodeNum), Is.All.EqualTo(0));
        Assert.That(targetRepository.TrainingExercises.Select(item => item.ExerciseId).Distinct().Count(), Is.EqualTo(2));
        Assert.That(targetRepository.LastTrainingExercises.Single().CodeNum, Is.EqualTo(0));
    }

    [Test]
    public void ImportTraining_MatchesLibraryExercises_AddsCustomOnes_AndCountsSuperSets()
    {
        var targetRepository = new FakeRepository();
        var squat = new ExerciseEntity { Name = "Squat", CodeNum = 42 };
        targetRepository.SaveExerciseItem(squat);

        var training = new TrainingSerialize { Title = "Shared" };
        training.Items.Add(new TrainingExerciseSerialize { CodeNum = 42, Name = "Squat", OrderNumber = 0, SuperSetId = 1, WeightAndRepsString = "[]" });
        training.Items.Add(new TrainingExerciseSerialize { CodeNum = -1, Name = "Side plank", OrderNumber = 1, SuperSetId = 1, WeightAndRepsString = "[]" });
        training.Items.Add(new TrainingExerciseSerialize { CodeNum = 0, Name = "Wall sit", OrderNumber = 2, WeightAndRepsString = "[]" });

        var trainingId = new DataManageViewModel(targetRepository).ImportTraining(training);

        Assert.That(targetRepository.Trainings.Single().Id, Is.EqualTo(trainingId));
        Assert.That(targetRepository.Exercises, Has.Count.EqualTo(3)); // squat reused, two custom added
        Assert.That(targetRepository.Exercises.Where(item => item.Name != "Squat").Select(item => item.CodeNum), Is.All.EqualTo(0));

        var superSet = targetRepository.SuperSets.Single();
        Assert.That(superSet.Count, Is.EqualTo(2));
        Assert.That(superSet.TrainingId, Is.EqualTo(trainingId));

        var rows = targetRepository.TrainingExercises.OrderBy(item => item.OrderNumber).ToList();
        Assert.That(rows[0].ExerciseId, Is.EqualTo(squat.Id));
        Assert.That(rows.Select(item => item.SuperSetId), Is.EqualTo(new[] { superSet.Id, superSet.Id, 0 }));
    }
}
