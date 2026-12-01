using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.AppUpdate.Infrastructure;
using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;
using Ccw.Foundation.WhatsNew.Feed;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.AppUpdate;

/// <summary>Verifies that the release notes adapter translates the shared feed's index, releases and blocks into the app's types and passes "no answer" on.</summary>
[TestFixture]
public sealed class ReleaseNotesAdapterTests
{
    private static readonly DateOnly Released = new(2026, 11, 24);

    [Test]
    public async Task The_index_is_translated_with_every_release_and_its_version_code()
    {
        var feed = Substitute.For<IReleaseNotesFeed>();
        feed.GetIndexAsync("pl-PL", Arg.Any<CancellationToken>()).Returns(new ReleaseFeedIndex(
            "en", new ReleaseVersion(2, 1, 0), [new FeedReleaseSummary(new ReleaseVersion(2, 1, 0), Released, 42), new FeedReleaseSummary(new ReleaseVersion(2, 0, 0), Released)]));

        var index = await new ReleaseNotesAdapter(feed).GetIndexAsync("pl-PL");

        Assert.Multiple(() =>
        {
            Assert.That(index!.Language, Is.EqualTo("en"));
            Assert.That(index.LatestVersion, Is.EqualTo(new AppVersion(2, 1, 0)));
            Assert.That(index.Releases, Is.EqualTo(new[] { new ReleaseSummary(new AppVersion(2, 1, 0), Released, 42), new ReleaseSummary(new AppVersion(2, 0, 0), Released) }));
        });
    }

    [Test]
    public async Task A_release_is_requested_in_the_served_language_and_its_blocks_are_translated_in_order()
    {
        var feed = Substitute.For<IReleaseNotesFeed>();
        var image = new Uri("https://notes.example/apps/sample/media/2.1.0/a.png");
        feed.GetReleaseAsync("en", new ReleaseVersion(2, 1, 0), Arg.Any<CancellationToken>()).Returns(new FeedRelease(
            new ReleaseVersion(2, 1, 0), Released, "Title",
            [new ReleaseHeadingBlock("Head"), new ReleaseParagraphBlock("Text"), new ReleaseBulletsBlock(["One"]), new ReleaseImageBlock(image, "Alt")]));
        var index = new ReleaseIndex("en", new AppVersion(2, 1, 0), []);

        var release = await new ReleaseNotesAdapter(feed).GetReleaseAsync(index, new AppVersion(2, 1, 0));

        Assert.Multiple(() =>
        {
            Assert.That(release!.Version, Is.EqualTo(new AppVersion(2, 1, 0)));
            Assert.That(release.Title, Is.EqualTo("Title"));
            Assert.That(release.Blocks.Select(block => block.GetType()), Is.EqualTo(new[] { typeof(HeadingBlock), typeof(ParagraphBlock), typeof(BulletsBlock), typeof(ImageBlock) }));
            Assert.That(((BulletsBlock)release.Blocks[2]).Items, Is.EqualTo(new[] { "One" }));
            Assert.That(release.Blocks[3], Is.EqualTo(new ImageBlock(image, "Alt")));
        });
    }

    [Test]
    public async Task No_answer_from_the_feed_stays_no_answer()
    {
        var adapter = new ReleaseNotesAdapter(Substitute.For<IReleaseNotesFeed>());

        Assert.That(await adapter.GetIndexAsync("en"), Is.Null);
        Assert.That(await adapter.GetReleaseAsync(new ReleaseIndex("en", new AppVersion(1, 0, 0), []), new AppVersion(1, 0, 0)), Is.Null);
    }
}
