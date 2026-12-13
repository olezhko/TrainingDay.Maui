namespace TrainingDay.Maui.Models;

/// <summary>Built-in templates defined with per-exercise starting values (see specs/002-senior-prepared-training).</summary>
public static class PreparedTemplates
{
    /// <summary>Stable analytics id of the "Active Age 60+" template; its display name is localized.</summary>
    public const string ActiveAgeKey = "active_age_60";

    /// <summary>
    /// "Active Age 60+": chair and wall only, no floor work, no jumps.
    /// Order is the training order: warm-up, mobility, strength, balance, cool-down.
    /// </summary>
    public static IReadOnlyList<PreparedExercise> ActiveAge { get; } =
    [
        // Warm-up
        new(90, Time: TimeSpan.FromMinutes(3)),       // Brisk Walking
        new(182, Sets: 1, Repetitions: 20),           // Seated Marching
        // Mobility
        new(140, Sets: 1, Repetitions: 10),           // Shoulder Rolls
        new(143, Sets: 1, Repetitions: 10),           // Alternating Arm Swings
        // Strength
        new(180, Sets: 2, Repetitions: 8),            // Chair Sit-to-Stand
        new(181, Sets: 2, Repetitions: 10),           // Wall Push-up
        new(183, Sets: 2, Repetitions: 10),           // Seated Knee Extension
        new(116, Sets: 2, Repetitions: 10),           // Bodyweight Calf Raise
        new(184, Sets: 2, Repetitions: 8),            // Standing Side Leg Raise
        new(142, Sets: 2, Repetitions: 8),            // Leg Raises Backward
        new(185, Sets: 2, Repetitions: 10),           // Toe Raises
        // Balance
        new(186, Time: TimeSpan.FromMinutes(1)),      // Heel-to-Toe Walk
        new(187, Time: TimeSpan.FromMinutes(1)),      // Single-Leg Stand
        // Cool-down
        new(188, Time: TimeSpan.FromMinutes(1)),      // Seated Hamstring Stretch
        new(189, Time: TimeSpan.FromMinutes(1)),      // Standing Calf Stretch at Wall
    ];
}
