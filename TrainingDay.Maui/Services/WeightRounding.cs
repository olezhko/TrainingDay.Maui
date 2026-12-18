using TrainingDay.Maui.Models;

namespace TrainingDay.Maui.Services;

public static class WeightRounding
{
    private const double PoundsInKilogram = 2.20462;

    /// <summary>Converts kg to the user's unit and rounds to a step that can be loaded on a bar or picked as a dumbbell.</summary>
    public static double FromKilograms(double kilograms, MeasureWeightTypes weightUnit)
    {
        if (kilograms <= 0)
        {
            return 0;
        }

        bool isPounds = weightUnit == MeasureWeightTypes.Lbs;
        double value = isPounds ? kilograms * PoundsInKilogram : kilograms;
        double step = isPounds
            ? (value >= 40 ? 5 : 1)
            : (value >= 20 ? 2.5 : 1);

        return Math.Max(step, Math.Round(value / step) * step);
    }
}
