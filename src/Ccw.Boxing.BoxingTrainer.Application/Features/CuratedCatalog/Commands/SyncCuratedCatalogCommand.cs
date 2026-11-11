namespace Ccw.Boxing.BoxingTrainer.Application.Features.CuratedCatalog.Commands;

/// <summary>Downloads the remote curated catalog and caches new or updated workouts. Handled by <c>CuratedCatalogService</c>; meant to run in a background task at launch.</summary>
public sealed record SyncCuratedCatalogCommand;
