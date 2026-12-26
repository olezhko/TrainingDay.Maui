using Android.Media;
using TrainingDay.Maui.Services;
using Application = Android.App.Application;

namespace TrainingDay.Maui.Platforms.Android;

/// <summary>Uses the media volume and takes no audio focus, so the user's music keeps playing.</summary>
internal sealed class RestSoundPlayer : IRestSoundPlayer
{
    private readonly SoundPool? soundPool;
    private readonly int beepId;

    public RestSoundPlayer()
    {
        try
        {
            using var attributes = new AudioAttributes.Builder()
                .SetUsage(AudioUsageKind.Media)!
                .SetContentType(AudioContentType.Sonification)!
                .Build();
            soundPool = new SoundPool.Builder().SetMaxStreams(1)!.SetAudioAttributes(attributes)!.Build();

            using var file = Application.Context.Assets!.OpenFd("rest_beep.wav");
            beepId = soundPool!.Load(file, 1);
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
            soundPool?.Play(beepId, 1f, 1f, 1, 0, 1f);
        }
        catch (Exception ex)
        {
            LoggingService.TrackError(ex);
        }
    }
}
