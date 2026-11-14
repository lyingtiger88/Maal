using Android.App;
using Android.Content;
using Android.Content.PM;

namespace AdvancedShoppingApp;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, Icon = "@mipmap/appicon",
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation |
                           ConfigChanges.UiMode | ConfigChanges.ScreenLayout |
                           ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    internal static event Action<int, Result, Intent?>? VoiceRecognitionResult;
    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        VoiceRecognitionResult?.Invoke(requestCode, resultCode, data);
    }
}
