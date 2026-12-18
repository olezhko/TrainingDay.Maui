namespace TrainingDay.Maui.Models.Serialize;

[Serializable]
public class TrainingExerciseSerialize : IExerciseWithCodeNum
{
    public int ExerciseId { get; set; }
    public int TrainingId { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public int OrderNumber { get; set; }
    public string Muscles { get; set; }
    public int SuperSetId { get; set; } = -1;
    public string WeightAndRepsString { get; set; }
    public bool IsNotFinished { get; set; }
    public int SuperSetNum { get; set; }
    public int TagsValue { get; set; }
    public int TrainingExerciseId { get; set; }
    public int CodeNum { get; set; }
    public bool IsSkipped { get; set; }

    /// <summary>
    /// 1-based numbers of the sets marked as done in an unfinished workout. Null when the file has no workout state;
    /// <see cref="IsNotFinished"/> and <see cref="IsSkipped"/> mean nothing then (older versions never filled them in).
    /// </summary>
    public List<int>? FinishedSets { get; set; }
}