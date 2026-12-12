using Android.App;
using Android.Content.PM;
using Android.Content.Res;
using Android.OS;
using Android.Runtime;
using Android.Views;
using Avalonia;
using Avalonia.Android;
using BarudakBogor.Game.Rendering;
using BarudakBogor.Game.Views;

namespace BarudakBogor.Game;

[Application]
public sealed class MainApplication(nint javaReference, JniHandleOwnership transfer)
    : AvaloniaAndroidApplication<App>(javaReference, transfer)
{
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder) =>
        base.CustomizeAppBuilder(builder)
            .WithInterFont();
}

/// <summary>The one game screen: landscape either way up, fullscreen, the screen kept on while playing.</summary>
[Activity(
    Name = "com.syubadubin.barudakbogor.MainActivity",
    Label = "Barudak Bogor",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@mipmap/ic_launcher",
    RoundIcon = "@mipmap/ic_launcher_round",
    MainLauncher = true,
    Exported = true,
    LaunchMode = LaunchMode.SingleTask,
    ScreenOrientation = ScreenOrientation.SensorLandscape,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode
        | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Keyboard
        | ConfigChanges.KeyboardHidden | ConfigChanges.Navigation | ConfigChanges.Density)]
public sealed class MainActivity : AvaloniaMainActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        ReadLaunchExtras();
        ExtractAssets();
        MainView.QuitRequested = FinishAndRemoveTask;
        base.OnCreate(savedInstanceState);
        Window?.AddFlags(WindowManagerFlags.KeepScreenOn);
        HideSystemBars();
    }

    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (hasFocus)
        {
            HideSystemBars();
        }
    }

    protected override void OnPause()
    {
        // A backgrounded app may be ended at any moment without another callback: keep the game now.
        MainView.Current?.Suspend();
        base.OnPause();
    }

    /// <summary>
    /// Avalonia ignores pointers whose tool type is Unknown. Fingers report Finger, but injected input
    /// (adb, UI automation, accessibility services) reports Unknown; pass those on as a finger too.
    /// </summary>
    public override bool DispatchTouchEvent(MotionEvent? e)
    {
        if (e is null || e.PointerCount == 0 || e.GetToolType(0) != MotionEventToolType.Unknown)
        {
            return base.DispatchTouchEvent(e);
        }

        int count = e.PointerCount;
        MotionEvent.PointerProperties[] properties = new MotionEvent.PointerProperties[count];
        MotionEvent.PointerCoords[] coords = new MotionEvent.PointerCoords[count];
        for (int i = 0; i < count; i++)
        {
            properties[i] = new MotionEvent.PointerProperties();
            e.GetPointerProperties(i, properties[i]);
            if (properties[i].ToolType == MotionEventToolType.Unknown)
            {
                properties[i].ToolType = MotionEventToolType.Finger;
            }

            coords[i] = new MotionEvent.PointerCoords();
            e.GetPointerCoords(i, coords[i]);
        }

        using MotionEvent finger = MotionEvent.Obtain(e.DownTime, e.EventTime, e.Action, count, properties, coords,
            e.MetaState, e.ButtonState, e.XPrecision, e.YPrecision, e.DeviceId, e.EdgeFlags, e.Source, e.Flags)!;
        return base.DispatchTouchEvent(finger);
    }

    private void HideSystemBars()
    {
        if (Window?.DecorView is { } decor)
        {
#pragma warning disable CS0618, CA1422 // Immersive flags are the way on Android 8-10, which this game supports.
            decor.SystemUiVisibility = (StatusBarVisibility)(
                SystemUiFlags.ImmersiveSticky
                | SystemUiFlags.Fullscreen
                | SystemUiFlags.HideNavigation
                | SystemUiFlags.LayoutStable
                | SystemUiFlags.LayoutFullscreen
                | SystemUiFlags.LayoutHideNavigation);
#pragma warning restore CS0618, CA1422
        }
    }

    /// <summary>
    /// The screenshot tour on a real device (the Play Store pictures come from it):
    /// <c>adb shell am start -n com.syubadubin.barudakbogor/.MainActivity --ez capture true
    /// [--es only tugu-kujang,ramai-kota] [--es quality Sedang]</c>. The pictures land in the app's own
    /// external folder (<c>/sdcard/Android/data/com.syubadubin.barudakbogor/files/capture</c>), which adb can
    /// pull, and like on the desktop the tour never touches the player's save or settings.
    /// </summary>
    private void ReadLaunchExtras()
    {
        if (Intent?.GetBooleanExtra("capture", false) != true || GetExternalFilesDir("capture") is not { } folder)
        {
            return;
        }

        LaunchOptions.CaptureDirectory = folder.AbsolutePath;
        if (Intent.GetStringExtra("only") is { Length: > 0 } only)
        {
            LaunchOptions.CaptureOnly = only.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        if (Enum.TryParse(Intent.GetStringExtra("quality"), ignoreCase: true, out Quality quality))
        {
            LaunchOptions.CaptureQuality = quality;
        }
    }

    /// <summary>
    /// Extracts bundled GLB models and billboard art from the package to app-private storage so the
    /// native Three.Net loader can open them as normal files. Done again whenever a different build is
    /// installed, so an update never runs with the previous version's models.
    /// </summary>
    private void ExtractAssets()
    {
        string root = Path.Combine(FilesDir!.AbsolutePath, "Assets");
        string modelsDir = Path.Combine(root, "Models");
        string artDir = Path.Combine(root, "Art");
        string stamp = Path.Combine(root, ".version");

        ModelLibrary.ModelDirectory = modelsDir;
        WorldRenderer.ArtDirectory = artDir;

        string build = PackageStamp();
        if (File.Exists(stamp) && File.ReadAllText(stamp) == build)
        {
            return;
        }

        foreach (string folder in (string[])[modelsDir, artDir])
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        // The csproj links them as Assets\Models\..., but the Assets\ prefix is the asset root itself:
        // inside the package they are assets/Models/... and assets/Art/....
        CopyAssetFolder(Assets!, "Models", modelsDir);
        CopyAssetFolder(Assets!, "Art", artDir);
        if (Directory.GetFiles(modelsDir, "*.glb").Length == 0)
        {
            Android.Util.Log.Error("BarudakBogor", "No models found in the package assets; the world will be drawn without them.");
        }
        Directory.CreateDirectory(root);
        File.WriteAllText(stamp, build);
    }

    /// <summary>Changes with every install of a new build (version code and install time).</summary>
    private string PackageStamp()
    {
        try
        {
            PackageInfo info = PackageManager!.GetPackageInfo(PackageName!, 0)!;
            long code = Build.VERSION.SdkInt >= BuildVersionCodes.P ? info.LongVersionCode : info.VersionCode;
            return $"{code}:{info.LastUpdateTime}";
        }
        catch (PackageManager.NameNotFoundException)
        {
            return Guid.NewGuid().ToString();
        }
    }

    private static void CopyAssetFolder(AssetManager assets, string assetPath, string targetDir)
    {
        Directory.CreateDirectory(targetDir);
        string[]? entries = assets.List(assetPath);
        if (entries is null)
        {
            return;
        }

        foreach (string name in entries)
        {
            string src = $"{assetPath}/{name}";
            string dst = Path.Combine(targetDir, name);
            using Stream input = assets.Open(src);
            using FileStream output = File.Create(dst);
            input.CopyTo(output);
        }
    }
}
