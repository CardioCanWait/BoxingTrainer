using AndroidX.AppCompat.Graphics.Drawable;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Handlers;

namespace Ccw.Boxing.BoxingTrainer.Maui.Android.Features.Platform.Handlers;

/// <summary>Preserves native toolbar icons and localized accessibility labels when MAUI changes Shell navigation state.</summary>
public static class AndroidToolbarMappings
{
    public static void MapBackButtonSafely(IToolbarHandler handler, Toolbar toolbar)
    {
        var nativeToolbar = handler.PlatformView;

        if (toolbar.BackButtonVisible)
        {
            if (nativeToolbar.NavigationIcon is null)
                nativeToolbar.NavigationIcon = new DrawerArrowDrawable(nativeToolbar.Context);

            if (nativeToolbar.NavigationIcon is DrawerArrowDrawable backArrow)
                backArrow.Progress = 1f;

            nativeToolbar.NavigationContentDescription = string.IsNullOrWhiteSpace(toolbar.BackButtonTitle)
                ? global::Android.App.Application.Context.GetString(Resource.String.navigation_up)
                : toolbar.BackButtonTitle;
        }
        else if (!toolbar.DrawerToggleVisible)
        {
            nativeToolbar.NavigationIcon = null;
        }
        else
        {
            if (nativeToolbar.NavigationIcon is not DrawerArrowDrawable drawerArrow)
            {
                drawerArrow = new DrawerArrowDrawable(nativeToolbar.Context);
                nativeToolbar.NavigationIcon = drawerArrow;
            }

            drawerArrow.Progress = 0f;
            nativeToolbar.NavigationContentDescription = global::Android.App.Application.Context.GetString(Resource.String.navigation_open_drawer);
        }
    }
}
