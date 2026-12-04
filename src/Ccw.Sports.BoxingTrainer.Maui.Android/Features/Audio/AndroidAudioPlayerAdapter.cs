using Android.Content;
using Android.Media;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Audio;

/// <summary>
/// Android implementation of <see cref="IAudioPlayerPort"/>. Each fragment is resolved from the named voice pack (<see cref="AndroidVoicePackSource"/>),
/// played with a MediaPlayer tagged as navigation-guidance speech so it is routed to speaker, wired or Bluetooth output like a coach's voice, and
/// preceded by a transient may-duck audio focus request (<see cref="AndroidAudioFocus"/>) so external music is lowered while the coach speaks.
/// Calls are sequential, as the scheduler guarantees; each fragment gets a fresh player, which for an announced fragment (<see cref="Prepare"/>) is already
/// got ready while the one before it plays. At most one such player waits; it is released when another fragment is asked for or playing is cancelled. Interruptions surface as <see cref="AudioInterruptedException"/>.
/// Works without an <see cref="IAudioSessionPort"/> session, but the process may then be frozen when the app is in the background.
/// </summary>
public sealed class AndroidAudioPlayerAdapter : IAudioPlayerPort
{
    private readonly AudioAttributes _attributes;
    private readonly AndroidAudioFocus _focus;
    private readonly object _gate = new();
    private (string AssetFolder, AudioFragmentKey Key, AndroidFragmentPlayback Playback)? _next;

    /// <summary>Creates the adapter for the application context.</summary>
    public AndroidAudioPlayerAdapter()
    {
        _attributes = new AudioAttributes.Builder()!
            .SetUsage(AudioUsageKind.AssistanceNavigationGuidance)!
            .SetContentType(AudioContentType.Speech)!
            .Build()!;
        _focus = new AndroidAudioFocus(Context, _attributes);
    }

    private static Context Context => global::Android.App.Application.Context;

    /// <inheritdoc />
    public void Prepare(AudioManifest manifest, AudioFragmentKey key)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(key);
        DiscardNext();
        try
        {
            var playback = Create(manifest, key);
            lock (_gate)
            {
                _next = (manifest.AssetFolder, key, playback);
            }
        }
        catch (Exception ex)
        {
            // Only a hint: playing the fragment reports what is wrong with it.
            global::Android.Util.Log.Warn(nameof(AndroidAudioPlayerAdapter), $"Could not prepare '{key}': {ex.Message}");
        }
    }

    /// <inheritdoc />
    public async Task PlayAsync(AudioManifest manifest, AudioFragmentKey key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(key);
        if (cancellationToken.IsCancellationRequested)
        {
            DiscardNext();
            cancellationToken.ThrowIfCancellationRequested();
        }

        using var playback = TakeNext(manifest, key) ?? Create(manifest, key);
        if (!_focus.Acquire())
        {
            throw new AudioInterruptedException("audio focus refused");
        }

        try
        {
            playback.Play(cancellationToken);
            await playback.Completion.ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is OperationCanceledException or AudioInterruptedException)
        {
            // The rest of the cue is not going to be spoken.
            DiscardNext();
            throw;
        }
        finally
        {
            _focus.ReleaseSoon();
        }
    }

    private AndroidFragmentPlayback Create(AudioManifest manifest, AudioFragmentKey key)
    {
        using var source = AndroidVoicePackSource.Open(Context, manifest.AssetFolder, key);
        return new AndroidFragmentPlayback(Context, _focus, _attributes, source);
    }

    /// <summary>The waiting player when it is for this fragment and still usable; any other one is released.</summary>
    private AndroidFragmentPlayback? TakeNext(AudioManifest manifest, AudioFragmentKey key)
    {
        lock (_gate)
        {
            if (_next is { } next && next.AssetFolder == manifest.AssetFolder && next.Key == key && next.Playback.CanPlay)
            {
                _next = null;
                return next.Playback;
            }
        }

        DiscardNext();
        return null;
    }

    private void DiscardNext()
    {
        AndroidFragmentPlayback? discarded;
        lock (_gate)
        {
            discarded = _next?.Playback;
            _next = null;
        }

        discarded?.Dispose();
    }
}
