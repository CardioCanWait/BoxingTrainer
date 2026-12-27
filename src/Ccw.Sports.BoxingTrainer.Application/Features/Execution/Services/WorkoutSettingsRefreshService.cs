using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Services;

/// <summary>
/// Refreshes a live workout from saved coach settings when the user returns from training settings. Reads command spacing (<see cref="CommandSpacingService"/>),
/// voice speed (<see cref="VoiceSpeedService"/>), the performance-time multiplier (<see cref="PerformanceTimeService"/>), cue style (<see cref="VoiceCueStyleService"/>) and warm-up explanation preference
/// (<see cref="WarmUpExplanationService"/>), then updates the run in <see cref="ActiveWorkoutRegistry"/>. Changing the explanation preference cancels an in-flight
/// explanation when disabled. Missing settings services leave their corresponding run values unchanged. Register as a singleton.
/// </summary>
public sealed class WorkoutSettingsRefreshService(
    ActiveWorkoutRegistry registry,
    CommandSpacingService? commandSpacing = null,
    VoiceSpeedService? voiceSpeed = null,
    VoiceCueStyleService? voiceCueStyle = null,
    WarmUpExplanationService? warmUpExplanation = null,
    PerformanceTimeService? performanceTime = null)
{
    /// <summary>Applies the saved settings to the workout that is not over; returns false when there is none.</summary>
    public bool Handle(RefreshWorkoutSettingsCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (registry.Current is not { IsOver: false } run)
        {
            return false;
        }

        var spacing = commandSpacing is null ? run.CommandSpacing : TimeSpan.FromMilliseconds(commandSpacing.Handle(new GetCommandSpacingQuery()));
        var speed = voiceSpeed?.Handle(new GetVoiceSpeedQuery()) ?? run.VoiceSpeedPercent;
        run.SetVoiceSettings(spacing, speed);
        if (performanceTime is not null)
        {
            run.SetPerformanceTimeMultiplier(performanceTime.Handle(new GetPerformanceTimeMultiplierQuery()));
        }

        if (warmUpExplanation is not null)
        {
            run.SetWarmUpExplanation(warmUpExplanation.Handle(new GetWarmUpExplanationQuery()));
        }
        if (voiceCueStyle is not null)
        {
            run.SetCueStyle(voiceCueStyle.Handle(new GetVoiceCueStyleQuery()));
        }

        return true;
    }
}
