using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;

/// <summary>Asks which wording of each fragment to speak next, so the caller can estimate exactly what will be played.</summary>
/// <param name="Fragments">Fragments in their tones; one that already names a take keeps it.</param>
public sealed record ChooseTakesQuery(IReadOnlyList<AudioFragmentKey> Fragments);
