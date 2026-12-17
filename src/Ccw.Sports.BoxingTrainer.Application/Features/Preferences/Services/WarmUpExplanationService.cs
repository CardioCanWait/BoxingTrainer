using Ccw.Foundation.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;

/// <summary>
/// The use case behind the warm-up explanation switch: loads and saves it in the app settings under <see cref="WarmUpSettingsKeys.Explanation"/>; it is on until
/// the user switches it off. <see cref="Execution.Services.WorkoutExecutionService"/> reads it when a workout starts, and
/// <see cref="Execution.Services.WorkoutSettingsRefreshService"/> applies changes to a live warm-up when the user returns from settings.
/// </summary>
public sealed class WarmUpExplanationService(ISettings settings)
{
    /// <summary>Whether the explanation is told.</summary>
    public bool Handle(GetWarmUpExplanationQuery query) => settings.GetBool(WarmUpSettingsKeys.Explanation, true);

    /// <summary>Stores the choice and returns it.</summary>
    public bool Handle(SaveWarmUpExplanationCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        settings.SetBool(WarmUpSettingsKeys.Explanation, command.Enabled);
        return command.Enabled;
    }
}
