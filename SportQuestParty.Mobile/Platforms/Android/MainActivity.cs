using Android.App;
using Android.Content.PM;
using Android.OS;

namespace SportQuestParty.Mobile;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode |
                           ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        // Light status bar (off-white with dark icons) to match the "clean & soft" theme
        try
        {
#pragma warning disable CA1422, CA1416, CS0618
            Window?.SetStatusBarColor(Android.Graphics.Color.ParseColor("#F6F6F3"));
            if (Window?.DecorView != null && Build.VERSION.SdkInt >= BuildVersionCodes.M)
                Window.DecorView.SystemUiVisibility =
                    (Android.Views.StatusBarVisibility)Android.Views.SystemUiFlags.LightStatusBar;
#pragma warning restore CA1422, CA1416, CS0618
        }
        catch { /* cosmetic only */ }
    }
}
