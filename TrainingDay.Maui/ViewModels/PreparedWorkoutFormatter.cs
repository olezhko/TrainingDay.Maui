using TrainingDay.Maui.Extensions;
using TrainingDay.Maui.Models.PreparedWorkouts;
using TrainingDay.Maui.Models.Questions;
using TrainingDay.Maui.Resources.Strings;

namespace TrainingDay.Maui.ViewModels;

/// <summary>Display text for the facts about prepared workouts.</summary>
public static class PreparedWorkoutFormatter
{
    /// <summary>Length and level, e.g. "~30 min · Beginner".</summary>
    public static string FormatFacts(PreparedWorkoutDefinition definition) =>
        $"{AppResources.WorkoutMinutesFormat.Fill(definition.Minutes)} · {GetName(definition.Level)}";

    /// <summary>A workout on machines needs a gym anyway, so its other equipment isn't listed.</summary>
    public static string FormatEquipmentShort(IReadOnlySet<WorkoutEquipment> equipment) =>
        equipment.Contains(WorkoutEquipment.Machines) ? AppResources.EquipmentGym : FormatEquipment(equipment);

    public static string FormatEquipment(IReadOnlySet<WorkoutEquipment> equipment) =>
        equipment.Count == 0 ? AppResources.FilterNoEquipment : string.Join(", ", equipment.Order().Select(GetName));

    public static string GetName(WorkoutEquipment equipment) => equipment switch
    {
        WorkoutEquipment.Dumbbells => AppResources.EquipmentDumbbells,
        WorkoutEquipment.Barbell => AppResources.FilterBarbell,
        WorkoutEquipment.Bench => AppResources.EquipmentBench,
        WorkoutEquipment.Machines => AppResources.EquipmentMachines,
        WorkoutEquipment.PullUpBar => AppResources.EquipmentPullUpBar,
        WorkoutEquipment.ResistanceBand => AppResources.FilterResistanceBand,
        _ => AppResources.FilterNoEquipment,
    };

    public static string GetName(WorkoutLevel level) => level switch
    {
        WorkoutLevel.Beginner => AppResources.WorkoutLevelBeginner,
        WorkoutLevel.Intermediate => AppResources.WorkoutLevelIntermediate,
        _ => AppResources.WorkoutLevelAdvanced,
    };

    public static string GetName(PreparedWorkoutLength length) => length switch
    {
        PreparedWorkoutLength.Short => AppResources.WorkoutLengthShort,
        PreparedWorkoutLength.Medium => AppResources.WorkoutLengthMedium,
        _ => AppResources.WorkoutLengthLong,
    };

    public static string GetName(PreparedWorkoutTarget target) => target switch
    {
        PreparedWorkoutTarget.FullBody => AppResources.MuscleTargetFullBody,
        PreparedWorkoutTarget.Chest => AppResources.MuscleGroupChest,
        PreparedWorkoutTarget.Back => AppResources.MuscleGroupBack,
        PreparedWorkoutTarget.Shoulders => AppResources.MuscleGroupShoulders,
        PreparedWorkoutTarget.Arms => AppResources.MuscleGroupArms,
        PreparedWorkoutTarget.Abdominals => AppResources.MuscleGroupAbs,
        _ => AppResources.MuscleGroupLegs,
    };

    public static string GetName(PreparedWorkoutGoal goal) => goal switch
    {
        PreparedWorkoutGoal.StrengthAndMuscle => AppResources.PreparedGoalStrength,
        PreparedWorkoutGoal.GeneralFitness => AppResources.PreparedGoalFitness,
        PreparedWorkoutGoal.FatLossAndCardio => AppResources.PreparedGoalCardio,
        _ => AppResources.PreparedGoalMobility,
    };
}
