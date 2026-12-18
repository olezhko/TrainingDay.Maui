using TrainingDay.Common.Models;
using TrainingDay.Maui.Models.Questions;

namespace TrainingDay.Maui.Models;

/// <summary>Maps exercise tags to the equipment the exercise needs.</summary>
public static class ExerciseEquipment
{
    private static readonly IReadOnlyDictionary<ExerciseTags, WorkoutEquipment> EquipmentTags = new Dictionary<ExerciseTags, WorkoutEquipment>
    {
        [ExerciseTags.BarbellExist] = WorkoutEquipment.Barbell,
        [ExerciseTags.DumbbellExist] = WorkoutEquipment.Dumbbells,
        [ExerciseTags.BenchExist] = WorkoutEquipment.Bench,
        [ExerciseTags.MachineExist] = WorkoutEquipment.Machines,
        [ExerciseTags.PullUpBarExist] = WorkoutEquipment.PullUpBar,
        [ExerciseTags.ResistanceBandExist] = WorkoutEquipment.ResistanceBand,
    };

    /// <summary>Equipment for the tags; empty for bodyweight exercises.</summary>
    public static IReadOnlyList<WorkoutEquipment> FromTags(IEnumerable<ExerciseTags> tags) =>
        tags.Where(EquipmentTags.ContainsKey).Select(tag => EquipmentTags[tag]).ToList();
}
