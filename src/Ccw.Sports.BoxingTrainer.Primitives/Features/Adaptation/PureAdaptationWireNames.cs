using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Domain.UserData;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Adaptation;

/// <summary>Stable wire names of <see cref="AdaptationDirection"/> for schema version 1, fixed here so renaming a member never changes the file format. Unknown names on read raise <see cref="UserDataStoreException"/>.</summary>
internal static class PureAdaptationWireNames
{
    public static string ToWire(AdaptationDirection value) => value switch
    {
        AdaptationDirection.Lower => "lower",
        AdaptationDirection.Hold => "hold",
        AdaptationDirection.Raise => "raise",
        _ => throw new InvalidOperationException($"No wire name for {nameof(AdaptationDirection)} '{value}'."),
    };

    public static AdaptationDirection ParseDirection(string? wire) => wire switch
    {
        "lower" => AdaptationDirection.Lower,
        "hold" => AdaptationDirection.Hold,
        "raise" => AdaptationDirection.Raise,
        _ => throw new UserDataStoreException(UserDataStoreError.InvalidContent, $"Unknown adaptation direction '{wire}'."),
    };
}
