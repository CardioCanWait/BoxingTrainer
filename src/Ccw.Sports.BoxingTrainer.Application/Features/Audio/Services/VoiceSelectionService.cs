using Ccw.Foundation.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;

/// <summary>
/// The coach voice setting: lists the voices of <see cref="IAudioManifestPort"/> and keeps the chosen id in the app settings under
/// <see cref="VoiceCueSettingsKeys.Voice"/>. <see cref="AudioInstructionService"/> asks for <see cref="SelectedVoiceId"/> for every cue. A stored voice that
/// is no longer available counts as the first available one.
/// </summary>
public sealed class VoiceSelectionService(ISettings settings, IAudioManifestPort manifests)
{
    /// <summary>The stored voice id, or null when none was chosen.</summary>
    public string? SelectedVoiceId => settings.GetString(VoiceCueSettingsKeys.Voice, string.Empty) is { Length: > 0 } stored ? stored : null;

    /// <summary>Returns the available voices and the one in use.</summary>
    public async Task<VoiceChoices> Handle(GetVoicesQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var voices = await manifests.ListVoicesAsync(ct).ConfigureAwait(false);
        var stored = SelectedVoiceId;
        var selected = voices.FirstOrDefault(v => string.Equals(v.VoiceId, stored, StringComparison.Ordinal)) ?? voices[0];
        return new VoiceChoices(voices, selected.VoiceId);
    }

    /// <summary>Chooses a voice; throws <see cref="ArgumentException"/> for a voice that is not available.</summary>
    public async Task Handle(SelectVoiceCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var voices = await manifests.ListVoicesAsync(ct).ConfigureAwait(false);
        if (!voices.Any(v => string.Equals(v.VoiceId, command.VoiceId, StringComparison.Ordinal)))
        {
            throw new ArgumentException($"Unknown voice '{command.VoiceId}'.", nameof(command));
        }

        settings.SetString(VoiceCueSettingsKeys.Voice, command.VoiceId);
    }
}
