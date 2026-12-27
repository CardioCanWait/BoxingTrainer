using AVFoundation;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Foundation;

namespace Ccw.Sports.BoxingTrainer.Maui.iOS.Features.Audio;

/// <summary>
/// iOS implementation of <see cref="IAudioPlayerPort"/>. Each fragment of the named voice pack (downloaded packs in the app data folder win over the
/// app bundle, both laid out by <see cref="PureVoicePackLayout"/>) is played by an <see cref="AVAudioPlayer"/> while <see cref="IosAudioSessionController"/>
/// holds the playback audio session with <c>DuckOthers</c>, so external music is lowered during speech and routed like any media to speaker, wired or
/// Bluetooth output. Calls are sequential, as the scheduler guarantees. Interruptions and unplugged outputs stop the fragment and surface as
/// <see cref="AudioInterruptedException"/>; nothing is resumed.
/// </summary>
public sealed class IosAudioPlayerAdapter(IosAudioSessionController session) : IAudioPlayerPort
{
    /// <inheritdoc />
    public async Task PlayAsync(AudioManifest manifest, AudioFragmentKey key, double speed, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        var path = Locate(manifest.AssetFolder, key);
        if (!session.AcquireSpeech())
        {
            throw new AudioInterruptedException("audio session refused");
        }

        try
        {
            using var playback = new Playback(session, path, (float)speed, cancellationToken);
            await playback.Completion.ConfigureAwait(false);
        }
        finally
        {
            session.ReleaseSpeechSoon();
        }
    }

    /// <inheritdoc />
    public async Task PlayEffectAsync(AudioEffectCue cue, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = NSBundle.MainBundle.PathForResource(Path.GetFileNameWithoutExtension(PureAudioEffect.FileName(cue)), "mp3")
            ?? throw new InvalidOperationException($"Bundled audio effect '{cue}' was not found.");
        if (!session.AcquireSpeech())
        {
            throw new AudioInterruptedException("audio session refused");
        }

        try
        {
            using var playback = new Playback(session, path, 1, cancellationToken);
            await playback.Completion.ConfigureAwait(false);
        }
        finally
        {
            session.ReleaseSpeechSoon();
        }
    }

    private static string Locate(string assetFolder, AudioFragmentKey key)
    {
        if (!PureVoicePackLayout.IsSafeAssetFolder(assetFolder))
        {
            throw new InvalidOperationException($"Voice asset folder '{assetFolder}' is not valid.");
        }

        var roots = new[] { Microsoft.Maui.Storage.FileSystem.AppDataDirectory, NSBundle.MainBundle.BundlePath };
        foreach (var root in roots)
        {
            foreach (var relative in PureVoicePackLayout.Candidates(assetFolder, key))
            {
                var path = Path.Combine(root, relative);
                if (File.Exists(path))
                {
                    return path;
                }
            }
        }

        throw new InvalidOperationException($"Voice asset folder '{assetFolder}' has no recording for '{key}'.");
    }

    /// <summary>One fragment's player; ends exactly once as success, cancellation, interruption or failure, and then never plays again.</summary>
    private sealed class Playback : IDisposable
    {
        private readonly IosAudioSessionController _session;
        private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly CancellationTokenRegistration _cancellation;
        private readonly object _gate = new();
        private AVAudioPlayer? _player;
        private int _finished;

        public Playback(IosAudioSessionController session, string path, float speed, CancellationToken cancellationToken)
        {
            _session = session;
            _cancellation = cancellationToken.Register(() => Finish(new OperationCanceledException(cancellationToken)));
            _session.Changed += OnChanged;
            try
            {
                lock (_gate)
                {
                    if (Volatile.Read(ref _finished) != 0)
                    {
                        return;
                    }

                    var player = AVAudioPlayer.FromUrl(NSUrl.FromFilename(path), out var error);
                    if (player is null || error is not null)
                    {
                        throw new InvalidOperationException($"Recording could not be opened: {error?.LocalizedDescription}");
                    }

                    _player = player;
                    player.FinishedPlaying += (_, args) => Finish(args.Status ? null : new InvalidOperationException("Playback ended unsuccessfully."));
                    player.DecoderError += (_, args) => Finish(new InvalidOperationException($"Recording could not be decoded: {args.Error?.LocalizedDescription}"));
                    // Rate changes keep the pitch and only apply when enabled before the player is prepared.
                    player.EnableRate = true;
                    player.Rate = speed;
                    if (!player.PrepareToPlay() || !player.Play())
                    {
                        throw new InvalidOperationException("Playback could not start.");
                    }
                }
            }
            catch (Exception ex)
            {
                Finish(ex as InvalidOperationException ?? new InvalidOperationException("Playback could not start.", ex));
            }
        }

        public Task Completion => _completion.Task;

        public void Dispose() => Finish(null);

        private void OnChanged(AudioFocusSignal signal)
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

            _session.Changed -= OnChanged;
            _cancellation.Dispose();
            lock (_gate)
            {
                if (_player is not null)
                {
                    _player.Stop();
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
    }
}
