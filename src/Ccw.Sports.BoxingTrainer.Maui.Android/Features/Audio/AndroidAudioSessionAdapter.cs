using Android.Content;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Audio;

/// <summary>
/// Android implementation of <see cref="IAudioSessionPort"/>: a session is the <see cref="AudioPlaybackService"/> foreground service.
/// Starting a foreground service is only allowed
/// while the app is visible, so the workout engine must begin the session when the user starts a workout and not later from the background; the system
/// refusal is reported as <see cref="InvalidOperationException"/>. Android's <see cref="global::Android.Media.AudioManager.IsMusicActive"/> is a best-effort
/// system-wide signal and cannot reliably distinguish this app's playback from other audio sources.
/// </summary>
public sealed class AndroidAudioSessionAdapter : IAudioSessionPort
{
    /// <inheritdoc />
    public bool IsExternalAudioPlaying => global::Android.App.Application.Context.GetSystemService(global::Android.Content.Context.AudioService) is global::Android.Media.AudioManager manager && manager.IsMusicActive;

    /// <inheritdoc />
    public Task BeginAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var generation = AudioPlaybackService.PrepareForSession();
        var context = global::Android.App.Application.Context;
        var intent = new Intent(context, typeof(AudioPlaybackService));
        intent.PutExtra(AudioPlaybackService.SessionGenerationExtra, generation);
        try
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(26))
            {
                context.StartForegroundService(intent);
            }
            else
            {
                context.StartService(intent);
            }
        }
        catch (Java.Lang.RuntimeException ex)
        {
            throw new InvalidOperationException("The system did not allow the workout audio service to start.", ex);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task EndAsync(CancellationToken cancellationToken)
    {
        var context = global::Android.App.Application.Context;
        context.StopService(new Intent(context, typeof(AudioPlaybackService)));
        return Task.CompletedTask;
    }
}
