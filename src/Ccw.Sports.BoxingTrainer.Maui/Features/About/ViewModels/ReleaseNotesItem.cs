namespace Ccw.Sports.BoxingTrainer.Maui.Features.About.ViewModels;

/// <summary>One version on the About tab: its label (version, then date) and its release-note bullets.</summary>
/// <param name="ReleaseLine">Version, then release date, as Foundation's What's new popup labels it.</param>
/// <param name="Bullets">The release-note bullets of the version; empty when its notes could not be read.</param>
public sealed record ReleaseNotesItem(string ReleaseLine, IReadOnlyList<string> Bullets);
