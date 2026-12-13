using TrainingDay.Common.Extensions;
using TrainingDay.Common.Models;
using TrainingDay.Maui.Extensions;
using TrainingDay.Maui.Models;

namespace TrainingDay.Maui.Tests.Models
{
    /// <summary>Checks the "Active Age 60+" template against the Common exercise library (specs/002-senior-prepared-training).</summary>
    [TestFixture]
    public class PreparedTemplatesTests
    {
        private static readonly int[] NewExerciseCodes = Enumerable.Range(180, 10).ToArray();

        /// <summary>Exercises the spec (§4.2) rules out for older adults: floor work, crunches, jumps, forward fold, free squat.</summary>
        private static readonly int[] ExcludedCodes =
            [84, 108, 105, 148, 158, 157, 126, 98, 99, 43, 47, 50, 118, 137, 102, 132, 133, 134, 135];

        private static readonly ExerciseTags[] EquipmentTags =
            [ExerciseTags.BarbellExist, ExerciseTags.MachineExist, ExerciseTags.DumbbellExist, ExerciseTags.BenchExist];

        private Dictionary<int, BaseExercise> libraryEn = [];
        private Dictionary<int, BaseExercise> libraryRu = [];
        private Dictionary<int, ExerciseLevels> levels = [];

        [OneTimeSetUp]
        public async Task LoadLibrary()
        {
            libraryEn = (await ResourceExtension.LoadResourceAsync<BaseExercise>("exercises", "en")).ToDictionary(item => item.CodeNum);
            libraryRu = (await ResourceExtension.LoadResourceAsync<BaseExercise>("exercises", "ru")).ToDictionary(item => item.CodeNum);
            levels = (await ResourceExtension.LoadResourceAsync<ExerciseLevels>("exercise_levels")).ToDictionary(item => item.CodeNum);

            Assert.That(libraryEn, Is.Not.Empty, "Common exercises_en.json could not be loaded");
        }

        [Test]
        public void ActiveAge_AllCodeNumsExistInLibrary()
        {
            var missing = PreparedTemplates.ActiveAge.Select(item => item.CodeNum).Where(code => !libraryEn.ContainsKey(code));

            Assert.That(missing, Is.Empty);
        }

        [Test]
        public void ActiveAge_AllCodeNumsWithinMax()
        {
            Assert.That(PreparedTemplates.ActiveAge.Select(item => item.CodeNum), Has.All.LessThanOrEqualTo(ConstantKeys.ExerciseMaxCodeNum));
        }

        [Test]
        public void ActiveAge_HasNoDuplicates()
        {
            Assert.That(PreparedTemplates.ActiveAge.Select(item => item.CodeNum), Is.Unique);
        }

        [Test]
        public void ActiveAge_DefaultsMatchExerciseType()
        {
            foreach (var prepared in PreparedTemplates.ActiveAge)
            {
                var tags = Tags(libraryEn[prepared.CodeNum]);
                bool isTime = tags.Contains(ExerciseTags.ExerciseByTime);
                bool isReps = tags.Contains(ExerciseTags.ExerciseByReps) || tags.Contains(ExerciseTags.ExerciseByRepsAndWeight);

                if (prepared.Time is not null)
                {
                    Assert.That(isTime, Is.True, $"{prepared.CodeNum} has a time default but is not a time exercise");
                    Assert.That(prepared.Time, Is.GreaterThan(TimeSpan.Zero), $"{prepared.CodeNum}");
                }
                else
                {
                    Assert.That(isReps, Is.True, $"{prepared.CodeNum} has reps defaults but is not a reps exercise");
                    Assert.That(prepared.Sets, Is.GreaterThan(0), $"{prepared.CodeNum}");
                    Assert.That(prepared.Repetitions, Is.GreaterThan(0), $"{prepared.CodeNum}");
                }
            }
        }

        [Test]
        public void ActiveAge_NoUnsafeExercises()
        {
            foreach (var prepared in PreparedTemplates.ActiveAge)
            {
                Assert.That(ExcludedCodes, Does.Not.Contain(prepared.CodeNum), $"{prepared.CodeNum} is excluded by the spec");
                Assert.That(Tags(libraryEn[prepared.CodeNum]).Intersect(EquipmentTags), Is.Empty, $"{prepared.CodeNum} needs equipment");
            }
        }

        [Test]
        public void NewExercises_ExistInEnAndRu()
        {
            foreach (var code in NewExerciseCodes)
            {
                foreach (var library in new[] { libraryEn, libraryRu })
                {
                    Assert.That(library.TryGetValue(code, out var exercise), Is.True, $"{code} missing");
                    Assert.That(exercise!.Name, Is.Not.Empty, $"{code}");
                    Assert.That(exercise.Description.StartPosition, Is.Not.Empty, $"{code}");
                    Assert.That(exercise.Description.Execution, Is.Not.Empty, $"{code}");
                    Assert.That(exercise.Description.Advice, Is.Not.Empty, $"{code}");
                }

                Assert.That(libraryRu[code].Tags, Is.EqualTo(libraryEn[code].Tags), $"{code} tags differ between en and ru");
                Assert.That(libraryRu[code].MusclesString, Is.EqualTo(libraryEn[code].MusclesString), $"{code} muscles differ between en and ru");
            }
        }

        [Test]
        public void NewExercises_HaveLevels()
        {
            foreach (var code in NewExerciseCodes)
            {
                Assert.That(levels.TryGetValue(code, out var level), Is.True, $"{code} missing in exercise_levels.json");

                bool isTime = Tags(libraryEn[code]).Contains(ExerciseTags.ExerciseByTime);
                foreach (var values in new[] { level!.Beginner, level.Medium, level.Profi })
                {
                    Assert.That(values, Is.Not.Null, $"{code}");
                    Assert.That(isTime ? values!.Seconds : values!.Repetitions, Is.GreaterThan(0), $"{code}");
                    Assert.That(values.Weight, Is.Zero, $"{code} is bodyweight");
                }
            }
        }

        private static List<ExerciseTags> Tags(BaseExercise exercise)
        {
            return ExerciseExtensions.ConvertTagIntToList(ExerciseExtensions.ConvertTagStringToInt(exercise.Tags)).ToList();
        }
    }
}
