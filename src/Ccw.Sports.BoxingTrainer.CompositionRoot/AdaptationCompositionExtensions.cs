using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.Adaptation.Infrastructure;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Recommendations.Services;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ccw.Sports.BoxingTrainer.CompositionRoot;

/// <summary>
/// Wires the feedback, adaptation and recommendation features: the file-backed training-profile store (next to the other user-data files, resolved through the
/// <c>UserDataStorageLocation</c> registered by the user-data wiring) and the singleton <see cref="FeedbackAdaptationService"/> that serialises profile updates, plus the <see cref="RecommendationService"/> that reads them.
/// Relies on the user-data wiring (history, preferences) and the curated catalog wiring (<c>CuratedCatalogService</c>) being registered.
/// </summary>
public static class AdaptationCompositionExtensions
{
    /// <summary>Registers the adaptation and recommendation features; TryAdd keeps any earlier registration (for example a test double) in place.</summary>
    public static IServiceCollection AddAdaptationFeature(this IServiceCollection services)
    {
        services.TryAddSingleton<ITrainingProfilePort, TrainingProfileAdapter>();
        services.TryAddSingleton<FeedbackAdaptationService>();
        services.TryAddSingleton<RecommendationService>();
        return services;
    }
}
