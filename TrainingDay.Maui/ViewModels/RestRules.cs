namespace TrainingDay.Maui.ViewModels;

/// <param name="ExerciseName">What to do after the rest; the names of all exercises for a superset.</param>
/// <param name="SetNumber">1-based set to do, or null when a whole exercise comes next.</param>
public sealed record RestNextUp(string ExerciseName, int? SetNumber);

/// <summary>
/// Decides when a rest starts during a workout and what comes after it. Null means no rest.
/// </summary>
public static class RestRules
{
    /// <summary>Rest after a set was ticked: yes after each set, in a superset only after a full round.</summary>
    public static RestNextUp? AfterSetFinished(
        IReadOnlyList<SuperSetViewModel<ImplementTrainingExerciseViewModel>> steps,
        int stepIndex,
        ImplementTrainingExerciseViewModel exercise)
    {
        // sets ticked afterwards in an exercise the user already closed
        if (!exercise.IsNotFinished || exercise.IsSkipped)
        {
            return null;
        }

        var next = SuperSetNavigator.FindNext(steps[stepIndex], exercise);
        if (next == null)
        {
            return DescribeFirstPendingStep(steps, stepIndex);
        }

        return next.IsNewRound ? DescribeSet(next.Exercise) : null;
    }

    /// <summary>
    /// Rest after an exercise was finished with the Finish button: only when none of its sets was ticked,
    /// otherwise the user already rested after the last set.
    /// </summary>
    public static RestNextUp? AfterExerciseFinished(
        IReadOnlyList<SuperSetViewModel<ImplementTrainingExerciseViewModel>> steps,
        int finishedStepIndex)
    {
        if (steps[finishedStepIndex].Any(item => item.FinishedSetsCount > 0))
        {
            return null;
        }

        return DescribeFirstPendingStep(steps, finishedStepIndex);
    }

    /// <summary>What comes next when the user starts a rest manually.</summary>
    public static RestNextUp? ForManualRest(
        IReadOnlyList<SuperSetViewModel<ImplementTrainingExerciseViewModel>> steps,
        int stepIndex)
    {
        var step = steps[stepIndex];
        if (!IsPending(step))
        {
            return DescribeFirstPendingStep(steps, stepIndex);
        }

        // in a superset, the exercise that is behind the others is the one to continue with
        var exercise = step.Where(item => item.HasUnfinishedSets).MinBy(item => item.FinishedSetsCount);
        if (exercise != null)
        {
            return DescribeSet(exercise);
        }

        // no sets left: the next exercise, or this one when it has no sets at all (measured by time)
        return step.Any(item => item.HasSets)
            ? DescribeFirstPendingStep(steps, stepIndex)
            : DescribeStep(step);
    }

    /// <returns>Index of the first step that still has to be done, or -1.</returns>
    public static int FindFirstPendingStep(
        IReadOnlyList<SuperSetViewModel<ImplementTrainingExerciseViewModel>> steps,
        int excludedIndex = -1)
    {
        for (int i = 0; i < steps.Count; i++)
        {
            if (i != excludedIndex && IsPending(steps[i]))
            {
                return i;
            }
        }

        return -1;
    }

    public static bool IsPending(SuperSetViewModel<ImplementTrainingExerciseViewModel> step)
    {
        return step.Any(item => item.IsNotFinished && !item.IsSkipped);
    }

    private static RestNextUp? DescribeFirstPendingStep(
        IReadOnlyList<SuperSetViewModel<ImplementTrainingExerciseViewModel>> steps,
        int excludedIndex)
    {
        var index = FindFirstPendingStep(steps, excludedIndex);
        return index < 0 ? null : DescribeStep(steps[index]);
    }

    private static RestNextUp DescribeStep(SuperSetViewModel<ImplementTrainingExerciseViewModel> step)
    {
        return new RestNextUp(string.Join(" - ", step.Select(item => item.Name)), null);
    }

    private static RestNextUp DescribeSet(ImplementTrainingExerciseViewModel exercise)
    {
        return new RestNextUp(exercise.Name, exercise.FirstUnfinishedSetNumber);
    }
}
