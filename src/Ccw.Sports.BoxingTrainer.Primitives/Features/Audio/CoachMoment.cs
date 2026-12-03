namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>The part of the training the coach speaks in, as far as the delivery of a line depends on it (see <see cref="PureCoachTone"/>).</summary>
public enum CoachMoment
{
    /// <summary>The lead-in, the warm-up, rests and the closing message.</summary>
    Easy = 1,

    /// <summary>A training round.</summary>
    Round = 2,

    /// <summary>The cool-down.</summary>
    CoolDown = 3,
}
