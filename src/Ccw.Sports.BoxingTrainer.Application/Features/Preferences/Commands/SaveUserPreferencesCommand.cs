using Ccw.Sports.BoxingTrainer.Domain.UserData;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;

/// <summary>Replaces the stored training preferences. Handled by <c>UserPreferencesService</c>.</summary>
public sealed record SaveUserPreferencesCommand(UserPreferences Preferences);
