using TrainingDay.Common.Extensions;
using TrainingDay.Common.Models;
using TrainingDay.Maui.Mappers;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Models.Database;
using TrainingDay.Maui.ViewModels;

namespace TrainingDay.Maui.Tests.ViewModels
{
    /// <summary>Starting values a built-in template gives its exercises (TrainingExerciseViewModel.Create with PreparedExercise).</summary>
    [TestFixture]
    public class TrainingExerciseViewModelCreateTests
    {
        [Test]
        public void Create_WithRepsDefaults_SetsSetsAndReps()
        {
            var item = TrainingExerciseViewModel.Create(Exercise(180, ExerciseTags.ExerciseByReps), new PreparedExercise(180, Sets: 2, Repetitions: 8));

            Assert.That(item.WeightAndRepsItems, Has.Count.EqualTo(2));
            Assert.That(item.WeightAndRepsItems.Select(set => set.Repetitions), Has.All.EqualTo(8));
            Assert.That(item.WeightAndRepsItems.Select(set => set.Weight), Has.All.EqualTo(0));
        }

        [Test]
        public void Create_WithTimeDefaults_SetsTime()
        {
            var exercise = Exercise(186, ExerciseTags.ExerciseByTime);

            var item = TrainingExerciseViewModel.Create(exercise, new PreparedExercise(186, Time: TimeSpan.FromMinutes(1)));
            Assert.That(item.Time, Is.EqualTo(TimeSpan.FromMinutes(1)));

            // Round-trip through the stored shape the template is saved as.
            var entity = TrainingExerciseMapper.ToEntity(item, trainingId: 1, orderNumber: 0);
            var restored = new TrainingExerciseViewModel(exercise, entity);
            Assert.That(restored.Time, Is.EqualTo(TimeSpan.FromMinutes(1)));
        }

        [Test]
        public void Create_WithRepsDefaults_RoundTripsThroughEntity()
        {
            var exercise = Exercise(181, ExerciseTags.ExerciseByReps);
            var item = TrainingExerciseViewModel.Create(exercise, new PreparedExercise(181, Sets: 2, Repetitions: 10));

            var restored = new TrainingExerciseViewModel(exercise, TrainingExerciseMapper.ToEntity(item, trainingId: 1, orderNumber: 0));

            Assert.That(restored.WeightAndRepsItems, Has.Count.EqualTo(2));
            Assert.That(restored.WeightAndRepsItems.Select(set => set.Repetitions), Has.All.EqualTo(10));
        }

        [Test]
        public void Create_WithTimeDefaultsOnRepsExercise_FallsBackToGenericDefaults()
        {
            var exercise = Exercise(180, ExerciseTags.ExerciseByReps);

            var item = TrainingExerciseViewModel.Create(exercise, new PreparedExercise(180, Time: TimeSpan.FromMinutes(1)));
            var generic = TrainingExerciseViewModel.Create(exercise);

            Assert.That(item.Time, Is.EqualTo(TimeSpan.Zero));
            Assert.That(item.WeightAndRepsItems, Has.Count.EqualTo(generic.WeightAndRepsItems.Count));
            Assert.That(item.WeightAndRepsItems.Select(set => set.Repetitions), Has.All.EqualTo(WeightAndRepsViewModel.DefaultRepetitions));
        }

        [Test]
        public void Create_WithRepsDefaultsOnTimeExercise_LeavesTimeEmpty()
        {
            var item = TrainingExerciseViewModel.Create(Exercise(186, ExerciseTags.ExerciseByTime), new PreparedExercise(186, Sets: 2, Repetitions: 8));

            Assert.That(item.WeightAndRepsItems, Is.Empty);
            Assert.That(item.Time, Is.EqualTo(TimeSpan.Zero));
        }

        private static ExerciseEntity Exercise(int code, params ExerciseTags[] tags)
        {
            return new ExerciseEntity
            {
                Id = code,
                CodeNum = code,
                Name = $"Exercise {code}",
                MusclesString = "Quadriceps",
                TagsValue = ExerciseExtensions.ConvertTagListToInt(tags.Append(ExerciseTags.CanDoAtHome)),
            };
        }
    }
}
