using Android.Content;
using Android.Media;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Boxing.BoxingTrainer.Maui.Android.Features.Audio;

/// <summary>
/// Owns the app's transient audio focus. While a fragment plays it holds <c>AUDIOFOCUS_GAIN_TRANSIENT_MAY_DUCK</c>, which makes other apps
/// (Spotify and the like) lower their volume instead of pausing. Focus is given up a short while after the last fragment so music returns to full
/// volume between cues but does not pump up and down between two cues a second apart. Focus changes the system reports are translated to
/// <see cref="AudioFocusSignal"/> and raised to the active playback; the decision what to do with them is <see cref="PureAudioFocusPolicy"/>.
/// </summary>
internal sealed class AndroidAudioFocus : Java.Lang.Object, AudioManager.IOnAudioFocusChangeListener
{
    private static readonly TimeSpan Linger = TimeSpan.FromMilliseconds(1500);

    private readonly object _gate = new();
    private readonly AudioManager _audioManager;
    private readonly AudioAttributes _attributes;
    private AudioFocusRequestClass? _request;
    private Timer? _abandonTimer;
    private bool _held;

    public AndroidAudioFocus(Context context, AudioAttributes attributes)
    {
        _audioManager = (AudioManager)context.GetSystemService(Context.AudioService)!;
        _attributes = attributes;
    }

    /// <summary>Raised on the main looper when the system changes the focus the app holds.</summary>
    public event Action<AudioFocusSignal>? Changed;

    /// <summary>Requests (or keeps) focus; false when the system refused it, for example during a phone call.</summary>
    public bool Acquire()
    {
        lock (_gate)
        {
            _abandonTimer?.Dispose();
            _abandonTimer = null;
            if (_held)
            {
                return true;
            }

            _held = Request() == AudioFocusRequest.Granted;
            return _held;
        }
    }

    /// <summary>Schedules giving the focus back after the linger time unless <see cref="Acquire"/> is called again first.</summary>
    public void ReleaseSoon()
    {
        lock (_gate)
        {
            if (!_held)
            {
                return;
            }

            _abandonTimer?.Dispose();
            _abandonTimer = new Timer(_ => ReleaseNow(), null, Linger, Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>Gives the focus back immediately.</summary>
    public void ReleaseNow()
    {
        lock (_gate)
        {
            _abandonTimer?.Dispose();
            _abandonTimer = null;
            if (!_held)
            {
                return;
            }

            _held = false;
            Abandon();
        }
    }

    /// <inheritdoc />
    public void OnAudioFocusChange(AudioFocus focusChange)
    {
        AudioFocusSignal? signal = focusChange switch
        {
            AudioFocus.Gain => AudioFocusSignal.Gained,
            AudioFocus.LossTransientCanDuck => AudioFocusSignal.LostTransientMayDuck,
            AudioFocus.LossTransient => AudioFocusSignal.LostTransient,
            AudioFocus.Loss => AudioFocusSignal.Lost,
            _ => null,
        };

        if (signal is null)
        {
            return;
        }

        if (signal is AudioFocusSignal.Lost or AudioFocusSignal.LostTransient)
        {
            // The system no longer counts us as the focus owner, so the next fragment must ask again instead of trusting a stale flag.
            lock (_gate)
            {
                _abandonTimer?.Dispose();
                _abandonTimer = null;
                _held = false;
            }
        }

        Changed?.Invoke(signal.Value);
    }

    private AudioFocusRequest Request()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            _request ??= new AudioFocusRequestClass.Builder(AudioFocus.GainTransientMayDuck)
                .SetAudioAttributes(_attributes)!
                .SetAcceptsDelayedFocusGain(false)!
                .SetWillPauseWhenDucked(false)!
                .SetOnAudioFocusChangeListener(this)!
                .Build()!;
            return _audioManager.RequestAudioFocus(_request);
        }

        return RequestLegacy();
    }

    private void Abandon()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            if (_request is not null)
            {
                _audioManager.AbandonAudioFocusRequest(_request);
            }

            return;
        }

        AbandonLegacy();
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Interoperability", "CA1422:Validate platform compatibility", Justification = "Only reached below API 26, where the AudioFocusRequest API does not exist.")]
#pragma warning disable CS0618 // Deprecated in API 26; the only way to request focus on API 23-25 (minimum supported is 23).
    private AudioFocusRequest RequestLegacy() => _audioManager.RequestAudioFocus(this, global::Android.Media.Stream.Music, AudioFocus.GainTransientMayDuck);

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Interoperability", "CA1422:Validate platform compatibility", Justification = "Only reached below API 26, where the AudioFocusRequest API does not exist.")]
    private void AbandonLegacy() => _audioManager.AbandonAudioFocus(this);
#pragma warning restore CS0618
}
