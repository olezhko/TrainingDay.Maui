namespace TrainingDay.Maui.Models;

/// <summary>Same shape as the stored weight-and-reps JSON of a set.</summary>
public sealed record WeightAndRepsSet(double Weight, int Repetitions);
