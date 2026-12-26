using Android.App; using Android.Content.PM; using Android.Content.Res; using Android.OS; using Android.Runtime; using Android.Views; using Avalonia; using Avalonia.Android; using Star3D.Editor;
namespace Star3D.Studio;
[Android.App.Application]
public class StudioApplication : AvaloniaAndroidApplication<Star3D.Editor.App> {
    public StudioApplication(IntPtr h, JniHandleOwnership t) : base(h, t) { }
    public override void OnCreate() {
        var dir = GetExternalFilesDir(null) ?? FilesDir; Star3D.Editor.App.ProjectsDir = Path.Combine(dir.AbsolutePath, "Projects"); Directory.CreateDirectory(Star3D.Editor.App.ProjectsDir);
        Crash.Device = $"{Build.Manufacturer} {Build.Model}, Android {Build.VERSION.Release}"; Crash.Watch(); AndroidEnvironment.UnhandledExceptionRaiser += (_, e) => Crash.Write(e.Exception);
        S.Scale = Math.Clamp(Resources.Configuration.FontScale, .85, 2); base.OnCreate();
    }
    protected override AppBuilder CustomizeAppBuilder(AppBuilder b) => base.CustomizeAppBuilder(b).With(new AndroidPlatformOptions { RenderingMode = [AndroidRenderingMode.Egl, AndroidRenderingMode.Software] });
}
[Activity(MainLauncher = true, Exported = true, Theme = "@style/Studio", LaunchMode = LaunchMode.SingleTask, WindowSoftInputMode = SoftInput.AdjustResize, ResizeableActivity = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.SmallestScreenSize | ConfigChanges.ScreenLayout | ConfigChanges.Density | ConfigChanges.FontScale | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.Navigation | ConfigChanges.UiMode | ConfigChanges.Locale | ConfigChanges.LayoutDirection)]
public class MainActivity : AvaloniaMainActivity {
    protected override void OnCreate(Bundle state) { base.OnCreate(state); if (OperatingSystem.IsAndroidVersionAtLeast(28)) { var a = Window.Attributes; a.LayoutInDisplayCutoutMode = LayoutInDisplayCutoutMode.ShortEdges; Window.Attributes = a; } }
    public override void OnConfigurationChanged(Configuration c) { base.OnConfigurationChanged(c); Star3D.Editor.App.TextScale(c.FontScale); }
    protected override void OnPause() { Star3D.Editor.App.Leaving(); base.OnPause(); }
}
