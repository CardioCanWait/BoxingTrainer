using Android.Content;
using Android.Media;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Maui.Android.Features.Audio.Output;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Audio;

/// <summary>
/// Android implementation of <see cref="IAudioPlayerPort"/>. Each fragment of the named voice pack or bundled app effect is loaded into the clip output
/// (<see cref="AudioTrackClipOutput"/>, which alone knows how sound is made), tagged as navigation-guidance speech so it is routed to speaker, wired or
/// Bluetooth output like a coach's voice, and preceded by a transient may-duck audio focus request (<see cref="AndroidAudioFocus"/>) so external music is
/// lowered while the coach speaks. Calls are sequential, as the scheduler guarantees; an announced fragment (<see cref="Prepare"/>) is loaded while the one
/// before it plays. At most one such fragment waits; it is released when another one is asked for or the scheduler discards it. Interruptions surface as
/// <see cref="AudioInterruptedException"/>. Works without an <see cref="IAudioSessionPort"/> session, but the process may then be frozen when the app is in
/// the background.
/// </summary>
public sealed class AndroidAudioPlayerAdapter : IAudioPlayerPort
{
    private readonly AudioTrackClipOutput _output;
    private readonly AndroidAudioFocus _focus;
    private readonly object _gate = new();
    private (string AssetFolder, AudioFragmentKey Key, AndroidFragmentPlayback Playback)? _next;

    /// <summary>Creates the adapter for the application context.</summary>
    public AndroidAudioPlayerAdapter()
    {
        var attributes = new AudioAttributes.Builder()!
            .SetUsage(AudioUsageKind.AssistanceNavigationGuidance)!
            .SetContentType(AudioContentType.Speech)!
            .Build()!;
        _focus = new AndroidAudioFocus(Context, attributes);
        // The one place that chooses the audio technology.
        _output = new AudioTrackClipOutput(Context, attributes);
    }

    private static Context Context => global::Android.App.Application.Context;

    /// <inheritdoc />
    public void Prepare(AudioManifest manifest, AudioFragmentKey key)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(key);
        DiscardPrepared();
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
    public async Task PlayAsync(AudioManifest manifest, AudioFragmentKey key, double speed, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        using var playback = TakeNext(manifest, key) ?? Create(manifest, key);
        if (!_focus.Acquire())
        {
            throw new AudioInterruptedException("audio focus refused");
        }

        try
        {
            playback.Play(speed, cancellationToken);
            await playback.Completion.ConfigureAwait(false);
        }
        finally
        {
            _focus.ReleaseSoon();
        }
    }

    /// <inheritdoc />
    public async Task PlayEffectAsync(AudioEffectCue cue, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var playback = new AndroidFragmentPlayback(Context, _focus, _output.LoadBundledEffect(cue));
        if (!_focus.Acquire())
        {
            throw new AudioInterruptedException("audio focus refused");
        }

        try
        {
            playback.Play(1, cancellationToken);
            await playback.Completion.ConfigureAwait(false);
        }
        finally
        {
            _focus.ReleaseSoon();
        }
    }

    private AndroidFragmentPlayback Create(AudioManifest manifest, AudioFragmentKey key) =>
        new(Context, _focus, _output.Load(manifest.AssetFolder, key));

    /// <summary>The waiting fragment when it is for this one and still usable; any other one is released.</summary>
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

        DiscardPrepared();
        return null;
    }

    /// <inheritdoc />
    public void DiscardPrepared()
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
