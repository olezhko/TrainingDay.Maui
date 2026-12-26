using AVFoundation;
using Foundation;
using TrainingDay.Maui.Services;

namespace TrainingDay.Maui.Platforms.iOS;

/// <summary>Is heard with the silent switch on too, and mixes with the user's music instead of stopping it.</summary>
internal sealed class RestSoundPlayer : IRestSoundPlayer
{
    private readonly AVAudioPlayer? player;

    public RestSoundPlayer()
    {
        try
        {
            AVAudioSession.SharedInstance().SetCategory(AVAudioSessionCategory.Playback, AVAudioSessionCategoryOptions.MixWithOthers);

            var url = NSBundle.MainBundle.GetUrlForResource("rest_beep", "wav");
            player = AVAudioPlayer.FromUrl(url, out var error);
            if (error != null)
            {
                LoggingService.TrackError(new Exception($"Rest beep failed to load: {error}"));
            }

            player?.PrepareToPlay();
        }
        catch (Exception ex)
        {
            LoggingService.TrackError(ex);
        }
    }

    public void PlayBeep()
    {
        try
        {
            player?.Play();
        }
        catch (Exception ex)
        {
            LoggingService.TrackError(ex);
        }
    }
}
