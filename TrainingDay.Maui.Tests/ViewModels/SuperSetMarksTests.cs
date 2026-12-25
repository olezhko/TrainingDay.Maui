using TrainingDay.Maui.ViewModels;

namespace TrainingDay.Maui.Tests.ViewModels
{
    [TestFixture]
    public class SuperSetMarksTests
    {
        private static TrainingViewModel CreateTraining(params int[] superSetIds)
        {
            var training = new TrainingViewModel();
            for (int i = 0; i < superSetIds.Length; i++)
            {
                training.AddExercise(new TrainingExerciseViewModel { Name = $"E{i}", SuperSetId = superSetIds[i] });
            }

            return training;
        }

        private static string[] Badges(TrainingViewModel training) => training.Exercises.Select(item => item.SuperSetBadge).ToArray();

        private static string[] Names(TrainingViewModel training) => training.Exercises.Select(item => item.Name).ToArray();

        [Test]
        public void Badges_NumberSupersetsByOrderAndLetterTheirExercises()
        {
            var training = CreateTraining(7, 7, 0, 3, 3);

            Assert.That(Badges(training), Is.EqualTo(new[] { "1A", "1B", "", "2A", "2B" }));
            Assert.That(training.Exercises.Select(item => item.IsFirstInSuperSet), Is.EqualTo(new[] { true, false, false, true, false }));
        }

        [Test]
        public void Joins_DoNotConnectDifferentSupersets()
        {
            var training = CreateTraining(7, 7, 3, 3);

            Assert.That(training.Exercises.Select(item => item.IsJoinedWithPrevious), Is.EqualTo(new[] { false, true, false, true }));
            Assert.That(training.Exercises.Select(item => item.IsJoinedWithNext), Is.EqualTo(new[] { true, false, true, false }));
        }

        [Test]
        public void MovingExerciseAway_KeepsBadgeAndBreaksJoin()
        {
            var training = CreateTraining(7, 7, 0);

            training.Exercises.Move(1, 2);

            Assert.That(Badges(training), Is.EqualTo(new[] { "1A", "", "1B" }));
            Assert.That(training.Exercises.Any(item => item.IsJoinedWithPrevious || item.IsJoinedWithNext), Is.False);
        }

        [Test]
        public void RemovingExercise_ReassignsLetters()
        {
            var training = CreateTraining(7, 7, 7);

            training.DeleteExercise(training.Exercises[0]);

            Assert.That(Badges(training), Is.EqualTo(new[] { "1A", "1B" }));
        }

        [Test]
        public void LeavingSuperset_ClearsMarks()
        {
            var training = CreateTraining(7, 7);

            foreach (var exercise in training.Exercises)
            {
                exercise.SuperSetId = 0;
            }

            training.UpdateSuperSetMarks();

            Assert.That(Badges(training), Has.All.Empty);
            Assert.That(training.Exercises.Any(item => item.IsJoinedWithPrevious || item.IsJoinedWithNext || item.IsFirstInSuperSet), Is.False);
        }

        [Test]
        public void LeaveSuperSet_KeepsTheRestOfALargerSuperset()
        {
            var training = CreateTraining(7, 7, 7);
            var exercise = training.Exercises[1];

            var removal = training.LeaveSuperSet(exercise);

            Assert.That(removal.IsDissolved, Is.False);
            Assert.That(removal.SuperSetId, Is.EqualTo(7));
            Assert.That(removal.Exercises, Is.EqualTo(new[] { exercise }));
            Assert.That(Badges(training), Is.EqualTo(new[] { "1A", "", "1B" }));
        }

        [Test]
        public void LeaveSuperSet_DissolvesAPair()
        {
            var training = CreateTraining(7, 7, 3, 3);

            var removal = training.LeaveSuperSet(training.Exercises[0]);

            Assert.That(removal.IsDissolved, Is.True);
            Assert.That(removal.Exercises, Is.EqualTo(new[] { training.Exercises[0], training.Exercises[1] }));
            Assert.That(training.Exercises.Select(item => item.SuperSetId), Is.EqualTo(new[] { 0, 0, 3, 3 }));
            Assert.That(Badges(training), Is.EqualTo(new[] { "", "", "1A", "1B" }));
        }

        [Test]
        public void RestoreSuperSet_UndoesLeaving()
        {
            var training = CreateTraining(7, 7, 7);

            training.RestoreSuperSet(training.LeaveSuperSet(training.Exercises[1]), 7);

            Assert.That(Badges(training), Is.EqualTo(new[] { "1A", "1B", "1C" }));
        }

        [Test]
        public void RestoreSuperSet_BringsADissolvedPairBackUnderANewId()
        {
            var training = CreateTraining(7, 7);

            training.RestoreSuperSet(training.LeaveSuperSet(training.Exercises[0]), 12);

            Assert.That(training.Exercises.Select(item => item.SuperSetId), Is.EqualTo(new[] { 12, 12 }));
            Assert.That(Badges(training), Is.EqualTo(new[] { "1A", "1B" }));
        }

        [Test]
        public void JoinIntoSuperSet_MovesExercisesAfterTheFirstOne()
        {
            var training = CreateTraining(0, 0, 0, 0, 0);
            var exercises = training.Exercises;

            training.JoinIntoSuperSet([exercises[4], exercises[1], exercises[3]], 9);

            Assert.That(Names(training), Is.EqualTo(new[] { "E0", "E1", "E3", "E4", "E2" }));
            Assert.That(Badges(training), Is.EqualTo(new[] { "", "1A", "1B", "1C", "" }));
        }
    }
}
