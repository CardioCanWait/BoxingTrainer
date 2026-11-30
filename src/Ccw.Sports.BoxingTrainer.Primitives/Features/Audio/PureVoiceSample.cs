using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>What the coach says to demonstrate a voice: the first two punches, by name or by number.</summary>
public static class PureVoiceSample
{
    /// <summary>The fragments of the sample in the given style.</summary>
    public static IReadOnlyList<AudioFragmentKey> Fragments(TechniqueCueStyle style) => style == TechniqueCueStyle.Numbers
        ? [.. PureSpokenTechniques.NumberKeys().Take(2)]
        : [new AudioFragmentKey(AudioFragmentCategory.Technique, "jab"), new AudioFragmentKey(AudioFragmentCategory.Technique, "cross")];
}
