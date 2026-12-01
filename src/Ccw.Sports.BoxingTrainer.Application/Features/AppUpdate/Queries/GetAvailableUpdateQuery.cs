namespace Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate.Queries;

/// <summary>
/// Asks whether a newer version of the app was released than the installed one, with the notes of every version released since, in <paramref name="Language"/>
/// (the language code of the UI, for example <c>pt-BR</c>; the release notes service falls back to English when it has no notes in it).
/// </summary>
public sealed record GetAvailableUpdateQuery(string Language);
