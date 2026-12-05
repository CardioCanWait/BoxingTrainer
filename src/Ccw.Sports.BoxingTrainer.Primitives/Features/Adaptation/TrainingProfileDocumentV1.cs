namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Adaptation;

// Wire DTOs for the training-profile JSON schema. Property names are the contract: renaming one is a breaking schema change and requires a new schema
// version. Version 1 held dials that never reached a workout; only its applied session ids are still read. Unknown properties are ignored.

internal sealed class TrainingProfileDocumentV1
{
    public int SchemaVersion { get; set; }

    public TrainingProfileDtoV1? Profile { get; set; }
}

internal sealed class TrainingProfileDtoV1
{
    public List<string?>? AppliedFeedbackEntryIds { get; set; }
}

internal sealed class TrainingProfileDocumentV2
{
    public int SchemaVersion { get; set; }

    public TrainingProfileDtoV2? Profile { get; set; }
}

internal sealed class TrainingProfileDtoV2
{
    public int? PacePercent { get; set; }

    public int? ComboLengthStep { get; set; }

    public List<string?>? AppliedFeedbackEntryIds { get; set; }
}
