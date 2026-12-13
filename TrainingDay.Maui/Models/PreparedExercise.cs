namespace TrainingDay.Maui.Models;

/// <summary>
/// One exercise of a built-in template with its starting values.
/// Reps exercises use <see cref="Sets"/> × <see cref="Repetitions"/> (bodyweight); time exercises use <see cref="Time"/>.
/// </summary>
public sealed record PreparedExercise(int CodeNum, int Sets = 0, int Repetitions = 0, TimeSpan? Time = null);
