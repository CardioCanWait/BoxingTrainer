using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Validation;

/// <summary>
/// Deterministic quality gate for a <see cref="WorkoutPlan"/>, independent of how the plan was produced (planner, curated file, user edit). It reports every
/// finding instead of stopping at the first, in three groups: duration caps (round, warm-up, cooldown, rest and total length against
/// <see cref="WorkoutDurationCaps"/>), timing consistency (a pass through a drill fits its time, repeat intervals cover a pass, interval rounds match their work
/// drill, no large idle gaps, finishers last, no unplayed trailing rest, warm-up and cooldown stay easy) and illegal movements (unknown ruleset or technique,
/// techniques the ruleset forbids or the skill level has not unlocked, invalid transitions, repeated drills that cannot loop). Consumed by the planning service
/// and by <see cref="WorkoutQualityScorer"/>. Pure: the same plan always yields the same report.
/// </summary>
public sealed class WorkoutValidator
{
    private static readonly TimeSpan IdleFloor = TimeSpan.FromSeconds(15);
    private const double IdleShare = 0.10;
    private const int EasyBlockCeiling = 4;

    private readonly TechniqueCatalog _catalog;
    private readonly WorkoutDurationCaps _caps;

    /// <summary>Creates a validator over the default catalogue and caps unless others are given.</summary>
    public WorkoutValidator(TechniqueCatalog? catalog = null, WorkoutDurationCaps? caps = null)
    {
        _catalog = catalog ?? TechniqueCatalog.Default;
        _caps = caps ?? WorkoutDurationCaps.Default;
    }

    /// <summary>Validates a workout.</summary>
    public WorkoutValidationReport Validate(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var issues = new List<WorkoutValidationIssue>();
        CheckCaps(plan, issues);

        var blocks = Blocks(plan);
        foreach (var (location, round, isTraining) in blocks)
        {
            CheckRound(round, location, isTraining, issues);
        }

        var last = blocks[^1].Round;
        if (last.RestAfter > TimeSpan.Zero)
        {
            issues.Add(Warn(WorkoutIssueCode.TrailingRest, blocks[^1].Location, $"A rest of {last.RestAfter} follows the last block but is never played."));
        }

        CheckMovements(plan, blocks, issues);
        return new WorkoutValidationReport(issues);
    }

    private void CheckCaps(WorkoutPlan plan, List<WorkoutValidationIssue> issues)
    {
        if (plan.Rounds.Length > _caps.MaxRounds)
        {
            issues.Add(Error(WorkoutIssueCode.TooManyRounds, "workout", $"{plan.Rounds.Length} rounds exceed the cap of {_caps.MaxRounds}."));
        }

        if (plan.WarmUp is not null && plan.WarmUp.Duration > _caps.MaxWarmUp)
        {
            issues.Add(Error(WorkoutIssueCode.WarmUpTooLong, "warm-up", $"The warm-up lasts {plan.WarmUp.Duration}, the cap is {_caps.MaxWarmUp}."));
        }

        if (plan.CoolDown is not null && plan.CoolDown.Duration > _caps.MaxCoolDown)
        {
            issues.Add(Error(WorkoutIssueCode.CoolDownTooLong, "cool-down", $"The cooldown lasts {plan.CoolDown.Duration}, the cap is {_caps.MaxCoolDown}."));
        }

        if (plan.TotalDuration > _caps.MaxWorkout)
        {
            issues.Add(Error(WorkoutIssueCode.WorkoutTooLong, "workout", $"The workout lasts {plan.TotalDuration}, the cap is {_caps.MaxWorkout}."));
        }
    }

    private void CheckRound(RoundPlan round, string location, bool isTraining, List<WorkoutValidationIssue> issues)
    {
        if (isTraining && round.Duration < _caps.MinRound)
        {
            issues.Add(Error(WorkoutIssueCode.RoundTooShort, location, $"The round lasts {round.Duration}, the minimum is {_caps.MinRound}."));
        }

        if (isTraining && round.Duration > _caps.MaxRound)
        {
            issues.Add(Error(WorkoutIssueCode.RoundTooLong, location, $"The round lasts {round.Duration}, the maximum is {_caps.MaxRound}."));
        }

        if (round.RestAfter > _caps.MaxRest)
        {
            issues.Add(Error(WorkoutIssueCode.RestTooLong, location, $"The rest after the block lasts {round.RestAfter}, the cap is {_caps.MaxRest}."));
        }

        if (!isTraining && round.RelativeDifficulty > EasyBlockCeiling)
        {
            issues.Add(Warn(WorkoutIssueCode.EasyBlockTooHard, location, $"An easy block has difficulty {round.RelativeDifficulty}, expected at most {EasyBlockCeiling}."));
        }

        var used = round.Intervals is not null ? round.Intervals.TotalDuration : round.Drills.Aggregate(TimeSpan.Zero, (sum, drill) => sum + drill.Duration);
        var idle = round.Duration - used;
        if (idle > IdleFloor && idle > round.Duration * IdleShare)
        {
            issues.Add(Warn(WorkoutIssueCode.IdleRoundTime, location, $"{idle} of the {round.Duration} round is not covered by any drill or interval."));
        }

        if (round.Intervals is not null)
        {
            var work = round.Drills[0];
            if (round.Drills.Length != 1 || work.Duration != round.Intervals.WorkDuration)
            {
                issues.Add(Error(WorkoutIssueCode.IntervalWorkMismatch, location, $"The interval work period is {round.Intervals.WorkDuration} but the work drill lasts {work.Duration} ({round.Drills.Length} drill(s))."));
            }
        }

        for (var i = 0; i < round.Drills.Length; i++)
        {
            var drill = round.Drills[i];
            var drillLocation = $"{location} / drill {drill.Id}";
            if (drill.IsFinisher && i != round.Drills.Length - 1)
            {
                issues.Add(Error(WorkoutIssueCode.FinisherNotLast, drillLocation, "A finisher drill must be the last drill of its round."));
            }

            CheckDrillTiming(drill, drillLocation, issues);
        }
    }

    private static void CheckDrillTiming(DrillPlan drill, string location, List<WorkoutValidationIssue> issues)
    {
        if (drill.ExecutionMode == DrillExecutionMode.Conditioning)
        {
            return;
        }

        var pass = drill.CommandInterval * drill.Techniques.Length;
        if (pass > drill.Duration)
        {
            issues.Add(Error(WorkoutIssueCode.PassDoesNotFitDrill, location, $"One pass of {drill.Techniques.Length} technique(s) at {drill.CommandInterval} takes {pass}, longer than the drill ({drill.Duration})."));
        }

        if (drill.RepeatInterval is { } repeat && repeat < pass)
        {
            issues.Add(Error(WorkoutIssueCode.RepeatShorterThanPass, location, $"The repeat interval {repeat} is shorter than one pass ({pass})."));
        }
    }

    private void CheckMovements(WorkoutPlan plan, IReadOnlyList<(string Location, RoundPlan Round, bool IsTraining)> blocks, List<WorkoutValidationIssue> issues)
    {
        var ruleset = SportRuleset.Find(plan.Sport, plan.RulesetId);
        if (ruleset is null)
        {
            issues.Add(Error(WorkoutIssueCode.UnknownRuleset, "workout", $"Ruleset '{plan.RulesetId}' does not exist for {plan.Sport}."));
            return;
        }

        var matrix = TransitionMatrix.Create(_catalog, ruleset, plan.SkillLevel);
        var sequences = new SequenceValidator(matrix);
        foreach (var (location, round, _) in blocks)
        {
            foreach (var drill in round.Drills)
            {
                var drillLocation = $"{location} / drill {drill.Id}";
                var ids = drill.Techniques.Select(t => t.TechniqueId).ToList();
                foreach (var call in drill.Techniques)
                {
                    if (_catalog.TryGet(call.TechniqueId, out var definition) && definition.Category != call.Category)
                    {
                        issues.Add(Error(WorkoutIssueCode.CategoryMismatch, drillLocation, $"'{call.TechniqueId}' is stored as {call.Category} but is a {definition.Category}."));
                    }
                }

                foreach (var problem in sequences.Validate(ids, _catalog).Issues)
                {
                    issues.Add(Describe(problem, ruleset, drillLocation));
                }

                var loops = drill.ExecutionMode is DrillExecutionMode.CoachPacedRepetition or DrillExecutionMode.TimedSelfPacedRepetition;
                if (loops && ids.Count >= 2 && matrix.Contains(ids[^1]) && matrix.Contains(ids[0]) && !matrix.IsValid(ids[^1], ids[0]))
                {
                    issues.Add(Error(WorkoutIssueCode.InvalidLoopTransition, drillLocation, $"The repeated drill cannot loop from '{ids[^1]}' back to '{ids[0]}'."));
                }
            }
        }
    }

    private WorkoutValidationIssue Describe(SequenceIssue problem, SportRuleset ruleset, string location)
    {
        switch (problem.Kind)
        {
            case SequenceIssueKind.UnknownTechnique:
                return Error(WorkoutIssueCode.UnknownTechnique, location, $"Technique '{problem.TechniqueId}' (position {problem.Index + 1}) is not in the catalogue.");
            case SequenceIssueKind.NotAvailable:
                var definition = _catalog.Get(problem.TechniqueId);
                return ruleset.IsLegal(definition)
                    ? Error(WorkoutIssueCode.TechniqueAboveSkillLevel, location, $"Technique '{problem.TechniqueId}' (position {problem.Index + 1}) needs {definition.MinimumSkill} skill.")
                    : Error(WorkoutIssueCode.TechniqueNotLegalForRuleset, location, $"Technique '{problem.TechniqueId}' (position {problem.Index + 1}) is not legal under {ruleset}.");
            default:
                return Error(WorkoutIssueCode.InvalidTransition, location, $"Technique '{problem.TechniqueId}' (position {problem.Index + 1}) may not follow the previous technique ({problem.Rule}).");
        }
    }

    private static List<(string Location, RoundPlan Round, bool IsTraining)> Blocks(WorkoutPlan plan)
    {
        var blocks = new List<(string, RoundPlan, bool)>();
        if (plan.WarmUp is not null)
        {
            blocks.Add(("warm-up", plan.WarmUp, false));
        }

        blocks.AddRange(plan.Rounds.Select(round => ($"round {round.Id}", round, true)));
        if (plan.CoolDown is not null)
        {
            blocks.Add(("cool-down", plan.CoolDown, false));
        }

        return blocks;
    }

    private static WorkoutValidationIssue Error(WorkoutIssueCode code, string location, string message) => new(code, WorkoutIssueSeverity.Error, location, message);

    private static WorkoutValidationIssue Warn(WorkoutIssueCode code, string location, string message) => new(code, WorkoutIssueSeverity.Warning, location, message);
}
