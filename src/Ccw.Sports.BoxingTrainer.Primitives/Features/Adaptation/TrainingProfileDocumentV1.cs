namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Adaptation;

// Wire DTOs for the training-profile JSON schema version 1. Property names are the contract: renaming one is a breaking schema change and requires a
// new schema version. Directions are the stable strings of PureAdaptationWireNames. Unknown properties are ignored so additive changes stay readable.

internal sealed class TrainingProfileDocumentV1
{
    public int SchemaVersion { get; set; }

    public TrainingProfileDtoV1? Profile { get; set; }
}

internal sealed class TrainingProfileDtoV1
{
    public double? Intensity { get; set; }

    public double? PacePercent { get; set; }

    public double? Complexity { get; set; }

    public string? LastIntensityDirection { get; set; }

    public string? LastPaceDirection { get; set; }

    public string? LastComplexityDirection { get; set; }

    public int? FeedbackCount { get; set; }

    public List<string?>? AppliedFeedbackEntryIds { get; set; }
}
