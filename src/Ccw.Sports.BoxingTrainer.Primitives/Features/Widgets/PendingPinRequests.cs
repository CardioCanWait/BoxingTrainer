using System.Collections.Concurrent;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;

/// <summary>
/// Keeps track of the "pin a widget" requests that still wait for the launcher's success callback, so a callback confirms only the request it belongs to.
/// Each request gets its own token; the Android pin adapter puts the token into the callback intent and the receiver hands the token back, so when a user
/// starts a second pin before the first one's callback arrives, the first callback cannot be mistaken for the second one's success. It holds no platform types,
/// so the matching rules are unit-tested; the Android adapter and receiver only carry the token.
/// </summary>
public sealed class PendingPinRequests
{
    private readonly ConcurrentDictionary<string, TaskCompletionSource<bool>> _pending = new(StringComparer.Ordinal);

    /// <summary>Starts waiting for a callback: the token to carry in the callback, and a task that completes with true when exactly that callback arrives.</summary>
    public (string Token, Task<bool> Result) Begin()
    {
        var token = Guid.NewGuid().ToString("N");
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[token] = completion;
        return (token, completion.Task);
    }

    /// <summary>Reports that the callback with this token arrived; true only the first time and only for a request that is still waiting.</summary>
    public bool Complete(string? token) =>
        !string.IsNullOrEmpty(token) && _pending.TryRemove(token, out var completion) && completion.TrySetResult(true);

    /// <summary>Stops waiting for the request once it is over (confirmed, declined or timed out), so a callback arriving later confirms nothing.</summary>
    public void Forget(string token) => _pending.TryRemove(token, out _);
}
