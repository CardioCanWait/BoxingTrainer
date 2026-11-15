using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Generation;

/// <summary>
/// Shared plumbing of the drill generators: the options, a <see cref="CombinationGenerator"/>, a per-drill random stream
/// forked from the seed by drill id (so drills are independent and reproducible), and checks that a drill is long enough
/// to run at least one full pass. Concrete generators produce one <see cref="DrillPlan"/> style each.
/// </summary>
public abstract class DrillGeneratorBase
{
    /// <summary>Creates the base for the given options.</summary>
    protected DrillGeneratorBase(GenerationOptions options)
    {
        Options = options ?? throw new ArgumentNullException(nameof(options));
        Combinations = new CombinationGenerator(options);
    }

    /// <summary>Generation options.</summary>
    protected GenerationOptions Options { get; }

    /// <summary>Combination generator over the same options.</summary>
    protected CombinationGenerator Combinations { get; }

    /// <summary>Random stream of one drill, independent of every other drill id.</summary>
    protected GenerationRandom RandomFor(string drillId) => Options.CreateRandom("drill:" + Guard.NotBlank(drillId, nameof(drillId)));

    /// <summary>Throws unless <paramref name="duration"/> covers <paramref name="minimum"/>.</summary>
    protected static void RequireDuration(TimeSpan duration, TimeSpan minimum, string what)
    {
        if (duration < minimum)
        {
            throw new DomainValidationException($"The drill duration {duration} is shorter than {what} ({minimum}).");
        }
    }
}
