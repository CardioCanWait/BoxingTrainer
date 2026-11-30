using Ccw.Foundation.Abstractions;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Onboarding;

/// <summary>
/// Remembers whether the first-start setup tour is done and tells <see cref="App"/> when it gets done. The tour counts as done only once it is finished or
/// skipped, so a tour that was abandoned shows again on the next start. The answer is stored in <see cref="ISettings"/>.
/// </summary>
public sealed class OnboardingService(ISettings settings)
{
    private const string CompletedKey = "OnboardingCompleted";

    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Whether the tour was finished or skipped.</summary>
    public bool IsCompleted => settings.GetBool(CompletedKey, false);

    /// <summary>Completes when <see cref="Complete"/> is called while the app runs.</summary>
    public Task Completion => _completion.Task;

    /// <summary>Stores that the tour is done.</summary>
    public void Complete()
    {
        settings.SetBool(CompletedKey, true);
        _completion.TrySetResult();
    }
}
