namespace TrainingDay.Maui.Models.PreparedWorkouts;

public enum PreparedWorkoutGoal
{
    StrengthAndMuscle,
    GeneralFitness,
    FatLossAndCardio,
    MobilityAndRecovery,
}

/// <summary>What a prepared workout trains. Assigned by hand, not derived from the exercises.</summary>
public enum PreparedWorkoutTarget
{
    FullBody,
    Chest,
    Back,
    Shoulders,
    Arms,
    Abdominals,
    Legs,
}

public enum PreparedWorkoutLength
{
    /// <summary>Up to 20 minutes.</summary>
    Short,

    /// <summary>More than 20 and up to 45 minutes.</summary>
    Medium,

    /// <summary>More than 45 minutes.</summary>
    Long,
}
