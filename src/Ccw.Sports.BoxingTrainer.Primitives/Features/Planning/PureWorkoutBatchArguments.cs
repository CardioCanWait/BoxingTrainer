using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Planning;

/// <summary>The outcome of parsing the batch export command line.</summary>
/// <param name="Spec">The batch to export; <see langword="null"/> when help was requested or the arguments were invalid.</param>
/// <param name="OutputDirectory">Directory to write the review documents to.</param>
/// <param name="ShowHelp">Whether usage should be printed instead of exporting.</param>
/// <param name="Error">What was wrong with the arguments, when anything was.</param>
public sealed record BatchExportArguments(WorkoutBatchSpec? Spec, string? OutputDirectory, bool ShowHelp, string? Error);

/// <summary>
/// Parses the command line of the batch export tool into a <see cref="WorkoutBatchSpec"/>. Every dimension takes a comma-separated list
/// (<c>--rulesets boxing/standard,kickboxing/k-1</c>, <c>--skills beginner,advanced</c>, <c>--strategies independentFocusRounds,technicalProgression</c>,
/// <c>--objectives technique,speedAndPower</c>, <c>--rounds 4,6</c>, <c>--seeds 1,2,3</c>) and defaults to everything (rulesets, skills, strategies, focuses) or a
/// sensible single value (4 rounds, seed 1, 3-minute rounds, intensity 6). Names are case-insensitive. Pure: no I/O, so it is unit-testable.
/// </summary>
public static class PureWorkoutBatchArguments
{
    /// <summary>Usage text for the tool.</summary>
    public const string Usage =
        "Usage: workout-export authored --source <directory> --out <directory>\n"
        + "       workout-export --out <directory> [--rulesets <sport/ruleset,...>] [--skills <level,...>] [--strategies <name,...>]\n"
        + "                      [--objectives <name,...>] [--rounds <n,...>] [--seeds <n,...>] [--round-minutes <n>] [--intensity <1-10>]\n"
        + "Exports one JSON review document per workout plus index.json. Lists are comma-separated; names are case-insensitive.\n"
        + "  --rulesets   boxing/standard, kickboxing/k-1, kickboxing/full-contact, muayThai/standard (default: all)\n"
        + "  --skills     beginner, intermediate, advanced (default: all)\n"
        + "  --strategies independentFocusRounds, technicalProgression (default: both)\n"
        + "  --objectives technique, speedAndPower, aerobicConditioning, highIntensityIntervalTraining (default: all; legacy names are accepted as aliases)\n"
        + "  --rounds 4   --seeds 1   --round-minutes 3   --intensity 6";

    /// <summary>Parses <paramref name="args"/>.</summary>
    public static BatchExportArguments Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < args.Count; i++)
        {
            var name = args[i];
            if (name is "--help" or "-h" or "-?")
            {
                return new BatchExportArguments(null, null, true, null);
            }

            if (!name.StartsWith("--", StringComparison.Ordinal))
            {
                return Fail($"Unexpected argument '{name}'.");
            }

            if (i + 1 >= args.Count)
            {
                return Fail($"Option '{name}' needs a value.");
            }

            options[name] = args[++i];
        }

        var known = new HashSet<string>(["--out", "--rulesets", "--skills", "--strategies", "--objectives", "--rounds", "--seeds", "--round-minutes", "--intensity"], StringComparer.OrdinalIgnoreCase);
        var unknown = options.Keys.FirstOrDefault(key => !known.Contains(key));
        if (unknown is not null)
        {
            return Fail($"Unknown option '{unknown}'.");
        }

        if (!options.TryGetValue("--out", out var output) || string.IsNullOrWhiteSpace(output))
        {
            return Fail("The --out directory is required.");
        }

        try
        {
            var spec = new WorkoutBatchSpec(
                Rulesets(options),
                Enums<SkillLevel>(options, "--skills"),
                Enums<ProgressionStrategy>(options, "--strategies"),
                Objectives(options),
                Ints(options, "--rounds", 4),
                Ints(options, "--seeds", 1),
                TimeSpan.FromMinutes(Ints(options, "--round-minutes", 3).Single()),
                Ints(options, "--intensity", 6).Single());
            return new BatchExportArguments(spec, output, false, null);
        }
        catch (Exception ex) when (ex is DomainValidationException or FormatException or InvalidOperationException)
        {
            return Fail(ex is InvalidOperationException ? "--round-minutes and --intensity take a single value." : ex.Message);
        }
    }

    private static BatchExportArguments Fail(string error) => new(null, null, false, error);

    private static IEnumerable<SportRuleset> Rulesets(Dictionary<string, string> options)
    {
        if (!options.TryGetValue("--rulesets", out var value))
        {
            return SportRuleset.All;
        }

        return Split(value).Select(token =>
            SportRuleset.All.FirstOrDefault(r => string.Equals(r.Sport + "/" + r.Id, token, StringComparison.OrdinalIgnoreCase))
            ?? throw new FormatException($"Unknown ruleset '{token}'; use sport/ruleset such as boxing/standard."));
    }

    private static IEnumerable<T> Enums<T>(Dictionary<string, string> options, string name)
        where T : struct, Enum
    {
        if (!options.TryGetValue(name, out var value))
        {
            return Enum.GetValues<T>();
        }

        return Split(value).Select(token =>
            Enum.TryParse<T>(token, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed)
                ? parsed
                : throw new FormatException($"Unknown value '{token}' for {name}."));
    }

    private static IEnumerable<WorkoutObjective> Objectives(Dictionary<string, string> options)
    {
        if (!options.TryGetValue("--objectives", out var value))
        {
            return Enum.GetValues<WorkoutObjective>();
        }

        return Split(value).Select(token => token.ToLowerInvariant() switch
        {
            "technique" or "coordination" or "fightoriented" => WorkoutObjective.Technique,
            "speedandpower" or "speedandexplosiveness" or "power" => WorkoutObjective.SpeedAndPower,
            "aerobicconditioning" or "mixedconditioning" => WorkoutObjective.AerobicConditioning,
            "highintensityintervaltraining" or "highintensityconditioning" => WorkoutObjective.HighIntensityIntervalTraining,
            _ => throw new FormatException($"Unknown value '{token}' for --objectives."),
        });
    }

    private static IEnumerable<int> Ints(Dictionary<string, string> options, string name, int fallback)
    {
        if (!options.TryGetValue(name, out var value))
        {
            return [fallback];
        }

        return Split(value).Select(token =>
            int.TryParse(token, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : throw new FormatException($"'{token}' is not a whole number for {name}."));
    }

    private static string[] Split(string value) => value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
