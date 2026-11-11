import Foundation
import WidgetKit

/// One WidgetKit timeline entry: the moment, what the widget shows and whether it is the gallery sample instead of shared data.
struct SampleEntry: TimelineEntry {
    let date: Date
    let result: SampleRefreshResult
    let preview: Bool
}

/// Representative data for the widget gallery and placeholders, so a user who has not opened the app yet still sees what the widget looks like.
/// It never reaches a placed widget, which always shows the shared state. The figures follow the Android preview sample (`PureWidgetPreviewSample`).
enum SampleWidgetSample {
    static let refreshCount = 7
    /// The moment the preview image shows as "last refreshed" (2026-01-15 09:41 UTC); the C# `PureWidgetPreviewSample.PreviewMomentUnixSeconds` has the same value
    /// (`WidgetNativeContractTests` guards it), so regenerated previews do not embed the time of the run.
    static let previewMomentSeconds: Int64 = 1_768_470_060
    static var previewMoment: Date { Date(timeIntervalSince1970: TimeInterval(previewMomentSeconds)) }
    static func entry(at date: Date = Date(), settings: WidgetSettings = .defaults) -> SampleEntry {
        let payload = SampleSnapshot(payloadVersion: SampleSnapshotValidation.currentVersion,
                                     observationUnixSeconds: Int64(date.timeIntervalSince1970), refreshCount: refreshCount)
        let stamp = SampleSnapshotValidation.timestamp(date)
        let envelope = SampleSnapshotEnvelope(schemaVersion: 1, sourceRevision: payload.sourceRevision, fetchedAtUtc: stamp, publishedAtUtc: stamp, payload: payload)
        return SampleEntry(date: date, result: SampleRefreshResult(snapshot: envelope, settings: settings), preview: true)
    }
}

/// Supplies the widget's timeline: the gallery and placeholder get the sample, a placed widget gets a refreshed shared state and is asked for
/// the next entry after the saved refresh interval.
struct SampleWidgetTimelineProvider: TimelineProvider {
    func placeholder(in context: Context) -> SampleEntry { SampleWidgetSample.entry() }

    func getSnapshot(in context: Context, completion: @escaping (SampleEntry) -> Void) {
        completion(context.isPreview ? SampleWidgetSample.entry() : Self.cachedEntry())
    }

    static func cachedEntry() -> SampleEntry {
        let repository = WidgetSharedRepository()
        return SampleEntry(date: Date(), result: SampleRefreshResult(snapshot: repository.read(), settings: repository.settings()), preview: false)
    }

    func getTimeline(in context: Context, completion: @escaping (Timeline<SampleEntry>) -> Void) {
        completion(Self.refreshedTimeline())
    }

    /// When WidgetKit should ask for the next entry: the saved refresh interval after `now`.
    static func nextRefreshDate(after now: Date, settings: WidgetSettings) -> Date {
        now.addingTimeInterval(Double(settings.refreshIntervalMinutes * 60))
    }

    static func refreshedTimeline(service: SampleRefreshService = SampleRefreshService()) -> Timeline<SampleEntry> {
        let result = service.refresh()
        let now = service.now()
        return Timeline(entries: [SampleEntry(date: now, result: result, preview: false)],
                        policy: .after(nextRefreshDate(after: now, settings: result.settings)))
    }
}
