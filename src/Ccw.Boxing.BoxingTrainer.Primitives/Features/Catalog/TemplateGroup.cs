namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Catalog;

/// <summary>
/// Training-objective groups under which the template catalog is shown (Technique, Speed, Conditioning, Fighting). Several workout objectives map onto one group
/// so the catalog stays short enough to scan on a phone. Consumed by <see cref="PureWorkoutTemplateCatalog"/> and by the catalog screen for its section headings.
/// </summary>
public enum TemplateGroup
{
    /// <summary>Technique and coordination work.</summary>
    Technique = 1,

    /// <summary>Speed, explosiveness and power work.</summary>
    Speed = 2,

    /// <summary>Aerobic, high-intensity and mixed conditioning.</summary>
    Conditioning = 3,

    /// <summary>Fight-oriented rounds.</summary>
    Fighting = 4,
}
