using System.Collections.Immutable;

namespace Ccw.Sports.BoxingTrainer.Domain.Workouts;

/// <summary>
/// Aggregate root of the unified workout schema: sport and ruleset, objective, level, training mode, intensity, an
/// optional warm-up, one or more rounds and an optional cooldown, plus provenance metadata (template, generator and
/// rule-set versions, random seed) so a generated workout can be reproduced and reviewed. The plan is independent of
/// audio playback and UI; executors read it, and the JSON contract in Primitives serializes it. Immutable, validated,
/// compared structurally.
/// </summary>
public sealed record WorkoutPlan : IEquatable<WorkoutPlan>
{
    /// <summary>
    /// <see cref="GeneratorVersion"/> of a hand-authored workout. Such a plan is accepted and played as written: the coaching rules of
    /// generated workouts do not apply to it.
    /// </summary>
    public const string AuthoredGeneratorVersion = "authored-1";

    /// <summary>Creates a validated workout.</summary>
    /// <param name="id">Workout identifier.</param>
    /// <param name="sport">Combat sport.</param>
    /// <param name="rulesetId">Ruleset key within the sport (e.g. "k-1"); the engine does not assume rulesets share techniques.</param>
    /// <param name="objective">Overall training objective.</param>
    /// <param name="skillLevel">Intended level.</param>
    /// <param name="trainingMode">Heavy bag or shadowboxing.</param>
    /// <param name="intensity">Overall intensity, 1 to 10.</param>
    /// <param name="rounds">Non-empty main rounds in order.</param>
    /// <param name="warmUp">Optional warm-up block.</param>
    /// <param name="coolDown">Optional cooldown block.</param>
    /// <param name="templateId">Template the workout was generated from, if any.</param>
    /// <param name="generatorVersion">Generator version, if generated.</param>
    /// <param name="ruleSetVersion">Rule-set version, if generated.</param>
    /// <param name="randomSeed">Random seed that reproduces the generation, if any.</param>
    public WorkoutPlan(
        string id,
        CombatSport sport,
        string rulesetId,
        WorkoutObjective objective,
        SkillLevel skillLevel,
        TrainingMode trainingMode,
        int intensity,
        IEnumerable<RoundPlan> rounds,
        RoundPlan? warmUp = null,
        RoundPlan? coolDown = null,
        string? templateId = null,
        string? generatorVersion = null,
        string? ruleSetVersion = null,
        int? randomSeed = null,
        DateTimeOffset? generatedAtUtc = null)
    {
        Id = Guard.NotBlank(id, nameof(id));
        Sport = Guard.Defined(sport, nameof(sport));
        RulesetId = Guard.NotBlank(rulesetId, nameof(rulesetId));
        Objective = Guard.Defined(objective, nameof(objective));
        SkillLevel = Guard.Defined(skillLevel, nameof(skillLevel));
        TrainingMode = Guard.Defined(trainingMode, nameof(trainingMode));
        Intensity = Guard.InRange(intensity, RoundPlan.MinDifficulty, RoundPlan.MaxDifficulty, nameof(intensity));
        Rounds = ImmutableLists.Snapshot(rounds, nameof(rounds), requireNonEmpty: true);
        WarmUp = warmUp;
        CoolDown = coolDown;
        TemplateId = OptionalNotBlank(templateId, nameof(templateId));
        GeneratorVersion = OptionalNotBlank(generatorVersion, nameof(generatorVersion));
        RuleSetVersion = OptionalNotBlank(ruleSetVersion, nameof(ruleSetVersion));
        RandomSeed = randomSeed;
        GeneratedAtUtc = generatedAtUtc?.ToUniversalTime();

        var ids = Sequence().Select(round => round.Id).ToList();
        var duplicate = ids.GroupBy(x => x, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new DomainValidationException($"Round id '{duplicate.Key}' is used more than once in workout '{Id}'.");
        }

        var duplicateDrill = Sequence().SelectMany(round => round.Drills).Select(drill => drill.Id)
            .GroupBy(x => x, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (duplicateDrill is not null)
        {
            throw new DomainValidationException($"Drill id '{duplicateDrill.Key}' is used more than once in workout '{Id}'.");
        }
    }

    /// <summary>Workout identifier.</summary>
    public string Id { get; }

    /// <summary>Combat sport.</summary>
    public CombatSport Sport { get; }

    /// <summary>Ruleset key within the sport.</summary>
    public string RulesetId { get; }

    /// <summary>Overall objective.</summary>
    public WorkoutObjective Objective { get; }

    /// <summary>Intended skill level.</summary>
    public SkillLevel SkillLevel { get; }

    /// <summary>Training environment.</summary>
    public TrainingMode TrainingMode { get; }

    /// <summary>Overall intensity from 1 to 10.</summary>
    public int Intensity { get; }

    /// <summary>Main rounds (never empty).</summary>
    public ImmutableArray<RoundPlan> Rounds { get; }

    /// <summary>Optional warm-up.</summary>
    public RoundPlan? WarmUp { get; }

    /// <summary>Optional cooldown.</summary>
    public RoundPlan? CoolDown { get; }

    /// <summary>Source template id, if any.</summary>
    public string? TemplateId { get; }

    /// <summary>Generator version, if generated.</summary>
    public string? GeneratorVersion { get; }

    /// <summary>Whether the workout was authored by hand (see <see cref="AuthoredGeneratorVersion"/>).</summary>
    public bool IsAuthored => string.Equals(GeneratorVersion, AuthoredGeneratorVersion, StringComparison.Ordinal);

    /// <summary>Rule-set version, if generated.</summary>
    public string? RuleSetVersion { get; }

    /// <summary>Generation seed, if any.</summary>
    public int? RandomSeed { get; }

    /// <summary>UTC instant when the source workout template was generated, if the source records provenance.</summary>
    public DateTimeOffset? GeneratedAtUtc { get; }

    /// <summary>
    /// Displayed duration: warm-up, rounds and cooldown in order, each followed by its <see cref="RoundPlan.RestAfter"/>
    /// except the last block (no trailing rest).
    /// </summary>
    public TimeSpan TotalDuration
    {
        get
        {
            var blocks = Sequence().ToList();
            var total = TimeSpan.Zero;
            for (var i = 0; i < blocks.Count; i++)
            {
                total += blocks[i].Duration;
                if (i < blocks.Count - 1)
                {
                    total += blocks[i].RestAfter;
                }
            }

            return total;
        }
    }

    /// <inheritdoc />
    public bool Equals(WorkoutPlan? other) =>
        other is not null
        && Id == other.Id && Sport == other.Sport && RulesetId == other.RulesetId
        && Objective == other.Objective && SkillLevel == other.SkillLevel && TrainingMode == other.TrainingMode
        && Intensity == other.Intensity && Equals(WarmUp, other.WarmUp) && Equals(CoolDown, other.CoolDown)
        && TemplateId == other.TemplateId && GeneratorVersion == other.GeneratorVersion
        && RuleSetVersion == other.RuleSetVersion && RandomSeed == other.RandomSeed && GeneratedAtUtc == other.GeneratedAtUtc
        && ImmutableLists.SequenceEqual(Rounds, other.Rounds);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Id);
        hash.Add(Sport);
        hash.Add(RulesetId);
        hash.Add(Objective);
        hash.Add(SkillLevel);
        hash.Add(TrainingMode);
        hash.Add(Intensity);
        hash.Add(WarmUp);
        hash.Add(CoolDown);
        hash.Add(TemplateId);
        hash.Add(GeneratorVersion);
        hash.Add(RuleSetVersion);
        hash.Add(RandomSeed);
        hash.Add(GeneratedAtUtc);
        hash.Add(ImmutableLists.Hash(Rounds));
        return hash.ToHashCode();
    }

    private IEnumerable<RoundPlan> Sequence()
    {
        if (WarmUp is not null)
        {
            yield return WarmUp;
        }

        foreach (var round in Rounds)
        {
            yield return round;
        }

        if (CoolDown is not null)
        {
            yield return CoolDown;
        }
    }

    private static string? OptionalNotBlank(string? value, string name) =>
        value is null ? null : Guard.NotBlank(value, name);
}
