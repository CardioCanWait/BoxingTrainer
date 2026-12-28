using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>What the coach says to demonstrate a voice: a four-strike combination ending with a rear low kick.</summary>
public static class PureVoiceSample
{
    private static readonly IReadOnlyList<TechniqueDefinition> CombinationTechniques =
    [
        TechniqueCatalog.Default.Get("jab"),
        TechniqueCatalog.Default.Get("cross"),
        TechniqueCatalog.Default.Get("lead-hook"),
        TechniqueCatalog.Default.Get("rear-low-kick"),
    ];

    /// <summary>The named four-strike combination used for timing the sample.</summary>
    public static IReadOnlyList<TechniqueDefinition> Techniques => CombinationTechniques;

    /// <summary>The changed sample appends the same lead hook to the original combination.</summary>
    public static IReadOnlyList<AudioFragmentKey> ChangedFragments(TechniqueCueStyle style) =>
        [.. Fragments(style), style == TechniqueCueStyle.Numbers
            ? PureSpokenTechniques.NumberKeys().ElementAt(2)
            : new AudioFragmentKey(AudioFragmentCategory.Technique, "hook")];

    /// <summary>The fragments of the sample in the given style.</summary>
    public static IReadOnlyList<AudioFragmentKey> Fragments(TechniqueCueStyle style) => style == TechniqueCueStyle.Numbers
        ? [.. PureSpokenTechniques.NumberKeys().Take(3), new AudioFragmentKey(AudioFragmentCategory.Technique, "low-kick")]
        : [
            new AudioFragmentKey(AudioFragmentCategory.Technique, "jab"),
            new AudioFragmentKey(AudioFragmentCategory.Technique, "cross"),
            new AudioFragmentKey(AudioFragmentCategory.Technique, "hook"),
            new AudioFragmentKey(AudioFragmentCategory.Technique, "low-kick"),
        ];
}
