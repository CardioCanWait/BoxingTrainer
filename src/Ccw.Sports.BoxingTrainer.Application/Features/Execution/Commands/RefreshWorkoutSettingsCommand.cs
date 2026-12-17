namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;

/// <summary>Applies saved coach settings (command spacing, voice speed, cue style and warm-up explanation preference) to a live workout. Handled by <c>WorkoutSettingsRefreshService</c>.</summary>
public sealed record RefreshWorkoutSettingsCommand;
