using Ccw.Foundation.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;

/// <summary>Loads and saves the voice speed in app settings; a workout reads it when it starts and again, through <c>WorkoutSettingsRefreshService</c>, after settings were changed during the workout.</summary>
public sealed class VoiceSpeedService(ISettings settings)
{
    /// <summary>Returns the saved speed in percent, or <see cref="PureVoiceSpeed.DefaultPercent"/> when the preference has not been set.</summary>
    public int Handle(GetVoiceSpeedQuery query) =>
        PureVoiceSpeed.NormalizePercent(settings.GetInt(VoiceSpeedSettingsKeys.SpeedPercent, PureVoiceSpeed.DefaultPercent));

    /// <summary>Stores and returns the speed after clamping and snapping it to the training-settings slider.</summary>
    public int Handle(SaveVoiceSpeedCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        var percent = PureVoiceSpeed.NormalizePercent(command.Percent);
        settings.SetInt(VoiceSpeedSettingsKeys.SpeedPercent, percent);
        return percent;
    }
}
