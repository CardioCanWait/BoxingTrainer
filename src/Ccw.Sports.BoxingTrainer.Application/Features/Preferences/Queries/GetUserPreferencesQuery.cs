namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;

/// <summary>Asks for the user's training preferences; <c>UserPreferences.Default</c> when none were ever saved. Handled by <c>UserPreferencesService</c>.</summary>
public sealed record GetUserPreferencesQuery;
