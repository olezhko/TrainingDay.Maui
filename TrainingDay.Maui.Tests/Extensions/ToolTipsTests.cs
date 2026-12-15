using TrainingDay.Maui.Extensions;

namespace TrainingDay.Maui.Tests.Extensions;

[TestFixture]
public class ToolTipsTests
{
    /// <summary>
    /// The values are bit positions in Settings.ToolTipsState on users' devices. New tooltips go at the end:
    /// changing an existing value brings dismissed tooltips back or hides new ones.
    /// </summary>
    [TestCase(Tooltips.ToolTipAddTrainingButton, 0)]
    [TestCase(Tooltips.ToolTipTapHoldTraining, 1)]
    [TestCase(Tooltips.ToolTipSuperSet, 2)]
    [TestCase(Tooltips.ToolTipFilterMuscle, 3)]
    [TestCase(Tooltips.ToolTipGoogleSync, 4)]
    [TestCase(Tooltips.ToolTipWorkingCancel, 5)]
    [TestCase(Tooltips.ToolTipWorkingSkip, 6)]
    [TestCase(Tooltips.ToolTipWorkingReady, 7)]
    [TestCase(Tooltips.ToolTipHoldImageExercises, 8)]
    [TestCase(Tooltips.ToolTipStartWorkout, 9)]
    [TestCase(Tooltips.ToolTipLetsBuildYourWorkout, 10)]
    [TestCase(Tooltips.ToolTipWorkingRest, 11)]
    public void Tooltips_KeepTheirStoredBitPosition(Tooltips tooltip, int expected)
    {
        Assert.That((int)tooltip, Is.EqualTo(expected));
    }
}
