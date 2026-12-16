using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Services;

/// <summary>
/// Brings a running workout up to date with the coach settings saved meanwhile: the workout screen opens the settings page during a workout, and when the user
/// returns this reads the pause between commands (<see cref="CommandSpacingService"/>), the voice speed (<see cref="VoiceSpeedService"/>) and how techniques
/// are called (<see cref="VoiceCueStyleService"/>) again and applies them to the run held by the <see cref="ActiveWorkoutRegistry"/> from its next command on, without
/// interrupting the command being spoken. Settings the head does not provide are left as the run has them. Register as a singleton.
/// </summary>
public sealed class WorkoutSettingsRefreshService(
    ActiveWorkoutRegistry registry,
    CommandSpacingService? commandSpacing = null,
    VoiceSpeedService? voiceSpeed = null,
    VoiceCueStyleService? voiceCueStyle = null,
    WarmUpExplanationService? warmUpExplanation = null)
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
