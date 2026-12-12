using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.UserData.Infrastructure;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.CompositionRoot;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;

[TestFixture]
public sealed class UserDataServicesTests
{
    [Test]
    public async Task Preferences_FallBackToDefaults_ThenReturnSavedValue()
    {
        var store = new InMemoryUserPreferencesPort();
        var service = new UserPreferencesService(store);

        Assert.That(await service.Handle(new GetUserPreferencesQuery()), Is.EqualTo(UserPreferences.Default));

        await service.Handle(new SaveUserPreferencesCommand(UserDataFixtures.Preferences()));

        Assert.That(await service.Handle(new GetUserPreferencesQuery()), Is.EqualTo(UserDataFixtures.Preferences()));
    }

    [Test]
    public void Preferences_StoreFailure_Propagates_AndIsNotHiddenBehindDefaults()
    {
        var store = new InMemoryUserPreferencesPort { Failure = new UserDataStoreException(UserDataStoreError.Malformed, "bad") };
        var service = new UserPreferencesService(store);

        Assert.That(Assert.ThrowsAsync<UserDataStoreException>(() => service.Handle(new GetUserPreferencesQuery()))!.Error, Is.EqualTo(UserDataStoreError.Malformed));
        Assert.ThrowsAsync<UserDataStoreException>(() => service.Handle(new SaveUserPreferencesCommand(UserPreferences.Default)));
    }

    [Test]
    public async Task History_RecordAndQuery_NewestFirstWithLimit()
    {
        var service = new WorkoutHistoryService(new InMemoryWorkoutHistoryPort());
        await service.Handle(new RecordWorkoutCommand(UserDataFixtures.History("a", UserDataFixtures.Noon.AddDays(-2))));
        await service.Handle(new RecordWorkoutCommand(UserDataFixtures.History("b", UserDataFixtures.Noon)));
        await service.Handle(new RecordWorkoutCommand(UserDataFixtures.History("c", UserDataFixtures.Noon.AddDays(-1))));

        Assert.That((await service.Handle(new GetWorkoutHistoryQuery())).Select(e => e.Id), Is.EqualTo(new[] { "b", "c", "a" }));
        Assert.That((await service.Handle(new GetWorkoutHistoryQuery(2))).Select(e => e.Id), Is.EqualTo(new[] { "b", "c" }));
        Assert.That(await service.Handle(new GetWorkoutHistoryQuery(0)), Is.Empty);
        Assert.That(await service.Handle(new GetWorkoutHistoryQuery(99)), Has.Count.EqualTo(3));
    }

    [Test]
    public async Task History_DefaultQueryHidesProvisionalEntriesBeforeApplyingLimit()
    {
        var service = new WorkoutHistoryService(new InMemoryWorkoutHistoryPort());
        var newest = UserDataFixtures.History("started", UserDataFixtures.Noon);
        var older = UserDataFixtures.History("finished", UserDataFixtures.Noon.AddDays(-1));
        var plan = WorkoutPlanFixtures.CalledWorkout();
        await service.Handle(new RecordWorkoutCommand(new WorkoutHistoryEntry(newest.Id, newest.CompletedAt, plan.Sport, plan.Objective,
            newest.Duration, WorkoutCompletionStatus.EndedEarly, workoutPlanId: plan.Id, plan: plan, isFinalized: false)));
        await service.Handle(new RecordWorkoutCommand(older));

        Assert.That((await service.Handle(new GetWorkoutHistoryQuery(Limit: 1))).Select(entry => entry.Id), Is.EqualTo(new[] { older.Id }));
        Assert.That((await service.Handle(new GetWorkoutHistoryQuery(IncludeProvisional: true))).Select(entry => entry.Id), Is.EqualTo(new[] { newest.Id, older.Id }));
    }

    [Test]
    public void History_NegativeLimit_IsRejected()
    {
        var service = new WorkoutHistoryService(new InMemoryWorkoutHistoryPort());

        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.Handle(new GetWorkoutHistoryQuery(-1)));
    }

    [Test]
    public async Task Favorites_Save_StoresExactPlanWithClockTimeAndName()
    {
        var port = new InMemoryFavoriteWorkoutsPort();
        var service = TestFavoriteWorkouts.Service(port, new FixedClock(UserDataFixtures.Noon));
        var lookup = service;
        var plan = WorkoutPlanFixtures.CalledWorkout();

        var saved = await service.Handle(new SaveFavoriteWorkoutCommand(plan, "Mine"));

        Assert.That(saved.Plan, Is.SameAs(plan));
        Assert.That(saved.SavedAt, Is.EqualTo(UserDataFixtures.Noon));
        Assert.That(saved.Name, Is.EqualTo("Mine"));
        Assert.That(saved.Id, Is.Not.Empty);
        Assert.That(await lookup.Handle(new GetFavoriteWorkoutQuery(saved.Id)), Is.EqualTo(saved));
        Assert.That(await lookup.Handle(new GetFavoriteWorkoutsQuery()), Is.EqualTo(new[] { saved }));
    }

    [Test]
    public async Task Favorites_SavingTheSamePlanTwice_DoesNotDuplicate()
    {
        var port = new InMemoryFavoriteWorkoutsPort();
        var service = TestFavoriteWorkouts.Service(port, new FixedClock(UserDataFixtures.Noon));
        var plan = WorkoutPlanFixtures.CalledWorkout();

        var first = await service.Handle(new SaveFavoriteWorkoutCommand(plan));
        var second = await service.Handle(new SaveFavoriteWorkoutCommand(plan, "ignored"));

        Assert.That(second, Is.SameAs(first));
        Assert.That(port.SaveCalls, Is.EqualTo(1));
        Assert.That(await TestFavoriteWorkouts.Service(port).Handle(new GetFavoriteWorkoutsQuery()), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Favorites_SamePlanIdWithChangedContent_KeepsBothExactSnapshots()
    {
        var port = new InMemoryFavoriteWorkoutsPort();
        var service = TestFavoriteWorkouts.Service(port, new FixedClock(UserDataFixtures.Noon));
        var original = WorkoutPlanFixtures.CalledWorkout();
        var updated = new WorkoutPlan(original.Id, original.Sport, original.RulesetId, original.Objective, original.SkillLevel, original.TrainingMode,
            original.Intensity + 1, original.Rounds, original.WarmUp, original.CoolDown, original.TemplateId, original.GeneratorVersion,
            original.RuleSetVersion, original.RandomSeed);

        var first = await service.Handle(new SaveFavoriteWorkoutCommand(original));
        var second = await service.Handle(new SaveFavoriteWorkoutCommand(updated));
        var storedPlans = (await port.ListAsync()).Select(favorite => favorite.Plan).ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(second.Id, Is.Not.EqualTo(first.Id));
            Assert.That(second.Plan, Is.EqualTo(updated));
            Assert.That(storedPlans, Is.EquivalentTo(new[] { original, updated }));
        });
    }

    [Test]
    public async Task Favorites_OverlappingSavesOfTheSamePlan_YieldOneFavorite()
    {
        var port = new InMemoryFavoriteWorkoutsPort();
        var service = TestFavoriteWorkouts.Service(port, new FixedClock(UserDataFixtures.Noon));
        var plan = WorkoutPlanFixtures.CalledWorkout();

        var saved = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => service.Handle(new SaveFavoriteWorkoutCommand(plan))));

        Assert.That(saved.Select(f => f.Id).Distinct().Count(), Is.EqualTo(1));
        Assert.That(await TestFavoriteWorkouts.Service(port).Handle(new GetFavoriteWorkoutsQuery()), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Favorites_Remove_ReportsWhetherSomethingWasRemoved()
    {
        var port = new InMemoryFavoriteWorkoutsPort();
        var service = TestFavoriteWorkouts.Service(port, new FixedClock(UserDataFixtures.Noon));
        var saved = await service.Handle(new SaveFavoriteWorkoutCommand(WorkoutPlanFixtures.CalledWorkout()));

        Assert.That(await service.Handle(new RemoveFavoriteWorkoutCommand(saved.Id)), Is.True);
        Assert.That(await service.Handle(new RemoveFavoriteWorkoutCommand(saved.Id)), Is.False);
        Assert.That(await TestFavoriteWorkouts.Service(port).Handle(new GetFavoriteWorkoutQuery(saved.Id)), Is.Null);
    }

    [Test]
    public async Task Composition_RegistersFileBackedAdaptersForThePorts()
    {
        await using var provider = BuildProvider(Path.Combine(Path.GetTempPath(), "bxt8-di-unused"));

        Assert.That(provider.GetRequiredService<IUserPreferencesPort>(), Is.TypeOf<UserPreferencesAdapter>());
        Assert.That(provider.GetRequiredService<IWorkoutHistoryPort>(), Is.TypeOf<WorkoutHistoryAdapter>());
        Assert.That(provider.GetRequiredService<IFavoriteWorkoutsPort>(), Is.TypeOf<FavoriteWorkoutsAdapter>());
        Assert.That(provider.GetRequiredService<FavoriteWorkoutsService>(), Is.Not.Null);
    }

    [Test]
    public async Task Composition_StoredDataSurvivesAnAppRestart()
    {
        var root = Path.Combine(Path.GetTempPath(), "bxt8-di-" + Guid.NewGuid().ToString("N"));
        try
        {
            await using (var provider = BuildProvider(root))
            {
                await provider.GetRequiredService<UserPreferencesService>().Handle(new SaveUserPreferencesCommand(UserDataFixtures.Preferences()));
                await provider.GetRequiredService<WorkoutHistoryService>().Handle(new RecordWorkoutCommand(UserDataFixtures.History()));
                await provider.GetRequiredService<FavoriteWorkoutsService>().Handle(new SaveFavoriteWorkoutCommand(WorkoutPlanFixtures.CalledWorkout()));
            }

            await using var restarted = BuildProvider(root);

            Assert.That(await restarted.GetRequiredService<UserPreferencesService>().Handle(new GetUserPreferencesQuery()), Is.EqualTo(UserDataFixtures.Preferences()));
            Assert.That(await restarted.GetRequiredService<WorkoutHistoryService>().Handle(new GetWorkoutHistoryQuery()), Is.EqualTo(new[] { UserDataFixtures.History() }));
            var favorites = await restarted.GetRequiredService<FavoriteWorkoutsService>().Handle(new GetFavoriteWorkoutsQuery());
            Assert.That(favorites.Single().Plan, Is.EqualTo(WorkoutPlanFixtures.CalledWorkout()));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    private static ServiceProvider BuildProvider(string root)
    {
        var services = new ServiceCollection();
        services.AddSingleton(new UserDataStorageLocation(Path.Combine(root, "user-data")));
        services.AddSingleton(NSubstitute.Substitute.For<Ccw.Foundation.Logging.Abstractions.IAppLogger>());
        services.AddAppServices();
        return services.BuildServiceProvider();
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
