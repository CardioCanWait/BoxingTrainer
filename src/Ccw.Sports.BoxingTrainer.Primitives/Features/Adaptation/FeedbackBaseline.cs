namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Adaptation;

/// <summary>The settings the answers about one session start from: the pace that session finished with and the current combination length step.</summary>
public sealed record FeedbackBaseline(int PacePercent, int ComboLengthStep);
