using Android.Content;
using Android.Content.Res;
using Android.Media;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Audio.Output;

/// <summary>
/// Loads recordings from <see cref="AndroidVoicePackSource"/> and unpacks them as <see cref="DecodedSound"/> in the background; playing hands the samples
/// to the one <see cref="ContinuousAudioStream"/> that all clips share.
/// </summary>
internal sealed class AudioTrackClipOutput(Context context, AudioAttributes attributes)
{
    private readonly ContinuousAudioStream _stream = new(context, attributes);
    private readonly object _effectsGate = new();
    private readonly Dictionary<AudioEffectCue, Task<DecodedSound>> _bundledEffects = [];

    /// <summary>Gets the recording of <paramref name="key"/> in asset folder <paramref name="assetFolder"/> ready, without making a sound.</summary>
    public Clip Load(string assetFolder, AudioFragmentKey key)
    {
        var source = AndroidVoicePackSource.Open(context, assetFolder, key);
        return Load(source);
    }

    /// <summary>Gets a bundled app effect ready without making a sound, reusing its decoded samples between plays.</summary>
    public Clip LoadBundledEffect(AudioEffectCue cue)
    {
        Task<DecodedSound> sound;
        lock (_effectsGate)
        {
            if (!_bundledEffects.TryGetValue(cue, out sound!))
            {
                sound = Decode(context.Assets!.OpenFd(PureAudioEffect.FileName(cue)));
                _bundledEffects.Add(cue, sound);
            }
        }

        return new Clip(_stream, sound);
    }

    private Clip Load(AssetFileDescriptor source) => new(_stream, Decode(source));

    private static Task<DecodedSound> Decode(AssetFileDescriptor source) => Task.Run(() =>
    {
        using (source)
        {
            return DecodedSound.Decode(source);
        }
    });

    /// <summary>A loaded recording that plays at most once through its owning output's shared stream.</summary>
    internal sealed class Clip : IDisposable
    {
        private readonly ContinuousAudioStream _stream;
        private readonly Task<DecodedSound> _sound;
        private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Clip(ContinuousAudioStream stream, Task<DecodedSound> sound)
        {
            _stream = stream;
            _sound = sound;
            _ = sound.ContinueWith(
                failed => _completion.TrySetException(new InvalidOperationException("The recording could not be unpacked.", failed.Exception)),
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);
        }

        public Task Completion => _completion.Task;

        public void Play(double speed) => _ = _sound.ContinueWith(
            loaded =>
            {
                // A clip disposed while it was still loading stays silent.
                lock (_completion)
                {
                    if (!_completion.Task.IsCompleted)
                    {
                        _stream.Start(loaded.Result, speed, _completion);
                    }
                }
            },
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnRanToCompletion,
            TaskScheduler.Default);

        public void Dispose()
        {
            lock (_completion)
            {
                _stream.Stop(_completion);
            }
        }
    }
}
