import Foundation

/// The sample widget's live state as the host and the extension exchange it. It mirrors the C# `SampleWidgetSnapshot` (field names are the JSON
/// contract, `tests/Fixtures/Widgets/sample-snapshot-vectors.json` pins both sides); localized text never enters the shared document.
struct SampleSnapshot: Codable, Equatable {
    let payloadVersion: Int
    let observationUnixSeconds: Int64
    let refreshCount: Int
    /// Orders two states: the observation time, so a later refresh always supersedes an earlier one (the same rule as the C# host).
    var sourceRevision: Int64 { observationUnixSeconds }
    var observationDate: Date { Date(timeIntervalSince1970: TimeInterval(observationUnixSeconds)) }
}

/// The envelope Foundation's coordinated store reads and writes around the payload (the same shape as the C# `WidgetSnapshotEnvelope<T>`).
struct SampleSnapshotEnvelope: Codable, Equatable {
    let schemaVersion: Int
    let sourceRevision: Int64
    let fetchedAtUtc: String
    let publishedAtUtc: String
    let payload: SampleSnapshot
}

/// Deterministic rules for the sample snapshot, mirroring the C# `PureSampleWidgetSnapshot`; no IO and no hidden clock.
enum SampleSnapshotValidation {
    static let currentVersion = 1

    /// A state this build understands: the current schema version, a non-negative observation time and a counter of at least 1.
    static func isValid(_ payload: SampleSnapshot) -> Bool {
        payload.payloadVersion == currentVersion && payload.observationUnixSeconds >= 0 && payload.refreshCount >= 1
    }

    /// The state after a refresh at `now`: the counter continues from `previous` (or starts at 1).
    static func next(after previous: SampleSnapshot?, now: Date) -> SampleSnapshot {
        SampleSnapshot(payloadVersion: currentVersion, observationUnixSeconds: Int64(now.timeIntervalSince1970),
                       refreshCount: (previous?.refreshCount ?? 0) + 1)
    }

    static func timestamp(_ date: Date) -> String {
        let formatter = ISO8601DateFormatter()
        formatter.formatOptions = [.withInternetDateTime, .withFractionalSeconds]
        return formatter.string(from: date)
    }

    static func utcDate(_ text: String) -> Date? {
        guard text.hasSuffix("Z") || text.hasSuffix("+00:00") else { return nil }
        let parser = ISO8601DateFormatter()
        parser.formatOptions = [.withInternetDateTime, .withFractionalSeconds]
        return parser.date(from: text) ?? ISO8601DateFormatter().date(from: text)
    }

    /// Decodes a payload document, rejecting what System.Text.Json would reject: `JSONDecoder` accepts integral decimal or exponent tokens for
    /// `Int`, `JSONSerialization` keeps their number kind, so those tokens are refused before decoding.
    static func decodePayload(_ data: Data) -> SampleSnapshot? {
        guard let root = try? JSONSerialization.jsonObject(with: data) as? [String: Any], isInteger(root["payloadVersion"]),
              isInteger(root["observationUnixSeconds"]), isInteger(root["refreshCount"]),
              let payload = try? JSONDecoder().decode(SampleSnapshot.self, from: data), isValid(payload) else { return nil }
        return payload
    }

    /// Decodes an envelope document the same strict way and checks that revision and timestamps are consistent.
    static func decodeEnvelope(_ data: Data) -> SampleSnapshotEnvelope? {
        guard let root = try? JSONSerialization.jsonObject(with: data) as? [String: Any], let payload = root["payload"] as? [String: Any],
              let payloadData = try? JSONSerialization.data(withJSONObject: payload), decodePayload(payloadData) != nil,
              let envelope = try? JSONDecoder().decode(SampleSnapshotEnvelope.self, from: data), isValid(envelope) else { return nil }
        return envelope
    }

    static func isValid(_ envelope: SampleSnapshotEnvelope) -> Bool {
        guard envelope.schemaVersion == 1, isValid(envelope.payload), envelope.sourceRevision == envelope.payload.sourceRevision,
              let fetched = utcDate(envelope.fetchedAtUtc), let published = utcDate(envelope.publishedAtUtc),
              Int64(fetched.timeIntervalSince1970) >= envelope.payload.observationUnixSeconds, published >= fetched else { return false }
        return true
    }

    private static func isInteger(_ value: Any?) -> Bool {
        guard let number = value as? NSNumber else { return false }
        return String(cString: number.objCType) == "q"
    }
}
