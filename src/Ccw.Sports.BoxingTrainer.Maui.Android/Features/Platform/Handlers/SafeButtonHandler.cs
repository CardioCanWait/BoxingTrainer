using Android.Graphics;
using Android.Views;
using Google.Android.Material.Button;
using Microsoft.Maui.Handlers;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Platform.Handlers;

/// <summary>
/// Exists so that MaterialButton icon properties are pre-set before MAUI's handler
/// tries to mutate them, preventing a NullReferenceException on some Android versions.
/// </summary>
public sealed class SafeButtonHandler : ButtonHandler
{
    protected override MaterialButton CreatePlatformView()
    {
        var button = new MaterialButton(Context);
        button.IconGravity = MaterialButton.IconGravityTextStart;
        // SrcIn applies the theme tint colour to the icon; pre-setting it prevents a NullReferenceException
        // in MAUI's handler when the icon drawable is null on some Android versions.
        button.IconTintMode = PorterDuff.Mode.SrcIn;
        // Suppress the default click sound; consuming apps can re-enable per-button if needed.
        button.SoundEffectsEnabled = false;
        return button;
    }
}
