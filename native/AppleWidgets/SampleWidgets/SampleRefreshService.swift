import Foundation

/// What the widget draws after a refresh: the shared state (nil before the first one) and the saved appearance.
struct SampleRefreshResult {
    let snapshot: SampleSnapshotEnvelope?
    let settings: WidgetSettings
}

/// Advances the sample widget's shared state when WidgetKit asks for a new timeline, so the widget keeps refreshing while the app is closed.
/// It is the extension-side counterpart of the host's updater: both publish through the coordinated store, and the one with the newer revision
/// wins. Where the sample counts refreshes, a real widget would fetch its data here, outside any file coordination.
struct SampleRefreshService {
    let repository: WidgetSharedRepository
    let now: () -> Date

    init(repository: WidgetSharedRepository = WidgetSharedRepository(), now: @escaping () -> Date = Date.init) {
        self.repository = repository
        self.now = now
    }

    func refresh() -> SampleRefreshResult {
        let moment = now()
        let next = SampleSnapshotValidation.next(after: repository.read()?.payload, now: moment)
        return SampleRefreshResult(snapshot: repository.publish(next, fetchedAt: moment), settings: repository.settings())
    }
}
