using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Audio.Output;

/// <summary>
/// The sound-making part of the Android audio player, and the only place that knows which audio technology is used. <see cref="AndroidAudioPlayerAdapter"/>
/// and <see cref="AndroidFragmentPlayback"/> (audio focus, headphones, cancellation) work against this interface, so replacing the implementation, for
/// example with one built on Media3, changes nothing else in the app. Calls to play are sequential: at most one clip is audible at a time.
/// </summary>
internal interface IAndroidClipOutput
{
    /// <summary>Gets the recording of <paramref name="key"/> in asset folder <paramref name="assetFolder"/> ready, without making a sound.</summary>
    /// <exception cref="InvalidOperationException">The recording is not installed.</exception>
    IAndroidClip Load(string assetFolder, AudioFragmentKey key);
}

/// <summary>One loaded recording of an <see cref="IAndroidClipOutput"/>; it is played at most once.</summary>
internal interface IAndroidClip : IDisposable
{
    /// <summary>
    /// Completes when the whole recording has been played or the clip was disposed, and fails with <see cref="InvalidOperationException"/> when it cannot be
    /// loaded or played, which may happen before <see cref="Play"/>.
    /// </summary>
    Task Completion { get; }

    /// <summary>Starts the recording at <paramref name="speed"/> times its recorded speed with unchanged pitch, at once or as soon as it is loaded.</summary>
    void Play(double speed);
}
