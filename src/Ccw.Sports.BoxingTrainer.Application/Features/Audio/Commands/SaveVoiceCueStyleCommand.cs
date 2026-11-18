using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;

/// <summary>Stores the technique cue style the user chose. Handled by <c>VoiceCueStyleService</c>.</summary>
/// <param name="Style">Names or numbers.</param>
public sealed record SaveVoiceCueStyleCommand(TechniqueCueStyle Style);
