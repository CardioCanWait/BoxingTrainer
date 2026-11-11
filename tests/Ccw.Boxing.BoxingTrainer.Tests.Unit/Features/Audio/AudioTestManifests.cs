using Ccw.Boxing.BoxingTrainer.Domain.Audio;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>Builds small deterministic manifests for audio tests: every fragment lasts 400 ms with 50 ms leading and 100 ms trailing silence unless stated.</summary>
internal static class AudioTestManifests
{
    public static AudioFragmentKey Technique(string name) => new(AudioFragmentCategory.Technique, name);

    public static AudioManifest With(params (AudioFragmentKey Key, int DurationMs)[] fragments) =>
        new("test-voice", "en-US", fragments.Select(f => KeyValuePair.Create(f.Key, new AudioFragmentTiming(TimeSpan.FromMilliseconds(f.DurationMs), TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(100)))));

    public static AudioManifest Basic() => With((Technique("jab"), 400), (Technique("cross"), 500), (Technique("hook"), 600));
}
