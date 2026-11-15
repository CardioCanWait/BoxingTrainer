using System.Text.Json;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Widgets;

/// <summary>Pins the neutral sample widget data: the live state advances predictably, survives its JSON form, and the preview sample is deterministic and separate from live state.</summary>
[TestFixture]
public sealed class PureSampleWidgetSnapshotTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 10, 12, 0, 0, TimeSpan.Zero);

    [Test]
    public void First_StartsTheCounterAtOneAtTheGivenMoment()
    {
        var snapshot = PureSampleWidgetSnapshot.Next(null, Now);

        Assert.That(snapshot.PayloadVersion, Is.EqualTo(PureSampleWidgetSnapshot.CurrentVersion));
        Assert.That(snapshot.RefreshCount, Is.EqualTo(1));
        Assert.That(snapshot.ObservationUnixSeconds, Is.EqualTo(Now.ToUnixTimeSeconds()));
    }

    [Test]
    public void Next_IncrementsTheCounterAndMovesTheTimestamp()
    {
        var first = PureSampleWidgetSnapshot.Next(null, Now);

        var second = PureSampleWidgetSnapshot.Next(first, Now.AddMinutes(5));

        Assert.That(second.RefreshCount, Is.EqualTo(2));
        Assert.That(second.ObservationUnixSeconds, Is.EqualTo(first.ObservationUnixSeconds + 300));
    }

    [Test]
    public void Snapshot_SurvivesTheJsonRoundTripWithStableFieldNames()
    {
        var snapshot = PureSampleWidgetSnapshot.Next(null, Now);

        var json = PureSampleWidgetSnapshot.Serialize(snapshot);
        using var document = JsonDocument.Parse(json);

        Assert.That(document.RootElement.TryGetProperty("payloadVersion", out _), Is.True);
        Assert.That(document.RootElement.TryGetProperty("observationUnixSeconds", out _), Is.True);
        Assert.That(document.RootElement.TryGetProperty("refreshCount", out _), Is.True);
        Assert.That(PureSampleWidgetSnapshot.TryDeserialize(json), Is.EqualTo(snapshot));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("{broken")]
    [TestCase("[]")]
    [TestCase("{\"payloadVersion\":99,\"observationUnixSeconds\":1,\"refreshCount\":1}")]
    [TestCase("{\"payloadVersion\":1,\"observationUnixSeconds\":-1,\"refreshCount\":1}")]
    [TestCase("{\"payloadVersion\":1,\"observationUnixSeconds\":1,\"refreshCount\":-3}")]
    public void TryDeserialize_RejectsMissingBrokenFutureOrOutOfRangeData(string? json) =>
        Assert.That(PureSampleWidgetSnapshot.TryDeserialize(json), Is.Null);

    [Test]
    public void PreviewSample_IsDeterministicValidAndNotTheLiveState()
    {
        var first = PureWidgetPreviewSample.SampleSnapshot(Now);
        var second = PureWidgetPreviewSample.SampleSnapshot(Now);

        Assert.That(first, Is.EqualTo(second));
        Assert.That(first.RefreshCount, Is.EqualTo(PureWidgetPreviewSample.RefreshCount));
        Assert.That(PureSampleWidgetSnapshot.TryDeserialize(PureSampleWidgetSnapshot.Serialize(first)), Is.EqualTo(first));
    }

    [Test]
    public void ThePreviewMomentIsFixedSoRegeneratedImagesDoNotEmbedTheTimeOfTheRun()
    {
        Assert.That(PureWidgetPreviewSample.PreviewMoment, Is.EqualTo(new DateTimeOffset(2026, 1, 15, 9, 41, 0, TimeSpan.Zero)));
        Assert.That(PureWidgetPreviewSample.SampleSnapshot(PureWidgetPreviewSample.PreviewMoment).ObservationUnixSeconds, Is.EqualTo(PureWidgetPreviewSample.PreviewMomentUnixSeconds));
    }

    [Test]
    public void SourceRevision_IsTheObservationTimeSoARefreshAlwaysSupersedesTheOlderOne()
    {
        var older = PureSampleWidgetSnapshot.Next(null, Now);
        var newer = PureSampleWidgetSnapshot.Next(older, Now.AddSeconds(1));

        Assert.That(PureSampleWidgetSnapshot.CalculateSourceRevision(older), Is.EqualTo(Now.ToUnixTimeSeconds()));
        Assert.That(PureSampleWidgetSnapshot.CalculateSourceRevision(newer), Is.GreaterThan(PureSampleWidgetSnapshot.CalculateSourceRevision(older)));
    }

    [Test]
    public void ValidateEnvelope_AcceptsAConsistentEnvelope()
    {
        var snapshot = PureSampleWidgetSnapshot.Next(null, Now);

        Assert.That(PureSampleWidgetSnapshot.ValidateEnvelope(snapshot, PureSampleWidgetSnapshot.CalculateSourceRevision(snapshot), Now, Now), Is.True);
        Assert.That(PureSampleWidgetSnapshot.ValidateEnvelope(snapshot, PureSampleWidgetSnapshot.CalculateSourceRevision(snapshot), Now.AddSeconds(5), Now.AddSeconds(9)), Is.True);
    }

    [Test]
    public void ValidateEnvelope_RejectsAWrongRevisionOrTimestampsOutOfOrder()
    {
        var snapshot = PureSampleWidgetSnapshot.Next(null, Now);
        var revision = PureSampleWidgetSnapshot.CalculateSourceRevision(snapshot);

        Assert.That(PureSampleWidgetSnapshot.ValidateEnvelope(snapshot, revision + 1, Now, Now), Is.False, "revision must be derived from the payload");
        Assert.That(PureSampleWidgetSnapshot.ValidateEnvelope(snapshot, revision, Now.AddSeconds(-1), Now), Is.False, "fetched before observed");
        Assert.That(PureSampleWidgetSnapshot.ValidateEnvelope(snapshot, revision, Now.AddSeconds(2), Now.AddSeconds(1)), Is.False, "published before fetched");
    }

    [Test]
    public void Validate_RejectsAPayloadWithoutAPositiveCounter() =>
        Assert.That(PureSampleWidgetSnapshot.Validate(new SampleWidgetSnapshot(PureSampleWidgetSnapshot.CurrentVersion, 1, 0)), Is.False);

    /// <summary>The Swift extension decodes and validates the same documents; both sides read these vectors, so a rule change fails in whichever language was not updated.</summary>
    [Test]
    public void SharedVectors_AreJudgedAsTheFixtureSays()
    {
        var root = TestContext.CurrentContext.TestDirectory;
        while (!File.Exists(Path.Combine(root, "Ccw.Sports.BoxingTrainer.sln")))
            root = Directory.GetParent(root)?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "tests", "Fixtures", "Widgets", "sample-snapshot-vectors.json")));

        foreach (var vector in document.RootElement.GetProperty("vectors").EnumerateArray())
        {
            var json = vector.GetProperty("json").GetRawText();
            var accepted = PureSampleWidgetSnapshot.TryDeserialize(json) is not null;

            Assert.That(accepted, Is.EqualTo(vector.GetProperty("valid").GetBoolean()), vector.GetProperty("name").GetString());
        }
    }
}
