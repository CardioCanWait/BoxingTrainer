using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;

/// <summary>Replaces the sports the user trains, keeping the other preferences. Handled by <c>UserPreferencesService</c>.</summary>
public sealed record SetSportsCommand(IReadOnlyList<CombatSport> Sports);
