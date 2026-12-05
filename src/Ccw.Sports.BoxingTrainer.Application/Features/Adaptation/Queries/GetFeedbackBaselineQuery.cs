namespace Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Queries;

/// <summary>Asks for what the answers about one recorded session would be applied to. Handled by <c>FeedbackAdaptationService</c>.</summary>
public sealed record GetFeedbackBaselineQuery(string HistoryEntryId);
