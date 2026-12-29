using Avalonia; using Avalonia.Controls; using Avalonia.Input; using Avalonia.Layout; using Avalonia.Media; using Avalonia.Media.Imaging; using Avalonia.Threading; using Star3D; using Star3D.Tilemaps; using System; using System.Collections.Generic; using System.Linq; using System.Runtime.InteropServices; using Star3D.Rendering.Universal; using Star3D.U2D; using UnityEditor.Tilemaps;
namespace Star3D.Editor;
using Grid = Avalonia.Controls.Grid; using Rect = Avalonia.Rect;
/// Something that takes the finger over the scene instead of selecting, such as a tile brush or the points of a collider.
interface ISceneTool { bool Down(Ray r, float reach); void Move(Ray r); void Up(bool lost); void Draw(); }
/// A tool that uses the move, turn and size handles for what it has chosen inside one object.
interface IShaper : ISceneTool { bool Boxing { get; } bool Pose(out Vector3 p, out Quaternion q); void Begin(); void Apply(Vector3 move, Quaternion turn, Vector3 size); void Finish(); void Box(Rect r, bool add); bool Tap(Avalonia.Point p, bool touch, bool add); }
enum TileTool { Brush, Box, Fill, Pick, Erase, Select, Move }
/// The Tile Palette: choose tiles here and paint them on the scene.
sealed class TilePanel : UserControl, ISceneTool {
    readonly Main main; TilePalette pal; string palFile; readonly PaletteView view; readonly Btn palB, mapB, brushB, editB, undoB, redoB; readonly Dictionary<TileTool, Btn> tools = new(); readonly Bar bar; readonly Grid grid = new() { RowDefinitions = new("Auto,Auto,Auto,*") }; readonly WrapPanel extra = new() { Margin = new(6, 0, 6, 2), ItemSpacing = 4, LineSpacing = 4 }; readonly ContentControl body = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch }; TileTool tool = TileTool.Brush; bool on, focus; long mapId; int z; internal TilePalette Palette => pal; internal TileTool Tool => tool;
    /// The brush in the hand. The plain one is always there; scripts may add their own.
    readonly GridBrush plain = ScriptableObject.CreateInstance<GridBrush>(); GridBrushBase brush; internal GridBrushBase Brush => brush; internal bool Editing { get; private set; } readonly List<string> undo = new(), redo = new(); BoundsInt? sel; internal BoundsInt? Selection => sel;
    public TilePanel(Main m) { main = m; brush = plain; GridPaintingState.brush = () => brush; GridPaintingState.hold = b => { brush = b ?? plain; Paint(); }; GridPaintingState.target = () => Map?.gameObject; GridPaintingState.aim = g => { if (g?.GetComponent<Tilemap>() is { } t) { mapId = t.gameObject.fileId; Paint(); } };
        view = new(this); palB = new Btn("chevron-down", L.T("Palette"), PickPalette, back: C.Raised, tip: L.T("Palette")); mapB = new Btn("chevron-down", L.T("Tilemap"), PickMap, back: C.Raised, tip: L.T("Tilemap")); brushB = new Btn("chevron-down", L.T("Brush"), PickBrush, back: C.Raised, tip: L.T("Brush")); void T(TileTool t, string icon, string n) => tools[t] = new Btn(icon, null, () => { tool = t; on = true; Paint(); }, tip: L.T(n)); T(TileTool.Select, "square-dashed", "Select an area"); T(TileTool.Move, "move", "Move the selected area"); T(TileTool.Brush, "paintbrush", "Paint"); T(TileTool.Box, "square", "Fill a box"); T(TileTool.Fill, "paint-bucket", "Fill an area"); T(TileTool.Pick, "pipette", "Pick from the scene"); T(TileTool.Erase, "eraser", "Erase");
        editB = new Btn("pencil", null, () => { Editing = !Editing; undo.Clear(); redo.Clear(); on = !Editing && on; Paint(); }, tip: L.T("Edit the palette")); undoB = new Btn("undo-2", null, () => Back(undo, redo), tip: L.T("Undo in the palette")); redoB = new Btn("redo-2", null, () => Back(redo, undo), tip: L.T("Redo in the palette")); bar = new Bar().Pin(tools[TileTool.Brush], tools[TileTool.Erase]).With(tools[TileTool.Select], tools[TileTool.Move], tools[TileTool.Box], tools[TileTool.Fill], tools[TileTool.Pick], new Btn("rotate-cw", null, () => Turn(0), tip: L.T("Rotate the brush")), new Btn("rotate-ccw", null, () => Turn(1), tip: L.T("Rotate the brush the other way")), new Btn("flip-horizontal-2", null, () => Turn(2), tip: L.T("Mirror the brush")), new Btn("flip-vertical-2", null, () => Turn(3), tip: L.T("Turn the brush upside down")), new Btn("sliders-horizontal", null, Options, tip: L.T("Brush settings")), editB, new Btn("mouse-pointer-2", null, () => { on = false; Paint(); }, tip: L.T("Stop painting"))); bar.Margin = new(4, 2);
        var row = new Grid { ColumnDefinitions = new("*,*,*"), Margin = new(4, 0, 4, 2) }; foreach (var b in new[] { mapB, palB, brushB }) { b.Margin = new(2, 0); Grid.SetColumn(b, row.Children.Count); b.Label.TextWrapping = TextWrapping.NoWrap; b.Label.TextTrimming = TextTrimming.CharacterEllipsis; row.Children.Add(b); } bool tight = false; row.SizeChanged += (_, e) => { bool now = e.NewSize.Width < 540; if (now == tight) return; tight = now; row.ColumnDefinitions = new(now ? "*,*" : "*,*,*"); row.RowDefinitions = new(now ? "Auto,Auto" : "Auto"); Grid.SetColumnSpan(mapB, now ? 2 : 1); Grid.SetRow(palB, now ? 1 : 0); Grid.SetRow(brushB, now ? 1 : 0); Grid.SetColumn(palB, now ? 0 : 1); Grid.SetColumn(brushB, now ? 1 : 2); mapB.Margin = new(2, 0, 2, now ? 3 : 0); }; grid.Children.Add(bar); Grid.SetRow(row, 1); grid.Children.Add(row); Grid.SetRow(extra, 2); grid.Children.Add(extra); Grid.SetRow(body, 3); grid.Children.Add(body); Content = grid; EditorState.SceneReplaced += () => { sel = null; GridSelection.Clear(); Paint(); }; EditorState.SelectionChanged += Follow; Paint(); }
    void Follow() { if (EditorState.Active?.GetComponent<Tilemap>() is { } t) mapId = t.gameObject.fileId; Paint(); }
    IEnumerable<Tilemap> Maps() => EditorState.All().Select(g => g.GetComponent<Tilemap>()).Where(t => t != null); internal Tilemap Map => Maps().FirstOrDefault(t => t.gameObject.fileId == mapId) ?? Maps().FirstOrDefault();
    public void Showing(bool yes) { if (!yes) { on = false; Editing = false; } else if (pal == null) { var f = Project.Current.AllFiles.FirstOrDefault(IsPalette); if (f != null) Open(f); } Paint(); } static bool IsPalette(string f) => f.EndsWith(".asset") && Contents.Of(Project.Current).KindOf(f) == typeof(TilePalette);
    string shown = ""; internal void Paint() { foreach (var (t, b) in tools) { b.Selected = (on || Editing) && t == tool; b.Off = EditorState.Playing; } editB.Selected = Editing; editB.Off = pal == null; palB.Label.Text = pal?.name ?? L.T("Palette"); mapB.Label.Text = Map?.name ?? L.T("Tilemap"); brushB.Label.Text = NameOf(brush); Control want = Maps().Any() || Editing ? pal == null ? NoPalette() : view : NoMap(); if (want != view || body.Content != view) body.Content = want; bool live = on && !EditorState.Playing && Map != null && IsEffectivelyVisible; if (live) main.View.Tool2 = this; else if (main.View.Tool2 == this) main.View.Tool2 = null; TilemapRenderer.focus = focus && live ? Map : null; undoB.Off = undo.Count == 0; redoB.Off = redo.Count == 0; Extra(); bar.InvalidateMeasure(); bar.InvalidateArrange(); view.InvalidateVisual(); main.View.Redraw(); }
    /// What can be done with the selected area, or while the palette is edited.
    void Extra() { string k = Editing ? "edit" : on && tool is TileTool.Select or TileTool.Move && sel is { } s0 ? $"sel {s0}" : ""; if (k == shown) return; shown = k; extra.Children.Clear(); if (Editing) { extra.Children.Add(undoB); extra.Children.Add(redoB); extra.Children.Add(new Btn("plus", L.T("Add a tile"), AddTile, back: C.Raised)); extra.Children.Add(new Btn("images", L.T("Add a picture"), AddPicture, back: C.Raised)); extra.Children.Add(new Btn("check", L.T("Done"), () => { Editing = false; Paint(); }, true)); return; } if (k == "" || sel is not { } s) return; var t = Ui.Text($"{s.size.x} × {s.size.y}", 14, C.Dim); t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new(6, 0); extra.Children.Add(t); void B(string ic, string n, Action a, bool danger = false) => extra.Children.Add(new Btn(ic, L.T(n), a, back: C.Raised, danger: danger)); B("sliders-horizontal", "Tile properties", Properties); B("copy", "Take as the brush", () => { PickUp(s); tool = TileTool.Brush; Paint(); }); B("trash-2", "Empty the cells", () => { Do("Erase", m => brush.BoxErase(m.G, m.gameObject, s)); }, true); Btn more = null; more = new Btn("grid-2x2", L.T("Rows and columns"), () => Ui.Menu(more, [new(L.T("Insert columns here"), () => Do("Insert columns here", m => m.InsertCells(s.min, s.size.x, 0, 0)), "plus"), new(L.T("Insert rows here"), () => Do("Insert rows here", m => m.InsertCells(s.min, 0, s.size.y, 0)), "plus"), null, new(L.T("Delete these columns"), () => Do("Delete these columns", m => m.DeleteCells(s.min, s.size.x, 0, 0)), "minus", Danger: true), new(L.T("Delete these rows"), () => Do("Delete these rows", m => m.DeleteCells(s.min, 0, s.size.y, 0)), "minus", Danger: true)], L.T("Rows and columns")), back: C.Raised); extra.Children.Add(more); }
    void Do(string name, Action<Tilemap> a) { if (Map is not { } m) return; EditorState.Do(L.T(name), () => a(m)); main.View.Redraw(); }
    // --- brushes
    static string NameOf(GridBrushBase b) { var t = b.GetType(); var a = (CustomGridBrushAttribute)Attribute.GetCustomAttribute(t, typeof(CustomGridBrushAttribute), false); if (!string.IsNullOrEmpty(b.name) && b.assetPath != null) return b.name; return L.T(!string.IsNullOrEmpty(a?.defaultName) ? a.defaultName : Nice(t.Name)); } static string Nice(string n) => System.Text.RegularExpressions.Regex.Replace(n, "(?<=[a-z0-9])(?=[A-Z])", " ");
    readonly Dictionary<Type, GridBrushBase> made = new(); void PickBrush() { var l = new List<MenuItem2>(); foreach (var t in Types.Every.Where(t => typeof(GridBrushBase).IsAssignableFrom(t) && !t.IsAbstract && ((CustomGridBrushAttribute)Attribute.GetCustomAttribute(t, typeof(CustomGridBrushAttribute), false))?.hideDefaultInstance != true).OrderBy(t => t != typeof(GridBrush)).ThenBy(t => t.Assembly != typeof(GridBrush).Assembly).ThenBy(t => t.Name)) { GridBrushBase b = t == typeof(GridBrush) ? plain : made.TryGetValue(t, out var h) ? h : null; b ??= made[t] = (GridBrushBase)ScriptableObject.CreateInstance(t); l.Add(new(NameOf(b), () => Hold(b), "paintbrush", brush == b)); } foreach (var f in Project.Current.AllFiles.Where(f => f.EndsWith(".asset") && typeof(GridBrushBase).IsAssignableFrom(Contents.Of(Project.Current).KindOf(f) ?? typeof(int)))) if (Assets.Get(Project.Current.GuidOf(f)) is GridBrushBase b && ((CustomGridBrushAttribute)Attribute.GetCustomAttribute(b.GetType(), typeof(CustomGridBrushAttribute), false))?.hideAssetInstances != true) l.Add(new(b.name, () => Hold(b), "file", brush == b)); Ui.Menu(brushB, l.ToArray(), L.T("Brush")); }
    void Hold(GridBrushBase b) { if (b is GridBrush g && brush is GridBrush o && b != brush && g.cells.All(c => c.tile == null)) { g.Init(o.size, o.pivot); for (int i = 0; i < o.cells.Length; i++) g.cells[i] = o.cells[i].Copy(); } brush = b; on = true; if (tool is TileTool.Select or TileTool.Move or TileTool.Pick) tool = TileTool.Brush; Paint(); if (b != plain && Field.Of(b.GetType()).Any(f => !f.Hidden)) Options(); }
    internal void HoldNamed(string type) { var t = Types.Find(type); Hold(made.TryGetValue(t, out var h) ? h : made[t] = (GridBrushBase)ScriptableObject.CreateInstance(t)); }
    void Options() { var p = new StackPanel { Margin = new(0, 0, 0, 12) }; var I = main.Insp; if (Field.Of(brush.GetType()).Any(f => !f.Hidden)) { var h = Ui.Text(NameOf(brush), 15, w: FontWeight.SemiBold); h.Margin = new(12, 8, 12, 2); p.Children.Add(h); p.Children.Add(I.Rows(brush, () => { if (brush.assetPath != null) Project.Current.SaveAsset(brush); main.View.Redraw(); })); } p.Children.Add(I.Value(L.T("Layer height (Z)"), typeof(int), () => z, v => { z = (int)v; main.View.Redraw(); })); p.Children.Add(I.Value(L.T("Fade the other tilemaps"), typeof(bool), () => focus, v => { focus = (bool)v; Paint(); })); if (Map != null) { var g = Map.G; if (Map.layoutGrid != null) { p.Children.Add(I.Value(L.T("Cell size"), typeof(Vector3), () => g.cellSize, v => EditorState.Do(L.T("Cell size"), () => g.cellSize = (Vector3)v))); p.Children.Add(I.Value(L.T("Cell layout"), typeof(Star3D.Grid.CellLayout), () => g.cellLayout, v => EditorState.Do(L.T("Cell layout"), () => g.cellLayout = (Star3D.Grid.CellLayout)v))); } } Ui.Sheet(L.T("Brush settings"), p); }
    // --- maps and palettes
    Control NoMap() => Ui.Empty("grid-3x3", L.T("The scene has no tilemap yet"), new Btn("plus", L.T("Add a tilemap"), () => { AddMap(main); Paint(); }, true)); Control NoPalette() => Ui.Empty("image", L.T("Choose a picture of tiles to paint with"), new Btn("plus", L.T("New palette"), NewPalette, true));
    public static void AddMap(Main m) => AddMap(m, Star3D.Grid.CellLayout.Rectangle); public static void AddMap(Main m, Star3D.Grid.CellLayout l, bool pointy = true) => EditorState.Do(L.T("Tilemap"), () => { var g = new GameObject(Ops.Unique("Grid", null)); var gr = g.AddComponent<Star3D.Grid>(); gr.cellLayout = l; if (l is Star3D.Grid.CellLayout.Isometric or Star3D.Grid.CellLayout.IsometricZAsY) gr.cellSize = new(1, .5f, 1); else if (l == Star3D.Grid.CellLayout.Hexagon) { gr.cellSize = new(.8659766f, 1, 1); if (!pointy) gr.cellSwizzle = Star3D.Grid.CellSwizzle.YXZ; } var t = new GameObject("Tilemap"); t.transform.SetParent(g.transform, false); t.AddComponent<Tilemap>(); var r = t.AddComponent<TilemapRenderer>(); if (l is Star3D.Grid.CellLayout.Isometric or Star3D.Grid.CellLayout.IsometricZAsY) r.sortOrder = TilemapRenderer.SortOrder.TopRight; EditorState.Select(t); m.View.Flat = true; });
    void PickMap() { var l = Maps().Select(t => new MenuItem2(t.name, () => { mapId = t.gameObject.fileId; EditorState.Select(t.gameObject); Paint(); }, "grid-3x3", t == Map)).ToList(); if (l.Count > 0) l.Add(null); l.Add(new(L.T("Add a layer"), () => { if (Map is not { } o) AddMap(main); else EditorState.Do(L.T("Tilemap"), () => { var t = new GameObject(Ops.Unique("Tilemap", o.transform.parent)); t.transform.SetParent(o.transform.parent, false); t.AddComponent<Tilemap>(); var tr = t.AddComponent<TilemapRenderer>(); tr.sortingOrder = Maps().Max(x => x.GetComponent<TilemapRenderer>()?.sortingOrder ?? 0) + 1; if (o.GetComponent<TilemapRenderer>() is { } or) tr.sortOrder = or.sortOrder; EditorState.Select(t); }); Paint(); }, "plus")); l.Add(new(L.T("New grid of squares"), () => AddMap(main), "grid-3x3")); l.Add(new(L.T("New grid of hexagons, point up"), () => AddMap(main, Star3D.Grid.CellLayout.Hexagon), "grid-3x3")); l.Add(new(L.T("New grid of hexagons, flat side up"), () => AddMap(main, Star3D.Grid.CellLayout.Hexagon, false), "grid-3x3")); l.Add(new(L.T("New isometric grid"), () => AddMap(main, Star3D.Grid.CellLayout.Isometric), "grid-3x3")); l.Add(new(L.T("New isometric grid with height"), () => AddMap(main, Star3D.Grid.CellLayout.IsometricZAsY), "grid-3x3")); Ui.Menu(mapB, l.ToArray(), L.T("Tilemap")); }
    void PickPalette() { var l = Project.Current.AllFiles.Where(IsPalette).Select(f => new MenuItem2(Path.GetFileNameWithoutExtension(f), () => Open(f), "image", f == palFile)).ToList(); if (l.Count > 0) l.Add(null); l.Add(new(L.T("New palette from a picture"), NewPalette, "plus")); foreach (var (n, k) in new[] { ("New empty palette", Star3D.Grid.CellLayout.Rectangle), ("New empty palette of hexagons", Star3D.Grid.CellLayout.Hexagon), ("New empty isometric palette", Star3D.Grid.CellLayout.Isometric) }) l.Add(new(L.T(n), () => { var p = new TilePalette { cellLayout = k, cellSize = k == Star3D.Grid.CellLayout.Isometric ? new(1, .5f) : Vector2.one }; Save(p, "New Palette"); Editing = true; Paint(); }, "plus")); if (pal != null) { l.Add(null); l.Add(new(L.T("Edit the palette"), () => { Editing = true; undo.Clear(); redo.Clear(); on = false; Paint(); }, "pencil")); l.Add(new(L.T("Add a tile"), AddTile, "square-plus")); l.Add(new(L.T("Add a picture"), AddPicture, "images")); } Ui.Menu(palB, l.ToArray(), L.T("Palette")); }
    internal void Open(string f) { palFile = f; pal = Assets.Get(Project.Current.GuidOf(f)) as TilePalette; undo.Clear(); redo.Clear(); view.Fresh(); if (pal?.cells.FirstOrDefault() is { } c) { view.Choose(c.x, c.y, c.x, c.y); bool was = on; Take(); on = was || on; } Paint(); }
    void NewPalette() => Picker.Object(typeof(Texture2D), null, o => { if (o is Texture2D t) FromPicture(t); }); void AddPicture() => Picker.Object(typeof(Texture2D), null, o => { if (o is Texture2D t) FromPicture(t, pal); });
    internal void FromPicture(Texture2D t, TilePalette into = null) { var p = Project.Current; var rel = p.PathOf(t.guid); if (rel == null) return; if (t.sheet == null || t.sheet.mode == SheetMode.Single) { Ui.Menu(null, [new(L.T("Cut it in the Sprite Editor"), () => main.OpenSprites(rel), "scissors"), new(L.T("Use it as one tile"), () => { if (t.sheet == null) p.SaveSheet(rel, new()); Make((Texture2D)Assets.Get(p.GuidOf(rel)), into); }, "square")], L.T("This picture is not cut into tiles yet")); return; } Make(t, into); }
    void Make(Texture2D t, TilePalette into) { if (t.sprites.Count == 0) return; var p = Project.Current; var rel = p.PathOf(t.guid); float w = t.sprites.GroupBy(s => s.rect.width).OrderByDescending(g => g.Count()).First().Key, h = t.sprites.GroupBy(s => s.rect.height).OrderByDescending(g => g.Count()).First().Key; if (t.sheet.pixelsPerUnit == 100 && w != 100) { var s = t.sheet.Clone(); s.pixelsPerUnit = w; p.SaveSheet(rel, s); t = (Texture2D)Assets.Get(p.GuidOf(rel)); }
        if (into != null) Before(); var pl = into ?? new TilePalette(); int top = into is { cells.Count: > 0 } ? into.cells.Min(c => c.y) - 1 - t.sprites.Max(s => Mathf.RoundToInt(s.rect.y / h)) : 0; foreach (var s in t.sprites) { int x = Mathf.RoundToInt(s.rect.x / w), y = Mathf.RoundToInt(s.rect.y / h) + top; while (pl.At(x, y) != null) x++; pl.Set(x, y, t.TileOf(s)); } if (into != null) { Kept(); view.Fresh(); return; } Save(pl, t.name + " Palette"); on = true; tool = TileTool.Brush; Paint(); }
    void Save(TilePalette pl, string name) { var p = Project.Current; Directory.CreateDirectory(p.Full("Assets/Tiles")); Open(p.CreateFile("Assets/Tiles", name, ".asset", new System.Text.Json.Nodes.JsonObject { ["type"] = "TilePalette", ["data"] = Json.Block(pl, SceneFile.AssetRef) }.ToJsonString())); }
    void AddTile() => Picker.Object(typeof(TileBase), null, o => { if (o is not TileBase t || pal == null) return; Before(); int y = pal.cells.Count > 0 ? pal.cells.Min(c => c.y) - 1 : 0, x = 0; pal.Set(x, y, t); Kept(); view.Fresh(); view.Choose(x, y, x, y); Take(); }); internal void Remove(int x, int y) { Before(); pal.Set(x, y, null); Kept(); }
    // --- the palette is changed with the same tools
    string State() => Json.Block(pal, SceneFile.AssetRef).ToJsonString(); internal void Before() { if (pal == null) return; undo.Add(State()); if (undo.Count > 60) undo.RemoveAt(0); redo.Clear(); } internal void Kept() { Project.Current.SaveAsset(pal); Paint(); } void Back(List<string> from, List<string> to) { if (from.Count == 0 || pal == null) return; to.Add(State()); Json.Fill(pal, System.Text.Json.Nodes.JsonNode.Parse(from[^1]).AsObject(), (n, t) => Assets.Get((string)n?["guid"], t)); from.RemoveAt(from.Count - 1); Kept(); }
    internal void PaintPalette(int x0, int y0, int x1, int y1, bool line) { if (pal == null || brush is not GridBrush g) return; if (tool == TileTool.Erase) { for (int y = Math.Min(y0, y1); y <= Math.Max(y0, y1); y++) for (int x = Math.Min(x0, x1); x <= Math.Max(x0, x1); x++) pal.Set(x, y, null); return; } if (tool == TileTool.Box) { for (int y = Math.Min(y0, y1); y <= Math.Max(y0, y1); y++) for (int x = Math.Min(x0, x1); x <= Math.Max(x0, x1); x++) { var c = g.cells[g.GetCellIndexWrapAround(x - x0, y - y0, 0)]; if (c.tile != null) pal.Set(x, y, c.tile, c.turn, c.color); } return; } if (tool == TileTool.Fill) { var old = pal.At(x1, y1); if (old == null) return; foreach (var k in pal.cells.Where(k => ReferenceEquals(k.tile, old)).ToArray()) { var c = g.cells[g.GetCellIndexWrapAround(k.x - x1, k.y - y1, 0)]; if (c.tile != null) pal.Set(k.x, k.y, c.tile, c.turn, c.color); } return; } foreach (var (o, c) in g.Every()) if (c.tile != null) pal.Set(x1 + o.x, y1 + o.y, c.tile, c.turn, c.color); }
    internal void ShiftPalette((int, int, int, int) box, int dx, int dy) { var (x0, y0, x1, y1) = box; if (dx == 0 && dy == 0) return; var l = pal.cells.Where(c => c.x >= x0 && c.x <= x1 && c.y >= y0 && c.y <= y1).ToArray(); if (l.Length == 0) return; Before(); foreach (var c in l) pal.Set(c.x, c.y, null); foreach (var c in l) pal.Set(c.x + dx, c.y + dy, c.tile, c.turn, c.color); Kept(); }
    /// The chosen part of the palette becomes the brush.
    internal void Take() { var (x0, y0, x1, y1) = view.Chosen; if (brush is not GridBrush g) { brush = g = plain; } g.Init(new(x1 - x0 + 1, y1 - y0 + 1, 1), new((x1 - x0) / 2, (y1 - y0) / 2, 0)); foreach (var c in pal.cells) if (c.x >= x0 && c.x <= x1 && c.y >= y0 && c.y <= y1) { var at = new Vector3Int(c.x - x0, c.y - y0, 0); g.SetTile(at, c.tile); g.SetTurn(at, c.turn); g.SetColor(at, c.color); } if (g is RandomBrush r) r.randomTiles = []; if (!Editing) { if (tool is TileTool.Pick or TileTool.Erase or TileTool.Select or TileTool.Move) tool = TileTool.Brush; on = true; } Paint(); }
    void PickUp(BoundsInt b) { if (Map is { } m) brush.Pick(m.G, m.gameObject, b, new((b.size.x - 1) / 2, (b.size.y - 1) / 2, 0)); }
    internal void Turn(int how) { var l = Map?.G.cellLayout ?? Star3D.Grid.CellLayout.Rectangle; if (on && tool == TileTool.Select && sel is { } s) { Do("Rotate", m => { foreach (var p in s.allPositionsWithin) if (m.HasTile(p)) { int t = m.GetTurn(p); m.Spin(p, how switch { 0 => Rotated(t), 1 => Rotated(Rotated(Rotated(t))), 2 => Mirrored(t), _ => Rotated(Rotated(Mirrored(t))) }); } }); return; } if (how < 2) brush.Rotate(how == 0 ? GridBrushBase.RotationDirection.Clockwise : GridBrushBase.RotationDirection.CounterClockwise, l); else brush.Flip(how == 2 ? GridBrushBase.FlipAxis.X : GridBrushBase.FlipAxis.Y, l); view.InvalidateVisual(); main.View.Redraw(); } internal static int Rotated(int t) => t & 12 | (t + 1) & 3; internal static int Mirrored(int t) => (t ^ 4) & 12 | (4 - (t & 3)) & 3;
    // --- the selected area
    sealed class Look { public TileBase tile; public Color color = Color.white; [Tooltip("Moves the tile inside its cell")] public Vector3 offset; public Vector3 rotation; public Vector3 scale = Vector3.one; public TileColliderType collider = TileColliderType.Sprite; [Tooltip("Scripts and brushes can't change the color")] public bool lockColor; [Tooltip("Scripts and brushes can't move or turn the tile")] public bool lockTransform; }
    void Properties() { if (Map is not { } m || sel is not { } s) return; var at = s.allPositionsWithin.Cast<Vector3Int?>().FirstOrDefault(p => m.HasTile(p.Value)); var look = new Look(); if (at is { } a) { look.tile = m.GetTile(a); look.color = m.GetColor(a); var x = m.GetTransformMatrix(a); look.offset = x.GetColumn(3); look.rotation = x.rotation.eulerAngles; look.scale = x.lossyScale; look.collider = m.GetColliderType(a); var f = m.GetTileFlags(a); look.lockColor = (f & TileFlags.LockColor) != 0; look.lockTransform = (f & TileFlags.LockTransform) != 0; } var was = Json.Block(look, SceneFile.AssetRef).ToJsonString(); void Apply() { var old = (Look)new Look(); Json.Fill(old, System.Text.Json.Nodes.JsonNode.Parse(was).AsObject(), (n, t) => Assets.Get((string)n?["guid"], t)); was = Json.Block(look, SceneFile.AssetRef).ToJsonString(); Do("Tile properties", k => { foreach (var p in s.allPositionsWithin) { if (!ReferenceEquals(look.tile, old.tile)) k.SetTile(p, look.tile, k.GetTurn(p)); if (!k.HasTile(p)) continue; if (look.color != old.color) k.Tint(p, look.color); if (look.offset != old.offset || look.rotation != old.rotation || look.scale != old.scale) { k.Spin(p, 0); k.Force(p, Matrix4x4.TRS(look.offset, Quaternion.Euler(look.rotation), look.scale)); } if (look.collider != old.collider || look.lockColor != old.lockColor || look.lockTransform != old.lockTransform) k.Flags(p, k.GetTileFlags(p) & ~TileFlags.LockAll | (look.lockColor ? TileFlags.LockColor : 0) | (look.lockTransform ? TileFlags.LockTransform : 0), look.collider); } }); } var pn = new StackPanel { Margin = new(0, 0, 0, 12) }; if (at == null) { var t = Ui.Text(L.T("The selected cells are empty. Choose a tile to fill them."), 13.5, C.Dim); t.Margin = new(12, 6); pn.Children.Add(t); } pn.Children.Add(main.Insp.Rows(look, Apply)); Ui.Sheet(L.T("Tile properties"), pn); }
    // --- on the scene
    Vector3Int? at, from; readonly HashSet<Vector3Int> done = new(); bool busy; BoundsInt first; List<(Vector3Int o, GridBrush.BrushCell c)> carried; Dictionary<Vector3Int, GridBrush.BrushCell> under; Vector3 Lift(Star3D.Grid g) => Star3D.Grid.Swizzle(g.cellSwizzle, g.Flat(new(0, 0, z)));
    bool Cell(Ray r, out Vector3Int c) { c = default; if (Map is not { } m) return false; var t = m.transform; var g = m.G; var o = t.TransformPoint(Lift(g)); if (!new Plane(t.TransformDirection(Star3D.Grid.Swizzle(g.cellSwizzle, Vector3.forward)), o).Raycast(r, out var d)) return false; c = g.LocalToCell(t.InverseTransformPoint(r.GetPoint(d) - (o - t.position))); c.z = z; return true; }
    static BoundsInt Span(Vector3Int a, Vector3Int b) => new(Math.Min(a.x, b.x), Math.Min(a.y, b.y), a.z, Math.Abs(a.x - b.x) + 1, Math.Abs(a.y - b.y) + 1, 1); bool Empty => brush is GridBrush g and not RandomBrush { randomTiles.Length: > 0 } && g.cells.All(c => c.tile == null);
    void Put(Tilemap m, Vector3Int c) { try { if (tool == TileTool.Erase) brush.Erase(m.G, m.gameObject, c); else brush.Paint(m.G, m.gameObject, c); } catch (Exception e) { Star3D.Debug.LogException(e); } }
    void Safe(Action a) { try { a(); } catch (Exception e) { Star3D.Debug.LogException(e); } }
    bool ISceneTool.Down(Ray r, float reach) { if (!Cell(r, out var c) || Map is not { } m) return false; if (tool is TileTool.Brush or TileTool.Box or TileTool.Fill && Empty) { Ui.Toast(L.T("Choose a tile in the palette first")); return false; } at = from = c; done.Clear(); if (tool is TileTool.Pick or TileTool.Select) { main.View.Redraw(); return true; } if (tool == TileTool.Move) { if (sel is not { } s || !s.Contains(c)) { at = from = null; Ui.Toast(L.T("Select an area first, then drag it")); return false; } EditorState.Begin(L.T("Move")); busy = true; first = s; if (brush is GridBrush) { carried = new(); under = new(); foreach (var p in s.allPositionsWithin) if (GridBrush.Take(m, p) is { } k) { carried.Add((p - s.min, k)); m.SetTile(p, null); } Drop(m, s); } else Safe(() => brush.MoveStart(m.G, m.gameObject, s)); return true; } EditorState.Begin(L.T("Paint tiles")); busy = true; if (tool is TileTool.Brush or TileTool.Erase) { Put(m, c); done.Add(c); } main.View.Redraw(); return true; }
    void Drop(Tilemap m, BoundsInt to) { foreach (var (p, k) in under) { m.SetTile(p, null); if (k != null) GridBrush.Put(m, p, k); } under.Clear(); foreach (var (o, k) in carried) { var p = to.min + o; under[p] = GridBrush.Take(m, p); GridBrush.Put(m, p, k); } }
    void ISceneTool.Move(Ray r) { if (at is not { } o || Map is not { } m || !Cell(r, out var c) || c == o) return; if (tool == TileTool.Move && busy) { var d = c - from.Value; var to = first; to.position = first.position + d; sel = to; if (carried != null) Drop(m, to); else Safe(() => brush.Move(m.G, m.gameObject, first, to)); at = c; main.View.Redraw(); return; } if (tool is TileTool.Brush or TileTool.Erase && !(brush is LineBrush && tool == TileTool.Brush)) { var size = brush is GridBrush { } gb and not RandomBrush && tool == TileTool.Brush ? gb.size : Vector3Int.one; foreach (var q in LineBrush.GetPointsOnLine(o, c, false)) { if (q == o || (q.x - from.Value.x) % size.x != 0 || (q.y - from.Value.y) % size.y != 0) continue; if (done.Add(q)) Put(m, q); } } at = c; main.View.Redraw(); }
    void ISceneTool.Up(bool lost) { if (at is not { } b || from is not { } a) return; at = from = null; var m = Map; if (tool == TileTool.Pick) { if (!lost && m != null) { Safe(() => PickUp(Span(a, b))); if (!Empty) tool = TileTool.Brush; } Paint(); return; } if (tool == TileTool.Select) { if (!lost && m != null) { sel = Span(a, b); GridSelection.Select(m.gameObject, sel.Value); Safe(() => brush.Select(m.G, m.gameObject, sel.Value)); } Paint(); return; }
        if (!busy) return; busy = false; if (m != null) { if (tool == TileTool.Move) { if (lost) { sel = first; if (carried != null) Drop(m, first); } if (carried == null) Safe(() => brush.MoveEnd(m.G, m.gameObject, sel ?? first)); carried = null; under = null; if (sel is { } s) GridSelection.Select(m.gameObject, s); } else if (!lost) { if (tool == TileTool.Box) Safe(() => brush.BoxFill(m.G, m.gameObject, Turned(a, b))); else if (tool == TileTool.Fill) Safe(() => brush.FloodFill(m.G, m.gameObject, b)); else if (brush is LineBrush && tool == TileTool.Brush && a != b) Put(m, b); } } EditorState.End(); Paint(); } static BoundsInt Turned(Vector3Int a, Vector3Int b) => Span(a, b);
    void ISceneTool.Draw() { if (Map is not { } m) return; var g = m.G; Gizmos.matrix = m.transform.localToWorldMatrix; Gizmos.onTop = true; var main_ = tool == TileTool.Erase ? new Color(1, .35f, .35f) : new Color(.2f, .9f, .75f); Gizmos.color = main_; Vector3 W(Vector2 q) => Star3D.Grid.Swizzle(g.cellSwizzle, new(q.x, q.y, g.cellLayout == Star3D.Grid.CellLayout.IsometricZAsY ? 0 : z * (g.cellSize.z + g.cellGap.z))); void Cell(Vector3Int c) { var q = g.Corners(c); for (int i = 0; i < q.Length; i++) Gizmos.DrawLine(W(q[i]), W(q[(i + 1) % q.Length])); }
        /* the outline of an area: only the sides that have no neighbour inside */ void Area(BoundsInt b) { if (g.cellLayout == Star3D.Grid.CellLayout.Rectangle && g.cellGap == Vector3.zero) { var p = g.Corners(b.min)[0]; var q = g.Corners(new(b.xMax - 1, b.yMax - 1, b.zMin))[2]; Vector2[] k = [p, new(q.x, p.y), q, new(p.x, q.y)]; for (int i = 0; i < 4; i++) Gizmos.DrawLine(W(k[i]), W(k[(i + 1) & 3])); return; } int n = 0; foreach (var c in b.allPositionsWithin) { if (c.x > b.xMin && c.x < b.xMax - 1 && c.y > b.yMin && c.y < b.yMax - 1) continue; if (n++ > 600) break; Cell(c); } }
        if (sel is { } s && tool is TileTool.Select or TileTool.Move && at == null || busy && tool == TileTool.Move && sel != null) { Gizmos.color = new(1, .75f, .2f); Area(sel.Value); } else if (at is { } b && from is { } a) { if (tool is TileTool.Box or TileTool.Pick or TileTool.Select) Area(Span(a, b)); else if (brush is LineBrush lb && tool == TileTool.Brush) foreach (var q in LineBrush.GetPointsOnLine(a, b, lb.fillGaps).Take(400)) Cell(q); else if (brush is GridBrush gb and not RandomBrush && tool != TileTool.Fill) foreach (var (o, c) in gb.Every().Take(300)) { if (c.tile != null || tool == TileTool.Erase) Cell(b + o); } else Cell(b); } else { if (brush is LineBrush { lineStartActive: true } l && tool == TileTool.Brush) { Gizmos.color = new(1, .75f, .2f); Cell(l.lineStart); } var cb = m.cellBounds; if (cb.size.x > 0 && g.cellLayout == Star3D.Grid.CellLayout.Rectangle) { Gizmos.color = new(1, 1, 1, .35f); var lb2 = m.localBounds; Gizmos.DrawWireCube(lb2.center, lb2.size); } } Gizmos.matrix = Matrix4x4.identity; Gizmos.onTop = false; }
    /// For the tests.
    internal int Count => Map?.cells.Count ?? 0; internal void ChooseFor(int x0, int y0, int x1, int y1) { view.Choose(x0, y0, x1, y1); Take(); } internal void Use(TileTool t) { tool = t; if (!Editing) on = true; Paint(); } internal void Stroke(int x0, int y0, int x1, int y1) { var m = Map; Ray At(int x, int y) => new(m.GetCellCenterWorld(new(x, y, 0)) - m.transform.forward * 10, m.transform.forward); var s = (ISceneTool)this; s.Down(At(x0, y0), 1); s.Move(At(x1, y1)); s.Up(false); } internal void Edit(bool yes) { Editing = yes; Paint(); } internal void Ask(string what) { if (what == "options") Options(); else Properties(); }
}
/// The palette itself: drag over tiles to choose them, two fingers move it. While it is edited the tools work here too.
sealed class PaletteView : GraphView {
    const double Z = 48; readonly TilePanel p; readonly Dictionary<string, Bitmap> pics = new(); (int x, int y) a, b, last; bool chose, fitted, painting, shifting; protected override double Most => 3; protected override double Least => .1; public PaletteView(TilePanel p) { this.p = p; RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None); SizeChanged += (_, _) => { if (!fitted) Fresh(); }; }
    Star3D.Grid.CellLayout Way => p.Palette?.cellLayout ?? default; double Hy => p.Palette is { } q && q.cellSize.x > 0 ? Z * q.cellSize.y / q.cellSize.x : Z; /// The box of a cell on the paper; up is negative.
    Rect Box(int x, int y) => Way switch { Star3D.Grid.CellLayout.Hexagon => new((x + ((y & 1) != 0 ? .5 : 0)) * Z, -y * Hy * .75 - Hy, Z, Hy), Star3D.Grid.CellLayout.Isometric or Star3D.Grid.CellLayout.IsometricZAsY => new((x - y) * Z / 2, -(x + y) * Hy / 2 - Hy, Z, Hy), _ => new(x * Z, -(y + 1) * Hy, Z, Hy) };
    Avalonia.Media.Geometry Shape(int x, int y) { var r = Box(x, y); Point[] q = Way switch { Star3D.Grid.CellLayout.Hexagon => [new(r.Center.X, r.Y), new(r.Right, r.Y + r.Height * .25), new(r.Right, r.Y + r.Height * .75), new(r.Center.X, r.Bottom), new(r.X, r.Y + r.Height * .75), new(r.X, r.Y + r.Height * .25)], Star3D.Grid.CellLayout.Rectangle => [r.TopLeft, r.TopRight, r.BottomRight, r.BottomLeft], _ => [new(r.Center.X, r.Y), new(r.Right, r.Center.Y), new(r.Center.X, r.Bottom), new(r.X, r.Center.Y)] }; return new PolylineGeometry(q, true); }
    (int, int) At(Point g) { if (Way == Star3D.Grid.CellLayout.Rectangle) return ((int)Math.Floor(g.X / Z), (int)Math.Floor(-g.Y / Hy)); if (Way == Star3D.Grid.CellLayout.Hexagon) { (int, int) best = default; double d = 1e18; int y0 = (int)Math.Round((-g.Y - Hy / 2) / (Hy * .75)); for (int y = y0 - 1; y <= y0 + 1; y++) { int x0 = (int)Math.Floor(g.X / Z - ((y & 1) != 0 ? .5 : 0)); for (int x = x0 - 1; x <= x0 + 1; x++) { var c = Box(x, y).Center; double e = (c.X - g.X) * (c.X - g.X) + (c.Y - g.Y) * (c.Y - g.Y); if (e < d) { d = e; best = (x, y); } } } return best; } double u = (g.X - Z / 2) / (Z / 2), v = -g.Y / (Hy / 2); return ((int)Math.Floor((u + v) / 2), (int)Math.Floor((v - u) / 2)); }
    internal (int, int, int, int) Chosen => (Math.Min(a.x, b.x), Math.Min(a.y, b.y), Math.Max(a.x, b.x), Math.Max(a.y, b.y)); internal void Choose(int x0, int y0, int x1, int y1) { a = (x0, y0); b = (x1, y1); chose = true; InvalidateVisual(); } internal void Fresh() { fitted = Bounds.Width > 20; pics.Clear(); var c = p.Palette?.cells; if (c == null || c.Count == 0) { Fit(new(-Z, -Z * 4, Z * 6, Z * 5)); return; } Rect r = Box(c[0].x, c[0].y); foreach (var k in c) r = r.Union(Box(k.x, k.y)); Fit(r); }
    record Spot; bool Draws => p.Editing && p.Tool is TileTool.Brush or TileTool.Erase or TileTool.Box or TileTool.Fill; protected override object Hit(Point g, double reach) => new Spot(); protected override void Tap(object o, Point g) { var (x, y) = At(g); if (p.Editing && Draws) { p.Before(); p.PaintPalette(x, y, x, y, false); p.Kept(); return; } Choose(x, y, x, y); p.Take(); } protected override bool CanDrag(object o) => true;
    protected override void DragStart(object o) { d = default; var c = At(Held); if (p.Editing && Draws) { painting = true; a = b = last = c; chose = p.Tool == TileTool.Box; p.Before(); if (p.Tool != TileTool.Box) p.PaintPalette(c.Item1, c.Item2, c.Item1, c.Item2, true); return; } var (x0, y0, x1, y1) = Chosen; if (p.Editing && p.Tool == TileTool.Move && chose && c.Item1 >= x0 && c.Item1 <= x1 && c.Item2 >= y0 && c.Item2 <= y1) { shifting = true; last = c; delta = default; return; } a = b = c; } (int x, int y) delta; Vector d;
    protected override void DragBy(object o, Vector v) { d += v; var c = At(Held + d); if (painting) { if (p.Tool == TileTool.Box) b = c; else if (c != last) { foreach (var q in LineBrush.GetPointsOnLine(new(last.x, last.y, 0), new(c.Item1, c.Item2, 0), false)) p.PaintPalette(q.x, q.y, q.x, q.y, true); last = c; } } else if (shifting) delta = (c.Item1 - last.x, c.Item2 - last.y); else b = c; InvalidateVisual(); }
    protected override void DragEnd(object o) { if (painting) { painting = false; if (p.Tool == TileTool.Box) p.PaintPalette(a.x, a.y, b.x, b.y, false); chose = false; p.Kept(); return; } if (shifting) { shifting = false; p.ShiftPalette(Chosen, delta.x, delta.y); a = (a.x + delta.x, a.y + delta.y); b = (b.x + delta.x, b.y + delta.y); delta = default; InvalidateVisual(); return; } chose = true; p.Take(); }
    protected override void Long(object o, Point g) { var (x, y) = At(g); if (p.Palette?.At(x, y) is not { } t) return; Ui.Menu(null, [new(L.T("Show the tile"), () => { if (Project.Current.PathOf(t.guid?.Split('#')[0]) is { } f) EditorState.SelectFile(f); }, "info"), new(L.T("Remove from the palette"), () => p.Remove(x, y), "trash-2", Danger: true)], t.name); }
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
    protected override void Draw(DrawingContext c, Rect vw) { if (p.Palette == null) return; double u = 1 / Zoom; if (p.Editing) { var pen = new Pen(C.Line, u); int n = 0; for (int y = -14; y < 26 && n < 900; y++) for (int x = -14; x < 26; x++) if (Box(x, y).Intersects(vw)) { n++; c.DrawGeometry(null, pen, Shape(x, y)); } } var order = Way == Star3D.Grid.CellLayout.Rectangle ? p.Palette.cells : p.Palette.cells.OrderByDescending(k => k.x + k.y).ToList(); var (sx0, sy0, sx1, sy1) = Chosen; foreach (var k in order) { var r = Box(k.x, k.y); if (shifting && k.x >= sx0 && k.x <= sx1 && k.y >= sy0 && k.y <= sy1) r = Box(k.x + delta.x, k.y + delta.y); if (!r.Intersects(vw)) continue; if (k.tile?.Face is { } s) { if (k.turn == 0) DrawSprite(c, s, r.Deflate(1), pics); else { var m = Matrix.CreateTranslation(-r.Center.X, -r.Center.Y) * Matrix.CreateScale((k.turn & 4) != 0 ? -1 : 1, (k.turn & 8) != 0 ? -1 : 1) * Matrix.CreateRotation((k.turn & 3) * Math.PI / 2) * Matrix.CreateTranslation(r.Center.X, r.Center.Y); using (c.PushTransform(m)) DrawSprite(c, s, r.Deflate(1), pics); } } else c.DrawGeometry(null, new Pen(C.Dim, u), Shape(k.x, k.y)); if (k.tile is RuleTile or AnimatedTile or RuleOverrideTile) c.FillRectangle(C.Accent, new(r.Right - 9, r.Y + 2, 7, 7)); } if (!chose) return; var (x0, y0, x1, y1) = Chosen; x0 += delta.x; x1 += delta.x; y0 += delta.y; y1 += delta.y; if (Way == Star3D.Grid.CellLayout.Rectangle) { var q = Box(x0, y0).Union(Box(x1, y1)); c.DrawRectangle(new Pen(Brushes.Black, 4 * u), q); c.DrawRectangle(new Pen(C.Accent, 2.5 * u), q); } else for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { c.DrawGeometry(null, new Pen(Brushes.Black, 4 * u), Shape(x, y)); c.DrawGeometry(null, new Pen(C.Accent, 2.5 * u), Shape(x, y)); } }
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
