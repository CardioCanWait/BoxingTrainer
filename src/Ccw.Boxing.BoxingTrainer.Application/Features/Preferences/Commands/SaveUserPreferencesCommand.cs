using Ccw.Boxing.BoxingTrainer.Domain.UserData;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Preferences.Commands;

/// <summary>Replaces the stored training preferences. Handled by <c>UserPreferencesService</c>.</summary>
public sealed record SaveUserPreferencesCommand(UserPreferences Preferences);
