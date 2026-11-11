import SwiftUI
import WidgetKit

/// Entry point of the WidgetKit extension: declares every widget the app offers. The starter ships one; add each further widget here and give it
/// a kind constant in `WidgetSharedRepository` that equals the C# `WidgetKinds` value.
@main
struct SampleWidgetsBundle: WidgetBundle {
    var body: some Widget { SampleWidget() }
}
