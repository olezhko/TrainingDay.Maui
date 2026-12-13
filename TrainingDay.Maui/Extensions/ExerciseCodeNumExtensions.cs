using TrainingDay.Maui.Models;

namespace TrainingDay.Maui.Extensions;

public static class ExerciseCodeNumExtensions
{
    /// <summary>
    /// CodeNum of a user-made exercise. Library exercises have 1..<see cref="ConstantKeys.ExerciseMaxCodeNum"/>;
    /// versions up to 1.3.5 also wrote -1 for custom exercises from shared workout files.
    /// </summary>
    private const int CustomExerciseCodeNum = 0;

    /// <summary>
    /// True for a library exercise (CodeNum 1..<see cref="ConstantKeys.ExerciseMaxCodeNum"/>), false for a user-made one.
    /// Negative values count as custom: versions up to 1.3.5 wrote -1 for custom exercises from shared workout files.
    /// </summary>
    public static bool IsBaseExercise(this IExerciseWithCodeNum exercise) => exercise.CodeNum > CustomExerciseCodeNum;

    /// <summary>
    /// Sets the custom-exercise CodeNum (also fixes the legacy -1). Returns the same object, so it can follow an initializer.
    /// </summary>
    public static T MarkAsCustomExercise<T>(this T exercise) where T : IExerciseWithCodeNum
    {
        exercise.CodeNum = CustomExerciseCodeNum;
        return exercise;
    }
}
