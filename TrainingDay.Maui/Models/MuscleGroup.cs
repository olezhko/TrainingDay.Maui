using TrainingDay.Common.Models;

namespace TrainingDay.Maui.Models;

/// <summary>
/// Body area that groups related <see cref="MusclesEnum"/> values. Used by the exercise filter and the
/// workout questionnaire, whose <c>questions_*.json</c> answer options are these names.
/// </summary>
public enum MuscleGroup
{
    Chest,
    Back,
    Shoulders,
    Arms,
    Abdominals,
    Legs,
    Other,
}

/// <summary>One body area and the muscles that belong to it, in display order.</summary>
public sealed record MuscleGroupDefinition(MuscleGroup Group, IReadOnlyList<MusclesEnum> Muscles);

public static class MuscleGroupCatalog
{
    /// <summary>
    /// Every <see cref="MusclesEnum"/> value belongs to exactly one group; a muscle missing here
    /// (e.g. a new enum value) is put into <see cref="MuscleGroup.Other"/> by <see cref="Build"/>.
    /// </summary>
    private static readonly MuscleGroupDefinition[] Definitions =
    [
        new(MuscleGroup.Chest, [MusclesEnum.Chest]),
        new(MuscleGroup.Back, [MusclesEnum.Trapezium, MusclesEnum.WidestBack, MusclesEnum.MiddleBack, MusclesEnum.ErectorSpinae, MusclesEnum.LowerBack]),
        new(MuscleGroup.Shoulders, [MusclesEnum.ShouldersFront, MusclesEnum.ShouldersMiddle, MusclesEnum.ShouldersBack]),
        new(MuscleGroup.Arms, [MusclesEnum.Biceps, MusclesEnum.Triceps, MusclesEnum.Forearm]),
        new(MuscleGroup.Abdominals, [MusclesEnum.Abdominal]),
        new(MuscleGroup.Legs, [MusclesEnum.Quadriceps, MusclesEnum.Thighs, MusclesEnum.Buttocks, MusclesEnum.Caviar, MusclesEnum.ShinCamboloid, MusclesEnum.ShinAnteriorTibialis]),
        new(MuscleGroup.Other, [MusclesEnum.Neck, MusclesEnum.Cardio]),
    ];

    public static IReadOnlyList<MuscleGroupDefinition> Groups { get; } = Build();

    private static readonly IReadOnlyDictionary<MuscleGroup, IReadOnlyList<MusclesEnum>> MusclesByGroup =
        Groups.ToDictionary(definition => definition.Group, definition => definition.Muscles);

    /// <summary>Muscles that belong to <paramref name="group"/>.</summary>
    public static IReadOnlyList<MusclesEnum> MusclesOf(MuscleGroup group) => MusclesByGroup[group];

    private static IReadOnlyList<MuscleGroupDefinition> Build()
    {
        var known = Definitions.SelectMany(definition => definition.Muscles).ToHashSet();
        var unassigned = Enum.GetValues<MusclesEnum>().Where(muscle => !known.Contains(muscle)).ToArray();
        if (unassigned.Length == 0)
            return Definitions;

        return Definitions
            .Select(definition => definition.Group == MuscleGroup.Other
                ? definition with { Muscles = [.. definition.Muscles, .. unassigned] }
                : definition)
            .ToArray();
    }
}
