namespace Ccw.Boxing.BoxingTrainer.Domain.Validation;

/// <summary>How serious a <see cref="WorkoutValidationIssue"/> is.</summary>
public enum WorkoutIssueSeverity
{
    /// <summary>The workout is questionable (for example idle time inside a round) but can still be run.</summary>
    Warning = 1,

    /// <summary>The workout breaks a hard rule (cap, timing or movement legality) and must not be offered.</summary>
    Error = 2,
}

/// <summary>The specific rule a <see cref="WorkoutValidationIssue"/> reports; the names are stable and appear in exported review files.</summary>
public enum WorkoutIssueCode
{
    /// <summary>A training round is shorter than the minimum cap.</summary>
    RoundTooShort = 1,

    /// <summary>A training round is longer than the maximum cap.</summary>
    RoundTooLong = 2,

    /// <summary>The workout has more training rounds than the cap allows.</summary>
    TooManyRounds = 3,

    /// <summary>The warm-up is longer than the cap.</summary>
    WarmUpTooLong = 4,

    /// <summary>The cooldown is longer than the cap.</summary>
    CoolDownTooLong = 5,

    /// <summary>A rest after a block is longer than the cap.</summary>
    RestTooLong = 6,

    /// <summary>The total duration including warm-up, rests and cooldown exceeds the cap.</summary>
    WorkoutTooLong = 7,

    /// <summary>One pass through a drill's techniques at its command interval is longer than the drill.</summary>
    PassDoesNotFitDrill = 20,

    /// <summary>A coach-paced repeat interval is shorter than one pass through the combination.</summary>
    RepeatShorterThanPass = 21,

    /// <summary>The drill repeated in an interval round does not match the interval work duration.</summary>
    IntervalWorkMismatch = 22,

    /// <summary>A large part of a round is not covered by any drill or interval.</summary>
    IdleRoundTime = 23,

    /// <summary>The last block of the workout is followed by a rest that is never played.</summary>
    TrailingRest = 24,

    /// <summary>A finisher drill is not the last drill of its round.</summary>
    FinisherNotLast = 25,

    /// <summary>A warm-up or cooldown is harder than an easy block should be.</summary>
    EasyBlockTooHard = 26,

    /// <summary>The workout names a ruleset that does not exist for its sport.</summary>
    UnknownRuleset = 40,

    /// <summary>A drill uses a technique id that is not in the catalogue.</summary>
    UnknownTechnique = 41,

    /// <summary>A drill uses a technique the sport's ruleset forbids.</summary>
    TechniqueNotLegalForRuleset = 42,

    /// <summary>A drill uses a technique introduced above the workout's skill level.</summary>
    TechniqueAboveSkillLevel = 43,

    /// <summary>Two consecutive techniques violate a transition rule.</summary>
    InvalidTransition = 44,

    /// <summary>A repeated drill cannot loop from its last technique back to its first.</summary>
    InvalidLoopTransition = 45,

    /// <summary>The category stored in a technique call differs from the catalogue.</summary>
    CategoryMismatch = 46,
}

/// <summary>One finding of the <see cref="WorkoutValidator"/>.</summary>
/// <param name="Code">The rule that was broken.</param>
/// <param name="Severity">Whether it blocks the workout.</param>
/// <param name="Location">Where it was found, such as <c>workout</c>, <c>round r2</c> or <c>round r2 / drill r2-d1</c>.</param>
/// <param name="Message">A human-readable explanation with the offending values.</param>
public sealed record WorkoutValidationIssue(WorkoutIssueCode Code, WorkoutIssueSeverity Severity, string Location, string Message);
