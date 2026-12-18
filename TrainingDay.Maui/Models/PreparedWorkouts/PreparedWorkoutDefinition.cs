using TrainingDay.Maui.Models.Questions;
using TrainingDay.Maui.Resources.Strings;

namespace TrainingDay.Maui.Models.PreparedWorkouts;

/// <summary>One entry of the <see cref="PreparedWorkoutCatalog"/>.</summary>
/// <param name="Id">Stable id, used for analytics.</param>
/// <param name="NameKey">Key of the name in <see cref="AppResources"/>.</param>
/// <param name="DescriptionKey">Key of the one-sentence description in <see cref="AppResources"/>.</param>
/// <param name="Image">File name in <c>Resources/Images/prepared</c>.</param>
/// <param name="Sets">Sets per exercise; exercises by time have one duration instead.</param>
/// <param name="Minutes">Estimated length, rests included.</param>
/// <param name="CodeNums">Library exercises in workout order.</param>
public sealed record PreparedWorkoutDefinition(
    string Id,
    string NameKey,
    string DescriptionKey,
    string Image,
    PreparedWorkoutGoal Goal,
    WorkoutLevel Level,
    int Sets,
    int Minutes,
    IReadOnlyList<PreparedWorkoutTarget> Targets,
    IReadOnlyList<int> CodeNums)
{
    /// <summary>Groups of <see cref="CodeNums"/> done as supersets.</summary>
    public IReadOnlyList<IReadOnlyList<int>> SuperSets { get; init; } = [];

    public string Name => GetText(NameKey);

    public string Description => GetText(DescriptionKey);

    public string ImageResource => $"TrainingDay.Maui.Resources.Images.prepared.{Image}";

    public PreparedWorkoutLength Length => Minutes switch
    {
        <= 20 => PreparedWorkoutLength.Short,
        <= 45 => PreparedWorkoutLength.Medium,
        _ => PreparedWorkoutLength.Long,
    };

    private static string GetText(string key) => AppResources.ResourceManager.GetString(key, AppResources.Culture) ?? key;
}
