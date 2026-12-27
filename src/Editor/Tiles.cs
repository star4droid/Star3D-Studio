using Avalonia; using Avalonia.Controls; using Avalonia.Input; using Avalonia.Layout; using Avalonia.Media; using Avalonia.Media.Imaging; using Avalonia.Threading; using Star3D; using Star3D.Tilemaps; using System; using System.Collections.Generic; using System.Linq; using System.Runtime.InteropServices; using Star3D.Rendering.Universal; using Star3D.U2D;
namespace Star3D.Editor;
using Grid = Avalonia.Controls.Grid; using Rect = Avalonia.Rect;
/// Something that takes the finger over the scene instead of selecting, such as a tile brush or the points of a collider.
interface ISceneTool { bool Down(Ray r, float reach); void Move(Ray r); void Up(bool lost); void Draw(); }
/// A tool that uses the move, turn and size handles for what it has chosen inside one object.
interface IShaper : ISceneTool { bool Boxing { get; } bool Pose(out Vector3 p, out Quaternion q); void Begin(); void Apply(Vector3 move, Quaternion turn, Vector3 size); void Finish(); void Box(Rect r, bool add); bool Tap(Avalonia.Point p, bool touch, bool add); }
enum TileTool { Brush, Box, Fill, Pick, Erase }
/// The Tile Palette: choose tiles here and paint them on the scene.
sealed class TilePanel : UserControl, ISceneTool {
    readonly Main main; TilePalette pal; string palFile; readonly PaletteView view; readonly Btn palB, mapB; readonly Dictionary<TileTool, Btn> tools = new(); readonly Bar bar; readonly Grid grid = new() { RowDefinitions = new("Auto,Auto,*") }; readonly ContentControl body = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch }; TileTool tool = TileTool.Brush; bool on; long mapId; internal TilePalette Palette => pal;
    /// What the brush leaves behind: tiles by their distance from the finger's cell.
    internal readonly Dictionary<(int x, int y), (TileBase t, int turn)> stamp = new();
    public TilePanel(Main m) { main = m; view = new(this); palB = new Btn("chevron-down", L.T("Palette"), PickPalette, back: C.Raised, tip: L.T("Palette")); mapB = new Btn("chevron-down", L.T("Tilemap"), PickMap, back: C.Raised, tip: L.T("Tilemap")); void T(TileTool t, string icon, string n) => tools[t] = new Btn(icon, null, () => { tool = t; on = true; Paint(); }, tip: L.T(n)); T(TileTool.Brush, "paintbrush", "Paint"); T(TileTool.Box, "square", "Fill a box"); T(TileTool.Fill, "paint-bucket", "Fill an area"); T(TileTool.Pick, "pipette", "Pick from the scene"); T(TileTool.Erase, "eraser", "Erase"); bar = new Bar().Pin(tools[TileTool.Brush], tools[TileTool.Erase]).With(tools[TileTool.Box], tools[TileTool.Fill], tools[TileTool.Pick], new Btn("rotate-cw", null, () => Turn(true), tip: L.T("Rotate the brush")), new Btn("flip-horizontal-2", null, () => Turn(false), tip: L.T("Mirror the brush")), new Btn("mouse-pointer-2", null, () => { on = false; Paint(); }, tip: L.T("Stop painting"))); bar.Margin = new(4, 2);
        var row = new Grid { ColumnDefinitions = new("*,*"), Margin = new(4, 0, 4, 2) }; foreach (var b in new[] { mapB, palB }) { b.Margin = new(2, 0); Grid.SetColumn(b, row.Children.Count); b.Label.TextWrapping = TextWrapping.NoWrap; b.Label.TextTrimming = TextTrimming.CharacterEllipsis; row.Children.Add(b); } grid.Children.Add(bar); Grid.SetRow(row, 1); grid.Children.Add(row); Grid.SetRow(body, 2); grid.Children.Add(body); Content = grid; EditorState.SceneReplaced += Paint; EditorState.SelectionChanged += Follow; Paint(); }
    void Follow() { if (EditorState.Active?.GetComponent<Tilemap>() is { } t) mapId = t.gameObject.fileId; else if (on && EditorState.Active != null) { } Paint(); }
    IEnumerable<Tilemap> Maps() => EditorState.All().Select(g => g.GetComponent<Tilemap>()).Where(t => t != null); internal Tilemap Map => Maps().FirstOrDefault(t => t.gameObject.fileId == mapId) ?? Maps().FirstOrDefault();
    public void Showing(bool yes) { if (!yes) on = false; else if (pal == null) { var f = Project.Current.AllFiles.FirstOrDefault(IsPalette); if (f != null) Open(f); } Paint(); } static bool IsPalette(string f) => f.EndsWith(".asset") && Assets.Get(Project.Current.GuidOf(f)) is TilePalette;
    internal void Paint() { foreach (var (t, b) in tools) { b.Selected = on && t == tool; b.Off = EditorState.Playing; } palB.Label.Text = pal?.name ?? L.T("Palette"); mapB.Label.Text = Map?.name ?? L.T("Tilemap"); Control want = Maps().Any() ? pal == null ? NoPalette() : view : NoMap(); if (want != view || body.Content != view) body.Content = want; if (on && !EditorState.Playing && Map != null && IsEffectivelyVisible) main.View.Tool2 = this; else if (main.View.Tool2 == this) main.View.Tool2 = null; view.InvalidateVisual(); main.View.Redraw(); }
    Control NoMap() => Ui.Empty("grid-3x3", L.T("The scene has no tilemap yet"), new Btn("plus", L.T("Add a tilemap"), () => { AddMap(main); Paint(); }, true)); Control NoPalette() => Ui.Empty("image", L.T("Choose a picture of tiles to paint with"), new Btn("plus", L.T("New palette"), NewPalette, true));
    public static void AddMap(Main m) => EditorState.Do(L.T("Tilemap"), () => { var g = new GameObject("Grid"); g.AddComponent<Star3D.Grid>(); var t = new GameObject("Tilemap"); t.transform.SetParent(g.transform, false); t.AddComponent<Tilemap>(); t.AddComponent<TilemapRenderer>(); EditorState.Select(t); m.View.Flat = true; });
    void PickMap() { var l = Maps().Select(t => new MenuItem2(t.name, () => { mapId = t.gameObject.fileId; EditorState.Select(t.gameObject); Paint(); }, "grid-3x3", t == Map)).ToList(); if (l.Count > 0) l.Add(null); l.Add(new(L.T("Add a layer"), () => { if (Map is not { } o) AddMap(main); else EditorState.Do(L.T("Tilemap"), () => { var t = new GameObject(Ops.Unique("Tilemap", o.transform.parent)); t.transform.SetParent(o.transform.parent, false); t.AddComponent<Tilemap>(); t.AddComponent<TilemapRenderer>().sortingOrder = Maps().Max(x => x.GetComponent<TilemapRenderer>()?.sortingOrder ?? 0) + 1; EditorState.Select(t); }); Paint(); }, "plus")); Ui.Menu(mapB, l.ToArray(), L.T("Tilemap")); }
    void PickPalette() { var l = Project.Current.AllFiles.Where(IsPalette).Select(f => new MenuItem2(Path.GetFileNameWithoutExtension(f), () => Open(f), "image", f == palFile)).ToList(); if (l.Count > 0) l.Add(null); l.Add(new(L.T("New palette"), NewPalette, "plus")); if (pal != null) l.Add(new(L.T("Add a tile"), AddTile, "square-plus")); Ui.Menu(palB, l.ToArray(), L.T("Palette")); }
    internal void Open(string f) { palFile = f; pal = Assets.Get(Project.Current.GuidOf(f)) as TilePalette; stamp.Clear(); view.Fresh(); if (pal?.cells.FirstOrDefault() is { } c) { view.Choose(c.x, c.y, c.x, c.y); Take(); } Paint(); }
    void NewPalette() => Picker.Object(typeof(Texture2D), null, o => { if (o is Texture2D t) FromPicture(t); });
    internal void FromPicture(Texture2D t) { var p = Project.Current; var rel = p.PathOf(t.guid); if (rel == null) return; if (t.sheet == null || t.sheet.mode == SpriteImportMode.Single) { Ui.Menu(null, [new(L.T("Cut it in the Sprite Editor"), () => main.OpenSprites(rel), "scissors"), new(L.T("Use it as one tile"), () => { if (t.sheet == null) p.SaveSheet(rel, new()); Make((Texture2D)Assets.Get(p.GuidOf(rel))); }, "square")], L.T("This picture is not cut into tiles yet")); return; } Make(t); }
    void Make(Texture2D t) { if (t.sprites.Count == 0) return; var p = Project.Current; var rel = p.PathOf(t.guid); float w = t.sprites.GroupBy(s => s.rect.width).OrderByDescending(g => g.Count()).First().Key, h = t.sprites.GroupBy(s => s.rect.height).OrderByDescending(g => g.Count()).First().Key; if (t.sheet.pixelsPerUnit == 100 && w != 100) { var s = t.sheet.Clone(); s.pixelsPerUnit = w; p.SaveSheet(rel, s); t = (Texture2D)Assets.Get(p.GuidOf(rel)); }
        var pl = new TilePalette(); foreach (var s in t.sprites) { int x = Mathf.RoundToInt(s.rect.x / w), y = Mathf.RoundToInt(s.rect.y / h); while (pl.At(x, y) != null) x++; pl.Set(x, y, t.TileOf(s)); } Directory.CreateDirectory(p.Full("Assets/Tiles")); var f = p.CreateFile("Assets/Tiles", t.name + " Palette", ".asset", new System.Text.Json.Nodes.JsonObject { ["type"] = "TilePalette", ["data"] = Json.Block(pl, SceneFile.AssetRef) }.ToJsonString()); Open(f); on = true; tool = TileTool.Brush; Paint(); }
    void AddTile() => Picker.Object(typeof(TileBase), null, o => { if (o is not TileBase t || pal == null) return; int y = pal.cells.Count > 0 ? pal.cells.Min(c => c.y) - 1 : 0, x = 0; pal.Set(x, y, t); Project.Current.SaveAsset(pal); view.Fresh(); view.Choose(x, y, x, y); Take(); }); internal void Remove(int x, int y) { pal.Set(x, y, null); Project.Current.SaveAsset(pal); view.InvalidateVisual(); }
    /// The chosen part of the palette becomes the brush.
    internal void Take() { stamp.Clear(); var (x0, y0, x1, y1) = view.Chosen; int cx = (x0 + x1) / 2, cy = (y0 + y1) / 2; foreach (var c in pal.cells) if (c.x >= x0 && c.x <= x1 && c.y >= y0 && c.y <= y1) stamp[(c.x - cx, c.y - cy)] = (c.tile, 0); if (tool is TileTool.Pick or TileTool.Erase) tool = TileTool.Brush; on = true; Paint(); }
    internal static int Rotated(int t) => t & 12 | (t + 1) & 3; internal static int Mirrored(int t) => (t ^ 4) & 12 | (4 - (t & 3)) & 3; void Turn(bool rotate) { var o = stamp.ToArray(); stamp.Clear(); foreach (var ((x, y), (t, k)) in o) if (rotate) stamp[(y, -x)] = (t, Rotated(k)); else stamp[(-x, y)] = (t, Mirrored(k)); view.InvalidateVisual(); main.View.Redraw(); }
    // on the scene
    Vector3Int? at, from; readonly HashSet<Vector3Int> done = new(); bool busy; bool Cell(Ray r, out Vector3Int c) { c = default; if (Map is not { } m) return false; var t = m.transform; if (!new Plane(t.forward, t.position).Raycast(r, out var d)) return false; c = m.WorldToCell(r.GetPoint(d)); return true; } void Put(Tilemap m, Vector3Int c) { if (tool == TileTool.Erase) { m.SetTile(c, null); return; } foreach (var ((x, y), (t, k)) in stamp) m.SetTile(new(c.x + x, c.y + y, 0), t, k); } (TileBase, int) Pattern(Vector3Int c, Vector3Int o) { if (stamp.Count == 0) return (null, 0); int x0 = stamp.Keys.Min(k => k.x), y0 = stamp.Keys.Min(k => k.y), w = stamp.Keys.Max(k => k.x) - x0 + 1, h = stamp.Keys.Max(k => k.y) - y0 + 1; return stamp.GetValueOrDefault((x0 + (int)Mathf.Repeat(c.x - o.x, w), y0 + (int)Mathf.Repeat(c.y - o.y, h))); }
    bool ISceneTool.Down(Ray r, float reach) { if (!Cell(r, out var c) || tool is not (TileTool.Pick or TileTool.Erase) && stamp.Count == 0) return false; at = from = c; done.Clear(); if (tool == TileTool.Pick) { main.View.Redraw(); return true; } EditorState.Begin(L.T("Paint tiles")); busy = true; if (tool is TileTool.Brush or TileTool.Erase) { Put(Map, c); done.Add(c); } main.View.Redraw(); return true; }
    void ISceneTool.Move(Ray r) { if (at is not { } o || !Cell(r, out var c) || c == o) return; if (tool is TileTool.Brush or TileTool.Erase) { int n = Math.Max(Math.Abs(c.x - o.x), Math.Abs(c.y - o.y)); for (int i = 1; i <= n; i++) { var q = new Vector3Int(Mathf.RoundToInt(Mathf.Lerp(o.x, c.x, (float)i / n)), Mathf.RoundToInt(Mathf.Lerp(o.y, c.y, (float)i / n)), 0); bool big = stamp.Count > 1 && tool == TileTool.Brush; if (big) { int w = stamp.Keys.Max(k => k.x) - stamp.Keys.Min(k => k.x) + 1, h = stamp.Keys.Max(k => k.y) - stamp.Keys.Min(k => k.y) + 1; if ((q.x - from.Value.x) % w != 0 || (q.y - from.Value.y) % h != 0) continue; } if (done.Add(q)) Put(Map, q); } } at = c; main.View.Redraw(); }
    void ISceneTool.Up(bool lost) { if (at is not { } b || from is not { } a) return; at = from = null; if (tool == TileTool.Pick) { if (!lost && Map is { } m) { int x0 = Math.Min(a.x, b.x), x1 = Math.Max(a.x, b.x), y0 = Math.Min(a.y, b.y), y1 = Math.Max(a.y, b.y); var got = new Dictionary<(int, int), (TileBase, int)>(); for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (m.GetTile(new(x, y, 0)) is { } t) got[(x - (x0 + x1) / 2, y - (y0 + y1) / 2)] = (t, m.GetTurn(new(x, y, 0))); if (got.Count > 0) { stamp.Clear(); foreach (var (k, v) in got) stamp[k] = v; tool = TileTool.Brush; } } Paint(); return; }
        if (!busy) return; busy = false; if (!lost && Map is { } mp) { if (tool == TileTool.Box) for (int y = Math.Min(a.y, b.y); y <= Math.Max(a.y, b.y); y++) for (int x = Math.Min(a.x, b.x); x <= Math.Max(a.x, b.x); x++) { var (t, k) = Pattern(new(x, y, 0), a); if (t != null) mp.SetTile(new(x, y, 0), t, k); } else if (tool == TileTool.Fill) mp.Flood(b, c => Pattern(c, b)); } EditorState.End(); main.View.Redraw(); }
    void ISceneTool.Draw() { if (Map is not { } m) return; Gizmos.matrix = m.transform.localToWorldMatrix; Gizmos.onTop = true; Gizmos.color = tool == TileTool.Erase ? new(1, .35f, .35f) : new(.2f, .9f, .75f); void Cell(Vector3Int c) { var q = m.G.Corners(c); for (int i = 0; i < q.Length; i++) Gizmos.DrawLine(q[i], q[(i + 1) % q.Length]); } if (at is { } b && from is { } a) { if (tool is TileTool.Box or TileTool.Pick) { var p = m.G.Corners(new(Math.Min(a.x, b.x), Math.Min(a.y, b.y), 0))[0]; if (m.G.cellLayout == Star3D.Grid.CellLayout.Rectangle) { var z = m.G.Corners(new(Math.Max(a.x, b.x), Math.Max(a.y, b.y), 0))[2]; Gizmos.DrawLine(p, new(z.x, p.y, 0)); Gizmos.DrawLine(new(z.x, p.y, 0), z); Gizmos.DrawLine(z, new(p.x, z.y, 0)); Gizmos.DrawLine(new(p.x, z.y, 0), p); } else { Cell(a); Cell(b); } } else foreach (var k in stamp.Keys.Append((x: 0, y: 0)).Distinct().Take(200)) Cell(new(b.x + k.x, b.y + k.y, 0)); } else { var cb = m.cellBounds; if (cb.size.x > 0 && m.G.cellLayout == Star3D.Grid.CellLayout.Rectangle) { Gizmos.color = new(1, 1, 1, .35f); var l = m.localBounds; Gizmos.DrawWireCube(l.center, new(l.size.x, l.size.y, 0)); } } Gizmos.matrix = Matrix4x4.identity; Gizmos.onTop = false; }
    /// For the tests.
    internal int Count => Map?.cells.Count ?? 0; internal void ChooseFor(int x0, int y0, int x1, int y1) { view.Choose(x0, y0, x1, y1); Take(); } internal void Use(TileTool t) { tool = t; on = true; Paint(); } internal void Stroke(int x0, int y0, int x1, int y1) { var m = Map; Ray At(int x, int y) => new(m.GetCellCenterWorld(new(x, y, 0)) - m.transform.forward * 10, m.transform.forward); var s = (ISceneTool)this; s.Down(At(x0, y0), 1); s.Move(At(x1, y1)); s.Up(false); }
}
/// The palette itself: drag over tiles to choose them, two fingers move it.
sealed class PaletteView : GraphView {
    const double Z = 48; readonly TilePanel p; readonly Dictionary<string, Bitmap> pics = new(); (int x, int y) a, b; bool chose, fitted; protected override double Most => 3; protected override double Least => .1; public PaletteView(TilePanel p) { this.p = p; RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None); SizeChanged += (_, _) => { if (!fitted) Fresh(); }; }
    internal (int, int, int, int) Chosen => (Math.Min(a.x, b.x), Math.Min(a.y, b.y), Math.Max(a.x, b.x), Math.Max(a.y, b.y)); internal void Choose(int x0, int y0, int x1, int y1) { a = (x0, y0); b = (x1, y1); chose = true; InvalidateVisual(); } internal void Fresh() { fitted = Bounds.Width > 20; pics.Clear(); var c = p.Palette?.cells; if (c == null || c.Count == 0) return; int x0 = c.Min(k => k.x), x1 = c.Max(k => k.x), y0 = c.Min(k => k.y), y1 = c.Max(k => k.y); Fit(new(x0 * Z, -(y1 + 1) * Z, (x1 - x0 + 1) * Z, (y1 - y0 + 1) * Z)); }
    record Spot; static (int, int) At(Point g) => ((int)Math.Floor(g.X / Z), (int)Math.Floor(-g.Y / Z)); protected override object Hit(Point g, double reach) => new Spot(); protected override void Tap(object o, Point g) { var (x, y) = At(g); Choose(x, y, x, y); p.Take(); } protected override bool CanDrag(object o) => true; protected override void DragStart(object o) { a = b = At(Held); d = default; } Vector d; protected override void DragBy(object o, Vector v) { d += v; b = At(Held + d); InvalidateVisual(); } protected override void DragEnd(object o) { chose = true; p.Take(); } protected override void Long(object o, Point g) { var (x, y) = At(g); if (p.Palette?.At(x, y) is not { } t) return; Ui.Menu(null, [new(L.T("Remove from the palette"), () => p.Remove(x, y), "trash-2", Danger: true)], t.name); }
    internal static void DrawSprite(DrawingContext c, Sprite s, Avalonia.Rect r, Dictionary<string, Bitmap> pics)
{
    string text = Project.Current.PathOf(s.texture.guid);
    if (text == null)
    {
        return;
    }
    if (!pics.TryGetValue(text, out var value))
    {
        try
        {
            value = Thumbs.Whole(text);
        }
        catch (Exception)
        {
        }
        pics[text] = value;
    }
    if (value != null)
    {
        double num = Math.Min(r.Width / (double)s.rect.width, r.Height / (double)s.rect.height);
        double num2 = (double)s.rect.width * num;
        double num3 = (double)s.rect.height * num;
        c.DrawImage(value, new Avalonia.Rect(s.rect.x, (float)s.texture.height - s.rect.yMax, s.rect.width, s.rect.height), new Avalonia.Rect(r.X + (r.Width - num2) / 2.0, r.Y + (r.Height - num3) / 2.0, num2, num3));
    }
}
    protected override void Draw(DrawingContext c, Rect vw) { if (p.Palette == null) return; double u = 1 / Zoom; foreach (var k in p.Palette.cells) { var r = new Rect(k.x * Z, -(k.y + 1) * Z, Z, Z); if (!r.Intersects(vw)) continue; if (k.tile?.Face is { } s) DrawSprite(c, s, r.Deflate(1), pics); else c.DrawRectangle(new Pen(C.Dim, u), r.Deflate(3)); if (k.tile is RuleTile or AnimatedTile) c.FillRectangle(C.Accent, new(r.Right - 9, r.Y + 2, 7, 7)); } if (!chose) return; var (x0, y0, x1, y1) = Chosen; c.DrawRectangle(new Pen(Brushes.Black, 4 * u), new Rect(x0 * Z, -(y1 + 1) * Z, (x1 - x0 + 1) * Z, (y1 - y0 + 1) * Z)); c.DrawRectangle(new Pen(C.Accent, 2.5 * u), new Rect(x0 * Z, -(y1 + 1) * Z, (x1 - x0 + 1) * Z, (y1 - y0 + 1) * Z)); }
}
/// Rules of a rule tile as small pictures of its neighbours: tap a square to ask for the same tile, for another one, or for either.
sealed class RuleInspector : StackPanel {
    readonly RuleTile t; readonly Action save; readonly InspectorPanel I; readonly Dictionary<string, Bitmap> pics = new(); public RuleInspector(InspectorPanel i, RuleTile t, Action save) { I = i; this.t = t; this.save = save; Fill(); }
    void Fill() { Children.Clear(); Children.Add(I.Rows(t, save, n => n is "defaultSprite" or "defaultColliderType" or "defaultGameObject")); for (int i = 0; i < t.tilingRules.Count; i++) Children.Add(Rule(i)); var w = new WrapPanel { Margin = new(10, 8), ItemSpacing = 8, LineSpacing = 6 }; w.Children.Add(new Btn("plus", L.T("Add a rule"), () => { t.tilingRules.Add(new() { sprites = [null] }); save(); Fill(); }, true)); Children.Add(w); var n = Ui.Text(L.T("Rules are tried from the top. The first one that fits is used."), 13, C.Dim); n.Margin = new(12, 2, 12, 12); Children.Add(n); }
    Control Rule(int i) { var r = t.tilingRules[i]; if (r.neighbors.Length != 8) Array.Resize(ref r.neighbors, 8); var box = new StackPanel { Margin = new(0, 2) }; var head = new Grid { ColumnDefinitions = new("*,Auto,Auto,Auto"), Background = C.Raised, MinHeight = S.Hit }; var h = Ui.Text(L.F("Rule {0}", i + 1), 14.5, w: FontWeight.SemiBold); h.Margin = new(12, 4); head.Children.Add(h); void B(int c, string ic, string n, bool off, Action a) { var b = new Btn(ic, null, () => { a(); save(); Fill(); }, tip: L.T(n)) { Off = off }; Grid.SetColumn(b, c); head.Children.Add(b); } var l = t.tilingRules; B(1, "chevron-up", "Move up", i == 0, () => (l[i - 1], l[i]) = (l[i], l[i - 1])); B(2, "chevron-down", "Move down", i == l.Count - 1, () => (l[i + 1], l[i]) = (l[i], l[i + 1])); B(3, "trash-2", "Delete", false, () => l.RemoveAt(i)); box.Children.Add(head);
        var g = new Grid { ColumnDefinitions = new("Auto,Auto,Auto"), RowDefinitions = new("Auto,Auto,Auto"), HorizontalAlignment = HorizontalAlignment.Center, Margin = new(0, 6), FlowDirection = FlowDirection.LeftToRight }; int k = 0; for (int c = 0; c < 9; c++) { Control x; if (c == 4) x = new Border { Width = S.Hit, Height = S.Hit, Margin = new(2), Child = new Face(r.sprites.FirstOrDefault() ?? t.defaultSprite, pics) }; else { int q = k++; Btn b = null; void Look() { b.Child = r.neighbors[q] switch { RuleTile.Neighbor.This => new Icon("check", 22, C.Y), RuleTile.Neighbor.NotThis => new Icon("x", 22, C.X), _ => new Border() }; } b = new Btn(null, null, () => { r.neighbors[q] = (RuleTile.Neighbor)(((int)r.neighbors[q] + 1) % 3); Look(); save(); }, back: C.Field, tip: L.F("Neighbour {0}", q + 1)) { Width = S.Hit, Height = S.Hit, Margin = new(2) }; Look(); x = b; } Grid.SetRow(x, c / 3); Grid.SetColumn(x, c % 3); g.Children.Add(x); } box.Children.Add(g);
        box.Children.Add(I.Rows(r, () => { save(); Dispatcher.UIThread.Post(Fill); }, n => n is "sprites" or "output" or "ruleTransform" or "colliderType" or "gameObject" || n == "animationSpeed" && r.output == RuleTile.Output.Animation)); return box; }
    sealed class Face(Sprite s, Dictionary<string, Bitmap> pics) : Control { public override void Render(DrawingContext c) { c.FillRectangle(C.Field, new(Bounds.Size)); if (s != null) PaletteView.DrawSprite(c, s, new(Bounds.Size), pics); } }
}
/// Moves, adds and removes the corners of a polygon or edge collider on the scene.
sealed class PointsTool : ISceneTool {
    readonly long id; readonly Main main; int path = -1, point = -1;     private Component C2 => EditorState.All().FirstOrDefault((GameObject g) => g.fileId == id)?.GetComponent(kind); 
      
    bool ISceneTool.Down(Ray r, float reach)
{
    Component c = C2;
    if (c == null || !On(r, c, out var l))
    {
        return false;
    }
    reach /= Grow(c);
    hand = 0;
    SplineControlPoint sp = Sp;
    if (sp != null && sp.mode != ShapeTangentMode.Linear)
    {
        if ((sp.position + sp.leftTangent - l).magnitude < reach)
        {
            hand = 1;
        }
        else if ((sp.position + sp.rightTangent - l).magnitude < reach)
        {
            hand = 2;
        }
        if (hand > 0)
        {
            EditorState.Begin(L.T("Edit points"));
            return true;
        }
    }
    bool flag = Open(c);
    List<Vector2[]> list = Get(c);
    float num = reach;
    path = (point = -1);
    for (int i = 0; i < list.Count; i++)
    {
        for (int j = 0; j < list[i].Length; j++)
        {
            float magnitude = (list[i][j] - l).magnitude;
            if (magnitude < num)
            {
                num = magnitude;
                path = i;
                point = j;
            }
        }
    }
    if (point < 0)
    {
        num = reach;
        int num2 = -1;
        for (int k = 0; k < list.Count; k++)
        {
            for (int m = 0; m < list[k].Length - (flag ? 1 : 0); m++)
            {
                Vector2 vector = list[k][m];
                Vector2 vector2 = list[k][(m + 1) % list[k].Length] - vector;
                float num3 = Mathf.Clamp01(Vector2.Dot(l - vector, vector2) / Mathf.Max(vector2.sqrMagnitude, 1E-09f));
                float magnitude2 = (vector + vector2 * num3 - l).magnitude;
                if (magnitude2 < num)
                {
                    num = magnitude2;
                    path = k;
                    num2 = m;
                }
            }
        }
        if (num2 < 0)
        {
            return false;
        }
        EditorState.Begin(L.T("Edit points"));
        List<Vector2> list2 = list[path].ToList();
        list2.Insert(num2 + 1, l);
        Set(C2, path, list2.ToArray());
        point = num2 + 1;
    }
    else
    {
        EditorState.Begin(L.T("Edit points"));
    }
    main.View.Redraw();
    return true;
}
    void ISceneTool.Move(Ray r)
{
    Component c = C2;
    if (c == null || point < 0 || !On(r, c, out var l))
    {
        return;
    }
    if (main.View.Snap)
    {
        l = new Vector2(MathF.Round(l.x * 4f) / 4f, MathF.Round(l.y * 4f) / 4f);
    }
    if (hand > 0)
    {
        SplineControlPoint sp = Sp;
        if (sp != null)
        {
            Vector2 vector = l - sp.position;
            if (hand == 1)
            {
                sp.leftTangent = vector;
                if (sp.mode == ShapeTangentMode.Continuous)
                {
                    sp.rightTangent = -vector.normalized * sp.rightTangent.magnitude;
                }
            }
            else
            {
                sp.rightTangent = vector;
                if (sp.mode == ShapeTangentMode.Continuous)
                {
                    sp.leftTangent = -vector.normalized * sp.leftTangent.magnitude;
                }
            }
            ((SpriteShapeController)c).RefreshSpriteShape();
            goto IL_0148;
        }
    }
    Vector2[] array = (Vector2[])Get(c)[path].Clone();
    array[point] = l;
    Set(c, path, array);
    goto IL_0148;
    IL_0148:
    main.View.Redraw();
} void ISceneTool.Up(bool lost) { EditorState.End(); main.Insp.Refresh(); }
    public void Delete()
{
    Component c = C2;
    if (c == null || point < 0)
    {
        return;
    }
    Vector2[] p = Get(c)[path];
    if (point >= p.Length || p.Length <= (Open(c) ? 2 : 3))
    {
        return;
    }
    EditorState.Do(L.T("Delete"), () =>
    {
        Set(C2, path, p.Where((Vector2 _, int i) => i != point).ToArray());
    });
    point = -1;
    main.View.Redraw();
}
    void ISceneTool.Draw()
{
    Component c = C2;
    if (c == null)
    {
        main.View.Tool2 = null;
        return;
    }
    List<Vector2[]> list = Get(c);
    Gizmos.onTop = true;
    Transform t = c.transform;
    bool flag = !(c is Collider2D);
    for (int i = 0; i < list.Count; i++)
    {
        for (int j = 0; j < list[i].Length; j++)
        {
            Vector3 vector = World(c, list[i][j]);
            if (flag && (j + 1 < list[i].Length || !Open(c)))
            {
                Gizmos.color = new Color(1f, 0.85f, 0.25f, 0.7f);
                Gizmos.DrawLine(vector, World(c, list[i][(j + 1) % list[i].Length]));
            }
            Gizmos.color = ((i == path && j == point) ? new Color(1f, 0.85f, 0.25f) : Color.white);
            Box(vector, 7f);
        }
    }
    SplineControlPoint sp = Sp;
    if (sp != null && sp.mode != ShapeTangentMode.Linear)
    {
        Gizmos.color = new Color(0.4f, 0.8f, 1f);
        Vector3 a = World(c, sp.position);
        Vector2[] array = new Vector2[2] { sp.leftTangent, sp.rightTangent };
        foreach (Vector2 vector2 in array)
        {
            Vector3 vector3 = World(c, sp.position + vector2);
            Gizmos.DrawLine(a, vector3);
            Box(vector3, 5f);
        }
    }
    Gizmos.onTop = false;
    void Box(Vector3 o, float n)
    {
        float num = main.View.Unit(o) * n;
        Vector3 vector4 = t.right * num;
        Vector3 vector5 = t.up * num;
        Gizmos.DrawLine(o - vector4 - vector5, o + vector4 - vector5);
        Gizmos.DrawLine(o + vector4 - vector5, o + vector4 + vector5);
        Gizmos.DrawLine(o + vector4 + vector5, o - vector4 + vector5);
        Gizmos.DrawLine(o - vector4 + vector5, o - vector4 - vector5);
    }
}

    private readonly Type kind;

    private int hand;

    private SplineControlPoint Sp
    {
        get
        {
            if (!(C2 is SpriteShapeController spriteShapeController) || point < 0 || point >= spriteShapeController.spline.points.Count)
            {
                return null;
            }
            return spriteShapeController.spline.points[point];
        }
    }

    public PointsTool(Main m, Component c)
    {
        main = m;
        id = c.gameObject.fileId;
        kind = c.GetType();
    }

    public bool For(Component c)
    {
        return (object)C2 == c;
    }

    public static bool Fits(Component c)
    {
        if ((!(c is PolygonCollider2D) && !(c is EdgeCollider2D) && !(c is ShadowCaster2D) && !(c is SpriteShapeController)) || 1 == 0)
        {
            if (c is Light2D light2D)
            {
                return light2D.lightType == Light2D.LightType.Freeform;
            }
            return false;
        }
        return true;
    }

    private static bool Open(Component c)
    {
        if (!(c is EdgeCollider2D))
        {
            if (c is SpriteShapeController { spline: { } spline })
            {
                return spline.isOpenEnded;
            }
            return false;
        }
        return true;
    }

    private static Vector2 Off(Component c)
    {
        if (!(c is Collider2D collider2D))
        {
            return default;
        }
        return collider2D.offset;
    }

    private static float Grow(Component c)
    {
        Vector3 lossyScale = c.transform.lossyScale;
        return Mathf.Max(MathF.Abs(lossyScale.x), MathF.Abs(lossyScale.y), 1E-05f);
    }

    private static Vector3 World(Component c, Vector2 p)
    {
        p += Off(c);
        return c.transform.TransformPoint(new Vector3(p.x, p.y, 0f));
    }

    private static List<Vector2[]> Get(Component c)
    {
        int num;
        if (!(c is EdgeCollider2D edgeCollider2D))
        {
            if (!(c is PolygonCollider2D { paths: var paths }))
            {
                if (!(c is Light2D light2D))
                {
                    if (!(c is ShadowCaster2D shadowCaster2D))
                    {
                        if (c is SpriteShapeController spriteShapeController)
                        {
                            num = 1;
                            List<Vector2[]> list = new List<Vector2[]>(num);
                            CollectionsMarshal.SetCount(list, num);
                            CollectionsMarshal.AsSpan(list)[0] = spriteShapeController.spline.points.Select((SplineControlPoint q) => q.position).ToArray();
                            return list;
                        }
                        return new List<Vector2[]>();
                    }
                    num = 1;
                    List<Vector2[]> list2 = new List<Vector2[]>(num);
                    CollectionsMarshal.SetCount(list2, num);
                    CollectionsMarshal.AsSpan(list2)[0] = shadowCaster2D.shapePath;
                    return list2;
                }
                num = 1;
                List<Vector2[]> list3 = new List<Vector2[]>(num);
                CollectionsMarshal.SetCount(list3, num);
                CollectionsMarshal.AsSpan(list3)[0] = light2D.shapePath;
                return list3;
            }
            return paths;
        }
        num = 1;
        List<Vector2[]> list4 = new List<Vector2[]>(num);
        CollectionsMarshal.SetCount(list4, num);
        CollectionsMarshal.AsSpan(list4)[0] = edgeCollider2D.points;
        return list4;
    }

    private static void Set(Component c, int i, Vector2[] p)
    {
        if (!(c is EdgeCollider2D edgeCollider2D))
        {
            if (!(c is PolygonCollider2D polygonCollider2D))
            {
                if (!(c is Light2D light2D))
                {
                    if (!(c is ShadowCaster2D shadowCaster2D))
                    {
                        if (!(c is SpriteShapeController spriteShapeController))
                        {
                            return;
                        }
                        List<SplineControlPoint> points = spriteShapeController.spline.points;
                        if (p.Length == points.Count + 1)
                        {
                            int j;
                            for (j = 0; j < points.Count && points[j].position == p[j]; j++)
                            {
                            }
                            points.Insert(j, new SplineControlPoint
                            {
                                position = p[j],
                                mode = ShapeTangentMode.Linear
                            });
                        }
                        else if (p.Length == points.Count - 1)
                        {
                            int k;
                            for (k = 0; k < p.Length && points[k].position == p[k]; k++)
                            {
                            }
                            points.RemoveAt(k);
                        }
                        else
                        {
                            for (int l = 0; l < p.Length; l++)
                            {
                                points[l].position = p[l];
                            }
                        }
                        spriteShapeController.RefreshSpriteShape();
                    }
                    else
                    {
                        shadowCaster2D.shapePath = p;
                    }
                }
                else
                {
                    light2D.shapePath = p;
                }
            }
            else
            {
                polygonCollider2D.SetPath(i, p);
            }
        }
        else
        {
            edgeCollider2D.points = p;
        }
    }

    public static void Seed(Component c)
    {
        if (c is ShadowCaster2D { shapePath: { } shapePath } shadowCaster2D && shapePath.Length == 0)
        {
            shadowCaster2D.shapePath = shadowCaster2D.Outlines().FirstOrDefault() ?? new Vector2[4]
            {
                new Vector2(-0.5f, -0.5f),
                new Vector2(0.5f, -0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-0.5f, 0.5f)
            };
        }
    }

    private bool On(Ray r, Component c, out Vector2 l)
    {
        l = default;
        Transform transform = c.transform;
        if (!new Plane(transform.forward, transform.position).Raycast(r, out var t))
        {
            return false;
        }
        Vector3 vector = transform.InverseTransformPoint(r.GetPoint(t));
        l = new Vector2(vector.x, vector.y) - Off(c);
        return true;
    }

    public void Bend(ShapeTangentMode m)
    {
        if (Sp == null)
        {
            Ui.Toast(L.T("Tap a point first"));
            return;
        }
        EditorState.Do(L.T("Edit points"), () =>
        {
            SpriteShapeController spriteShapeController = (SpriteShapeController)C2;
            List<SplineControlPoint> points = spriteShapeController.spline.points;
            SplineControlPoint splineControlPoint = points[point];
            if (splineControlPoint.mode == ShapeTangentMode.Linear && m != ShapeTangentMode.Linear)
            {
                Vector2 position = points[(point + points.Count - 1) % points.Count].position;
                Vector2 vector = (points[(point + 1) % points.Count].position - position) / 5f;
                splineControlPoint.leftTangent = -vector;
                splineControlPoint.rightTangent = vector;
            }
            splineControlPoint.mode = m;
            spriteShapeController.RefreshSpriteShape();
        });
        main.View.Redraw();
    }
}
