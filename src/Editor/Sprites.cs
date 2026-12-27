using Avalonia; using Avalonia.Controls; using Avalonia.Input; using Avalonia.Layout; using Avalonia.Media; using Avalonia.Media.Imaging; using Avalonia.Threading; using Star3D; using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Text.Json.Nodes; using System.Text.RegularExpressions; using System.Threading.Tasks;
namespace Star3D.Editor; using Grid = Avalonia.Controls.Grid;
using Rect = Avalonia.Rect; using V2 = Star3D.Vector2;
/// A page with a bar on top, a canvas to work on and settings beside it or below it, whichever fits the screen.
abstract class SplitPage : UserControl {
    protected readonly Main main; protected readonly StackPanel side = new() { Margin = new(0, 0, 0, 24) }; readonly Grid grid = new(); readonly ScrollViewer scroll; protected Bar bar; protected Control canvas; readonly Border top; public bool Changed { get; protected set; }
    protected SplitPage(Main m) { main = m; scroll = Ui.Scroll(side); top = new Border { Background = C.Panel, Padding = new(4, 0), BorderBrush = C.Line, BorderThickness = new(0, 0, 0, 1) }; }
    protected void Start(Bar b, Control c) { bar = b; canvas = c; top.Child = b; Content = grid; SizeChanged += (_, _) => Lay(); }
    protected virtual void Fitted() { } bool fitted, spread; void Lay() { double w = Bounds.Width, h = Bounds.Height; if (w < 10) return; bool typing = Root.Keyboard > 80, wide = typing && grid.Children.Count > 0 ? spread : w > h && w >= 470; spread = wide; if (grid.Children.Count == 0) { grid.Children.Add(top); grid.Children.Add(canvas); grid.Children.Add(scroll); } void Put(Control c, int r, int col, int span = 1) { Grid.SetRow(c, r); Grid.SetColumn(c, col); Grid.SetColumnSpan(c, span); } if (wide) { grid.ColumnDefinitions = new($"*,{(int)Math.Clamp(w * .4, 230, 420)}"); grid.RowDefinitions = new("Auto,*"); Put(top, 0, 0, 2); Put(canvas, 1, 0); Put(scroll, 1, 1); } else { grid.ColumnDefinitions = new("*"); grid.RowDefinitions = new($"Auto,*,{(int)Math.Clamp(h * (typing ? .6 : .42), 130, 460)}"); Put(top, 0, 0); Put(canvas, 1, 0); Put(scroll, 2, 0); } scroll.Background = C.Panel; if (typing) Main.Bring(this); if (!fitted) { fitted = true; Dispatcher.UIThread.Post(Fitted, DispatcherPriority.Background); } }
    protected void Head(string t, params Btn[] b) { var g = new Grid { ColumnDefinitions = new("*,Auto"), MinHeight = S.Hit, Background = C.Raised, Margin = new(0, 1, 0, 2) }; var x = Ui.Text(t, 14.5, w: FontWeight.SemiBold); x.Margin = new(12, 4); g.Children.Add(x); var s = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var y in b) s.Children.Add(y); Grid.SetColumn(s, 1); g.Children.Add(s); side.Children.Add(g); } protected void Note(string t) { var x = Ui.Text(t, 13, C.Dim); x.Margin = new(12, 6); side.Children.Add(x); }
    /// Leaves the page, asking first when something was not saved.
    public virtual async Task<bool> MayClose() { await Task.CompletedTask; return true; }
}
/// The Sprite Editor: cuts a picture into sprites, and sets their pivots, stretching borders and shapes.
sealed class SpritePage : SplitPage {
    readonly string rel; readonly Texture2D tex; SpriteSheet sheet; readonly SheetView view; readonly List<string> undo = new(), redo = new(); string state; readonly Btn undoB, redoB, applyB, cutB, drawB, trimB, modeB; internal int Selected = -1; internal int Mode; internal bool Drawing; internal Texture2D Tex => tex; internal SpriteSheet Sheet => sheet; internal SpriteRect Sel => Selected >= 0 && Selected < sheet.sprites.Count ? sheet.sprites[Selected] : null; internal (int shape, int point) Point = (-1, -1); float detail = .5f;
    static readonly string[] modes = ["Sprites", "Outline", "Physics shape"]; internal List<V2[]> Shapes => Sel == null ? null : Mode == 1 ? Sel.outline : Sel.physicsShape;
    public SpritePage(Main m, string rel)
    : base(m)
{
    this.rel = rel;
    tex = (Texture2D)Assets.Get(Project.Current.GuidOf(rel));
    if (tex.importScale != 1f)
    {
        TextureImport textureImport = TextureImport.Of(Project.Current.Info(rel));
        textureImport.maxSize = 8192;
        textureImport.compression = TextureCompression.None;
        Texture2D texture2D = (Texture2D)textureImport.Make(Project.Current.Read(rel), Project.Current.Info(rel));
        texture2D.name = tex.name;
        texture2D.guid = tex.guid;
        tex = texture2D;
    }
    sheet = tex.sheet?.Clone() ?? new SpriteSheet();
    if (sheet.mode == SpriteImportMode.Single)
    {
        if (sheet.sprites.Count == 0)
        {
            sheet.sprites.Add(new SpriteRect
            {
                id = "0"
            });
        }
        SpriteSheet spriteSheet = sheet;
        int num = 1;
        List<SpriteRect> list = new List<SpriteRect>(num);
        CollectionsMarshal.SetCount(list, num);
        CollectionsMarshal.AsSpan(list)[0] = sheet.sprites[0];
        spriteSheet.sprites = list;
        sheet.sprites[0].name = tex.name;
        sheet.sprites[0].rect = new Star3D.Rect(0f, 0f, tex.width, tex.height);
        Selected = 0;
    }
    state = Str();
    view = new SheetView(this, rel);
    undoB = new Btn("undo-2", null, () =>
    {
        Step(undo, redo);
    }, primary: false, danger: false, L.T("Undo"));
    redoB = new Btn("redo-2", null, () =>
    {
        Step(redo, undo);
    }, primary: false, danger: false, L.T("Redo"));
    applyB = new Btn("check", L.T("Apply"), Apply, primary: true);
    cutB = new Btn("scissors", null, SliceSheet, primary: false, danger: false, L.T("Slice"));
    drawB = new Btn("square-dashed", null, () =>
    {
        Drawing = !Drawing;
        Paint();
    }, primary: false, danger: false, L.T("Draw a sprite"));
    trimB = new Btn("crop", null, () =>
    {
        SpriteRect s = Sel;
        if (s != null)
        {
            Do(() =>
            {
                s.rect = SpriteTools.Trim(tex, s.rect, 8);
            });
        }
    }, primary: false, danger: false, L.T("Trim"));
    modeB = null;
    modeB = new Btn("chevron-down", L.T(modes[0]), () =>
    {
        Ui.Menu(modeB, modes.Select((string n, int i) => new MenuItem2(L.T(n), () =>
        {
            Mode = i;
            Drawing = false;
            Point = (shape: -1, point: -1);
            Fill();
            Fit();
        }, null, Mode == i)).ToArray(), L.T("Edit"));
    }, primary: false, danger: false, back: C.Raised, tip: L.T("Edit"));
    Start(new Bar().Pin(new Btn("arrow-left", null, () =>
    {
        main.ClosePage();
    }, primary: false, danger: false, L.T("Back")), applyB, modeB).With(cutB, drawB, trimB, undoB, redoB, new Btn("focus", null, Fit, primary: false, danger: false, L.T("Focus"))), view);
    Fill();
}
    void Fit() { if (Mode > 0 && Sel is { } s) view.Fit(new(s.rect.x, tex.height - s.rect.yMax, s.rect.width, s.rect.height)); else view.Fit(new(0, 0, tex.width, tex.height)); } protected override void Fitted() => Fit(); string Str() => Json.Block(sheet, _ => null).ToJsonString();
    internal void Do(Action a) { a(); Keep(); Fill(); } internal void Keep() { var n = Str(); if (n == state) return; undo.Add(state); if (undo.Count > 80) undo.RemoveAt(0); redo.Clear(); state = n; Changed = true; Paint(); } void Step(List<string> a, List<string> b) { if (a.Count == 0) return; b.Add(state); state = a[^1]; a.RemoveAt(a.Count - 1); sheet = new(); Json.Read(System.Text.Json.Nodes.JsonNode.Parse(state), sheet, (_, _) => null); if (Selected >= sheet.sprites.Count) Selected = -1; Point = (-1, -1); Changed = true; Fill(); }
    internal void Paint() { undoB.Off = undo.Count == 0; redoB.Off = redo.Count == 0; applyB.Off = !Changed; bool multi = sheet.mode == SpriteImportMode.Multiple; cutB.Off = drawB.Off = !multi || Mode != 0; trimB.Off = Sel == null || !multi || Mode != 0; drawB.Selected = Drawing; modeB.Label.Text = L.T(modes[Mode]); bar.InvalidateMeasure(); view.InvalidateVisual(); }
    void Apply() { Project.Current.SaveSheet(rel, sheet); Changed = false; Paint(); Ui.Toast(L.T("Saved")); } public override async Task<bool> MayClose() { if (!Changed) return true; var r = await Ui.Choose(L.T("Save changes?"), Path.GetFileName(rel), L.T("Save"), L.T("Don't save")); if (r == null) return false; if (r == true) Project.Current.SaveSheet(rel, sheet); return true; }
    internal void Pick(int i) { Selected = i; Point = (-1, -1); Fill(); if (Mode > 0) Fit(); }
    void Num(string n, Func<double> g, Action<float> s, double lo = double.MinValue) => side.Children.Add(new Row(Ui.Text(L.T(n), 14, C.Dim), new NumBox(null, null, () => g(), v => { s((float)Math.Max(lo, v)); view.InvalidateVisual(); }, () => { }, Keep), 120));
    void Fill() { side.Children.Clear(); Paint(); if (Mode == 0) { Head(L.T("Picture")); Btn mb = null; mb = new Btn("chevron-down", L.T(sheet.mode == SpriteImportMode.Single ? "One sprite" : "Several sprites"), () => Ui.Menu(mb, [new(L.T("One sprite"), () => Do(() => { sheet.mode = SpriteImportMode.Single; var k = Sel ?? new SpriteRect(); k.id = "0"; k.name = tex.name; k.rect = new(0, 0, tex.width, tex.height); sheet.sprites = [k]; Selected = 0; }), null, sheet.mode == SpriteImportMode.Single), new(L.T("Several sprites"), () => Do(() => { if (sheet.mode == SpriteImportMode.Multiple) return; sheet.mode = SpriteImportMode.Multiple; sheet.sprites.Clear(); Selected = -1; }), null, sheet.mode == SpriteImportMode.Multiple)], L.T("Picture")), back: C.Raised, tip: L.T("Picture")); side.Children.Add(new Row(Ui.Text(L.T("Holds"), 14, C.Dim), mb, 120)); Num("Pixels Per Unit", () => sheet.pixelsPerUnit, v => sheet.pixelsPerUnit = v, .01); if (sheet.mode == SpriteImportMode.Multiple && sheet.sprites.Count == 0) { Note(L.T("Slice the picture automatically, or draw sprites yourself.")); side.Children.Add(new Btn("scissors", L.T("Slice"), SliceSheet, true) { Margin = new(12, 6), HorizontalAlignment = HorizontalAlignment.Left }); } }
        if (Sel is not { } s) { if (sheet.sprites.Count > 0) { Head(L.F("{0} sprites", sheet.sprites.Count)); Note(L.T("Tap a sprite to edit it")); } return; } bool multi = sheet.mode == SpriteImportMode.Multiple;
        if (Mode == 0) { Head(s.name, multi ? [new Btn("copy-plus", null, () => Do(() => { var c = s.Clone(); c.id = Guid.NewGuid().ToString("N")[..12]; c.name = Free(s.name); c.rect.x = Math.Min(tex.width - c.rect.width, c.rect.x + 8); sheet.sprites.Add(c); Selected = sheet.sprites.Count - 1; }), tip: L.T("Duplicate")), new Btn("trash-2", null, () => Do(() => { sheet.sprites.RemoveAt(Selected); Selected = -1; }), tip: L.T("Delete"))] : []);
            if (multi) { side.Children.Add(new Row(Ui.Text(L.T("Name"), 14, C.Dim), Ui.Input(s.name, v => { if (!string.IsNullOrWhiteSpace(v)) { s.name = v; Keep(); } }), 120)); side.Children.Add(main.Insp.Value(L.T("Rect"), typeof(Star3D.Rect), () => s.rect, v => { var q = (Star3D.Rect)v; float x0 = Mathf.Clamp(q.x, 0, tex.width - 1), y0 = Mathf.Clamp(q.y, 0, tex.height - 1); s.rect = new(x0, y0, Mathf.Clamp(q.width, 1, tex.width - x0), Mathf.Clamp(q.height, 1, tex.height - y0)); view.InvalidateVisual(); }, Keep)); }
            Btn pb = null; pb = new Btn("chevron-down", L.T(InspectorPanel.Nice(s.alignment.ToString())), () => Ui.Menu(pb, Enum.GetValues<SpriteAlignment>().Select(a => new MenuItem2(L.T(InspectorPanel.Nice(a.ToString())), () => Do(() => { s.pivot = s.Pivot; s.alignment = a; }), null, a == s.alignment)).ToArray(), L.T("Pivot")), back: C.Raised, tip: L.T("Pivot")); side.Children.Add(new Row(Ui.Text(L.T("Pivot"), 14, C.Dim), pb, 120)); if (s.alignment == SpriteAlignment.Custom) side.Children.Add(main.Insp.Value(L.T("Custom pivot"), typeof(V2), () => s.pivot, v => { s.pivot = (V2)v; view.InvalidateVisual(); }, Keep)); if (sheet.sprites.Count > 1) side.Children.Add(new Btn("copy", L.T("Use this pivot for all sprites"), () => Do(() => { foreach (var x in sheet.sprites) { x.alignment = s.alignment; x.pivot = s.pivot; } })) { Margin = new(10, 2), HorizontalAlignment = HorizontalAlignment.Left });
            Head(L.T("Border")); Num("Left", () => s.border.x, v => s.border = s.border with { x = v }, 0); Num("Right", () => s.border.z, v => s.border = s.border with { z = v }, 0); Num("Top", () => s.border.w, v => s.border = s.border with { w = v }, 0); Num("Bottom", () => s.border.y, v => s.border = s.border with { y = v }, 0); Note(L.T("Borders keep their size when a Sliced or Tiled sprite is stretched.")); return; }
        Head(L.T(modes[Mode]) + ": " + s.name, new Btn("plus", null, () => Do(() => { var r = s.rect; Shapes.Add([new(0, 0), new(r.width, 0), new(r.width, r.height), new(0, r.height)]); }), tip: L.T("Add shape")), new Btn("trash-2", null, () => { if (Point.shape < 0) { if (Shapes.Count > 0) Do(Shapes.Clear); return; } Do(() => { var sh = Shapes[Point.shape]; if (Point.point < 0 || sh.Length <= 3) Shapes.RemoveAt(Point.shape); else Shapes[Point.shape] = sh.Where((_, i) => i != Point.point).ToArray(); Point = (-1, -1); }); }, tip: L.T("Delete")));
        side.Children.Add(new Row(Ui.Text(L.T("Detail"), 14, C.Dim), new Slide(0, 1, () => detail, v => detail = (float)v, () => { }, () => { }), 120)); var w = new WrapPanel { Margin = new(10, 6), ItemSpacing = 8, LineSpacing = 6 }; w.Children.Add(new Btn("sparkles", L.T("Trace the picture"), () => Do(() => Trace(s)), true)); if (sheet.sprites.Count > 1) w.Children.Add(new Btn("copy", L.T("Trace all sprites"), () => Do(() => { foreach (var x in sheet.sprites) Trace(x); }), back: C.Raised)); side.Children.Add(w); Note(L.T("Drag a point to move it, or tap an edge to add one.")); Note(L.T(Mode == 1 ? "Only what is inside the outline is drawn." : "Used by polygon colliders and tiles. Without one, the outline is used.")); }
    void Trace(SpriteRect s) { var l = SpriteTools.Outline(tex, s.rect, detail); if (Mode == 1) s.outline = l; else s.physicsShape = l; Point = (-1, -1); } internal string Free(string n) { var have = sheet.sprites.Select(x => x.name).ToHashSet(); if (!have.Contains(n)) return n; var b = System.Text.RegularExpressions.Regex.Replace(n, @"_\d+$", ""); for (int i = 0; ; i++) if (!have.Contains($"{b}_{i}")) return $"{b}_{i}"; }
    // slicing
    static int how; static V2 cell = new(32, 32), offset, pad; static int cols = 4, rows = 4, keep; static bool skipEmpty = true; static SpriteAlignment align;
    void SliceSheet() { var p = new StackPanel { Margin = new(0, 4, 0, 12) }; Control top = null; void Build() { p.Children.Clear(); Btn Menu(string label, Func<string> now, params (string n, Action a, bool on)[] o) { Btn b = null; b = new Btn("chevron-down", now(), () => Ui.Menu(b, o.Select(x => new MenuItem2(x.n, () => { x.a(); Build(); }, null, x.on)).ToArray(), label), back: C.Raised, tip: label); p.Children.Add(new Row(Ui.Text(label, 14, C.Dim), b, 120)); return b; } string[] ways = [L.T("Automatic"), L.T("Grid by cell size"), L.T("Grid by cell count")]; Menu(L.T("Slice by"), () => ways[how], ways.Select((n, i) => (n, (Action)(() => how = i), how == i)).ToArray());
            void Vec(string n, Func<V2> g, Action<V2> s, bool pos = false) => p.Children.Add(main.Insp.Value(L.T(n), typeof(V2), () => g(), v => { var q = (V2)v; s(new(Mathf.Max(pos ? 1 : 0, MathF.Round(q.x)), Mathf.Max(pos ? 1 : 0, MathF.Round(q.y)))); })); if (how == 1) Vec("Cell size", () => cell, v => cell = v, true); if (how == 2) Vec("Columns and rows", () => new(cols, rows), v => { cols = (int)v.x; rows = (int)v.y; }, true); if (how > 0) { Vec("Offset", () => offset, v => offset = v); Vec("Gap", () => pad, v => pad = v); p.Children.Add(main.Insp.Value(L.T("Skip empty cells"), typeof(bool), () => skipEmpty, v => skipEmpty = (bool)v)); }
            Menu(L.T("Pivot"), () => L.T(InspectorPanel.Nice(align.ToString())), Enum.GetValues<SpriteAlignment>().Where(a => a != SpriteAlignment.Custom).Select(a => (L.T(InspectorPanel.Nice(a.ToString())), (Action)(() => align = a), a == align)).ToArray()); string[] ks = [L.T("Replace them all"), L.T("Keep names where they overlap"), L.T("Only add new ones")]; if (sheet.sprites.Count > 0) Menu(L.T("Existing sprites"), () => ks[keep], ks.Select((n, i) => (n, (Action)(() => keep = i), keep == i)).ToArray()); if (how > 0) { var n = Cells().Count; var t = Ui.Text(L.F("{0} sprites", n), 13, C.Dim); t.Margin = new(12, 6); p.Children.Add(t); } }
        Build(); top = Ui.Sheet(L.T("Slice"), Ui.Scroll(p), [new Btn(null, L.T("Cancel"), () => Ui.Close(top)), new Btn(null, L.T("Slice"), () => { Ui.Close(top); Slice(); }, true)]); }
    List<Star3D.Rect> Cells() { if (how == 0) return SpriteTools.Islands(tex); float cw = how == 1 ? cell.x : MathF.Floor((tex.width - offset.x - pad.x * (cols - 1)) / cols), ch = how == 1 ? cell.y : MathF.Floor((tex.height - offset.y - pad.y * (rows - 1)) / rows); var l = new List<Star3D.Rect>(); if (cw < 1 || ch < 1) return l; for (float y = tex.height - offset.y - ch; y >= -.01f && l.Count < 20000; y -= ch + pad.y) for (float x = offset.x; x + cw <= tex.width + .01f; x += cw + pad.x) { var r = new Star3D.Rect(x, Mathf.Max(0, y), cw, ch); if (!skipEmpty || !SpriteTools.Empty(tex, r)) l.Add(r); } return l; }
    internal void Slice() { var l = Cells(); if (l.Count == 0) { Ui.Toast(L.T("Nothing was found to cut")); return; } Do(() => { sheet.mode = SpriteImportMode.Multiple; var old = sheet.sprites.ToList(); if (keep != 2) sheet.sprites.Clear(); int n = 0; foreach (var r in l) { var hit = keep == 0 ? null : old.FirstOrDefault(o => o.rect.Overlaps(r)); if (hit != null && keep == 2) continue; if (hit != null) { hit.rect = r; old.Remove(hit); sheet.sprites.Add(hit); continue; } string name; do name = $"{tex.name}_{n++}"; while (sheet.sprites.Concat(keep == 0 ? [] : old).Any(x => x.name == name)); sheet.sprites.Add(new() { name = name, rect = r, alignment = align }); } Selected = -1; }); }
    /// For the tests: automatic, or a grid of cells.
    internal void SliceAs(int kind, int w, int h) { how = kind; cell = new(w, h); offset = pad = default; keep = 0; Slice(); }
}
/// The picture with the sprites marked on it. Heights are flipped, because pictures count from the top here and from the bottom in the engine.
sealed class SheetView : GraphView {
    readonly SpritePage p; readonly Bitmap pic; readonly int W, H; protected override double Most => 48; protected override double Least => .02; V2? from; Star3D.Rect fresh; Star3D.Rect start; Vector4 b0; V2 pv0; V2 acc;
    public SheetView(SpritePage p, string rel)
{
    this.p = p;
    W = p.Tex.width;
    H = p.Tex.height;
    try
    {
        pic = Thumbs.Whole(rel);
    }
    catch (Exception)
    {
    }
    RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
}
    Rect R(Star3D.Rect r) => new(r.x, H - r.y - r.height, r.width, r.height); record Grip(string kind, int i); Point Piv(SpriteRect s) { var v = s.Pivot; return new(s.rect.x + v.x * s.rect.width, H - s.rect.y - v.y * s.rect.height); } Point Px(SpriteRect s, V2 v) => new(s.rect.x + v.x, H - s.rect.y - v.y);
    IEnumerable<(Grip g, Point at)> Grips() { if (p.Sel is not { } s) yield break; if (p.Mode == 0) { var r = R(s.rect); if (s.border != Vector4.zero) { yield return (new("border", 0), new(r.X + s.border.x, r.Center.Y)); yield return (new("border", 1), new(r.Center.X, r.Bottom - s.border.y)); yield return (new("border", 2), new(r.Right - s.border.z, r.Center.Y)); yield return (new("border", 3), new(r.Center.X, r.Y + s.border.w)); } yield return (new("pivot", 0), Piv(s)); if (p.Sheet.mode == SpriteImportMode.Multiple) for (int i = 0; i < 9; i++) if (i != 4) yield return (new("size", i), new(r.X + r.Width * (i % 3) / 2, r.Y + r.Height * (i / 3) / 2)); } else for (int k = 0; k < p.Shapes.Count; k++) for (int i = 0; i < p.Shapes[k].Length; i++) yield return (new("point", k * 100000 + i), Px(s, p.Shapes[k][i])); }
    protected override object Hit(Point g, double reach) { if (p.Drawing) return "new"; reach = Math.Max(reach, 10 / zoom); Grip best = null; double bd = reach; foreach (var (k, at) in Grips()) { double d = ((Vector)(at - g)).Length; if (d < bd) { bd = d; best = k; } } if (best != null) return best; if (p.Mode == 0) { int n = -1; double a = double.MaxValue; for (int i = 0; i < p.Sheet.sprites.Count; i++) { var r = R(p.Sheet.sprites[i].rect); if (r.Contains(g) && r.Width * r.Height < a) { a = r.Width * r.Height; n = i; } } return n < 0 ? null : n == p.Selected && p.Sheet.mode == SpriteImportMode.Multiple ? new Grip("move", n) : n; }
        if (p.Sel is { } s) for (int k = 0; k < p.Shapes.Count; k++) { var sh = p.Shapes[k]; for (int i = 0; i < sh.Length; i++) { var a = Px(s, sh[i]); var b = Px(s, sh[(i + 1) % sh.Length]); var e = (Vector)(b - a); double t = Math.Clamp(((g.X - a.X) * e.X + (g.Y - a.Y) * e.Y) / Math.Max(1e-6, e.SquaredLength), 0, 1); if (((Vector)(a + e * t - g)).Length < reach * .8) return new Grip("edge", k * 100000 + i); } } return null; }
    V2 Eng(Point g) => new((float)g.X, (float)(H - g.Y)); static float Rn(double v) => (float)Math.Round(v);
    protected override void Tap(object o, Point g) { if (o is int i) p.Pick(i); else if (o is Grip { kind: "point" } q) { p.Point = (q.i / 100000, q.i % 100000); p.Paint(); } else if (o is Grip { kind: "edge" } e) { var s = p.Sel; int k = e.i / 100000, j = e.i % 100000; p.Do(() => { var l = p.Shapes[k].ToList(); var v = Eng(g); l.Insert(j + 1, new(Rn(v.x - s.rect.x), Rn(v.y - s.rect.y))); p.Shapes[k] = l.ToArray(); p.Point = (k, j + 1); }); } else if (o == null && p.Sheet.mode == SpriteImportMode.Multiple) { if (p.Mode == 0) p.Pick(-1); else { int n = p.Sheet.sprites.FindIndex(s => R(s.rect).Contains(g)); if (n >= 0 && n != p.Selected) p.Pick(n); } } }
    protected override bool CanDrag(object o) => o is "new" || o is Grip g && g.kind != "edge"; protected override void DragStart(object o) { acc = default; if (p.Sel is { } s) { start = s.rect; b0 = s.border; pv0 = s.Pivot; } from = null; }
    protected override void DragBy(object o, Vector d) { acc += new V2((float)d.X, -(float)d.Y); if (o is "new") { var h = Eng(Held); from ??= h; var a = from.Value; var b = a + acc; float x0 = Mathf.Clamp(Rn(Math.Min(a.x, b.x)), 0, W), x1 = Mathf.Clamp(Rn(Math.Max(a.x, b.x)), 0, W), y0 = Mathf.Clamp(Rn(Math.Min(a.y, b.y)), 0, H), y1 = Mathf.Clamp(Rn(Math.Max(a.y, b.y)), 0, H); fresh = new(x0, y0, x1 - x0, y1 - y0); InvalidateVisual(); return; }
        if (o is not Grip g || p.Sel is not { } s) return; switch (g.kind) { case "move": s.rect = new(Mathf.Clamp(Rn(start.x + acc.x), 0, W - start.width), Mathf.Clamp(Rn(start.y + acc.y), 0, H - start.height), start.width, start.height); break;
            case "size": { float x0 = start.x, x1 = start.xMax, y0 = start.y, y1 = start.yMax; int cx = g.i % 3, cy = g.i / 3; if (cx == 0) x0 = Mathf.Clamp(Rn(x0 + acc.x), 0, x1 - 1); if (cx == 2) x1 = Mathf.Clamp(Rn(x1 + acc.x), x0 + 1, W); if (cy == 2) y0 = Mathf.Clamp(Rn(y0 + acc.y), 0, y1 - 1); if (cy == 0) y1 = Mathf.Clamp(Rn(y1 + acc.y), y0 + 1, H); s.rect = new(x0, y0, x1 - x0, y1 - y0); break; }
            case "pivot": s.alignment = SpriteAlignment.Custom; s.pivot = new(MathF.Round((pv0.x * s.rect.width + acc.x) * 2) / 2 / s.rect.width, MathF.Round((pv0.y * s.rect.height + acc.y) * 2) / 2 / s.rect.height); break;
            case "border": { float w = s.rect.width, h = s.rect.height; var b = b0; switch (g.i) { case 0: b.x = Mathf.Clamp(Rn(b0.x + acc.x), 0, w - b.z); break; case 1: b.y = Mathf.Clamp(Rn(b0.y + acc.y), 0, h - b.w); break; case 2: b.z = Mathf.Clamp(Rn(b0.z - acc.x), 0, w - b.x); break; default: b.w = Mathf.Clamp(Rn(b0.w - acc.y), 0, h - b.y); break; } s.border = b; break; }
            case "point": { int k = g.i / 100000, i = g.i % 100000; if (from == null) from = p.Shapes[k][i]; var v = from.Value + acc; p.Shapes[k][i] = new(Mathf.Clamp(Rn(v.x), 0, s.rect.width), Mathf.Clamp(Rn(v.y), 0, s.rect.height)); p.Point = (k, i); break; } } InvalidateVisual(); }
    protected override void DragEnd(object o) { if (o is "new") { if (fresh.width >= 1 && fresh.height >= 1) p.Do(() => { p.Sheet.sprites.Add(new() { name = p.Free(p.Tex.name + "_0"), rect = fresh }); p.Selected = p.Sheet.sprites.Count - 1; p.Drawing = false; }); fresh = default; from = null; return; } from = null; p.Do(() => { }); }
    protected override void Draw(DrawingContext c, Rect vw) { double u = 1 / zoom; var all = new Rect(0, 0, W, H); using (c.PushClip(all)) { double q = Math.Max(4, 10 * u); var v = vw.Intersect(all); c.FillRectangle(C.Hex("#3A3F48"), all); if (v.Width / q * (v.Height / q) < 40000) for (double y = Math.Floor(v.Y / q) * q; y < v.Bottom; y += q) for (double x = Math.Floor(v.X / q) * q; x < v.Right; x += q) if (((long)Math.Round(x / q) + (long)Math.Round(y / q)) % 2 == 0) c.FillRectangle(C.Hex("#4A505A"), new(x, y, q, q)); if (pic != null) c.DrawImage(pic, new(pic.Size), all); } c.DrawRectangle(new Pen(C.Dim, u), all);
        var thin = new Pen(new SolidColorBrush(Avalonia.Media.Color.FromArgb(190, 255, 255, 255)), u); for (int i = 0; i < p.Sheet.sprites.Count; i++) if (i != p.Selected) { var r = R(p.Sheet.sprites[i].rect); if (r.Intersects(vw)) { c.DrawRectangle(new Pen(C.Shade, 3 * u), r); c.DrawRectangle(thin, r); } }
        if (p.Drawing && fresh.width > 0) c.DrawRectangle(new Pen(C.Accent, 2 * u), R(fresh)); if (p.Sel is not { } s) return; var sr = R(s.rect); c.DrawRectangle(new Pen(C.Accent, 2 * u), sr); if (p.Mode == 0) { var bp = new Pen(C.Y, 1.5 * u); if (s.border.x > 0) c.DrawLine(bp, new(sr.X + s.border.x, sr.Y), new(sr.X + s.border.x, sr.Bottom)); if (s.border.z > 0) c.DrawLine(bp, new(sr.Right - s.border.z, sr.Y), new(sr.Right - s.border.z, sr.Bottom)); if (s.border.y > 0) c.DrawLine(bp, new(sr.X, sr.Bottom - s.border.y), new(sr.Right, sr.Bottom - s.border.y)); if (s.border.w > 0) c.DrawLine(bp, new(sr.X, sr.Y + s.border.w), new(sr.Right, sr.Y + s.border.w)); foreach (var (g, at) in Grips()) { if (g.kind == "pivot") { c.DrawEllipse(null, new Pen(Brushes.Black, 5 * u), at, 7 * u, 7 * u); c.DrawEllipse(C.AccentSoft, new Pen(Brushes.White, 2 * u), at, 7 * u, 7 * u); } else c.DrawRectangle(g.kind == "border" ? C.Y : Brushes.White, new Pen(C.Accent, 1.5 * u), new Rect(at.X - 5 * u, at.Y - 5 * u, 10 * u, 10 * u)); } return; }
        for (int k = 0; k < p.Shapes.Count; k++) { var sh = p.Shapes[k]; var pen = new Pen(p.Mode == 1 ? C.Warn : C.Y, 2 * u); for (int i = 0; i < sh.Length; i++) c.DrawLine(pen, Px(s, sh[i]), Px(s, sh[(i + 1) % sh.Length])); for (int i = 0; i < sh.Length; i++) c.DrawEllipse(p.Point == (k, i) ? C.Accent : Brushes.White, new Pen(Brushes.Black, u), Px(s, sh[i]), 4.5 * u, 4.5 * u); } }
}
