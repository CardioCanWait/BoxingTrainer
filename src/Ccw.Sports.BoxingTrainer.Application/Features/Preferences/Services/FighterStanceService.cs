using Ccw.Foundation.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Techniques;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;

/// <summary>
/// The use case behind the stance setting: loads and saves the user's <see cref="FighterStance"/> in the app settings under
/// <see cref="StanceSettingsKeys.Stance"/>. <see cref="Execution.Services.WorkoutExecutionService"/> reads it when a workout starts,
/// so a change applies from the next workout. Parsing is done by <see cref="PureFighterStance"/>.
/// </summary>
public sealed class FighterStanceService(ISettings settings)
{
    /// <summary>The saved stance; <see cref="FighterStance.Orthodox"/> when nothing valid was saved.</summary>
    public FighterStance Handle(GetFighterStanceQuery query) =>
        PureFighterStance.Parse(settings.GetString(StanceSettingsKeys.Stance, PureFighterStance.OrthodoxValue));

    /// <summary>Stores the chosen stance and returns it.</summary>
    public FighterStance Handle(SaveFighterStanceCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        settings.SetString(StanceSettingsKeys.Stance, PureFighterStance.ToStoredValue(command.Stance));
        return command.Stance;
    }
}
