using System;
namespace Star3D;
[Flags] public enum DrivenTransformProperties { None = 0, AnchoredPositionX = 2, AnchoredPositionY = 4, AnchoredPositionZ = 8, Rotation = 16, ScaleX = 32, ScaleY = 64, ScaleZ = 128, AnchorMinX = 256, AnchorMinY = 512, AnchorMaxX = 1024, AnchorMaxY = 2048, SizeDeltaX = 4096, SizeDeltaY = 8192, PivotX = 16384, PivotY = 32768, AnchoredPosition = 6, AnchoredPosition3D = 14, Scale = 224, AnchorMin = 768, AnchorMax = 3072, Anchors = 3840, SizeDelta = 12288, Pivot = 49152, All = -1 }
/// Remembers which values of which boxes a layout decides.
public struct DrivenRectTransformTracker { List<RectTransform> l; public void Add(Object driver, RectTransform t, DrivenTransformProperties p) { (l ??= new()).Add(t); if (!ReferenceEquals(t.drivenBy, driver)) t.driven = 0; t.driven |= p; t.drivenBy = driver; } public void Clear() { if (l != null) foreach (var t in l) { t.driven = 0; t.drivenBy = null; } l?.Clear(); } }
/// Place and size of a box on a canvas, held to its parent by anchors.
public sealed partial class RectTransform : Transform {
    public enum Edge { Left, Right, Top, Bottom } public enum Axis { Horizontal, Vertical } Vector2 amin = new(.5f, .5f), amax = new(.5f, .5f), pv = new(.5f, .5f), sd = new(100, 100), ap, size = new(100, 100); float z; bool busy; internal DrivenTransformProperties driven; internal Object drivenBy; public delegate void ReapplyDrivenProperties(RectTransform t); public static event ReapplyDrivenProperties reapplyDrivenProperties;
    [Show] public Vector2 anchorMin { get => amin; set { if (amin == value) return; amin = value; Refresh(); } } [Show] public Vector2 anchorMax { get => amax; set { if (amax == value) return; amax = value; Refresh(); } } [Show] public Vector2 pivot { get => pv; set { if (pv == value) return; pv = value; Refresh(true); } } [Show] public Vector2 sizeDelta { get => sd; set { if (sd == value) return; sd = value; Refresh(); } } [Show] public Vector3 anchoredPosition3D { get => new(ap.x, ap.y, z); set { ap = value; z = value.z; Refresh(); } } public Vector2 anchoredPosition { get => ap; set { if (ap == value) return; ap = value; Refresh(); } }
    public Rect rect => new(-pv.x * size.x, -pv.y * size.y, size.x, size.y); internal override Vector2 Box => size; Rect Around => parentRaw is RectTransform p ? p.rect : default; Vector2 Mark(Rect p) { var a = amin + (amax - amin) * pv; return new(p.x + p.width * a.x, p.y + p.height * a.y); }
    public Vector2 offsetMin { get => ap - sd * pv; set { var d = value - offsetMin; sd -= d; ap += d * (Vector2.one - pv); Refresh(); } } public Vector2 offsetMax { get => ap + sd * (Vector2.one - pv); set { var d = value - offsetMax; sd += d; ap += d * pv; Refresh(); } }
    /// Works the place and size out from the anchors, for this box and everything whose size hangs on it.
    internal void Refresh(bool turned = false) { if (busy) return; busy = true; var p = Around; var m = Mark(p); var n = new Vector2(p.width * (amax.x - amin.x) + sd.x, p.height * (amax.y - amin.y) + sd.y); bool other = MathF.Abs(n.x - size.x) > 1e-4f || MathF.Abs(n.y - size.y) > 1e-4f || turned; size = n; PlaceRaw(new(m.x + ap.x, m.y + ap.y, z)); busy = false; if (!other) return; foreach (var k in kids.ToArray()) (k as RectTransform)?.Refresh(); if (gameObject is null) return; foreach (var c in gameObject.parts.ToArray()) (c as EventSystems.UIBehaviour)?.Resized(); }
    internal override void Moved() { if (busy) return; var m = Mark(Around); var l = localPosition; ap = new(l.x - m.x, l.y - m.y); z = l.z; } internal override void Loaded() { base.Loaded(); Refresh(); }
    internal override void Reparented(bool keep, Vector2 was) { if (keep) { if (!Runtime.isPlaying && parentRaw is RectTransform && (amin != amax)) { var p = Around; sd = new(was.x - p.width * (amax.x - amin.x), was.y - p.height * (amax.y - amin.y)); } Moved(); } Refresh(); }
    public void SetSizeWithCurrentAnchors(Axis a, float v) { var p = Around; if (a == Axis.Horizontal) sizeDelta = new(v - p.width * (amax.x - amin.x), sd.y); else sizeDelta = new(sd.x, v - p.height * (amax.y - amin.y)); }
    public void SetInsetAndSizeFromParentEdge(Edge e, float inset, float s) { int i = e is Edge.Top or Edge.Bottom ? 1 : 0; bool end = e is Edge.Top or Edge.Right; float a = end ? 1 : 0; var mn = amin; var mx = amax; mn[i] = mx[i] = a; amin = mn; amax = mx; var q = sd; q[i] = s; sd = q; var o = ap; o[i] = end ? -inset - s * (1 - pv[i]) : inset + s * pv[i]; ap = o; Refresh(); }
    public void GetLocalCorners(Vector3[] c) { var r = rect; c[0] = new(r.x, r.y); c[1] = new(r.x, r.yMax); c[2] = new(r.xMax, r.yMax); c[3] = new(r.xMax, r.y); } public void GetWorldCorners(Vector3[] c) { GetLocalCorners(c); var m = localToWorldMatrix; for (int i = 0; i < 4; i++) c[i] = m.MultiplyPoint3x4(c[i]); } public void ForceUpdateRectTransforms() => Refresh(true); internal static void Reapply(RectTransform t) => reapplyDrivenProperties?.Invoke(t);
    /// Moves the pivot or the anchors and leaves the box where it is.
    public void SetPivotInPlace(Vector2 p) { var d = p - pv; var s = localScale; var w = localRotation * new Vector3(d.x * size.x * s.x, d.y * size.y * s.y); pv = p; ap += (Vector2)w; Refresh(true); } public void SetAnchorsInPlace(Vector2 mn, Vector2 mx) { var p = Around; var l = (Vector2)localPosition; var s = size; amin = mn; amax = mx; sd = new(s.x - p.width * (mx.x - mn.x), s.y - p.height * (mx.y - mn.y)); ap = l - Mark(p); Refresh(); }
}
public static class RectTransformUtility {
    public static Ray ScreenPointToRay(Camera c, Vector2 p) => c != null ? c.ScreenPointToRay(p) : new Ray { origin = new(p.x, p.y, -100), direction = Vector3.forward };
    public static bool ScreenPointToWorldPointInRectangle(RectTransform r, Vector2 p, Camera c, out Vector3 w) { w = default; var ray = ScreenPointToRay(c, p); var n = r.rotation * Vector3.back; float d = Vector3.Dot(n, ray.direction); if (MathF.Abs(d) < 1e-6f) return false; float t = Vector3.Dot(n, r.position - ray.origin) / d; if (t < 0 && c != null) return false; w = ray.origin + ray.direction * t; return true; }
    public static bool ScreenPointToLocalPointInRectangle(RectTransform r, Vector2 p, Camera c, out Vector2 l) { l = default; if (!ScreenPointToWorldPointInRectangle(r, p, c, out var w)) return false; l = r.InverseTransformPoint(w); return true; }
    public static bool RectangleContainsScreenPoint(RectTransform r, Vector2 p, Camera c = null) => RectangleContainsScreenPoint(r, p, c, default); /// The offset makes the box smaller: left, bottom, right, top.
    public static bool RectangleContainsScreenPoint(RectTransform r, Vector2 p, Camera c, Vector4 o) { if (!ScreenPointToLocalPointInRectangle(r, p, c, out var l)) return false; var b = r.rect; return l.x >= b.x + o.x && l.y >= b.y + o.y && l.x < b.xMax - o.z && l.y < b.yMax - o.w; }
    public static Vector2 WorldToScreenPoint(Camera c, Vector3 w) => c == null ? new(w.x, w.y) : (Vector2)c.WorldToScreenPoint(w);
    public static Bounds CalculateRelativeRectTransformBounds(Transform root, Transform child) { Vector3 lo = Vector3.one * float.MaxValue, hi = -lo; bool any = false; var c = new Vector3[4]; var inv = root.worldToLocalMatrix; foreach (var r in child.gameObject.GetComponentsInChildren<RectTransform>()) { r.GetWorldCorners(c); foreach (var x in c) { var q = inv.MultiplyPoint3x4(x); lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q); any = true; } } var b = new Bounds(); if (any) b.SetMinMax(lo, hi); return b; } public static Bounds CalculateRelativeRectTransformBounds(Transform t) => CalculateRelativeRectTransformBounds(t, t);
    public static void FlipLayoutOnAxis(RectTransform r, int axis, bool keepPos, bool deep) { if (r == null) return; if (deep) foreach (var k in r.kids.ToArray()) if (k is RectTransform q) FlipLayoutOnAxis(q, axis, false, true); var p = r.pivot; p[axis] = 1 - p[axis]; r.pivot = p; if (keepPos) return; var a = r.anchoredPosition; a[axis] = -a[axis]; r.anchoredPosition = a; var mn = r.anchorMin; var mx = r.anchorMax; (mn[axis], mx[axis]) = (1 - mx[axis], 1 - mn[axis]); r.anchorMin = mn; r.anchorMax = mx; }

    public static Vector2 PixelAdjustPoint(Vector2 p, Transform t, Canvas c)
    {
        Vector2 vector = t.localToWorldMatrix.MultiplyPoint3x4(p);
        vector = new Vector2(Mathf.Round(vector.x), Mathf.Round(vector.y));
        return t.InverseTransformPoint(new Vector3(vector.x, vector.y, t.position.z));
    }

    public static Rect PixelAdjustRect(RectTransform r, Canvas c)
    {
        Vector2 vector = PixelAdjustPoint(r.rect.min, r, c);
        Vector2 vector2 = PixelAdjustPoint(r.rect.max, r, c);
        return new Rect(vector.x, vector.y, vector2.x - vector.x, vector2.y - vector.y);
    }

    private static Vector2 Flip(Vector2 v)
    {
        return new Vector2(v.y, v.x);
    }

    public static void FlipLayoutAxes(RectTransform r, bool keepPositioning, bool recursive)
    {
        if (recursive)
        {
            for (int i = 0; i < r.childCount; i++)
            {
                if (r.GetChild(i) is RectTransform r2)
                {
                    FlipLayoutAxes(r2, keepPositioning: false, recursive: true);
                }
            }
        }
        r.pivot = Flip(r.pivot);
        r.sizeDelta = Flip(r.sizeDelta);
        if (!keepPositioning)
        {
            r.anchoredPosition = Flip(r.anchoredPosition);
            Vector2 anchorMin = Flip(r.anchorMin);
            Vector2 anchorMax = Flip(r.anchorMax);
            r.anchorMin = anchorMin;
            r.anchorMax = anchorMax;
        }
    }
}
