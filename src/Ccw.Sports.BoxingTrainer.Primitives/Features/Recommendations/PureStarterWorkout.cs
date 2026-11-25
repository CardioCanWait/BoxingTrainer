using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Recommendations;

/// <summary>
/// Builds the built-in starter workout for a user without history: three gentle two-minute rounds of called combinations with a minute of rest, using only
/// beginner techniques that the sport's default ruleset allows and the user has not excluded. Deterministic. Returns null when the exclusions leave no
/// combination to call, so the caller can fall back to generation.
/// </summary>
public static class PureStarterWorkout
{
    private const int RoundCount = 3;
    private const int Intensity = 3;
    private const int Seed = 1;
    private static readonly TimeSpan RoundLength = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan Rest = TimeSpan.FromMinutes(1);

    /// <summary>Creates the starter plan, or null when no combination of the remaining techniques is possible.</summary>
    public static WorkoutPlan? Create(CombatSport sport, TrainingMode trainingMode, IEnumerable<string>? excludedTechniqueIds = null)
    {
        var ruleset = SportRuleset.DefaultFor(sport);
        var matrix = TransitionMatrix.Create(TechniqueCatalog.Default, ruleset, SkillLevel.Beginner);
        var emphasis = PureExclusionEmphasis.For(excludedTechniqueIds ?? []);
        var generator = new CalledRoundGenerator(new GenerationOptions(matrix, WorkoutObjective.Technique, Intensity, Seed, emphasis, trainingMode, allowConditioning: false));
        try
        {
            var rounds = Enumerable.Range(1, RoundCount)
                .Select(number => generator.Generate($"r{number}", RoundLength, number < RoundCount ? Rest : TimeSpan.Zero, firstOfSeveral: number == 1))
                .ToList();
            return new WorkoutPlan(
                $"starter-{sport.ToString().ToLowerInvariant()}-{trainingMode.ToString().ToLowerInvariant()}",
                sport,
                ruleset.Id,
                WorkoutObjective.Technique,
                SkillLevel.Beginner,
                trainingMode,
                Intensity,
                rounds);
        }
        catch (DomainValidationException)
        {
            return null;
        }
    }
}
