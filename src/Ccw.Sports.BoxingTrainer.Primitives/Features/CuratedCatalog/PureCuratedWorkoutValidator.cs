using System.Security.Cryptography;
using System.Text;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;

/// <summary>Why a downloaded curated workout was refused.</summary>
public enum CuratedWorkoutFailure
{
    /// <summary>The file length differs from the catalog entry.</summary>
    SizeMismatch = 1,

    /// <summary>The SHA-256 differs from the catalog entry (truncated or tampered download).</summary>
    HashMismatch = 2,

    /// <summary>The bytes are not valid UTF-8.</summary>
    NotUtf8 = 3,

    /// <summary>The content is not a readable workout plan (malformed, unsupported schema version, invalid content).</summary>
    InvalidWorkout = 4,

    /// <summary>The workout id inside the file differs from the catalog entry id.</summary>
    IdMismatch = 5,

    /// <summary>The workout calls a technique category its sport does not permit in this build.</summary>
    UnsupportedTechnique = 6,

    /// <summary>The workout is of the old repetitive style (see <see cref="PureWorkoutStyle"/>).</summary>
    OldStyle = 7,
}

/// <summary>Outcome of <see cref="PureCuratedWorkoutValidator.Validate"/>: the plan, or a failure with a diagnostic message.</summary>
public sealed class CuratedWorkoutValidation
{
    private CuratedWorkoutValidation(WorkoutPlan? plan, CuratedWorkoutFailure? failure, string? message)
    {
        Plan = plan;
        Failure = failure;
        Message = message;
    }

    /// <summary>The validated plan; null when <see cref="IsValid"/> is false.</summary>
    public WorkoutPlan? Plan { get; }

    /// <summary>The refusal reason; null when valid.</summary>
    public CuratedWorkoutFailure? Failure { get; }

    /// <summary>Diagnostic text for logs; null when valid.</summary>
    public string? Message { get; }

    /// <summary>True when the download may be cached.</summary>
    public bool IsValid => Plan is not null;

    internal static CuratedWorkoutValidation Ok(WorkoutPlan plan) => new(plan, null, null);

    internal static CuratedWorkoutValidation Fail(CuratedWorkoutFailure failure, string message) => new(null, failure, message);
}

/// <summary>
/// Decides whether the bytes downloaded for a catalog entry may enter the offline cache: integrity (size, SHA-256),
/// the domain schema (via <see cref="PureWorkoutPlanJson"/>, which also enforces the plan invariants), identity (file id equals
/// entry id), local technique capabilities (the categories the built-in <see cref="SportRuleset.All"/> permit per sport; kickboxing is the union over its rulesets) and today's workout style (a workout <see cref="PureWorkoutStyle"/> would plan again is refused, also when it is already cached). It never throws for bad input;
/// every refusal is a <see cref="CuratedWorkoutValidation"/> so the sync can skip one workout and continue.
/// </summary>
public static class PureCuratedWorkoutValidator
{
    /// <summary>Validates <paramref name="content"/> against <paramref name="entry"/>.</summary>
    public static CuratedWorkoutValidation Validate(CuratedCatalogEntry entry, ReadOnlySpan<byte> content)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (content.Length != entry.SizeBytes)
        {
            return CuratedWorkoutValidation.Fail(CuratedWorkoutFailure.SizeMismatch, $"'{entry.Id}': expected {entry.SizeBytes} bytes, got {content.Length}.");
        }

        if (!string.Equals(Convert.ToHexStringLower(SHA256.HashData(content)), entry.Sha256, StringComparison.Ordinal))
        {
            return CuratedWorkoutValidation.Fail(CuratedWorkoutFailure.HashMismatch, $"'{entry.Id}': SHA-256 does not match the catalog.");
        }

        string json;
        try
        {
            json = new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(content);
        }
        catch (DecoderFallbackException)
        {
            return CuratedWorkoutValidation.Fail(CuratedWorkoutFailure.NotUtf8, $"'{entry.Id}': the file is not valid UTF-8.");
        }

        WorkoutPlan plan;
        try
        {
            plan = PureWorkoutPlanJson.Deserialize(json);
        }
        catch (WorkoutPlanJsonException ex)
        {
            return CuratedWorkoutValidation.Fail(CuratedWorkoutFailure.InvalidWorkout, $"'{entry.Id}': {ex.Message}");
        }

        if (!string.Equals(plan.Id, entry.Id, StringComparison.Ordinal))
        {
            return CuratedWorkoutValidation.Fail(CuratedWorkoutFailure.IdMismatch, $"'{entry.Id}': the file contains workout '{plan.Id}'.");
        }

        var unsupported = AllDrills(plan).SelectMany(d => d.Techniques)
            .FirstOrDefault(t => !SportRuleset.All.Any(r => r.Sport == plan.Sport && r.AllowedCategories.Contains(t.Category)));
        if (unsupported is not null)
        {
            return CuratedWorkoutValidation.Fail(
                CuratedWorkoutFailure.UnsupportedTechnique,
                $"'{entry.Id}': technique '{unsupported.TechniqueId}' ({unsupported.Category}) is not supported for {plan.Sport}.");
        }

        return PureWorkoutStyle.NeedsUpgrade(plan)
            ? CuratedWorkoutValidation.Fail(CuratedWorkoutFailure.OldStyle, $"'{entry.Id}': the workout repeats itself the way old workouts did.")
            : CuratedWorkoutValidation.Ok(plan);
    }

    private static IEnumerable<DrillPlan> AllDrills(WorkoutPlan plan) =>
        new[] { plan.WarmUp }.Concat(plan.Rounds).Append(plan.CoolDown).Where(r => r is not null).SelectMany(r => r!.Drills);
}
