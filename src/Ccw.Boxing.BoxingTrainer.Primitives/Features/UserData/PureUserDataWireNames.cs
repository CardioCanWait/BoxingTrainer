using Ccw.Boxing.BoxingTrainer.Domain.UserData;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.UserData;

/// <summary>
/// Stable wire names of the user-data enums for schema version 1, fixed here rather than derived from C# member names so renaming a member never
/// silently changes the file format. Unknown names on read raise <see cref="UserDataStoreException"/> (<see cref="UserDataStoreError.InvalidContent"/>);
/// a value without a wire name on write is a programming error and raises <see cref="InvalidOperationException"/>.
/// </summary>
internal static class PureUserDataWireNames
{
    public static string ToWire(WorkoutCompletionStatus value) => value switch
    {
        WorkoutCompletionStatus.Completed => "completed",
        WorkoutCompletionStatus.EndedEarly => "endedEarly",
        _ => throw new InvalidOperationException($"No wire name for {nameof(WorkoutCompletionStatus)} '{value}'."),
    };

    public static WorkoutCompletionStatus ParseStatus(string? wire) => wire switch
    {
        "completed" => WorkoutCompletionStatus.Completed,
        "endedEarly" => WorkoutCompletionStatus.EndedEarly,
        _ => throw new UserDataStoreException(UserDataStoreError.InvalidContent, $"Unknown completion status '{wire}'."),
    };
}
