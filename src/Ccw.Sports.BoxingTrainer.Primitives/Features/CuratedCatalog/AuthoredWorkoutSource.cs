using System.Text.Json.Serialization;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;

/// <summary>A workout built from its compact authored source by <see cref="PureAuthoredWorkoutSource"/>, with the version it is published under.</summary>
public sealed record AuthoredWorkout(WorkoutPlan Plan, int Version);

/// <summary>Compact hand-written form of one workout, read by <see cref="PureAuthoredWorkoutSource"/>. Sport, objective, level and mode use the wire names of the workout JSON.</summary>
internal sealed class AuthoredWorkoutDto
{
    public required string Id { get; init; }
    public required int Version { get; init; }
    public required string Sport { get; init; }
    public required string Ruleset { get; init; }
    public required string Objective { get; init; }
    public required string SkillLevel { get; init; }
    public required string TrainingMode { get; init; }
    public required int Intensity { get; init; }
    public string? TemplateId { get; init; }
    public AuthoredBlockDto? WarmUp { get; init; }
    public required IReadOnlyList<AuthoredRoundDto> Rounds { get; init; }
    public AuthoredBlockDto? CoolDown { get; init; }
}

/// <summary>A warm-up or cool-down of an <see cref="AuthoredWorkoutDto"/>: thirty second exercises in order.</summary>
internal sealed class AuthoredBlockDto
{
    public required IReadOnlyList<string> Moves { get; init; }
    public int RestSeconds { get; init; }
}

/// <summary>One round of an <see cref="AuthoredWorkoutDto"/>: its calls in order and an optional thirty second finisher.</summary>
internal sealed class AuthoredRoundDto
{
    public required int DurationSeconds { get; init; }
    public int RestSeconds { get; init; }
    public required int Difficulty { get; init; }
    public required IReadOnlyList<AuthoredCallDto> Calls { get; init; }
    public IReadOnlyList<string>? Finisher { get; init; }
}

/// <summary>Either a combination called <see cref="Repeat"/> times in a row (<see cref="Moves"/>) or one timed exercise (<see cref="Exercise"/> with <see cref="Seconds"/>).</summary>
internal sealed class AuthoredCallDto
{
    public IReadOnlyList<string>? Moves { get; init; }
    public int? Repeat { get; init; }
    public string? Exercise { get; init; }
    public int? Seconds { get; init; }
}

/// <summary>Source-generated metadata of the authored source format; an unknown property is an error, so a misspelling never passes silently.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
[JsonSerializable(typeof(AuthoredWorkoutDto))]
internal sealed partial class AuthoredWorkoutJsonContext : JsonSerializerContext
{
}
