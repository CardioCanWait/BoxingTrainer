using Android.Content;
using Android.Content.Res;
using Android.Media;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Audio;

/// <summary>
/// Plays one fragment with a <see cref="MediaPlayer"/> and reports how it ended through <see cref="Completion"/>: success when the recording
/// finished, cancellation when the caller's token fired, <see cref="AudioInterruptedException"/> when the system took the audio away (focus
/// loss, headphones unplugged) and <see cref="InvalidOperationException"/> when the recording cannot be played. Creating it only gets the player
/// ready, so that can happen ahead of time; <see cref="Play"/> starts it, at once or as soon as it is ready. After any ending the player is
/// stopped and released and is never restarted. A partial wake lock keeps the CPU running through a locked screen for the length of the fragment.
/// </summary>
internal sealed class AndroidFragmentPlayback : IDisposable
{
    private readonly Context _context;
    private readonly AndroidAudioFocus _focus;
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly NoisyReceiver _noisyReceiver;
    private readonly object _gate = new();
    private CancellationTokenRegistration _cancellation;
    private MediaPlayer? _player;
    private bool _prepared;
    private bool _playRequested;
    private int _finished;

    public AndroidFragmentPlayback(Context context, AndroidAudioFocus focus, AudioAttributes attributes, AssetFileDescriptor source)
    {
        _context = context;
        _focus = focus;
        _noisyReceiver = new NoisyReceiver(this);

        try
        {
            lock (_gate)
            {
                var player = new MediaPlayer();
                _player = player;
                player.SetAudioAttributes(attributes);
                player.SetWakeMode(context, global::Android.OS.WakeLockFlags.Partial);
                if (source.Length < 0)
                {
                    player.SetDataSource(source.FileDescriptor);
                }
                else
                {
                    player.SetDataSource(source.FileDescriptor, source.StartOffset, source.Length);
                }
                player.Prepared += (_, _) => OnPrepared();
                player.Completion += (_, _) => Finish(null);
                player.Error += (_, args) =>
                {
                    args.Handled = true;
                    Finish(new InvalidOperationException($"Media player failed (what={args.What}, extra={args.Extra})."));
                };
                player.PrepareAsync();
            }
        }
        catch (Exception ex)
        {
            Finish(new InvalidOperationException("Media player could not start.", ex));
        }
    }

    /// <summary>Completes when the fragment ended, normally or not.</summary>
    public Task Completion => _completion.Task;

    /// <summary>False once it has ended, for instance because getting ready failed; it can then no longer be played.</summary>
    public bool CanPlay => Volatile.Read(ref _finished) == 0;

    /// <summary>Starts the fragment, to be stopped by <paramref name="cancellationToken"/>; call at most once.</summary>
    public void Play(CancellationToken cancellationToken)
    {
        _cancellation = cancellationToken.Register(() => Finish(new OperationCanceledException(cancellationToken)));
        _focus.Changed += OnFocusChanged;

        try
        {
            lock (_gate)
            {
                // A cancellation or focus loss that already finished this playback leaves nothing to start.
                if (!CanPlay)
                {
                    return;
                }

                _context.RegisterReceiver(_noisyReceiver, new IntentFilter(AudioManager.ActionAudioBecomingNoisy));
                _playRequested = true;
                if (_prepared)
                {
                    _player?.Start();
                }
            }
        }
        catch (Exception ex)
        {
            Finish(new InvalidOperationException("Media player could not start.", ex));
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Finish(null);
    }

    private void OnPrepared()
    {
        try
        {
            lock (_gate)
            {
                _prepared = true;
                if (_playRequested && CanPlay)
                {
                    _player?.Start();
                }
            }
        }
        catch (Exception ex)
        {
            Finish(new InvalidOperationException("Media player could not start.", ex));
        }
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

        _focus.Changed -= OnFocusChanged;
        _cancellation.Dispose();
        try
        {
            _context.UnregisterReceiver(_noisyReceiver);
        }
        catch (Java.Lang.IllegalArgumentException)
        {
            // Never registered because construction failed before registration.
        }

        lock (_gate)
        {
            if (_player is not null)
            {
                try
                {
                    if (_player.IsPlaying)
                    {
                        _player.Stop();
                    }
                }
                catch (Java.Lang.IllegalStateException)
                {
                    // Already stopped or never prepared; releasing below is enough.
                }

                _player.Release();
                _player.Dispose();
                _player = null;
            }
        }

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
