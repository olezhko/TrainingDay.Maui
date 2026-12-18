using System.Globalization;
using TrainingDay.Maui.ViewModels;

namespace TrainingDay.Maui.Tests.ViewModels;

[TestFixture]
public class SetEditViewModelTests
{
    [TestCase("en-US", "102.5")]
    [TestCase("en-US", "102,5")]
    [TestCase("de-DE", "102.5")]
    [TestCase("de-DE", "102,5")]
    public void Apply_AcceptsBothDecimalSeparators(string culture, string weight)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo(culture);
        try
        {
            var set = new WeightAndRepsViewModel(40, 10);
            var draft = new SetEditViewModel(set, hasWeight: true) { RepetitionsText = "12", WeightText = weight };

            Assert.That(draft.Apply(), Is.True);
            Assert.That(set.Weight, Is.EqualTo(102.5));
            Assert.That(set.Repetitions, Is.EqualTo(12));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [TestCase("", "40")]
    [TestCase("0", "40")]
    [TestCase("10", "")]
    [TestCase("10", "-5")]
    public void Apply_InvalidValue_LeavesTheSetUnchanged(string repetitions, string weight)
    {
        var set = new WeightAndRepsViewModel(40, 10);
        var draft = new SetEditViewModel(set, hasWeight: true) { RepetitionsText = repetitions, WeightText = weight };

        Assert.That(draft.Apply(), Is.False);
        Assert.That(set.Weight, Is.EqualTo(40));
        Assert.That(set.Repetitions, Is.EqualTo(10));
    }

    [Test]
    public void Steppers_StayInRange_AndDoNotTouchTheSet()
    {
        var set = new WeightAndRepsViewModel(0, 1);
        var draft = new SetEditViewModel(set, hasWeight: true);

        draft.DecreaseRepetitionsCommand.Execute(null);
        draft.DecreaseWeightCommand.Execute(null);

        Assert.That(draft.RepetitionsText, Is.EqualTo("1"));
        Assert.That(draft.WeightText, Is.EqualTo("0"));

        draft.IncreaseRepetitionsCommand.Execute(null);
        Assert.That(draft.RepetitionsText, Is.EqualTo("2"));
        Assert.That(set.Repetitions, Is.EqualTo(1));
    }
}
