using Android.App; using Android.Content; using Android.Content.PM; using Android.Graphics; using Android.OS; using Android.Runtime; using Android.Text; using Android.Util; using Android.Views; using Android.Widget; using Lab; using Orientation = Android.Widget.Orientation; using LayoutDirection = Android.Views.LayoutDirection; using ClipboardManager = Android.Content.ClipboardManager;
namespace LabApp;
[Activity(MainLauncher = true, Exported = true, Theme = "@android:style/Theme.DeviceDefault.NoActionBar", WindowSoftInputMode = SoftInput.AdjustResize, ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.SmallestScreenSize | ConfigChanges.ScreenLayout | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.UiMode)]
public class MainActivity : Activity {
    LinearLayout root, body, left, chips, bar; HorizontalScrollView chipScroll; ScrollView outScroll; EditText code; TextView title, output; Button run, measure, copy; Task<Compiler> compiler; static IntPtr bench; bool ar, busy, keyboard, selfEdit; int ticket;
    int Dp(float v) => (int)(v * Resources.DisplayMetrics.Density + .5f);
    string L(string a, string e) => ar ? a : e;
    static string Iso(string s) => "\u2068" + s + "\u2069"; // keeps numbers and code in their own direction inside Arabic lines

    protected override void OnCreate(Bundle b) {
        base.OnCreate(b); bench = JNIEnv.FindClass("com/star4droid/lab/JavaBench"); ar = global::Java.Util.Locale.Default.Language == "ar"; Window.DecorView.LayoutDirection = ar ? LayoutDirection.Rtl : LayoutDirection.Ltr;
        root = new LinearLayout(this) { Orientation = Orientation.Vertical }; root.SetBackgroundColor(Color.ParseColor("#16191E"));
        title = Text(L("مختبر سي شارب على الهاتف", "C# on the phone"), 18); title.SetPadding(Dp(12), Dp(8), Dp(12), Dp(8)); root.AddView(title);
        body = new LinearLayout(this); root.AddView(body, new LinearLayout.LayoutParams(-1, 0, 1)); left = new LinearLayout(this) { Orientation = Orientation.Vertical };
        code = new EditText(this) { Typeface = Typeface.Monospace, Gravity = GravityFlags.Top | GravityFlags.Left, LayoutDirection = LayoutDirection.Ltr, TextDirection = TextDirection.Ltr, InputType = InputTypes.ClassText | InputTypes.TextFlagMultiLine | InputTypes.TextFlagNoSuggestions | InputTypes.TextVariationVisiblePassword };
        code.Typeface = Typeface.Monospace; code.SetSingleLine(false); code.SetHorizontallyScrolling(true); code.SetTextSize(ComplexUnitType.Sp, 14); code.SetTextColor(Color.White); code.SetBackgroundColor(Color.ParseColor("#0E1013")); code.SetPadding(Dp(10), Dp(8), Dp(10), Dp(8)); code.ImeOptions = Android.Views.InputMethods.ImeAction.None | (Android.Views.InputMethods.ImeAction)Android.Views.InputMethods.ImeFlags.NoExtractUi;
        code.Text = GetSharedPreferences("lab", FileCreationMode.Private).GetString("code", null) ?? Compiler.Sample; left.AddView(code, new LinearLayout.LayoutParams(-1, 0, 1));
        chips = new LinearLayout(this) { LayoutDirection = LayoutDirection.Ltr }; chipScroll = new HorizontalScrollView(this) { LayoutDirection = LayoutDirection.Ltr }; chipScroll.AddView(chips); left.AddView(chipScroll, new LinearLayout.LayoutParams(-1, Dp(48)));
        output = Text(L("عدّل الكود ثم اضغط «شغّل». الترجمة والإكمال يعملان داخل الهاتف، بلا إنترنت.\n\n«قياس» يأخذ دقيقة أو أكثر.", "Edit the code, then press Run. Compiling and completion happen on the phone, offline.\n\nMeasure takes a minute or more."), 15); output.SetTextIsSelectable(true); output.SetPadding(Dp(12), Dp(8), Dp(12), Dp(8)); outScroll = new ScrollView(this); outScroll.AddView(output, new ViewGroup.LayoutParams(-1, -2));
        body.AddView(left); body.AddView(outScroll);
        bar = new LinearLayout(this); bar.SetPadding(Dp(4), Dp(4), Dp(4), Dp(4)); run = Btn(L("شغّل", "Run"), Run); measure = Btn(L("قياس", "Measure"), Measure); copy = Btn(L("نسخ النتيجة", "Copy result"), () => { ((ClipboardManager)GetSystemService(ClipboardService)).PrimaryClip = ClipData.NewPlainText("lab", output.Text); Toast.MakeText(this, L("نُسخت", "Copied"), ToastLength.Short).Show(); }); root.AddView(bar, new LinearLayout.LayoutParams(-1, -2));
        SetContentView(root); root.SetOnApplyWindowInsetsListener(new Insets(this)); if (OperatingSystem.IsAndroidVersionAtLeast(30)) Window.SetDecorFitsSystemWindows(false); Arrange();
        code.AfterTextChanged += (_, _) => { if (!selfEdit) Suggest(); };
        compiler = Task.Run(() => { var c = new Compiler(Assets.List("refs").Select(n => { using var s = Assets.Open("refs/" + n); using var m = new MemoryStream(); s.CopyTo(m); return m.ToArray(); })); c.Complete(Compiler.Sample, 200, out _); return c; }); // warms up in the background
    }
    TextView Text(string s, float sp) { var t = new TextView(this) { Text = s }; t.SetTextSize(ComplexUnitType.Sp, sp); t.SetTextColor(Color.White); t.TextDirection = ar ? TextDirection.Rtl : TextDirection.Ltr; t.TextAlignment = TextAlignment.ViewStart; return t; }
    Button Btn(string s, Action a) { var v = new Button(this) { Text = s }; v.SetAllCaps(false); v.SetMinHeight(Dp(48)); v.SetMinimumHeight(Dp(48)); v.SetMaxLines(2); v.SetTextSize(ComplexUnitType.Sp, 15); v.Click += (_, _) => a(); bar.AddView(v, new LinearLayout.LayoutParams(0, -1, 1)); return v; }
    /// Portrait stacks the panels, a wide window puts them side by side; the keyboard hides the result panel so the code stays readable.
    public void Arrange() {
        var c = Resources.Configuration; bool wide = c.ScreenWidthDp > c.ScreenHeightDp && c.ScreenWidthDp >= 560; body.Orientation = wide ? Orientation.Horizontal : Orientation.Vertical;
        left.LayoutParameters = wide ? new LinearLayout.LayoutParams(0, -1, 3) : new LinearLayout.LayoutParams(-1, 0, 3); outScroll.LayoutParameters = wide ? new LinearLayout.LayoutParams(0, -1, 2) : new LinearLayout.LayoutParams(-1, 0, 2);
        bool tight = keyboard && !wide; outScroll.Visibility = tight ? ViewStates.Gone : ViewStates.Visible; title.Visibility = keyboard || c.ScreenHeightDp < 420 ? ViewStates.Gone : ViewStates.Visible; bar.Visibility = keyboard && c.ScreenHeightDp < 420 ? ViewStates.Gone : ViewStates.Visible;
    }
    public override void OnConfigurationChanged(Android.Content.Res.Configuration n) { base.OnConfigurationChanged(n); Arrange(); }
    protected override void OnPause() { base.OnPause(); GetSharedPreferences("lab", FileCreationMode.Private).Edit().PutString("code", code.Text).Apply(); }
    sealed class Insets(MainActivity a) : global::Java.Lang.Object, View.IOnApplyWindowInsetsListener {
        public WindowInsets OnApplyWindowInsets(View v, WindowInsets i) {
            if (OperatingSystem.IsAndroidVersionAtLeast(30)) { var s = i.GetInsets(WindowInsets.Type.SystemBars() | WindowInsets.Type.DisplayCutout() | WindowInsets.Type.Ime()); v.SetPadding(s.Left, s.Top, s.Right, s.Bottom); a.keyboard = i.IsVisible(WindowInsets.Type.Ime()); }
            else {
#pragma warning disable CA1422, CS0618
                v.SetPadding(i.SystemWindowInsetLeft, i.SystemWindowInsetTop, i.SystemWindowInsetRight, i.SystemWindowInsetBottom); a.keyboard = i.SystemWindowInsetBottom > a.Dp(120);
#pragma warning restore CA1422, CS0618
            }
            v.Post(a.Arrange); return i; } }
    async void Suggest() {
        int my = ++ticket; string s = code.Text; int at = code.SelectionStart; await Task.Delay(120); if (my != ticket || at < 0) return;
        List<string> list; try { var c = await compiler; list = await Task.Run(() => c.Complete(s, at, out _)); } catch (Exception) { return; } if (my != ticket) return;
        chips.RemoveAllViews(); chipScroll.ScrollTo(0, 0); foreach (var name in list.Take(30)) { var t = new TextView(this) { Text = name, Gravity = GravityFlags.Center, Typeface = Typeface.Monospace, Clickable = true }; t.SetTextSize(ComplexUnitType.Sp, 14); t.SetTextColor(Color.ParseColor("#9BE3EA")); t.SetPadding(Dp(12), 0, Dp(12), 0); t.SetMinWidth(Dp(48)); t.Click += (_, _) => Insert(name); chips.AddView(t, new LinearLayout.LayoutParams(-2, Dp(48))); }
    }
    void Insert(string name) { int e = code.SelectionStart, s = e; var t = code.Text; while (s > 0 && (char.IsLetterOrDigit(t[s - 1]) || t[s - 1] == '_')) s--; selfEdit = true; code.EditableText.Replace(s, e, name); selfEdit = false; ticket++; chips.RemoveAllViews(); }
    void Busy(bool on) { busy = on; run.Enabled = measure.Enabled = !on; if (on) Window.AddFlags(WindowManagerFlags.KeepScreenOn); else Window.ClearFlags(WindowManagerFlags.KeepScreenOn); }
    void HideKeyboard() => ((Android.Views.InputMethods.InputMethodManager)GetSystemService(InputMethodService)).HideSoftInputFromWindow(code.WindowToken, 0);
    async void Run() { if (busy) return; Busy(true); HideKeyboard(); output.Text = L("يترجم...", "Compiling..."); string s = code.Text, r; try { var c = await compiler; r = await Task.Run(() => c.Run(s)); } catch (Exception e) { r = e.ToString(); } output.Text = r; Busy(false); }
    static double CallJava(string m, params int[] a) => JNIEnv.CallStaticDoubleMethod(bench, JNIEnv.GetStaticMethodID(bench, m, "(" + new string('I', a.Length) + ")D"), a.Select(x => new JValue(x)).ToArray());
    async void Measure() {
        if (busy) return; Busy(true); HideKeyboard(); var log = new System.Text.StringBuilder(); void Row(string k, string v) => RunOnUiThread(() => { log.AppendLine(k + ": " + Iso(v)); output.Text = log + "\n" + L("يقيس...", "Measuring..."); });
        var names = new Dictionary<string, string> { ["compile200first"] = L("ترجمة 200 سكربت، أول مرة", "Compile 200 scripts, first time"), ["compile200"] = L("ترجمة 200 سكربت، أسرع مرة", "Compile 200 scripts, best"), ["editOne"] = L("تعديل دالة واحدة", "One changed method"), ["hotReload"] = L("تعديل اللعبة وهي تعمل", "Hot reload"), ["completion"] = L("الإكمال التلقائي", "Completion"), ["math"] = L("حسابات سي شارب", "C# math") };
        try { Row(L("الجهاز", "Device"), $"{Build.Manufacturer} {Build.Model}, Android {Build.VERSION.Release}"); Row(L("المعالج", "Processor"), $"{(System.Environment.Is64BitProcess ? "64" : "32")}-bit, {System.Environment.ProcessorCount} cores"); var c = await compiler;
            await Task.Run(() => { void Try(string n, Func<string> f) { try { Row(n, f()); } catch (Exception e) { Row(n, L("لا يعمل", "failed") + " (" + e.GetType().Name + ")"); } }
                try { c.Measure((k, v) => Row(names[k], v)); } catch (Exception e) { Row(L("خطأ", "Error"), e.Message); }
                Try(L("حسابات جافا", "Java math"), () => $"{CallJava("math"):0} ms"); foreach (int n in new[] { 500, 2000 }) { Try(L($"المكتبة الحالية، {n} صندوق", $"Current library, {n} boxes"), () => $"{CallJava("bullet", n):0.0} ms"); if (System.Environment.Is64BitProcess) foreach (int t in new[] { 1, 3 }) Try(L($"إنفيديا، {n} صندوق، خيوط {t}", $"PhysX, {n} boxes, threads {t}"), () => $"{CallJava("physx", n, t):0.0} ms"); } if (!System.Environment.Is64BitProcess) Row(L("إنفيديا", "PhysX"), L("لا توجد نسخة 32 بت", "no 32-bit build")); });
            var mi = new Android.OS.Debug.MemoryInfo(); Android.OS.Debug.GetMemoryInfo(mi); Row(L("الذاكرة المستعملة", "Memory used"), $"{mi.TotalPss / 1024} MB"); } catch (Exception e) { Row(L("خطأ", "Error"), e.ToString()); }
        output.Post(() => { output.Text = log + "\n" + L("انتهى. اضغط «نسخ النتيجة» وأرسلها لي.", "Done. Copy the result and send it."); Busy(false); });
    }
}
