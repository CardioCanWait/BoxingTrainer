using Android.Content;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Audio;

/// <summary>
/// Android implementation of <see cref="IAudioSessionPort"/> and <see cref="IAppTaskRemovalPort"/>: a session is the
/// <see cref="AudioPlaybackService"/> foreground service, which also reports explicit task removal. Starting a foreground service is only allowed
/// while the app is visible, so the workout engine must begin the session when the user starts a workout and not later from the background; the system
/// refusal is reported as <see cref="InvalidOperationException"/>.
/// </summary>
public sealed class AndroidAudioSessionAdapter : IAudioSessionPort, IAppTaskRemovalPort
{
    /// <inheritdoc />
    public event EventHandler? TaskRemoved
    {
        add => AudioPlaybackService.TaskRemoved += value;
        remove => AudioPlaybackService.TaskRemoved -= value;
    }

    /// <inheritdoc />
    public Task BeginAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var context = global::Android.App.Application.Context;
        var intent = new Intent(context, typeof(AudioPlaybackService));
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
