using System.Reflection; using Avalonia; using Avalonia.Controls; using Avalonia.Input; using Avalonia.Layout; using Avalonia.Media; using Avalonia.Threading; using Star3D.Events; using Star3D.EventSystems; using Star3D.UI; using TMPro; using System; using System.Collections; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Text; using System.Text.Json.Nodes; using System.Text.RegularExpressions; using Avalonia.VisualTree; using Star3D.AI; using Star3D.AddressableAssets; using Star3D.Animations; using Star3D.Animations.Rigging; using Star3D.Audio; using Star3D.Cinema; using Star3D.InputSystem; using Star3D.InputSystem.OnScreen; using Star3D.Localization; using Star3D.Localization.Tables; using Star3D.Playables; using Star3D.ProBuilder; using Star3D.Rendering; using Star3D.Rendering.Universal; using Star3D.Splines; using Star3D.Tilemaps; using Star3D.Timeline; using Star3D.U2D; using Star3D.U2D.Animation; using Star3D.UIElements; using Star3D.Video; using UnityEditor; using System.Collections.Concurrent; using System.Diagnostics; using Avalonia.OpenGL; using Avalonia.OpenGL.Controls; using Avalonia.Rendering;
namespace Star3D.Editor; using Key = Avalonia.Input.Key;
using Grid = Avalonia.Controls.Grid; using Color = Star3D.Color; using Rect = Avalonia.Rect; using PA = Avalonia.Point; using Canvas = Star3D.Canvas; using Image = Star3D.UI.Image; using Object = Star3D.Object; using Navigation = Star3D.UI.Navigation; using Transform = Star3D.Transform;
/// Makes canvas objects with everything they need around them.
static class UiOps {
    public static string IconOf(GameObject g) { Component best = null; int rank = 0; foreach (var c in g.GetComponents<Component>()) { int k = c switch { Star3D.UI.Selectable => 6, ScrollRect => 5, Star3D.EventSystems.EventSystem => 5, Canvas => 4, LayoutGroup => 3, Graphic => 2, RectTransform => 1, _ => 0 }; if (k > rank) { rank = k; best = c; } } return rank <= 1 ? "square-dashed" : InspectorPanel.IconOf(best.GetType()); }
    public static MenuItem2[] Menu(Main m, Transform parent) { MenuItem2 I(string n, string icon, Func<GameObject> make) => new(L.T(n), () => Add(m, parent, make), icon); return [I("Text", "type", () => DefaultControls.CreateText(true)), I("Image", "image", DefaultControls.CreateImage), I("Raw image", "images", DefaultControls.CreateRawImage), I("Panel", "square", DefaultControls.CreatePanel), null, I("Button", "square-mouse-pointer", () => DefaultControls.CreateButton(true)), I("Toggle", "toggle-left", DefaultControls.CreateToggle), I("Slider", "sliders-horizontal", DefaultControls.CreateSlider), I("Scrollbar", "move-vertical", DefaultControls.CreateScrollbar), I("Scroll view", "scroll-text", DefaultControls.CreateScrollView), I("Dropdown", "chevron-down", () => DefaultControls.CreateDropdown(true)), I("Input field", "text-cursor-input", () => DefaultControls.CreateInputField(true)), null, I("Joystick", "joystick", DefaultControls.CreateJoystick), I("Game button", "circle-dot", DefaultControls.CreateGameButton), null, new(L.T("Classic text"), null, "type", Sub: [I("Text", "type", () => DefaultControls.CreateText()), I("Button", "square-mouse-pointer", () => DefaultControls.CreateButton()), I("Dropdown", "chevron-down", () => DefaultControls.CreateDropdown()), I("Input field", "text-cursor-input", () => DefaultControls.CreateInputField())]), new(L.T("Canvas"), () => { GameObject c = null; EditorState.Do(L.T("Create"), () => { c = NewCanvas(m, parent); Events(); EditorState.Select(c); }); See(m); }, "frame"), new(L.T("Event system"), () => EditorState.Do(L.T("Create"), () => EditorState.Select(EventSystem() ?? Events())), "mouse-pointer-click")]; }
    static GameObject EventSystem() => EditorState.All().FirstOrDefault(g => g.GetComponent<EventSystem>() != null); static GameObject Events() => EventSystem() ?? DefaultControls.CreateEventSystem(); static GameObject NewCanvas(Main m, Transform parent) { var nm = Ops.Unique("Canvas", parent); var g = DefaultControls.CreateCanvas(); g.name = nm; g.GetComponent<CanvasScaler>().referenceResolution = new(960, 540); if (parent != null) g.transform.SetParent(parent, false); var s = m.View.GameSize; if (s.h > s.w) g.GetComponent<CanvasScaler>().referenceResolution = new(540, 960); Star3D.Canvas.UpdateAll(); return g; }
    static void Add(Main m, Transform parent, Func<GameObject> make) { EditorState.Do(L.T("Create"), () => { Transform p = parent; if (p == null || p.gameObject.Above<Canvas>() == null) { var c = EditorState.All().FirstOrDefault(g => g.activeInHierarchy && g.GetComponent<Canvas>() is { } k && k.isRootCanvas && (parent == null || g.transform.IsChildOf(parent))); c ??= NewCanvas(m, parent); p = c.transform; } Events(); var o = make(); o.name = Ops.Unique(o.name, p); o.transform.SetParent(p, false); foreach (var t in o.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = p.gameObject.layer; Star3D.Canvas.UpdateAll(); EditorState.Select(o); }); See(m); }
    /// Turns the view to the canvas, with the tool that fits it.
    static void See(Main m) { if (EditorState.Playing) return; m.View.Look(null); m.View.Game = false; bool was = m.View.Flat && m.View.SeesCanvas; m.View.Flat = true; if (!was) m.View.FocusCanvas(); m.SetTool(Tool.Rect); }
}
sealed partial class SceneView {
    // ---- the size games are shown at
    public static readonly (string n, int w, int h)[] Sizes = [("Free", 0, 0), ("16:9", 1280, 720), ("9:16", 720, 1280), ("20:9", 1600, 720), ("9:20", 720, 1600), ("4:3", 1024, 768), ("3:4", 768, 1024), ("1:1", 1024, 1024)]; int sizeAt; public int SizeAt { get => sizeAt; set { sizeAt = Math.Clamp(value, 0, Sizes.Length - 1); Redraw(); } }
    /// Where the game's picture lies in a view of this many pixels.
    (int x, int y, int w, int h) Frame_(int w, int h) { var s = Sizes[sizeAt]; if (s.w == 0) return (0, 0, w, h); double k = Math.Min((double)w / s.w, (double)h / s.h); int a = Math.Max(1, (int)(s.w * k)), b = Math.Max(1, (int)(s.h * k)); return ((w - a) / 2, (h - b) / 2, a, b); } public (int w, int h) GameSize { get { var s = Sizes[sizeAt]; if (s.w > 0) return (s.w, s.h); double w = Math.Max(1, Bounds.Width), h = Math.Max(1, Bounds.Height), k = 720 / Math.Min(w, h); return ((int)(w * k), (int)(h * k)); } }
    static readonly Vector3[] w4 = new Vector3[4]; public bool SeesCanvas { get { foreach (var c in Canvas.all) if (c.isRootCanvas) { var p = c.transform.position; if (Screen(p) is { } q && new Rect(Bounds.Size).Contains(q)) return true; } return false; } }
    public void FocusCanvas() { var c = (EditorState.Active == null ? null : EditorState.Active.Above<Canvas>()?.rootCanvas) ?? Canvas.all.FirstOrDefault(x => x.isRootCanvas); if (c is null) return; FrameRect((RectTransform)c.transform, 1.08f); } void FrameRect(RectTransform r, float pad) { r.GetWorldCorners(w4); Vector3 lo = w4[0], hi = w4[0]; foreach (var p in w4) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); } float a = (float)(Bounds.Width / Math.Max(1, Bounds.Height)), h = Mathf.Max(hi.y - lo.y, (hi.x - lo.x) / Math.Max(.1f, a), .01f) * pad; pivot = (lo + hi) / 2; dist = h * .5f / MathF.Tan(30 * Mathf.Deg2Rad); Redraw(); }
    // ---- the rect tool: corners 0-3, edges 4-7, inside 8, pivot 9, anchors 10-13 and all of them 14
    RectTransform Chosen => EditorState.Active == null ? null : EditorState.Active.transform is RectTransform r && !(r.gameObject.GetComponent<Canvas>() is { isRootCanvas: true, renderMode: not RenderMode.WorldSpace }) ? r : null; /// Whether the pivot and the anchors can be dragged too.
    public bool Holds; bool Rects => Tool == Tool.Rect && Preview == null && Chosen != null; static readonly Color anchorC = new(1, .78f, .25f), guideC = new(1, .3f, .75f); readonly List<(Vector3, Vector3)> guides = new();
    static Vector3 Lerp4(Vector3[] c, float x, float y) => Vector3.Lerp(Vector3.Lerp(c[0], c[3], x), Vector3.Lerp(c[1], c[2], x), y);
    Vector3 HandleSpot(RectTransform r, int i) { r.GetWorldCorners(w4); switch (i) { case < 4: return w4[i]; case < 8: return (w4[i - 4] + w4[(i - 3) % 4]) / 2; case 8: return Lerp4(w4, .5f, .5f); case 9: return r.position; default: { if (r.parent is not RectTransform p) return default; var mn = r.anchorMin; var mx = r.anchorMax; p.GetWorldCorners(w4); if (i == 14) return Lerp4(w4, (mn.x + mx.x) / 2, (mn.y + mx.y) / 2); int k = i - 10; float x = k is 0 or 1 ? mn.x : mx.x, y = k is 0 or 3 ? mn.y : mx.y; var q = Lerp4(w4, x, y); float o = Unit(q) * 11; return q + p.rotation * new Vector3(k is 0 or 1 ? -o : o, k is 0 or 3 ? -o : o, 0); } } }
    private int RectAt(Point at, bool touch)
{
    RectTransform chosen = Chosen;
    double num = (touch ? 26 : 11);
    chosen.GetWorldCorners(w4);
    Point?[] array = w4.Select((Vector3 p) => Screen(p)).ToArray();
    if (array.Any((Point? p) => !p.HasValue))
    {
        return -1;
    }
    double num2 = Math.Min(Len(array[0].Value, array[3].Value), Len(array[0].Value, array[1].Value));
    Ray r = RayAt(at);
    bool flag = new Plane(chosen.forward, chosen.position).Raycast(r, out var t) && chosen.rect.Contains((Vector2)chosen.InverseTransformPoint(r.GetPoint(t)));
    double num3 = (flag ? Math.Min(num, num2 / 3.2) : num);
    int num4 = -1;
    double num5 = num3;
    for (int num6 = 0; num6 < 4; num6++)
    {
        double num7 = Len(at, array[num6].Value);
        if (num7 < num5)
        {
            num5 = num7;
            num4 = num6;
        }
    }
    if (num4 >= 0)
    {
        return num4;
    }
    if (Holds && chosen.parent is RectTransform)
    {
        num5 = Math.Min(num, 18.0);
        for (int num8 = 10; num8 < 15; num8++)
        {
            Point? point = Screen(HandleSpot(chosen, num8));
            if (point.HasValue)
            {
                Point valueOrDefault = point.GetValueOrDefault();
                double num9 = Len(at, valueOrDefault);
                if (num9 < num5)
                {
                    num5 = num9;
                    num4 = num8;
                }
            }
        }
        if (num4 >= 0 && (!flag || !(num2 < 90.0)))
        {
            return num4;
        }
        num4 = -1;
    }
    if (Holds)
    {
        Point? point = Screen(chosen.position);
        if (point.HasValue)
        {
            Point valueOrDefault2 = point.GetValueOrDefault();
            if (Len(at, valueOrDefault2) < Math.Min(num * 0.6, num2 / 5.0))
            {
                return 9;
            }
        }
    }
    num5 = num3;
    for (int num10 = 0; num10 < 4; num10++)
    {
        double num11 = SegDist(at, array[num10].Value, array[(num10 + 1) % 4].Value);
        if (num11 < num5)
        {
            num5 = num11;
            num4 = 4 + num10;
        }
    }
    if (num4 < 0)
    {
        if (!flag)
        {
            return -1;
        }
        return 8;
    }
    return num4;
}
    void RectMarks() { foreach (var c in Canvas.all) if (c.isRootCanvas && !c.gameObject.editorHidden) { ((RectTransform)c.transform).GetWorldCorners(w4); Edge([w4[0], w4[3], w4[2], w4[1]], new(.45f, .75f, 1, .95f), false); } foreach (var g in EditorState.TopSelection) if (g.transform is RectTransform r) { r.GetWorldCorners(w4); Gizmos.onTop = true; Gizmos.color = pick; for (int i = 0; i < 4; i++) Gizmos.DrawLine(w4[i], w4[(i + 1) % 4]); Gizmos.onTop = false; }
        if (!Rects || tool2 != null) return; var t = Chosen; Gizmos.onTop = true; t.GetWorldCorners(w4); float fit = Math.Min((w4[3] - w4[0]).magnitude, (w4[1] - w4[0]).magnitude) / Unit(t.position) * .3f; void Dot(int i, float px, Color c, bool round = false) { px = Mathf.Clamp(fit, 4, px); var p = HandleSpot(t, i); Gizmos.color = grab == 100 + i ? hot : c; Gizmos.DrawMesh(Mesh.Builtin(round ? PrimitiveType.Sphere : PrimitiveType.Cube), p, t.rotation, Vector3.one * (Unit(p) * px)); } if (t.parent is RectTransform pr) { pr.GetWorldCorners(w4); Gizmos.color = new(.6f, .65f, .72f, .7f); for (int i = 0; i < 4; i++) Gizmos.DrawLine(w4[i], w4[(i + 1) % 4]); if (Holds) for (int i = 10; i < 14; i++) { var tip = i - 10; var mn = t.anchorMin; var mx = t.anchorMax; pr.GetWorldCorners(w4); var q = Lerp4(w4, tip is 0 or 1 ? mn.x : mx.x, tip is 0 or 3 ? mn.y : mx.y); var o = HandleSpot(t, i); var side = pr.rotation * new Vector3((o - q).y, -(o - q).x) * .5f; Gizmos.color = grab == 100 + i || grab == 114 ? hot : anchorC; Gizmos.DrawLine(q, o + side); Gizmos.DrawLine(q, o - side); Gizmos.DrawLine(o + side, o - side); } } for (int i = 0; i < 4; i++) Dot(i, 11, Color.white); for (int i = 4; i < 8; i++) Dot(i, 7, Color.white); Dot(9, Holds ? 13 : 6, new(.35f, .6f, 1), true); Gizmos.color = guideC; foreach (var (a, b) in guides) Gizmos.DrawLine(a, b); Gizmos.onTop = false; }
    (RectTransform r, Vector2 ap, Vector2 sd, Vector2 size, Vector2 mn, Vector2 mx, Vector2 pv, Vector3 lp)[] rects; Vector2 from; Vector2 OnParent(PA at, RectTransform r) { var ray = RayAt(at); if (!new Plane(r.forward, r.position).Raycast(ray, out var d)) return from; var w = ray.GetPoint(d); return r.parent == null ? w : r.parent.InverseTransformPoint(w); }
    void RectGrab(PA at) { rects = EditorState.TopSelection.Select(g => g.transform as RectTransform).Where(r => r != null).Select(r => (r, r.anchoredPosition, r.sizeDelta, r.rect.size, r.anchorMin, r.anchorMax, r.pivot, r.localPosition)).ToArray(); if (Chosen.driven != 0 && Chosen.drivenBy is { } by && by != null && (Chosen.driven & (DrivenTransformProperties.AnchoredPosition | DrivenTransformProperties.SizeDelta)) != 0) Ui.Toast(L.F("Its place is set by {0}", InspectorPanel.Nice(by.GetType().Name))); if (!EditorState.Playing) EditorState.Begin(L.T(grab == 108 ? "Move" : "Scale")); from = OnParent(at, Chosen); }
    void RectDrag(PA at) { var r = Chosen; if (r is null || rects is null) return; int i = grab - 100; var o = rects.FirstOrDefault(x => ReferenceEquals(x.r, r)); if (o.r is null) return; var d = OnParent(at, r) - from; guides.Clear(); bool straight = Quaternion.Angle(r.localRotation, Quaternion.identity) < .01f;
        if (i == 8) { if (straight) d = Guide(o, d, -1, -1, true); if (Snap) d = new(Sn(o.ap.x + d.x, 5) - o.ap.x, Sn(o.ap.y + d.y, 5) - o.ap.y); foreach (var x in rects) x.r.anchoredPosition = x.ap + d; }
        else if (i < 8) { int sx = i switch { 0 or 1 or 4 => -1, 2 or 3 or 6 => 1, _ => 0 }, sy = i switch { 0 or 3 or 7 => -1, 1 or 2 or 5 => 1, _ => 0 }; if (straight) d = Guide(o, d, sx, sy, false); var s = r.localScale; Vector2 l = Quaternion.Inverse(r.localRotation) * new Vector3(d.x, d.y); l = new(s.x == 0 ? 0 : l.x / s.x, s.y == 0 ? 0 : l.y / s.y); var z = new Vector2(sx * l.x, sy * l.y); if (Snap) z = new(sx == 0 ? 0 : Sn(o.size.x + z.x, 5) - o.size.x, sy == 0 ? 0 : Sn(o.size.y + z.y, 5) - o.size.y); z = new(Math.Max(z.x, -o.size.x), Math.Max(z.y, -o.size.y)); var sh = new Vector3((sx > 0 ? o.pv.x : -(1 - o.pv.x)) * (sx == 0 ? 0 : z.x) * s.x, (sy > 0 ? o.pv.y : -(1 - o.pv.y)) * (sy == 0 ? 0 : z.y) * s.y); r.sizeDelta = o.sd + z; r.anchoredPosition = o.ap + (Vector2)(r.localRotation * sh); }
        else if (i == 9) { Vector2 l = Quaternion.Inverse(r.localRotation) * new Vector3(d.x, d.y); var s = r.localScale; var p = o.pv + new Vector2(o.size.x * s.x == 0 ? 0 : l.x / (o.size.x * s.x), o.size.y * s.y == 0 ? 0 : l.y / (o.size.y * s.y)); r.SetPivotInPlace(new(Stick(p.x), Stick(p.y))); }
        else if (r.parent is RectTransform pr) { var ps = pr.rect.size; var e = new Vector2(ps.x == 0 ? 0 : d.x / ps.x, ps.y == 0 ? 0 : d.y / ps.y); var mn = o.mn; var mx = o.mx; int k = i - 10; if (i == 14) { var c = (mn + mx) / 2 + e; bool one = mn == mx; if (one) c = new(Stick(c.x), Stick(c.y)); e = c - (mn + mx) / 2; e = new(Mathf.Clamp(e.x, -mn.x, 1 - mx.x), Mathf.Clamp(e.y, -mn.y, 1 - mx.y)); mn += e; mx += e; } else { if (k is 0 or 1) mn.x = Math.Min(Stick(mn.x + e.x), mx.x); else mx.x = Math.Max(Stick(mx.x + e.x), mn.x); if (k is 0 or 3) mn.y = Math.Min(Stick(mn.y + e.y), mx.y); else mx.y = Math.Max(Stick(mx.y + e.y), mn.y); } r.SetAnchorsInPlace(mn, mx); }
        EditorState.Touch(); } static float Stick(float v) { v = Mathf.Clamp01(v); foreach (float s in new[] { 0, .25f, 1 / 3f, .5f, 2 / 3f, .75f, 1 }) if (MathF.Abs(v - s) < .018f) return s; return MathF.Round(v * 1000) / 1000; }
    /// Pulls moving edges to the edges and middles of the parent and of the neighbours, and remembers the lines to show.
    Vector2 Guide((RectTransform r, Vector2 ap, Vector2 sd, Vector2 size, Vector2 mn, Vector2 mx, Vector2 pv, Vector3 lp) o, Vector2 d, int sx, int sy, bool all) { if (Snap || o.r.parent is not RectTransform p) return d; float tol = Unit(o.r.position) * 7 / Math.Max(1e-5f, p.lossyScale.x); var s = o.r.localScale; float x0 = o.lp.x - o.pv.x * o.size.x * s.x, y0 = o.lp.y - o.pv.y * o.size.y * s.y, x1 = x0 + o.size.x * s.x, y1 = y0 + o.size.y * s.y; var xs = new List<(float v, float a, float b)>(); var ys = new List<(float v, float a, float b)>(); void Box(float a, float b, float c, float e) { foreach (float v in new[] { a, (a + c) / 2, c }) xs.Add((v, b, e)); foreach (float v in new[] { b, (b + e) / 2, e }) ys.Add((v, a, c)); } var q = p.rect; Box(q.x, q.y, q.xMax, q.yMax); foreach (Transform k in p) if (k is RectTransform t && !ReferenceEquals(t, o.r) && t.gameObject.activeSelf && !rects.Any(x => ReferenceEquals(x.r, t))) { var c = t.rect; var l = t.localPosition; var z = t.localScale; Box(l.x + c.x * z.x, l.y + c.y * z.y, l.x + c.xMax * z.x, l.y + c.yMax * z.y); }
        float Pull(float[] mine, List<(float v, float a, float b)> to, float by, bool vert, float lo, float hi) { float best = tol, add = 0; (float v, float a, float b) hit = default; bool any = false; foreach (float m in mine) foreach (var t in to) { float e = t.v - (m + by); if (MathF.Abs(e) < best) { best = MathF.Abs(e); add = e; hit = t; any = true; } } if (any) { float a = Math.Min(hit.a, lo), b = Math.Max(hit.b, hi); guides.Add(vert ? (p.TransformPoint(new(hit.v, a)), p.TransformPoint(new(hit.v, b))) : (p.TransformPoint(new(a, hit.v)), p.TransformPoint(new(b, hit.v)))); } return by + add; }
        if (all) return new(Pull([x0, (x0 + x1) / 2, x1], xs, d.x, true, y0 + d.y, y1 + d.y), Pull([y0, (y0 + y1) / 2, y1], ys, d.y, false, x0 + d.x, x1 + d.x)); return new(sx == 0 ? d.x : Pull([sx < 0 ? x0 : x1], xs, d.x, true, y0, y1), sy == 0 ? d.y : Pull([sy < 0 ? y0 : y1], ys, d.y, false, x0, x1)); }
    /// The graphic under a point. Pressing the same place again goes to the one beneath.
    GameObject PickUI(Ray ray, float limit) { var l = new List<GameObject>(); foreach (var c in Canvas.all.Where(c => c.isRootCanvas).OrderByDescending(c => c.renderOrder)) for (int i = c.drawn.Count - 1; i >= 0; i--) { var g = c.drawn[i]; if (g == null || g.clipped || !g.isActiveAndEnabled || g.gameObject.editorLocked || g.gameObject.editorHidden || g.transform is not RectTransform r) continue; if (!new Plane(r.forward, r.position).Raycast(ray, out var d) || d > limit) continue; Vector2 p = r.InverseTransformPoint(ray.GetPoint(d)); if (r.rect.Contains(p)) l.Add(g.gameObject); } if (l.Count == 0) return null; int at = EditorState.Active == null ? -1 : l.IndexOf(EditorState.Active); return l[(at + 1) % l.Count]; }
}
/// The line the phone's keyboard writes in while a game's input field is active.
sealed class TypeBar : Border { readonly TouchScreenKeyboard k; public TypeBar(TouchScreenKeyboard k, Action gone) { this.k = k; Background = C.Raised; BorderBrush = C.Line; BorderThickness = new(0, 1, 0, 0); VerticalAlignment = VerticalAlignment.Bottom; Padding = new(6); var g = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 6 }; var t = Ui.Input(k.text, hint: k.placeholder, multi: k.multiline); if (k.secure) t.PasswordChar = '•'; if (k.characterLimit > 0) t.MaxLength = k.characterLimit; t.MaxHeight = 120; bool done = false; void End(TouchScreenKeyboard.Status s) { if (done) return; done = true; if (k.active) k.Close(s); gone(); } t.TextChanged += (_, _) => { if (done || (t.Text ?? "") == k.text) return; k.Typed(t.Text ?? ""); if (t.Text != k.text) { t.Text = k.text; t.CaretIndex = k.text.Length; } }; t.KeyDown += (_, e) => { if (e.Key == Key.Enter && !k.multiline) { e.Handled = true; End(TouchScreenKeyboard.Status.Done); } else if (e.Key == Key.Escape) { e.Handled = true; End(TouchScreenKeyboard.Status.Canceled); } }; g.Children.Add(t); var ok = new Btn("check", null, () => End(TouchScreenKeyboard.Status.Done), true, tip: L.T("Done")); Grid.SetColumn(ok, 1); g.Children.Add(ok); Child = g; AttachedToVisualTree += (_, _) => Dispatcher.UIThread.Post(() => { t.Focus(); t.CaretIndex = (t.Text ?? "").Length; if (k.selection.length > 0) t.SelectAll(); }); } }
/// A small drawing of where a box is held in its parent. 3 means stretched.
sealed class AnchorPic : Control { readonly int x, y; readonly bool on; public AnchorPic(int x, int y, bool on, double size = 34) { this.x = x; this.y = y; this.on = on; Width = Height = size; FlowDirection = FlowDirection.LeftToRight; IsHitTestVisible = false; } public override void Render(DrawingContext d) { double s = Bounds.Width; d.DrawRectangle(null, new Pen(C.Dim, 1), new Rect(1.5, 1.5, s - 3, s - 3)); double m = s * .2; (double a, double b) Span(int k) => k switch { 0 => (m * .6, s * .5), 1 => (s * .3, s * .7), 2 => (s * .5, s - m * .6), 3 => (m, s - m), _ => (s * .3, s * .7) }; var (x0, x1) = Span(x); var (y0, y1) = Span(y); d.DrawRectangle(on ? C.Accent : C.Raised, new Pen(on ? C.Text : C.Dim, 1), new Rect(x0, y0, x1 - x0, y1 - y0)); var red = new Pen(C.X, 1.6); if (x < 3) { double px = x == 0 ? 2 : x == 1 ? s / 2 : s - 2; d.DrawLine(red, new(px, 2), new(px, s - 2)); } else if (x == 3) { double c = (y0 + y1) / 2; d.DrawLine(red, new(2, c), new(x0, c)); d.DrawLine(red, new(x1, c), new(s - 2, c)); } if (y < 3) { double py = y == 0 ? 2 : y == 1 ? s / 2 : s - 2; d.DrawLine(red, new(2, py), new(s - 2, py)); } else if (y == 3) { double c = (x0 + x1) / 2; d.DrawLine(red, new(c, 2), new(c, y0)); d.DrawLine(red, new(c, y1), new(c, s - 2)); } } }
sealed partial class InspectorPanel {
    static readonly string[] hn = ["Left", "Center", "Right", "Stretch"], vn = ["Top", "Middle", "Bottom", "Stretch"]; static bool withPivot, withPlace;
    static int HA(RectTransform r) => (r.anchorMin.x, r.anchorMax.x) switch { (0, 0) => 0, (.5f, .5f) => 1, (1, 1) => 2, (0, 1) => 3, _ => -1 }; static int VA(RectTransform r) => (r.anchorMin.y, r.anchorMax.y) switch { (1, 1) => 0, (.5f, .5f) => 1, (0, 0) => 2, (0, 1) => 3, _ => -1 };
    void Anchors(RectTransform[] all) { var p = new StackPanel { Margin = new(16, 4), Spacing = 6 }; Control top = null; Btn Opt(string n, Func<bool> get, Action flip) { Btn b = null; b = new Btn(get() ? "check" : "square", L.T(n), () => { flip(); Ui.Close(top); Anchors(all); }) { HorizontalAlignment = HorizontalAlignment.Left }; return b; } p.Children.Add(Opt("Set the pivot too", () => withPivot, () => withPivot = !withPivot)); p.Children.Add(Opt("Move it there too", () => withPlace, () => withPlace = !withPlace)); var g = new Grid { FlowDirection = FlowDirection.LeftToRight, ColumnDefinitions = new("Auto,Auto,Auto,Auto"), RowDefinitions = new("Auto,Auto,Auto,Auto"), HorizontalAlignment = HorizontalAlignment.Center }; for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) { int ax = x, ay = y; bool now = HA(all[0]) == x && VA(all[0]) == y; var b = new Btn(null, null, () => { Ui.Close(top); Act(L.T("Anchors"), () => { foreach (var r in all) Preset(r, ax, ay); }); main.View.Redraw(); }, tip: L.T(hn[x]) + (L.Rtl ? "، " : ", ") + L.T(vn[y]), back: now ? C.AccentSoft : null) { Child = new AnchorPic(x, y, now), Width = 54, Height = 54, Margin = new(x == 3 ? 10 : 2, y == 3 ? 10 : 2, 2, 2) }; Grid.SetColumn(b, x); Grid.SetRow(b, y); g.Children.Add(b); } p.Children.Add(g); top = Ui.Sheet(L.T("Anchors"), Ui.Scroll(p), [new Btn(null, L.T("Close"), () => Ui.Close(top))], width: 340); }
    static void Preset(RectTransform r, int x, int y) { var mn = new Vector2(x switch { 0 or 3 => 0, 1 => .5f, _ => 1 }, y switch { 0 => 1, 1 => .5f, _ => 0 }); var mx = new Vector2(x switch { 0 => 0, 1 => .5f, _ => 1 }, y switch { 0 or 3 => 1, 1 => .5f, _ => 0 }); if (withPivot) r.SetPivotInPlace(new(x == 3 ? .5f : mn.x, y == 3 ? .5f : mn.y)); r.SetAnchorsInPlace(mn, mx); if (withPlace) { var ap = r.anchoredPosition; var sd = r.sizeDelta; if (x == 3) { ap.x = 0; sd.x = 0; } else ap.x = 0; if (y == 3) { ap.y = 0; sd.y = 0; } else ap.y = 0; r.sizeDelta = sd; r.anchoredPosition = ap; } }
    /// The rows of a box: what they mean depends on how it is held.
    void RectRows(Panel into, RectTransform[] all) { var a = all[0]; int hx = HA(a), vy = VA(a); bool sx = a.anchorMin.x != a.anchorMax.x, sy = a.anchorMin.y != a.anchorMax.y; if (a.drivenBy is { } by && by != null && a.driven != 0) { var n = Ui.Text(L.F("Some values are set by {0}", Nice(by.GetType().Name)), 13, C.Dim); n.Margin = new(12, 2); into.Children.Add(n); } var row = new Grid { ColumnDefinitions = new("Auto,*"), ColumnSpacing = 10 }; row.Children.Add(new AnchorPic(hx, vy, true)); var tx = Ui.Text(L.T("Anchors") + ": " + (hx < 0 || vy < 0 ? L.T("Custom") : L.T(vn[vy]) + ", " + L.T(hn[hx])), 14); tx.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(tx, 1); row.Children.Add(tx); into.Children.Add(new Btn(null, null, () => Anchors(all), tip: L.T("Anchors"), back: C.Raised) { Child = row, Margin = new(10, 4), Padding = new(8, 4), HorizontalAlignment = HorizontalAlignment.Stretch });
        Control Num(string label, Func<RectTransform, float> get, Action<RectTransform, float> put, DrivenTransformProperties d) { var b = new NumBox(null, C.Dim, () => all.Any(r => MathF.Abs(get(r) - get(a)) > 1e-4f) ? null : get(a), v => { foreach (var r in all) put(r, (float)v); EditorState.Touch(); main.View.Redraw(); }, () => EditorState.Begin(label), EditorState.End) { IsEnabled = (a.driven & d) == 0 }; live.Add(b.Refresh); var s = new StackPanel(); var l = Ui.Text(L.T(label), 12.5, C.Dim); l.Margin = new(2, 2, 2, 0); s.Children.Add(l); s.Children.Add(b); b.Hook(l); l.Background = C.Clear; return s; } void Line(params Control[] c) { var g = new VecPanel { Margin = new(10, 0) }; foreach (var x in c) g.Children.Add(x); into.Children.Add(g); }
        Line(sx ? Num("Left", r => r.offsetMin.x, (r, v) => r.offsetMin = r.offsetMin with { x = v }, DrivenTransformProperties.AnchoredPositionX) : Num("Pos X", r => r.anchoredPosition.x, (r, v) => r.anchoredPosition = r.anchoredPosition with { x = v }, DrivenTransformProperties.AnchoredPositionX), sy ? Num("Top", r => -r.offsetMax.y, (r, v) => r.offsetMax = r.offsetMax with { y = -v }, DrivenTransformProperties.AnchoredPositionY) : Num("Pos Y", r => r.anchoredPosition.y, (r, v) => r.anchoredPosition = r.anchoredPosition with { y = v }, DrivenTransformProperties.AnchoredPositionY), Num("Pos Z", r => r.anchoredPosition3D.z, (r, v) => r.anchoredPosition3D = r.anchoredPosition3D with { z = v }, DrivenTransformProperties.AnchoredPositionZ));
        Line(sx ? Num("Right", r => -r.offsetMax.x, (r, v) => r.offsetMax = r.offsetMax with { x = -v }, DrivenTransformProperties.SizeDeltaX) : Num("Width", r => r.sizeDelta.x, (r, v) => r.sizeDelta = r.sizeDelta with { x = v }, DrivenTransformProperties.SizeDeltaX), sy ? Num("Bottom", r => r.offsetMin.y, (r, v) => r.offsetMin = r.offsetMin with { y = v }, DrivenTransformProperties.SizeDeltaY) : Num("Height", r => r.sizeDelta.y, (r, v) => r.sizeDelta = r.sizeDelta with { y = v }, DrivenTransformProperties.SizeDeltaY));
        Slot V(string n, Func<RectTransform, Vector2> get, Action<RectTransform, Vector2> put) => new(() => all.Select(r => (object)get(r)), (v, _) => { bool b0 = a.anchorMin.x != a.anchorMax.x, b1 = a.anchorMin.y != a.anchorMax.y; foreach (var r in all) put(r, (Vector2)v); EditorState.Touch(); main.View.Redraw(); if (b0 != (a.anchorMin.x != a.anchorMax.x) || b1 != (a.anchorMin.y != a.anchorMax.y)) Dispatcher.UIThread.Post(Build); }, typeof(Vector2), null, n); static Vector2 C01(Vector2 v) => new(Mathf.Clamp01(v.x), Mathf.Clamp01(v.y)); if ((a.driven & DrivenTransformProperties.Anchors) == 0) { into.Children.Add(Make(L.T("Anchor min"), V("Anchors", r => r.anchorMin, (r, v) => { v = C01(v); r.SetAnchorsInPlace(v, new(Math.Max(v.x, r.anchorMax.x), Math.Max(v.y, r.anchorMax.y))); }))); into.Children.Add(Make(L.T("Anchor max"), V("Anchors", r => r.anchorMax, (r, v) => { v = C01(v); r.SetAnchorsInPlace(new(Math.Min(v.x, r.anchorMin.x), Math.Min(v.y, r.anchorMin.y)), v); }))); } if ((a.driven & DrivenTransformProperties.Pivot) == 0) into.Children.Add(Make(L.T("Pivot"), V("Pivot", r => r.pivot, (r, v) => r.SetPivotInPlace(v)))); Fields(into, all, typeof(Transform), "Rect Transform", n => n != "localPosition"); }
    /// Rows that mean nothing with the other values as they are.
    /// An option that does nothing with the others as they are now, so it isn't shown.
    static bool Idle(object o, string f) => o != null && Field.Of(o.GetType()).FirstOrDefault(x => x.Name == f)?.Attributes.OfType<ShowIfAttribute>().Any(a => !a.Holds(o)) == true || o is not ParticleSystem.ShapeModule && Idle0(o, f);
    static int Shape(object o) { int h = Shape0(o); if (o != null) foreach (var f in Field.Of(o.GetType())) foreach (var a in f.Attributes.OfType<ShowIfAttribute>()) h = h * 31 + (a.Holds(o) ? 1 : 0); return h; }
    private static bool Idle0(object o, string f)
{
    if (!(o is Material material))
    {
        bool flag;
        if (!(o is Camera camera))
        {
            if (!(o is Light2D light2D))
            {
                if (!(o is ArticulationBody articulationBody))
                {
                    if (!(o is PanelSettings panelSettings))
                    {
                        if (!(o is PlayerInputManager playerInputManager))
                        {
                            if (!(o is Light light))
                            {
                                if (!(o is VisualEffect visualEffect))
                                {
                                    if (!(o is FlareElement flareElement))
                                    {
                                        if (!(o is Cloth cloth))
                                        {
                                            if (!(o is Canvas canvas))
                                            {
                                                if (!(o is CanvasScaler canvasScaler))
                                                {
                                                    if (!(o is Star3D.UI.Image image))
                                                    {
                                                        if (!(o is TMP_Text tMP_Text))
                                                        {
                                                            if (!(o is Text text))
                                                            {
                                                                if (!(o is Selectable selectable))
                                                                {
                                                                    if (!(o is GridLayoutGroup gridLayoutGroup))
                                                                    {
                                                                        if (!(o is ScrollRect scrollRect))
                                                                        {
                                                                            if (!(o is NavMeshObstacle navMeshObstacle))
                                                                            {
                                                                                if (!(o is NavMeshSurface navMeshSurface))
                                                                                {
                                                                                    if (!(o is VideoPlayer videoPlayer))
                                                                                    {
                                                                                        if (!(o is ProBuilderShape proBuilderShape))
                                                                                        {
                                                                                            if (!(o is ParticleSystem.ShapeModule { shapeType: var shapeType }))
                                                                                            {
                                                                                                if (o is Navigation navigation)
                                                                                                {
                                                                                                    if (!f.StartsWith("selectOn") || navigation.mode == Navigation.Mode.Explicit)
                                                                                                    {
                                                                                                        if (f == "wrapAround")
                                                                                                        {
                                                                                                            Navigation.Mode mode = navigation.mode;
                                                                                                            return mode == Navigation.Mode.None || mode == Navigation.Mode.Explicit;
                                                                                                        }
                                                                                                        return false;
                                                                                                    }
                                                                                                    return true;
                                                                                                }
                                                                                                return false;
                                                                                            }
                                                                                            switch (shapeType)
                                                                                            {
                                                                                            case ParticleSystemShapeType.Cone:
                                                                                            case ParticleSystemShapeType.Sphere:
                                                                                            case ParticleSystemShapeType.SphereShell:
                                                                                            case ParticleSystemShapeType.Hemisphere:
                                                                                            case ParticleSystemShapeType.Circle:
                                                                                                flag = true;
                                                                                                break;
                                                                                            default:
                                                                                                flag = false;
                                                                                                break;
                                                                                            }
                                                                                            switch (f)
                                                                                            {
                                                                                            case "mesh":
                                                                                            case "meshRenderer":
                                                                                            case "useMeshColors":
                                                                                                if (!shapeType.ToString().Contains("Mesh"))
                                                                                                {
                                                                                                    break;
                                                                                                }
                                                                                                goto default;
                                                                                            default:
                                                                                                if (!(f == "angle") || shapeType.ToString().Contains("Cone"))
                                                                                                {
                                                                                                    if (f == "length")
                                                                                                    {
                                                                                                        return !shapeType.ToString().Contains("Cone");
                                                                                                    }
                                                                                                    return false;
                                                                                                }
                                                                                                break;
                                                                                            }
                                                                                            return true;
                                                                                        }
                                                                                        return !ProBuilderShape.Uses(proBuilderShape.shape, f);
                                                                                    }
                                                                                    if ((!(f == "url") || videoPlayer.source == VideoSource.Url) && (!(f == "clip") || videoPlayer.source != VideoSource.Url) && (!(f == "targetTexture") || videoPlayer.renderMode == VideoRenderMode.RenderTexture))
                                                                                    {
                                                                                        if (f == "targetCamera" || f == "targetCameraAlpha")
                                                                                        {
                                                                                            VideoRenderMode renderMode = videoPlayer.renderMode;
                                                                                            if (renderMode != VideoRenderMode.CameraFarPlane && renderMode != VideoRenderMode.CameraNearPlane)
                                                                                            {
                                                                                                goto IL_1324;
                                                                                            }
                                                                                        }
                                                                                        if (f == "targetMaterialRenderer" || f == "targetMaterialProperty")
                                                                                        {
                                                                                            return videoPlayer.renderMode != VideoRenderMode.MaterialOverride;
                                                                                        }
                                                                                        return false;
                                                                                    }
                                                                                    goto IL_1324;
                                                                                }
                                                                                if (((!(f == "size") && !(f == "center")) || navMeshSurface.collectObjects == CollectObjects.Volume) && (!(f == "voxelSize") || navMeshSurface.overrideVoxelSize))
                                                                                {
                                                                                    if (f == "tileSize")
                                                                                    {
                                                                                        return !navMeshSurface.overrideTileSize;
                                                                                    }
                                                                                    return false;
                                                                                }
                                                                                return true;
                                                                            }
                                                                            if (!(f == ((navMeshObstacle.shape == NavMeshObstacleShape.Box) ? "radius" : "size")) && (!(f == "height") || navMeshObstacle.shape != NavMeshObstacleShape.Box))
                                                                            {
                                                                                switch (f)
                                                                                {
                                                                                case "carvingMoveThreshold":
                                                                                case "carvingTimeToStationary":
                                                                                case "carveOnlyStationary":
                                                                                    return !navMeshObstacle.carving;
                                                                                default:
                                                                                    return false;
                                                                                }
                                                                            }
                                                                            return true;
                                                                        }
                                                                        if ((!(f == "elasticity") || scrollRect.movementType == ScrollRect.MovementType.Elastic) && (!(f == "decelerationRate") || scrollRect.inertia) && (!f.StartsWith("horizontalScrollbar") || !(f != "horizontalScrollbar") || !(scrollRect.horizontalScrollbar == null)))
                                                                        {
                                                                            if (f.StartsWith("verticalScrollbar") && f != "verticalScrollbar")
                                                                            {
                                                                                return scrollRect.verticalScrollbar == null;
                                                                            }
                                                                            return false;
                                                                        }
                                                                        return true;
                                                                    }
                                                                    if (f == "constraintCount")
                                                                    {
                                                                        return gridLayoutGroup.constraint == GridLayoutGroup.Constraint.Flexible;
                                                                    }
                                                                    return false;
                                                                }
                                                                if ((!(f == "colors") || selectable.transition == Selectable.Transition.ColorTint) && (!(f == "spriteState") || selectable.transition == Selectable.Transition.SpriteSwap) && (!(f == "animationTriggers") || selectable.transition == Selectable.Transition.Animation))
                                                                {
                                                                    if (o is InputFieldBase inputFieldBase)
                                                                    {
                                                                        switch (f)
                                                                        {
                                                                        case "inputType":
                                                                        case "keyboardType":
                                                                        case "characterValidation":
                                                                            if (inputFieldBase.contentType != InputFieldBase.ContentType.Custom)
                                                                            {
                                                                                break;
                                                                            }
                                                                            goto default;
                                                                        default:
                                                                            if (f == "caretColor" && !inputFieldBase.customCaretColor)
                                                                            {
                                                                                break;
                                                                            }
                                                                            if (f == "asteriskChar")
                                                                            {
                                                                                InputFieldBase.ContentType contentType = inputFieldBase.contentType;
                                                                                if (contentType != InputFieldBase.ContentType.Password && contentType != InputFieldBase.ContentType.Pin)
                                                                                {
                                                                                    return contentType != InputFieldBase.ContentType.Custom;
                                                                                }
                                                                                return false;
                                                                            }
                                                                            return false;
                                                                        }
                                                                        return true;
                                                                    }
                                                                    return false;
                                                                }
                                                                return true;
                                                            }
                                                            if (f == "resizeTextMinSize" || f == "resizeTextMaxSize")
                                                            {
                                                                return !text.resizeTextForBestFit;
                                                            }
                                                            return false;
                                                        }
                                                        if (((!(f == "fontSizeMin") && !(f == "fontSizeMax")) || tMP_Text.enableAutoSizing) && (!(f == "colorGradient") || tMP_Text.enableVertexGradient))
                                                        {
                                                            if (f == "fontSize")
                                                            {
                                                                return tMP_Text.enableAutoSizing;
                                                            }
                                                            return false;
                                                        }
                                                        return true;
                                                    }
                                                    switch (f)
                                                    {
                                                    case "fillMethod":
                                                    case "fillAmount":
                                                        return image.type != Star3D.UI.Image.Type.Filled;
                                                    case "fillOrigin":
                                                        return image.type != Star3D.UI.Image.Type.Filled;
                                                    case "fillClockwise":
                                                        return image.type != Star3D.UI.Image.Type.Filled || image.fillMethod < Star3D.UI.Image.FillMethod.Radial90;
                                                    case "fillCenter":
                                                    case "pixelsPerUnitMultiplier":
                                                    {
                                                        Star3D.UI.Image.Type type = image.type;
                                                        return type != Star3D.UI.Image.Type.Sliced && type != Star3D.UI.Image.Type.Tiled;
                                                    }
                                                    case "preserveAspect":
                                                    {
                                                        Star3D.UI.Image.Type type = image.type;
                                                        return type == Star3D.UI.Image.Type.Sliced || type == Star3D.UI.Image.Type.Tiled;
                                                    }
                                                    case "useSpriteMesh":
                                                        return image.type != Star3D.UI.Image.Type.Simple;
                                                    default:
                                                        return false;
                                                    }
                                                }
                                                switch (f)
                                                {
                                                case "scaleFactor":
                                                    return canvasScaler.uiScaleMode != CanvasScaler.ScaleMode.ConstantPixelSize;
                                                case "referenceResolution":
                                                case "screenMatchMode":
                                                    return canvasScaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize;
                                                case "matchWidthOrHeight":
                                                    return canvasScaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize || canvasScaler.screenMatchMode != CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                                                case "physicalUnit":
                                                case "fallbackScreenDPI":
                                                case "defaultSpriteDPI":
                                                    return canvasScaler.uiScaleMode != CanvasScaler.ScaleMode.ConstantPhysicalSize;
                                                default:
                                                    return false;
                                                }
                                            }
                                            if ((!(f == "planeDistance") || canvas.renderMode == RenderMode.ScreenSpaceCamera) && (!(f == "worldCamera") || canvas.renderMode != RenderMode.ScreenSpaceOverlay) && (!(f == "pixelPerfect") || canvas.renderMode != RenderMode.WorldSpace))
                                            {
                                                if (f == "overrideSorting")
                                                {
                                                    return canvas.isRootCanvas;
                                                }
                                                return false;
                                            }
                                            return true;
                                        }
                                        if (f == "groundHeight")
                                        {
                                            return !cloth.ground;
                                        }
                                        return false;
                                    }
                                    if (f == "picture")
                                    {
                                        return flareElement.shape != FlareShape.Picture;
                                    }
                                    return false;
                                }
                                if (f is "own" or "materialsList" || visualEffect.visualEffectAsset == null && f is "initialEventName" or "startSeed" or "resetSeedOnPlay" || visualEffect.visualEffectAsset != null && f is not ("visualEffectAsset" or "initialEventName" or "startSeed" or "resetSeedOnPlay" or "sortingLayerID" or "sortingOrder" or "enabled")) return true;
                                if (((!(f == "groundHeight") && !(f == "bounce")) || visualEffect.ground) && ((!(f == "turbulenceSize") && !(f == "turbulenceSpeed")) || visualEffect.turbulence != 0f) && (!(f == "attraction") || !(visualEffect.attractor == null)) && (!(f == "ground") || !visualEffect.localSpace) && (!(f == "shapeSize") || visualEffect.shape != VfxShape.Point))
                                {
                                    if (!(f == "materialsList") && !(f == "shadowCastingMode"))
                                    {
                                        return f == "receiveShadows";
                                    }
                                    return true;
                                }
                                return true;
                            }
                            int num;
                            if ((!(f == "colorTemperature") || light.useColorTemperature) && (!(f == "bounceIntensity") || light.lightmapBakeType != LightmapBakeType.Realtime))
                            {
                                if (f == "renderMode")
                                {
                                    LightType type2 = light.type;
                                    num = ((type2 != LightType.Spot && type2 != LightType.Point) ? 1 : 0);
                                }
                                else
                                {
                                    num = 0;
                                }
                            }
                            else
                            {
                                num = 1;
                            }
                            flag = (byte)num != 0;
                            if (!flag)
                            {
                                bool flag2 = light.type >= LightType.Rectangle;
                                if (flag2)
                                {
                                    bool flag3;
                                    switch (f)
                                    {
                                    case "type":
                                    case "color":
                                    case "intensity":
                                    case "range":
                                    case "areaSize":
                                        flag3 = true;
                                        break;
                                    default:
                                        flag3 = false;
                                        break;
                                    }
                                    flag2 = !flag3;
                                }
                                flag = flag2;
                            }
                            if (!flag && (!(f == "areaSize") || light.type >= LightType.Rectangle) && ((!(f == "shadowBias") && !(f == "shadowNormalBias")) || light.shadows != LightShadows.None) && (!(f == "shadowNearPlane") || (light.shadows != LightShadows.None && light.type != LightType.Directional)) && (!(f == "range") || light.type != LightType.Directional) && ((!(f == "spotAngle") && !(f == "innerSpotAngle")) || light.type == LightType.Spot) && (!(f == "cookie") || light.type != LightType.Point) && (!(f == "cookieSize") || (light.type == LightType.Directional && !(light.cookie == null))) && (!(f == "drawHalo") || light.type != LightType.Directional) && (!(f == "haloSize") || (light.drawHalo && light.type != LightType.Directional)) && (!(f == "shadowStrength") || light.shadows != LightShadows.None))
                            {
                                if (f == "bakedShadowRadius")
                                {
                                    return light.lightmapBakeType == LightmapBakeType.Realtime;
                                }
                                return false;
                            }
                            return true;
                        }
                        if ((!(f == "joinAction") && !(f == "joinActions")) || playerInputManager.joinBehavior == PlayerJoinBehavior.JoinPlayersWhenJoinActionIsTriggered)
                        {
                            if (f == "splitScreenArea" || f == "maintainAspectRatioInSplitScreen")
                            {
                                return !playerInputManager.splitScreen;
                            }
                            return false;
                        }
                        return true;
                    }
                    if (f == "referenceResolution" || f == "match")
                    {
                        return panelSettings.scaleMode != PanelScaleMode.ScaleWithScreenSize;
                    }
                    return false;
                }
                if (articulationBody.isRootNow)
                {
                    switch (f)
                    {
                    case "mass":
                    case "useGravity":
                    case "immovable":
                    case "linearDamping":
                    case "angularDamping":
                    case "collisionDetectionMode":
                        flag = true;
                        break;
                    default:
                        flag = false;
                        break;
                    }
                    return !flag;
                }
                ArticulationJointType jointType = articulationBody.jointType;
                bool flag4 = jointType == ArticulationJointType.PrismaticJoint;
                bool flag5 = jointType == ArticulationJointType.RevoluteJoint;
                bool flag6 = jointType == ArticulationJointType.SphericalJoint;
                bool flag7 = articulationBody.linearLockX != ArticulationDofLock.LockedMotion || articulationBody.linearLockY != ArticulationDofLock.LockedMotion || articulationBody.linearLockZ != ArticulationDofLock.LockedMotion;
                switch (f)
                {
                case "immovable":
                    return true;
                case "parentAnchorPosition":
                case "parentAnchorRotation":
                    return articulationBody.matchAnchors;
                case "jointFriction":
                    return jointType == ArticulationJointType.FixedJoint;
                case "linearLockX":
                case "linearLockY":
                case "linearLockZ":
                    return !flag4;
                case "twistLock":
                    return !(flag5 | flag6);
                case "swingYLock":
                case "swingZLock":
                    return !flag6;
                case "xDrive":
                    return !flag5 && (!flag4 || (articulationBody.linearLockX == ArticulationDofLock.LockedMotion && flag7)) && (!flag6 || articulationBody.twistLock == ArticulationDofLock.LockedMotion);
                case "yDrive":
                    return (!flag4 || articulationBody.linearLockY == ArticulationDofLock.LockedMotion) && (!flag6 || articulationBody.swingYLock == ArticulationDofLock.LockedMotion);
                case "zDrive":
                    return (!flag4 || articulationBody.linearLockZ == ArticulationDofLock.LockedMotion) && (!flag6 || articulationBody.swingZLock == ArticulationDofLock.LockedMotion);
                default:
                    return false;
                }
            }
            switch (f)
            {
            case "pointLightInnerRadius":
            case "pointLightOuterRadius":
            case "pointLightInnerAngle":
            case "pointLightOuterAngle":
                return light2D.lightType != Light2D.LightType.Point;
            case "shapeLightParametricSides":
            case "shapeLightParametricRadius":
                return light2D.lightType != Light2D.LightType.Parametric;
            case "shapeLightFalloffSize":
            {
                Light2D.LightType lightType = light2D.lightType;
                return lightType != Light2D.LightType.Parametric && lightType != Light2D.LightType.Freeform;
            }
            case "shapePath":
                return light2D.lightType != Light2D.LightType.Freeform;
            case "lightCookieSprite":
                return light2D.lightType != Light2D.LightType.Sprite;
            case "volumetricEnabled":
            case "shadowIntensity":
            case "volumeIntensity":
            case "falloffIntensity":
            case "shadowsEnabled":
                return light2D.lightType == Light2D.LightType.Global;
            default:
                return false;
            }
        }
        switch (f)
        {
        case "focalLength":
        case "sensorSize":
        case "lensShift":
        case "gateFit":
            flag = true;
            break;
        default:
            flag = false;
            break;
        }
        if ((!flag || camera.usePhysicalProperties) && (!(f == "fieldOfView") || (!camera.orthographic && !camera.usePhysicalProperties)) && (!(f == "usePhysicalProperties") || !camera.orthographic) && (!(f == "orthographicSize") || camera.orthographic))
        {
            if (f == "transparencySortAxis")
            {
                return camera.transparencySortMode != TransparencySortMode.CustomAxis;
            }
            return false;
        }
        return true;
    }
    return f switch
    {
        "cutoff" => material.surface != SurfaceType.Cutout, 
        "heightScale" => material.heightMap == null, 
        "detailNormalScale" => material.detailNormalMap == null, 
        "detailTiling" => material.detailAlbedoMap == null && material.detailNormalMap == null, 
        "clearCoatSmoothness" => material.clearCoat <= 0f, 
        "subsurfaceColor" => material.subsurface <= 0f, 
        "normalScale" => material.normalMap == null, 
        _ => false, 
    };
    IL_1324:
    return true;
}
    static bool Between(Slot v) => v.F?.Name is "range" or "speedRange" or "Range";
    static int Shape0(object o) { if (o is Light l0) return HashCode.Combine(l0.type, l0.shadows, l0.cookie != null, l0.drawHalo, l0.lightmapBakeType); if (o is VisualEffect v0) return HashCode.Combine(v0.ground, v0.turbulence == 0, v0.attractor != null, v0.localSpace, v0.shape == VfxShape.Point, v0.rate * v0.lifetime.y > v0.capacity * 1.05f); if (o is LensFlare f0) return f0.elements.Aggregate(f0.elements.Count, (h, e) => h * 7 + (int)e.shape); if (o is Cloth c0) return c0.ground ? 1 : 0; if (o is DecalProjector d0) return d0.material == null ? 0 : 1; if (o is ParticleSystem ps0) return Shape(ps0.shape); if (o is not (Star3D.EventSystems.UIBehaviour or Canvas or Navigation or Star3D.AI.NavMeshObstacle or NavMeshSurface or Star3D.Video.VideoPlayer or ProBuilder.ProBuilderShape or ParticleSystem.ShapeModule)) return 0; int h = 17; foreach (var f in Field.Of(o.GetType())) h = h * 31 + (Idle(o, f.Name) ? 1 : 0); if (o is Selectable s) h = h * 31 + Shape(s.navigation); return h; }
    /// Left, middle and right as buttons.
    Control Align(string label, Slot v) { bool tm = v.Type == typeof(TextAlignmentOptions); (int, int) Now() { int n = Convert.ToInt32(v.Get); if (!tm) return (n % 3, n / 3); int h = (n & 255) switch { 2 => 1, 4 => 2, 8 => 3, 16 => 4, _ => 0 }, w = (n >> 8) switch { 1 => 0, 4 => 2, 8 => 3, _ => 1 }; return (h, w); } void Put(int h, int w) => v.Set(tm ? (object)(TextAlignmentOptions)((1 << h) | (w switch { 0 => 256, 1 => 512, 2 => 1024, _ => 2048 })) : (TextAnchor)(w * 3 + h)); var p = new WrapPanel { FlowDirection = FlowDirection.LeftToRight, ItemSpacing = 2, LineSpacing = 2 }; void Set((string icon, string n)[] l, bool hor) { var g = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 0, 8, 0) }; for (int i = 0; i < l.Length; i++) { int k = i; var b = new Btn(l[i].icon, null, () => { var (h, w) = Now(); if (hor) Put(k, w); else Put(h, k); foreach (var a in live.ToArray()) a(); }, tip: L.T(l[i].n)); live.Add(() => { var (h, w) = Now(); b.Selected = (hor ? h : w) == k; }); var (h0, w0) = Now(); b.Selected = (hor ? h0 : w0) == k; g.Children.Add(b); } p.Children.Add(g); } Set(tm ? [("align-left", "Left"), ("align-center", "Center"), ("align-right", "Right"), ("align-justify", "Justified")] : [("align-left", "Left"), ("align-center", "Center"), ("align-right", "Right")], true); Set([("arrow-up-to-line", "Top"), ("fold-vertical", "Middle"), ("arrow-down-to-line", "Bottom")], false); return new Row(Ui.Text(label, 14, C.Dim), p, 210 * Math.Min(S.Scale, 1.4)); }
    /// The calls an event makes, as rows.
    Control EventRows(string label, Slot v) { var ev = (UnityEventBase)v.Get; var box = new StackPanel(); string key = "ev:" + label; bool open = !folded.Contains(key); var h = new Btn(open ? "chevron-down" : "chevron-right", label + (ev.ArgumentTypes.Length > 0 ? $" ({string.Join(", ", ev.ArgumentTypes.Select(TypeName))})" : "") + $": {ev.calls.Count}", () => { if (!folded.Remove(key)) folded.Add(key); Build(); }) { HorizontalAlignment = HorizontalAlignment.Stretch, Quiet = true }; ((Panel)h.Child).HorizontalAlignment = HorizontalAlignment.Left; box.Children.Add(h); if (!open) return box; if (EditorState.Selection.Length > 1) { var t = Ui.Text(L.T("Select one object to edit its events"), 13, C.Dim); t.Margin = new(14, 4); box.Children.Add(t); return box; } void Do(Action a) { EditorState.Do(label, a); v.Saved?.Invoke(); Build(); }
        for (int i = 0; i < ev.calls.Count; i++) { int k = i; var c = ev.calls[i]; var card = new StackPanel { Margin = new(0, 4) }; var top = new Grid { ColumnDefinitions = new("*,Auto") }; top.Children.Add(Pick(() => c.target == null ? L.T("Choose an object") : c.target.name, b => Picker.Object(typeof(GameObject), c.target is Component cc ? cc.gameObject : c.target, o => Do(() => { c.target = o; c.method = ""; })))); Btn more = null; more = new Btn("ellipsis-vertical", null, () => Ui.Menu(more, [new(L.T("Runs in the game"), () => Do(() => c.state = UnityEventCallState.RuntimeOnly), null, c.state == UnityEventCallState.RuntimeOnly), new(L.T("Runs in the editor too"), () => Do(() => c.state = UnityEventCallState.EditorAndRuntime), null, c.state == UnityEventCallState.EditorAndRuntime), new(L.T("Off"), () => Do(() => c.state = UnityEventCallState.Off), null, c.state == UnityEventCallState.Off), null, new(L.T("Move up"), () => Do(() => (ev.calls[k - 1], ev.calls[k]) = (ev.calls[k], ev.calls[k - 1])), "chevron-up", Off: k == 0), new(L.T("Move down"), () => Do(() => (ev.calls[k + 1], ev.calls[k]) = (ev.calls[k], ev.calls[k + 1])), "chevron-down", Off: k == ev.calls.Count - 1), new(L.T("Delete"), () => Do(() => ev.calls.RemoveAt(k)), "trash-2", Danger: true)]), tip: L.T("Actions")); Grid.SetColumn(more, 1); top.Children.Add(more); card.Children.Add(top); if (c.target != null) { var m = Pick(() => c.method == "" ? L.T("Choose what to call") : Nice(c.target.GetType().Name) + ": " + Nice(Bare(c.method)) + (c.mode == PersistentListenerMode.EventDefined && ev.ArgumentTypes.Length > 0 ? " (" + L.T("sent value") + ")" : ""), _ => Methods(ev, c, Do)); m.Margin = new(0, 4, 0, 0); m.HorizontalAlignment = HorizontalAlignment.Left; card.Children.Add(m); if (c.method != "" && c.Find(ev.ArgumentTypes) == null) { var w = Ui.Text(L.T("This method no longer exists"), 13, C.Warn); w.Margin = new(4, 2); card.Children.Add(w); } }
            Slot A(string f, Type t) { var fi = typeof(PersistentCall).GetField(f); return new Slot(() => [fi.GetValue(c)], (x, _) => { fi.SetValue(c, x); EditorState.Touch(); }, t, null, label) { Saved = v.Saved }; } if (c.method != "") switch (c.mode) { case PersistentListenerMode.Int: card.Children.Add(Make(L.T("Value"), A("intArgument", typeof(int)))); break; case PersistentListenerMode.Float: card.Children.Add(Make(L.T("Value"), A("floatArgument", typeof(float)))); break; case PersistentListenerMode.String: card.Children.Add(Make(L.T("Value"), A("stringArgument", typeof(string)))); break; case PersistentListenerMode.Bool: card.Children.Add(Make(L.T("Value"), A("boolArgument", typeof(bool)))); break; case PersistentListenerMode.Object: { var pt = c.Find(ev.ArgumentTypes)?.GetParameters()[0].ParameterType ?? typeof(Object); card.Children.Add(Make(L.T("Value"), A("objectArgument", pt))); break; } }
            box.Children.Add(new Border { Child = card, Background = C.Field, CornerRadius = new(8), Padding = new(8, 2), Margin = new(10, 3), Opacity = c.state == UnityEventCallState.Off ? .6 : 1 }); }
        box.Children.Add(new Btn("plus", L.T("Add a call"), () => Do(() => ev.calls.Add(new() { mode = ev.ArgumentTypes.Length > 0 ? PersistentListenerMode.EventDefined : PersistentListenerMode.Void })), back: C.Raised) { Margin = new(10, 4), HorizontalAlignment = HorizontalAlignment.Left }); return box; }
    static string TypeName(Type t) => t == typeof(float) ? "float" : t == typeof(int) ? "int" : t == typeof(bool) ? "bool" : t == typeof(string) ? "string" : t.Name; static string Bare(string m) => m.StartsWith("set_") ? m[4..] : m;
    void Methods(UnityEventBase ev, PersistentCall c, Action<Action> run) { var g = c.target as GameObject ?? (c.target as Component)?.gameObject; var on = new List<Object>(); if (g != null) { on.Add(g); on.AddRange(g.GetComponents<Component>().Where(x => x is not MissingScript)); } else on.Add(c.target); on = on.OrderBy(o => o is MonoBehaviour && o.GetType().Assembly != typeof(GameObject).Assembly ? 0 : 1).ToList(); var l = new List<(string, string, string, Action)> { (L.T("None"), "", "x", () => run(() => c.method = "")) }; foreach (var o in on) { var t = o.GetType(); var seen = new HashSet<string>(); foreach (var m in t.GetMethods(BindingFlags.Instance | BindingFlags.Public).OrderBy(m => m.DeclaringType == t ? 0 : 1).ThenBy(m => Bare(m.Name))) { if (m.ReturnType != typeof(void) || m.IsGenericMethodDefinition || m.DeclaringType == typeof(object) || m.Name.StartsWith("add_") || m.Name.StartsWith("remove_")) continue; var p = m.GetParameters(); var ar = ev.ArgumentTypes; bool dyn = ar.Length > 0 && p.Length == ar.Length && p.Zip(ar).All(x => x.First.ParameterType.IsAssignableFrom(x.Second)); void Put(PersistentListenerMode mode, string tail) { if (!seen.Add(m.Name + mode)) return; l.Add((Nice(Bare(m.Name)) + tail, Nice(t.Name), m.Name.StartsWith("set_") ? "sliders-horizontal" : "code", () => run(() => { c.target = o; c.method = m.Name; c.mode = mode; }))); } if (dyn) Put(PersistentListenerMode.EventDefined, " (" + L.T("sent value") + ")"); if (p.Length == 0) Put(PersistentListenerMode.Void, ""); else if (p.Length == 1) { var q = p[0].ParameterType; var mode = q == typeof(int) ? PersistentListenerMode.Int : q == typeof(float) ? PersistentListenerMode.Float : q == typeof(string) ? PersistentListenerMode.String : q == typeof(bool) ? PersistentListenerMode.Bool : typeof(Object).IsAssignableFrom(q) ? PersistentListenerMode.Object : PersistentListenerMode.EventDefined; if (mode != PersistentListenerMode.EventDefined) Put(mode, $" ({TypeName(q)})"); } } } Picker.List(L.T("Choose what to call"), l); }
}
