using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Foundation.WhatsNew.Feed;

namespace Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.AppUpdate.Infrastructure;

/// <summary>
/// Implements <see cref="IReleaseNotesPort"/> over Foundation's shared release-notes feed (<see cref="IReleaseNotesFeed"/>), which the composition root
/// configures with this app's folder. The feed picks the language folder (English when there is none), checks and caches what it downloads and decides what
/// counts as "no answer"; this adapter only translates its types into the app's own, so the update check and the What's new history read the same source.
/// </summary>
public sealed class ReleaseNotesAdapter(IReleaseNotesFeed feed) : IReleaseNotesPort
{
    /// <inheritdoc />
    public async Task<ReleaseIndex?> GetIndexAsync(string language, CancellationToken cancellationToken = default)
    {
        var index = await feed.GetIndexAsync(language, cancellationToken);
        return index is null
            ? null
            : new ReleaseIndex(
                index.Language,
                ToAppVersion(index.LatestVersion),
                index.Releases.Select(release => new ReleaseSummary(ToAppVersion(release.Version), release.ReleasedAt, release.AndroidVersionCode)).ToList());
    }

    /// <inheritdoc />
    public async Task<AppRelease?> GetReleaseAsync(ReleaseIndex index, AppVersion version, CancellationToken cancellationToken = default)
    {
        var release = await feed.GetReleaseAsync(index.Language, new ReleaseVersion(version.Major, version.Minor, version.Patch), cancellationToken);
        return release is null
            ? null
            : new AppRelease(ToAppVersion(release.Version), release.ReleasedAt, release.Title, release.Blocks.Select(ToBlock).ToList());
    }

    private static AppVersion ToAppVersion(ReleaseVersion version) => new(version.Major, version.Minor, version.Patch);

    private static ReleaseNoteBlock ToBlock(ReleaseBlock block) => block switch
    {
        ReleaseHeadingBlock heading => new HeadingBlock(heading.Text),
        ReleaseParagraphBlock paragraph => new ParagraphBlock(paragraph.Text),
        ReleaseBulletsBlock bullets => new BulletsBlock(bullets.Items),
        ReleaseImageBlock image => new ImageBlock(image.Source, image.Alt),
        _ => throw new NotSupportedException($"Unknown release notes block {block.GetType().Name}.")
    };
}
