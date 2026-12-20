namespace TrainingDay.Maui.ViewModels;

/// <summary>What <see cref="TrainingViewModel.LeaveSuperSet"/> changed, so that it can be saved and undone.</summary>
/// <param name="SuperSetId">The superset the exercises were in.</param>
/// <param name="Exercises">Exercises that left it: the requested one, or the whole superset when it was dissolved.</param>
/// <param name="IsDissolved">The superset no longer exists, because one exercise can't be a superset.</param>
public sealed record SuperSetRemoval(int SuperSetId, IReadOnlyList<TrainingExerciseViewModel> Exercises, bool IsDissolved);
