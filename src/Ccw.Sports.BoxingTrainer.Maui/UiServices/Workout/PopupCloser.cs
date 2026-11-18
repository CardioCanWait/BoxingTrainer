namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// Lets a pop-up's view model close its pop-up without knowing the view: the service that opens the pop-up creates one, the view model calls <see cref="CloseAsync"/>, and
/// the view attaches how to close itself once it exists. Before a view is attached, closing does nothing.
/// </summary>
public sealed class PopupCloser
{
    private Func<Task>? _close;

    /// <summary>Says how the pop-up view closes itself.</summary>
    public void Attach(Func<Task> close)
    {
        ArgumentNullException.ThrowIfNull(close);
        _close = close;
    }

    /// <summary>Closes the pop-up; does nothing when no view is attached.</summary>
    public Task CloseAsync() => _close?.Invoke() ?? Task.CompletedTask;
}
