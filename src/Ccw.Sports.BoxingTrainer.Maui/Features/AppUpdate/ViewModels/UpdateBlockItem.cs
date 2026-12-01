using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.AppUpdate.ViewModels;

/// <summary>One building block of a release's notes as the pop-up draws it: exactly one of the flags is true and the matching fields are filled. Made from a Domain <see cref="ReleaseNoteBlock"/> so the XAML needs no template selector.</summary>
public sealed class UpdateBlockItem
{
    private UpdateBlockItem()
    {
    }

    /// <summary>A heading.</summary>
    public bool IsHeading { get; private init; }

    /// <summary>A paragraph.</summary>
    public bool IsParagraph { get; private init; }

    /// <summary>A bulleted list.</summary>
    public bool IsBullets { get; private init; }

    /// <summary>An image.</summary>
    public bool IsImage { get; private init; }

    /// <summary>The heading or paragraph text, or the image's description for people who cannot see it.</summary>
    public string Text { get; private init; } = string.Empty;

    /// <summary>The bullets, each with its bullet sign, for a list.</summary>
    public IReadOnlyList<string> Bullets { get; private init; } = [];

    /// <summary>Where to download the image, for an image.</summary>
    public Uri? ImageSource { get; private init; }

    /// <summary>Maps a block of the release notes to what the pop-up draws.</summary>
    public static UpdateBlockItem From(ReleaseNoteBlock block) => block switch
    {
        HeadingBlock heading => new UpdateBlockItem { IsHeading = true, Text = heading.Text },
        ParagraphBlock paragraph => new UpdateBlockItem { IsParagraph = true, Text = paragraph.Text },
        BulletsBlock bullets => new UpdateBlockItem { IsBullets = true, Bullets = bullets.Items.Select(item => "•  " + item).ToList() },
        ImageBlock image => new UpdateBlockItem { IsImage = true, ImageSource = image.Source, Text = image.Alt },
        _ => new UpdateBlockItem()
    };
}
