using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Generation;

/// <summary>
/// Builds a round of called combinations: a flow from <see cref="CalledFlowGenerator"/>, each call with its move pause and time to perform from
/// <see cref="CallTiming"/> (a consecutive repeat uses the shorter memorised recall), optional standalone front-kick interruptions between combinations, and a thirty second finisher that repeats one short combination already called (three different punches when there is such a
/// call). Every weapon and defence the ruleset and level allow may appear from the first round; the first of several rounds only keeps combinations one move
/// shorter. The first round constrains every combination to open with a hand strike. Techniques marked mandatory are placed first, then the preferred ones the caller passes in, which are dropped quietly when they do not fit. Conditioning objectives add a twenty second exercise in each full minute of the flow when conditioning
/// is allowed. The planned slots fill the round using a deliberately short speech estimate, so the plan holds a few spare calls; the execution engine only starts
/// those that can still be finished. Reproducible from the options and round id.
/// </summary>
public sealed class CalledRoundGenerator
{
    private static readonly TimeSpan FinisherLength = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ShortestRoundWithFinisher = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan ExerciseLength = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan ExerciseEvery = TimeSpan.FromSeconds(60);
    private const int FrontKickInterruptionDenominator = 5;

    private readonly GenerationOptions _options;

    /// <summary>Creates a generator for the given options.</summary>
    public CalledRoundGenerator(GenerationOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>Generates a round of <paramref name="duration"/>.</summary>
    /// <param name="roundId">Round identifier; drill ids are derived from it.</param>
    /// <param name="duration">Round length.</param>
    /// <param name="restAfter">Rest following the round.</param>
    /// <param name="firstOfSeveral">Whether this is the first of several rounds, which calls shorter combinations.</param>
    /// <exception cref="DomainValidationException">No combination is possible, or the round is too short for the mandatory techniques.</exception>
    public RoundPlan Generate(string roundId, TimeSpan duration, TimeSpan restAfter, bool firstOfSeveral, IReadOnlyList<TechniqueDefinition>? preferred = null, bool firstRound = false)
    {
        Guard.NotBlank(roundId, nameof(roundId));
        Guard.Positive(duration, nameof(duration));
        var skillMaxLength = (_options.Skill switch { SkillLevel.Beginner => 4, SkillLevel.Intermediate => 5, _ => 7 }) + _options.ComboLengthStep - (firstOfSeveral ? 1 : 0);
        var focusMaxLength = WorkoutFocusCatalog.For(_options.Objective).MaximumCombinationLength;
        var maxLength = focusMaxLength is { } maximum ? Math.Min(maximum, skillMaxLength) : skillMaxLength;
        var hasFinisher = duration >= ShortestRoundWithFinisher;
        var flowTime = hasFinisher ? duration - FinisherLength : duration;
        var random = _options.CreateRandom("called:" + roundId);
        var flow = new CalledFlowGenerator(_options, firstRound);
        var frontKickInterruptions = _options.Matrix.Techniques
            .Where(technique => technique.IsFrontKick && _options.Emphasis.IsAllowed(technique.Id))
            .ToArray();

        var mandatory = _options.Emphasis.MandatoryIds
            .Select(_options.Matrix.Get)
            .ToList();
        var required = new Queue<TechniqueDefinition>(mandatory.Where(t => t.Category != TechniqueCategory.Conditioning));
        var exercises = Exercises(random, flowTime, mandatory);
        var wishes = new List<TechniqueDefinition>(preferred ?? []);

        var drills = ImmutableArray.CreateBuilder<DrillPlan>();
        var called = new List<ImmutableArray<TechniqueDefinition>>();
        ImmutableArray<TechniqueDefinition> previousCall = [];
        ImmutableArray<TechniqueDefinition>? pendingCombination = null;
        var planned = TimeSpan.Zero;
        var nextExerciseAt = ExerciseEvery - ExerciseLength;
        void PlaceExercise()
        {
            drills.Add(new DrillPlan($"{roundId}-d{drills.Count + 1}", _options.Objective, DrillExecutionMode.Conditioning,
                [exercises.Dequeue().ToCall()], ExerciseLength, ExerciseLength));
            previousCall = [];
            planned += ExerciseLength;
            nextExerciseAt += ExerciseEvery;
        }

        while (true)
        {
            if (exercises.Count > 0 && planned >= nextExerciseAt)
            {
                PlaceExercise();
                continue;
            }

            ImmutableArray<TechniqueDefinition> combination;
            if (pendingCombination is { } pending)
            {
                combination = pending;
            }
            else if (required.TryPeek(out var wanted))
            {
                var pendingRepeat = flow.PendingStageRepeat;
                combination = !pendingRepeat.IsEmpty && FitsBeforeRequiredTechniques(pendingRepeat, required, planned, flowTime, exercises.Count)
                    ? flow.Next(random, maxLength)
                    : flow.NextWith(random, maxLength, wanted);
            }
            else if (flow.HasPendingStageRepeat || wishes.Count == 0)
            {
                combination = flow.Next(random, maxLength);
            }
            else if (flow.TryNextWith(random, maxLength, wishes[0]) is { } wished)
            {
                combination = wished;
            }
            else
            {
                // No combination can be built around it, so the wish is given up.
                wishes.RemoveAt(0);
                continue;
            }

            var memorised = previousCall.SequenceEqual(combination);
            var perform = CallTiming.Perform(combination, _options.Skill, _options.Intensity, memorised);
            if (_options.Objective == WorkoutObjective.SpeedAndPower)
            {
                // Perform time is a reference timing that playback divides by the speed-up and the user's pace: this adds three real seconds at the normal pace.
                perform += TimeSpan.FromSeconds(3 * CallTiming.NominalSpeedUp);
            }

            var slot = CallTiming.PlannedSpeech(combination.Length) + CallTiming.AtNominalPace(perform);

            // The end of the flow is kept free for the exercises still waiting: a call that would eat into it gives way to the next one.
            if (exercises.Count > 0 && planned + slot > flowTime - (ExerciseLength * exercises.Count))
            {
                pendingCombination = combination;
                PlaceExercise();
                continue;
            }

            if (planned + slot > flowTime)
            {
                break;
            }

            // One call may cover several mandatory techniques.
            while (required.TryPeek(out var next) && combination.Contains(next))
            {
                required.Dequeue();
            }

            // A wish is met by any move of the same family.
            wishes.RemoveAll(wish => combination.Any(move => move.Category == wish.Category));

            drills.Add(Call($"{roundId}-d{drills.Count + 1}", combination, slot, perform, isFinisher: false));
            called.Add(combination);
            pendingCombination = null;
            previousCall = combination;
            planned += slot;

            planned += TryAddFrontKickInterruption(frontKickInterruptions, random, drills, roundId, planned,
                flowTime, exercises.Count, nextExerciseAt) ?? TimeSpan.Zero;
        }

        if (IsIncomplete(required, called))
        {
            throw new DomainValidationException($"Round '{roundId}' of {duration} is too short for its combinations.");
        }

        if (hasFinisher)
        {
            AddFinisher(drills, roundId, random, called);
        }

        return new RoundPlan(roundId, _options.Objective, duration, drills.ToImmutable(), _options.Intensity, restAfter);
    }

    private DrillPlan Call(string id, ImmutableArray<TechniqueDefinition> combination, TimeSpan duration, TimeSpan perform, bool isFinisher) =>
        Call(_options, id, combination, duration, perform, isFinisher);

    private void AddFinisher(ImmutableArray<DrillPlan>.Builder drills, string roundId, GenerationRandom random,
        List<ImmutableArray<TechniqueDefinition>> called)
    {
        var finisher = ChooseFinisher(random, called);
        drills.Add(Call($"{roundId}-finisher", finisher, FinisherLength,
            CallTiming.Perform(finisher, _options.Skill, _options.Intensity, memorised: true), isFinisher: true));
    }

    private static bool IsIncomplete(Queue<TechniqueDefinition> required, List<ImmutableArray<TechniqueDefinition>> called) =>
        required.Count > 0 || called.Count == 0;

    private TimeSpan? TryAddFrontKickInterruption(IReadOnlyList<TechniqueDefinition> candidates, GenerationRandom random,
        ImmutableArray<DrillPlan>.Builder drills, string roundId, TimeSpan planned, TimeSpan flowTime,
        int remainingExercises, TimeSpan nextExerciseAt)
    {
        if (candidates.Count == 0 || random.NextInt(FrontKickInterruptionDenominator) != 0)
        {
            return null;
        }

        var interruption = candidates[random.NextInt(candidates.Count)];
        var moves = ImmutableArray.Create(interruption);
        var perform = CallTiming.Perform(moves, _options.Skill, _options.Intensity, memorised: false);
        var slot = CallTiming.PlannedSpeech(moves.Length) + CallTiming.AtNominalPace(perform);
        var boundary = flowTime - ExerciseLength * remainingExercises;
        if (remainingExercises > 0 && nextExerciseAt < boundary)
        {
            boundary = nextExerciseAt;
        }

        if (planned + slot > boundary)
        {
            return null;
        }

        drills.Add(Call($"{roundId}-d{drills.Count + 1}", moves, slot, perform, isFinisher: false));
        return slot;
    }

    private bool FitsBeforeRequiredTechniques(ImmutableArray<TechniqueDefinition> repeat, Queue<TechniqueDefinition> required, TimeSpan planned, TimeSpan flowTime, int remainingExercises)
    {
        var repeatSlot = CallTiming.PlannedSpeech(repeat.Length)
            + CallTiming.AtNominalPace(CallTiming.Perform(repeat, _options.Skill, _options.Intensity, memorised: true));
        var mandatoryReserve = required.Aggregate(TimeSpan.Zero, (total, technique) => total + MinimumMandatorySlot(technique));
        return planned + repeatSlot + mandatoryReserve <= flowTime - (ExerciseLength * remainingExercises);
    }

    private TimeSpan MinimumMandatorySlot(TechniqueDefinition required)
    {
        var partners = _options.Matrix.Techniques.Where(technique => technique.Id != required.Id
            && _options.Emphasis.IsAllowed(technique.Id)
            && technique.Category is not (TechniqueCategory.Conditioning or TechniqueCategory.WarmUp or TechniqueCategory.CoolDown)
            && technique.StanceEffect != StanceEffect.Changes
            && (technique.IsStrike || technique.StanceEffect == StanceEffect.None));
        var shortest = TimeSpan.MaxValue;
        foreach (var partner in partners)
        {
            foreach (var combination in new[] { ImmutableArray.Create(required, partner), ImmutableArray.Create(partner, required) })
            {
                if (!_options.Matrix.IsValid(combination[0].Id, combination[1].Id)
                    || combination[^1].Category == TechniqueCategory.Defense)
                {
                    continue;
                }

                var slot = CallTiming.PlannedSpeech(combination.Length)
                    + CallTiming.AtNominalPace(CallTiming.Perform(combination, _options.Skill, _options.Intensity, memorised: false));
                shortest = slot < shortest ? slot : shortest;
            }
        }

        return shortest;
    }

    /// <summary>A drill calling one combination at the pace of the options' skill level.</summary>
    internal static DrillPlan Call(GenerationOptions options, string id, ImmutableArray<TechniqueDefinition> combination, TimeSpan duration, TimeSpan perform, bool isFinisher) =>
        new(id, options.Objective, DrillExecutionMode.CalledCombination, combination.Select(t => t.ToCall()), duration,
            CallTiming.MovePause(options.Skill), isFinisher: isFinisher, performTime: perform);

    /// <summary>The exercises of the round: the mandatory ones, and for conditioning objectives one for each full minute of the flow.</summary>
    private Queue<TechniqueDefinition> Exercises(GenerationRandom random, TimeSpan flowTime, List<TechniqueDefinition> mandatory)
    {
        var exercises = new Queue<TechniqueDefinition>(mandatory.Where(t => t.Category == TechniqueCategory.Conditioning));
        if (exercises.Count > 0 && !_options.AllowConditioning)
        {
            throw new DomainValidationException($"Mandatory exercise '{exercises.Peek().Id}' cannot be used because conditioning is not allowed.");
        }

        if (ExerciseLength * exercises.Count > flowTime)
        {
            throw new DomainValidationException($"The round is too short for its {exercises.Count} mandatory exercise(s).");
        }

        if (!_options.AllowConditioning || _options.Objective is not (WorkoutObjective.HighIntensityIntervalTraining or WorkoutObjective.AerobicConditioning))
        {
            return exercises;
        }

        var pool = _options.Matrix.Techniques.Where(t => t.Category == TechniqueCategory.Conditioning && _options.Emphasis.IsAllowed(t.Id)).ToList();
        for (var minute = exercises.Count; minute < (int)(flowTime / ExerciseEvery); minute++)
        {
            if (WeightedPicker.TryPick(random, pool, _options.Emphasis.WeightPercent, out var exercise))
            {
                exercises.Enqueue(exercise);
            }
        }

        return exercises;
    }

    private static ImmutableArray<TechniqueDefinition> ChooseFinisher(GenerationRandom random, List<ImmutableArray<TechniqueDefinition>> called)
    {
        var candidates = called.Where(c => c.Length == 3 && c.All(t => t.Category == TechniqueCategory.Punch) && c.DistinctBy(t => t.Id).Count() == 3).ToList();
        if (candidates.Count == 0)
        {
            candidates = [.. called.Where(c => c.Length <= 3 && c.DistinctBy(t => t.Id).Count() >= 2)];
        }

        return candidates.Count > 0 ? candidates[random.NextInt(candidates.Count)] : called.MinBy(c => c.Length);
    }
}
