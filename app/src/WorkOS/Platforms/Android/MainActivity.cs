using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace WorkOS;

// The SEND intent filter lets you share text from WhatsApp or the browser straight into the Inbox.
[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop,
          ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode |
                                 ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
[IntentFilter([Intent.ActionSend], Categories = [Intent.CategoryDefault], DataMimeType = "text/plain")]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        _ = CaptureSharedTextAsync(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        _ = CaptureSharedTextAsync(intent);
    }

    private static async Task CaptureSharedTextAsync(Intent? intent)
    {
        if (intent?.Action != Intent.ActionSend || intent.GetStringExtra(Intent.ExtraText) is not { Length: > 0 } text) return;
        var captures = IPlatformApplication.Current?.Services.GetService<WorkOS.Core.Inbox.Logic.CaptureService>();
        if (captures is not null) await captures.AddTextAsync(text);
    }
}
