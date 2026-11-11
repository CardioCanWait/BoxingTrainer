using Ccw.Boxing.BoxingTrainer.Domain.Execution;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Commands;

/// <summary>Moves the command pace one step Slower or Faster. The command being spoken finishes; later commands are re-timed; round length is unchanged.</summary>
/// <param name="Direction">Which button was pressed.</param>
public sealed record AdjustPaceCommand(PaceDirection Direction);
