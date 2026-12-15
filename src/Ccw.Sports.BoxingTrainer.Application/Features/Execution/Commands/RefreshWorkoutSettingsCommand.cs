namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;

/// <summary>Applies the saved coach settings (pause between commands, voice speed and how techniques are called) to the running workout. Handled by <c>WorkoutSettingsRefreshService</c>.</summary>
public sealed record RefreshWorkoutSettingsCommand;
