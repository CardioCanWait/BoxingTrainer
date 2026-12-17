using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.UserData;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;

[TestFixture]
public sealed class UserDataJsonTests
{
    private const string PreferencesV1 = """
        {
          "schemaVersion": 1,
          "preferences": {
            "sport": "muayThai",
            "trainingMode": "shadowboxing",
            "equipment": ["bag", "gloves"],
            "excludedTechniqueIds": ["elbow-strike", "knee-strike"]
          }
        }
        """;

    private const string HistoryV1 = """
        {
          "schemaVersion": 1,
          "entries": [
            {
              "id": "h1",
              "completedAtMs": 1794398400000,
              "sport": "boxing",
              "objective": "power",
              "durationMs": 1260000,
              "status": "completed",
              "workoutPlanId": "w1",
              "paceAdjustments": [
                { "offsetMs": 95000, "pacePercent": 80 },
                { "offsetMs": 600000, "pacePercent": 110 }
              ]
            }
          ]
        }
        """;

    [Test]
    public void Preferences_RoundTrip_AndGoldenV1Readable()
    {
        var original = UserDataFixtures.Preferences();

        Assert.That(PureUserPreferencesJson.Deserialize(PureUserPreferencesJson.Serialize(original)), Is.EqualTo(original));
        Assert.That(PureUserPreferencesJson.Deserialize(PreferencesV1), Is.EqualTo(original));
        Assert.That(PureUserPreferencesJson.Serialize(original), Does.Contain("\"schemaVersion\": 1"));
    }

    [Test]
    public void Preferences_SeveralSports_RoundTrip_KeepingTheFirstAsSport()
    {
        var original = new UserPreferences([CombatSport.Kickboxing, CombatSport.MuayThai], TrainingMode.HeavyBag, templateSport: CombatSport.MuayThai);

        var json = PureUserPreferencesJson.Serialize(original);

        Assert.That(PureUserPreferencesJson.Deserialize(json), Is.EqualTo(original));
        Assert.That(json, Does.Contain("\"sport\": \"kickboxing\""));
        Assert.That(json, Does.Contain("\"sports\""));
        Assert.That(json, Does.Contain("\"templateSport\": \"muayThai\""));
    }

    [Test]
    public void Preferences_WithOnlyTheSingleSport_ReadAsThatSport()
    {
        Assert.That(PureUserPreferencesJson.Deserialize(PreferencesV1).Sports, Is.EqualTo(new[] { CombatSport.MuayThai }));
    }

    [Test]
    public void Preferences_Serialize_IsDeterministic()
    {
        Assert.That(PureUserPreferencesJson.Serialize(UserDataFixtures.Preferences()), Is.EqualTo(PureUserPreferencesJson.Serialize(UserDataFixtures.Preferences())));
    }

    [Test]
    public void History_RoundTrip_AndGoldenV1Readable()
    {
        Assert.That(UserDataFixtures.Noon.ToUnixTimeMilliseconds(), Is.EqualTo(1794398400000));
        var original = new[] { UserDataFixtures.History("h1"), UserDataFixtures.History("h2", UserDataFixtures.Noon.AddHours(-3), WorkoutCompletionStatus.EndedEarly) };

        var roundTripped = PureWorkoutHistoryJson.Deserialize(PureWorkoutHistoryJson.Serialize(original));

        Assert.That(roundTripped, Is.EqualTo(original));
        Assert.That(PureWorkoutHistoryJson.Deserialize(HistoryV1), Is.EqualTo(new[] { original[0] }));
    }

    [Test]
    public void History_FinishingPace_RoundTripsAndDistinguishesEntries()
    {
        var plain = UserDataFixtures.History("h1");
        var paced = new WorkoutHistoryEntry(plain.Id, plain.CompletedAt, plain.Sport, plain.Objective, plain.Duration, plain.Status, plain.PaceAdjustments,
            plain.WorkoutPlanId, finalPacePercent: 130);

        var roundTripped = PureWorkoutHistoryJson.Deserialize(PureWorkoutHistoryJson.Serialize([paced])).Single();

        Assert.That(roundTripped.FinalPacePercent, Is.EqualTo(130));
        Assert.That(roundTripped, Is.EqualTo(paced).And.Not.EqualTo(plain));
    }

    [Test]
    public void History_StartedPlanSnapshot_RoundTripsExactlyAndLegacyEntryStillLoads()
    {
        var plain = UserDataFixtures.History("h1");
        var plan = WorkoutPlanFixtures.CalledWorkout();
        var withPlan = new WorkoutHistoryEntry(plain.Id, plain.CompletedAt, plan.Sport, plan.Objective, plain.Duration, plain.Status,
            plain.PaceAdjustments, plan.Id, plain.FinalPacePercent, plan);

        var restored = PureWorkoutHistoryJson.Deserialize(PureWorkoutHistoryJson.Serialize([withPlan])).Single();

        Assert.That(restored.Plan, Is.EqualTo(plan));
        Assert.That(PureWorkoutPlanJson.Deserialize(PureWorkoutPlanJson.Serialize(restored.Plan!)), Is.EqualTo(plan));
        Assert.That(PureWorkoutHistoryJson.Deserialize(HistoryV1).Single().Plan, Is.Null);
    }

    [Test]
    public void History_OldSnapshotWithRemovedTechnique_IsPreservedAndUsesUnknownTechniqueHandling()
    {
        var oldPlanJson = PureWorkoutPlanJson.Serialize(WorkoutPlanFixtures.CalledWorkout())
            .Replace("\"id\": \"jab\"", "\"id\": \"step-back\"", StringComparison.Ordinal);
        Assert.That(oldPlanJson, Does.Contain("\"id\": \"step-back\""));
        var history = "{\"schemaVersion\":1,\"entries\":[{\"id\":\"h1\",\"completedAtMs\":1794398400000,\"sport\":\"boxing\",\"objective\":\"technique\",\"durationMs\":60000,\"status\":\"completed\",\"workoutPlanId\":\"w1\",\"paceAdjustments\":[],\"plan\":" + oldPlanJson + "}]}";
        var restored = PureWorkoutHistoryJson.Deserialize(history).Single();
        var issues = new SequenceValidator(TransitionMatrix.Create(TechniqueCatalog.Default, SportRuleset.Boxing))
            .Validate(restored.Plan!.Rounds[0].Drills[0].Techniques.Select(call => call.TechniqueId), TechniqueCatalog.Default).Issues;

        Assert.Multiple(() =>
        {
            Assert.That(restored.Plan!.Rounds[0].Drills[0].Techniques[0].TechniqueId, Is.EqualTo("step-back"));
            Assert.That(issues, Does.Contain(new SequenceIssue(0, "step-back", SequenceIssueKind.UnknownTechnique)));
        });
    }

    [Test]
    public void History_StartedButUnfinishedEntry_RoundTripsAndLegacyEntryDefaultsToFinalized()
    {
        var plain = UserDataFixtures.History("h1");
        var started = new WorkoutHistoryEntry(plain.Id, plain.CompletedAt, plain.Sport, plain.Objective, plain.Duration, plain.Status,
            plain.PaceAdjustments, plain.WorkoutPlanId, plain.FinalPacePercent, plain.Plan, isFinalized: false);

        var restored = PureWorkoutHistoryJson.Deserialize(PureWorkoutHistoryJson.Serialize([started])).Single();

        Assert.That(restored, Is.EqualTo(started));
        Assert.That(restored.IsFinalized, Is.False);
        Assert.That(PureWorkoutHistoryJson.Deserialize(HistoryV1).Single().IsFinalized, Is.True);
    }

    [Test]
    public void History_UnsupportedPlanSnapshot_DoesNotInvalidateTheSessionRecord()
    {
        const string history = """{"schemaVersion":1,"entries":[{"id":"h1","completedAtMs":1794398400000,"sport":"boxing","objective":"technique","durationMs":60000,"status":"completed","workoutPlanId":"w1","paceAdjustments":[],"plan":{"schemaVersion":99}}]}""";

        var restored = PureWorkoutHistoryJson.Deserialize(history).Single();

        Assert.That(restored.Id, Is.EqualTo("h1"));
        Assert.That(restored.Plan, Is.Null);
        Assert.That(restored.UnreadablePlanJson, Is.EqualTo("{\"schemaVersion\":99}"));
        using var serialized = System.Text.Json.JsonDocument.Parse(PureWorkoutHistoryJson.Serialize([restored]));
        Assert.That(serialized.RootElement.GetProperty("entries")[0].GetProperty("plan").GetProperty("schemaVersion").GetInt32(), Is.EqualTo(99));
    }

    [Test]
    public void History_MoreThanOneHundredSnapshots_RoundTripWithoutLosingPlans()
    {
        var plan = WorkoutPlanFixtures.CalledWorkout();
        var entries = Enumerable.Range(0, 102)
            .Select(index => new WorkoutHistoryEntry($"h{index}", UserDataFixtures.Noon.AddMinutes(index), plan.Sport, plan.Objective,
                TimeSpan.FromMinutes(1), WorkoutCompletionStatus.Completed, workoutPlanId: plan.Id, plan: plan))
            .ToArray();

        var restored = PureWorkoutHistoryJson.Deserialize(PureWorkoutHistoryJson.Serialize(entries));

        Assert.That(restored, Is.EqualTo(entries));
        Assert.That(restored.All(entry => entry.Plan == plan), Is.True);
    }

    [Test]
    public void History_Empty_RoundTrips()
    {
        Assert.That(PureWorkoutHistoryJson.Deserialize(PureWorkoutHistoryJson.Serialize([])), Is.Empty);
    }

    [Test]
    public void Favorites_RoundTrip_RestoresExactPlan()
    {
        var original = new[] { UserDataFixtures.Favorite("f1"), UserDataFixtures.Favorite("f2", UserDataFixtures.Noon.AddDays(-1), name: null) };

        var roundTripped = PureFavoriteWorkoutsJson.Deserialize(PureFavoriteWorkoutsJson.Serialize(original));

        Assert.That(roundTripped.Select(f => f.Plan), Is.EqualTo(original.Select(f => f.Plan)));
        Assert.That(roundTripped.Select(f => (f.Id, f.SavedAt, f.Name)), Is.EqualTo(original.Select(f => (f.Id, f.SavedAt, f.Name))));
        Assert.That(PureFavoriteWorkoutsJson.Serialize(original), Does.Contain("\"schemaVersion\": 1"));
    }

    [Test]
    public void Favorites_EmbeddedPlan_IsTheStandaloneWorkoutPlanDocument()
    {
        var favorite = UserDataFixtures.Favorite();
        var json = PureFavoriteWorkoutsJson.Serialize([favorite]);

        // Reading the plan back through the plan serializer's own contract proves the favourite holds the full plan, not a seed.
        using var document = System.Text.Json.JsonDocument.Parse(json);
        var plan = document.RootElement.GetProperty("favorites")[0].GetProperty("plan").GetRawText();
        Assert.That(PureWorkoutPlanJson.Deserialize(plan), Is.EqualTo(favorite.Plan));
    }

    [TestCase("""{ "preferences": { } }""", UserDataStoreError.MissingSchemaVersion)]
    [TestCase("""{ "schemaVersion": 99 }""", UserDataStoreError.UnsupportedSchemaVersion)]
    [TestCase("""{ "schemaVersion": 0 }""", UserDataStoreError.UnsupportedSchemaVersion)]
    [TestCase("{ not json", UserDataStoreError.Malformed)]
    [TestCase("null", UserDataStoreError.Malformed)]
    [TestCase("""{ "schemaVersion": "one" }""", UserDataStoreError.Malformed)]
    public void AllReaders_RejectBadEnvelope(string json, UserDataStoreError expected)
    {
        foreach (var read in new Action<string>[]
        {
            j => PureUserPreferencesJson.Deserialize(j),
            j => PureWorkoutHistoryJson.Deserialize(j),
            j => PureFavoriteWorkoutsJson.Deserialize(j),
        })
        {
            Assert.That(Assert.Throws<UserDataStoreException>(() => read(json))!.Error, Is.EqualTo(expected));
        }
    }

    [Test]
    public void Preferences_InvalidContent_IsReported()
    {
        AssertInvalid(() => PureUserPreferencesJson.Deserialize("""{ "schemaVersion": 1 }"""));
        AssertInvalid(() => PureUserPreferencesJson.Deserialize(PreferencesV1.Replace("muayThai", "wrestling")));
        AssertInvalid(() => PureUserPreferencesJson.Deserialize("""{ "schemaVersion": 1, "preferences": { "sport": "boxing", "trainingMode": "heavyBag" } }"""));
        AssertInvalid(() => PureUserPreferencesJson.Deserialize(PreferencesV1.Replace("\"bag\"", "\" \"")));
        AssertInvalid(() => PureUserPreferencesJson.Deserialize(PreferencesV1.Replace("\"bag\"", "null")));
    }

    [Test]
    public void History_InvalidContent_IsReported()
    {
        AssertInvalid(() => PureWorkoutHistoryJson.Deserialize("""{ "schemaVersion": 1 }"""));
        AssertInvalid(() => PureWorkoutHistoryJson.Deserialize("""{ "schemaVersion": 1, "entries": [ null ] }"""));
        AssertInvalid(() => PureWorkoutHistoryJson.Deserialize(HistoryV1.Replace("\"completed\"", "\"abandoned\"")));
        AssertInvalid(() => PureWorkoutHistoryJson.Deserialize(HistoryV1.Replace("\"id\": \"h1\"", "\"id\": \"\"")));
        AssertInvalid(() => PureWorkoutHistoryJson.Deserialize(HistoryV1.Replace("1260000", "-5")));
        AssertInvalid(() => PureWorkoutHistoryJson.Deserialize(HistoryV1.Replace("1260000", "999999999999")));
        AssertInvalid(() => PureWorkoutHistoryJson.Deserialize(HistoryV1.Replace("\"pacePercent\": 80", "\"pacePercent\": 5")));
        AssertInvalid(() => PureWorkoutHistoryJson.Deserialize(HistoryV1.Replace("\"offsetMs\": 600000", "\"offsetMs\": 1260001")));
        AssertInvalid(() => PureWorkoutHistoryJson.Deserialize(HistoryV1.Replace("\"offsetMs\": 95000", "\"offsetMs\": 700000")));
        AssertInvalid(() => PureWorkoutHistoryJson.Deserialize(HistoryV1.Replace("1794398400000", "9223372036854775807")));
        AssertInvalid(() => PureWorkoutHistoryJson.Deserialize(HistoryV1.Replace("\"durationMs\": 1260000,", "")));
    }

    [Test]
    public void Favorites_InvalidContent_IsReported()
    {
        AssertInvalid(() => PureFavoriteWorkoutsJson.Deserialize("""{ "schemaVersion": 1, "favorites": [ { "id": "f", "savedAtMs": 1 } ] }"""));
        AssertInvalid(() => PureFavoriteWorkoutsJson.Deserialize("""{ "schemaVersion": 1, "favorites": [ { "id": "f", "savedAtMs": 1, "plan": { "schemaVersion": 1, "workout": { } } } ] }"""));
    }

    [Test]
    public void Favorites_EmbeddedPlanOfUnsupportedVersion_IsReportedAsUnsupported()
    {
        var json = """{ "schemaVersion": 1, "favorites": [ { "id": "f", "savedAtMs": 1, "plan": { "schemaVersion": 9 } } ] }""";

        Assert.That(Assert.Throws<UserDataStoreException>(() => PureFavoriteWorkoutsJson.Deserialize(json))!.Error, Is.EqualTo(UserDataStoreError.UnsupportedSchemaVersion));
    }

    [Test]
    public void Favorites_EmbeddedPlanOfNewerVersionWithAnotherShape_IsReportedAsUnsupportedNotMalformed()
    {
        var json = """{ "schemaVersion": 1, "favorites": [ { "id": "f", "savedAtMs": 1, "plan": { "schemaVersion": 2, "workout": [ 1, 2 ], "blocks": { "a": 1 } } } ] }""";

        Assert.That(Assert.Throws<UserDataStoreException>(() => PureFavoriteWorkoutsJson.Deserialize(json))!.Error, Is.EqualTo(UserDataStoreError.UnsupportedSchemaVersion));
    }

    [Test]
    public void Favorites_EmbeddedPlanWithoutVersion_IsReportedAsInvalidContent()
    {
        var json = """{ "schemaVersion": 1, "favorites": [ { "id": "f", "savedAtMs": 1, "plan": { "workout": {} } } ] }""";

        Assert.That(Assert.Throws<UserDataStoreException>(() => PureFavoriteWorkoutsJson.Deserialize(json))!.Error, Is.EqualTo(UserDataStoreError.InvalidContent));
    }

    [Test]
    public void Collections_UpsertHistory_ReplacesSameIdAndOrdersNewestFirst()
    {
        var older = UserDataFixtures.History("a", UserDataFixtures.Noon.AddDays(-1));
        var newer = UserDataFixtures.History("b", UserDataFixtures.Noon);
        var replacement = UserDataFixtures.History("a", UserDataFixtures.Noon.AddHours(1), WorkoutCompletionStatus.EndedEarly);

        var result = PureUserDataCollections.UpsertHistory(PureUserDataCollections.UpsertHistory([], older), newer);
        Assert.That(result.Select(e => e.Id), Is.EqualTo(new[] { "b", "a" }));

        result = PureUserDataCollections.UpsertHistory(result, replacement);
        Assert.That(result.Select(e => e.Id), Is.EqualTo(new[] { "a", "b" }));
        Assert.That(result[0].Status, Is.EqualTo(WorkoutCompletionStatus.EndedEarly));
    }

    [Test]
    public void Collections_HistoryTies_AreBrokenById()
    {
        var result = PureUserDataCollections.OrderHistory([UserDataFixtures.History("b"), UserDataFixtures.History("a")]);

        Assert.That(result.Select(e => e.Id), Is.EqualTo(new[] { "a", "b" }));
    }

    [Test]
    public void Collections_Favorites_UpsertAndRemove()
    {
        var f1 = UserDataFixtures.Favorite("f1", UserDataFixtures.Noon.AddDays(-2));
        var f2 = UserDataFixtures.Favorite("f2", UserDataFixtures.Noon);

        var all = PureUserDataCollections.UpsertFavorite(PureUserDataCollections.UpsertFavorite([], f1), f2);
        Assert.That(all.Select(f => f.Id), Is.EqualTo(new[] { "f2", "f1" }));

        var renamed = UserDataFixtures.Favorite("f1", UserDataFixtures.Noon.AddDays(-2), "Renamed");
        all = PureUserDataCollections.UpsertFavorite(all, renamed);
        Assert.That(all, Has.Count.EqualTo(2));
        Assert.That(all.Single(f => f.Id == "f1").Name, Is.EqualTo("Renamed"));

        Assert.That(PureUserDataCollections.RemoveFavorite(all, "f2").Select(f => f.Id), Is.EqualTo(new[] { "f1" }));
        Assert.That(PureUserDataCollections.RemoveFavorite(all, "zzz"), Has.Count.EqualTo(2));
    }

    private static void AssertInvalid(TestDelegate read) =>
        Assert.That(Assert.Throws<UserDataStoreException>(read)!.Error, Is.EqualTo(UserDataStoreError.InvalidContent));
}
