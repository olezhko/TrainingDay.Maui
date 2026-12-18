namespace TrainingDay.Maui.ViewModels;

/// <summary>The user wants to change the repetitions or weight of one set of an exercise.</summary>
public record SetEditRequest(TrainingExerciseViewModel Exercise, WeightAndRepsViewModel Set);
