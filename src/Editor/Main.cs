using Avalonia; using Avalonia.Controls; using Avalonia.Input; using Avalonia.Interactivity; using Avalonia.Layout; using Avalonia.Media; using Avalonia.Platform.Storage; using Avalonia.Threading; using Avalonia.VisualTree; using Avalonia.Input.Platform; using System; using System.Collections.Generic; using System.Linq; using System.IO; using System.Text.Json.Nodes; using System.Threading.Tasks; using Star3D.InputSystem; using Star3D.Playables; using Star3D.Timeline; using Star3D.UI; using UnityEditor;
namespace Star3D.Editor; using Key = Avalonia.Input.Key;
using InputActionAsset = Star3D.InputSystem.InputActionAsset; using Grid = Avalonia.Controls.Grid;
using Rect = Avalonia.Rect; using Application = Star3D.Application; using Input = Star3D.Input; using Bounds = Star3D.Bounds;
public class App : Avalonia.Application {
    public static Func<string, byte[]> VideoPicture; /// Holds the screen upright or sideways: "auto", "tall" or "wide". Only phones have it.
    public static Action<string> Turn; public static string TurnWas => Prefs.Get("turn") ?? "auto";
    /// A window is waiting for a key or a controller button.
    public static bool Listening => ControlPicker.heard != null;
    public static string ProjectsDir = Path.Combine(Path.GetTempPath(), "Star3D"); public static string StateDir => Path.Combine(ProjectsDir, ".."); static Root root;
    public override void Initialize() { RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark; Styles.Add(new Avalonia.Themes.Fluent.FluentTheme()); Styles.Add(new Avalonia.Markup.Xaml.Styling.StyleInclude(new Uri("avares://Star3D.Editor/")) { Source = new("avares://AvaloniaEdit/Themes/Fluent/AvaloniaEdit.xaml") }); foreach (var (k, v) in new (string, IBrush)[] { ("TextControlBackgroundFocused", C.Field), ("TextControlBackgroundPointerOver", C.Field), ("TextControlBorderBrushFocused", C.Accent), ("TextControlBorderBrushPointerOver", C.Line), ("TextControlBackgroundDisabled", C.Panel), ("TextControlBorderBrushDisabled", C.Line), ("TextControlForegroundDisabled", C.Dim), ("TextControlForegroundFocused", C.Text), ("TextControlForegroundPointerOver", C.Text), ("TextControlPlaceholderForegroundFocused", C.Dim), ("TextControlPlaceholderForegroundPointerOver", C.Dim) }) Resources[k] = v; Texture2D.decoder = Thumbs.Decode; Application.isEditor = true; }
    public override void OnFrameworkInitializationCompleted() { Crash.Watch(); Prefs.Load(); L.Set(Prefs.Get("lang", System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar" ? "ar" : "en")); root = new Root(); if (ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IActivityApplicationLifetime ac) ac.MainViewFactory = () => { if (root.Parent is ContentControl was) was.Content = null; return root; }; else if (ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.ISingleViewApplicationLifetime s) s.MainView = root; else if (ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime d) d.MainWindow = new Window { Content = root, Width = 1280, Height = 800, Title = "Star3D Studio" }; base.OnFrameworkInitializationCompleted(); Crash.Offer(root); }
    public static void TextScale(double v) { v = Math.Clamp(v, .85, 2); if (Math.Abs(v - S.Scale) < .01) return; S.Scale = v; root?.Reload(); } public static bool Back() => root?.Back() ?? false; public static void Leaving() => root?.Leaving(); /// Draws everything on the screen again.
    public static void Pulse(int beat) => root?.Pulse(beat); }
/// Keeps the last unexpected stop in a file and offers it to the user at the next start.
public static class Crash { public static string Device = "", Version = ""; static string F => Path.Combine(App.ProjectsDir, "..", "last-crash.txt"); static bool on; public static void Watch() { if (on) return; on = true; AppDomain.CurrentDomain.UnhandledException += (_, e) => Write(e.ExceptionObject as Exception); TaskScheduler.UnobservedTaskException += (_, e) => { Debug.LogException(e.Exception.GetBaseException()); e.SetObserved(); }; Dispatcher.UIThread.UnhandledException += (_, e) => { e.Handled = true; Write(e.Exception); Debug.LogException(e.Exception); Ui.Toast(e.Exception.Message); }; }
    public static void Write(Exception e) { try { File.WriteAllText(F, $"Star3D Studio {Version}\n{Device}\n{GL.renderer} {GL.version}\n{DateTime.Now:u}\n\n{e}"); } catch (IOException) { } }
    internal static void Offer(Root r) { string t; try { if (!File.Exists(F)) return; t = File.ReadAllText(F); File.Delete(F); } catch (IOException) { return; } Dispatcher.UIThread.Post(() => { Control top = null; var x = new SelectableTextBlock { Text = t, FontSize = S.Pt(12), FontFamily = C.Mono, Foreground = C.Dim, TextWrapping = TextWrapping.Wrap, Margin = new(16, 8), FlowDirection = FlowDirection.LeftToRight }; top = Ui.Sheet(L.T("The app stopped unexpectedly last time"), Ui.Scroll(x), [new Btn(null, L.T("Close"), () => Ui.Close(top)), new Btn("copy", L.T("Copy details"), async () => { if (TopLevel.GetTopLevel(r)?.Clipboard is { } c) await c.SetTextAsync(t); Ui.Close(top); Ui.Toast(L.T("Copied")); }, true)]); }, DispatcherPriority.Background); } }
static class Prefs { static System.Text.Json.Nodes.JsonObject d = new(); static string F => Path.Combine(App.ProjectsDir, "..", "editor.json"); public static void Load() { try { d = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(F)).AsObject(); } catch (Exception) { d = new(); }  } public static string Get(string k, string v = "") => (string)d[k] ?? v; public static float Num(string k, float v) => float.TryParse(Get(k), System.Globalization.CultureInfo.InvariantCulture, out var f) ? f : v; public static void Set(string k, string v) { d[k] = v; try { Directory.CreateDirectory(App.ProjectsDir); Project.Write(F, d.ToJsonString()); } catch (IOException) { } } }
/// The page host: keeps content clear of the camera cutout, system bars and keyboard, and holds the overlay layer.
sealed class Root : UserControl { readonly Grid host = new(); readonly ContentControl page = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch }; public static double Keyboard; public Main Main; public static Root Now { get; private set; } public void Cover(Control c) => host.Children.Add(c); /// Shows the list of projects as it is now.
    public void Listed() { if (Main == null && opening == null && page.Content is Hub) page.Content = new Hub(this); }
    public Root() { Now = this; PictureWork.on = true; Background = C.Bg; FontFamily = C.Font; Foreground = C.Text; FlowDirection = L.Rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight; var layer = new Panel(); host.Background = C.Bg; host.Children.Add(page); host.Children.Add(layer); Ui.Host = host; Ui.Layer = layer; Content = host; KeyDown += Keys; page.Content = new Hub(this); }
    double test; public Action<double> fake; protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e) { base.OnAttachedToVisualTree(e); var t = TopLevel.GetTopLevel(this); if (t == null) return; TopLevel.SetAutoSafeAreaPadding(this, false); fake = h => { test = h; Pad(); }; repad = Pad; t.ScalingChanged += (_, _) => Pad(); void Pad() { var s = t.InsetsManager?.SafeAreaPadding ?? default; /* before the screen's density is known the margins come in pixels */ if (s.Top > 90 || s.Bottom > 90) { var p = s; s = new(Math.Min(p.Left, 60), Math.Min(p.Top, 40), Math.Min(p.Right, 60), Math.Min(p.Bottom, 40)); } double k = test > 0 ? test : t.InputPane?.OccludedRect.Height ?? 0; var want = new Thickness(s.Left, s.Top, s.Right, s.Bottom + k); if (Keyboard == k && host.Margin == want) return; Keyboard = k; /* the keyboard is measured from the top of the navigation bar */ host.Margin = want; Main?.Relayout(); if (k > 80) Editor.Main.Bring(this); } if (t.InsetsManager is { } im) { im.DisplayEdgeToEdgePreference = true; im.SafeAreaChanged += (_, _) => Pad(); } if (t.InputPane is { } ip) ip.StateChanged += (_, _) => Pad(); Pad(); t.BackRequested += (_, a) => { if (Back()) a.Handled = true; }; }
    Opening opening; /// Opens a project behind a cover, so nothing of it, or of the one before, is seen or touched until it is ready. False when it was cancelled or could not be read.
    public async Task<bool> OpenProject(string dir) { if (opening != null) return false; Ui.CloseAll(); var o = opening = new Opening(Path.GetFileName(dir)); host.Children.Add(o); Project p = null;
        try { await o.Step("Reading the files", .04); EditorState.Empty(); p = Project.Open(dir, false); await o.For(Task.Run(p.Scan)); p.Wear(); await o.Step("Opening the editor", .12); Main = new Main(this); page.Content = Main; await o.Breathe(); await Main.Start(o); Prefs.Set("last", dir); return true; }
        catch (Opening.Left) { p?.Drop(); CloseProject(); return false; } catch (Exception e) { Debug.LogException(e); p?.Drop(); CloseProject(); Ui.Toast(e.Message); return false; } finally { host.Children.Remove(o); opening = null; } }
    public void CloseProject() { if (EditorState.Playing) EditorState.Stop(); Main?.Dispose(); Main = null; Ui.CloseAll(); page.Content = new Hub(this); EditorState.Empty(); } public bool Back() { if (opening != null) { opening.Cancel(); return true; } if (Ui.Back()) return true; if (Main != null) return Main.Back(); return false; } /// While the app goes away or comes back, Android gives it a window of almost no size. Laying out for that breaks rows, so the last real size is kept.
    Size real; static bool Tiny(Size s) => s.Width < 80 || s.Height < 80; protected override Size MeasureOverride(Size a) { if (!Tiny(a) && !double.IsInfinity(a.Width) && !double.IsInfinity(a.Height)) real = a; else if (real != default) { try { base.MeasureOverride(real); } catch (Exception e) { Broken(e); } return new(Math.Min(a.Width, real.Width), Math.Min(a.Height, real.Height)); } try { return base.MeasureOverride(a); } catch (Exception e) { Broken(e); return a; } }
    protected override Size ArrangeOverride(Size a) { try { base.ArrangeOverride(Tiny(a) && real != default ? real : a); } catch (Exception e) { Broken(e); } return a; } int broke; void Broken(Exception e) { Debug.LogException(e); if (broke++ < 3) Dispatcher.UIThread.Post(() => { Settle(); Main?.Insp.Build(); }, DispatcherPriority.Background); }
    /// Draws again, and lays out again after coming back or when a button came out squeezed.
    Action repad; public void Pulse(int beat) { if (beat >= 8 && EditorState.Playing && !EditorState.Paused && !Squeezed()) return; repad?.Invoke(); host.InvalidateVisual(); if (beat < 6) Main?.View.Redraw(); if (beat is 1 or 4 || Squeezed()) Settle(); } void Settle() { InvalidateMeasure(); foreach (var c in this.GetVisualDescendants().OfType<Layoutable>().ToArray()) { c.InvalidateMeasure(); c.InvalidateArrange(); } }
    bool Squeezed() { foreach (var b in this.GetVisualDescendants().OfType<Btn>()) { if (!b.IsEffectivelyVisible || b.Opacity == 0 || !b.IsArrangeValid || b.Bounds.Width <= 0 && b.Bounds.X < -5000) continue; if (b.Bounds.Width < b.MinWidth - 1 || b.Bounds.Height < b.MinHeight - 1 || b.Label is { IsVisible: true } l && l.Bounds.Width < 9 && l.Text?.Length > 2) return true; } return false; } public void Leaving() { if (Main != null) Main.AutoSave(); }
    public void Reload() { Ui.CloseAll(); FlowDirection = L.Rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight; if (Main != null) { Main.Dispose(); Main = new Main(this); page.Content = Main; Main.Go(); } else page.Content = new Hub(this); }
    void Keys(object s, KeyEventArgs e) { if (opening != null) { e.Handled = true; return; } if (Main == null || e.Handled) return; bool c = e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Meta), typing_ = ControlPicker.heard != null && KeyMap(e.Key) is var hk && hk != KeyCode.None && ControlPicker.heard(hk); if (typing_) { e.Handled = true; return; } bool typing = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is TextBox or AvaloniaEdit.Editing.TextArea; if (EditorState.Playing && !typing) { if (KeyMap(e.Key) is var k && k != KeyCode.None) Input.FeedKey(k, true); if (!c) return; } if (c && e.Key == Key.K && !Ui.AnyOpen) { Finder.Open(Main); e.Handled = true; return; } if (c && e.Key == Key.S) { Main.Save(); e.Handled = true; } else if (typing) return; else if (!EditorState.Playing && UnityEditor.ShortcutManagement.ShortcutManager.Press(KeyMap(e.Key), c, e.KeyModifiers.HasFlag(KeyModifiers.Shift), e.KeyModifiers.HasFlag(KeyModifiers.Alt))) e.Handled = true; else if (c && e.Key == Key.Z) { if (e.KeyModifiers.HasFlag(KeyModifiers.Shift)) EditorState.Redo(); else EditorState.Undo(); e.Handled = true; } else if (c && e.Key == Key.Y) EditorState.Redo(); else if (c && e.Key == Key.D) Ops.Duplicate(); else if (c && e.Key == Key.P) Main.TogglePlay(); else if (e.Key == Key.Delete) Ops.Delete(); else if (e.Key == Key.F) Main.View.FocusOn(); else if (e.Key == Key.T) Main.SetTool(Tool.Rect); else if (e.Key is Key.Q or Key.W or Key.E or Key.R) Main.SetTool(e.Key == Key.Q ? Tool.Hand : e.Key == Key.W ? Tool.Move : e.Key == Key.E ? Tool.Rotate : Tool.Scale); else if (e.Key == Key.Escape) Back(); } protected override void OnKeyUp(KeyEventArgs e) { base.OnKeyUp(e); if (!EditorState.Playing && Main != null) UnityEditor.ShortcutManagement.ShortcutManager.Release(KeyMap(e.Key)); if (EditorState.Playing && KeyMap(e.Key) is var k && k != KeyCode.None) Input.FeedKey(k, false); }
    static KeyCode KeyMap(Avalonia.Input.Key k) => k switch { >= Key.A and <= Key.Z => KeyCode.A + (k - Key.A), >= Key.D0 and <= Key.D9 => KeyCode.Alpha0 + (k - Key.D0), Key.Space => KeyCode.Space, Key.Enter => KeyCode.Return, Key.Escape => KeyCode.Escape, Key.Up => KeyCode.UpArrow, Key.Down => KeyCode.DownArrow, Key.Left => KeyCode.LeftArrow, Key.Right => KeyCode.RightArrow, Key.LeftShift => KeyCode.LeftShift, Key.LeftCtrl => KeyCode.LeftControl, Key.LeftAlt => KeyCode.LeftAlt, Key.RightAlt => KeyCode.RightAlt, Key.LWin => KeyCode.LeftMeta, Key.RWin => KeyCode.RightMeta, Key.OemComma => KeyCode.Comma, Key.OemPeriod => KeyCode.Period, Key.OemMinus => KeyCode.Minus, Key.OemPlus => KeyCode.Equals, Key.Oem2 => KeyCode.Slash, Key.Oem1 => KeyCode.Semicolon, Key.OemQuotes => KeyCode.Quote, Key.OemOpenBrackets => KeyCode.LeftBracket, Key.OemCloseBrackets => KeyCode.RightBracket, Key.OemPipe => KeyCode.Backslash, Key.OemTilde => KeyCode.BackQuote, Key.Insert => KeyCode.Insert, Key.PageUp => KeyCode.PageUp, Key.PageDown => KeyCode.PageDown, Key.CapsLock => KeyCode.CapsLock, Key.NumLock => KeyCode.Numlock, Key.Scroll => KeyCode.ScrollLock, Key.Pause => KeyCode.Pause, Key.Apps => KeyCode.Menu, >= Key.NumPad0 and <= Key.NumPad9 => KeyCode.Keypad0 + (k - Key.NumPad0), Key.Add => KeyCode.KeypadPlus, Key.Subtract => KeyCode.KeypadMinus, Key.Multiply => KeyCode.KeypadMultiply, Key.Divide => KeyCode.KeypadDivide, Key.Decimal => KeyCode.KeypadPeriod, >= Key.F1 and <= Key.F12 => KeyCode.F1 + (k - Key.F1), Key.Tab => KeyCode.Tab, Key.Back => KeyCode.Backspace, Key.Delete => KeyCode.Delete, Key.Home => KeyCode.Home, Key.End => KeyCode.End, Key.RightShift => KeyCode.RightShift, Key.RightCtrl => KeyCode.RightControl, _ => KeyCode.None }; }
/// The first screen: every project on this device.
sealed class Hub : UserControl { readonly Root root; public Hub(Root r) { root = r; Build(); } void Build() { Directory.CreateDirectory(App.ProjectsDir); var list = Directory.GetDirectories(App.ProjectsDir).Where(d => File.Exists(Path.Combine(d, "ProjectSettings.json"))).OrderByDescending(d => File.GetLastWriteTime(Path.Combine(d, "ProjectSettings.json"))).ToArray(); var g = new Grid { RowDefinitions = new("Auto,*") }; var add = new Btn("plus", L.T("New project"), New, true); var set = new Btn("settings", null, () => Settings.Open(root), tip: L.T("Settings")); var bring = new Btn("import", null, () => Ops.OpenShared(this, d => { Build(); Ui.Toast(L.F("The project {0} is ready", Path.GetFileName(d))); }, f => _ = UnityBring.Fresh(root, f)), tip: L.T("Open a shared project, or a package or a zipped project of Unity")); var head = new Grid { ColumnDefinitions = new("*,Auto,Auto,Auto"), Margin = new(16, 10, 10, 10), ColumnSpacing = 6 }; head.Children.Add(Ui.Text("Star3D Studio", 20, w: FontWeight.Bold)); Grid.SetColumn(add, 1); head.Children.Add(add); Grid.SetColumn(bring, 2); head.Children.Add(bring); Grid.SetColumn(set, 3); head.Children.Add(set); head.RowDefinitions = new("Auto,Auto"); head.RowSpacing = 6; ((TextBlock)head.Children[0]).VerticalAlignment = VerticalAlignment.Center; head.SizeChanged += (_, e) => { bool slim = e.NewSize.Width < 330 * S.Scale; Grid.SetRow(add, slim ? 1 : 0); Grid.SetColumn(add, slim ? 0 : 1); Grid.SetColumnSpan(add, slim ? 4 : 1); }; g.Children.Add(head); Control body; if (list.Length == 0) body = Ui.Empty("gamepad-2", L.T("No projects yet. Create your first game."), new Btn("plus", L.T("New project"), New, true)); else { var w = new CardGrid(); foreach (var d in list) w.Children.Add(Card(d)); body = Ui.Scroll(w); } Grid.SetRow(body, 1); g.Children.Add(body); Content = g; }
    Control Card(string d) { var n = Path.GetFileName(d); var g = new Grid { ColumnDefinitions = new("Auto,*,Auto") }; g.Children.Add(new Border { Width = 44, Height = 44, CornerRadius = new(10), Background = C.AccentSoft, Margin = new(12), Child = new Icon("gamepad-2", 22, C.Text) }); var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new(0, 8) }; t.Children.Add(Ui.Text(n, 15.5, w: FontWeight.SemiBold)); var dt = Ui.Text(File.GetLastWriteTime(Path.Combine(d, "ProjectSettings.json")).ToString("yyyy-MM-dd  HH:mm"), 13, C.Dim); t.Children.Add(dt); Grid.SetColumn(t, 1); g.Children.Add(t); Btn m = null; m = new Btn("ellipsis-vertical", null, () => Ui.Menu(m, [new(L.T("Open"), () => root.OpenProject(d), "folder-open"), new(L.T("Rename"), async () => { var s = await Ui.Ask(L.T("Project name"), n); if (string.IsNullOrEmpty(s) || s == n) return; try { var to = Path.Combine(App.ProjectsDir, string.Concat(s.Split(Path.GetInvalidFileNameChars()))); Directory.Move(d, to); var f = Path.Combine(to, "ProjectSettings.json"); var j = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(f)); j["name"] = s; Project.Write(f, j.ToJsonString(Json.Pretty)); } catch (IOException e) { Ui.Toast(e.Message); } Build(); }, "pencil"), new(L.T("Share project"), () => Ops.Export(this, d), "share-2"), new(L.T("Delete"), async () => { if (await Ui.Confirm(L.F("Delete {0}?", n), L.T("The project and all its files will be deleted. This can't be undone."), L.T("Delete"), true)) { try { Directory.Delete(d, true); } catch (IOException e) { Ui.Toast(e.Message); } Build(); } }, "trash-2", Danger: true)], n), tip: L.T("Actions")); Grid.SetColumn(m, 2); g.Children.Add(m); return new Btn(null, null, () => root.OpenProject(d), tip: n, back: C.Panel) { Child = g, CornerRadius = new(12), Quiet = true, HorizontalAlignment = HorizontalAlignment.Stretch }; }
    async void New() { var n = await Ui.Ask(L.T("New project"), L.T("My game"), L.T("Create"), L.T("Project name")); if (string.IsNullOrEmpty(n)) return; root.OpenProject(Project.Create(App.ProjectsDir, n)); } }
sealed class CardGrid : Panel { public CardGrid() { Margin = new(12, 4, 12, 24); } int n; double h; protected override Size MeasureOverride(Size a) { double w = double.IsInfinity(a.Width) ? 360 : a.Width; n = Math.Max(1, (int)(w / (300 * Math.Min(S.Scale, 1.6)))); h = 0; foreach (var c in Children) { c.Measure(new(Math.Max(0, w / n - 8), double.PositiveInfinity)); h = Math.Max(h, c.DesiredSize.Height); } return new(w, Math.Ceiling((double)Children.Count / n) * (h + 8)); } protected override Size ArrangeOverride(Size a) { double w = a.Width / n; for (int i = 0; i < Children.Count; i++) Children[i].Arrange(new(i % n * w + 4, i / n * (h + 8), Math.Max(0, w - 8), h)); return a; } }
/// A frame with tabs. The same panels live in one frame on a phone and in two on a wide screen.
sealed class Dock : Grid { public readonly List<(string id, string icon, Control body)> Tabs = new(); readonly Dictionary<string, Btn> btns = new(); readonly ContentControl body = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch }; public string Current { get; private set; } public Btn Extra; bool slim; readonly Func<string, string> badge; Bar bar; public Action Changed;
    public Dock(Func<string, string> badge) { this.badge = badge; RowDefinitions = new("Auto,*"); Background = C.Panel; } public void ShowBody(bool on, bool bare = false) { body.IsVisible = on; if (bar != null) bar.IsVisible = !bare; } public void BorderSide(bool side, bool rtl) { }
    public void Set((string, string, Control)[] t, Btn extra, bool clear = false) { Children.Clear(); body.Content = null; bar?.Children.Clear(); Tabs.Clear(); btns.Clear(); Tabs.AddRange(t); Extra = extra; if (clear) return; var l = new List<Control>(); foreach (var (id, icon, _) in Tabs) { var b = new Btn(icon, L.T(id), () => Show(id)); btns[id] = b; l.Add(b); var to = id; Carry.On(b, new Spot { Rest = () => { if (Current != to) Show(to); } }); } bar = new Bar(l.ToArray()) { Background = C.Panel }; var top = new Grid { ColumnDefinitions = new("*,Auto") }; top.Children.Add(bar); if (extra != null) { (extra.Parent as Panel)?.Children.Remove(extra); SetColumn(extra, 1); top.Children.Add(extra); } Children.Add(new Border { Child = top, BorderBrush = C.Line, BorderThickness = new(0, 0, 0, 1), Padding = new(4, 0) }); SetRow(body, 1); Children.Add(body); Show(Tabs.Any(x => x.id == Current) ? Current : Tabs[0].id); } public bool Has(string id) => Tabs.Any(t => t.id == id); public void Show(string id) { if (!Has(id)) return; /* a menu may still be open after the phone was turned */ Current = id; body.Content = Tabs.First(t => t.id == id).body; foreach (var (k, b) in btns) b.Selected = k == id; Badges(); Changed?.Invoke(); } static readonly Dictionary<(string, double), double> widths = new(); static double Wide(string t) { if (widths.TryGetValue((t, S.Scale), out var w)) return w; var x = Ui.Text(t, 14); x.FontFamily = C.Font; x.Measure(Size.Infinity); return widths[(t, S.Scale)] = Math.Ceiling(x.DesiredSize.Width) + 1; }
    protected override Size MeasureOverride(Size a)
{
    double ic = 22.0 * Math.Min(S.Scale, 1.5);
    double num = btns.Values.Sum((Btn b) => Wide(b.Label.Text) + ic + 38.0) + ((Extra != null) ? 48.0 : 0.0) + 10.0;
    slim = num > a.Width;
    foreach (var (text2, btn2) in btns)
    {
        bool flag = !slim || (text2 == Current && Wide(btn2.Label.Text) + ic + 38.0 + 48.0 * (double)((Extra == null) ? 1 : 2) + 14.0 < a.Width);
        if (btn2.Label.IsVisible != flag)
        {
            btn2.Label.IsVisible = flag;
            btn2.Padding = (flag ? new Thickness(14.0, 4.0) : new Thickness(0.0));
        }
    }
    return base.MeasureOverride(a);
} public void Badges() { InvalidateMeasure(); foreach (var (k, b) in btns) { var s = L.T(k) + badge(k); if (b.Label.Text != s) { b.Label.Text = s; bar.InvalidateMeasure(); } } } }
sealed class Main : UserControl, IDisposable {
    public readonly SceneView View = new(); readonly Root root; readonly Grid grid = new(); readonly Dock a, b, low; readonly HierarchyPanel tree; readonly InspectorPanel insp; readonly ProjectPanel files; readonly ConsolePanel console; readonly AnimationPanel anim; readonly TimelinePanel seq; public InspectorPanel Insp => insp; readonly TilePanel tiles; readonly ShapePanel shape; readonly LandPanel land; readonly GraphPanel graph; readonly EffectPanel effect; public EffectPanel Effect => effect; readonly ProfilerPanel prof; readonly EntitiesPanel entsP; readonly VisualPanel vis; public VisualPanel Visual => vis; public GraphPanel Graph => graph; public LandPanel Land => land; public ShapePanel Shape => shape; public TilePanel Tiles => tiles; public AnimationPanel Anim => anim; public TimelinePanel Seq => seq; UserControl page; readonly Border top = new() { Background = C.Panel }, viewBox = new() { ClipToBounds = true, Background = C.Field }; readonly Dictionary<Tool, Btn> tools = new(); Btn sizeB, play, pause, undo, redo, mode, local, snap, gridB, flat, hide, step; TextBlock title, stats, notice; Border status; Grid viewGrid; readonly ContentControl over = new() { IsVisible = false, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch }; /// Puts a page over the editor. The editor stays in place under it: taking the scene out would destroy its drawing.
    void Cover(Control c) { over.Content = c; over.IsVisible = c != null; grid.IsVisible = c == null; if (c == null) View.Redraw(); }
    bool panel = true; double frac = .46; readonly Border grip; string layout; CodePage codePage; bool disposed; Bar toolBar;
    public Main(Root r)
{
    root = r;
    console = new ConsolePanel(this);
    tree = new HierarchyPanel(this);
    insp = new InspectorPanel(this);
    files = new ProjectPanel(this);
    anim = new AnimationPanel(this);
    seq = new TimelinePanel(this);
    tiles = new TilePanel(this);
    shape = new ShapePanel(this);
    land = new LandPanel(this);
    graph = new GraphPanel(this); effect = new EffectPanel(this);
    prof = new ProfilerPanel(this); entsP = new EntitiesPanel();
    vis = new VisualPanel(this);
    Dbg.Changed += Halted;
    a = new Dock(Badge);
    b = new Dock(Badge);
    low = new Dock(Badge);
    Dock[] array = new Dock[2] { a, low };
    foreach (Dock dk in array)
    {
        Dock dock = dk;
        dock.Changed = (Action)Delegate.Combine(dock.Changed, (Action)(() =>
        {
            tiles.Showing(dk.Current == "Tiles");
            shape.Showing(dk.Current == "Shape");
            land.Showing(dk.Current == "Terrain");
            graph.Showing(dk.Current == "Shader"); effect.Showing(dk.Current == "Effect");
            prof.Showing(dk.Current == "Profiler");
            entsP.Showing(dk.Current == "Entities");
            vis.Showing(dk.Current == "Visual");
        }));
    }
    hide = new Btn("chevron-down", null, () =>
    {
        panel = !panel;
        Relayout();
    }, primary: false, danger: false, L.T("Hide panel"));
    grip = new Border
    {
        Background = C.Clear,
        Height = 14.0,
        Cursor = new Avalonia.Input.Cursor(StandardCursorType.SizeNorthSouth),
        VerticalAlignment = VerticalAlignment.Top,
        Child = new Border
        {
            Width = 44.0,
            Height = 4.0,
            CornerRadius = new CornerRadius(2.0),
            Background = C.Line,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        }
    };
    Drag();
    Build();
    Control[] array2 = new Control[6] { viewBox, a, b, low, top, grip };
    foreach (Control item in array2)
    {
        grid.Children.Add(item);
    }
    var works = new WorkBar { ZIndex = 60, Over = viewBox }; Grid.SetRow(works, 1); Grid.SetColumnSpan(works, 3); grid.Children.Add(works);
    Content = new Avalonia.Controls.Grid
    {
        Children = 
        {
            (Control)grid,
            (Control)over,
            new Carry(this)
        }
    };
    SizeChanged += (object? _, SizeChangedEventArgs _) =>
    {
        Relayout();
    };
    EditorState.PlayChanged += Paint;
    EditorState.UndoChanged += Paint;
    EditorState.DirtyChanged += Paint;
    EditorState.SelectionChanged += OnSelect;
    Project.Current.CompileStarted += Paint;
    Project.Current.Compiled += Built; Project.Current.FilesCame += () => _ = ImportScripts();
    View.Frame += Frame;
    TouchScreenKeyboard.opened += Typing;
    TouchScreenKeyboard.closed += Typed;
    string Badge(string id)
    {
        if (id == "Console" && console.Errors > 0)
        {
            return $" ({console.Errors})";
        }
        return "";
    }
} TypeBar typeBar; void Typed(Star3D.TouchScreenKeyboard k) => Dispatcher.UIThread.Post(() => { if (typeBar == null) return; viewGrid.Children.Remove(typeBar); typeBar = null; View.Focus(); Relayout(); }); void Typing(Star3D.TouchScreenKeyboard k) => Dispatcher.UIThread.Post(() => { if (typeBar != null) viewGrid.Children.Remove(typeBar); if (!k.active) { typeBar = null; return; } typeBar = new TypeBar(k, () => { }); viewGrid.Children.Add(typeBar); Relayout(); });
    public void Dispose()
{
    disposed = true; Hooks.Leave();
    Profiler.on = false;
    Dbg.Changed -= Halted;
    land.Flush();
    graph.Flush(); effect.Flush(); Boxes?.Leave();
    vis.Flush();
    seq.Dispose();
    EditorState.Unhook();
    TouchScreenKeyboard.opened -= Typing;
    TouchScreenKeyboard.closed -= Typed;
    Project.Current.CompileStarted -= Paint;
    Project.Current.Compiled -= Built;
    Scripted.Stop();
    console.Dispose();
    insp.Dispose();
}
    /// Fills the window for what is already open, after the language or the size of text changed.
    public void Go() { Scripted.Start(this); Paint(); Relayout(); }
    public async Task Start(Opening o)
{
        string last = (string?)Project.Current.Settings["last"];
        if (last == null || !File.Exists(Project.Current.Full(last)))
        {
            last = Project.Current.AllFiles.FirstOrDefault((string f) => f.EndsWith(".scene"));
        }
        Stops_.Load();
        Scripted.Start(this);
        await o.Step("Compiling scripts...", .2);
        await o.For(Compile());
        if (last == null)
        {
            last = Project.Current.CreateFile("Assets/Scenes", "Main", ".scene", SceneFile.Write(Project.DefaultScene()));
        }
        await o.Step("Loading files", .45);
        await o.Warm(last, .45, .8);
        await o.Step("Opening the scene", .82);
        EditorState.OpenScene(last);
    Paint();
    Relayout();
        await o.Step("Preparing the picture", .92);
        int was = View.Drawn;
        View.Redraw();
        for (int i = 0; i < 300 && View.Drawn < was + 2 && View.Error == null; i++) { View.Redraw(); await o.For(Task.Delay(30)); }
}
    void Drag() { double y = 0, f = 0; bool on = false; grip.Background = C.Clear; grip.Height = 26; grip.Margin = new(0, -14, 0, 0); grip.Child = new Border { Background = C.Panel, Height = 12, VerticalAlignment = VerticalAlignment.Bottom, Child = grip.Child is { } line && (grip.Child = null) == null ? line : null }; grip.PointerPressed += (_, e) => { on = true; y = e.GetPosition(this).Y; f = frac; e.Pointer.Capture(grip); e.Handled = true; }; grip.PointerMoved += (_, e) => { if (!on) return; double h = Math.Max(1, Bounds.Height); frac = Math.Clamp(f - (e.GetPosition(this).Y - y) / h, .2, .8); Relayout(); }; grip.PointerReleased += (_, _) => on = false; grip.PointerCaptureLost += (_, _) => on = false; }
    private void Build()
{
    Btn menu = null;
    menu = new Btn("menu", null, () =>
    {
        Ui.Menu(menu, MainMenu(), Project.Current.Name);
    }, primary: false, danger: false, L.T("Menu"));
    play = new Btn("play", null, TogglePlay, primary: false, danger: false, L.T("Play"));
    pause = new Btn("pause", null, () =>
    {
        EditorState.Paused = !EditorState.Paused;
        Paint();
        View.Redraw();
    }, primary: false, danger: false, L.T("Pause"));
    step = new Btn("skip-forward", null, () =>
    {
        Runtime.Tick(1f / 60f);
        View.Redraw();
    }, primary: false, danger: false, L.T("Step"));
    undo = new Btn("undo-2", null, EditorState.Undo, primary: false, danger: false, L.T("Undo"));
    redo = new Btn("redo-2", null, EditorState.Redo, primary: false, danger: false, L.T("Redo"));
    mode = new Btn("gamepad-2", null, () =>
    {
        View.Game = !View.Game;
        Paint();
        View.Redraw();
    }, primary: false, danger: false, L.T("Game"));
    sizeB = null;
    sizeB = new Btn("smartphone", null, () =>
    {
        Ui.Menu(sizeB, SceneView.Sizes.Select(((string n, int w, int h) s, int i) => new MenuItem2((i == 0) ? L.T("Fill the view") : (s.n + ((i == 7) ? "" : ("  " + L.T((s.w > s.h) ? "Landscape" : "Portrait")))), () =>
        {
            View.SizeAt = i;
            Project.Current.Settings["gameSize"] = i;
            Project.Current.SaveSettings();
            View.Redraw();
        }, null, View.SizeAt == i)).ToArray(), L.T("Screen shape"));
    }, primary: false, danger: false, L.T("Screen shape"));
    View.SizeAt = ((int?)(JsonNode?)(Project.Current.Settings["gameSize"] as JsonValue)).GetValueOrDefault();
    Btn btn = new Btn("save", null, Save, primary: false, danger: false, L.T("Save"));
    title = Ui.Text("", 14.0, C.Dim, wrap: false);
    title.Margin = new Thickness(6.0, 0.0);
    title.MaxWidth = 260.0;
    Btn add = null;
    add = new Btn("plus", null, () =>
    {
        Ui.Menu(add, Ops.CreateMenu(this, null), L.T("Create"));
    }, primary: false, danger: false, L.T("Create"));
    top.Child = new Bar().Pin(menu, play, undo).With(redo, add, btn, mode, sizeB, pause, step, title);
    top.Padding = new Thickness(4.0, 0.0);
    top.BorderBrush = C.Line;
    top.BorderThickness = new Thickness(0.0, 0.0, 0.0, 1.0);
    T(Tool.Hand, "hand");
    T(Tool.Move, "move");
    T(Tool.Rotate, "rotate-3d");
    T(Tool.Scale, "scaling");
    T(Tool.Rect, "frame");
    local = new Btn("axis-3d", null, () =>
    {
        if (View.Tool == Tool.Rect)
        {
            View.Holds = !View.Holds;
        }
        else
        {
            View.Local = !View.Local;
        }
        Paint();
        View.Redraw();
    }, primary: false, danger: false, L.T("Local axes"));
    snap = new Btn("magnet", null, () =>
    {
        View.Snap = !View.Snap;
        Paint();
    }, primary: false, danger: false, L.T("Snap"));
    gridB = new Btn("grid-3x3", null, () =>
    {
        View.ShowGrid = !View.ShowGrid;
        Paint();
        View.Redraw();
    }, primary: false, danger: false, L.T("Grid"));
    Btn btn2 = new Btn("focus", null, View.FocusOn, primary: false, danger: false, L.T("Focus"));
    flat = new Btn(null, "2D", () =>
    {
        View.Flat = !View.Flat;
        Paint();
    }, primary: false, danger: false, L.T("2D view"));
    toolBar = new Bar
    {
        Vertical = true
    }.Pin(tools.Where((KeyValuePair<Tool, Btn> x) => x.Key != Tool.Rect).Select((Func<KeyValuePair<Tool, Btn>, Control>)((KeyValuePair<Tool, Btn> x) => x.Value)).Append(flat)
        .ToArray()).With(tools[Tool.Rect], btn2, new Btn("eye", null, () =>
    {
        ViewOptions.Open(this);
    }, primary: false, danger: false, L.T("View options")), local, snap, gridB);
    stats = Ui.Text("", 12.0, C.Text, wrap: false);
    stats.FlowDirection = FlowDirection.LeftToRight;
    notice = Ui.Text("");
    status = new Border
    {
        Background = C.Raised,
        CornerRadius = new CornerRadius(8.0),
        Padding = new Thickness(12.0, 6.0),
        Margin = new Thickness(8.0),
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Top,
        Child = notice,
        IsVisible = false,
        IsHitTestVisible = false
    };
    viewGrid = new Avalonia.Controls.Grid();
    viewGrid.Children.Add(View);
    viewGrid.Children.Add(new SceneWords(View));
    var flats = new Form(); var cells = new Dictionary<string, Form.Cell>(); FormView maker = null;
    viewGrid.Children.Add(View.Flats = new FreeView(this, flats, Scripted.Flat, L.T("Scene"), null, cells, (c, take) => (maker ??= new FormView(this, Insp, flats, cells, View)).One(c, take)) { Over = true, IsVisible = false, Margin = default });
    viewGrid.Children.Add(strip = new Strip(viewGrid)
    {
        Child = toolBar,
        Background = C.Hex("#D924282F"),
        CornerRadius = new CornerRadius(10.0),
        Margin = new Thickness(6.0),
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top,
        Name = "tools"
    });
    strip.Moved = PlaceBall;
    viewGrid.Children.Add(new Border
    {
        Child = stats,
        Background = C.Hex("#B316181C"),
        CornerRadius = new CornerRadius(6.0),
        Padding = new Thickness(8.0, 2.0),
        Margin = new Thickness(6.0),
        HorizontalAlignment = HorizontalAlignment.Right,
        VerticalAlignment = VerticalAlignment.Bottom,
        IsHitTestVisible = false,
        Name = "stats",
        IsVisible = false
    });
    viewGrid.Children.Add(Boxes = new OverlayBoxes(this)); Boxes.Fill();
    viewGrid.Children.Add(bar_ = new PrefabBar(this));
    viewGrid.Children.Add(Ball = new AxisBall(View)
    {
        Name = "ball"
    });
    Panel seen = new Panel { Name = "seen", FlowDirection = FlowDirection.LeftToRight };
    viewGrid.Children.Add(seen);
    Carry.Scene(View, this);
    View.SeenChanged += () =>
    {
        seen.Children.Clear();
        if (View.Game || View.Preview != null) return;
        foreach (var (cam, at) in View.Seen)
        {
            if (cam == null) continue;
            TextBlock name = Ui.Text(cam.name, 11.5, C.Text, wrap: false);
            name.Margin = new Thickness(5.0, 1.0);
            seen.Children.Add(new Border
            {
                ClipToBounds = true, IsHitTestVisible = false,                 BorderBrush = EditorState.IsSelected(cam.gameObject) ? C.Accent : C.Line, BorderThickness = new Thickness(1.5), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Width = at.Width + 3.0, Height = at.Height + 3.0, Margin = new Thickness(at.X - 1.5, at.Y - 1.5, 0.0, 0.0),
            });
            name.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis; name.MaxWidth = Math.Max(20, at.Width - 26);
            var tag = new StackPanel { Orientation = Orientation.Horizontal, Children = { name, new Icon("chevron-down", 14) { Margin = new Thickness(0, 0, 4, 0) } } };
            var press = new Border { Name = "camera name", Background = C.Clear, Width = at.Width, Height = Math.Min(48, at.Height), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(at.X, at.Y, 0, 0), Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand), Child = new Border { Child = tag, Background = C.Hex("#C014171C"), CornerRadius = new CornerRadius(0, 0, 6, 0), MinHeight = 24, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top } };
            press.Tapped += (_, e) => { e.Handled = true; View.PickCamera(press); };
            press.PointerPressed += (_, e) => e.Handled = true;
            seen.Children.Add(press);
        }
    };
    viewGrid.SizeChanged += (object? _, SizeChangedEventArgs _) =>
    {
        PlaceBall();
    };
    viewGrid.Children.Add(status);
    viewGrid.Children.Add(View.Particles = new ParticleBar(this));
    viewGrid.Children.Add(new Border
    {
        Name = "preview",
        IsVisible = false,
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top,
        Margin = new Thickness(6.0),
        CornerRadius = new CornerRadius(10.0),
        Background = C.Hex("#D924282F"),
        Child = new Btn("x", L.T("Preview"), () =>
        {
            View.Look(null);
        }, primary: false, danger: false, L.T("Close the preview"))
    });
    View.PreviewChanged += Paint;
    viewBox.Child = viewGrid;
    void T(Tool t, string i)
    {
        tools[t] = new Btn(i, null, () =>
        {
            SetTool(t);
        }, primary: false, danger: false, L.T(t.ToString()));
    }
}
    public void SetTool(Tool t) { View.Tool = t; Paint(); View.Redraw(); } bool showStats; long statsAt; void Frame() { View.Low = showStats ? 38 : 8; /* new text on every picture would cost a game time and could not be read anyway */ if ((showStats || EditorState.Playing) && (!View.Running || Environment.TickCount64 - statsAt > 250)) { statsAt = Environment.TickCount64; var s = RenderPipeline.stats; stats.Text = $"{(View.Running ? View.Fps : Math.Min(1000 / Math.Max(.1f, View.Cost), Math.Max(60, Host.refresh))):0} fps   {View.Work:0.0} ms   batches {s.batches}{View.Says}   tris {(s.triangles < 1000 ? s.triangles.ToString() : (s.triangles / 1000f).ToString("0.0") + "k")}"; } if (View.Game) Notice(); }
    void Notice() { Compiling(); string s = View.Error ?? (View.Game && View.NoCamera ? L.T("There is no camera in the scene") : null); status.IsVisible = s != null; if (s != null && notice.Text != s) notice.Text = s; }
    Border haltBar; void Halted() => Dispatcher.UIThread.Post(() => { if (disposed) return; if (Dbg.now is { } h) { if (haltBar == null) { haltBar = new Border { Background = C.Hex("#F0292E36"), CornerRadius = new(10), Margin = new(8), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, BorderBrush = C.Hex("#FFD54A"), BorderThickness = new(1.5) }; viewGrid.Children.Add(haltBar); } var t = Ui.Text(L.T("The game stands still"), 13.5); t.Margin = new(10, 0); t.VerticalAlignment = VerticalAlignment.Center; haltBar.Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { t, new Btn("play", null, () => Dbg.Go(StepMode.Run), tip: L.T("Go on")), new Btn("file-code", null, () => { if (Dbg.now is { at.file: not null } x) { if (x.at.file.EndsWith(".vgraph")) vis.Open(x.at.file, x.at.line); else OpenCode(x.at.file, x.at.line); } }, tip: L.T("Show the line")) } }; haltBar.IsVisible = true; if (h.at.file?.EndsWith(".vgraph") == true) vis.Open(h.at.file, h.at.line); else if (h.at.file != null && Project.Current.AllFiles.Contains(h.at.file)) OpenCode(h.at.file, h.at.line); } else if (haltBar != null) haltBar.IsVisible = false; });
    public AxisBall Ball; bool showBall = Prefs.Get("ball") != "0"; public bool ShowBall { get => showBall; set { showBall = value; Prefs.Set("ball", value ? "1" : "0"); PlaceBall(); } } public bool ShowStats { get => showStats; set { showStats = value; Paint(); } } public void Refresh() { PlaceBall(); Paint(); }
    private void PlaceBall()
{
    if (Ball != null)
    {
        bool flag = viewGrid.FlowDirection == FlowDirection.RightToLeft;
        Ball.HorizontalAlignment = ((!flag) ? HorizontalAlignment.Left : HorizontalAlignment.Right);
        Avalonia.Rect rect = strip?.Box ?? default(Avalonia.Rect);
        double num = ((Ball.Bounds.Width > 0.0) ? Ball.Bounds.Width : 92.0);
        double width = viewGrid.Bounds.Width;
        bool flag2 = rect.Width > 0.0 && rect.Y < num + 20.0;
        Ball.Margin = (flag ? new Thickness(0.0, 6.0, (flag2 && rect.Right > width - num - 12.0) ? Math.Min(width - rect.X + 8.0, Math.Max(6.0, width - num)) : 6.0, 0.0) : new Thickness((flag2 && rect.X < num + 12.0) ? Math.Min(rect.Right + 8.0, Math.Max(6.0, width - num)) : 6.0, 6.0, 0.0, 0.0));
        Ball.IsVisible = showBall && !View.Game && View.Preview == null && !View.Flat && viewGrid.Bounds.Height > 150.0 && viewGrid.Bounds.Width > 230.0;
    }
}
    internal OverlayBoxes Boxes; PrefabBar bar_; void Paint() { if (disposed) return; Boxes?.Paint(); PlaceBall(); bar_?.Fill(); foreach (var sc in viewGrid.Children) if (sc.Name == "seen") sc.IsVisible = !View.Game && View.Preview == null; bool p = EditorState.Playing; if (p) View.Particles.IsVisible = false; Swap(play, p ? "square" : "play"); play.Selected = p; play.Command = L.T(p ? "Stop" : "Play"); pause.Selected = EditorState.Paused; pause.Off = !p; step.Off = !(p && EditorState.Paused); mode.Selected = View.Game; undo.Off = p || EditorState.UndoLabel == null; redo.Off = p || EditorState.RedoLabel == null; foreach (var (t, x) in tools) x.Selected = View.Tool == t && !(View.Tool2 is LandPanel); bool rt = View.Tool == Tool.Rect; local.Selected = rt ? View.Holds : View.Local; Swap(local, rt ? "crosshair" : "axis-3d"); local.Command = L.T(rt ? "Pivot and anchors" : "Local axes"); ToolTip.SetTip(local, local.Command); snap.Selected = View.Snap; gridB.Selected = View.ShowGrid; flat.Selected = View.Flat; title.Text = (EditorState.Dirty ? "● " : "") + Path.GetFileNameWithoutExtension(EditorState.ScenePath ?? ""); foreach (var c in viewGrid.Children) { if (c.Name == "tools") c.IsVisible = !View.Game && View.Preview == null; if (c.Name == "stats") c.IsVisible = p || showStats; if (c.Name == "preview") c.IsVisible = View.Preview != null && !p; } top.BorderBrush = p ? C.Accent : C.Line; Notice(); (top.Child as Bar)?.InvalidateMeasure(); } static void Swap(Btn b, string icon) { if ((string)b.Tag == icon) return; b.Tag = icon; ((Panel)b.Child).Children[0] = new Icon(icon); }
    void OnSelect() { if (View.Preview != null && EditorState.SelectedFile != View.Preview.name) View.Look(null); if (b.Tabs.Count == 0 && EditorState.Active != null && a.Current == "Project") a.Show("Inspector"); }
    /// Chooses the arrangement for the space there is right now. Panels are moved, never rebuilt, so nothing typed or scrolled is lost.
    double laidW; /// Scrolls to the field being typed in, once the new sizes are in place.
    public static void Bring(Control at) => Dispatcher.UIThread.Post(() => (TopLevel.GetTopLevel(at)?.FocusManager?.GetFocusedElement() as Control)?.BringIntoView(), DispatcherPriority.Background);
    /// Places the bars and panels for the window's shape. They are only moved, never taken out: a field that is taken out loses the keyboard, and the scene its picture.
    public void Relayout() { double w = Bounds.Width, h = Bounds.Height; if (w < 10 || h < 10) return; bool typing = Root.Keyboard > 80, wide = w >= 1000 && h >= 480, side = !wide && w > h && w >= 470; string mode = wide ? "wide" : side ? "side" : "tall"; if (typing && layout != null && Math.Abs(w - laidW) < 1) { mode = layout; wide = mode == "wide"; side = mode == "side"; } laidW = w; if (layout != mode) { layout = mode; var T = ("Hierarchy", "list-tree", (Control)tree); var I = ("Inspector", "sliders-horizontal", (Control)insp); var P = ("Project", "folder", (Control)files); var K = ("Console", "terminal", (Control)console); var N = ("Animation", "film", (Control)anim); var Q = ("Tiles", "layout-grid", (Control)tiles); var X = ("Terrain", "mountain", (Control)land); var W = ("Visual", "blocks", (Control)vis); var Z = ("Profiler", "activity", (Control)prof); var Y = ("Shader", "workflow", (Control)graph); var F = ("Effect", "sparkles", (Control)effect); var E = ("Entities", "boxes", (Control)entsP); var V = ("Shape", "cuboid", (Control)shape); var U = ("Timeline", "clapperboard", (Control)seq); var was = new[] { a.Current, low.Current }; string keep = wins.Any(t => TabOf(t) == low.Current) || low.Current is "Shape" or "Terrain" or "Shader" or "Effect" or "Timeline" or "Animation" or "Tiles" or "Profiler" or "Visual" or "Entities" ? low.Current : a.Current == "Hierarchy" && b.Current != null ? "Inspector" : a.Current; a.Set([], null, true); b.Set([], null, true); low.Set([], null, true); if (wide) { a.Set([T], null); b.Set([I], null); low.Set([P, K, V, X, N, U, Q, Y, F, W, Z, E, .. ToolTabs], null); } else a.Set([T, I, P, K, V, X, N, U, Q, Y, F, W, Z, E, .. ToolTabs], hide); foreach (var k in was) if (k != null) { if (low.Has(k)) low.Show(k); } if (keep != null && a.Has(keep)) a.Show(keep); }
        var put = new HashSet<Control>(); void Put(Control c, int r, int col, int rs = 1, int cs = 1) { Grid.SetRow(c, r); Grid.SetColumn(c, col); Grid.SetRowSpan(c, rs); Grid.SetColumnSpan(c, cs); put.Add(c); } bool focusIn = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is Visual f && a.IsVisualAncestorOf(f);
        if (wide) { double l = Math.Clamp(w * .21, 240, 380), rr = Math.Clamp(w * .26, 300, 460); grid.ColumnDefinitions = new($"{(int)l},*,{(int)rr}"); grid.RowDefinitions = new($"Auto,*,{(int)Math.Clamp(h * .36, 190, 420)}"); Put(top, 0, 0, 1, 3); Put(a, 1, 0); Put(viewBox, 1, 1); Put(b, 1, 2, 2); Put(low, 2, 0, 1, 2); } else if (side) { bool gone = typing && typeBar != null; double pw = panel ? Math.Clamp(w * .46, 250, 460) : 52; if (typing && focusIn) pw = w; if (gone) pw = 0; grid.ColumnDefinitions = pw >= w ? new("0,*") : new($"*,{(int)pw}"); grid.RowDefinitions = new("Auto,*"); if (!(typing && h < 260) && pw < w) Put(top, 0, 0); if (panel || gone) { if (pw < w) Put(viewBox, 1, 0); if (!gone) Put(a, 0, 1, 2); } else { Put(viewBox, 1, 0, 1, 2); Put(a, 0, 1); } } else { bool gone = typing && typeBar != null; double free = h - S.Hit; bool only = typing && focusIn && free < 420; double ph = !panel ? Math.Max(S.Hit, Math.Ceiling(S.Pt(14) * 1.65) + 8) + 1 : only ? free : Math.Clamp(h * frac, Math.Min(200, free), Math.Max(200, free - 160)); if (free - ph < 90 && panel && !only) ph = Math.Max(S.Hit, free - 90); if (gone) ph = 0; grid.ColumnDefinitions = new("*"); grid.RowDefinitions = new($"Auto,*,{(int)ph}"); Put(top, 0, 0); if (ph < free - 1) Put(viewBox, 1, 0); if (!gone) Put(a, 2, 0); bool gr = panel && !only && !gone; if (gr) Put(grip, 2, 0); a.Margin = new(0, gr ? 12 : 0, 0, 0); } if (wide || side) a.Margin = default; foreach (var c in new Control[] { viewBox, a, b, low, top, grip }) c.IsVisible = put.Contains(c); if (typing && focusIn) Bring(this);
        a.ShowBody(wide || panel, side && !panel); a.BorderSide(side, L.Rtl); Swap(hide, side ? panel ? "chevron-right" : "chevron-left" : panel ? "chevron-down" : "chevron-up"); View.Redraw(); }
    public void Show(string tab) { if (a.Has(tab)) { a.Show(tab); if (!panel) { panel = true; Relayout(); } } else if (low.Has(tab)) low.Show(tab); else b.Show(tab); } public bool Ready => a != null && b != null; public void Badges() { a.Badges(); b.Badges(); low.Badges(); }
    public async void TogglePlay() { if (EditorState.Playing) { EditorState.Stop(); View.Game = false; Paint(); return; } if (Project.Current.Compiling) { Ui.Toast(L.T("Waiting until the scripts are ready")); return; } if (Project.Current.ScriptsBroken) { Ui.Toast(L.T("Fix the script errors before playing")); Show("Console"); return; } if (vis.Dirty && !await vis.Build()) { Ui.Toast(L.T("Fix the script errors before playing")); return; } if (Dbg.Wanted && !Dbg.Loaded && Project.Current.Scripts.HasScripts) { if (!await Compile() || EditorState.Playing) return; } anim.Quit();
        var list = StartList.Of(Project.Current); WaitBox box = null; if (starting) return; starting = true; try { if (list.Heavy) { box = await WaitBox.Show(this, L.T("Starting the game"), true); await Warmup.Load(list.Files, box.Step, () => box.Cancelled); if (box.Cancelled || disposed || EditorState.Playing) return; await box.Step(L.T("Starting the scripts"), -1); }
            list.Begin(); var w = System.Diagnostics.Stopwatch.StartNew(); View.Look(null); console.OnPlay(); View.Game = true; Bodiless(); View.Hold = box != null; int was = View.Drawn; if (box != null) await EditorState.PlayIn(Works.Breathe); else EditorState.Play(); Paint();
            if (box != null) { while (EditorState.Playing && !box.Cancelled && w.ElapsedMilliseconds < 60000 && (View.Drawn < was + 3 || PictureWork.Left > 0)) { View.Redraw(); if (PictureWork.Left > 0) { var (d, n) = PictureWork.Count; box.Set(L.T("Preparing pictures") + $"  \u2066{d} / {n}\u2069", PictureWork.At); } if (View.Error != null) break; await Task.Delay(30); } if (box.Cancelled && EditorState.Playing) { EditorState.Stop(); View.Game = false; Paint(); return; } } else await Task.Delay(300);
            list.Took(w.ElapsedMilliseconds); } finally { View.Hold = false; box?.Shut(); starting = false; } } bool starting;
    /// Says so when something is about to fall through everything.
    static void Bodiless() { var l = EditorState.All().Where(g => g.activeInHierarchy && (g.GetComponent<Rigidbody>() is { isKinematic: false } && g.GetComponentsInChildren<Collider>().Length == 0 || g.GetComponent<Rigidbody2D>() is { bodyType: RigidbodyType2D.Dynamic } && g.GetComponentsInChildren<Collider2D>().Length == 0)).ToArray(); foreach (var g in l) Debug.LogWarning(L.F("{0} has a body but no collider, so it falls through everything", g.name), g); if (l.Length > 0) Ui.Toast(L.F("{0} has a body but no collider, so it falls through everything", l[0].name)); }
    public HierarchyPanel Tree_ => tree; public ProjectPanel Files_ => files; Works.Work working; public WaitBox Box; public void Working(string name, string text, float at) { if (Box != null) { if (name != null) Box.Set(string.IsNullOrEmpty(text) ? name : text, at > 0 ? at : -1); return; } if (name == null) { working?.Dispose(); working = null; return; } working ??= Works.Begin(name); working.Name = name; working.Set(at > 0 ? at : -1, text); } Works.Work compiling; void Compiling() { bool on = Project.Current?.Compiling == true && !disposed; if (on) compiling ??= Works.Begin(L.T("Compiling scripts")); else { compiling?.Dispose(); compiling = null; } }
    /// Asks for a name and keeps the scene under it. True when it was saved.
    public async Task<bool> SaveAs() { if (EditorState.Playing || EditorState.PrefabPath != null) return false; var was = EditorState.ScenePath; var n = await Ui.Ask(L.T("Save the scene as"), was == null ? "New Scene" : Path.GetFileNameWithoutExtension(was), L.T("Save"), L.T("Name")); n = string.Concat((n ?? "").Split(Path.GetInvalidFileNameChars())).Trim(); if (n == "") return false; EditorState.SaveAs(Project.Current.Free(was == null ? "Assets/Scenes" : was[..was.LastIndexOf('/')], n, ".scene")); Paint(); Ui.Toast(L.T("Saved")); return true; }
    public void Save() { if (EditorState.Playing) return; anim.Quit(); codePage?.Store(); if (EditorState.ScenePath == null) { _ = SaveAs(); return; } if (EditorState.Save()) Ui.Toast(L.T("Saved")); else if (EditorState.ScenePath == null) _ = SaveAs(); } public void AutoSave() { codePage?.Store(); if (!EditorState.Playing) anim.Quit(); if (!EditorState.Playing && EditorState.Dirty) EditorState.Save(); }
    /// Another app may have written the script that is open.
    public void CodeChanged() => codePage?.Again();
    public async Task<bool> Compile() { var p = Project.Current; bool ok = await p.Compile(async a => await Dispatcher.UIThread.InvokeAsync(a)); if (ok && ReferenceEquals(p, Project.Current)) await ImportScripts(); return ok; }
    /// Lets the import scripts of the project work on the files they have not seen yet.
    bool importing; public async Task ImportScripts(IEnumerable<string> only = null) { if (importing || EditorState.Playing || GameFiles.unready) return; /* the other files of a project that is just coming in are not there yet */ var l = only?.ToList() ?? PostImport.Waiting(); if (l.Count == 0) return; importing = true; bool any = false; try { for (int i = 0; i < l.Count; i++) { if (EditorState.Playing) break; Working(L.T("Running the import scripts"), "\u2066" + l[i] + "\u2069", i / (float)l.Count); var f = l[i]; var pj = Project.Current; await Task.Run(() => { if (ModelData.Is(f)) pj.Ahead(pj.GuidOf(f), f); }); any |= PostImport.Run(f); } } finally { PostImport.Done(); Working(null, null, 0); importing = false; } if (any) { if (EditorState.Scene != null) EditorState.SwapAssets(); Refresh(); View.Redraw(); } } void Built() { console.Problems(); Boxes?.Again(); Paint(); View.Redraw(); insp.Build(); Dispatcher.UIThread.Post(Rows, DispatcherPriority.Background); } void Rows() { bool a = UnityEditor.EditorApplication.hierarchyWindowItemOnGUI != null, b = UnityEditor.EditorApplication.projectWindowItemOnGUI != null; if (a || rowsDrawn) tree.Again(); if (b || rowsDrawn) files.Again(); rowsDrawn = a || b; } public void Rows(bool project) { if (project) files.Again(); else tree.Again(); } bool rowsDrawn;
    public async Task NewScript(string name, string folder, long[] attach) { Directory.CreateDirectory(Project.Current.Full(folder)); var p = Project.Current.CreateFile(folder, name, ".cs", ScriptTemplate); await Compile(); var cls = Path.GetFileNameWithoutExtension(p); if (attach is { Length: > 0 } && Types.Find(cls) is { } t) { EditorState.Do(L.T("Add component"), () => { foreach (var g in EditorState.All().Where(g => attach.Contains(g.fileId)).ToArray()) g.AddComponent(t); }); insp.Build(); } OpenCode(p); }
    const string ScriptTemplate = "using UnityEngine;\n\npublic class #NAME# : MonoBehaviour\n{\n    void Start()\n    {\n        \n    }\n\n    void Update()\n    {\n        \n    }\n}\n";
    public void OpenCode(string rel, int line = 0) { if (rel.EndsWith(".vgraph")) { vis.Open(rel); if (vis.Graph?.At(line) is > 0 and var bx) vis.Open(rel, bx); return; } if (codePage == null) { codePage = new CodePage(this); Cover(codePage); } codePage.Open(rel, line); } public void CloseCode() { if (codePage == null) return; bool changed = codePage.Store(); codePage = null; Cover(null); Relayout(); if (changed || Project.Current.ScriptsBroken) _ = Compile(); }
    public void OpenUv(Star3D.ProBuilder.ProBuilderMesh m, IEnumerable<int> faces) { View.Look(null); ClosePage(); page = new UvPage(this, m, faces); Cover(page); } public void OpenAnimator(string rel) { View.Look(null); ClosePage(); page = new AnimatorPage(this, rel); Cover(page); } public void OpenMixer(string rel) { View.Look(null); ClosePage(true); page = new MixerPage(this, rel); Cover(page); } public void OpenTimeline(Star3D.Timeline.TimelineAsset a) { if (a == null) return; View.Look(null); Show("Timeline"); seq.Open(a); } public void OpenTimeline(Star3D.Playables.PlayableDirector d) { View.Look(null); Show("Timeline"); EditorState.Select(d.gameObject); seq.Load(); } public void OpenActions(string rel) { View.Look(null); ClosePage(true); if (Assets.Get(Project.Current.GuidOf(rel)) is not InputActionAsset) { Ui.Toast(L.T("This file could not be read")); return; } page = new ActionsPage(this, rel); Cover(page); } public async void OpenSprites(string rel) { if (Project.Meta(Project.Current.Full(rel)) is var mt && (string)mt?["type"] != "sprite") Project.Current.SaveSheet(rel, new()); View.Look(null); ClosePage(true); page = new SpritePage(this, rel); Cover(page); await Task.CompletedTask; } public UserControl Page => page; bool leaving; public async void ClosePage(bool sure = false)
{
    if (page == null || leaving)
    {
        return;
    }
    if (!sure && page is SplitPage splitPage)
    {
        leaving = true;
        try
        {
            if (!(await splitPage.MayClose()))
            {
                return;
            }
        }
        finally
        {
            leaving = false;
        }
        if (page == null)
        {
            return;
        }
    }
    UserControl userControl = page;
    page = null;
    if (userControl is WindowPage windowPage)
    {
        if (!windowPage.Moving) windowPage.Window.Close();
    }
    Cover(null);
    insp.Build();
    Relayout();
} public void OpenAnimation(AnimationClip c) { View.Look(null); Show("Animation"); anim.Open(c); }
    async void NewScene(bool full) { if (EditorState.Dirty) { var r = await AskSave(); if (r == null) return; if (r == true && !EditorState.Save() && !await SaveAs()) return; } EditorState.NewScene(full); Paint(); }
    public async void OpenScene(string rel) { if (EditorState.Dirty) { var r = await AskSave(); if (r == null) return; if (r == true && !EditorState.Save() && !await SaveAs()) return; } EditorState.OpenScene(rel); Paint(); } internal static Task<bool?> AskSave() { var t = new TaskCompletionSource<bool?>(); Control top = null; var x = Ui.Text(L.T("The scene has changes that are not saved.")); x.Margin = new(16, 8); top = Ui.Sheet(L.T("Save changes?"), Ui.Scroll(x), [new Btn(null, L.T("Cancel"), () => Ui.Close(top)), new Btn(null, L.T("Don't save"), () => { t.TrySetResult(false); Ui.Close(top); }), new Btn(null, L.T("Save"), () => { t.TrySetResult(true); Ui.Close(top); }, true)], closed: () => t.TrySetResult(null)); return t.Task; }
    public void PlaceSprite(Texture2D t, Sprite s = null) { s ??= t.sprites.FirstOrDefault(); if (s == null) return; View.Look(null); EditorState.Do(L.T("Add"), () => { var g = new GameObject(s.name); g.AddComponent<SpriteRenderer>().sprite = s; g.transform.position = View.DropPoint; EditorState.Select(g); }); }
    /// A clip that shows the sprites of a picture one after another, on a new object that plays it.
    public async void AnimateSprites(Texture2D t) { var n = await Ui.Ask(L.T("New clip"), t.name, L.T("Create"), L.T("Name")); if (string.IsNullOrEmpty(n)) return; n = string.Concat(n.Split(Path.GetInvalidFileNameChars())); var p = Project.Current; Directory.CreateDirectory(p.Full("Assets/Animations")); const float fps = 12; int k = t.sprites.Count; var tr = new Track { type = "SpriteRenderer", property = "sprite", kind = TrackKind.Float, step = true, refs = t.sprites.Cast<Star3D.Object>().ToList(), times = Enumerable.Range(0, k + 1).Select(i => i / fps).ToArray(), values = Enumerable.Range(0, k + 1).Select(i => (float)Math.Min(i, k - 1)).ToArray(), tangents = new float[(k + 1) * 2] }; var clip = new AnimationClip { length = k / fps, loopTime = true, frameRate = fps }; clip.tracks.Add(tr); var f = p.CreateFile("Assets/Animations", n, ".anim", Json.Block(clip, SceneFile.AssetRef).ToJsonString()); var c = (AnimationClip)Assets.Get(p.GuidOf(f)); var nk = AnimatorController.Empty(); nk.AddState(c.name, c); var kf = p.CreateFile("Assets/Animations", n, ".controller", Json.Block(nk, SceneFile.AssetRef).ToJsonString(Json.Pretty)); EditorState.Do(L.T("Add"), () => { var g = new GameObject(n); g.AddComponent<SpriteRenderer>().sprite = t.sprites[0]; g.AddComponent<Animator>().runtimeAnimatorController = (RuntimeAnimatorController)Assets.Get(p.GuidOf(kf)); g.transform.position = View.DropPoint; EditorState.Select(g); }); }
    public void PlacePrefab(PrefabAsset p) { View.Look(null); EditorState.Do(L.T("Add"), () => { var g = Object.Instantiate(p.Root); g.name = p.name; g.transform.position = View.DropPoint; EditorState.Select(g); }); }
    public bool Back() { if (codePage != null) { CloseCode(); return true; } if (page != null) { ClosePage(); return true; } if (View.Preview != null) { View.Look(null); return true; } if (EditorState.PrefabPath != null && !EditorState.Playing) { EditorState.ClosePrefab(); return true; } if (EditorState.Playing) { TogglePlay(); return true; } if (View.Game) { View.Game = false; Paint(); View.Redraw(); return true; } Leave(); return true; } public async void Leave() { if (EditorState.Dirty) { var r = await AskSave(); if (r == null) return; if (r == true && !EditorState.Save() && !await SaveAs()) return; } root.CloseProject(); }
    internal void ShowFolder(string f) { Show("Project"); files.Go(f); } internal void OpenFile(string f) => files.OpenFile(f);
    internal MenuItem2[] MainMenu()
{
    MenuItem2[] array = MainMenu_();
    MenuItem2[] array2 = Scripted.Menus("", (string p) => p.Contains('/') && !p.StartsWith("GameObject/") && !p.StartsWith("Assets/") && !p.StartsWith("CONTEXT/") && !p.StartsWith("Component/"));
    int num = 0;
    MenuItem2[] array3 = new MenuItem2[array.Length + array2.Length];
    ReadOnlySpan<MenuItem2> readOnlySpan = new ReadOnlySpan<MenuItem2>(array);
    readOnlySpan.CopyTo(new Span<MenuItem2>(array3).Slice(num, readOnlySpan.Length));
    num += readOnlySpan.Length;
    ReadOnlySpan<MenuItem2> readOnlySpan2 = new ReadOnlySpan<MenuItem2>(array2);
    readOnlySpan2.CopyTo(new Span<MenuItem2>(array3).Slice(num, readOnlySpan2.Length));
    num += readOnlySpan2.Length;
    return array3;
}
    async void FindScripts() { var q = await Ui.Ask(L.T("Find in scripts"), "", L.T("Find")); if (string.IsNullOrEmpty(q)) return; var l = new List<(string, string, string, Action)>(); foreach (var f in Project.Current.AllFiles.Where(f => f.EndsWith(".cs"))) { int n = 0; foreach (var s in File.ReadLines(Project.Current.Full(f))) { n++; if (s.Contains(q, StringComparison.OrdinalIgnoreCase) && l.Count < 2000) { int ln = n; l.Add((s.Trim(), $"{Path.GetFileName(f)}:{ln}", "file-code", () => OpenCode(f, ln))); } } } Picker.List($"{q} ({l.Count})", l); }

    private Strip strip;

    // --- the windows of tools, as tabs beside the other panels or over everything
    readonly List<WindowPage> wins = new(); EditorWindow touched; internal void Touched(EditorWindow w) { if (touched == w) return; var was = touched; touched = w; if (was != null && was != w) UnityEditor.Editor.Tell(was, "OnLostFocus"); if (w != null) UnityEditor.Editor.Tell(w, "OnFocus"); }
    string TabOf(WindowPage p) { var t = "\u2060" + p.Title; /* the mark keeps the name of a tool apart from the names of the editor's own panels */ int same = wins.TakeWhile(x => x != p).Count(x => x.Title == p.Title); return same == 0 ? t : t + " " + (same + 1); } (string, string, Control)[] ToolTabs => wins.Select(p => (TabOf(p), "app-window", (Control)p)).ToArray(); void Retab() { layout = null; Relayout(); Badges(); }
    EditorWindow Front() { if (page is WindowPage p) return p.Window; var on = wins.Where(x => x.IsEffectivelyVisible).Select(x => x.Window).ToList(); return touched != null && on.Contains(touched) ? touched : on.LastOrDefault(); }
    public void OpenWindow(EditorWindow w)
    {
        EditorWindow.front = Front; if (page is WindowPage { Window: { } window } && (object)window == w) { Scripted.Again?.Invoke(); return; }
        if (wins.Find(x => x.Window == w) is { } there) { if (there.Retitle()) Retab(); if (page is WindowPage) ClosePage(sure: true); Show(TabOf(there)); Touched(w); Scripted.Again?.Invoke(); return; }
        View.Look(null); if (w.floats) { ClosePage(sure: true); page = new WindowPage(this, w); Cover(page); Touched(w); } else DockWindow(w);
    }
    public void DockWindow(EditorWindow w) { if (page is WindowPage p && p.Window == w) { p.Moving = true; ClosePage(sure: true); } else if (page != null) ClosePage(sure: true); if (wins.All(x => x.Window != w)) wins.Add(new WindowPage(this, w, true)); Retab(); Show(TabOf(wins.Find(x => x.Window == w))); Touched(w); KeepTools(); }
    public void FloatWindow(EditorWindow w) { if (wins.RemoveAll(x => x.Window == w) > 0) Retab(); ClosePage(sure: true); page = new WindowPage(this, w); Cover(page); Touched(w); }
    public void CloseWindow(EditorWindow w)
    {
        if (touched == w) touched = null; if (page is WindowPage windowPage && (object)windowPage.Window == w) ClosePage(sure: true); if (wins.RemoveAll(x => x.Window == w) > 0) { Retab(); KeepTools(); }
    }

    /// After new scripts were loaded the windows go on where they were.
    public void Reopen()
    {
        var full = page as WindowPage; var old = wins.ToArray(); bool first = !restored; restored = true; if (full != null) { full.Moving = true; ClosePage(sure: true); } string on = low.Current ?? a.Current; wins.Clear(); touched = null;
        foreach (var p in old) if (EditorWindow.Renewed(p.Window) is { } n) wins.Add(new WindowPage(this, n, true)); if (first) Restore();
        if (old.Length > 0 || wins.Count > 0) { Retab(); if (on != null && (a.Has(on) || low.Has(on))) { if (low.Has(on)) low.Show(on); else a.Show(on); } }
        if (full != null && EditorWindow.Renewed(full.Window) is { } f) { page = new WindowPage(this, f); Cover(page); }
        Insp.Build();
    }
    bool restored; string ToolFile => Path.Combine(Project.Current.Root, "Library", "Windows.json");
    /// Which windows stand beside the panels is remembered for the next time the project is opened.
    internal void KeepTools() { try { Directory.CreateDirectory(Path.GetDirectoryName(ToolFile)); var l = new System.Text.Json.Nodes.JsonArray(); foreach (var p in wins) l.Add(new System.Text.Json.Nodes.JsonObject { ["type"] = p.Window.GetType().FullName, ["title"] = p.Title, ["data"] = UnityEditor.EditorJsonUtility.ToJson(p.Window) }); File.WriteAllText(ToolFile, l.ToJsonString()); } catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException) { } }
    void Restore() { try { if (!File.Exists(ToolFile) || System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(ToolFile)) is not System.Text.Json.Nodes.JsonArray l) return; foreach (var x in l) { var t = Types.Every.FirstOrDefault(y => y.FullName == (string)x["type"]); if (t == null || !typeof(EditorWindow).IsAssignableFrom(t) || EditorWindow.Opened.Any(w => w.GetType() == t)) continue; var w = (EditorWindow)ScriptableObject.CreateInstance(t); UnityEditor.EditorJsonUtility.FromJsonOverwrite((string)x["data"], w); w.titleContent = new GUIContent((string)x["title"]); EditorWindow.front = Front; w.Restore_(); wins.Add(new WindowPage(this, w, true)); } } catch (Exception e) { Debug.LogException(e); } }

    public void OpenAny(string f)
    {
        files.Open(f);
    }

    private MenuItem2[] MainMenu_()
    {
        MenuItem2[] array = new MenuItem2[19]
        {
            new MenuItem2(L.T("Save"), Save, "save", Checked: false, EditorState.Playing),
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null
        };
        string text = L.T("Undo");
        string undoLabel = EditorState.UndoLabel;
        array[1] = new MenuItem2(text + ((undoLabel != null) ? (": " + undoLabel) : ""), EditorState.Undo, "undo-2", Checked: false, EditorState.UndoLabel == null || EditorState.Playing);
        string text2 = L.T("Redo");
        string redoLabel = EditorState.RedoLabel;
        array[2] = new MenuItem2(text2 + ((redoLabel != null) ? (": " + redoLabel) : ""), EditorState.Redo, "redo-2", Checked: false, EditorState.RedoLabel == null || EditorState.Playing);
        array[4] = new MenuItem2(L.T("Create"), null, "plus", Checked: false, Off: false, Danger: false, Ops.CreateMenu(this, null));
        array[5] = new MenuItem2(L.T("Scene settings"), () =>
        {
            Settings.Scene(this);
        }, "sun");
        array[6] = new MenuItem2(L.T("Lighting"), () =>
        {
            Lighting.Open(this);
        }, "lightbulb");
        array[7] = new MenuItem2(L.T("Scenes in the game"), () =>
        {
            Settings.Scenes(this);
        }, "layers");
        array[8] = new MenuItem2(L.T("Animator"), () =>
        {
            RuntimeAnimatorController runtimeAnimatorController = EditorState.Active?.Above<Animator>()?.runtimeAnimatorController;
            string text3 = (((object)runtimeAnimatorController != null && runtimeAnimatorController.guid != null) ? Project.Current.PathOf(runtimeAnimatorController.guid) : null);
            if (text3 != null && text3.EndsWith(".controller"))
            {
                OpenAnimator(text3);
            }
            else
            {
                Picker.List(L.T("Animator"), (from x in Project.Current.AllFiles
                    where x.EndsWith(".controller")
                    select ((string, string x, string, Action))(Path.GetFileNameWithoutExtension(x), x: x, "workflow", () =>
                    {
                        OpenAnimator(x);
                    })).ToList());
            }
        }, "workflow");
        array[9] = new MenuItem2(L.T("Find in scripts"), () =>
        {
            FindScripts();
        }, "search");
        array[10] = new MenuItem2(L.T("Statistics"), () =>
        {
            showStats = !showStats;
            Paint();
            View.Redraw();
        }, "gauge", showStats);
        array[11] = new MenuItem2(L.T("Navigation"), null, "map", Checked: false, Off: false, Danger: false, new MenuItem2[3]
        {
            new MenuItem2(L.T("Bake all surfaces"), () =>
            {
                NavOps.BakeAll(this);
            }, "hammer"),
            new MenuItem2(L.T("Agents and areas"), () =>
            {
                NavSettings.Open(this);
            }, "person-standing"),
            new MenuItem2(L.T("Show walkable surfaces"), () =>
            {
                NavPicture.Always = !NavPicture.Always;
                View.Redraw();
            }, "eye", NavPicture.Always)
        });
        array[13] = new MenuItem2(L.T("Publish the game"), () =>
        {
            Publish.Open(this);
        }, "package", Checked: false, EditorState.Playing);
        array[14] = new MenuItem2(L.T("Quality and picture"), null, "gauge", Checked: false, Off: false, Danger: false, new MenuItem2[2]
        {
            new MenuItem2(L.T("Quality levels"), () => Publish.Quality(this), "gauge"),
            new MenuItem2(L.T("Renderer features"), () => Settings.Renderer(this), "layers")
        });
        array[15] = new MenuItem2(L.T("Project settings"), () =>
        {
            Settings.Game(this);
        }, "sliders-horizontal");
        array[16] = new MenuItem2(L.T("Settings"), () =>
        {
            Settings.Open(root);
        }, "settings");
        array[17] = new MenuItem2(L.T("Share project"), () =>
        {
            Ops.Export(this, Project.Current.Root);
        }, "share-2");
        array[18] = new MenuItem2(L.T("Close project"), Leave, "house"); var all = array.ToList();
        all.Insert(all.Count - 2, new MenuItem2(L.T("Performance test"), () => _ = PerfTest.Run(this), "activity")); all.Insert(0, new MenuItem2(L.T("Search everything"), () => Finder.Open(this), "search")); all.InsertRange(2, [new MenuItem2(L.T("Save as"), () => _ = SaveAs(), "save", Checked: false, EditorState.Playing || EditorState.PrefabPath != null), new MenuItem2(L.T("New scene"), null, "plus", Checked: false, EditorState.Playing, Danger: false, [new(L.T("With a camera and a light"), () => NewScene(true), "video"), new(L.T("Empty"), () => NewScene(false), "square-dashed")]), new MenuItem2(L.T("Open scene"), () => Picker.List(L.T("Open scene"), Project.Current.AllFiles.Where(x => x.EndsWith(".scene")).OrderBy(x => x).Select(x => (Path.GetFileNameWithoutExtension(x), x, "layers", (Action)(() => OpenScene(x)))).ToList()), "folder-open", Checked: false, EditorState.Playing)]);
        return all.ToArray();
    }
}
static class DockX { public static Bar With(this Bar b, params Control[] c) { foreach (var x in c) b.Append(x); return b; } }
