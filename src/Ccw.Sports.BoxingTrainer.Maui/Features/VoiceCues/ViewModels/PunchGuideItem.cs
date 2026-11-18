namespace Ccw.Sports.BoxingTrainer.Maui.Features.VoiceCues.ViewModels;

/// <summary>
/// One card of the punch guide on the voice cues page: the standard boxing number, the localized punch name, a one-line
/// description of how it is thrown, and the bundled photo of the technique. Built by <see cref="VoiceCuesViewModel"/> and
/// only displayed; it carries no behavior.
/// </summary>
/// <param name="Number">The standard punch number, 1 to 6, as text.</param>
/// <param name="Name">The localized punch name.</param>
/// <param name="Description">The localized one-line description of the punch.</param>
/// <param name="Image">The bundled image file name that shows the technique.</param>
public sealed record PunchGuideItem(string Number, string Name, string Description, string Image);
