using System.Text;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

/// <summary>Builds a curated catalog service whose cache holds one downloaded workout, as after a successful sync.</summary>
internal static class TestSyncedCuratedCatalog
{
    /// <summary>Syncs the one-workout catalog and returns the service.</summary>
    public static async Task<CuratedCatalogService> CreateAsync()
    {
        var source = new FakeCatalogSource();
        var curated = new CuratedCatalogService(source, new InMemoryCuratedCache());
        var bytes = CuratedCatalogFixtures.WorkoutBytes();
        var entry = CuratedCatalogFixtures.EntryFor(bytes, "w1", 1, "workouts/w1-v1.json");
        source.Files[entry.Path] = bytes;
        source.Catalog = Encoding.UTF8.GetBytes(PureCuratedCatalogJson.Serialize(new CuratedCatalogManifest(1, [entry])));
        await curated.Handle(new SyncCuratedCatalogCommand());
        return curated;
    }
}
