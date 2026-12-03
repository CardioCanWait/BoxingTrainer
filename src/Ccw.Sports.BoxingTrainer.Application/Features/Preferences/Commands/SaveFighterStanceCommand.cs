using Ccw.Sports.BoxingTrainer.Domain.Techniques;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;

/// <summary>Stores the stance the user chose. Handled by <c>FighterStanceService</c>.</summary>
/// <param name="Stance">Orthodox or southpaw.</param>
public sealed record SaveFighterStanceCommand(FighterStance Stance);
