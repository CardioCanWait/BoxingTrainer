using System.Globalization;
using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.AppUpdate.ViewModels;

/// <summary>One released version in the pop-up: its heading ("Version 1.31.0"), its date, its title and its notes.</summary>
public sealed class UpdateReleaseItem(AppRelease release)
{
    /// <summary>The localized "Version x.y.z" heading.</summary>
    public string Heading { get; } = string.Format(CultureInfo.CurrentCulture, AppResources.UpdateVersionHeading, release.Version);

    /// <summary>The release date in the user's date format.</summary>
    public string Date { get; } = release.ReleasedAt.ToString("d", CultureInfo.CurrentCulture);

    /// <summary>The title of the release.</summary>
    public string Title { get; } = release.Title;

    /// <summary>The notes in order.</summary>
    public IReadOnlyList<UpdateBlockItem> Blocks { get; } = release.Blocks.Select(UpdateBlockItem.From).ToList();
}
