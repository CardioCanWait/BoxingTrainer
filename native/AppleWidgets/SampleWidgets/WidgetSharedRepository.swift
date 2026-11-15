import Foundation
import Widgets

/// The extension's access to the data it shares with the host app. The snapshot is a coordinated document in the App Group, read and written
/// through Foundation's `CoordinatedWidgetStore` (the `Widgets` framework of the Foundation NuGet package), so a half-written file is never seen
/// and a competing publication is never overwritten; the appearance settings are a host-written JSON document the extension only reads.
/// The literals below must equal the C# `WidgetStorage` and `WidgetKinds` values and both entitlement files; `WidgetNativeContractTests` (C#) and
/// the XCTests guard that.
final class WidgetSharedRepository {
    static let appGroup = "group.com.cardiocanwait.sports.boxingtrainer"
    static let snapshotFilename = "sample.snapshot.json"
    static let settingsFilename = "sample.settings.json"
    static let sampleKind = "SampleWidget"

    private let store: CoordinatedWidgetStore?
    private let settingsURL: URL?

    /// `container` is the App Group folder; tests pass a temporary folder instead.
    init(container: URL? = FileManager.default.containerURL(forSecurityApplicationGroupIdentifier: appGroup)) {
        store = container.map { CoordinatedWidgetStore(fileURL: $0.appendingPathComponent(Self.snapshotFilename)) }
        settingsURL = container?.appendingPathComponent(Self.settingsFilename)
    }

    static func validEnvelope(_ data: NSData) -> Bool {
        SampleSnapshotValidation.decodeEnvelope(data as Data) != nil
    }

    /// The shared state, or nil when there is none yet or it is not valid.
    func read() -> SampleSnapshotEnvelope? {
        guard let result = store?.read(validator: Self.validEnvelope, isCancelled: { Task.isCancelled }),
              result.status == 0, let data = result.data else { return nil }
        return SampleSnapshotValidation.decodeEnvelope(data as Data)
    }

    /// The saved appearance, or the dark default when the host has not written one (or wrote one this build cannot use).
    func settings() -> WidgetSettings {
        guard let url = settingsURL, let data = try? Data(contentsOf: url), let settings = WidgetSettings.decode(data) else { return .defaults }
        return settings
    }

    /// Publishes `incoming` unless a newer state exists, retrying a few times when the base changed underneath; returns what is shared afterwards.
    func publish(_ incoming: SampleSnapshot, fetchedAt: Date, now: () -> Date = Date.init) -> SampleSnapshotEnvelope? {
        guard let store, SampleSnapshotValidation.isValid(incoming) else { return read() }
        for _ in 0..<3 {
            let existing = read()
            if let existing, existing.sourceRevision >= incoming.sourceRevision { return existing }
            let fetched = max(fetchedAt, existing.flatMap { SampleSnapshotValidation.utcDate($0.fetchedAtUtc) } ?? fetchedAt)
            let published = max(now(), fetched)
            let candidate = SampleSnapshotEnvelope(schemaVersion: 1, sourceRevision: incoming.sourceRevision,
                fetchedAtUtc: SampleSnapshotValidation.timestamp(fetched), publishedAtUtc: SampleSnapshotValidation.timestamp(published), payload: incoming)
            guard SampleSnapshotValidation.isValid(candidate), let data = try? JSONEncoder().encode(candidate) else { return existing }
            let result = store.publishIfUnchanged(data: data as NSData, hasExpectedRevision: existing != nil,
                expectedSourceRevision: existing?.sourceRevision ?? 0, validator: Self.validEnvelope, isCancelled: { Task.isCancelled })
            // 7 means the base changed between the read and the write: read again and decide on the new base.
            if result.status != 7 { return read() }
        }
        return read()
    }
}
