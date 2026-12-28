using global::Android.App; using global::Android.Content.PM; using global::Android.Content.Res; using global::Android.OS; using global::Android.Runtime; using global::Android.Views; using Avalonia; using Avalonia.Android; using Star3D.Editor; using System; using System.IO; using global::Android.Content; using global::Android.Net; using Star3D.Video;
namespace Star3D.Studio; using Orientation = global::Android.Content.Res.Orientation;
using ScreenOrientation = global::Android.Content.PM.ScreenOrientation;
[global::Android.App.Application]
public class StudioApplication : AvaloniaAndroidApplication<Star3D.Editor.App> {
    public StudioApplication(IntPtr h, JniHandleOwnership t) : base(h, t) { }
    public override void OnCreate() {
        var dir = GetExternalFilesDir(null) ?? FilesDir; Star3D.Editor.App.ProjectsDir = Path.Combine(dir.AbsolutePath, "Projects"); Directory.CreateDirectory(Star3D.Editor.App.ProjectsDir);
        Crash.Device = $"{Build.Manufacturer} {Build.Model}, Android {Build.VERSION.Release}"; Stops.Set(dir.AbsolutePath); Stops.Version = PackageManager.GetPackageInfo(PackageName, 0).VersionName; Crash.Version = Stops.Version; AndroidEnvironment.UnhandledExceptionRaiser += (_, e) => { if (ready) { e.Handled = true; Star3D.Debug.LogException(e.Exception); } else Crash.Write(e.Exception); };
        S.Scale = Math.Clamp(Resources.Configuration.FontScale, .85, 2);
    }
    bool ready; /// Starts the interface. Kept apart from the process start, so a failure can still be shown.
    public void Ready() { if (ready) return; base.OnCreate(); ready = true; }
    protected override AppBuilder CustomizeAppBuilder(AppBuilder b) => base.CustomizeAppBuilder(b).With(new AndroidPlatformOptions { RenderingMode = [AndroidRenderingMode.Egl, AndroidRenderingMode.Software] });
}
[Activity(Exported = false, Theme = "@style/Studio", LaunchMode = LaunchMode.SingleTask, WindowSoftInputMode = SoftInput.AdjustResize, ResizeableActivity = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.SmallestScreenSize | ConfigChanges.ScreenLayout | ConfigChanges.Density | ConfigChanges.FontScale | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.Navigation | ConfigChanges.UiMode | ConfigChanges.Locale | ConfigChanges.LayoutDirection)]
public class MainActivity : AvaloniaMainActivity {
    protected override void OnCreate(Bundle state)
{
    ((StudioApplication)(object)((Activity)this).Application).Ready();
    base.OnCreate(state);
    hard = new Hardware((Activity)(object)this);
    senses = new Senses((Activity)(object)this, () =>
    {
        View decorView = ((Activity)(object)this).Window.DecorView;
        return (x: (float)Screen.width / (float)Math.Max(1, decorView.Width), y: (float)Screen.height / (float)Math.Max(1, decorView.Height), w: decorView.Width, h: decorView.Height);
    });
    Host.turns = null;
    Host.refresh = WindowManager?.DefaultDisplay?.RefreshRate ?? 60f;
    var haste = new Haste(ApplicationContext); Host.worked = haste.Tell;
    Publish.Kit = () => ((Context)(object)this).Assets.Open("player.kit");
    Publish.Own = () => File.OpenRead(((Context)(object)this).ApplicationInfo.SourceDir);
    Publish.KeysDir = Path.Combine(((Context)(object)this).FilesDir.AbsolutePath, "keys");
    Publish.Work = Path.Combine(((Context)(object)this).CacheDir.AbsolutePath, "publish");
    Publish.Install = (string f) =>
    {
        new Installer((Activity)(object)this).Go(f);
    };
    Host.openUrl = (string u) =>
    {
        ((Activity)this).RunOnUiThread((Action)(() =>
        {
            try
            {
                ((Context)(object)this).StartActivity(new Intent("android.intent.action.VIEW", global::Android.Net.Uri.Parse(u)));
            }
            catch (ActivityNotFoundException)
            {
            }
        }));
    };
    Hardware.Listen_ = () => EditorState.Playing || App.Listening;
    App.Turn = (string x) =>
    {
        global::Android.Content.PM.ScreenOrientation requestedOrientation = ((x == "tall") ? global::Android.Content.PM.ScreenOrientation.SensorPortrait : ((!(x == "wide")) ? global::Android.Content.PM.ScreenOrientation.Unspecified : global::Android.Content.PM.ScreenOrientation.SensorLandscape));
        ((Activity)(object)this).RequestedOrientation = requestedOrientation;
    };
    App.Turn(App.TurnWas);
    VideoPlayer.create = () => new PhoneVideo();
    VideoPlayer.probe = PhoneVideo.Probe;
    App.VideoPicture = PhoneVideo.Picture;
    if (OperatingSystem.IsAndroidVersionAtLeast(28))
    {
        WindowManagerLayoutParams attributes = ((Activity)(object)this).Window.Attributes;
        attributes.LayoutInDisplayCutoutMode = LayoutInDisplayCutoutMode.ShortEdges;
        ((Activity)(object)this).Window.Attributes = attributes;
    }
}
    public override void OnConfigurationChanged(Configuration c)
{
    base.OnConfigurationChanged(c);
    Bars();
    App.TextScale(c.FontScale);
}
    /// Heat, saving power and the speeds the chips run at just now, for the performance report. What a phone does not tell is left out.
    string PhoneState() { var b = new System.Text.StringBuilder("phone:");
        /* some phones let everyone read the clock of the graphics chip */ string Read(string f) { try { return File.ReadAllText("/sys/class/kgsl/kgsl-3d0/" + f).Trim(); } catch (Exception) { return null; } } if (Read("gpuclk") is { } clk && long.TryParse(clk, out var hz)) b.Append($" graphics chip {hz / 1000000} MHz").Append(long.TryParse(Read("max_gpuclk"), out var top) ? $" of {top / 1000000}," : ","); try { var pm = (PowerManager)GetSystemService(PowerService); b.Append(" saving power ").Append(pm.IsPowerSaveMode ? "yes" : "no"); if (OperatingSystem.IsAndroidVersionAtLeast(29)) b.Append(", heat ").Append((int)pm.CurrentThermalStatus switch { 0 => "none", 1 => "light", 2 => "moderate, the chips are held back", 3 => "severe, the chips are held back a lot", var h => "dangerous " + h }); } catch (Exception) { }
        string Read(string f) { try { return System.IO.File.ReadAllText(f).Trim(); } catch (Exception) { return null; } } var l = new System.Collections.Generic.List<string>(); for (int i = 0; i < System.Environment.ProcessorCount; i++) if (Read($"/sys/devices/system/cpu/cpu{i}/cpufreq/scaling_cur_freq") is { } s && int.TryParse(s, out int k)) l.Add($"{k / 1000}/{(int.TryParse(Read($"/sys/devices/system/cpu/cpu{i}/cpufreq/cpuinfo_max_freq"), out int m) ? m / 1000 : 0)}"); if (l.Count > 0) b.Append(", processors MHz ").Append(string.Join(' ', l)); if (Read("/sys/class/kgsl/kgsl-3d0/gpuclk") is { } g && long.TryParse(g, out long hz)) b.Append(", graphics MHz ").Append(hz / 1_000_000); if (Read("/sys/class/kgsl/kgsl-3d0/gpu_busy_percentage") is { } bz) b.Append(", busy ").Append(bz); return b.ToString(); }
    protected override void OnResume()
{
    base.OnResume(); PerfTest.Phone = PhoneState;
    Bars();
    Installer.Again((Activity)(object)this);
    hard?.Front(yes: true);
    hard?.Check();
    Sound.Active(on: true);
    new Handler(Looper.MainLooper).PostDelayed(Stops.Fine, 5000L);
    if (pulse == null)
    {
        pulse = new Handler(Looper.MainLooper);
    }
    pulse.RemoveCallbacksAndMessages(null);
    Beat(0);
}
    Hardware hard; public override bool DispatchKeyEvent(KeyEvent e) => hard?.Key(e) == true || base.DispatchKeyEvent(e); public override bool DispatchGenericMotionEvent(MotionEvent e) => hard?.Motion(e) == true || base.DispatchGenericMotionEvent(e);
    Handler pulse; /// Some phones drop what the surface shows while nothing changes, so it is drawn again now and then, and quickly after coming back.
    void Beat(int n) { Star3D.Editor.App.Pulse(n); /* a running game draws all the time by itself, and this would hold it up */ if (n < 8 || !Star3D.Editor.EditorState.Playing) Again(Window?.DecorView); pulse.PostDelayed(() => Beat(n + 1), n < 8 ? 120 : 600); } static void Again(View v) { if (v == null) return; v.Invalidate(); if (v is ViewGroup g) for (int i = 0; i < g.ChildCount; i++) Again(g.GetChildAt(i)); }
    protected override void OnPause() { hard?.Front(false); Star3D.Sound.Active(false); pulse?.RemoveCallbacksAndMessages(null); Star3D.Editor.App.Leaving(); base.OnPause(); }

    private Senses senses;

    private void Bars()
    {
        bool flag = ((Context)(object)this).Resources.Configuration.Orientation == Orientation.Landscape;
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            IWindowInsetsController insetsController = ((Activity)(object)this).Window.InsetsController;
            if (insetsController != null)
            {
                insetsController.SystemBarsBehavior = 2;
                if (flag)
                {
                    insetsController.Hide(WindowInsets.Type.SystemBars());
                }
                else
                {
                    insetsController.Show(WindowInsets.Type.SystemBars());
                }
            }
        }
        else
        {
            SystemUiFlags systemUiFlags = SystemUiFlags.LayoutFlags | SystemUiFlags.LayoutStable;
            ((Activity)(object)this).Window.DecorView.SystemUiVisibility = (StatusBarVisibility)(flag ? (systemUiFlags | SystemUiFlags.Fullscreen | SystemUiFlags.HideNavigation | SystemUiFlags.ImmersiveSticky) : systemUiFlags);
        }
    }

    public override void OnWindowFocusChanged(bool on)
    {
        base.OnWindowFocusChanged(on);
        if (on)
        {
            Bars();
        }
    }

    public override void OnRequestPermissionsResult(int c, string[] p, Permission[] r)
    {
        base.OnRequestPermissionsResult(c, p, r);
        senses?.Answer(c, r);
    }
}
