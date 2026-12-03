namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>
/// One card of the punch guide pop-up: the standard boxing number, the localized punch name, a one-line
/// description of how it is thrown, and the bundled photo of the technique (taken in the orthodox stance, mirrored for southpaw). Built by <see cref="PunchGuideViewModel"/> and
/// only displayed; it carries no behavior.
/// </summary>
/// <param name="Number">The standard punch number, 1 to 6, as text.</param>
/// <param name="Name">The localized punch name.</param>
/// <param name="Description">The localized one-line description of the punch.</param>
/// <param name="Image">The bundled image file name that shows the technique.</param>
/// <param name="IsMirrored">Whether the photo is shown mirrored.</param>
public sealed record PunchGuideItem(string Number, string Name, string Description, string Image, bool IsMirrored = false)
{
    /// <summary>The horizontal scale of the photo: -1 mirrors it.</summary>
    public double ImageScaleX => IsMirrored ? -1 : 1;
}
