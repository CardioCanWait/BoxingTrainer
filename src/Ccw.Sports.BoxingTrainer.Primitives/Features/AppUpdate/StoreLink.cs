namespace Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;

/// <summary>
/// One way of opening the app's store listing on Android: the <paramref name="Link"/> to view and, for a store app's own link, the <paramref name="StorePackage"/> the intent is restricted to, so exactly
/// that store opens (no chooser between several store apps that answer the same link). The package is null for a web page, which any browser may open.
/// </summary>
public sealed record StoreLink(Uri Link, string? StorePackage);
