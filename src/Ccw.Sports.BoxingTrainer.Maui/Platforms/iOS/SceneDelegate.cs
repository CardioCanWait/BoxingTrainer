using Foundation;
using Microsoft.Maui;

namespace Ccw.Sports.BoxingTrainer.Maui;

/// <summary>
/// Creates the MAUI window for the UIKit scene lifecycle required by the iOS 27 SDK.
/// Its registered name is referenced by the app's iOS scene manifest.
/// Activation reaches the app as scene events, not as application delegate callbacks.
/// </summary>
[Register("SceneDelegate")]
public class SceneDelegate : MauiUISceneDelegate
{
}
