using Avalonia; using Avalonia.Controls; using Avalonia.Input; using Avalonia.Layout; using Avalonia.Media; using Avalonia.Threading; using System; using System.Collections.Concurrent; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using Avalonia.OpenGL; using Avalonia.OpenGL.Controls; using Avalonia.Rendering; using Star3D.AI; using Star3D.Animations; using Star3D.Animations.Rigging; using Star3D.Cinema; using Star3D.Rendering.Universal; using Star3D.Splines; using Star3D.Tilemaps; using Star3D.U2D.Animation; using Star3D.UI; using Star3D.Video; using UnityEditor;
namespace Star3D.Editor;
using Grid = Avalonia.Controls.Grid; using Rect = Avalonia.Rect; using Color = Star3D.Color; using Canvas = Star3D.Canvas;
/// The six ends of the axes, turned like the view: drag to look around, tap an end to look from there, tap the middle to switch depth off.
sealed class AxisBall : Control {
    readonly SceneView v; Point down; bool moved, held; int hot = -1; public AxisBall(SceneView view) { v = view; Width = 92; Height = 104; HorizontalAlignment = HorizontalAlignment.Left; VerticalAlignment = VerticalAlignment.Top; FlowDirection = FlowDirection.LeftToRight; ToolTip.SetTip(this, L.T("Drag to look around. Tap an end to look from there.")); v.Frame += () => { var k = (v.Cam.y, v.Cam.x, v.Iso, v.Turning); if (k != was) { was = k; InvalidateVisual(); } }; } (float, float, bool, bool) was;
    static readonly IBrush[] col = [C.Hex("#F2555C"), C.Hex("#7BD15A"), C.Hex("#549AFF")], low = [C.Hex("#99402C30"), C.Hex("#99324A2C"), C.Hex("#992B3D5C")]; static readonly string[] nm = ["X", "Y", "Z"]; static readonly Point mid = new(46, 44); const double R = 33;
    (Point p, float z)[] Ends() { var q = Quaternion.Inverse(v.CamRot); var o = new (Point, float)[6]; for (int i = 0; i < 6; i++) { var d = Vector3.zero; d[i % 3] = i < 3 ? 1 : -1; d = q * d; o[i] = (new(mid.X + d.x * R, mid.Y - d.y * R), d.z); } return o; }
    public override void Render(DrawingContext c) { c.DrawEllipse(new SolidColorBrush(Avalonia.Media.Color.FromArgb((byte)(held ? 120 : 56), 20, 23, 28)), null, mid, 44, 44); var e = Ends(); foreach (int i in Enumerable.Range(0, 6).OrderByDescending(i => e[i].z)) { var (p, z) = e[i]; bool pos = i < 3; double fade = 1 - Math.Clamp(z * .35 + .15, 0, .5); using (c.PushOpacity(fade)) { if (pos) c.DrawLine(new Pen(col[i], 3, lineCap: PenLineCap.Round), mid, p); c.DrawEllipse(pos ? col[i] : low[i - 3], new Pen(hot == i ? Brushes.White : col[i % 3], hot == i ? 2.5 : 1.5), p, pos ? 10.5 : 7.5, pos ? 10.5 : 7.5); if (pos) { var t = new FormattedText(nm[i], System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(FontFamily.Default, weight: FontWeight.Bold), 12, Brushes.Black); c.DrawText(t, new(p.X - t.Width / 2, p.Y - t.Height / 2)); } } }
        c.DrawEllipse(C.Text, null, mid, 4.5, 4.5); var l = new FormattedText(L.T(v.Iso ? "No depth" : "With depth"), System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(FontFamily.Default, Avalonia.Media.FontStyle.Normal, FontWeight.SemiBold), 12 * Math.Min(S.Scale, 1.35), C.Text); using (c.PushOpacity(.6)) c.DrawRectangle(C.Hex("#1B1F25"), null, new RoundedRect(new Rect(mid.X - l.Width / 2 - 6, 87, l.Width + 12, l.Height + 2), 6)); c.DrawText(l, new(mid.X - l.Width / 2, 88)); }
    int At(Point p) { var e = Ends(); int b = -1; double bd = 17; foreach (int i in Enumerable.Range(0, 6).OrderBy(i => e[i].z)) { double d = SceneView.Len(p, e[i].p); if (d < bd - 3) { bd = d; b = i; } } if (SceneView.Len(p, mid) < Math.Min(bd, 11) || p.Y > 86) return 6; return b; }
    protected override void OnPointerPressed(PointerPressedEventArgs e) { e.Pointer.Capture(this); e.Handled = true; down = e.GetPosition(this); moved = false; held = true; hot = At(down); InvalidateVisual(); }
    protected override void OnPointerMoved(PointerEventArgs e) { if (!held) return; e.Handled = true; var p = e.GetPosition(this); if (!moved && SceneView.Len(p, down) < 7) return; if (!moved) { moved = true; hot = -1; down = p; } v.Orbit(p.X - down.X, p.Y - down.Y); down = p; InvalidateVisual(); }
    protected override void OnPointerReleased(PointerReleasedEventArgs e) { if (!held) return; held = false; e.Handled = true; int i = hot; hot = -1; if (!moved && i >= 0) Go(i); InvalidateVisual(); } protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) { held = false; hot = -1; InvalidateVisual(); }
    /// 0 to 5: look from the right, above, front, left, below, back. 6 switches depth.
    public void Go(int i) { if (i == 6) { v.Iso = !v.Iso; InvalidateVisual(); return; } var (y, x) = i switch { 0 => (-90f, 0f), 1 => (0f, 90f), 2 => (180f, 0f), 3 => (90f, 0f), 4 => (0f, -90f), _ => (0f, 0f) }; v.TurnTo(y, x); } }
sealed partial class SceneView {
    bool iso; /// Shows the scene without depth, so far things are as big as near ones.
    public bool Iso { get => iso; set { iso = value; Redraw(); } } public bool Turning => turnT > 0; float turnT, turnY, turnX, fromY, fromX; public void TurnTo(float y, float x) { fromY = Mathf.Repeat(yaw + 180, 360) - 180; fromX = pitch; turnY = fromY + Mathf.DeltaAngle(fromY, y); turnX = x; turnT = .0001f; Redraw(); } bool Turn(float dt) { if (turnT <= 0) return false; turnT = MathF.Min(1, turnT + MathF.Min(dt, .05f) * 4.5f); float k = turnT * turnT * (3 - 2 * turnT); yaw = Mathf.Lerp(fromY, turnY, k); pitch = Mathf.Lerp(fromX, turnX, k); if (turnT >= 1) turnT = 0; return turnT > 0; }
    public void Orbit(double dx, double dy) { turnT = 0; yaw += (float)dx * .9f; pitch = Mathf.Clamp(pitch + (float)dy * .9f, -89, 89); Redraw(); }
    public bool ShowMarks = true, ShowSky = true, ShowFog = true, ShowEffects = true; public int Look3; public float Fov = 60; /// Where the small camera picture is, in the view's own points, or nothing.
    public List<(Camera cam, Rect at)> Seen { get; private set; } = new(); public event Action SeenChanged; /// Which cameras show a small picture: none, the chosen ones, also the main one, or all of them.
    public int CameraPics { get => Math.Min(pics, 2); set { pics = value; Prefs.Set("cameraPics", value.ToString()); Redraw(); } } public double Low = 8; int pics = int.TryParse(Prefs.Get("cameraPics"), out var cp) ? cp : 1;
    static Camera picked; static long pickedId; /// The camera that keeps its picture whatever is chosen, or nothing to follow the choice.
    public Camera Picked { get { if (picked is not null && picked != null) return picked; return picked = pickedId == 0 ? null : Cameras().FirstOrDefault(c => c.gameObject.fileId == pickedId); } set { picked = value; pickedId = value is null ? 0 : value.gameObject.fileId; if (value is not null && CameraPics == 0) CameraPics = 1; Redraw(); } } public static IEnumerable<Camera> Cameras() => EditorState.All().Select(g => g.GetComponent<Camera>()).Where(c => c != null);
    /// The one camera whose picture is in the corner.
    Camera Shown() { if (CameraPics == 0) return null; if (Picked is { } p && p.gameObject.activeInHierarchy) return p; foreach (var g in EditorState.Selection) if (g.GetComponent<Camera>() is { } c && c != null && g.activeInHierarchy) return c; return CameraPics == 2 ? Camera.main ?? Cameras().FirstOrDefault(c => c.gameObject.activeInHierarchy) : null; }
    /// The list that opens from the name on the picture.
    public void PickCamera(Control from) { var l = new List<MenuItem2> { new(L.T("Follow the chosen camera"), () => Picked = null, "mouse-pointer-2", Picked == null), null }; var now = Shown(); foreach (var c in Cameras()) { var k = c; l.Add(new(k.name, () => Picked = k, k.CompareTag("MainCamera") ? "video" : "camera", Picked == k || Picked == null && now == k, Off: !k.gameObject.activeInHierarchy)); } l.Add(null); if (SeenPlaced) l.Add(new(L.T("Back to its corner"), ResetSeen, "rotate-ccw")); l.Add(new(L.T("Hide the picture"), () => { Picked = null; CameraPics = 0; }, "eye-off")); Ui.Menu(from, l.ToArray(), L.T("Cameras"), true); }
    /// The smallest box a camera's picture can stand in.
    public static readonly Size SeenLeast = new(96, 64); Rect? seenAt_; string seenKey; string SeenKey => Bounds.Width > Bounds.Height ? "cameraBox.wide" : "cameraBox.tall"; public bool SeenPlaced { get { SeenBox(1.6); return seenAt_ != null; } }
    /// Where the box stands: in the corner in the shape of the game, or where it was put, as parts of the view so that it keeps its place when the view changes its size.
    Rect SeenBox(double a) {
        if (seenKey != SeenKey) { seenKey = SeenKey; seenAt_ = null; var q = Prefs.Get(seenKey).Split(' '); if (q.Length == 4 && q.All(x => double.TryParse(x, System.Globalization.CultureInfo.InvariantCulture, out _))) { var n = q.Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); seenAt_ = new(n[0], n[1], n[2], n[3]); } }
        double w = Bounds.Width, h = Bounds.Height; if (seenAt_ is { } o) { double bw = Math.Clamp(o.Width * w, Math.Min(SeenLeast.Width, w), w), bh = Math.Clamp(o.Height * h, Math.Min(SeenLeast.Height, h), h); return new(Math.Clamp(o.X * w, 0, w - bw), Math.Clamp(o.Y * h, 0, h - bh), bw, bh); }
        double high = h * .34, wide = Math.Min(w * .4, 230.0); if (wide / a > high) wide = high * a; else high = wide / a; if (wide < 96) { wide = 96; high = Math.Min(wide / a, h * .5); } return new(L.Rtl ? 8.0 : w - wide - 8.0, h - Low - high, wide, high); }
    /// Puts the box somewhere else, or gives it another size. It never leaves the view.
    public void PlaceSeen(Rect r, int side) { double w = Math.Max(1, Bounds.Width), h = Math.Max(1, Bounds.Height); if (side == 0) r = new(Math.Clamp(r.X, 0, Math.Max(0, w - r.Width)), Math.Clamp(r.Y, 0, Math.Max(0, h - r.Height)), r.Width, r.Height); else { double x = Math.Max(0, r.X), y = Math.Max(0, r.Y); r = new(x, y, Math.Min(w, r.Right) - x, Math.Min(h, r.Bottom) - y); } seenAt_ = new(r.X / w, r.Y / h, r.Width / w, r.Height / h); Redraw(); }
    public void KeepSeen() { if (seenAt_ is { } o) Prefs.Set(SeenKey, FormattableString.Invariant($"{o.X:0.####} {o.Y:0.####} {o.Width:0.####} {o.Height:0.####}")); Redraw(); } public void ResetSeen() { seenAt_ = null; Prefs.Set(SeenKey, ""); Redraw(); }
    Camera seenCam; int seenW, seenH, seenEpoch = -1, seenFbo, seenC, seenD; double seenAt;
    private void SeeCamera(int target, int w, int h, float k)
    {
        var c = Bounds.Width >= 260.0 && Bounds.Height >= 170.0 ? Shown() : null;
        var now = new List<(Camera cam, Rect at)>();
        if (c != null)
        {
            double a = c.targetTexture != null ? (double)c.targetTexture.width / Math.Max(1, c.targetTexture.height) : Aspect; var box = SeenBox(a); now.Add((c, box));
            /* the picture keeps the shape of the game, what is left of the box stays black */
            double wide = box.Width, high = box.Height; if (wide / a > high) wide = high * a; else high = wide / a; var r = new Rect(box.X + (box.Width - wide) / 2, box.Y + (box.Height - high) / 2, wide, high);
            var stats = RenderPipeline.stats;
            if (box.Width - wide > 1 || box.Height - high > 1) { GL.BindFbo(target); GL.Enable(GL.SCISSOR); GL.Scissor((int)(box.X * k), (int)((Bounds.Height - box.Bottom) * k), (int)(box.Width * k), (int)(box.Height * k)); GL.Clear(Star3D.Color.black, true, false); }
            int px = (int)(r.X * (double)k), py = (int)((Bounds.Height - r.Bottom) * (double)k), pw = Math.Max(2, (int)(r.Width * (double)k)), ph = Math.Max(2, (int)(r.Height * (double)k));
            // on a phone that can't keep up, the small picture is not made again for every step of the big one
            if (!RenderPipeline.Shrinks(false)) RenderPipeline.Render(RenderPipeline.From(c), EditorState.Scene?.render ?? new SceneRender(), target, px, py, pw, ph);
            else { bool again = seenCam != c || seenW != pw || seenH != ph || seenEpoch != GL.epoch; if (again) { if (seenEpoch == GL.epoch && seenFbo != 0) { GL.DelFbo(seenFbo); GL.DelRbo(seenC); GL.DelRbo(seenD); } (seenCam, seenW, seenH, seenEpoch) = (c, pw, ph, GL.epoch); seenFbo = GL.NewFbo(); GL.BindFbo(seenFbo); GL.Rbo(GL.COLOR0, seenC = GL.NewRbo(), GL.RGBA8, pw, ph, 1); GL.Rbo(GL.DS_ATT, seenD = GL.NewRbo(), GL.DS, pw, ph, 1); } double t = clock.Elapsed.TotalSeconds; if (again || settling || t - seenAt > .35) { seenAt = t; RenderPipeline.Render(RenderPipeline.From(c), EditorState.Scene?.render ?? new SceneRender(), seenFbo, 0, 0, pw, ph); } GL.Enable(GL.SCISSOR, false); GL.BindFbo(seenFbo, GL.READ_FBO); GL.BindFbo(target, GL.DRAW_FBO); GL.BlitTo(pw, ph, px, py); GL.BindFbo(target); }
            RenderPipeline.stats = stats;
        }
        if (now.SequenceEqual(Seen)) return;
        Seen = now; Avalonia.Threading.Dispatcher.UIThread.Post(() => SeenChanged?.Invoke());
    }
    /// Puts the chosen object, or the main camera, where the view looks from.
    public void PutHere(GameObject g) { if (g == null) return; EditorState.Begin(L.T("Move to the view")); g.transform.SetPositionAndRotation(CamPos, CamRot); if (g.GetComponent<Camera>() is { orthographic: true } o) o.orthographicSize = dist * MathF.Tan(30 * Mathf.Deg2Rad); EditorState.End(); EditorState.Touch(); Redraw(); }
    public void LookFrom(GameObject g) { if (g == null) return; var e = g.transform.eulerAngles; yaw = e.y; pitch = Mathf.DeltaAngle(0, e.x); pivot = g.transform.position + CamRot * Vector3.forward * dist; Redraw(); }

    private static readonly Dictionary<string, Material> iconMats = new Dictionary<string, Material>();

    private bool hands;

    private bool Own_
    {
        get
        {
            if (Preview != null)
            {
                return Preview.edit;
            }
            return true;
        }
    }

    internal void Tell(UnityEditor.SceneView v)
    {
        if (eyeCam == null)
        {
            var g = new GameObject("SceneCamera") { hideFlags = HideFlags.HideAndDontSave };
            SceneManager.MoveGameObjectToScene(g, eyeScene ??= new Scene());
            eyeCam = g.AddComponent<Camera>();
            eyeCam.enabled = false;
        }
        eyeCam.transform.SetPositionAndRotation(CamPos, CamRot);
        eyeCam.fieldOfView = 60;
        eyeCam.orthographic = flat;
        eyeCam.orthographicSize = dist * MathF.Tan(30 * Mathf.Deg2Rad);
        eyeCam.aspect = (float)(Bounds.Width / Math.Max(1, Bounds.Height));
        v.camera = RenderPipeline.sceneEye = eyeCam;
        v.position = new Star3D.Rect(0, 0, (float)Bounds.Width, (float)Bounds.Height);
    }

    private Camera eyeCam;

    private Scene eyeScene;

    /// What scripts of the editor ask the scene view for.
    internal void Join()
    {
        EditorHost.rayAt = p => RayAt(new Avalonia.Point(p.x, p.y));
        EditorHost.guiAt = w => { var v = View(); var c = (v.proj * v.view) * new Vector4(w.x, w.y, w.z, 1); float k = c.w == 0 ? 1 : c.w; return new Vector3((c.x / k + 1) / 2 * (float)Bounds.Width, (1 - c.y / k) / 2 * (float)Bounds.Height, c.w); };
        EditorHost.pick = p => Under(new Avalonia.Point(p.x, p.y));
        EditorHost.right = () => CamRot * Vector3.right;
        EditorHost.eye = () => (pivot, CamRot, dist / 2);
        EditorHost.look = (p, q, z) => { var e = q.eulerAngles; pivot = p; if (!flat) { pitch = Mathf.DeltaAngle(0, e.x); yaw = Mathf.DeltaAngle(0, e.y); } dist = Mathf.Clamp(z * 2, .05f, 5000); Redraw(); };
        EditorHost.flat = () => Flat;
        EditorHost.setFlat = v => Flat = v;
        EditorHost.grid = () => ShowGrid;
        EditorHost.setGrid = v => { ShowGrid = v; Redraw(); };
        EditorHost.frame = FocusOn;
        EditorHost.surface = p => { var y = RayAt(new Avalonia.Point(p.x, p.y)); if (Under(new Avalonia.Point(p.x, p.y)) is { } g && g.GetComponent<MeshFilter>()?.sharedMesh is { } m) { var t = g.transform; var o = t.InverseTransformPoint(y.origin); var d = t.InverseTransformVector(y.direction); var vs = m.rawVertices; var ix = m.triangles; float best = float.MaxValue; Vector3 n = default; for (int i = 0; i + 2 < ix.Length; i += 3) { Vector3 a = vs[ix[i]], b = vs[ix[i + 1]] - a, c = vs[ix[i + 2]] - a; var h = Vector3.Cross(d, c); float det = Vector3.Dot(b, h); if (MathF.Abs(det) < 1e-12f) continue; var s = o - a; float u = Vector3.Dot(s, h) / det; if (u < 0 || u > 1) continue; var q = Vector3.Cross(s, b); float w = Vector3.Dot(d, q) / det; if (w < 0 || u + w > 1) continue; float k = Vector3.Dot(c, q) / det; if (k > 0 && k < best) { best = k; n = Vector3.Cross(b, c); } } if (best < float.MaxValue) return (y.origin + y.direction * best, t.TransformDirection(n).normalized); } return new Plane(Vector3.up, Vector3.zero).Raycast(y, out var f) ? (y.GetPoint(f), Vector3.up) : null; };
    }

    /// The layer over the scene for what scripts draw flat and for the fingers that they follow.
    internal FreeView Flats;

    private void IconMarks()
    {
        foreach (var icon in Gizmos.Icons)
        {
            Vector3 item = icon.p;
            string name = icon.name;
            Color item2 = icon.c;
            string key = name + item2;
            if (iconMats.TryGetValue(key, out var value))
            {
                Texture mainTexture = value.mainTexture;
                if ((object)mainTexture != null && !(mainTexture == null))
                {
                    goto IL_0124;
                }
            }
            string text = (from f in Project.Current.AllFiles
                where GameFiles.IsImage(f) && (f.EndsWith("/" + name, StringComparison.OrdinalIgnoreCase) || Path.GetFileNameWithoutExtension(f).Equals(name, StringComparison.OrdinalIgnoreCase))
                orderby f.Contains("Gizmos/") descending
                select f).FirstOrDefault();
            if (text == null || !(Assets.Get(Project.Current.GuidOf(text)) is Texture mainTexture2))
            {
                continue;
            }
            value = (iconMats[key] = new Material
            {
                shading = MaterialShader.Unlit,
                surface = SurfaceType.Transparent,
                mainTexture = mainTexture2,
                color = item2,
                doubleSided = true
            });
            goto IL_0124;
            IL_0124:
            float num = Unit(item) * 40f;
            float num2 = (float)value.mainTexture.width / (float)Mathf.Max(1, value.mainTexture.height);
            Graphics.DrawMesh(Mesh.Builtin(PrimitiveType.Quad), Matrix4x4.TRS(item, CamRot, new Vector3(num * num2, num, 1f)), value, 0);
        }
    }

    private void Lamp2(Light2D l, bool on)
    {
        Transform t = l.transform;
        Vector3 p = t.position;
        Gizmos.onTop = true;
        Gizmos.color = (on ? pick : new Color(1f, 0.9f, 0.6f));
        float num = Unit(p) * 10f;
        Gizmos.DrawCircle(p, CamRot * Vector3.forward, num, 14);
        for (int i = 0; i < 8; i++)
        {
            Vector3 vector = Quaternion.AngleAxis(i * 45, CamRot * Vector3.forward) * (CamRot * Vector3.up);
            Gizmos.DrawLine(p + vector * num * 1.3f, p + vector * num * 1.7f);
        }
        Vector3 f;
        float k;
        if (on)
        {
            f = t.forward;
            k = Mathf.Max(MathF.Abs(t.lossyScale.x), 0.0001f);
            switch (l.lightType)
            {
            case Light2D.LightType.Point:
            {
                Arc(l.pointLightOuterRadius, l.pointLightOuterAngle);
                Color color = Gizmos.color;
                color.a = 0.5f;
                Gizmos.color = color;
                Arc(l.pointLightInnerRadius, l.pointLightInnerAngle);
                break;
            }
            case Light2D.LightType.Parametric:
            case Light2D.LightType.Freeform:
            {
                Vector2[] outline = l.Outline;
                for (int j = 0; j < outline.Length; j++)
                {
                    Gizmos.DrawLine(t.TransformPoint(outline[j]), t.TransformPoint(outline[(j + 1) % outline.Length]));
                }
                break;
            }
            }
        }
        Gizmos.onTop = false;
        void Arc(float rad, float deg)
        {
            if (!(rad <= 0f))
            {
                Vector3 vector2 = Quaternion.AngleAxis((0f - deg) / 2f, f) * t.up;
                int num2 = Math.Max(4, (int)(deg / 8f));
                Vector3 vector3 = p + vector2 * rad * k;
                for (int m = 1; m <= num2; m++)
                {
                    Vector3 vector4 = p + Quaternion.AngleAxis((0f - deg) / 2f + deg * (float)m / (float)num2, f) * t.up * rad * k;
                    Gizmos.DrawLine(vector3, vector4);
                    vector3 = vector4;
                }
                if (deg < 359f)
                {
                    Gizmos.DrawLine(p, p + vector2 * rad * k);
                    Gizmos.DrawLine(p, vector3);
                }
            }
        }
    }

    private GameObject Pick_(Point at, bool touch)
    {
        Ray ray = RayAt(at);
        if (Canvas.all.Count > 0)
        {
            if (!flat)
            {
                GameObject gameObject = PickRest(at, touch, out var dist);
                return PickUI(ray, dist) ?? gameObject;
            }
            GameObject gameObject2 = PickUI(ray, float.PositiveInfinity);
            if ((object)gameObject2 != null)
            {
                return gameObject2;
            }
        }
        float dist2;
        return PickRest(at, touch, out dist2);
    }
}
static class ViewOptions {
    public static void Open(Main m) { var v = m.View; var p = new StackPanel { Margin = new(8, 4, 8, 14) }; Avalonia.Controls.Primitives.UniformGrid w = null; void H(string s) { var t = Ui.Text(L.T(s), 15, w: FontWeight.SemiBold); t.Margin = new(8, 12, 8, 4); p.Children.Add(t); } void Tick(string name, string icon, Func<bool> get, Action<bool> set) { Btn b = null; b = new Btn(icon, L.T(name), () => { set(!get()); b.Selected = get(); v.Redraw(); m.Refresh(); }, back: C.Raised) { Selected = get(), HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new(3) }; w.Children.Add(b); } void Set() { w = new() { Columns = Math.Clamp((int)((Math.Min(m.Bounds.Width, 460) - 16) / (150 * S.Scale)), 1, 3) }; p.Children.Add(w); }
        if (UnityEditor.EditorTools.ToolManager.Fitting() is { Count: > 0 } own) { H("Tools of scripts"); Set(); foreach (var (n, t) in own) { bool on = UnityEditor.EditorTools.ToolManager.activeToolType == t; w.Children.Add(new Btn("hammer", n, () => { Ui.Back(); if (on) UnityEditor.EditorTools.ToolManager.SetActiveTool((UnityEditor.EditorTools.EditorTool)null); else UnityEditor.EditorTools.ToolManager.SetActiveTool(t); v.Redraw(); }, back: C.Raised) { Selected = on, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new(3) }); } }
        if (UnityEditor.Overlays.Overlays.All is { Count: > 0 } boxes) { H("Panels of scripts"); Set(); foreach (var o in boxes) { var x = o; Btn b = null; b = new Btn("app-window", x.displayName, () => { x.displayed = !x.displayed; b.Selected = x.displayed; }, back: C.Raised) { Selected = x.displayed, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new(3) }; w.Children.Add(b); if (x.supportedLayouts != UnityEditor.Overlays.Layout.Panel) { Btn k = null; k = new Btn("layout-grid", L.T("Form of the panel"), () => Ui.Menu(k, new[] { ("Panel", UnityEditor.Overlays.Layout.Panel), ("Lying bar", UnityEditor.Overlays.Layout.HorizontalToolbar), ("Standing bar", UnityEditor.Overlays.Layout.VerticalToolbar) }.Where(q => x.supportedLayouts.HasFlag(q.Item2)).Select(q => new MenuItem2(L.T(q.Item1), () => x.Arrange(q.Item2), null, x.layout == q.Item2)).ToArray(), x.displayName), back: C.Raised) { HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new(3) }; w.Children.Add(k); } } }
        H("Look"); Set(); var looks = new List<Btn>(); foreach (var (n, ic, k) in new[] { ("Shaded", "circle", 0), ("Shaded with wires", "globe", 4), ("Wires", "grid-3x3", 5), ("Without light", "palette", 1), ("Normals", "axis-3d", 2), ("Baked light", "lightbulb", 3) }) { Btn b = null; b = new Btn(ic, L.T(n), () => { v.Look3 = k; foreach (var x in looks) x.Selected = x == b; v.Redraw(); }, back: C.Raised) { Selected = v.Look3 == k, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new(3) }; looks.Add(b); w.Children.Add(b); }
        H("Show"); Set(); Tick("Marks", "crosshair", () => v.ShowMarks, x => v.ShowMarks = x); Tick("Grid", "grid-3x3", () => v.ShowGrid, x => v.ShowGrid = x); Tick("Axis ball", "axis-3d", () => m.ShowBall, x => m.ShowBall = x); Tick("Sky", "cloud", () => v.ShowSky, x => v.ShowSky = x); Tick("Fog", "cloud-fog", () => v.ShowFog, x => v.ShowFog = x); Tick("Effects", "sparkles", () => v.ShowEffects, x => v.ShowEffects = x); Tick("Numbers", "gauge", () => m.ShowStats, x => m.ShowStats = x);
        H("Arrows"); Set(); void Two(string x, string xi, string y, string yi, Func<bool> get, Action<bool> set) { Btn l = null, r = null; void To(bool on) { set(on); l.Selected = !get(); r.Selected = get(); m.Refresh(); v.Redraw(); } l = new Btn(xi, L.T(x), () => To(false), back: C.Raised) { Selected = !get(), HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new(3) }; r = new Btn(yi, L.T(y), () => To(true), back: C.Raised) { Selected = get(), HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new(3) }; w.Children.Add(l); w.Children.Add(r); }
        Two("At its own point", "move", "In the middle", "crosshair", () => v.Center, x => v.Center = x); Two("World axes", "globe", "Local axes", "axis-3d", () => v.Local, x => v.Local = x);
        H("Snap steps"); void Num(string n, Func<float> get, Action<float> set) => p.Children.Add(new Row(Ui.Text(L.T(n), 14, C.Dim), new NumBox(null, null, () => get(), x => set(Mathf.Max(0, (float)x)), () => { }, () => { }) { Title = L.T(n) }, 120)); Num("Move", () => UnityEditor.EditorSnapSettings.move.x, x => UnityEditor.EditorSnapSettings.move = Vector3.one * x); Num("Rotate", () => UnityEditor.EditorSnapSettings.rotate, x => UnityEditor.EditorSnapSettings.rotate = x); Num("Scale", () => UnityEditor.EditorSnapSettings.scale, x => UnityEditor.EditorSnapSettings.scale = x); Set(); Tick("Snap", "magnet", () => v.Snap, x => v.Snap = x); Tick("Onto the grid", "grid-3x3", () => UnityEditor.EditorSnapSettings.gridSnapEnabled, x => UnityEditor.EditorSnapSettings.gridSnapEnabled = x);
        H("Layers"); var lays = new StackPanel(); p.Children.Add(lays); void Lays() { lays.Children.Clear(); for (int i = 0; i < 32; i++) { int bit = 1 << i; var name = LayerMask.LayerToName(i); if (string.IsNullOrEmpty(name)) continue; bool a = (v.SeenLayers & bit) != 0, b = (v.HeldLayers & bit) != 0; var see = new Btn(a ? "eye" : "eye-off", null, () => { v.SeenLayers ^= bit; Lays(); }, tip: L.T(a ? "Hide" : "Show") + ": " + name); var hold = new Btn(b ? "lock" : "lock-open", null, () => { v.HeldLayers ^= bit; Lays(); }, tip: L.T(b ? "Can be chosen" : "Cannot be chosen") + ": " + name); if (!a) see.Glyph.Brush = C.Dim; if (!b) hold.Glyph.Brush = C.Dim; var t = Ui.Text(name, 14, a ? C.Text : C.Dim, wrap: false); t.VerticalAlignment = VerticalAlignment.Center; t.TextTrimming = TextTrimming.CharacterEllipsis; var g0 = new Grid { ColumnDefinitions = new("*,Auto,Auto"), Margin = new(8, 0, 0, 0), Children = { t, see, hold } }; Grid.SetColumn(see, 1); Grid.SetColumn(hold, 2); lays.Children.Add(g0); } } Lays();
        H("Camera pictures"); Set(); var pics = new List<Btn>(); foreach (var (n, ic, k) in new[] { ("Off", "eye-off", 0), ("The chosen camera", "camera", 1), ("Always", "video", 2) }) { Btn b = null; b = new Btn(ic, L.T(n), () => { v.CameraPics = k; foreach (var x in pics) x.Selected = x == b; }, back: C.Raised) { Selected = v.CameraPics == k, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new(3) }; pics.Add(b); w.Children.Add(b); }
        H("Look from"); Set(); foreach (var (n, i, ic) in new[] { ("Front", 5, "arrow-up"), ("Behind", 2, "arrow-down"), ("Left side", 3, "arrow-right"), ("Right side", 0, "arrow-left"), ("Above", 1, "arrow-down-to-line"), ("Below", 4, "arrow-up-from-line") }) w.Children.Add(new Btn(ic, L.T(n), () => { v.Flat = false; m.Ball.Go(i); }, back: C.Raised) { HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new(3) }); Tick("No depth", "square", () => v.Iso, x => v.Iso = x);
        H("Camera"); var fov = new NumBox(null, null, () => v.Fov, x => { v.Fov = Mathf.Clamp((float)x, 10, 120); v.Redraw(); }, () => { }, () => { }) { Title = L.T("Field Of View") }; p.Children.Add(new Row(Ui.Text(L.T("Field Of View"), 14, C.Dim), fov, 120)); var g = EditorState.Active; var cam = g?.GetComponent<Camera>()?.gameObject ?? Camera.main?.gameObject; void Act(string n, string ic, GameObject on, Action a) => p.Children.Add(new Btn(ic, L.T(n) + (on != null ? "\n" + "\u2068" + on.name + "\u2069" : ""), () => { Ui.Back(); a(); }, back: C.Raised) { Off = on == null, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new(3) }); Act("Put the camera here", "camera", cam, () => v.PutHere(cam)); Act("Look through the camera", "eye", cam, () => v.LookFrom(cam)); if (g != null && g != cam) Act("Move the object to the view", "move", g, () => v.PutHere(g));
        Ui.Sheet(L.T("View options"), Ui.Scroll(p)); } }
