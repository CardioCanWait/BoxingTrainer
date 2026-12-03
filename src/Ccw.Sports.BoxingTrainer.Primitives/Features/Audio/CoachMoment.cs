namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>When the coach speaks, as far as the delivery of a line depends on it (see <see cref="PureCoachTone"/>).</summary>
public enum CoachMoment
{
    /// <summary>Anything outside a training round: the lead-in, warm-up, rests, cool-down and the closing message.</summary>
    Easy = 1,

    /// <summary>A call or announcement during a training round.</summary>
    RoundCall = 2,

    /// <summary>A time call during a training round, made at a fixed point of the round or countdown.</summary>
    RoundTimeCall = 3,
}
