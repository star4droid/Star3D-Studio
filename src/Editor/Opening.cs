using Avalonia; using Avalonia.Controls; using Avalonia.Input; using Avalonia.Layout; using Avalonia.Media; using Avalonia.Threading; using System; using System.IO; using System.Linq; using System.Text.RegularExpressions; using System.Threading.Tasks;
namespace Star3D.Editor; using Rect = Avalonia.Rect; using TextAlignment = Avalonia.Media.TextAlignment;
/// Covers the whole screen while a project opens: says what is happening, keeps every touch away from the editor, and can be cancelled.
sealed class Opening : Border {
    public sealed class Left : Exception { }
    readonly TextBlock says = Ui.Text("", 14, C.Dim); readonly Line line = new(); readonly Btn stop; readonly TaskCompletionSource gone = new(); public bool Cancelled { get; private set; }
    public Opening(string name) {
        Background = C.Bg; Focusable = true; var t = Ui.Text(name, 18, w: FontWeight.Bold); t.TextAlignment = TextAlignment.Center; t.TextWrapping = TextWrapping.Wrap; t.MaxLines = 3; t.TextTrimming = TextTrimming.CharacterEllipsis; says.TextAlignment = TextAlignment.Center; says.TextWrapping = TextWrapping.Wrap; says.MinHeight = S.Pt(14) * 2.8;
        stop = new Btn("x", L.T("Cancel"), Cancel, back: C.Raised) { HorizontalAlignment = HorizontalAlignment.Center };
        var p = new StackPanel { Spacing = 14, Margin = new(24), MaxWidth = 380, VerticalAlignment = VerticalAlignment.Center }; p.Children.Add(new Icon("gamepad-2", 40, C.Accent) { HorizontalAlignment = HorizontalAlignment.Center }); p.Children.Add(t); p.Children.Add(line); p.Children.Add(says); p.Children.Add(stop); Child = Ui.Scroll(p); ((ScrollViewer)Child).VerticalContentAlignment = VerticalAlignment.Center;
        PointerPressed += (_, e) => e.Handled = true; PointerMoved += (_, e) => e.Handled = true; PointerReleased += (_, e) => e.Handled = true; PointerWheelChanged += (_, e) => e.Handled = true; }
    public void Cancel() { if (Cancelled) return; Cancelled = true; stop.IsEnabled = false; says.Text = L.T("Cancelling..."); gone.TrySetResult(); }
    /// Shows a stage and lets the screen draw it and hear touches before the work goes on.
    public async Task Step(string what, double at) { Check(); says.Text = L.T(what); line.At = at; await Breathe(); }
    public async Task Breathe() { await Task.Delay(1); await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background); Check(); } public void Check() { if (Cancelled) throw new Left(); }
    /// Waits for work in the background, or leaves at once when it is cancelled.
    public async Task<T> For<T>(Task<T> t) { await Task.WhenAny(t, gone.Task); Check(); return await t; } public async Task For(Task t) { await Task.WhenAny(t, gone.Task); Check(); await t; }
    /// Reads what the scene uses one by one, so the bar moves and Cancel answers.
    public async Task Warm(string scene, double from, double to) { string text; try { text = await Task.Run(() => File.ReadAllText(Project.Current.Full(scene))); } catch (IOException) { return; }
        var ids = Regex.Matches(text, "\"guid\"\\s*:\\s*\"([^\"#]+)").Select(m => m.Groups[1].Value).Where(g => !g.StartsWith("builtin/")).Distinct().ToArray(); var w = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < ids.Length; i++) { try { if (Assets.Get(ids[i]) is ModelAsset m) _ = m.Root; } catch (Exception e) when (e is not Left) { Debug.LogException(e); } if (w.ElapsedMilliseconds < 40) continue; line.At = from + (to - from) * (i + 1) / ids.Length; says.Text = L.F("Loading files: {0}", $"\u2066{i + 1} / {ids.Length}\u2069"); await Breathe(); w.Restart(); } }
    sealed class Line : Control { double at; public double At { set { at = Math.Clamp(value, 0, 1); InvalidateVisual(); } } public Line() { Height = 6; } public override void Render(DrawingContext c) { var r = new RoundedRect(new Rect(Bounds.Size), 3); c.DrawRectangle(C.Raised, null, r); if (at > 0) c.DrawRectangle(C.Accent, null, new RoundedRect(new Rect(0, 0, Math.Max(6, Bounds.Width * at), Bounds.Height), 3)); } }
}
