namespace Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Commands;

/// <summary>Ends the drill being run right now and starts the next one immediately (the round length is unchanged, so later drills of the round may be shortened). Ignored outside a drill.</summary>
public sealed record SkipDrillCommand;
