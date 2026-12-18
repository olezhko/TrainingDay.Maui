using TrainingDay.Maui.Models.PreparedWorkouts;

namespace TrainingDay.Maui.ViewModels;

/// <summary>Card of a prepared workout.</summary>
public sealed class PreparedTrainingViewModel(PreparedWorkout workout)
{
    public PreparedWorkout Workout { get; } = workout;

    public string Name { get; } = workout.Definition.Name;

    public ImageSource Image { get; } = ImageSource.FromResource(workout.Definition.ImageResource, typeof(PreparedTrainingViewModel).Assembly);

    public string Facts { get; } = PreparedWorkoutFormatter.FormatFacts(workout.Definition);

    public string EquipmentText { get; } = PreparedWorkoutFormatter.FormatEquipmentShort(workout.Equipment);

    public string AccessibleText => $"{Name}, {Facts}, {EquipmentText}";
}
