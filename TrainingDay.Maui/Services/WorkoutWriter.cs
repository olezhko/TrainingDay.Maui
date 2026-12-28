using TrainingDay.Maui.Models.Database;
using TrainingDay.Maui.Models.Questions;

namespace TrainingDay.Maui.Services;

public static class WorkoutWriter
{
    /// <summary>Saves the exercises as a new training with its supersets, in one transaction.</summary>
    /// <returns>Id of the created training.</returns>
    public static int Save(IRepository repository, string name, IReadOnlyList<GeneratedWorkoutExercise> exercises)
    {
        int trainingId = 0;
        repository.RunInTransaction(() =>
        {
            trainingId = repository.SaveTrainingItem(new TrainingEntity { Title = name });

            var superSetIds = exercises
                .Where(item => item.SuperSetNumber != 0)
                .GroupBy(item => item.SuperSetNumber)
                .ToDictionary(group => group.Key, group => repository.SaveSuperSetItem(new SuperSetEntity
                {
                    TrainingId = trainingId,
                    Count = group.Count(),
                }));

            int order = 0;
            foreach (var item in exercises)
            {
                repository.SaveTrainingExerciseItem(new TrainingExerciseEntity
                {
                    TrainingId = trainingId,
                    ExerciseId = item.Exercise.Id,
                    OrderNumber = order++,
                    SuperSetId = superSetIds.GetValueOrDefault(item.SuperSetNumber),
                    WeightAndRepsString = item.WeightAndRepsString,
                });
            }
        });

        return trainingId;
    }
}
