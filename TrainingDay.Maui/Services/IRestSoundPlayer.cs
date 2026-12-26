namespace TrainingDay.Maui.Services;

/// <summary>Plays the short beep that counts down the last seconds of a rest.</summary>
public interface IRestSoundPlayer
{
    /// <summary>Never throws: a missing sound must not disturb the workout.</summary>
    void PlayBeep();
}
