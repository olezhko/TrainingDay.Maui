using System.Text.Json;
using TrainingDay.Common.Extensions;
using TrainingDay.Common.Models;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Models.Database;
using TrainingDay.Maui.Services;
using TrainingDay.Maui.ViewModels;

namespace TrainingDay.Maui.Tests.Services
{
    [TestFixture]
    public class ProgressServiceTests
    {
        private static readonly int WeightTags = ExerciseExtensions.ConvertTagListToInt([ExerciseTags.ExerciseByRepsAndWeight]);
        private static readonly int RepsTags = ExerciseExtensions.ConvertTagListToInt([ExerciseTags.ExerciseByReps]);
        private static readonly int TimeTags = ExerciseExtensions.ConvertTagListToInt([ExerciseTags.ExerciseByTime]);

        private readonly List<LastTrainingEntity> trainings = [];
        private readonly List<LastTrainingExerciseEntity> exercises = [];
        private readonly List<ExerciseEntity> library = [];

        [SetUp]
        public void SetUp()
        {
            trainings.Clear();
            exercises.Clear();
            library.Clear();
        }

        [Test]
        public void Build_ComputesSetMetrics_FromStoredSets()
        {
            var day = AddTraining(new DateTime(2026, 1, 1));
            AddExercise(day, "Bench", 10, WeightTags, Sets(Set(50, 10), Set(60, 5), Set(60, 1)));

            var point = Build().Single().Points.Single();

            Assert.That(point.MaxWeight, Is.EqualTo(60));
            Assert.That(point.MaxReps, Is.EqualTo(10));
            Assert.That(point.TotalReps, Is.EqualTo(16));
            Assert.That(point.Volume, Is.EqualTo(50 * 10 + 60 * 5 + 60 * 1));
            Assert.That(point.OneRepMax, Is.EqualTo(60 * (1 + 5 / 30.0)).Within(0.001), "Epley: 60x5 (70) beats 50x10 (66.7)");
        }

        [Test]
        public void Build_OrdersPoints_ByWorkoutDate()
        {
            var later = AddTraining(new DateTime(2026, 2, 1));
            var earlier = AddTraining(new DateTime(2026, 1, 1));
            AddExercise(later, "Bench", 10, WeightTags, Sets(Set(70, 5)));
            AddExercise(earlier, "Bench", 10, WeightTags, Sets(Set(50, 5)));

            var progress = Build().Single();

            Assert.That(progress.Points.Select(point => point.MaxWeight), Is.EqualTo(new[] { 50.0, 70.0 }));
            Assert.That(progress.Kind, Is.EqualTo(ExerciseProgressKind.RepsAndWeight));
        }

        [Test]
        public void Build_GroupsLibraryExercise_ByCode_AndUsesCurrentName()
        {
            library.Add(new ExerciseEntity { Id = 1, CodeNum = 10, Name = "Жим лёжа" });
            AddExercise(AddTraining(new DateTime(2026, 1, 1)), "Bench press", 10, WeightTags, Sets(Set(50, 5)));
            AddExercise(AddTraining(new DateTime(2026, 1, 8)), "Жим лёжа", 10, WeightTags, Sets(Set(55, 5)));

            var progress = Build().Single();

            Assert.That(progress.Points, Has.Count.EqualTo(2));
            Assert.That(progress.Name, Is.EqualTo("Жим лёжа"));
        }

        [Test]
        public void Build_GroupsLegacyNegativeCodeExercises_ByName()
        {
            // Up to 1.3.5 custom exercises from shared workouts were saved with CodeNum -1
            AddExercise(AddTraining(new DateTime(2026, 1, 1)), "Side plank", -1, RepsTags, Sets(Set(0, 10)));
            AddExercise(AddTraining(new DateTime(2026, 1, 8)), "Wall sit", -1, RepsTags, Sets(Set(0, 12)));

            Assert.That(Build().Select(item => item.Key), Is.EquivalentTo(new[] { "name:Side plank", "name:Wall sit" }));
        }

        [Test]
        public void Build_GroupsCustomExercises_ByName()
        {
            AddExercise(AddTraining(new DateTime(2026, 1, 1)), "My curl", 0, WeightTags, Sets(Set(10, 10)));
            AddExercise(AddTraining(new DateTime(2026, 1, 8)), "My curl", 0, WeightTags, Sets(Set(12, 10)));
            AddExercise(AddTraining(new DateTime(2026, 1, 8)), "My row", 0, WeightTags, Sets(Set(30, 10)));

            var all = Build();

            Assert.That(all, Has.Count.EqualTo(2));
            Assert.That(all.Single(item => item.Name == "My curl").Points, Has.Count.EqualTo(2));
        }

        [Test]
        public void Build_MergesExerciseRepeatedInOneWorkout()
        {
            var day = AddTraining(new DateTime(2026, 1, 1));
            AddExercise(day, "Bench", 10, WeightTags, Sets(Set(50, 10)));
            AddExercise(day, "Bench", 10, WeightTags, Sets(Set(70, 3)));

            var point = Build().Single().Points.Single();

            Assert.That(point.MaxWeight, Is.EqualTo(70));
            Assert.That(point.TotalReps, Is.EqualTo(13));
        }

        [Test]
        public void Build_WithoutWeights_IsRepsKind()
        {
            AddExercise(AddTraining(new DateTime(2026, 1, 1)), "Push-up", 3, RepsTags, Sets(Set(0, 20)));

            var progress = Build().Single();

            Assert.That(progress.Kind, Is.EqualTo(ExerciseProgressKind.Reps));
            Assert.That(progress.MainMetric, Is.EqualTo(ProgressMetric.MaxReps));
        }

        [Test]
        public void Build_ReadsTimedExercises()
        {
            AddExercise(AddTraining(new DateTime(2026, 1, 1)), "Plank", 7, TimeTags, JsonSerializer.Serialize(TimeSpan.FromSeconds(90)));

            var progress = Build().Single();

            Assert.That(progress.Kind, Is.EqualTo(ExerciseProgressKind.Time));
            Assert.That(progress.Points.Single().Time, Is.EqualTo(TimeSpan.FromSeconds(90)));
        }

        [Test]
        public void Build_SkipsEmptyAndBrokenEntries()
        {
            AddExercise(AddTraining(new DateTime(2026, 1, 1)), "Bench", 10, WeightTags, Sets(Set(50, 0)));
            AddExercise(AddTraining(new DateTime(2026, 1, 2)), "Bench", 10, WeightTags, "not json");
            AddExercise(AddTraining(new DateTime(2026, 1, 3)), "Bench", 10, WeightTags, null);

            Assert.That(Build(), Is.Empty);
        }

        [Test]
        public void Build_IgnoresExercisesOfDeletedWorkouts()
        {
            exercises.Add(new LastTrainingExerciseEntity { LastTrainingId = 99, ExerciseName = "Bench", CodeNum = 10, TagsValue = WeightTags, WeightAndRepsString = Sets(Set(50, 5)) });

            Assert.That(Build(), Is.Empty);
        }

        [Test]
        public void FindNewRecords_ReportsHeavierWeight_WithPreviousBest()
        {
            AddExercise(AddTraining(new DateTime(2026, 1, 1)), "Bench", 10, WeightTags, Sets(Set(60, 5)));
            AddExercise(AddTraining(new DateTime(2026, 1, 8)), "Bench", 10, WeightTags, Sets(Set(55, 5)));
            var today = AddTraining(new DateTime(2026, 1, 15));
            AddExercise(today, "Bench", 10, WeightTags, Sets(Set(62.5, 5)));

            var record = ProgressService.FindNewRecords(Build(), today).Single();

            Assert.That(record.Metric, Is.EqualTo(ProgressMetric.MaxWeight));
            Assert.That(record.Value, Is.EqualTo(62.5));
            Assert.That(record.PreviousBest, Is.EqualTo(60));
        }

        [Test]
        public void FindNewRecords_SameWeightMoreReps_IsOneRepMaxRecord()
        {
            AddExercise(AddTraining(new DateTime(2026, 1, 1)), "Bench", 10, WeightTags, Sets(Set(60, 5)));
            var today = AddTraining(new DateTime(2026, 1, 8));
            AddExercise(today, "Bench", 10, WeightTags, Sets(Set(60, 8)));

            var record = ProgressService.FindNewRecords(Build(), today).Single();

            Assert.That(record.Metric, Is.EqualTo(ProgressMetric.OneRepMax));
        }

        [Test]
        public void FindNewRecords_FirstTimeOrNoImprovement_IsNotRecord()
        {
            AddExercise(AddTraining(new DateTime(2026, 1, 1)), "Bench", 10, WeightTags, Sets(Set(60, 5)));
            var today = AddTraining(new DateTime(2026, 1, 8));
            AddExercise(today, "Bench", 10, WeightTags, Sets(Set(60, 5), Set(40, 12)));
            AddExercise(today, "Squat", 20, WeightTags, Sets(Set(100, 5)));

            Assert.That(ProgressService.FindNewRecords(Build(), today), Is.Empty,
                "Bench: more volume but no heavier set or better 1RM; Squat: done for the first time");
        }

        [Test]
        public void FindNewRecords_IgnoresLaterWorkouts()
        {
            var old = AddTraining(new DateTime(2026, 1, 1));
            AddExercise(old, "Bench", 10, WeightTags, Sets(Set(60, 5)));
            AddExercise(AddTraining(new DateTime(2025, 12, 1)), "Bench", 10, WeightTags, Sets(Set(50, 5)));
            AddExercise(AddTraining(new DateTime(2026, 2, 1)), "Bench", 10, WeightTags, Sets(Set(80, 5)));

            var record = ProgressService.FindNewRecords(Build(), old).Single();

            Assert.That(record.PreviousBest, Is.EqualTo(50));
        }

        [Test]
        public void FindNewRecords_RepsAndTime()
        {
            AddExercise(AddTraining(new DateTime(2026, 1, 1)), "Push-up", 3, RepsTags, Sets(Set(0, 20)));
            AddExercise(AddTraining(new DateTime(2026, 1, 1)), "Plank", 7, TimeTags, JsonSerializer.Serialize(TimeSpan.FromSeconds(60)));
            var today = AddTraining(new DateTime(2026, 1, 8));
            AddExercise(today, "Push-up", 3, RepsTags, Sets(Set(0, 25)));
            AddExercise(today, "Plank", 7, TimeTags, JsonSerializer.Serialize(TimeSpan.FromSeconds(90)));

            var records = ProgressService.FindNewRecords(Build(), today);

            Assert.That(records.Select(record => record.Metric), Is.EquivalentTo(new[] { ProgressMetric.MaxReps, ProgressMetric.Time }));
        }

        private IReadOnlyList<ExerciseProgress> Build() => ProgressService.Build(trainings, exercises, library);

        private int AddTraining(DateTime date)
        {
            var id = trainings.Count + 1;
            trainings.Add(new LastTrainingEntity { Id = id, Time = date, Title = "Workout" });
            return id;
        }

        private void AddExercise(int trainingId, string name, int code, int tags, string? weightAndReps)
        {
            exercises.Add(new LastTrainingExerciseEntity
            {
                LastTrainingId = trainingId,
                ExerciseName = name,
                CodeNum = code,
                TagsValue = tags,
                WeightAndRepsString = weightAndReps!,
            });
        }

        /// <summary>Serialized exactly like the app stores sets, so the test also covers the storage format.</summary>
        private static string Sets(params WeightAndRepsViewModel[] sets) => JsonSerializer.Serialize(sets.ToList());

        private static WeightAndRepsViewModel Set(double weight, int repetitions) => new(weight, repetitions);
    }
}
