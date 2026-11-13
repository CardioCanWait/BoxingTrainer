namespace Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Commands;

/// <summary>Ends the drill being run right now and starts the next one immediately (the round length is unchanged: the following drills keep their planned length and any time left at the end of the round is waited out). Ignored outside a drill.</summary>
public sealed record SkipDrillCommand;
