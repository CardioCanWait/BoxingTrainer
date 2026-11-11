using Ccw.Boxing.BoxingTrainer.Adapters.Driven.Features.Adaptation.Infrastructure;
using Ccw.Boxing.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ccw.Boxing.BoxingTrainer.CompositionRoot;

/// <summary>
/// Wires the feedback and adaptation feature: the file-backed training-profile store (next to the other user-data files, resolved through the
/// <c>UserDataStorageLocation</c> registered by the user-data wiring) and the singleton <see cref="FeedbackAdaptationService"/> that serialises profile updates.
/// Relies on <c>IWorkoutHistoryPort</c> from the user-data wiring.
/// </summary>
public static class AdaptationCompositionExtensions
{
    /// <summary>Registers the adaptation feature; TryAdd keeps any earlier registration (for example a test double) in place.</summary>
    public static IServiceCollection AddAdaptationFeature(this IServiceCollection services)
    {
        services.TryAddSingleton<ITrainingProfilePort, TrainingProfileAdapter>();
        services.TryAddSingleton<FeedbackAdaptationService>();
        return services;
    }
}
