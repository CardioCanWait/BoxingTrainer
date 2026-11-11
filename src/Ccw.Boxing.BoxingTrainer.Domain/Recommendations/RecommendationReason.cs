namespace Ccw.Boxing.BoxingTrainer.Domain.Recommendations;

/// <summary>Why an objective was recommended; lets the UI explain "Recommended for You".</summary>
public enum RecommendationReason
{
    /// <summary>The user has no completed session yet, so a gentle starter session is offered.</summary>
    FirstSession = 1,

    /// <summary>The objective has not been trained (completed) yet, which rounds out the user's development.</summary>
    NotTrainedYet = 2,

    /// <summary>The objective is the one trained least recently among those suitable for the user's level.</summary>
    LongestSinceTrained = 3,
}
