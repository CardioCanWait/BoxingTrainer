using Android.Content;
using Android.Media;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Audio;

/// <summary>
/// Android implementation of <see cref="IAudioPlayerPort"/>. Each fragment is resolved from the named voice pack (<see cref="AndroidVoicePackSource"/>),
/// played with a MediaPlayer tagged as navigation-guidance speech so it is routed to speaker, wired or Bluetooth output like a coach's voice, and
/// preceded by a transient may-duck audio focus request (<see cref="AndroidAudioFocus"/>) so external music is lowered while the coach speaks.
/// Calls are sequential, as the scheduler guarantees; each fragment gets a fresh player. Interruptions surface as <see cref="AudioInterruptedException"/>.
/// Works without an <see cref="IAudioSessionPort"/> session, but the process may then be frozen when the app is in the background.
/// </summary>
public sealed class AndroidAudioPlayerAdapter : IAudioPlayerPort
{
    private readonly AudioAttributes _attributes;
    private readonly AndroidAudioFocus _focus;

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
    public async Task PlayAsync(AudioManifest manifest, AudioFragmentKey key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        using var source = AndroidVoicePackSource.Open(Context, manifest.AssetFolder, key);
        if (!_focus.Acquire())
        {
            throw new AudioInterruptedException("audio focus refused");
        }

        try
        {
            using var playback = new AndroidFragmentPlayback(Context, _focus, _attributes, source, cancellationToken);
            await playback.Completion.ConfigureAwait(false);
        }
        finally
        {
            _focus.ReleaseSoon();
        }
    }
}
