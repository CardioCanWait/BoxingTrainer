namespace Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;

/// <summary>
/// One line of the release index the release notes service publishes for one app in one language: a released version, its date, and an optional Android store version code.
/// The update check uses the version code to limit Android changelogs to releases available from the user's store; the content of a version is loaded separately (<see cref="AppRelease"/>).
/// </summary>
public sealed record ReleaseSummary(AppVersion Version, DateOnly ReleasedAt, long? AndroidVersionCode = null);

/// <summary>
/// The list of released versions of the app in the language that was actually served (<see cref="Language"/>, which is English when the device language has no notes),
/// <see cref="Releases"/> newest first and <see cref="LatestVersion"/> as the service names it. Returned by <c>IReleaseNotesPort</c>; the same value is handed
/// back to the port to load the content of a version, so the port knows which language folder to read it from.
/// </summary>
public sealed record ReleaseIndex(string Language, AppVersion LatestVersion, IReadOnlyList<ReleaseSummary> Releases);

/// <summary>One building block of the notes of a release: a heading, a paragraph, a list of bullets or an image. The pop-up renders the blocks in order.</summary>
public abstract record ReleaseNoteBlock;

/// <summary>A short heading that opens a group of notes.</summary>
public sealed record HeadingBlock(string Text) : ReleaseNoteBlock;

/// <summary>A paragraph of plain text.</summary>
public sealed record ParagraphBlock(string Text) : ReleaseNoteBlock;

/// <summary>A bulleted list of plain-text items.</summary>
public sealed record BulletsBlock(IReadOnlyList<string> Items) : ReleaseNoteBlock;

/// <summary>An image of the release notes: where to download it (<see cref="Source"/>, resolved by the adapter) and the text that describes it for people who cannot see it.</summary>
public sealed record ImageBlock(Uri Source, string Alt) : ReleaseNoteBlock;

/// <summary>The release notes of one version in one language: its title, date and content blocks. Loaded by <c>IReleaseNotesPort</c> and shown by the update pop-up.</summary>
public sealed record AppRelease(AppVersion Version, DateOnly ReleasedAt, string Title, IReadOnlyList<ReleaseNoteBlock> Blocks);

/// <summary>
/// The answer to "is there a newer version of the app, and what changed": the <see cref="Installed"/> version, the <see cref="Latest"/> released version, and the notes of the
/// versions released after the installed one (<see cref="Releases"/>, newest first). A version whose notes could not be loaded is missing from
/// <see cref="Releases"/>, so the update is still reported (the badge and the store button work) with fewer notes. <see cref="PopupDue"/> says whether the pop-up should be
/// shown now: false when the user already dismissed this version (or a newer one), unless <see cref="IsRequired"/> is true; the badge is shown whenever an update exists, whatever <see cref="PopupDue"/> says.
/// </summary>
public sealed record AvailableUpdate(AppVersion Installed, AppVersion Latest, IReadOnlyList<AppRelease> Releases, bool PopupDue, bool IsRequired);
