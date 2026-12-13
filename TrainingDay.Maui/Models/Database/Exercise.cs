using SQLite;

namespace TrainingDay.Maui.Models.Database;

[Table("Exercises")]
public class ExerciseEntity : Common.Models.Exercise, IExerciseWithCodeNum
{
    [PrimaryKey, AutoIncrement, Column("_id")]
    public new int Id { get; set; }

    public bool IsFavourite { get; set; }
}