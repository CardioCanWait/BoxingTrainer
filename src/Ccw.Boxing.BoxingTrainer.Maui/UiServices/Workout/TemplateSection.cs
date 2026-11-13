namespace Ccw.Boxing.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>A heading of the template catalog with the templates listed under it; a list so the grouped collection view can bind to it directly.</summary>
public sealed class TemplateSection(string heading, IEnumerable<TemplateEntry> entries) : List<TemplateEntry>(entries)
{
    /// <summary>Localized group heading.</summary>
    public string Heading { get; } = heading;
}
