namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>One template in the catalog list: its id and localized name, description and summary line.</summary>
/// <param name="TemplateId">Catalog template id.</param>
/// <param name="Name">Localized template name.</param>
/// <param name="Description">Localized one-line description.</param>
/// <param name="Summary">Localized rounds and minutes summary.</param>
public sealed record TemplateEntry(string TemplateId, string Name, string Description, string Summary);
