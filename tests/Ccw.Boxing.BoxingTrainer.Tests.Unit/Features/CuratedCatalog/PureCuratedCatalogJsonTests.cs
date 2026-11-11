using Ccw.Boxing.BoxingTrainer.Primitives.Features.CuratedCatalog;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;

[TestFixture]
public sealed class PureCuratedCatalogJsonTests
{
    private static readonly string Hash = new('a', 64);

    [Test]
    public void RoundTrip_PreservesEntriesInOrder()
    {
        var catalog = new CuratedCatalogManifest(7, [
            new CuratedCatalogEntry("w1", 2, "workouts/w1.json", Hash, 100),
            new CuratedCatalogEntry("w2", 1, "workouts/w2.json", Hash, 200)]);

        var read = PureCuratedCatalogJson.Deserialize(PureCuratedCatalogJson.Serialize(catalog));

        Assert.That(read.CatalogVersion, Is.EqualTo(7));
        Assert.That(read.Entries, Is.EqualTo(catalog.Entries));
    }

    [Test]
    public void Deserialize_ReadsGoldenV1AndIgnoresUnknownProperties()
    {
        var json = $$"""
            {"schemaVersion":1,"catalogVersion":4,"future":true,"workouts":[{"id":"w1","version":3,"path":"workouts/w1.json","sha256":"{{Hash}}","sizeBytes":10,"extra":1}]}
            """;

        var entry = PureCuratedCatalogJson.Deserialize(json).Entries.Single();

        Assert.That((entry.Id, entry.Version, entry.Path, entry.SizeBytes), Is.EqualTo(("w1", 3, "workouts/w1.json", 10L)));
    }

    [TestCase("""{"workouts":[]}""", CuratedCatalogError.MissingSchemaVersion)]
    [TestCase("""{"schemaVersion":2,"catalogVersion":1,"workouts":[]}""", CuratedCatalogError.UnsupportedSchemaVersion)]
    [TestCase("not json", CuratedCatalogError.Malformed)]
    [TestCase("""{"schemaVersion":1,"catalogVersion":1}""", CuratedCatalogError.InvalidContent)]
    [TestCase("""{"schemaVersion":1,"workouts":[]}""", CuratedCatalogError.InvalidContent)]
    [TestCase("""{"schemaVersion":1,"catalogVersion":0,"workouts":[]}""", CuratedCatalogError.InvalidContent)]
    [TestCase("""{"schemaVersion":1,"catalogVersion":1,"workouts":[null]}""", CuratedCatalogError.InvalidContent)]
    [TestCase("""{"schemaVersion":1,"catalogVersion":1,"workouts":[{"id":"w1"}]}""", CuratedCatalogError.InvalidContent)]
    public void Deserialize_RejectsBadDocuments(string json, CuratedCatalogError expected)
    {
        var ex = Assert.Throws<CuratedCatalogException>(() => PureCuratedCatalogJson.Deserialize(json));

        Assert.That(ex!.Error, Is.EqualTo(expected));
    }

    [TestCase("/abs.json")]
    [TestCase("../up.json")]
    [TestCase("a/../b.json")]
    [TestCase("a//b.json")]
    [TestCase("https://evil.example/x.json")]
    [TestCase("a\\b.json")]
    [TestCase("a.json?x=1")]
    [TestCase("workouts/%2e%2e/x.json")]
    [TestCase("a b.json")]
    [TestCase("a.txt")]
    [TestCase("")]
    public void Entry_RejectsUnsafePaths(string path)
    {
        var ex = Assert.Throws<CuratedCatalogException>(() => new CuratedCatalogEntry("w1", 1, path, Hash, 10));

        Assert.That(ex!.Error, Is.EqualTo(CuratedCatalogError.InvalidContent));
    }

    [TestCase("../x")]
    [TestCase("a/b")]
    [TestCase("a\\b")]
    [TestCase("a.b")]
    [TestCase("-a")]
    [TestCase("a\nb")]
    [TestCase("")]
    [TestCase("ä")]
    public void Entry_RejectsUnsafeIds(string id)
    {
        var ex = Assert.Throws<CuratedCatalogException>(() => new CuratedCatalogEntry(id, 1, "a.json", Hash, 10));

        Assert.That(ex!.Error, Is.EqualTo(CuratedCatalogError.InvalidContent));
    }

    [Test]
    public void Catalog_RejectsCatalogVersionBelowOne()
    {
        Assert.Throws<CuratedCatalogException>(() => new CuratedCatalogManifest(0, []));
    }

    [TestCase("ABCD")]
    [TestCase("zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz")]
    public void Entry_RejectsBadHash(string hash)
    {
        Assert.Throws<CuratedCatalogException>(() => new CuratedCatalogEntry("w1", 1, "a.json", hash, 10));
    }

    [TestCase(0, 10L)]
    [TestCase(1, 0L)]
    [TestCase(1, CuratedCatalogEntry.MaxSizeBytes + 1L)]
    public void Entry_RejectsBadVersionOrSize(int version, long size)
    {
        Assert.Throws<CuratedCatalogException>(() => new CuratedCatalogEntry("w1", version, "a.json", Hash, size));
    }

    [Test]
    public void Catalog_RejectsDuplicateIds()
    {
        var entry = new CuratedCatalogEntry("w1", 1, "a.json", Hash, 10);

        Assert.Throws<CuratedCatalogException>(() => new CuratedCatalogManifest(1, [entry, entry]));
    }

    [Test]
    public void DeserializeBytes_RejectsInvalidUtf8AsMalformed()
    {
        var ex = Assert.Throws<CuratedCatalogException>(() => PureCuratedCatalogJson.Deserialize([0xFF, 0xFE]));

        Assert.That(ex!.Error, Is.EqualTo(CuratedCatalogError.Malformed));
    }
}
