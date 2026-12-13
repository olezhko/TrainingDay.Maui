using TrainingDay.Maui.Models;

namespace TrainingDay.Maui.ViewModels;

public sealed class PreparedTrainingViewModel : BaseViewModel
{
    public required string Name { get; set; }

    public ImageSource TrainingImageUrl { get; set; }

    public Action CreateTraining { get; set; }

    public List<PreparedSuperSet> SuperSets { get; set; }

    /// <summary>Stable id for analytics; <see cref="Name"/> is localized. Null falls back to Name.</summary>
    public string? Key { get; init; }

    /// <summary>Shown in a dialog before the training is created; null for most templates.</summary>
    public string? SafetyNote { get; init; }

    public TrainingViewModel Training { get; set; }
}