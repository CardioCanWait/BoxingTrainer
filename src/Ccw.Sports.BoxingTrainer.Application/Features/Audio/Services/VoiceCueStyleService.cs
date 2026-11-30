using Ccw.Foundation.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;

/// <summary>
/// The use case behind the coach command mode setting: loads and saves how the coach calls techniques (<see cref="TechniqueCueStyle"/>) in the app
/// settings under <see cref="VoiceCueSettingsKeys.CueStyle"/>. <see cref="Execution.Services.WorkoutExecutionService"/> reads it
/// when a workout starts, so a change applies from the next workout. Parsing is done by <see cref="PureVoiceCueSettings"/>.
/// </summary>
public sealed class VoiceCueStyleService(ISettings settings)
{
    /// <summary>The saved style; <see cref="TechniqueCueStyle.Names"/> when nothing valid was saved.</summary>
    public TechniqueCueStyle Handle(GetVoiceCueStyleQuery query) =>
        PureVoiceCueSettings.ParseStyle(settings.GetString(VoiceCueSettingsKeys.CueStyle, PureVoiceCueSettings.NamesValue));

    /// <summary>Stores the chosen style and returns it.</summary>
    public TechniqueCueStyle Handle(SaveVoiceCueStyleCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        settings.SetString(VoiceCueSettingsKeys.CueStyle, PureVoiceCueSettings.ToStoredValue(command.Style));
        return command.Style;
    }
}
