using Ccw.Foundation.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;

/// <summary>Persists the effect used to announce a changed combination, falling back to the original sound for invalid settings.</summary>
public sealed class CombinationCueSelectionService(ISettings settings)
{
    private const string Key = "VoiceCues.CombinationEffect";

    /// <summary>The saved effect, or the original shotgun cue when no valid selection exists.</summary>
    public AudioEffectCue Selected
    {
        get
        {
            var value = (AudioEffectCue)settings.GetInt(Key, (int)AudioEffectCue.CombinationChange);
            return Enum.IsDefined(value) ? value : AudioEffectCue.CombinationChange;
        }
    }

    /// <summary>Stores an available effect.</summary>
    public void Handle(SelectCombinationCueCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (!Enum.IsDefined(command.Effect))
        {
            throw new ArgumentOutOfRangeException(nameof(command));
        }

        settings.SetInt(Key, (int)command.Effect);
    }
}
