using Ccw.Foundation.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;

/// <summary>Loads and saves the coach's additional pause in app settings; workout execution reads it once when each run starts.</summary>
public sealed class CommandSpacingService(ISettings settings)
{
    /// <summary>Returns the saved pause, or zero to preserve current playback when the preference has not been set.</summary>
    public int Handle(GetCommandSpacingQuery query) =>
        PureCommandSpacing.NormalizeMilliseconds(settings.GetInt(CommandSpacingSettingsKeys.PauseMilliseconds, PureCommandSpacing.MinimumMilliseconds));

    /// <summary>Stores and returns the pause after clamping and snapping it to the training-settings slider.</summary>
    public int Handle(SaveCommandSpacingCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        var milliseconds = PureCommandSpacing.NormalizeMilliseconds(command.Milliseconds);
        settings.SetInt(CommandSpacingSettingsKeys.PauseMilliseconds, milliseconds);
        return milliseconds;
    }
}
