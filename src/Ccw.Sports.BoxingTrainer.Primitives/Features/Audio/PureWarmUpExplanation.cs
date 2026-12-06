using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>
/// The recording keys of the talk the coach gives during the warm-up about how the workout works: the parts in the order they are told, and the "almost there"
/// call that ends an exercise during which a part was told. Like <see cref="PureCoachLines"/>, a part is one key and its wordings are takes of that key in the
/// voice pack. The explanation is the same for every fighter stance. Pure and deterministic.
/// </summary>
public static class PureWarmUpExplanation
{
    private static readonly string[] PartsInOrder =
    [
        "explain-calls", "explain-where", "explain-moving", "explain-head", "explain-numbers", "explain-sides",
        "explain-left-handed", "explain-focus", "explain-technique", "explain-pace",
    ];

    /// <summary>The call that replaces the "seconds left" lines on an exercise that carries a part.</summary>
    public static AudioFragmentKey AlmostThere { get; } = Transition("almost-there");

    /// <summary>The complete explanation in speaking order; all fighters hear the same stance-setting guidance.</summary>
    public static IReadOnlyList<AudioFragmentKey> Parts() => [.. PartsInOrder.Select(Transition)];

    /// <summary>Compatibility overload; stance no longer changes the explanation.</summary>
    public static IReadOnlyList<AudioFragmentKey> Parts(FighterStance stance) => Parts();

    /// <summary>Every key a voice pack needs for the explanation.</summary>
    public static IReadOnlyList<AudioFragmentKey> AllKeys() => [.. Parts(), AlmostThere];

    private static AudioFragmentKey Transition(string name) => new(AudioFragmentCategory.Transition, name);
}
