using Avalonia; using Avalonia.Controls; using Avalonia.Input; using Avalonia.Layout; using Avalonia.Media; using Avalonia.Threading; using System.Globalization; using System.Text.Json.Nodes; using System.Text.RegularExpressions;
namespace Star3D.Editor; using Rect = Avalonia.Rect; using TextAlignment = Avalonia.Media.TextAlignment;
/// Everything that takes its time. What may go on beside the person's own work is shown in a thin line at the top; several are shown at once, side by side.
static class Works {
    /// One of them. at goes from 0 to 1, below 0 nobody knows how far it is.
    public sealed class Work(string name) : IDisposable { public string Name = name, Text; public float At = -1; internal long since = Environment.TickCount64; internal bool shown; public void Set(float at, string text = null) { At = at; Text = text; Tell(); } public void Dispose() { lock (all) all.Remove(this); Tell(); } }
    static readonly List<Work> all = new(); public static event Action Changed; static bool told;
    public static Work Begin(string name) { var w = new Work(name); lock (all) all.Add(w); Tell(); return w; } static void Tell() { if (told) return; told = true; Dispatcher.UIThread.Post(() => { told = false; Changed?.Invoke(); }, DispatcherPriority.Background); }
    /// Those that already take longer than a blink.
    public static Work[] Now { get { lock (all) { long t = Environment.TickCount64; foreach (var w in all) if (t - w.since > 180) w.shown = true; return all.Where(w => w.shown).ToArray(); } } } public static bool Any { get { lock (all) return all.Count > 0; } }
    static Work pictures; internal static void Pictures() { int left = PictureWork.Left; if (left == 0) { if (pictures != null) { pictures.Dispose(); pictures = null; } return; } pictures ??= Begin(L.T("Preparing pictures")); var (d, n) = PictureWork.Count; pictures.At = PictureWork.At; pictures.Text = $"\u2066{d} / {n}\u2069"; }
    /// Lets the screen draw and hear touches before the work goes on.
    public static async Task Breathe() { await Task.Delay(1); await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background); }
}
/// The thin line itself, with what is being done written above it. It is cut into as many pieces as there are things going on.
sealed class WorkBar : Control {
    readonly DispatcherTimer beat; Works.Work[] now = []; readonly Dictionary<Works.Work, double> seen = new(); static readonly IBrush back = new SolidColorBrush(Avalonia.Media.Color.FromArgb(200, 24, 27, 31)), cut = new SolidColorBrush(Avalonia.Media.Color.FromArgb(255, 150, 156, 164)), rest = new SolidColorBrush(Avalonia.Media.Color.FromArgb(255, 62, 68, 76));
    public WorkBar() { IsHitTestVisible = false; IsVisible = false; VerticalAlignment = VerticalAlignment.Top; Height = S.Pt(11.5) * 1.35 + 7; beat = new DispatcherTimer(TimeSpan.FromMilliseconds(50), DispatcherPriority.Render, (_, _) => Beat()); AttachedToVisualTree += (_, _) => { Works.Changed += Look; PictureWork.Arrived += Late; Look(); }; DetachedFromVisualTree += (_, _) => { Works.Changed -= Look; PictureWork.Arrived -= Late; beat.Stop(); }; }
    void Late() => Dispatcher.UIThread.Post(Look, DispatcherPriority.Background); void Look() { Works.Pictures(); if (Works.Any) { if (!beat.IsEnabled) beat.Start(); } else Beat(); }
    void Beat() { Works.Pictures(); now = Works.Now; IsVisible = now.Length > 0; if (!Works.Any) { beat.Stop(); seen.Clear(); } if (IsVisible) InvalidateVisual(); }
    /// The middle of the editor. The words stand over it only, so that no tab or button is hidden.
    public Control Over;
    public override void Render(DrawingContext c) {
        if (now.Length == 0) return; double w = Bounds.Width, gap = 6, one = (w - gap * (now.Length - 1)) / now.Length, thick = 2.5; bool rtl = FlowDirection == FlowDirection.RightToLeft; var v = Over is { IsVisible: true, Bounds.Width: > 80 } o ? o.Bounds : new Rect(0, 0, w, 0); double say = v.Width / now.Length;
        c.DrawRectangle(back, null, new Rect(v.X, 0, v.Width, Bounds.Height)); c.DrawRectangle(cut, null, new Rect(0, 0, w, thick));
        for (int i = 0; i < now.Length; i++) { var k = now[i]; double x = i * (one + gap), at = v.X + i * say; var s = k.Name + (string.IsNullOrEmpty(k.Text) ? "" : "  " + k.Text) + (k.At > 0 ? $"  \u2066{k.At * 100:0}%\u2069" : "");
            var t = new FormattedText(s, CultureInfo.CurrentUICulture, rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight, new Typeface(C.Font), S.Pt(11.5), C.Text) { MaxTextWidth = Math.Max(20, say - 16), MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis, TextAlignment = rtl ? TextAlignment.Right : TextAlignment.Left }; using (rtl ? c.PushTransform(new Matrix(-1, 0, 0, 1, at * 2 + say, 0)) : default(IDisposable)) c.DrawText(t, new(at + 8, thick + 2));
            c.DrawRectangle(rest, null, new Rect(x, 0, one, thick)); double had = seen.GetValueOrDefault(k), to = k.At < 0 ? 0 : k.At; had += (to - had) * .35; seen[k] = had;
            if (k.At >= 0) { if (had > .004) c.DrawRectangle(C.Accent, null, new Rect(x, 0, Math.Max(3, one * had), thick)); } else { double run = Environment.TickCount64 % 1400 / 1400.0, a = Math.Max(0, run * 1.35 - .35), b = Math.Min(1, run * 1.35); c.DrawRectangle(C.Accent, null, new Rect(x + one * a, 0, Math.Max(3, one * (b - a)), thick)); } } }
}
/// A small box over the whole editor for work that nobody may touch anything during. It draws itself before the work begins.
sealed class WaitBox : Border {
    readonly TextBlock says = Ui.Text("", 13, C.Dim); readonly Bar bar = new(); readonly Control made; public bool Cancelled { get; private set; } static WaitBox open; public static bool Open => open != null; bool shut;
    WaitBox(string title, bool stop) {
        Background = new SolidColorBrush(Avalonia.Media.Color.FromArgb(150, 0, 0, 0)); Focusable = true; var t = Ui.Text(title, 16, w: FontWeight.SemiBold); t.TextWrapping = TextWrapping.Wrap; says.TextWrapping = TextWrapping.NoWrap; says.TextTrimming = TextTrimming.CharacterEllipsis; says.MinHeight = S.Pt(13) * 1.5;
        var p = new StackPanel { Spacing = 10 }; p.Children.Add(t); p.Children.Add(bar); p.Children.Add(says); if (stop) p.Children.Add(new Btn("x", L.T("Cancel"), () => { Cancelled = true; }, back: C.Raised) { HorizontalAlignment = HorizontalAlignment.Right });
        Child = new Border { Background = C.Panel, CornerRadius = new(14), Padding = new(18, 16), Margin = new(24), MaxWidth = 400, MinWidth = 240, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Stretch, Child = p, BoxShadow = new BoxShadows(new BoxShadow { Blur = 24, Color = Avalonia.Media.Color.FromArgb(120, 0, 0, 0), OffsetY = 6 }) };
        PointerPressed += (_, e) => e.Handled = true; PointerReleased += (_, e) => e.Handled = true; PointerMoved += (_, e) => e.Handled = true; PointerWheelChanged += (_, e) => e.Handled = true; made = this; }
    /// Puts the box on the screen and waits until it can be seen.
    public static async Task<WaitBox> Show(Control near, string title, bool stop = false) { open?.Shut(); var b = new WaitBox(title, stop); Root.Now?.Cover(b); open = b; await Works.Breathe(); await Task.Delay(30); return b; }
    /// The same for code that does not wait. What is on the screen has to be drawn by hand then.
    internal static WaitBox Now(string title, bool stop) { open?.Shut(); var b = new WaitBox(title, stop); Root.Now?.Cover(b); open = b; return b; }
    public async Task Step(string text, float at) { Set(text, at); await Works.Breathe(); } internal static string Last; public void Set(string text, float at) { says.Text = Last = text ?? ""; bar.At = at; } public void Shut() { if (shut) return; shut = true; if (open == this) open = null; (Parent as Panel)?.Children.Remove(this); }
    sealed class Bar : Control { double at = -1; readonly DispatcherTimer t; public double At { set { at = value; InvalidateVisual(); } } public Bar() { Height = 5; t = new(TimeSpan.FromMilliseconds(40), DispatcherPriority.Render, (_, _) => { if (at < 0) InvalidateVisual(); }); AttachedToVisualTree += (_, _) => t.Start(); DetachedFromVisualTree += (_, _) => t.Stop(); } public override void Render(DrawingContext c) { double w = Bounds.Width; c.DrawRectangle(C.Raised, null, new RoundedRect(new Rect(Bounds.Size), 2.5)); if (at >= 0) { if (at > 0) c.DrawRectangle(C.Accent, null, new RoundedRect(new Rect(0, 0, Math.Max(5, w * Math.Min(1, at)), 5), 2.5)); return; } double run = Environment.TickCount64 % 1400 / 1400.0, a = Math.Max(0, run * 1.35 - .35), b = Math.Min(1, run * 1.35); c.DrawRectangle(C.Accent, null, new RoundedRect(new Rect(w * a, 0, Math.Max(5, w * (b - a)), 5), 2.5)); } }
}
/// Loads files and all that they lead to in small bites: reading and taking apart beside the screen, then the things themselves one after the other, those that others need first.
static class Warmup {
    public static async Task Load(IEnumerable<string> guids, Func<string, float, Task> step, Func<bool> stop = null, int most = 4000) {
        var p = Project.Current; var list = guids.Where(g => g != null).Distinct().ToList(); if (list.Count == 0) return; var order = new List<string>(); int found = 0; var had = Assets.Loaded.Where(a => a.guid != null).Select(a => a.guid).ToHashSet();
        var read = Task.Run(() => { var seen = new HashSet<string>(had); var q = new Queue<string>(list); while (q.TryDequeue(out var g) && order.Count < most) { if (!seen.Add(g)) continue; if (stop?.Invoke() == true) return; if (p.PathOf(g) is not { } f) continue; foreach (var to in p.Ahead(g, f)) if (!seen.Contains(to)) q.Enqueue(to); order.Add(g); Volatile.Write(ref found, order.Count); } });
        while (!read.IsCompleted) { await step(L.F("Reading files: {0}", $"\u2066{Volatile.Read(ref found)}\u2069"), -1); await Task.WhenAny(read, Task.Delay(60)); } await read; var w = System.Diagnostics.Stopwatch.StartNew();
        for (int i = order.Count - 1; i >= 0; i--) { if (stop?.Invoke() == true) break; try { if (Assets.Get(order[i]) is PrefabAsset m) _ = m.Root; } catch (Exception e) { Debug.LogException(e); } if (w.ElapsedMilliseconds < 16) continue; int n = order.Count - i; await step(L.F("Loading files: {0}", $"\u2066{n} / {order.Count}\u2069"), n / (float)order.Count); w.Restart(); } p.Forget_(); }
}
/// What a game loads while it starts, remembered from the last time, so that it can be made ready before.
sealed class StartList {
    readonly Project p; readonly string at; JsonObject j; HashSet<string> had; static readonly Dictionary<string, StartList> all = new();
    StartList(Project p) { this.p = p; at = Path.Combine(p.Root, "Library", "Start.json"); try { j = File.Exists(at) ? JsonNode.Parse(File.ReadAllText(at)) as JsonObject : null; } catch (Exception e) when (e is IOException or System.Text.Json.JsonException) { } }
    public static StartList Of(Project p) { if (!all.TryGetValue(p.Root, out var l) || l.p != p) all[p.Root] = l = new(p); return l; }
    IEnumerable<string> First => p.AllFiles.Where(f => f.Contains("/Resources/") && (f.EndsWith(".asset") || f.EndsWith(".prefab") || f.EndsWith(".controller"))).Take(400).Select(p.GuidOf);
    public string[] Files => (j?["files"] is JsonArray a ? a.Select(x => (string)x) : First).Where(g => g != null).ToArray(); public bool Heavy => j == null ? p.AllFiles.Count() > 250 : ((double?)j["ms"] ?? 0) > 450 || (j["files"] as JsonArray)?.Count > 25;
    public void Begin() { had = Assets.Loaded.Where(a => a.guid != null).Select(a => a.guid).ToHashSet(); var asked = Files.Where(had.Contains).ToHashSet(); var mine = had; DispatcherTimer.RunOnce(() => { if (mine != had || !ReferenceEquals(Project.Current, p) || !EditorState.Playing) return; var now = Assets.Loaded.Where(a => a.guid != null && !a.guid.Contains('#') && !mine.Contains(a.guid)).Select(a => a.guid).Concat(asked).Where(g => p.PathOf(g) != null).Distinct().Take(3000).ToArray(); j ??= new(); j["files"] = new JsonArray(now.Select(g => (JsonNode)g).ToArray()); Save(); }, TimeSpan.FromSeconds(8)); }
    public void Took(double ms) { j ??= new(); j["ms"] = ms; j["files"] ??= new JsonArray(); Save(); } void Save() { try { Directory.CreateDirectory(Path.GetDirectoryName(at)); File.WriteAllText(at, j.ToJsonString()); } catch (IOException) { } }
}
/// The progress window of a tool. The tool works in one go, so the picture is brought up to date between its steps.
static class ToolWait { static WaitBox box; static long drawn, asked;
    public static bool Step(string title, string info, float at, bool stop) { if (title == null) { box?.Shut(); box = null; return false; } asked = Environment.TickCount64; bool fresh = box == null; if (fresh) { box = WaitBox.Now(title, stop); Dispatcher.UIThread.Post(Left, DispatcherPriority.Background); } if (!fresh && Environment.TickCount64 - drawn < 90) return box.Cancelled; box.Set(info, Math.Clamp(at, 0, 1)); try { Dispatcher.UIThread.RunJobs(stop ? DispatcherPriority.Input : DispatcherPriority.Render); } catch (InvalidOperationException) { } drawn = Environment.TickCount64; return box?.Cancelled == true; }
    /// Runs once the tool gave the interface back. A tool that works on from frame to frame keeps its box.
    static void Left() { if (box == null) return; if (Environment.TickCount64 - asked > 1500) { box.Shut(); box = null; } else DispatcherTimer.RunOnce(Left, TimeSpan.FromMilliseconds(500)); } }
