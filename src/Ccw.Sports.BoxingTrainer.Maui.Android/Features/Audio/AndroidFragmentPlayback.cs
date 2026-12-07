using Android.Content;
using Android.Content.Res;
using Android.Media;
using Ccw.Sports.BoxingTrainer.Maui.Android.Features.Audio.Output;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Audio;

/// <summary>
/// One fragment on its way to being heard: it wraps a loaded <see cref="AudioTrackClipOutput.Clip"/> with everything about the phone around the sound, and reports how
/// the fragment ended through <see cref="Completion"/>: success when the recording finished, cancellation when the caller's token fired,
/// <see cref="AudioInterruptedException"/> when the system took the audio away (focus loss, headphones unplugged) and
/// <see cref="InvalidOperationException"/> when the recording cannot be played. Creating it makes no sound, so that can happen ahead of time;
/// <see cref="Play"/> starts it. After any ending the clip is disposed and is never restarted.
/// </summary>
internal sealed class AndroidFragmentPlayback : IDisposable
{
    private readonly Context _context;
    private readonly AndroidAudioFocus _focus;
    private readonly AudioTrackClipOutput.Clip _clip;
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly NoisyReceiver _noisyReceiver;
    private readonly object _gate = new();
    private CancellationTokenRegistration _cancellation;
    private bool _receiverRegistered;
    private int _finished;

    public AndroidFragmentPlayback(Context context, AndroidAudioFocus focus, AudioTrackClipOutput.Clip clip)
    {
        _context = context;
        _focus = focus;
        _clip = clip;
        _noisyReceiver = new NoisyReceiver(this);
        _ = clip.Completion.ContinueWith(ended => Finish(ended.Exception?.InnerException), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
    }

    /// <summary>Completes when the fragment ended, normally or not.</summary>
    public Task Completion => _completion.Task;

    /// <summary>False once it has ended, for instance because getting ready failed; it can then no longer be played.</summary>
    public bool CanPlay => Volatile.Read(ref _finished) == 0;

    /// <summary>Starts the fragment at <paramref name="speed"/> times its recorded speed, to be stopped by <paramref name="cancellationToken"/>; call at most once.</summary>
    public void Play(double speed, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            Finish(new OperationCanceledException(cancellationToken));
            return;
        }

        try
        {
            // Subscribing and starting share the gate with the release in Finish, so an ending on another thread either comes first (and nothing is subscribed)
            // or afterwards removes everything subscribed here.
            lock (_gate)
            {
                if (!CanPlay)
                {
                    return;
                }

                _focus.Changed += OnFocusChanged;
                _context.RegisterReceiver(_noisyReceiver, new IntentFilter(AudioManager.ActionAudioBecomingNoisy));
                _receiverRegistered = true;
                _clip.Play(speed);
            }

            // Registered outside the gate: a token cancelled meanwhile runs Finish right here. Kept under the gate, so a fragment that has already ended leaves
            // nothing registered on the token.
            var cancellation = cancellationToken.Register(() => Finish(new OperationCanceledException(cancellationToken)));
            lock (_gate)
            {
                if (CanPlay)
                {
                    _cancellation = cancellation;
                }
                else
                {
                    cancellation.Unregister();
                }
            }
        }
        catch (Exception ex)
        {
            Finish(new InvalidOperationException("The recording could not start.", ex));
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Finish(null);
    }

    private void OnFocusChanged(AudioFocusSignal signal)
    {
        if (PureAudioFocusPolicy.Decide(signal) == AudioFocusAction.Stop)
        {
            Finish(new AudioInterruptedException(PureAudioFocusPolicy.Describe(signal)));
        }
    }

    private void Finish(Exception? error)
    {
        if (Interlocked.Exchange(ref _finished, 1) != 0)
        {
            return;
        }

        lock (_gate)
        {
            _cancellation.Unregister();
            _focus.Changed -= OnFocusChanged;
            if (_receiverRegistered)
            {
                _context.UnregisterReceiver(_noisyReceiver);
                _receiverRegistered = false;
            }
        }

        _clip.Dispose();

        if (error is OperationCanceledException canceled)
        {
            _completion.TrySetCanceled(canceled.CancellationToken);
        }
        else if (error is not null)
        {
            _completion.TrySetException(error);
        }
        else
        {
            _completion.TrySetResult();
        }
    }

    /// <summary>Hears the system's "audio becoming noisy" broadcast, sent when headphones are unplugged or a Bluetooth output disconnects.</summary>
    private sealed class NoisyReceiver(AndroidFragmentPlayback owner) : BroadcastReceiver
    {
        public override void OnReceive(Context? context, Intent? intent)
        {
            if (intent?.Action == AudioManager.ActionAudioBecomingNoisy)
            {
                owner.OnFocusChanged(AudioFocusSignal.OutputDisconnected);
            }
        }
    }
}
