using Android.App; using Android.Content.PM; using Android.Content.Res; using Android.OS; using Android.Runtime; using Android.Views; using Avalonia; using Avalonia.Android; using Star3D.Editor;
namespace Star3D.Studio;
using ScreenOrientation = Android.Content.PM.ScreenOrientation;
[Android.App.Application]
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
    protected override void OnCreate(Bundle state) { ((StudioApplication)Application).Ready(); base.OnCreate(state); hard = new Hardware(this); Publish.Kit = () => Assets.Open("player.kit"); Publish.Own = () => File.OpenRead(ApplicationInfo.SourceDir); Publish.KeysDir = Path.Combine(FilesDir.AbsolutePath, "keys"); Publish.Work = Path.Combine(CacheDir.AbsolutePath, "publish"); Publish.Install = f => new Installer(this).Go(f); Host.openUrl = u => RunOnUiThread(() => { try { StartActivity(new Android.Content.Intent(Android.Content.Intent.ActionView, Android.Net.Uri.Parse(u))); } catch (Android.Content.ActivityNotFoundException) { } }); Hardware.Listen_ = () => Star3D.Editor.EditorState.Playing || Star3D.Editor.App.Listening; Star3D.Editor.App.Turn = x => RequestedOrientation = x switch { "tall" => ScreenOrientation.SensorPortrait, "wide" => ScreenOrientation.SensorLandscape, _ => ScreenOrientation.Unspecified }; Star3D.Editor.App.Turn(Star3D.Editor.App.TurnWas); Star3D.Video.VideoPlayer.create = () => new PhoneVideo(); Star3D.Video.VideoPlayer.probe = PhoneVideo.Probe; Star3D.Editor.App.VideoPicture = PhoneVideo.Picture; if (OperatingSystem.IsAndroidVersionAtLeast(28)) { var a = Window.Attributes; a.LayoutInDisplayCutoutMode = LayoutInDisplayCutoutMode.ShortEdges; Window.Attributes = a; } }
    public override void OnConfigurationChanged(Configuration c) { base.OnConfigurationChanged(c); Star3D.Editor.App.TextScale(c.FontScale); }
    protected override void OnResume() { base.OnResume(); Installer.Again(this); hard?.Front(true); hard?.Check(); Star3D.Sound.Active(true); new Handler(Looper.MainLooper).PostDelayed(Stops.Fine, 5000); pulse ??= new Handler(Looper.MainLooper); pulse.RemoveCallbacksAndMessages(null); Beat(0); }
    Hardware hard; public override bool DispatchKeyEvent(KeyEvent e) => hard?.Key(e) == true || base.DispatchKeyEvent(e); public override bool DispatchGenericMotionEvent(MotionEvent e) => hard?.Motion(e) == true || base.DispatchGenericMotionEvent(e);
    Handler pulse; /// Some phones drop what the surface shows while nothing changes, so it is drawn again now and then, and quickly after coming back.
    void Beat(int n) { Star3D.Editor.App.Pulse(n); Again(Window?.DecorView); pulse.PostDelayed(() => Beat(n + 1), n < 8 ? 120 : 600); } static void Again(View v) { if (v == null) return; v.Invalidate(); if (v is ViewGroup g) for (int i = 0; i < g.ChildCount; i++) Again(g.GetChildAt(i)); }
    protected override void OnPause() { hard?.Front(false); Star3D.Sound.Active(false); pulse?.RemoveCallbacksAndMessages(null); Star3D.Editor.App.Leaving(); base.OnPause(); }
}
