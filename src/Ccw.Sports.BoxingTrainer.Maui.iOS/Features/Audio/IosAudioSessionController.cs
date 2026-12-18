using AVFoundation;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Foundation;

namespace Ccw.Sports.BoxingTrainer.Maui.iOS.Features.Audio;

/// <summary>
/// Owns the app's single <see cref="AVAudioSession"/> and implements <see cref="IAudioSessionPort"/>. Without a workout session the audio session is
/// activated with <c>DuckOthers</c> only while a fragment is about to play and deactivated shortly afterwards (telling other apps to restore their volume),
/// so music is lowered while the coach speaks. During a workout session the audio session stays active with <c>MixWithOthers</c> and a silent looping
/// player (generated in memory, no sound file) keeps the app running in the background and with the screen locked under the <c>audio</c> background mode;
/// only the speech itself switches the options to <c>DuckOthers</c> and back. Session interruptions (calls, Siri, alarms) and unplugged outputs
/// are translated to <see cref="AudioFocusSignal"/> for the active fragment; after an interruption ends the silent keep-alive is restarted but no speech
/// is ever resumed. HYPOTHESIS: switching category options on an active session re-applies ducking immediately; to be confirmed on a physical iPhone.
/// </summary>
public sealed class IosAudioSessionController : IAudioSessionPort, IDisposable
{
    /// <inheritdoc />
    public bool IsExternalAudioPlaying => AVAudioSession.SharedInstance().OtherAudioPlaying;

    private static readonly TimeSpan Linger = TimeSpan.FromMilliseconds(1500);

    private readonly object _gate = new();
    private readonly AVAudioSession _session = AVAudioSession.SharedInstance();
    private readonly List<NSObject> _observers = [];
    private AVAudioPlayer? _keepAlive;
    private Timer? _releaseTimer;
    private bool _workoutActive;
    private bool _speaking;

    /// <summary>Creates the controller and starts listening for interruptions and route changes.</summary>
    public IosAudioSessionController()
    {
        _observers.Add(AVAudioSession.Notifications.ObserveInterruption((_, args) =>
        {
            if (args.InterruptionType == AVAudioSessionInterruptionType.Began)
            {
                Changed?.Invoke(AudioFocusSignal.InterruptionBegan);
            }
            else
            {
                RestoreKeepAliveAfterInterruption();
            }
        }));
        _observers.Add(AVAudioSession.Notifications.ObserveRouteChange((_, args) =>
        {
            if (args.Reason == AVAudioSessionRouteChangeReason.OldDeviceUnavailable)
            {
                Changed?.Invoke(AudioFocusSignal.OutputDisconnected);
            }
        }));
    }

    /// <summary>Raised on the main thread when the system interrupts or reroutes the audio output.</summary>
    internal event Action<AudioFocusSignal>? Changed;

    /// <inheritdoc />
    public Task BeginAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _workoutActive = true;
            Apply(AVAudioSessionCategoryOptions.MixWithOthers, active: true);
            StartKeepAlive();
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task EndAsync(CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            _workoutActive = false;
            _releaseTimer?.Dispose();
            _releaseTimer = null;
            _speaking = false;
            _keepAlive?.Stop();
            _keepAlive?.Dispose();
            _keepAlive = null;
            Deactivate();
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var observer in _observers)
        {
            observer.Dispose();
        }

        _releaseTimer?.Dispose();
        _keepAlive?.Dispose();
    }

    /// <summary>Activates the session ducking other audio; false when the system refused (for example during a call).</summary>
    internal bool AcquireSpeech()
    {
        lock (_gate)
        {
            _releaseTimer?.Dispose();
            _releaseTimer = null;
            _speaking = Apply(AVAudioSessionCategoryOptions.DuckOthers, active: true);
            if (!_speaking && !_workoutActive)
            {
                // A refused or half-applied activation must not leave the session claimed with nobody to release it.
                Deactivate();
            }

            return _speaking;
        }
    }

    /// <summary>Stops ducking after the linger time unless <see cref="AcquireSpeech"/> is called again first.</summary>
    internal void ReleaseSpeechSoon()
    {
        lock (_gate)
        {
            if (!_speaking)
            {
                return;
            }

            _releaseTimer?.Dispose();
            _releaseTimer = new Timer(_ => ReleaseSpeechNow(), null, Linger, Timeout.InfiniteTimeSpan);
        }
    }

    private void ReleaseSpeechNow()
    {
        lock (_gate)
        {
            _releaseTimer?.Dispose();
            _releaseTimer = null;
            if (!_speaking)
            {
                return;
            }

            _speaking = false;
            if (_workoutActive)
            {
                Apply(AVAudioSessionCategoryOptions.MixWithOthers, active: true);
            }
            else
            {
                Deactivate();
            }
        }
    }

    private void RestoreKeepAliveAfterInterruption()
    {
        lock (_gate)
        {
            if (!_workoutActive)
            {
                return;
            }

            Apply(_speaking ? AVAudioSessionCategoryOptions.DuckOthers : AVAudioSessionCategoryOptions.MixWithOthers, active: true);
            StartKeepAlive();
        }
    }

    private bool Apply(AVAudioSessionCategoryOptions options, bool active)
    {
        if (!_session.SetCategory(AVAudioSessionCategory.Playback, AVAudioSessionMode.Default, options, out var categoryError) || categoryError is not null)
        {
            return false;
        }

        return _session.SetActive(active, out var activeError) && activeError is null;
    }

    private void Deactivate() => _session.SetActive(false, AVAudioSessionSetActiveOptions.NotifyOthersOnDeactivation, out _);

    private void StartKeepAlive()
    {
        if (_keepAlive is { Playing: true })
        {
            return;
        }

        _keepAlive?.Dispose();
        var player = AVAudioPlayer.FromData(NSData.FromArray(SilentWav.Create()), out var error);
        if (player is null || error is not null)
        {
            return;
        }

        player.NumberOfLoops = -1;
        player.Volume = 1f;
        player.PrepareToPlay();
        player.Play();
        _keepAlive = player;
    }
}
