using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Customization.Queries;

/// <summary>Asks for a playable plan built from the customization screen's choices.</summary>
/// <param name="Options">Duration, rounds, rest, restrictions and equipment mode chosen by the user.</param>
public sealed record PlanCustomWorkoutQuery(CustomWorkoutOptions Options);
