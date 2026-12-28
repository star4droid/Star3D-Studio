using System.Runtime.InteropServices; using System; using System.Collections.Generic; using System.Linq; using System.Diagnostics; using System.Runtime.CompilerServices; using System.Threading.Tasks; using Star3D.Rendering; using Star3D.Rendering.Universal; using Star3D.Tilemaps; using Star3D.U2D; using Star3D.UI; using Star3D.Video; using Star3D.U2D.Animation;
namespace Star3D;
public enum SheetMode { Single, Multiple } public enum SpriteAlignment { Center, TopLeft, TopCenter, TopRight, LeftCenter, RightCenter, BottomLeft, BottomCenter, BottomRight, Custom }
/// How one part of a picture becomes a sprite, as the Sprite Editor saves it.
[Serializable] public sealed class SpriteRect { public string id = Guid.NewGuid().ToString("N")[..12], name = "Sprite"; public Rect rect; public SpriteAlignment alignment; public Vector2 pivot = new(.5f, .5f); /// left, bottom, right, top: the edges that keep their size when a sprite is stretched
    public Vector4 border; public List<Vector2[]> outline = new(), physicsShape = new(); public Vector2 Pivot => alignment switch { SpriteAlignment.TopLeft => new(0, 1), SpriteAlignment.TopCenter => new(.5f, 1), SpriteAlignment.TopRight => new(1, 1), SpriteAlignment.LeftCenter => new(0, .5f), SpriteAlignment.RightCenter => new(1, .5f), SpriteAlignment.BottomLeft => new(0, 0), SpriteAlignment.BottomCenter => new(.5f, 0), SpriteAlignment.BottomRight => new(1, 0), SpriteAlignment.Custom => pivot, _ => new(.5f, .5f) }; public SpriteRect Clone() { var c = (SpriteRect)MemberwiseClone(); c.outline = outline.Select(o => (Vector2[])o.Clone()).ToList(); c.physicsShape = physicsShape.Select(o => (Vector2[])o.Clone()).ToList(); return c; } 
    public SpriteRect Scaled(float k)
    {
        SpriteRect spriteRect = Clone();
        spriteRect.rect = new Rect(rect.x * k, rect.y * k, rect.width * k, rect.height * k);
        spriteRect.border = border * k;
        foreach (Vector2[] item in spriteRect.outline.Concat(spriteRect.physicsShape))
        {
            for (int i = 0; i < item.Length; i++)
            {
                item[i] *= k;
            }
        }
        return spriteRect;
    }
}
[Serializable] public sealed class SpriteSheet { public SheetMode mode; [Min(.01f)] public float pixelsPerUnit = 100; public List<SpriteRect> sprites = new(); public SpriteSheet Clone() => new() { mode = mode, pixelsPerUnit = pixelsPerUnit, sprites = sprites.Select(s => s.Clone()).ToList() }; }
public sealed partial class Sprite : Asset {
    public Texture2D texture { get; private set; } public Rect rect { get; private set; } public Rect textureRect => rect; public Vector2 pivot { get; private set; } public float pixelsPerUnit { get; private set; } = 100; public Vector4 border { get; private set; } public Bounds bounds { get; private set; } public Vector2[] vertices { get; private set; } public Vector2[] uv { get; private set; } public ushort[] triangles { get; private set; } internal List<Vector2[]> shapes = new(); public bool packed { get; internal set; }
    
    internal static Sprite Make(Texture2D t, SpriteRect r, float ppu) { var s = new Sprite { name = r.name, texture = t, rect = r.rect, pixelsPerUnit = ppu, border = r.border }; var pv = r.Pivot; s.pivot = new(pv.x * r.rect.width, pv.y * r.rect.height); Vector2 U(Vector2 px) => (px - s.pivot) / ppu; Vector2 T(Vector2 px) => new((r.rect.x + px.x) / t.width, (r.rect.y + px.y) / t.height);
        float w = r.rect.width, h = r.rect.height; Vector2[] v = [new(0, 0), new(w, 0), new(w, h), new(0, h)]; ushort[] ix = [0, 2, 1, 0, 3, 2]; if (r.outline.Count > 0) { var vs = new List<Vector2>(); var tr = new List<ushort>(); foreach (var o in r.outline) { var a = Polygon.Triangulate(o); int b = vs.Count; vs.AddRange(o); tr.AddRange(a.Select(i => (ushort)(b + i))); } if (tr.Count > 0) { v = vs.ToArray(); ix = tr.ToArray(); } }
        s.vertices = v.Select(U).ToArray(); s.uv = v.Select(T).ToArray(); s.triangles = ix; var lo = U(default); var hi = U(new(w, h)); s.bounds = new((lo + hi) / 2, new Vector3(hi.x - lo.x, hi.y - lo.y, .02f)); s.shapes = (r.physicsShape.Count > 0 ? r.physicsShape : r.outline.Count > 0 ? r.outline : [[new(0, 0), new(w, 0), new(w, h), new(0, h)]]).Select(o => o.Select(U).ToArray()).ToList(); return s; }
    public int GetPhysicsShapeCount() => shapes.Count; public int GetPhysicsShape(int shapeIdx, List<Vector2> physicsShape) { physicsShape.Clear(); physicsShape.AddRange(shapes[shapeIdx]); return shapes[shapeIdx].Length; } public void OverridePhysicsShape(IList<Vector2[]> physicsShapes) => shapes = physicsShapes.ToList(); public void OverrideGeometry(Vector2[] v, ushort[] t) { vertices = v.Select(p => (p - pivot) / pixelsPerUnit).ToArray(); uv = v.Select(p => new Vector2((rect.x + p.x) / texture.width, (rect.y + p.y) / texture.height)).ToArray(); triangles = t; }

    public static Sprite Create(Texture2D texture, Rect r, Vector2 pivot, float pixelsPerUnit = 100f, uint extrude = 0u, SpriteMeshType meshType = SpriteMeshType.Tight, Vector4 border = default(Vector4))
    {
        return Make(texture, new SpriteRect
        {
            name = texture.name,
            rect = r,
            alignment = SpriteAlignment.Custom,
            pivot = pivot,
            border = border
        }, pixelsPerUnit);
    }

    public int GetPhysicsShapePointCount(int shapeIdx)
    {
        return shapes[shapeIdx].Length;
    }
}
public static class Polygon {
    public static float Area(IReadOnlyList<Vector2> p) { float a = 0; for (int i = 0, j = p.Count - 1; i < p.Count; j = i++) a += p[j].x * p[i].y - p[i].x * p[j].y; return a / 2; }
    static bool In(Vector2 p, Vector2 a, Vector2 b, Vector2 c) { float C(Vector2 u, Vector2 v) => (v.x - u.x) * (p.y - u.y) - (v.y - u.y) * (p.x - u.x); return C(a, b) >= 0 && C(b, c) >= 0 && C(c, a) >= 0; }
    /// One outline that runs into each hole and back, so that the holes stay open when it is cut up.
    public static Vector2[] Bridge(Vector2[] outer, List<Vector2[]> holes) { if (holes.Count == 0) return outer; var o = outer.ToList(); static bool Cross(Vector2 a, Vector2 b, Vector2 c, Vector2 d) { float S(Vector2 u, Vector2 v, Vector2 w) => (v.x - u.x) * (w.y - u.y) - (v.y - u.y) * (w.x - u.x); return S(a, b, c) * S(a, b, d) < -1e-12f && S(c, d, a) * S(c, d, b) < -1e-12f; }
        foreach (var h in holes.OrderByDescending(h => h.Max(v => v.x))) { int hi = Enumerable.Range(0, h.Length).MaxBy(i => h[i].x); int at = -1; float best = float.MaxValue; for (int i = 0; i < o.Count; i++) { float d = (o[i] - h[hi]).sqrMagnitude; if (d >= best) continue; bool clear = true; for (int k = 0; k < o.Count && clear; k++) clear = !Cross(o[i], h[hi], o[k], o[(k + 1) % o.Count]); foreach (var g in holes) for (int k = 0; k < g.Length && clear; k++) clear = !Cross(o[i], h[hi], g[k], g[(k + 1) % g.Length]); if (clear) { best = d; at = i; } } if (at < 0) continue; var turn = Enumerable.Range(0, h.Length + 1).Select(k => h[(hi + k) % h.Length]).Append(o[at]).ToList(); o.InsertRange(at + 1, turn); } return o.ToArray(); }
    /// Cuts a simple outline into triangles, clockwise as sprites need.
    public static int[] Triangulate(IReadOnlyList<Vector2> p) { int n = p.Count; if (n < 3) return []; var l = Enumerable.Range(0, n).ToList(); if (Area(p) < 0) l.Reverse(); var o = new List<int>(); int guard = n * n; while (l.Count > 3 && guard-- > 0) { bool cut = false; for (int i = 0; i < l.Count; i++) { int a = l[(i + l.Count - 1) % l.Count], b = l[i], c = l[(i + 1) % l.Count]; if ((p[b].x - p[a].x) * (p[c].y - p[a].y) - (p[b].y - p[a].y) * (p[c].x - p[a].x) <= 1e-7f) continue; bool clear = true; foreach (int k in l) if (k != a && k != b && k != c && p[k] != p[a] && p[k] != p[b] && p[k] != p[c] && In(p[k], p[a], p[b], p[c])) { clear = false; break; } if (!clear) continue; o.Add(a); o.Add(c); o.Add(b); l.RemoveAt(i); cut = true; break; } if (!cut) l.RemoveAt(0); } if (l.Count == 3) { o.Add(l[0]); o.Add(l[2]); o.Add(l[1]); } return o.ToArray(); }
    public static bool Contains(IReadOnlyList<Vector2> p, Vector2 q) { bool c = false; for (int i = 0, j = p.Count - 1; i < p.Count; j = i++) if (p[i].y > q.y != p[j].y > q.y && q.x < (p[j].x - p[i].x) * (q.y - p[i].y) / (p[j].y - p[i].y) + p[i].x) c = !c; return c; }
    /// Fewer points for the same shape.
    public static Vector2[] Simplify(IReadOnlyList<Vector2> p, float tol) { if (p.Count < 4) return p.ToArray(); int a = 0, b = 0; float far = -1; for (int i = 1; i < p.Count; i++) { float d = (p[i] - p[0]).sqrMagnitude; if (d > far) { far = d; b = i; } } var keep = new bool[p.Count]; keep[a] = keep[b] = true; void Go(int i, int j) { int n = p.Count; float best = tol; int at = -1; var u = p[i % n]; var v = p[j % n]; var e = v - u; float l = e.magnitude; for (int k = i + 1; k < j; k++) { var w = p[k % n] - u; float d = l < 1e-6f ? w.magnitude : MathF.Abs(e.x * w.y - e.y * w.x) / l; if (d > best) { best = d; at = k; } } if (at < 0) return; keep[at % n] = true; Go(i, at); Go(at, j); } Go(a, b); Go(b, p.Count); return p.Where((_, i) => keep[i]).ToArray(); }
}
/// Finds separate drawings in a picture and traces their edges.
public static class SpriteTools {
    /// Every group of touching visible pixels, as rectangles in reading order.
    public static List<Rect> Islands(Texture2D t, byte alpha = 8, int min = 4, int join = 1) { int w = t.width, h = t.height; var px = t.Raw; if (px.Length < w * h * 4) return new(); var seen = new bool[w * h]; var q = new Queue<int>(); var l = new List<RectInt4>(); for (int s = 0; s < w * h; s++) { if (seen[s] || px[s * 4 + 3] < alpha) continue; int x0 = w, y0 = h, x1 = 0, y1 = 0; seen[s] = true; q.Enqueue(s); while (q.Count > 0) { int i = q.Dequeue(), x = i % w, y = i / w; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; for (int dy = -join; dy <= join; dy++) for (int dx = -join; dx <= join; dx++) { int nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue; int k = ny * w + nx; if (seen[k] || px[k * 4 + 3] < alpha) continue; seen[k] = true; q.Enqueue(k); } } if (x1 - x0 + 1 >= min || y1 - y0 + 1 >= min) l.Add(new(x0, y0, x1 + 1, y1 + 1)); }
        // pieces whose boxes overlap belong to one drawing
        for (bool again = true; again;) { again = false; for (int i = 0; i < l.Count && !again; i++) for (int j = i + 1; j < l.Count; j++) if (l[i].Hits(l[j])) { l[i] = l[i].With(l[j]); l.RemoveAt(j); again = true; break; } }
        var rows = new List<List<RectInt4>>(); foreach (var r in l.OrderByDescending(r => r.y1)) { var row = rows.LastOrDefault(); if (row != null && r.y1 > (row[0].y0 + row[0].y1) / 2) row.Add(r); else rows.Add([r]); } return rows.SelectMany(r => r.OrderBy(x => x.x0)).Select(r => new Rect(r.x0, r.y0, r.x1 - r.x0, r.y1 - r.y0)).ToList(); }
    readonly record struct RectInt4(int x0, int y0, int x1, int y1) { public bool Hits(RectInt4 o) => x0 < o.x1 && o.x0 < x1 && y0 < o.y1 && o.y0 < y1; public RectInt4 With(RectInt4 o) => new(Math.Min(x0, o.x0), Math.Min(y0, o.y0), Math.Max(x1, o.x1), Math.Max(y1, o.y1)); }
    public static bool Empty(Texture2D t, Rect r, byte alpha = 8) { var px = t.Raw; for (int y = Math.Max(0, (int)r.y); y < Math.Min(t.height, r.yMax); y++) for (int x = Math.Max(0, (int)r.x); x < Math.Min(t.width, r.xMax); x++) if (px[(y * t.width + x) * 4 + 3] >= alpha) return false; return true; }
    /// Shrinks a rectangle to the pixels that can be seen.
    public static Rect Trim(Texture2D t, Rect r, byte alpha = 8) { int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1; var px = t.Raw; for (int y = Math.Max(0, (int)r.y); y < Math.Min(t.height, r.yMax); y++) for (int x = Math.Max(0, (int)r.x); x < Math.Min(t.width, r.xMax); x++) if (px[(y * t.width + x) * 4 + 3] >= alpha) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); } return x1 < 0 ? r : new(x0, y0, x1 - x0 + 1, y1 - y0 + 1); }
    /// The edge of what can be seen inside a rectangle, in pixels from its corner. Holes are left out.
    public static List<Vector2[]> Outline(Texture2D t, Rect r, float detail = .5f, byte alpha = 8) { int w = (int)r.width, h = (int)r.height, ox = (int)r.x, oy = (int)r.y; var px = t.Raw; bool On(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && ox + x < t.width && oy + y < t.height && px[((oy + y) * t.width + ox + x) * 4 + 3] >= alpha; var used = new HashSet<(int, int, int)>(); var res = new List<Vector2[]>(); (int, int)[] step = [(1, 0), (0, 1), (-1, 0), (0, -1)];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { if (!On(x, y) || On(x, y - 1) || used.Contains((x, y, 0))) continue; var p = new List<Vector2>(); int cx = x, cy = y, d = 0, guard = (w + h + 4) * (w + h + 4); do { used.Add((cx, cy, d)); p.Add(new(cx, cy)); cx += step[d].Item1; cy += step[d].Item2; bool Left(int k) { var (a, b) = k switch { 0 => (cx, cy), 1 => (cx - 1, cy), 2 => (cx - 1, cy - 1), _ => (cx, cy - 1) }; return On(a, b); } bool Right(int k) { var (a, b) = k switch { 0 => (cx, cy - 1), 1 => (cx, cy), 2 => (cx - 1, cy), _ => (cx - 1, cy - 1) }; return On(a, b); } if (Right(d)) d = (d + 3) % 4; else if (!Left(d)) d = (d + 1) % 4; } while ((cx != x || cy != y || d != 0) && guard-- > 0); if (Polygon.Area(p) < 4) continue; float tol = Mathf.Lerp(MathF.Max(w, h) * .06f, .8f, detail); var s = Polygon.Simplify(p, tol); if (s.Length >= 3) res.Add(s); }
        return res; }
}
/// The drawing layers that decide which sprite covers which.
public partial struct SortingLayer { public static List<string> names { get; internal set; } = new() { "Default" }; public int id; public string name => IDToName(id); public int value => id; public static SortingLayer[] layers => names.Select((_, i) => new SortingLayer { id = i }).ToArray(); public static int NameToID(string name) => Math.Max(0, names.IndexOf(name)); public static string IDToName(int id) => id >= 0 && id < names.Count ? names[id] : "Default"; public static int GetLayerValueFromID(int id) => id; public static bool IsValid(int id) => id >= 0 && id < names.Count; public static void SetNames(IEnumerable<string> l) { names = l.Where(x => !string.IsNullOrWhiteSpace(x)).ToList(); if (names.Count == 0) names.Add("Default"); } }
public enum SpriteDrawMode { Simple, Sliced, Tiled } public enum SpriteMaskInteraction { None, VisibleInsideMask, VisibleOutsideMask } public enum SpriteTileMode { Continuous, Adaptive } public enum SpriteSortPoint { Center, Pivot }
[DisallowMultipleComponent] public sealed partial class SpriteRenderer : Renderer {
    Sprite sp; Vector2 sz = Vector2.one; SpriteDrawMode dm; [Show] public Sprite sprite { get => sp; set { sp = value; geo = null; } } [Show] public Color color { get; set; } = Color.white; [Show] public bool flipX { get; set; } [Show] public bool flipY { get; set; } [Show] public SpriteDrawMode drawMode { get => dm; set { if (dm == SpriteDrawMode.Simple && value != dm && sp != null && sz == Vector2.one) sz = sp.bounds.size; dm = value; geo = null; } } [Show] public Vector2 size { get => dm == SpriteDrawMode.Simple && sp != null ? (Vector2)sp.bounds.size : sz; set { if (value == sz) return; sz = value; geo = null; } } [Show] public SpriteTileMode tileMode { get; set; } [Show] public SpriteMaskInteraction maskInteraction { get; set; } [Show] public SpriteSortPoint spriteSortPoint { get; set; }
    public long Key => RenderPipeline.SortKey(sortingLayerID, sortingOrder); internal override Mesh DrawMesh => null; (Vector2[] v, Vector2[] u, int[] t)? geo; (Sprite, Vector2, SpriteDrawMode, SpriteTileMode) of;
    internal (Vector2[] v, Vector2[] u, int[] t) Geometry
{
    get
    {
        if (skinned)
        {
            (Vector2[], Vector2[], int[])? tuple = GetComponent<SpriteSkin>()?.Bent(sp);
            if (tuple.HasValue)
            {
                return tuple.GetValueOrDefault();
            }
        }
        (Sprite, Vector2, SpriteDrawMode, SpriteTileMode) other = (sp, size, dm, tileMode);
        (Vector2[], Vector2[], int[])? tuple2 = geo;
        if (tuple2.HasValue)
        {
            (Vector2[], Vector2[], int[]) valueOrDefault = tuple2.GetValueOrDefault();
            if (of.Equals(other))
            {
                return valueOrDefault;
            }
        }
        of = other;
        geo = Build(sp, size, dm, tileMode);
        return geo.Value;
    }
}
    /// Points, picture places and triangles of a sprite drawn at some size.
    internal static (Vector2[], Vector2[], int[]) Build(Sprite s, Vector2 size, SpriteDrawMode mode, SpriteTileMode tm = SpriteTileMode.Continuous) {
        if (s == null || s.texture == null) return ([], [], []); if (mode == SpriteDrawMode.Simple) return (s.vertices, s.uv, s.triangles.Select(i => (int)i).ToArray());
        float p = s.pixelsPerUnit, W = s.rect.width, H = s.rect.height; var b = s.border; float l = b.x / p, bt = b.y / p, r = b.z / p, tp = b.w / p; float kx = l + r > size.x && l + r > 0 ? size.x / (l + r) : 1, ky = bt + tp > size.y && bt + tp > 0 ? size.y / (bt + tp) : 1; l *= kx; r *= kx; bt *= ky; tp *= ky; var pv = new Vector2(s.pivot.x / W, s.pivot.y / H); var o = new Vector2(-pv.x * size.x, -pv.y * size.y);
        var v = new List<Vector2>(); var u = new List<Vector2>(); var t = new List<int>(); void Quad(float x0, float y0, float x1, float y1, float a0, float b0, float a1, float b1) { if (x1 - x0 < 1e-5f || y1 - y0 < 1e-5f) return; int n = v.Count; v.Add(o + new Vector2(x0, y0)); v.Add(o + new Vector2(x1, y0)); v.Add(o + new Vector2(x1, y1)); v.Add(o + new Vector2(x0, y1)); Vector2 T(float x, float y) => new((s.rect.x + x) / s.texture.width, (s.rect.y + y) / s.texture.height); u.Add(T(a0, b0)); u.Add(T(a1, b0)); u.Add(T(a1, b1)); u.Add(T(a0, b1)); t.AddRange([n, n + 2, n + 1, n, n + 3, n + 2]); }
        float[] xs = [0, l, size.x - r, size.x], ys = [0, bt, size.y - tp, size.y], us = [0, b.x, W - b.z, W], vs = [0, b.y, H - b.w, H];
        for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++) { float x0 = xs[i], x1 = xs[i + 1], y0 = ys[j], y1 = ys[j + 1]; if (mode == SpriteDrawMode.Sliced || i != 1 && j != 1) { Quad(x0, y0, x1, y1, us[i], vs[j], us[i + 1], vs[j + 1]); continue; } float tw = i == 1 ? (us[2] - us[1]) / p : x1 - x0, th = j == 1 ? (vs[2] - vs[1]) / p : y1 - y0; if (tw < 1e-4f || th < 1e-4f) continue; if (tm == SpriteTileMode.Adaptive) { if (i == 1) tw = (x1 - x0) / Math.Max(1, MathF.Round((x1 - x0) / tw)); if (j == 1) th = (y1 - y0) / Math.Max(1, MathF.Round((y1 - y0) / th)); } if ((x1 - x0) / tw * ((y1 - y0) / th) > 16000) { Quad(x0, y0, x1, y1, us[i], vs[j], us[i + 1], vs[j + 1]); continue; }
            for (float y = y0; y < y1 - 1e-4f; y += th) for (float x = x0; x < x1 - 1e-4f; x += tw) { float fx = Math.Min(1, (x1 - x) / tw), fy = Math.Min(1, (y1 - y) / th); Quad(x, y, x + tw * fx, y + th * fy, us[i], vs[j], us[i] + (us[i + 1] - us[i]) * fx, vs[j] + (vs[j + 1] - vs[j]) * fy); } }
        return (v.ToArray(), u.ToArray(), t.ToArray()); }
    public new Bounds localBounds
{
    get
    {
        if (sp == null)
        {
            return default;
        }
        Bounds result = sp.bounds;
        if (dm != SpriteDrawMode.Simple)
        {
            Vector2 vector = new Vector2(sp.pivot.x / sp.rect.width, sp.pivot.y / sp.rect.height);
            result = new Bounds(new Vector3((0.5f - vector.x) * sz.x, (0.5f - vector.y) * sz.y), new Vector3(sz.x, sz.y, 0.02f));
        }
        if (flipX || flipY)
        {
            result.center = new Vector3(flipX ? (0f - result.center.x) : result.center.x, flipY ? (0f - result.center.y) : result.center.y);
        }
        return result;
    }
} public override Bounds bounds
{
    get
    {
        Bounds bounds;
        if (skinned)
        {
            SpriteSkin component = GetComponent<SpriteSkin>();
            if ((object)component != null && component.isValid && component.enabled && component.Bent(sp).HasValue)
            {
                bounds = component.Box;
                goto IL_0046;
            }
        }
        bounds = localBounds;
        goto IL_0046;
        IL_0046:
        Bounds bounds2 = bounds;
        return bounds2.Transformed(transform.localToWorldMatrix);
    }
}

    private bool skinned => gameObject.parts.Exists((Component p) => p is SpriteSkin);
}
/// Hides or shows sprites by the shape of another sprite.
public sealed partial class SpriteMask : Renderer { [Show] public Sprite sprite { get; set; } [Show, Range(0, 1)] public float alphaCutoff { get; set; } = .2f; [Show] public bool isCustomRangeActive { get; set; } [Show] public int frontSortingLayerID { get; set; } [Show] public int frontSortingOrder { get; set; } [Show] public int backSortingLayerID { get; set; } [Show] public int backSortingOrder { get; set; } internal override Mesh DrawMesh => null; public override Bounds bounds => sprite == null ? new(transform.position, Vector3.zero) : sprite.bounds.Transformed(transform.localToWorldMatrix); internal static readonly List<SpriteMask> masks = new(); internal override void Enter() { base.Enter(); masks.Add(this); } internal override void Leave() { base.Leave(); masks.Remove(this); } internal bool Covers(long key) => !isCustomRangeActive || key > RenderPipeline.SortKey(backSortingLayerID, backSortingOrder) && key <= RenderPipeline.SortKey(frontSortingLayerID, frontSortingOrder); }

public static partial class RenderPipeline {
    public static long SortKey(int layer, int order) => ((long)layer << 32) + order;
    [StructLayout(LayoutKind.Sequential)] struct SV { public Vector3 p; public Vector2 u; public uint c; } static SV[] sv = new SV[4096]; static int[] si = new int[6144]; static int svn, sin, sVao, sVbo, sEbo, sEpoch; static readonly List<(int mask, int from)> dummy = new();
    private static readonly ShaderProgram sprite = new ShaderProgram("Sprite", "layout(location=0) in vec3 aPos; layout(location=3) in vec2 aUv; layout(location=4) in vec4 aCol; uniform mat4 uVP; centroid out vec2 vUv; out vec4 vCol; out vec3 vPos; void main() { vUv = aUv; vCol = aCol; vPos = aPos; gl_Position = uVP * vec4(aPos, 1.0); }", "const float PI = 3.14159265;\nuniform vec3 uSky, uHorizon, uGround; uniform float uAmbient, uExposure; uniform vec4 uFog, uFogR; uniform vec3 uAmbS, uAmbE, uAmbG; uniform int uAmbOwn;\nvec3 sky(vec3 d) { float t = d.y; return t > 0.0 ? mix(uHorizon, uSky, pow(clamp(t, 0.0, 1.0), 0.45)) : mix(uHorizon, uGround, pow(clamp(-t, 0.0, 1.0), 0.35)); }\nvec3 tone(vec3 c) { if (uExposure < 0.0) return c; c *= uExposure; c = clamp((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14), 0.0, 1.0); return mix(c * 12.92, 1.055 * pow(max(c, vec3(1e-5)), vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c)); }\nvec3 fog(vec3 c, float d) { float f = uFogR.x < 1.5 ? clamp((uFogR.z - d) / max(uFogR.z - uFogR.y, 1e-4), 0.0, 1.0) : uFogR.x < 2.5 ? exp(-uFog.w * d) : exp(-uFog.w * uFog.w * d * d); return mix(uFog.rgb, c, uFog.w > 0.0 ? f : 1.0); }\ncentroid in vec2 vUv; in vec4 vCol; in vec3 vPos; out vec4 oCol; uniform sampler2D uTex; uniform vec3 uEye; uniform float uCut; uniform sampler2D uL2; uniform vec4 uL2A; uniform int uL2On; vec3 lin(vec3 c) { if (c == vec3(1.0)) return c; return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(0.04045, c)); } vec3 gam(vec3 c) { return mix(c * 12.92, 1.055 * pow(max(c, vec3(1e-5)), vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c)); } void main() { vec4 t = texture(uTex, vUv); float a = t.a * vCol.a; if (a <= uCut) discard; vec3 c = t.rgb * lin(vCol.rgb); if (uL2On == 1) c *= texture(uL2, (gl_FragCoord.xy - uL2A.zw) * uL2A.xy).rgb; if (uFog.w > 0.0) c = fog(c, length(vPos - uEye)); oCol = vec4(uExposure < 0.0 ? c : gam(clamp(c * uExposure, 0.0, 1.0)), a); }");
    const int PicUnit = 15, LampUnit = 9; /* clear of the units that Shader.Feed uses */ static ShaderProgram flat = sprite;
    internal static ShaderProgram SpriteProgram(string name, string hook, string code, string run, bool own) { string v = sprite.VertexText, f = sprite.FragmentText; if (hook != null) v = v.Replace("void main() { vUv = aUv; vCol = aCol; vPos = aPos;", "uniform vec4 uTime;\n" + hook + "void main() { vec3 aPos0 = aPos, aNor0 = vec3(0.0, 0.0, -1.0); vertexHook(aPos0, aNor0, aUv, aCol, mat4(1.0)); vUv = aUv; vCol = aCol; vPos = aPos0;").Replace("uVP * vec4(aPos, 1.0)", "uVP * vec4(vPos, 1.0)"); f = f.Replace("void main() { vec4 t = texture(uTex, vUv); float a = t.a * vCol.a; if (a <= uCut) discard; vec3 c = t.rgb * lin(vCol.rgb);", code + "void main() { " + run + (own ? " float a = s.alpha; vec3 c = s.albedo;" : " float a = s.alpha * vCol.a; vec3 c = s.albedo * lin(vCol.rgb);") + " if (a <= uCut) discard;").Replace("if (uFog.w > 0.0) c = fog", "c += s.emission; if (uFog.w > 0.0) c = fog"); return new("Sprite " + name, v, f); }
    static uint Pack(Color c) { static uint B(float v) => (uint)(Mathf.Clamp01(v) * 255 + .5f); return B(c.r) | B(c.g) << 8 | B(c.b) << 16 | B(c.a) << 24; }
    static void Put(Vector2[] v, Vector2[] u, int[] t, in Matrix4x4 m, bool fx, bool fy, Color col) { while (svn + v.Length > sv.Length) Array.Resize(ref sv, sv.Length * 2); while (sin + t.Length > si.Length) Array.Resize(ref si, si.Length * 2); uint c = Pack(col); untinted &= (c & 0xFFFFFF) == 0xFFFFFF; int b = svn; for (int i = 0; i < v.Length; i++) sv[svn++] = new() { p = m.MultiplyPoint3x4(new(fx ? -v[i].x : v[i].x, fy ? -v[i].y : v[i].y, 0)), u = u[i], c = c }; for (int i = 0; i < t.Length; i++) si[sin++] = b + t[i]; }
    static void FlushSprites(Texture2D tex) { if (sin == 0) return; if (sEpoch != GL.epoch) { sEpoch = GL.epoch; sVao = GL.NewVao(); sVbo = GL.NewBuffer(); sEbo = GL.NewBuffer(); } GL.BindVao(sVao); GL.BindBuffer(GL.ARRAY, sVbo); GL.Data<SV>(GL.ARRAY, sv.AsSpan(0, svn), GL.STREAM); GL.BindBuffer(GL.ELEMENT, sEbo); GL.Data<int>(GL.ELEMENT, si.AsSpan(0, sin), GL.STREAM); GL.Attrib(0, 3, GL.FLOAT, false, 24, 0); GL.Attrib(3, 2, GL.FLOAT, false, 24, 12); GL.Attrib(4, 4, GL.UBYTE, true, 24, 20); Texture(ReferenceEquals(flat, sprite) ? 0 : PicUnit, tex, Texture2D.whiteTexture); if (untinted && !masking && !fogOn && litNow < 0 && exposure == 1 && ReferenceEquals(flat, sprite) && tex is not null && tex.Plain && quickSprites && GL.SkipDecode && quick.Use()) { GL.BindTexture(0, tex.Handle()); GL.TexParam(0x8A48, 0x8A4A); GL.Set(quick["uVP"], spriteVp); GL.Set(quick["uTex"], 0); GL.DrawElements(GL.TRIANGLES, sin); GL.TexParam(0x8A48, 0x8A49); sprite.Use(); } else GL.DrawElements(GL.TRIANGLES, sin); untinted = true; stats.batches++; stats.triangles += sin / 3; svn = sin = 0; }
    /// Sprites that are not tinted, lit or in fog come out as they are stored, so their colours need no work at all.
    static readonly ShaderProgram quick = new("Sprite as it is", "layout(location=0) in vec3 aPos; layout(location=3) in vec2 aUv; layout(location=4) in vec4 aCol; uniform mat4 uVP; centroid out vec2 vUv; out float vA; void main() { vUv = aUv; vA = aCol.a; gl_Position = uVP * vec4(aPos, 1.0); }", "centroid in vec2 vUv; in float vA; out vec4 oCol; uniform sampler2D uTex; void main() { vec4 t = texture(uTex, vUv); t.a *= vA; if (t.a <= 0.0) discard; oCol = t; }"); static bool untinted = true, masking; internal static bool quickSprites = true; static Matrix4x4 spriteVp;
    static ulong maskNow; static ulong MaskSet(long key) { ulong s = 0; for (int i = 0; i < SpriteMask.masks.Count && i < 64; i++) { var m = SpriteMask.masks[i]; if (m.enabled && m.sprite != null && m.Covers(key)) s |= 1ul << i; } return s; }
    
    /// Draws a run of sprites that follow each other, joining those that share a picture. Returns the first item that is not one.
     static bool maskDrawn;
    static readonly Dictionary<Sprite, (Vector2[], Vector2[], int[])> plainGeo = new(ReferenceEqualityComparer.Instance as IEqualityComparer<Sprite>);
    static void Tiles(in Item it, in View v, ref Texture2D tex) { var map = it.tiles.GetComponent<Star3D.Tilemaps.Tilemap>(); var g = map.G; var tint = map.color * it.mat.color; if (Star3D.Tilemaps.TilemapRenderer.focus is { } fo && fo != map && !Runtime.isPlaying) tint.a *= .25f; bool far = false; int x0 = int.MinValue, x1 = int.MaxValue, y0 = int.MinValue, y1 = int.MaxValue; if (v.ortho && map.cells.Count > 400 && g.cellLayout == Star3D.Grid.CellLayout.Rectangle) { var inv = (v.proj * v.view * it.m).inverse; Vector3 lo = Vector3.one * 1e9f, hi = -lo; for (int k = 0; k < 8; k++) { var p = inv.MultiplyPoint(new((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1)); lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); } var a = g.LocalToCell(lo); var b = g.LocalToCell(hi); (x0, y0, x1, y1) = (a.x - 2, a.y - 2, b.x + 2, b.y + 2); far = true; }
        foreach (var (p, c) in it.tiles.Order(map)) { if (far && (p.x < x0 || p.x > x1 || p.y < y0 || p.y > y1)) continue; var s = map.Shown(map.Ready(p, c)); if (s == null || s.texture == null) continue; if (s.texture != tex) { FlushSprites(tex); tex = s.texture; } if (!plainGeo.TryGetValue(s, out var q)) { if (plainGeo.Count > 4000) plainGeo.Clear(); q = SpriteRenderer.Build(s, default, SpriteDrawMode.Simple); /* keeps the neighbours in the picture from showing at the edges */ float ix = s.texture.filterMode == FilterMode.Point ? .02f : .5f; var mid = new Vector2((s.rect.x + s.rect.width / 2) / s.texture.width, (s.rect.y + s.rect.height / 2) / s.texture.height); var sh = new Vector2(1 - 2 * ix / s.rect.width, 1 - 2 * ix / s.rect.height); q.Item2 = q.Item2.Select(u => mid + new Vector2((u.x - mid.x) * sh.x, (u.y - mid.y) * sh.y)).ToArray(); plainGeo[s] = q; } Put(q.Item1, q.Item2, q.Item3, it.m * map.Place(p, c), false, false, c.data.color * c.color * tint); stats.instances++; } }
    static void DrawMasks(ulong set) { masking = true; maskNow = set; maskDrawn = true; GL.Enable(GL.STENCIL); GL.ClearStencil(); GL.StencilFunc(0x207, 1, 0xFF); GL.StencilOp(0x1E01); GL.ColorMask(false); GL.Enable(GL.DEPTH_TEST, false); svn = sin = 0; for (int i = 0; i < SpriteMask.masks.Count && i < 64; i++) if ((set >> i & 1) != 0) { var m = SpriteMask.masks[i]; GL.Set(sprite["uCut"], m.alphaCutoff); var (gv, gu, gt) = SpriteRenderer.Build(m.sprite, default, SpriteDrawMode.Simple); Put(gv, gu, gt, m.transform.localToWorldMatrix, false, false, Color.white); FlushSprites(m.sprite.texture); } GL.Set(sprite["uCut"], 0f); masking = false; GL.Enable(GL.DEPTH_TEST); GL.ColorMask(true); }
}
