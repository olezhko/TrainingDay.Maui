namespace TrainingDay.Maui.Models;

/// <summary>
/// An exercise (entity, history row, view model, file or feed item) identified by its library <see cref="CodeNum"/>.
/// Use <c>IsBaseExercise()</c> / <c>MarkAsCustomExercise()</c> from <c>ExerciseCodeNumExtensions</c> instead of comparing the number.
/// </summary>
public interface IExerciseWithCodeNum
{
    int CodeNum { get; set; }
}
