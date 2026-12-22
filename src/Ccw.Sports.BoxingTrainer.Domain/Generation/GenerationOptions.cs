using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Generation;

/// <summary>
/// Everything the drill generators need besides a seed-derived random stream: the <see cref="TransitionMatrix"/>
/// (ruleset and skill level), the user's <see cref="EmphasisProfile"/>, the objective that shapes patterns and pacing,
/// the intensity (1-10), the training mode and whether conditioning exercises are permitted. Immutable and validated;
/// the same options and seed always produce the same output. <see cref="Seed"/> is stored in
/// <see cref="WorkoutPlan.RandomSeed"/> by the planner.
/// </summary>
public sealed record GenerationOptions
{
    /// <summary>The most punches the longest called combination can be shortened by.</summary>
    public const int MinComboLengthStep = -1;

    /// <summary>The most punches the longest called combination can be lengthened by.</summary>
    public const int MaxComboLengthStep = 1;

    /// <summary>Creates validated options.</summary>
    public GenerationOptions(
        TransitionMatrix matrix,
        WorkoutObjective objective,
        int intensity,
        int seed,
        EmphasisProfile? emphasis = null,
        TrainingMode trainingMode = TrainingMode.HeavyBag,
        bool allowConditioning = true,
        int comboLengthStep = 0,
        bool lateRound = true)
    {
        LateRound = lateRound;
        Matrix = matrix ?? throw new DomainValidationException("matrix must not be null.");
        Objective = Guard.Defined(objective, nameof(objective));
        Intensity = Guard.InRange(intensity, 1, 10, nameof(intensity));
        Seed = seed;
        Emphasis = emphasis ?? EmphasisProfile.Default;
        TrainingMode = Guard.Defined(trainingMode, nameof(trainingMode));
        AllowConditioning = allowConditioning;
        ComboLengthStep = Guard.InRange(comboLengthStep, MinComboLengthStep, MaxComboLengthStep, nameof(comboLengthStep));

        foreach (var id in Emphasis.MandatoryIds)
        {
            if (!matrix.Contains(id))
            {
                throw new DomainValidationException($"Mandatory technique '{id}' is not available under {matrix.Ruleset} at {matrix.Level}.");
            }
        }
    }

    /// <summary>Ruleset and skill gated transition table.</summary>
    public TransitionMatrix Matrix { get; }

    /// <summary>Objective shaping pattern choice and pacing.</summary>
    public WorkoutObjective Objective { get; }

    /// <summary>Overall intensity, 1 (easy) to 10 (hardest).</summary>
    public int Intensity { get; }

    /// <summary>Seed of the generation run.</summary>
    public int Seed { get; }

    /// <summary>Per-technique emphasis.</summary>
    public EmphasisProfile Emphasis { get; }

    /// <summary>Training environment.</summary>
    public TrainingMode TrainingMode { get; }

    /// <summary>Whether conditioning exercises may be prescribed.</summary>
    public bool AllowConditioning { get; }

    /// <summary>Moves added to (or taken from) the longest combination the skill level allows; the user's own preference.</summary>
    public int ComboLengthStep { get; }

    /// <summary>Whether the round being generated is late enough for the techniques kept for the end of a workout (<see cref="TechniqueDefinition.IsLateRoundsOnly"/>).</summary>
    public bool LateRound { get; }

    /// <summary>Skill level of the matrix.</summary>
    public SkillLevel Skill => Matrix.Level;

    /// <summary>A fresh random stream for this run, forked by <paramref name="label"/> so independent drills do not influence each other.</summary>
    public GenerationRandom CreateRandom(string label) => new GenerationRandom(Seed).Fork(label);

    /// <summary>Same options with a different seed (used to derive per-round seeds).</summary>
    public GenerationOptions WithSeed(int seed) => new(Matrix, Objective, Intensity, seed, Emphasis, TrainingMode, AllowConditioning, ComboLengthStep, LateRound);
}
