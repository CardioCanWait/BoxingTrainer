using Ccw.Foundation.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;

/// <summary>
/// Keeps the warm-up draw in the app settings under <see cref="WarmUpSettingsKeys.Draw"/>. The screens that start a workout read it to build the warm-up
/// (<see cref="PureCalmBlocks"/>); <see cref="Execution.Services.WorkoutExecutionService"/> advances it when a workout is completed or stopped for good, never
/// when it can still be continued.
/// </summary>
public sealed class WarmUpDrawService(ISettings settings)
{
    /// <summary>The draw the next workout takes; zero before the first finished one.</summary>
    public int Handle(GetWarmUpDrawQuery query) => settings.GetInt(WarmUpSettingsKeys.Draw, 0);

    /// <summary>Moves on to the next draw.</summary>
    public void Handle(AdvanceWarmUpDrawCommand command) => settings.SetInt(WarmUpSettingsKeys.Draw, unchecked(settings.GetInt(WarmUpSettingsKeys.Draw, 0) + 1));
}
