using Ccw.Sports.BoxingTrainer.Domain.Planning;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Planning.Queries;

/// <summary>Asks for one planned, validated and scored workout.</summary>
/// <param name="Request">What to plan.</param>
/// <param name="WorkoutId">Identifier for the workout; derived from the request when <see langword="null"/>.</param>
/// <param name="TemplateId">Optional source template recorded as workout provenance.</param>
public sealed record PlanWorkoutQuery(WorkoutPlanRequest Request, string? WorkoutId = null, string? TemplateId = null);
