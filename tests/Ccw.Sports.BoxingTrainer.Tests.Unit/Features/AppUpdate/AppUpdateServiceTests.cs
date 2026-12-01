using Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate.Commands;
using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;
using Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate;
using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.AppUpdate;

/// <summary>
/// Verifies the update check: the notes of every version since the installed one are returned newest first, an up-to-date or unknown installed version gives no update,
/// a service that is down gives no update instead of an exception, a version whose notes cannot be loaded is left out without hiding the update, and the downloads are limited in number and in how many run at once.
/// </summary>
[TestFixture]
public sealed class AppUpdateServiceTests
{
    private static AppVersion V(int minor, int patch = 0) => new(1, minor, patch);

    private static ReleaseSummary Summary(AppVersion version) => new(version, new DateOnly(2026, 1, 1));

    private static ReleaseIndex Index(params AppVersion[] versions) =>
        new("en", versions.Max(), versions.Select(Summary).ToList());

    private static AppRelease Notes(AppVersion version) =>
        new(version, new DateOnly(2026, 1, 1), $"Release {version}", [new ParagraphBlock($"Notes of {version}")]);

    private static AppUpdateService Service(FakeNotes notes, string? installed = "1.2.0", FakeStore? store = null, FakeDismissal? dismissal = null, string requiredVersion = "", RequiredAppUpdateSettings? requiredSettings = null)
    {
        var effectiveStore = store ?? new FakeStore();
        return new(new FakeInstalled(installed), notes, effectiveStore, effectiveStore, dismissal ?? new FakeDismissal(),
            () => requiredSettings ?? new RequiredAppUpdateSettings { RequiredVersion = requiredVersion });
    }

    private static readonly GetAvailableUpdateQuery Query = new("pt-BR");

    [Test]
    public async Task Every_version_since_the_installed_one_is_returned_newest_first_with_its_notes()
    {
        var notes = new FakeNotes(Index(V(0), V(2), V(3), V(10)));

        var update = await Service(notes).Handle(Query, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(update, Is.Not.Null);
            Assert.That(update!.Installed, Is.EqualTo(V(2)));
            Assert.That(update.Latest, Is.EqualTo(V(10)));
            Assert.That(update.Releases.Select(release => release.Version), Is.EqualTo(new[] { V(10), V(3) }));
            Assert.That(notes.RequestedLanguages, Is.EqualTo(new[] { "pt-BR" }));
        });
    }

    [Test]
    public async Task An_up_to_date_app_gets_no_update_and_loads_no_notes()
    {
        var notes = new FakeNotes(Index(V(0), V(2)));

        var update = await Service(notes).Handle(Query, CancellationToken.None);

        Assert.That(update, Is.Null);
        Assert.That(notes.LoadedVersions, Is.Empty);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("garbage")]
    public async Task An_unknown_installed_version_gives_no_update_without_asking_the_service(string? installed)
    {
        var notes = new FakeNotes(Index(V(5)));

        var update = await Service(notes, installed).Handle(Query, CancellationToken.None);

        Assert.That(update, Is.Null);
        Assert.That(notes.RequestedLanguages, Is.Empty);
    }

    [Test]
    public async Task A_service_without_a_usable_answer_gives_no_update()
    {
        Assert.That(await Service(new FakeNotes(null)).Handle(Query, CancellationToken.None), Is.Null);
    }

    [Test]
    public async Task An_unreachable_service_gives_no_update_instead_of_an_exception()
    {
        var notes = new FakeNotes(Index(V(5))) { IndexFailure = new HttpRequestException("offline") };

        Assert.That(await Service(notes).Handle(Query, CancellationToken.None), Is.Null);
    }

    [Test]
    public async Task A_timeout_gives_no_update_but_a_cancellation_by_the_caller_is_not_swallowed()
    {
        var timeout = new FakeNotes(Index(V(5))) { IndexFailure = new TaskCanceledException("timeout") };
        Assert.That(await Service(timeout).Handle(Query, CancellationToken.None), Is.Null);

        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var notes = new FakeNotes(Index(V(5))) { IndexFailure = new OperationCanceledException(cancelled.Token) };
        Assert.ThrowsAsync<OperationCanceledException>(() => Service(notes).Handle(Query, cancelled.Token));
    }

    [Test]
    public async Task A_version_whose_notes_cannot_be_loaded_is_left_out_but_the_update_is_still_reported()
    {
        var notes = new FakeNotes(Index(V(2), V(3), V(4))) { MissingNotes = { V(4) }, FailingNotes = { V(3) } };

        var update = await Service(notes).Handle(Query, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(update!.Latest, Is.EqualTo(V(4)), "the latest version is known from the list even without its notes");
            Assert.That(update.Releases, Is.Empty);
            Assert.That(update.PopupDue, Is.False, "an empty history is not shown, and not remembered as dismissed");
        });
    }

    [Test]
    public async Task The_popup_waits_for_a_complete_history_and_comes_back_once_every_note_loads()
    {
        var dismissal = new FakeDismissal();
        var notes = new FakeNotes(Index(V(2), V(3), V(4))) { FailingNotes = { V(3) } };
        var service = Service(notes, dismissal: dismissal);

        var partial = await service.Handle(Query, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(partial!.Releases.Select(release => release.Version), Is.EqualTo(new[] { V(4) }), "the notes that did load are kept");
            Assert.That(partial.PopupDue, Is.False, "one version is missing: the history is incomplete");
            Assert.That(dismissal.Dismissed, Is.Null, "nothing was shown, so nothing is remembered");
        });

        notes.FailingNotes.Clear();
        var complete = await service.Handle(Query, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(complete!.Releases, Has.Count.EqualTo(2));
            Assert.That(complete.PopupDue, Is.True, "the next check has the whole history");
        });
    }

    [Test]
    public async Task A_user_far_behind_gets_every_version_since_the_installed_one()
    {
        var versions = Enumerable.Range(3, 60).Select(minor => V(minor)).Append(V(2)).ToArray();
        var notes = new FakeNotes(Index(versions));

        var update = await Service(notes).Handle(Query, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(update!.Latest, Is.EqualTo(V(62)));
            Assert.That(update.Releases, Has.Count.EqualTo(60), "all 60 versions after the installed one, not a handful");
            Assert.That(update.Releases[0].Version, Is.EqualTo(V(62)));
            Assert.That(update.Releases[^1].Version, Is.EqualTo(V(3)));
        });
    }

    [Test]
    public async Task Only_a_safety_limit_of_notes_is_downloaded_and_only_a_few_at_a_time()
    {
        var versions = Enumerable.Range(3, 130).Select(minor => V(minor)).Append(V(2)).ToArray();
        var notes = new FakeNotes(Index(versions)) { DownloadDelay = TimeSpan.FromMilliseconds(2) };

        var update = await Service(notes).Handle(Query, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(update!.Latest, Is.EqualTo(V(132)));
            Assert.That(update.Releases, Has.Count.EqualTo(AppUpdateService.MaxReleasesLoaded));
            Assert.That(update.Releases[0].Version, Is.EqualTo(V(132)), "the newest are kept");
            Assert.That(notes.LoadedVersions, Has.Count.EqualTo(AppUpdateService.MaxReleasesLoaded));
            Assert.That(notes.PeakConcurrentDownloads, Is.InRange(1, AppUpdateService.MaxConcurrentDownloads));
        });
    }

    [Test]
    public async Task The_store_command_opens_the_store_and_reports_whether_it_worked()
    {
        var store = new FakeStore { Opens = true };
        var service = Service(new FakeNotes(null), store: store);

        Assert.That(await service.Handle(new OpenStoreListingCommand(), CancellationToken.None), Is.True);

        store.Opens = false;
        Assert.That(await service.Handle(new OpenStoreListingCommand(), CancellationToken.None), Is.False);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Unknown_store_availability_suppresses_optional_and_required_updates(bool required)
    {
        var store = new FakeStore { Availability = null };

        var update = await Service(new FakeNotes(Index(V(2), V(3))), store: store, requiredVersion: required ? "1.3.0" : "")
            .Handle(Query, CancellationToken.None);

        Assert.That(update, Is.Null);
    }

    [Test]
    public async Task A_store_check_failure_suppresses_required_update_without_locking_the_user_out()
    {
        var store = new FakeStore { AvailabilityFailure = new InvalidOperationException("store check unavailable") };

        Assert.That(await Service(new FakeNotes(Index(V(3))), store: store, requiredVersion: "1.3.0").Handle(Query, CancellationToken.None), Is.Null);
    }

    [Test]
    public async Task Android_version_code_caps_notes_and_keeps_unmapped_legacy_entries_below_the_cutoff()
    {
        var releases = new[]
        {
            new ReleaseSummary(V(2), new DateOnly(2026, 1, 1), 100),
            new ReleaseSummary(V(3), new DateOnly(2026, 1, 1), 150),
            new ReleaseSummary(V(4), new DateOnly(2026, 1, 1)),
            new ReleaseSummary(V(5), new DateOnly(2026, 1, 1), 300),
            new ReleaseSummary(V(6), new DateOnly(2026, 1, 1), 301)
        };
        var store = new FakeStore { Availability = new("google", null, 300, 100) };
        var notes = new FakeNotes(new ReleaseIndex("en", V(6), releases));

        var update = await Service(notes, store: store).Handle(Query, CancellationToken.None);

        Assert.That(update!.Releases.Select(release => release.Version), Is.EqualTo(new[] { V(5), V(4), V(3) }));
    }

    [Test]
    public async Task Android_version_code_without_a_mapped_release_suppresses_optional_update_ui()
    {
        var notes = new FakeNotes(new ReleaseIndex("en", V(3), [new ReleaseSummary(V(3), new DateOnly(2026, 1, 1))]));
        var store = new FakeStore { Availability = new("google", null, 300, 100) };

        Assert.That(await Service(notes, store: store).Handle(Query, CancellationToken.None), Is.Null);
    }

    [Test]
    public async Task Samsung_uses_its_own_required_pair_and_ignores_the_global_minimum()
    {
        var store = new FakeStore { Availability = new("samsung", "1.4.0", 400, 100) };
        var settings = new RequiredAppUpdateSettings
        {
            RequiredVersion = "1.5.0",
            RequiredVersionCode = "500",
            SamsungRequiredVersion = "1.3.0",
            SamsungRequiredVersionCode = "300"
        };

        var update = await Service(new FakeNotes(Index(V(2), V(4))), store: store, requiredSettings: settings).Handle(Query, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(update!.IsRequired, Is.True);
            Assert.That(update.Latest, Is.EqualTo(V(4)));
        });
    }

    [Test]
    public async Task A_stale_required_version_code_cannot_override_a_store_version_below_the_required_version()
    {
        var store = new FakeStore { Availability = new("huawei", "1.4.0", 140, 100) };
        var settings = new RequiredAppUpdateSettings { RequiredVersion = "1.5.0", RequiredVersionCode = "140" };

        var update = await Service(new FakeNotes(Index(V(2), V(4))), store: store, requiredSettings: settings).Handle(Query, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(update, Is.Not.Null);
            Assert.That(update!.IsRequired, Is.False, "the store explicitly reports only 1.4.0, below the required 1.5.0");
            Assert.That(update.Latest, Is.EqualTo(V(4)));
        });
    }

    [Test]
    public async Task The_popup_is_due_until_the_latest_version_was_dismissed_and_due_again_for_a_newer_one()
    {
        var dismissal = new FakeDismissal();
        var service = Service(new FakeNotes(Index(V(2), V(3))), dismissal: dismissal);

        Assert.That((await service.Handle(Query, CancellationToken.None))!.PopupDue, Is.True, "nothing dismissed yet");

        service.Handle(new DismissUpdatePopupCommand(V(3)));
        Assert.That(dismissal.Dismissed, Is.EqualTo(V(3)));

        var dismissed = await service.Handle(Query, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(dismissed, Is.Not.Null, "the update itself (and so the badge) stays");
            Assert.That(dismissed!.PopupDue, Is.False);
        });

        var newer = await Service(new FakeNotes(Index(V(2), V(3), V(4))), dismissal: dismissal).Handle(Query, CancellationToken.None);
        Assert.That(newer!.PopupDue, Is.True, "a version newer than the dismissed one is released");
    }

    [Test]
    public async Task A_required_version_forces_the_popup_even_when_the_latest_release_was_dismissed()
    {
        var dismissal = new FakeDismissal();
        dismissal.SetDismissedVersion(V(3));
        var update = await Service(new FakeNotes(Index(V(2), V(3))), dismissal: dismissal, requiredVersion: "1.3.0").Handle(Query, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(update!.IsRequired, Is.True);
            Assert.That(update.PopupDue, Is.True);
            Assert.That(update.Latest, Is.EqualTo(V(3)));
        });
    }

    [Test]
    public async Task A_required_version_does_not_block_an_app_already_at_or_above_the_threshold()
    {
        var notes = new FakeNotes(Index(V(3)));

        var update = await Service(notes, installed: "1.3.0", requiredVersion: "1.3.0").Handle(Query, CancellationToken.None);

        Assert.That(update, Is.Null);
        Assert.That(notes.LoadedVersions, Is.Empty);
    }

    [Test]
    public async Task An_app_at_the_required_version_uses_the_optional_update_flow_for_newer_releases()
    {
        var dismissal = new FakeDismissal();
        dismissal.SetDismissedVersion(V(4));

        var update = await Service(new FakeNotes(Index(V(2), V(3), V(4))), installed: "1.3.0", dismissal: dismissal, requiredVersion: "1.3.0").Handle(Query, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(update!.IsRequired, Is.False);
            Assert.That(update.Latest, Is.EqualTo(V(4)));
            Assert.That(update.PopupDue, Is.False, "the newest optional release was dismissed");
            Assert.That(update.Releases.Select(release => release.Version), Is.EqualTo(new[] { V(4) }));
        });
    }

    [Test]
    public async Task A_required_version_above_the_newest_release_is_used_as_the_required_target()
    {
        var update = await Service(new FakeNotes(Index(V(2), V(3), V(4))), requiredVersion: "1.5.0").Handle(Query, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(update!.IsRequired, Is.True);
            Assert.That(update.Latest, Is.EqualTo(V(5)));
            Assert.That(update.PopupDue, Is.True);
            Assert.That(update.Releases.Select(release => release.Version), Is.EqualTo(new[] { V(4), V(3) }));
        });
    }

    [Test]
    public async Task A_required_version_keeps_the_newest_release_when_it_is_above_the_threshold()
    {
        var update = await Service(new FakeNotes(Index(V(2), V(3), V(4))), requiredVersion: "1.3.0").Handle(Query, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(update!.IsRequired, Is.True);
            Assert.That(update.Latest, Is.EqualTo(V(4)));
            Assert.That(update.Releases.Select(release => release.Version), Is.EqualTo(new[] { V(4), V(3) }));
        });
    }

    [TestCase("")]
    [TestCase("not-a-version")]
    public async Task An_empty_or_invalid_required_version_leaves_the_optional_flow_unchanged(string requiredVersion)
    {
        var dismissal = new FakeDismissal();
        dismissal.SetDismissedVersion(V(3));

        var update = await Service(new FakeNotes(Index(V(2), V(3))), dismissal: dismissal, requiredVersion: requiredVersion).Handle(Query, CancellationToken.None);

        Assert.That(update!.IsRequired, Is.False);
        Assert.That(update.PopupDue, Is.False);
    }

    [Test]
    public async Task A_required_version_still_blocks_when_release_notes_are_unavailable()
    {
        var notes = new FakeNotes(null) { IndexFailure = new HttpRequestException("offline") };

        var update = await Service(notes, requiredVersion: "1.3.0").Handle(Query, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(update, Is.Not.Null);
            Assert.That(update!.IsRequired, Is.True);
            Assert.That(update.PopupDue, Is.True);
            Assert.That(update.Latest, Is.EqualTo(V(3)));
            Assert.That(update.Releases, Is.Empty);
        });
    }

    [Test]
    public async Task A_required_update_remains_blocking_when_release_notes_fail_unexpectedly()
    {
        var notes = new FakeNotes(Index(V(2), V(3), V(4)))
        {
            FailingNotes = { V(4) },
            ReleaseFailure = new IOException("broken response stream")
        };

        var update = await Service(notes, requiredVersion: "1.3.0").Handle(Query, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(update, Is.Not.Null);
            Assert.That(update!.IsRequired, Is.True);
            Assert.That(update.PopupDue, Is.True);
            Assert.That(update.Latest, Is.EqualTo(V(4)));
            Assert.That(update.Releases.Select(release => release.Version), Is.EqualTo(new[] { V(3) }));
        });
    }

    private sealed class FakeDismissal : IUpdateDismissalPort
    {
        public AppVersion? Dismissed { get; private set; }

        public AppVersion? GetDismissedVersion() => Dismissed;

        public void SetDismissedVersion(AppVersion version) => Dismissed = version;
    }

    private sealed class FakeInstalled(string? version) : IInstalledVersionPort
    {
        public string? GetInstalledVersion() => version;
    }

    private sealed class FakeStore : IStoreListingPort, IStoreUpdateAvailabilityPort
    {
        public bool Opens { get; set; } = true;

        public StoreUpdateAvailability? Availability { get; set; } = new("google", "99.99.99", null, null);

        public Exception? AvailabilityFailure { get; init; }

        public Task<bool> OpenAppListingAsync(CancellationToken cancellationToken = default) => Task.FromResult(Opens);

        public Task<StoreUpdateAvailability?> GetAvailableUpdateAsync(CancellationToken cancellationToken = default) =>
            AvailabilityFailure is null
                ? Task.FromResult(Availability)
                : Task.FromException<StoreUpdateAvailability?>(AvailabilityFailure);
    }

    private sealed class FakeNotes(ReleaseIndex? index) : IReleaseNotesPort
    {
        public List<string> RequestedLanguages { get; } = [];

        public List<AppVersion> LoadedVersions { get; } = [];

        public HashSet<AppVersion> MissingNotes { get; } = [];

        public HashSet<AppVersion> FailingNotes { get; } = [];

        public Exception? IndexFailure { get; init; }

        public Exception? ReleaseFailure { get; init; }

        public TimeSpan DownloadDelay { get; init; }

        public int PeakConcurrentDownloads => _peak;

        private int _running;
        private int _peak;

        public Task<ReleaseIndex?> GetIndexAsync(string language, CancellationToken cancellationToken = default)
        {
            RequestedLanguages.Add(language);
            return IndexFailure is null ? Task.FromResult(index) : Task.FromException<ReleaseIndex?>(IndexFailure);
        }

        public async Task<AppRelease?> GetReleaseAsync(ReleaseIndex served, AppVersion version, CancellationToken cancellationToken = default)
        {
            lock (LoadedVersions)
                LoadedVersions.Add(version);

            var running = Interlocked.Increment(ref _running);
            int seen;
            while (running > (seen = Volatile.Read(ref _peak)) && Interlocked.CompareExchange(ref _peak, running, seen) != seen)
            {
            }

            try
            {
                if (DownloadDelay > TimeSpan.Zero)
                    await Task.Delay(DownloadDelay, cancellationToken);

                if (FailingNotes.Contains(version))
                    throw ReleaseFailure ?? new HttpRequestException("offline");

                return MissingNotes.Contains(version) ? null : Notes(version);
            }
            finally
            {
                Interlocked.Decrement(ref _running);
            }
        }
    }
}
