using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;
using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Services;

/// <summary>
/// The workout screen's switch between calling techniques by name and by punch number. It saves the choice through <see cref="VoiceCueStyleService"/> (when
/// the head provides one) and applies it to a workout held by the <see cref="ActiveWorkoutRegistry"/> that is not over, from its next command, without
/// interrupting it. The other live controls are <see cref="WorkoutControlService"/>. Register as a singleton.
/// </summary>
public sealed class WorkoutCueStyleService(ActiveWorkoutRegistry registry, VoiceCueStyleService? voiceCueStyle = null)
{
    private readonly Lock _switching = new();

    /// <summary>Switches between names and numbers and returns the new style; overlapping switches are applied one after the other.</summary>
    public TechniqueCueStyle Handle(ToggleCueStyleCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        lock (_switching)
        {
            var run = registry.Current is { IsOver: false } current ? current : null;
            var style = run?.CueStyle ?? voiceCueStyle?.Handle(new GetVoiceCueStyleQuery()) ?? TechniqueCueStyle.Names;
            var next = style == TechniqueCueStyle.Names ? TechniqueCueStyle.Numbers : TechniqueCueStyle.Names;
            voiceCueStyle?.Handle(new SaveVoiceCueStyleCommand(next));
            run?.SetCueStyle(next);
            return next;
        }
    }
}
