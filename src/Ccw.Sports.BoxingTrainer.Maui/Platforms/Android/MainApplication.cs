using Android.App;
using Android.Runtime;

namespace Ccw.Sports.BoxingTrainer.Maui
{
    /// <summary>
    /// Exists so that Material3 is disabled at the earliest possible point (static ctor + instance ctor),
    /// preventing rendering issues with MAUI shell navigation on Android.
    /// </summary>
    [Application]
    public class MainApplication : MauiApplication
    {
        static MainApplication()
        {
            AppContext.SetSwitch("Microsoft.Maui.RuntimeFeature.IsMaterial3Enabled", false);
        }

        public MainApplication(IntPtr handle, JniHandleOwnership ownership)
            : base(handle, ownership)
        {
            AppContext.SetSwitch("Microsoft.Maui.RuntimeFeature.IsMaterial3Enabled", false);
        }

        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
    }
}
