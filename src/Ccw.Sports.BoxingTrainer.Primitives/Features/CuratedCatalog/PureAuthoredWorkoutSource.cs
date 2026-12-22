using System.Text.Json;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;

/// <summary>
/// Turns the compact authored source of a workout into the <see cref="WorkoutPlan"/> the app plays. The author decides the moves, their order,
/// repetitions and round shapes; this module only fills in timing with <see cref="CallTiming"/> as the generator does and refuses what cannot be
/// played: an unknown ruleset or move, or a move the sport and ruleset prohibit. Calls of the power focus instead leave five seconds at the normal
/// pace, for strikes thrown at full power. Each workout records when it was generated, and an unchanged one keeps its time. No coaching rule is applied. Used by the workout export tool. Pure.
/// </summary>
public static class PureAuthoredWorkoutSource
{
    private const int WarmUpDifficulty = 3;
    private const int CoolDownDifficulty = 2;
    private static readonly TimeSpan BlockExercise = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan FinisherLength = TimeSpan.FromSeconds(30);
    // Perform time is a reference timing that playback divides by the nominal speed-up: this leaves five real seconds at the normal pace.
    private static readonly TimeSpan PowerPerform = TimeSpan.FromSeconds(5 * CallTiming.NominalSpeedUp);

    /// <summary>
    /// The text of the workout file. A file whose workout did not change keeps the text and time it was published with, so exporting again changes nothing.
    /// </summary>
    public static string Publish(string json, string? published, DateTimeOffset now)
    {
        if (published is not null && PureWorkoutPlanJson.Deserialize(published).GeneratedAtUtc is { } before && Text(Build(json, before)) == published)
        {
            return published;
        }

        return Text(Build(json, now));

        static string Text(AuthoredWorkout authored) => PureWorkoutPlanJson.SerializePublished(authored.Plan) + "\n";
    }

    /// <summary>Builds the workout of one source document, generated at <paramref name="generatedAtUtc"/>.</summary>
    /// <exception cref="JsonException">The text is not a source document, or names an unknown property.</exception>
    /// <exception cref="DomainValidationException">The workout cannot be played.</exception>
    /// <exception cref="WorkoutPlanJsonException">The sport, objective, level or mode has an unknown name.</exception>
    public static AuthoredWorkout Build(string json, DateTimeOffset generatedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(json);
        var source = JsonSerializer.Deserialize(json, AuthoredWorkoutJsonContext.Default.AuthoredWorkoutDto)
            ?? throw new DomainValidationException("The workout source is empty.");
        var sport = PureWorkoutPlanWireNames.ParseSport(source.Sport);
        if (SportRuleset.Find(sport, source.Ruleset) is null)
        {
            throw new DomainValidationException($"'{source.Ruleset}' is not a ruleset of {source.Sport}.");
        }

        var objective = PureWorkoutPlanWireNames.ParseObjective(source.Objective, nameof(source.Objective));
        var skill = PureWorkoutPlanWireNames.ParseSkillLevel(source.SkillLevel);
        var rounds = source.Rounds.Select((round, index) => Round($"r{index + 1}", round, objective, skill, source.Intensity)).ToArray();
        var plan = new WorkoutPlan(source.Id, sport, source.Ruleset, objective, skill, PureWorkoutPlanWireNames.ParseTrainingMode(source.TrainingMode),
            source.Intensity, rounds, Block("warmup", source.WarmUp, WarmUpDifficulty), Block("cooldown", source.CoolDown, CoolDownDifficulty),
            source.TemplateId, WorkoutPlan.AuthoredGeneratorVersion, generatedAtUtc: generatedAtUtc);

        return PureCuratedWorkoutValidator.FirstUnsupportedTechnique(plan) is { } refused
            ? throw new DomainValidationException($"'{refused.TechniqueId}' is not allowed in {source.Sport} under '{source.Ruleset}'.")
            : source.Version < 1
                ? throw new DomainValidationException($"The version must be at least 1 but was {source.Version}.")
                : new AuthoredWorkout(plan, source.Version);
    }

    private static RoundPlan? Block(string id, AuthoredBlockDto? block, int difficulty)
    {
        if (block is null)
        {
            return null;
        }

        var drills = block.Moves.Select((move, index) => Exercise($"{id}-d{index + 1}", WorkoutObjective.Technique, move, BlockExercise)).ToArray();
        return new RoundPlan(id, WorkoutObjective.Technique, BlockExercise * drills.Length, drills, difficulty, TimeSpan.FromSeconds(block.RestSeconds));
    }

    private static RoundPlan Round(string id, AuthoredRoundDto round, WorkoutObjective objective, SkillLevel skill, int intensity)
    {
        var drills = new List<DrillPlan>();
        IReadOnlyList<string> previous = [];
        foreach (var call in round.Calls)
        {
            if (call is { Moves: { Count: > 0 } moves, Exercise: null, Seconds: null } && call.Repeat is null or > 0)
            {
                for (var repeat = 0; repeat < (call.Repeat ?? 1); repeat++)
                {
                    var (techniques, perform) = Combination(moves, objective, skill, intensity, memorised: previous.SequenceEqual(moves, StringComparer.Ordinal));
                    var slot = CallTiming.PlannedSpeech(techniques.Count) + CallTiming.AtNominalPace(perform);
                    drills.Add(Called($"{id}-d{drills.Count + 1}", objective, skill, techniques, slot, perform, isFinisher: false));
                    previous = moves;
                }
            }
            else if (call is { Exercise: { } exercise, Seconds: > 0 and var seconds, Moves: null, Repeat: null })
            {
                drills.Add(Exercise($"{id}-d{drills.Count + 1}", objective, exercise, TimeSpan.FromSeconds(seconds)));
                previous = [];
            }
            else
            {
                throw new DomainValidationException($"A call of round '{id}' needs either 'moves' (with an optional positive 'repeat') or 'exercise' with 'seconds'.");
            }
        }

        if (round.Finisher is { } finisher)
        {
            // A finisher repeats one combination for its whole length, so it is timed as already known.
            var techniques = finisher.Select(TechniqueCatalog.Default.Get).ToArray();
            var perform = CallTiming.Perform(techniques, skill, intensity, memorised: true);
            drills.Add(Called($"{id}-finisher", objective, skill, techniques, FinisherLength, perform, isFinisher: true));
        }

        return new RoundPlan(id, objective, TimeSpan.FromSeconds(round.DurationSeconds), drills, round.Difficulty, TimeSpan.FromSeconds(round.RestSeconds));
    }

    private static (IReadOnlyList<TechniqueDefinition> Techniques, TimeSpan Perform) Combination(IReadOnlyList<string> moves, WorkoutObjective objective,
        SkillLevel skill, int intensity, bool memorised)
    {
        var techniques = moves.Select(TechniqueCatalog.Default.Get).ToArray();
        return (techniques, objective == WorkoutObjective.SpeedAndPower ? PowerPerform : CallTiming.Perform(techniques, skill, intensity, memorised));
    }

    private static DrillPlan Called(string id, WorkoutObjective objective, SkillLevel skill, IReadOnlyList<TechniqueDefinition> techniques,
        TimeSpan duration, TimeSpan perform, bool isFinisher) =>
        new(id, objective, DrillExecutionMode.CalledCombination, techniques.Select(t => t.ToCall()), duration, CallTiming.MovePause(skill),
            isFinisher: isFinisher, performTime: perform);

    private static DrillPlan Exercise(string id, WorkoutObjective focus, string move, TimeSpan length) =>
        new(id, focus, DrillExecutionMode.Conditioning, [TechniqueCatalog.Default.Get(move).ToCall()], length, length);
}
