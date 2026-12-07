using System.Text;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Home.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Home.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Home;

/// <summary>Verifies daily Home proposals combine the offline curated cache with legal, reproducible templates for the user's sports.</summary>
[TestFixture]
public sealed class DailyHomeWorkoutProposalServiceTests
{
    [Test]
    public async Task Handle_UsesOfflineCuratedCacheAndSeedsTemplatesForSelectedSportsWithoutChangingTemplatePreference()
    {
        var context = await CreateServiceAsync();
        var daily = await context.Service.Handle(new GetDailyHomeWorkoutProposalsQuery());
        var sameDay = await context.Service.Handle(new GetDailyHomeWorkoutProposalsQuery());
        var localSeed = DateOnly.FromDateTime(context.Clock.GetLocalNow().DateTime).DayNumber;

        Assert.That(daily.Plans, Has.Count.EqualTo(5));
        Assert.That(daily.Plans, Is.EqualTo(sameDay.Plans));
        Assert.That(daily.Plans.Any(plan => plan.Id == "w1" && plan.TemplateId is null), Is.True);
        Assert.That(daily.Plans.All(plan => context.Preferences.Stored!.Sports.Contains(plan.Sport)), Is.True);

        var templatePlans = daily.Plans.Where(plan => plan.TemplateId is not null).ToArray();
        Assert.That(templatePlans, Is.Not.Empty);
        Assert.That(templatePlans.All(plan => plan.RandomSeed == localSeed), Is.True);
        Assert.That(templatePlans.All(plan => plan.Sport == CombatSport.Boxing || plan.Sport == CombatSport.MuayThai), Is.True);
        Assert.That(context.Preferences.Stored!.TemplateSport, Is.EqualTo(CombatSport.MuayThai));
    }

    private static async Task<(DailyHomeWorkoutProposalService Service, MutableClock Clock, InMemoryUserPreferencesPort Preferences)> CreateServiceAsync()
    {
        var source = new FakeCatalogSource();
        var cache = new InMemoryCuratedCache();
        var curated = new CuratedCatalogService(source, cache);
        var workoutBytes = CuratedCatalogFixtures.WorkoutBytes();
        var entry = CuratedCatalogFixtures.EntryFor(workoutBytes, "w1", 1, "workouts/w1-v1.json");
        source.Files[entry.Path] = workoutBytes;
        source.Catalog = Encoding.UTF8.GetBytes(PureCuratedCatalogJson.Serialize(new CuratedCatalogManifest(1, [entry])));
        await curated.Handle(new SyncCuratedCatalogCommand());
        source.Online = false;

        var preferencesPort = new InMemoryUserPreferencesPort
        {
            Stored = new UserPreferences([CombatSport.Boxing, CombatSport.MuayThai], TrainingMode.HeavyBag, templateSport: CombatSport.MuayThai),
        };
        var preferences = new UserPreferencesService(preferencesPort);
        var clock = new MutableClock(new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero));
        var catalog = new WorkoutCatalogService(
            preferences,
            new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator()),
            clock,
            AdaptationFixtures.Service());
        return (new DailyHomeWorkoutProposalService(curated, catalog, preferences, clock), clock, preferencesPort);
    }
}
