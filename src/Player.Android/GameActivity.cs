using System.Runtime.InteropServices; using global::Android.App; using global::Android.Content; using global::Android.Content.PM; using global::Android.Graphics; using global::Android.Graphics.Drawables; using global::Android.Net; using global::Android.OS; using global::Android.Runtime; using global::Android.Text; using global::Android.Views; using global::Android.Views.InputMethods; using global::Android.Widget; using Javax.Microedition.Khronos.Opengles; using Star3D.Studio; using Star3D.UI; using Star3D.InputSystem; using Path = System.IO.Path; using System; using System.IO; using global::Android.Util; using global::Android.Window; using Java.Interop; using Java.Lang; using Java.Util; using Star3D.Video;
namespace Star3D.Player; using Exception = System.Exception; using Math = System.Math; using Thread = System.Threading.Thread;
using Color = global::Android.Graphics.Color; using Rect = Star3D.Rect; using GLSurfaceView = global::Android.Opengl.GLSurfaceView; using EGLConfig = Javax.Microedition.Khronos.Egl.EGLConfig; using View = global::Android.Views.View; using Uri = global::Android.Net.Uri; using Orient = global::Android.Content.PM.ScreenOrientation; using Screen = Star3D.Screen; using App_ = Star3D.Application; using Button = global::Android.Widget.Button;
/// Runs a finished game: opens the packed file, draws it, and passes touches, keys and sensors on.
[Activity(Name = "com.star3d.player.GameActivity", MainLauncher = true, Exported = true, Theme = "@android:style/Theme.Material.NoActionBar.Fullscreen", LaunchMode = LaunchMode.SingleTask, ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.SmallestScreenSize | ConfigChanges.ScreenLayout | ConfigChanges.Density | ConfigChanges.FontScale | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.Navigation | ConfigChanges.UiMode | ConfigChanges.Locale | ConfigChanges.LayoutDirection)]
public sealed class GameActivity : Activity {
    Hardware hard; Surface_ view; Game game; FrameLayout root; View splash; TextView log; bool bars; Rect safe; int viewW = 1, viewH = 1; static readonly long born = SystemClock.ElapsedRealtime();
    protected override void OnCreate(Bundle state)
{
    base.OnCreate(state);
    AndroidEnvironment.UnhandledExceptionRaiser += (object? _, RaiseThrowableEventArgs e2) =>
    {
        e2.Handled = true;
        Debug.LogException(e2.Exception);
    };
    root = new FrameLayout(this);
    root.SetBackgroundColor(global::Android.Graphics.Color.Black);
    SetContentView(root);
    hard = new Hardware(this);
    senses = new Senses(this, () => (x: (float)Screen.width / (float)viewW, y: (float)Screen.height / (float)viewH, w: viewW, h: viewH));
    Star3D.Application.temporaryCachePath = CacheDir.AbsolutePath;
    Star3D.Application.persistentDataPath = (GetExternalFilesDir(null) ?? FilesDir).AbsolutePath;
    Star3D.Application.dataPath = FilesDir.AbsolutePath;
    SystemInfo.deviceModel = Build.Manufacturer + " " + Build.Model;
    Host.language = Locale.Default.Language;
    Screen.dpi = ((Resources.DisplayMetrics.DensityDpi > (DisplayMetricsDensity)0) ? ((float)Resources.DisplayMetrics.DensityDpi) : 160f);
    Texture2D.decoder = Decode;
    Texture2D.packs = System.IO.Path.Combine(CacheDir.AbsolutePath, "pictures"); ShaderStore.folder = System.IO.Path.Combine(CacheDir.AbsolutePath, "shaders"); ShaderStore.Tidy();
    VideoPlayer.create = () => new PhoneVideo();
    VideoPlayer.probe = PhoneVideo.Probe;
    Host.openUrl = (string u) =>
    {
        RunOnUiThread(() =>
        {
            try
            {
                StartActivity(new Intent("android.intent.action.VIEW", global::Android.Net.Uri.Parse(u)));
            }
            catch (ActivityNotFoundException)
            {
            }
        });
    };
    Host.turn = (ScreenOrientation o) =>
    {
        RunOnUiThread(() =>
        {
            global::Android.Content.PM.ScreenOrientation requestedOrientation = o switch
            {
                ScreenOrientation.Portrait => global::Android.Content.PM.ScreenOrientation.Portrait, 
                ScreenOrientation.PortraitUpsideDown => global::Android.Content.PM.ScreenOrientation.ReversePortrait, 
                ScreenOrientation.LandscapeLeft => global::Android.Content.PM.ScreenOrientation.Landscape, 
                ScreenOrientation.LandscapeRight => global::Android.Content.PM.ScreenOrientation.ReverseLandscape, 
                _ => global::Android.Content.PM.ScreenOrientation.FullUser, 
            };
            RequestedOrientation = requestedOrientation;
        });
    };
    Host.awake = (bool on) =>
    {
        RunOnUiThread(() =>
        {
            Awake(on);
        });
    };
    Host.bars = (bool on) =>
    {
        RunOnUiThread(() =>
        {
            bars = on;
            Bars();
        });
    };
    Host.safe = () => safe;
    Host.net = Net;
    Host.refresh = WindowManager.DefaultDisplay?.RefreshRate ?? 60f;
    Star3D.Application.quitRequested = () =>
    {
        RunOnUiThread(() =>
        {
            FinishAndRemoveTask();
            JavaSystem.Exit(0);
        });
    };
    TouchScreenKeyboard.opened += (TouchScreenKeyboard k) =>
    {
        RunOnUiThread(() =>
        {
            Type(k);
        });
    };
    TouchScreenKeyboard.closed += (TouchScreenKeyboard _) =>
    {
        RunOnUiThread(TypeEnd);
    };
    if (OperatingSystem.IsAndroidVersionAtLeast(33))
    {
        OnBackInvokedDispatcher.RegisterOnBackInvokedCallback(0, new Back(this));
    }
    try
    {
        game = new Game(this);
    }
    catch (System.Exception e)
    {
        Fail(e);
        return;
    }
    GameSettings setup = game.Setup;
    if (setup.keepScreenOn)
    {
        Awake(on: true);
    }
    bars = !setup.fullScreen;
    if (setup.useCutout && OperatingSystem.IsAndroidVersionAtLeast(28))
    {
        WindowManagerLayoutParams attributes = Window.Attributes;
        attributes.LayoutInDisplayCutoutMode = LayoutInDisplayCutoutMode.ShortEdges;
        Window.Attributes = attributes;
    }
    view = new Surface_(this);
    view.SetEGLContextClientVersion(3);
    view.SetEGLConfigChooser(8, 8, 8, 8, 0, 0);
    view.PreserveEGLContextOnPause = true;
    view.SetRenderer(game);
    root.AddView(view);
    Splash(setup);
    if (setup.development)
    {
        log = new TextView(this)
        {
            TextSize = 11f
        };
        log.SetTextColor(global::Android.Graphics.Color.White);
        log.SetBackgroundColor(global::Android.Graphics.Color.Argb(150, 0, 0, 0));
        log.SetPadding(12, 6, 12, 6);
        log.TextDirection = TextDirection.Ltr;
        root.AddView(log, new FrameLayout.LayoutParams(-2, -2, GravityFlags.Bottom | GravityFlags.Left));
    }
    Bars();
}
    void Splash(GameSettings p) { var f = new FrameLayout(this); f.SetBackgroundColor(Of(p.splashColor)); float d = Resources.DisplayMetrics.Density; if (game.Splash is { } b) { var i = new ImageView(this); i.SetImageBitmap(b); i.SetScaleType(ImageView.ScaleType.FitCenter); int m = (int)(24 * d); var lp = new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent); lp.SetMargins(m, m, m, m); f.AddView(i, lp); } if (p.madeWith) { var t = new TextView(this) { Text = "Made with Star3D Studio", TextSize = 13 }; bool light = p.splashColor.r * .3f + p.splashColor.g * .6f + p.splashColor.b * .1f > .6f; t.SetTextColor(light ? Color.Argb(150, 0, 0, 0) : Color.Argb(170, 255, 255, 255)); var lp = new FrameLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent, GravityFlags.Bottom | GravityFlags.CenterHorizontal); lp.BottomMargin = (int)(36 * d); f.AddView(t, lp); } { bool light = p.splashColor.r * .3f + p.splashColor.g * .6f + p.splashColor.b * .1f > .6f; line = new Line(this, light); var lp = new FrameLayout.LayoutParams((int)(Math.Min(220 * d, Resources.DisplayMetrics.WidthPixels * .5f)), (int)(3 * d), GravityFlags.Bottom | GravityFlags.CenterHorizontal); lp.BottomMargin = (int)((p.madeWith ? 68 : 44) * d); f.AddView(line, lp); } splash = f; root.AddView(f); }
    /// How far the start of the game is. The line comes only when the start takes a moment.
    Line line; internal void Far(float at) => line?.To(at);
    sealed class Line : View { readonly Paint back = new(PaintFlags.AntiAlias), front = new(PaintFlags.AntiAlias); volatile float at; float now; readonly long from = SystemClock.UptimeMillis(); public Line(Context c, bool light) : base(c) { back.Color = light ? Color.Argb(40, 0, 0, 0) : Color.Argb(50, 255, 255, 255); front.Color = light ? Color.Argb(190, 0, 0, 0) : Color.Argb(230, 255, 255, 255); } public void To(float v) { if (v > at) { at = v; PostInvalidateOnAnimation(); } }
        protected override void OnDraw(global::Android.Graphics.Canvas c) { long age = SystemClock.UptimeMillis() - from; if (age < 450) { PostInvalidateDelayed(460 - age); return; } now += (at - now) * .14f; float w = Width, h = Height, r = h / 2; c.DrawRoundRect(0, 0, w, h, r, r, back); if (now > .005f) c.DrawRoundRect(0, 0, Math.Max(h, w * now), h, r, r, front); if (at - now > .002f) PostInvalidateOnAnimation(); } }
    /// The first picture of the game is on the screen.
    internal void Shown() => RunOnUiThread(() => { if (splash == null) return; long left = (long)(game.Setup.splashSeconds * 1000) - (SystemClock.ElapsedRealtime() - born); splash.PostDelayed(() => { splash?.Animate().Alpha(0).SetDuration(220).WithEndAction(new Java.Lang.Runnable(() => { root.RemoveView(splash); splash = null; })).Start(); }, Math.Max(0, left)); });
    internal void Say(string s) => RunOnUiThread(() => { if (log != null) log.Text = s; }); internal void Fail(Exception e) => RunOnUiThread(() => { var t = new TextView(this) { Text = "The game couldn't start.\n\n" + e, TextSize = 13 }; t.SetTextColor(Color.White); t.SetBackgroundColor(Color.Rgb(28, 31, 36)); t.SetPadding(40, 80, 40, 40); t.TextDirection = TextDirection.Ltr; t.SetTextIsSelectable(true); var s = new ScrollView(this); s.AddView(t); root.RemoveAllViews(); root.AddView(s); splash = null; global::Android.Util.Log.Error("Star3D", e.ToString()); });
    static Color Of(Star3D.Color c) => Color.Argb(255, (int)(Mathf.Clamp01(c.r) * 255), (int)(Mathf.Clamp01(c.g) * 255), (int)(Mathf.Clamp01(c.b) * 255)); void Awake(bool on) { if (on) Window.AddFlags(WindowManagerFlags.KeepScreenOn); else Window.ClearFlags(WindowManagerFlags.KeepScreenOn); }
    void Bars() { if (OperatingSystem.IsAndroidVersionAtLeast(30)) { Window.SetDecorFitsSystemWindows(false); if (Window.InsetsController is { } c) { c.SystemBarsBehavior = (int)WindowInsetsControllerBehavior.ShowTransientBarsBySwipe; if (bars) c.Show(WindowInsets.Type.SystemBars()); else c.Hide(WindowInsets.Type.SystemBars()); } } else Window.DecorView.SystemUiVisibility = (StatusBarVisibility)(bars ? SystemUiFlags.LayoutStable | SystemUiFlags.LayoutFullscreen | SystemUiFlags.LayoutHideNavigation : SystemUiFlags.LayoutStable | SystemUiFlags.LayoutFullscreen | SystemUiFlags.LayoutHideNavigation | SystemUiFlags.Fullscreen | SystemUiFlags.HideNavigation | SystemUiFlags.ImmersiveSticky); }
    public override void OnWindowFocusChanged(bool f) { base.OnWindowFocusChanged(f); if (f) Bars(); }
    internal void Insets(WindowInsets w) { int l = 0, t = 0, r = 0, b = 0; void Max(int a, int c, int d, int e) { l = Math.Max(l, a); t = Math.Max(t, c); r = Math.Max(r, d); b = Math.Max(b, e); } if (OperatingSystem.IsAndroidVersionAtLeast(28) && w.DisplayCutout is { } k) Max(k.SafeInsetLeft, k.SafeInsetTop, k.SafeInsetRight, k.SafeInsetBottom); if (bars) Max(w.SystemWindowInsetLeft, w.SystemWindowInsetTop, w.SystemWindowInsetRight, w.SystemWindowInsetBottom); cut = (l, t, r, b); Place(); } (int l, int t, int r, int b) cut; internal void Sized(int w, int h) { viewW = Math.Max(1, w); viewH = Math.Max(1, h); Place(); } void Place() { float kx = (float)Screen.width / viewW, ky = (float)Screen.height / viewH; safe = new Rect(cut.l * kx, cut.b * ky, (viewW - cut.l - cut.r) * kx, (viewH - cut.t - cut.b) * ky); }
    int Net() { try { var m = (ConnectivityManager)GetSystemService(ConnectivityService); var c = m.GetNetworkCapabilities(m.ActiveNetwork); return c == null ? 0 : c.HasTransport(TransportType.Cellular) ? 1 : 2; } catch (Java.Lang.Exception) { return 2; } }
    // --- touches and keys
    internal bool Touch(MotionEvent e) { if (game?.Going != true) return true; float kx = (float)Screen.width / viewW, ky = (float)Screen.height / viewH; int h = Screen.height; bool mouse = e.GetToolType(0) == MotionEventToolType.Mouse; void One(int i, TouchPhase p) { int id = e.GetPointerId(i); var at = new Vector2(e.GetX(i) * kx, h - e.GetY(i) * ky); int b = mouse && (e.ButtonState & MotionEventButtonState.Secondary) != 0 ? 1 : 0; Host.Post(() => Input.FeedPointer(id, at, p, !mouse, b)); } switch (e.ActionMasked) { case MotionEventActions.Down or MotionEventActions.PointerDown: One(e.ActionIndex, TouchPhase.Began); break; case MotionEventActions.Up or MotionEventActions.PointerUp: One(e.ActionIndex, TouchPhase.Ended); break; case MotionEventActions.Move: for (int i = 0; i < e.PointerCount; i++) One(i, TouchPhase.Moved); break; case MotionEventActions.Cancel: for (int i = 0; i < e.PointerCount; i++) One(i, TouchPhase.Canceled); break; } return true; }
    static KeyCode Map(Keycode k) => k switch { >= Keycode.A and <= Keycode.Z => KeyCode.A + (k - Keycode.A), >= Keycode.Num0 and <= Keycode.Num9 => KeyCode.Alpha0 + (k - Keycode.Num0), Keycode.Space => KeyCode.Space, Keycode.Enter => KeyCode.Return, Keycode.Tab => KeyCode.Tab, Keycode.Del => KeyCode.Backspace, Keycode.Escape => KeyCode.Escape, Keycode.DpadUp => KeyCode.UpArrow, Keycode.DpadDown => KeyCode.DownArrow, Keycode.DpadLeft => KeyCode.LeftArrow, Keycode.DpadRight => KeyCode.RightArrow, Keycode.ShiftLeft => KeyCode.LeftShift, Keycode.ShiftRight => KeyCode.RightShift, Keycode.CtrlLeft => KeyCode.LeftControl, Keycode.AltLeft => KeyCode.LeftAlt, _ => KeyCode.None };
    public override bool DispatchKeyEvent(KeyEvent e) { if (hard?.Key(e) == true) return true; if (type == null && e.KeyCode != Keycode.Back && Map(e.KeyCode) is not KeyCode.None and var k && e.Action is KeyEventActions.Down or KeyEventActions.Up) { bool d = e.Action == KeyEventActions.Down; int u = e.UnicodeChar; Host.Post(() => { Input.FeedKey(Map(e.KeyCode), d); if (d && u > 0) Input.FeedText(((char)u).ToString()); }); return true; } return base.DispatchKeyEvent(e); }
    public override bool DispatchGenericMotionEvent(MotionEvent e) { if (hard?.Motion(e) == true) return true; if (e.Action == MotionEventActions.Scroll) { float y = e.GetAxisValue(Axis.Vscroll); Host.Post(() => Input.FeedScroll(y)); return true; } return base.DispatchGenericMotionEvent(e); }
    public override void OnBackPressed() => GoBack(); internal void GoBack() { if (type != null) { var k = typing; TypeEnd(); Host.Post(() => k?.Close(TouchScreenKeyboard.Status.Canceled)); return; } Host.Post(() => { Input.FeedKey(KeyCode.Escape, true); Host.Post(() => Input.FeedKey(KeyCode.Escape, false)); }); } sealed class Back(GameActivity a) : Java.Lang.Object, global::Android.Window.IOnBackInvokedCallback { public void OnBackInvoked() => a.GoBack(); }
    // --- the phone's keyboard, with a line above it that shows what is typed
    LinearLayout type; EditText edit; TouchScreenKeyboard typing; void Type(TouchScreenKeyboard k) { if (type != null) TypeEnd(); if (!k.active) return; typing = k; float d = Resources.DisplayMetrics.Density; int P(float x) => (int)(x * d); type = new LinearLayout(this) { Orientation = Orientation.Horizontal }; type.SetBackgroundColor(Color.Rgb(36, 40, 47)); type.SetPadding(P(8), P(6), P(8), P(6)); edit = new EditText(this) { Text = k.text, Hint = k.placeholder }; edit.SetTextColor(Color.White); edit.SetHintTextColor(Color.Argb(140, 255, 255, 255)); int t = (int)k.type; edit.InputType = k.secure ? InputTypes.ClassText | InputTypes.TextVariationPassword : k.type switch { TouchScreenKeyboardType.NumberPad => InputTypes.ClassNumber, TouchScreenKeyboardType.DecimalPad => InputTypes.ClassNumber | InputTypes.NumberFlagDecimal, TouchScreenKeyboardType.PhonePad => InputTypes.ClassPhone, TouchScreenKeyboardType.EmailAddress => InputTypes.ClassText | InputTypes.TextVariationEmailAddress, TouchScreenKeyboardType.URL => InputTypes.ClassText | InputTypes.TextVariationUri, _ => InputTypes.ClassText | (k.multiline ? InputTypes.TextFlagMultiLine : 0) }; edit.ImeOptions = (ImeAction)((int)(k.multiline ? ImeAction.None : ImeAction.Done) | (int)ImeFlags.NoExtractUi); if (k.characterLimit > 0) edit.SetFilters([new InputFilterLengthFilter(k.characterLimit)]);
        edit.SetSelection(Math.Clamp(k.selection.start, 0, edit.Text.Length), Math.Clamp(k.selection.start + k.selection.length, 0, edit.Text.Length)); edit.TextChanged += (_, _) => { var s = edit?.Text ?? ""; Host.Post(() => { if (k.active) k.Typed(s); }); }; void Done() { TypeEnd(); Host.Post(() => { if (k.active) k.Close(TouchScreenKeyboard.Status.Done); }); } edit.EditorAction += (_, e) => { e.Handled = true; Done(); }; type.AddView(edit, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1)); var ok = new Button(this) { Text = "OK" }; ok.Click += (_, _) => Done(); type.AddView(ok, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent)); var lp = new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent, GravityFlags.Bottom); root.AddView(type, lp); var bar = type; type.SetOnApplyWindowInsetsListener(new Above(bar)); type.RequestApplyInsets(); edit.RequestFocus(); edit.Post(() => ((InputMethodManager)GetSystemService(InputMethodService)).ShowSoftInput(edit, 0)); }
    sealed class Above(View bar) : Java.Lang.Object, View.IOnApplyWindowInsetsListener { public WindowInsets OnApplyWindowInsets(View v, WindowInsets i) { int b = OperatingSystem.IsAndroidVersionAtLeast(30) ? i.GetInsets(WindowInsets.Type.Ime()).Bottom : i.SystemWindowInsetBottom; if (bar.LayoutParameters is FrameLayout.LayoutParams p && p.BottomMargin != b) { p.BottomMargin = b; bar.LayoutParameters = p; } return i; } }
    void TypeEnd() { if (type == null) return; ((InputMethodManager)GetSystemService(InputMethodService)).HideSoftInputFromWindow(edit.WindowToken, 0); root.RemoveView(type); type = null; edit = null; typing = null; Bars(); }
    // --- coming and going
    protected override void OnPause() { hard?.Front(false); if (view != null) { view.QueueEvent(new Java.Lang.Runnable(() => game.Front(false))); view.OnPause(); } Star3D.Sound.Active(false); base.OnPause(); } protected override void OnResume() { base.OnResume(); hard?.Front(true); hard?.Check(); Star3D.Sound.Active(true); if (view != null) { view.OnResume(); view.QueueEvent(new Java.Lang.Runnable(() => game.Front(true))); } Bars(); } public override void OnLowMemory() { base.OnLowMemory(); Host.Post(App_.LowMemory); }
    static (int, int, byte[])? Decode(byte[] d) { var o = new BitmapFactory.Options { InJustDecodeBounds = true }; BitmapFactory.DecodeByteArray(d, 0, d.Length, o); if (o.OutWidth <= 0) return null; int s = 1; while (Math.Max(o.OutWidth, o.OutHeight) / s > 4096) s *= 2; o = new BitmapFactory.Options { InPremultiplied = false, InPreferredConfig = Bitmap.Config.Argb8888, InSampleSize = s, InScaled = false }; using var b = BitmapFactory.DecodeByteArray(d, 0, d.Length, o); if (b == null) return null; int w = b.Width, h = b.Height; var px = new byte[w * h * 4]; if (global::Android.Runtime.JNIEnv.Handle != 0 && b.LockPixels() is not 0 and var ptr) { int row = b.RowBytes; for (int y = 0; y < h; y++) Marshal.Copy(ptr + (h - 1 - y) * row, px, y * w * 4, w * 4); b.UnlockPixels(); } b.Recycle(); return (w, h, px); }

    private Senses senses;

    public override void OnRequestPermissionsResult(int c, string[] p, Permission[] r)
    {
        base.OnRequestPermissionsResult(c, p, r);
        senses?.Answer(c, r);
    }
}
sealed class Surface_(GameActivity a) : GLSurfaceView(a) { public override bool OnTouchEvent(MotionEvent e) => a.Touch(e); public override WindowInsets OnApplyWindowInsets(WindowInsets i) { a.Insets(i); return base.OnApplyWindowInsets(i); } protected override void OnSizeChanged(int w, int h, int ow, int oh) { base.OnSizeChanged(w, h, ow, oh); a.Sized(w, h); float k = QualitySettings.SurfaceScale; if (k < .99f) Holder.SetFixedSize(Math.Max(1, (int)(w * k)), Math.Max(1, (int)(h * k))); } }
/// The game itself, on its own drawing thread.
sealed class Game : Java.Lang.Object, GLSurfaceView.IRenderer {
    readonly GameActivity act; readonly GamePack pack; public GameSettings Setup { get; } public Bitmap Splash { get; } public bool Going { get; private set; } bool front = true, broken; int w = 1, h = 1, frames; readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew(); double last, next, fpsAt; readonly LinkedList<string> lines = new(); float fps; readonly GameScreen screen = new(); readonly Beat beat = new();
    readonly Haste haste; public Game(GameActivity a) { act = a; haste = new(a.ApplicationContext); Star3D.Debug.logReceived += Log; pack = Open(); App_.isEditor = false; pack.Use(pack.Settings); Setup = GameSettings.now; if (Setup.splashPicture?.guid is { } g && pack.PathOf(g) is { } p) { var b = pack.Read(p); Splash = BitmapFactory.DecodeByteArray(b, 0, b.Length); } }
    GamePack Open() { try { using var f = act.Assets.OpenFd("game.s3d"); return new GamePack(System.IO.File.OpenHandle(act.ApplicationInfo.SourceDir), f.StartOffset); } catch (Java.IO.IOException) { /* stored packed: copied out once for each version */ var v = act.PackageManager.GetPackageInfo(act.PackageName, 0); var to = Path.Combine(act.CodeCacheDir.AbsolutePath, "game-" + v.LastUpdateTime); if (!System.IO.File.Exists(to)) { using (var i = act.Assets.Open("game.s3d")) using (var o = System.IO.File.Create(to + ".part")) i.CopyTo(o); System.IO.File.Move(to + ".part", to, true); } return new GamePack(System.IO.File.OpenHandle(to)); } }
    void Log(string s, string t, LogType k) { if (k is LogType.Log) global::Android.Util.Log.Info("Star3D", s); else global::Android.Util.Log.Error("Star3D", s + "\n" + t); if (Setup?.development == true) lock (lines) { lines.AddLast((k == LogType.Log ? "" : "! ") + s); while (lines.Count > 8) lines.RemoveFirst(); } }
    [DllImport("libEGL.so")] static extern nint eglGetProcAddress(string n); [DllImport("libEGL.so")] static extern nint eglGetCurrentDisplay(); [DllImport("libEGL.so")] static extern int eglSwapInterval(nint d, int n); int pace = 1; static nint gles; static nint Proc(string n) { var p = eglGetProcAddress(n); if (p == 0) { if (gles == 0) gles = NativeLibrary.Load("libGLESv3.so"); NativeLibrary.TryGetExport(gles, n, out p); } return p; }
    public void OnSurfaceCreated(IGL10 gl, EGLConfig c) { try { GL.Load(Proc); if (!Going && !broken) { var v = act.PackageManager.GetPackageInfo(act.PackageName, 0); App_.streamingAssetsPath = Path.Combine(act.FilesDir.AbsolutePath, "StreamingAssets"); pack.Unpack(App_.streamingAssetsPath, v.LastUpdateTime.ToString()); } } catch (Exception e) { broken = true; act.Fail(e); } pace = 1; }
    public void OnSurfaceChanged(IGL10 gl, int a, int b) { w = a; h = b; Screen.SetSize(a, b); act.RunOnUiThread(() => act.Sized(act.Window.DecorView.Width, act.Window.DecorView.Height)); if (!Going && !broken && start == null) start = pack.Steps().GetEnumerator(); }
    /// The game starts one step for each picture, so that the line on the first screen moves and the phone sees that the game is alive.
    IEnumerator<float> start; void Begin() { try { if (start.MoveNext()) { act.Far(start.Current); return; } start = null; QualitySettings.SetQualityLevel(QualitySettings.GetQualityLevel()); Going = true; last = clock.Elapsed.TotalSeconds; } catch (Exception e) { start = null; broken = true; act.Fail(e); } }
    public void Front(bool on) { if (front == on || !Going) return; front = on; if (!on) PlayerPrefs.Save(); Runtime.Focus(on); last = clock.Elapsed.TotalSeconds; }
    public void OnDrawFrame(IGL10 gl) { if (!Going) { if (start != null) Begin(); return; } int cap = App_.targetFrameRate; double now = clock.Elapsed.TotalSeconds; if (cap > 0 && cap < Host.refresh - 1) { if (now < next - .001) { Thread.Sleep((int)((next - now) * 1000)); now = clock.Elapsed.TotalSeconds; } next = Math.Max(next + 1.0 / cap, now); } float dt = beat.Next(now, 1 / Math.Max(30.0, Host.refresh)); last = now; if (beat.Pace != pace) { pace = beat.Pace; eglSwapInterval(eglGetCurrentDisplay(), pace); } try { Runtime.Tick(dt); screen.Draw(0, w, h); } catch (Exception e) { Star3D.Debug.LogException(e); } haste.Tell((clock.Elapsed.TotalSeconds - now) * 1000, 0, 1000 / Math.Max(30.0, Host.refresh) * pace); if (++frames == 2) act.Shown(); if (Setup.development && now - fpsAt > .5) { fps = (float)((frames - seen) / (now - fpsAt)); seen = frames; fpsAt = now; string s; lock (lines) s = string.Join("\n", lines); act.Say($"{fps:0} fps  {RenderPipeline.stats.batches} batches" + (s == "" ? "" : "\n" + s)); } } int seen;
}
