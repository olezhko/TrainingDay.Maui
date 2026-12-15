namespace TrainingDay.Maui.ViewModels;

/// <param name="Exercise">The exercise to do next.</param>
/// <param name="IsNewRound">True when the round is finished: the next exercise is the same one or an earlier one.</param>
public sealed record SuperSetNext(ImplementTrainingExerciseViewModel Exercise, bool IsNewRound);

public static class SuperSetNavigator
{
    /// <summary>
    /// The exercise to do after a set of <paramref name="current"/>, or null when every set is finished.
    /// Works for a single exercise too: each of its sets is a round.
    /// </summary>
    public static SuperSetNext? FindNext(IList<ImplementTrainingExerciseViewModel> items, ImplementTrainingExerciseViewModel current)
    {
        var currentIndex = items.IndexOf(current);
        if (currentIndex < 0)
        {
            return null;
        }

        for (int offset = 1; offset <= items.Count; offset++)
        {
            var index = (currentIndex + offset) % items.Count;
            if (items[index].HasUnfinishedSets)
            {
                return new SuperSetNext(items[index], index <= currentIndex);
            }
        }

        return null;
    }
}
