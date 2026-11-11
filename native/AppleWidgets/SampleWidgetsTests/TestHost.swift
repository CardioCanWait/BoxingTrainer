import UIKit

/// Entitled OS-managed XCTest host; no widget behavior is substituted by this app.
@main
final class TestHost: UIResponder, UIApplicationDelegate {
    func application(_ application: UIApplication, didFinishLaunchingWithOptions launchOptions: [UIApplication.LaunchOptionsKey: Any]?) -> Bool { true }
}
