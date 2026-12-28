using System.Runtime.CompilerServices; using System; using System.Collections.Generic; using System.Linq; using System.Runtime.InteropServices;
namespace Star3D;
public enum ForceMode { Force = 0, Impulse = 1, VelocityChange = 2, Acceleration = 5 }
public enum QueryTriggerInteraction { UseGlobal, Ignore, Collide }
public enum PhysicsMaterialCombine { Average, Multiply, Minimum, Maximum }
/// Friction and bounce of a surface, stored in a .physicMaterial file.
public class PhysicsMaterial : Asset {
    [Min(0)] public float dynamicFriction = .6f; [Min(0)] public float staticFriction = .6f; [Range(0, 1)] public float bounciness; public PhysicsMaterialCombine frictionCombine, bounceCombine;
    public PhysicsMaterial() { } public PhysicsMaterial(string n) => name = n; nint ptr; (float, float, float, PhysicsMaterialCombine, PhysicsMaterialCombine) sent; static PhysicsMaterial plain; internal static PhysicsMaterial Plain => plain ??= new("Default");
    static int Mode(PhysicsMaterialCombine c) => c switch { PhysicsMaterialCombine.Multiply => 2, PhysicsMaterialCombine.Minimum => 1, PhysicsMaterialCombine.Maximum => 3, _ => 0 };
    internal nint Ptr { get { var now = (staticFriction, dynamicFriction, bounciness, frictionCombine, bounceCombine); float s = Mathf.Max(0, staticFriction), d = Mathf.Max(0, dynamicFriction), b = Mathf.Clamp01(bounciness); if (ptr == 0) ptr = Px.px_material(s, d, b, Mode(frictionCombine), Mode(bounceCombine)); else if (now != sent) Px.px_material_set(ptr, s, d, b, Mode(frictionCombine), Mode(bounceCombine)); sent = now; return ptr; } }
}
public partial struct RaycastHit {
    internal ulong id; public Vector3 point { get; set; } public Vector3 normal { get; set; } public float distance { get; set; } public int triangleIndex { get; internal set; } internal float u, v; public Vector3 barycentricCoordinate => new(1 - u - v, u, v);
    public readonly Collider collider => World.Col(id); public readonly int colliderInstanceID => (int)id; public readonly Rigidbody rigidbody => collider?.attachedRigidbody; public readonly Transform transform => collider is { } c && c != null ? c.attachedRigidbody is { } r && r != null ? r.transform : c.transform : null;
    public readonly Vector2 textureCoord { get { if (collider is not MeshCollider { sharedMesh: { } m } || triangleIndex < 0) return default; var t = m.triangles; var q = m.rawUv; int i = triangleIndex * 3; if (i + 2 >= t.Length || q.Length == 0) return default; return q[t[i]] * (1 - u - v) + q[t[i + 1]] * u + q[t[i + 2]] * v; } }
    internal RaycastHit(in Px.Hit h) { id = h.id; point = h.p; normal = h.n; distance = h.d; triangleIndex = h.face; u = h.u; v = h.v; }

    public Vector2 textureCoord2
    {
        get
        {
            if (!(collider is MeshCollider { sharedMesh: { } sharedMesh }) || sharedMesh.rawUv2.Length != sharedMesh.vertexCount || triangleIndex < 0)
            {
                return default;
            }
            int[] triangles = sharedMesh.triangles;
            int num = triangleIndex * 3;
            if (num + 2 >= triangles.Length)
            {
                return default;
            }
            Vector3 vector = barycentricCoordinate;
            Vector2[] uv = sharedMesh.rawUv2;
            return uv[triangles[num]] * vector.x + uv[triangles[num + 1]] * vector.y + uv[triangles[num + 2]] * vector.z;
        }
    }

    public readonly ArticulationBody articulationBody => collider?.attachedArticulationBody;
}
public struct ContactPoint { public Vector3 point { get; internal set; } public Vector3 normal { get; internal set; } public Vector3 impulse { get; internal set; } public float separation { get; internal set; } public Collider thisCollider { get; internal set; } public Collider otherCollider { get; internal set; } }
public class Collision {
    public Collider collider { get; internal set; } public Rigidbody rigidbody => collider?.attachedRigidbody; public Transform transform => rigidbody is { } r && r != null ? r.transform : collider?.transform; public GameObject gameObject => transform?.gameObject; public Vector3 relativeVelocity { get; internal set; } public Vector3 impulse { get; internal set; } internal ContactPoint[] points = [];
    public ContactPoint[] contacts => (ContactPoint[])points.Clone(); public int contactCount => points.Length; public ContactPoint GetContact(int i) => points[i]; public int GetContacts(ContactPoint[] o) { int n = Math.Min(o.Length, points.Length); Array.Copy(points, o, n); return n; } public int GetContacts(List<ContactPoint> o) { o.Clear(); o.AddRange(points); return points.Length; }

    public Component body
    {
        get
        {
            Rigidbody rigidbody = this.rigidbody;
            if ((object)rigidbody == null || !(rigidbody != null))
            {
                ArticulationBody articulationBody = this.articulationBody;
                if ((object)articulationBody == null)
                {
                    return collider;
                }
                return articulationBody;
            }
            return rigidbody;
        }
    }

    public ArticulationBody articulationBody => collider?.attachedArticulationBody;
}
/// Everything the simulation holds, and the traffic between it and the scene.
static unsafe class World {
    static bool? have; internal static bool open; static readonly Dictionary<int, Collider> cols = new(); internal static readonly Dictionary<int, Rigidbody> bodies = new(); internal static readonly Dictionary<int, Joint> joints = new(); internal static readonly List<Collider> tracked = new(); internal static readonly List<WheelCollider> wheels = new();
    static readonly HashSet<(int, int)> touching = new(), inside = new(); static readonly List<Rigidbody> smooth = new(); static readonly HashSet<GameObject> listeners = new();
    /// False when the library is missing, so a scene still opens and plays without physics.
    internal static bool Have { get { if (have is { } h) return h; try { have = Px.px_init(0) == 1; } catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException) { have = false; Debug.LogError("The physics library could not be loaded: " + e.Message); } return have.Value; } }
    internal static Collider Col(ulong id) => cols.GetValueOrDefault((int)id);
    internal static void Start()
{
    if (!Have)
    {
        return;
    }
    Px.px_open(Physics.gravity, Physics.bounceThreshold);
    open = true;
    Physics.PushLayers();
    GameObject[] array = (from g in SceneManager.All()
        where g.activeInHierarchy
        select g).ToArray();
    GameObject[] array2 = array;
    for (int num = 0; num < array2.Length; num++)
    {
        Component[] array3 = array2[num].parts.ToArray();
        foreach (Component component in array3)
        {
            if (component is Rigidbody rigidbody && component.entered)
            {
                rigidbody.Enter();
            }
            else if (component is ArticulationBody articulationBody && component.entered)
            {
                articulationBody.Enter();
            }
        }
    }
    array2 = array;
    for (int num = 0; num < array2.Length; num++)
    {
        Component[] array3 = array2[num].parts.ToArray();
        foreach (Component component2 in array3)
        {
            if (component2 is Collider collider && component2.entered)
            {
                collider.Enter();
            }
        }
    }
    array2 = array;
    for (int num = 0; num < array2.Length; num++)
    {
        Component[] array3 = array2[num].parts.ToArray();
        foreach (Component component3 in array3)
        {
            if (component3 is Joint joint && component3.entered)
            {
                joint.Enter();
            }
        }
    }
}
    internal static void Stop()
{
    if (!open)
    {
        return;
    }
    open = false;
    Collider[] array = cols.Values.ToArray();
    for (int i = 0; i < array.Length; i++)
    {
        array[i].Drop();
    }
    Rigidbody[] array2 = bodies.Values.ToArray();
    for (int i = 0; i < array2.Length; i++)
    {
        array2[i].ptr = 0;
    }
    ArticulationBody[] array3 = links.Values.ToArray();
    for (int i = 0; i < array3.Length; i++)
    {
        array3[i].Lost();
    }
    links.Clear();
    foreach (Joint value in joints.Values)
    {
        value.ptr = 0;
    }
    cols.Clear();
    bodies.Clear();
    joints.Clear();
    tracked.Clear();
    wheels.Clear();
    over = (held = null);
    touching.Clear();
    inside.Clear();
    smooth.Clear();
    listeners.Clear();
    Px.px_close();
}
    internal static void Add(Collider c) { cols[c.GetInstanceID()] = c; tracked.Add(c); }
    internal static void Gone(Collider c) { int i = c.GetInstanceID(); if (!cols.Remove(i)) return; tracked.Remove(c); touching.RemoveWhere(p => p.Item1 == i || p.Item2 == i); inside.RemoveWhere(p => p.Item1 == i || p.Item2 == i); }
    static readonly string[] names = ["OnCollisionEnter", "OnCollisionStay", "OnCollisionExit"]; internal static bool Listens(GameObject g) => g != null && listeners.Contains(g);
    internal static void Awoke(MonoBehaviour m, ScriptInfo i) { if (!i.methods.Keys.Any(names.Contains) || !listeners.Add(m.gameObject) || !open) return; foreach (var c in tracked.ToArray()) if (c.gameObject == m.gameObject || c.attachedRigidbody is { } r && r != null && r.gameObject == m.gameObject) c.Refilter(); }
    internal static void Clear() => listeners.Clear();
    internal static void Sync()
{
    if (!open)
    {
        return;
    }
    foreach (Rigidbody value in bodies.Values)
    {
        value.Pull();
    }
    if (links.Count > 0)
    {
        ArticulationBody[] array = links.Values.ToArray();
        for (int i = 0; i < array.Length; i++)
        {
            array[i].Pull();
        }
    }
    for (int j = 0; j < tracked.Count; j++)
    {
        tracked[j].Follow();
    }
}
    internal unsafe static void Step(float dt)
{
    if (!open)
    {
        return;
    }
    steps++;
    Sync();
    foreach (var g in wheels.GroupBy(w => w.FindBody()).Where(g => g.Key is { } b && b != null && b.ptr != 0).ToArray()) WheelCollider.Simulate(g.Key, g.ToList(), dt);
    foreach (Rigidbody value3 in bodies.Values)
    {
        value3.Before();
    }
    foreach (ArticulationBody value4 in links.Values)
    {
        value4.Before();
    }
    foreach (Joint value5 in joints.Values)
    {
        value5.Before();
    }
    Px.px_step(dt);
    int num = Px.px_moved(out var m);
    for (int j = 0; j < num; j++)
    {
        ArticulationBody value2;
        if (bodies.TryGetValue((int)m[j].id, out var value))
        {
            value.Push(m[j].p, m[j].q);
        }
        else if (links.TryGetValue((int)m[j].id, out value2))
        {
            value2.Push(m[j].p, m[j].q);
        }
    }
    Dispatch();
}
    /// Bodies that smooth their motion are shown between their last two positions.
    internal static void Smooth(float t, float ahead) { if (!open) return; foreach (var b in bodies.Values) b.Show(t, ahead); }
    private static void Tell(Collider c, string n, object a)
{
    GameObject gameObject = c.gameObject;
    Runtime.Notify(gameObject, n, a);
    Rigidbody attachedRigidbody = c.attachedRigidbody;
    if ((object)attachedRigidbody != null && attachedRigidbody != null)
    {
        if (attachedRigidbody.gameObject != gameObject)
        {
            Runtime.Notify(attachedRigidbody.gameObject, n, a);
        }
        return;
    }
    ArticulationBody attachedArticulationBody = c.attachedArticulationBody;
    if ((object)attachedArticulationBody != null && attachedArticulationBody.gameObject != gameObject)
    {
        Runtime.Notify(attachedArticulationBody.gameObject, n, a);
    }
}
    static void Dispatch() {
        int n = Px.px_contacts(out var c, out var p); var list = new List<(Collider a, Collider b, int kind, Collision x, Collision y)>();
        for (int i = 0; i < n; i++) { ref var o = ref c[i]; var a = Col(o.a); var b = Col(o.b); if (a == null || b == null) continue; var k = ((int)o.a, (int)o.b); int kind = o.kind; if (kind == 2) { if (!touching.Remove(k)) continue; } else kind = touching.Add(k) ? 0 : 1; var x = new Collision { collider = b, relativeVelocity = o.relative, impulse = o.impulse, points = new ContactPoint[o.count] }; var y = new Collision { collider = a, relativeVelocity = -o.relative, impulse = -o.impulse, points = new ContactPoint[o.count] }; for (int j = 0; j < o.count; j++) { ref var q = ref p[o.first + j]; x.points[j] = new() { point = q.p, normal = q.n, impulse = q.impulse, separation = q.sep, thisCollider = a, otherCollider = b }; y.points[j] = new() { point = q.p, normal = -q.n, impulse = -q.impulse, separation = q.sep, thisCollider = b, otherCollider = a }; } list.Add((a, b, kind, x, y)); }
        n = Px.px_triggers(out var t); var tl = new List<(Collider a, Collider b, int kind)>(); for (int i = 0; i < n; i++) { var a = Col(t[i].a); var b = Col(t[i].b); if (a == null || b == null) continue; var k = ((int)t[i].a, (int)t[i].b); if (t[i].kind == 0) { if (inside.Add(k)) tl.Add((a, b, 0)); } else if (inside.Remove(k)) tl.Add((a, b, 2)); }
        var stay = inside.ToArray(); n = Px.px_broken(out var br); var bj = new List<Joint>(); for (int i = 0; i < n; i++) if (joints.TryGetValue((int)br[i], out var j)) bj.Add(j);
        foreach (var (a, b, kind, x, y) in list) { if (a == null || b == null) continue; Tell(a, names[kind], x); if (a != null && b != null) Tell(b, names[kind], y); }
        foreach (var (a, b, kind) in tl) { if (a == null || b == null) continue; var s = kind == 0 ? "OnTriggerEnter" : "OnTriggerExit"; Tell(a, s, b); if (a != null && b != null) Tell(b, s, a); }
        foreach (var k in stay) { if (Col((ulong)k.Item1) is not { } a || Col((ulong)k.Item2) is not { } b || a == null || b == null) continue; Tell(a, "OnTriggerStay", b); if (a != null && b != null) Tell(b, "OnTriggerStay", a); }
        foreach (var j in bj) { if (j == null) continue; j.ptr = 0; Runtime.Notify(j.gameObject, "OnJointBreak", j.broke); Object.DestroyImmediate(j); }
    }
    /// OnMouseDown and its relatives: the collider under the finger or the mouse, seen from the main camera.
    static Collider over, held; internal static void Mouse()
{
    if (!open)
    {
        return;
    }
    bool mouseButtonDown = Input.GetMouseButtonDown(0);
    bool mouseButtonUp = Input.GetMouseButtonUp(0);
    bool mouseButton = Input.GetMouseButton(0);
    if (!Runtime.wantsMouse)
    {
        return;
    }
    Collider collider = null;
    Camera main = Camera.main;
    if ((object)main != null && main != null && main.isActiveAndEnabled && Physics.Raycast(main.ScreenPointToRay(Input.mousePosition), out var hit, main.farClipPlane, (int)main.cullingMask & (int)main.eventMask & -5))
    {
        collider = hit.collider;
    }
    if (collider != over)
    {
        M(over, "OnMouseExit");
        over = collider;
        M(collider, "OnMouseEnter");
    }
    else if (collider != null)
    {
        M(collider, "OnMouseOver");
    }
    if (mouseButtonDown)
    {
        held = collider;
        M(collider, "OnMouseDown");
    }
    else if (mouseButton && held != null)
    {
        M(held, "OnMouseDrag");
    }
    if (mouseButtonUp && held != null)
    {
        Collider collider2 = held;
        held = null;
        M(collider2, "OnMouseUp");
        if (collider2 == collider)
        {
            M(collider2, "OnMouseUpAsButton");
        }
    }
    static void M(Collider k, string n)
    {
        if (!(k == null))
        {
            Runtime.Notify(k.gameObject, n, null);
            Rigidbody attachedRigidbody = k.attachedRigidbody;
            if ((object)attachedRigidbody != null && attachedRigidbody != null && attachedRigidbody.gameObject != k.gameObject)
            {
                Runtime.Notify(attachedRigidbody.gameObject, n, null);
            }
        }
    }
}
    internal static string Trouble(ref int seen) { var s = Px.px_error(out int n); if (n == seen) return null; seen = n; return System.Runtime.InteropServices.Marshal.PtrToStringUTF8((nint)s); }

    internal static readonly Dictionary<int, ArticulationBody> links = new Dictionary<int, ArticulationBody>();

    internal static readonly HashSet<ArticulationBody> waiting = new HashSet<ArticulationBody>();

    internal static int steps;
}
/// Outlines of physics shapes, for the scene view.
public static class PhysicsGizmos { public static bool Draw(Component c)
{
    if (!(c is Collider collider))
    {
        if (!(c is Joint joint))
        {
            if (!(c is ArticulationBody articulationBody))
            {
                if (!(c is Collider2D collider2D))
                {
                    if (c is Joint2D joint2D)
                    {
                        joint2D.Draw();
                        return true;
                    }
                    return false;
                }
                collider2D.Draw();
                return true;
            }
            articulationBody.Draw();
            return true;
        }
        joint.Draw();
        return true;
    }
    collider.Draw();
    return true;
} }
/// Queries and settings of the 3D physics.
public static unsafe partial class Physics {
    public const int IgnoreRaycastLayer = 4, DefaultRaycastLayers = ~4, AllLayers = -1; static Vector3 g = new(0, -9.81f, 0); internal static readonly uint[] matrix = Enumerable.Repeat(uint.MaxValue, 32).ToArray();
    public static Vector3 gravity { get => g; set { g = value; if (World.open) Px.px_gravity(value); } } public static float bounceThreshold { get; set; } = 2; public static float defaultContactOffset { get; set; } = .01f; public static float sleepThreshold { get; set; } = .005f; public static int defaultSolverIterations { get; set; } = 6; public static int defaultSolverVelocityIterations { get; set; } = 1; public static float defaultMaxAngularSpeed { get; set; } = 7; public static bool queriesHitTriggers { get; set; } = true; public static bool autoSyncTransforms { get; set; } public static bool autoSimulation { get; set; } = true;
    public static void SyncTransforms() => World.Sync(); public static void Simulate(float dt) => World.Step(dt); internal static void PushLayers() { if (World.open) fixed (uint* m = matrix) Px.px_layers(m); }
    public static void IgnoreLayerCollision(int a, int b, bool ignore = true) { void Bit(int x, int y) { if (ignore) matrix[x] &= ~(1u << y); else matrix[x] |= 1u << y; } Bit(a, b); Bit(b, a); PushLayers(); } public static bool GetIgnoreLayerCollision(int a, int b) => (matrix[a] >> b & 1) == 0;
    public static void IgnoreCollision(Collider a, Collider b, bool ignore = true) { if (a == null || b == null || !World.open) return; a.pairs = b.pairs = true; Px.px_ignore((ulong)a.GetInstanceID(), (ulong)b.GetInstanceID(), ignore ? 1 : 0); a.Refilter(); b.Refilter(); } public static bool GetIgnoreCollision(Collider a, Collider b) => World.open && Px.px_ignored((ulong)a.GetInstanceID(), (ulong)b.GetInstanceID()) == 1;
    static int Trig(QueryTriggerInteraction q) => q == QueryTriggerInteraction.Collide || q == QueryTriggerInteraction.UseGlobal && queriesHitTriggers ? 1 : 0; static bool Ready() { if (!World.open) return false; if (autoSyncTransforms) World.Sync(); return true; }
    const int Max = 256;
    static int All(Func<nint, int, int> f, RaycastHit[] o) { if (o.Length == 0) return 0; int m = Math.Max(2, o.Length); if (m > 4096) m = 4096; var b = new Px.Hit[m]; fixed (Px.Hit* p = b) { int n = Math.Min(f((nint)p, m), o.Length); for (int i = 0; i < n; i++) o[i] = new(b[i]); return n; } } static RaycastHit[] List(Func<nint, int, int> f) { for (int m = Max; ; m *= 4) { var b = new Px.Hit[m]; int n; fixed (Px.Hit* p = b) n = f((nint)p, m); if (n == m && m < 16384) continue; var r = new RaycastHit[n]; for (int i = 0; i < n; i++) r[i] = new(b[i]); return r; } }
    // rays
    public static bool Raycast(Vector3 o, Vector3 d, out RaycastHit hit, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) { hit = default; if (!Ready()) return false; Px.Hit h; if (Px.px_raycast(o, d.normalized, dist, (uint)mask, Trig(q), &h, 1, 0) == 0) return false; hit = new(h); return true; }
    public static bool Raycast(Vector3 o, Vector3 d, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => Ready() && Px.px_raycast(o, d.normalized, dist, (uint)mask, Trig(q), null, 0, 0) == 1;
    public static bool Raycast(Ray r, out RaycastHit hit, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => Raycast(r.origin, r.direction, out hit, dist, mask, q); public static bool Raycast(Ray r, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => Raycast(r.origin, r.direction, dist, mask, q);
    public static bool Linecast(Vector3 a, Vector3 b, out RaycastHit hit, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => Raycast(a, b - a, out hit, (b - a).magnitude, mask, q); public static bool Linecast(Vector3 a, Vector3 b, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => Raycast(a, b - a, (b - a).magnitude, mask, q);
    public static RaycastHit[] RaycastAll(Vector3 o, Vector3 d, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => Ready() ? List((p, m) => Px.px_raycast(o, d.normalized, dist, (uint)mask, Trig(q), (Px.Hit*)p, m, 0)) : []; public static RaycastHit[] RaycastAll(Ray r, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => RaycastAll(r.origin, r.direction, dist, mask, q);
    public static int RaycastNonAlloc(Vector3 o, Vector3 d, RaycastHit[] r, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => Ready() ? All((p, m) => Px.px_raycast(o, d.normalized, dist, (uint)mask, Trig(q), (Px.Hit*)p, m, 0), r) : 0; public static int RaycastNonAlloc(Ray y, RaycastHit[] r, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => RaycastNonAlloc(y.origin, y.direction, r, dist, mask, q);
    // moving shapes
    static bool Sweep(int k, Vector3 s, Vector3 o, Quaternion r, Vector3 d, out RaycastHit hit, float dist, int mask, QueryTriggerInteraction q) { hit = default; if (!Ready()) return false; Px.Hit h; if (Px.px_sweep(k, s, o, r, d.normalized, dist, (uint)mask, Trig(q), &h, 1, 0) == 0) return false; hit = new(h); return true; } static RaycastHit[] SweepAll(int k, Vector3 s, Vector3 o, Quaternion r, Vector3 d, float dist, int mask, QueryTriggerInteraction q) => Ready() ? List((p, m) => Px.px_sweep(k, s, o, r, d.normalized, dist, (uint)mask, Trig(q), (Px.Hit*)p, m, 0)) : []; static int SweepInto(int k, Vector3 s, Vector3 o, Quaternion r, Vector3 d, RaycastHit[] a, float dist, int mask, QueryTriggerInteraction q) => Ready() ? All((p, m) => Px.px_sweep(k, s, o, r, d.normalized, dist, (uint)mask, Trig(q), (Px.Hit*)p, m, 0), a) : 0;
    internal static (Vector3 c, Vector3 s, Quaternion r) Cap(Vector3 a, Vector3 b, float rad) => ((a + b) * .5f, new(rad, (b - a).magnitude * .5f, 0), Quaternion.FromToRotation(Vector3.right, a == b ? Vector3.right : b - a));
    public static bool SphereCast(Vector3 o, float rad, Vector3 d, out RaycastHit hit, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => Sweep(1, new(rad, 0, 0), o, Quaternion.identity, d, out hit, dist, mask, q); public static bool SphereCast(Ray r, float rad, out RaycastHit hit, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => SphereCast(r.origin, rad, r.direction, out hit, dist, mask, q); public static bool SphereCast(Ray r, float rad, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => SphereCast(r.origin, rad, r.direction, out _, dist, mask, q);
    public static RaycastHit[] SphereCastAll(Vector3 o, float rad, Vector3 d, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => SweepAll(1, new(rad, 0, 0), o, Quaternion.identity, d, dist, mask, q); public static int SphereCastNonAlloc(Vector3 o, float rad, Vector3 d, RaycastHit[] r, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => SweepInto(1, new(rad, 0, 0), o, Quaternion.identity, d, r, dist, mask, q);
    public static bool CapsuleCast(Vector3 a, Vector3 b, float rad, Vector3 d, out RaycastHit hit, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) { var c = Cap(a, b, rad); return Sweep(2, c.s, c.c, c.r, d, out hit, dist, mask, q); } public static bool CapsuleCast(Vector3 a, Vector3 b, float rad, Vector3 d, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => CapsuleCast(a, b, rad, d, out _, dist, mask, q); public static RaycastHit[] CapsuleCastAll(Vector3 a, Vector3 b, float rad, Vector3 d, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) { var c = Cap(a, b, rad); return SweepAll(2, c.s, c.c, c.r, d, dist, mask, q); } public static int CapsuleCastNonAlloc(Vector3 a, Vector3 b, float rad, Vector3 d, RaycastHit[] r, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) { var c = Cap(a, b, rad); return SweepInto(2, c.s, c.c, c.r, d, r, dist, mask, q); }
    public static bool BoxCast(Vector3 o, Vector3 half, Vector3 d, out RaycastHit hit, Quaternion r = default, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => Sweep(0, half, o, Id(r), d, out hit, dist, mask, q); public static bool BoxCast(Vector3 o, Vector3 half, Vector3 d, Quaternion r = default, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => BoxCast(o, half, d, out _, r, dist, mask, q); public static RaycastHit[] BoxCastAll(Vector3 o, Vector3 half, Vector3 d, Quaternion r = default, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => SweepAll(0, half, o, Id(r), d, dist, mask, q); public static int BoxCastNonAlloc(Vector3 o, Vector3 half, Vector3 d, RaycastHit[] a, Quaternion r = default, float dist = Mathf.Infinity, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => SweepInto(0, half, o, Id(r), d, a, dist, mask, q); static Quaternion Id(Quaternion q) => q.x == 0 && q.y == 0 && q.z == 0 && q.w == 0 ? Quaternion.identity : q;
    // overlaps
    static int Over(int k, Vector3 s, Vector3 o, Quaternion r, Collider[] a, int mask, QueryTriggerInteraction q) { if (!Ready() || a.Length == 0) return 0; var b = new ulong[a.Length]; int n; fixed (ulong* p = b) n = Px.px_overlap(k, s, o, r, (uint)mask, Trig(q), p, b.Length); int w = 0; for (int i = 0; i < n; i++) if (World.Col(b[i]) is { } c) a[w++] = c; return w; } static Collider[] Over(int k, Vector3 s, Vector3 o, Quaternion r, int mask, QueryTriggerInteraction q) { for (int m = Max; ; m *= 4) { var a = new Collider[m]; int n = Over(k, s, o, r, a, mask, q); if (n == m && m < 16384) continue; Array.Resize(ref a, n); return a; } } static bool Check(int k, Vector3 s, Vector3 o, Quaternion r, int mask, QueryTriggerInteraction q) => Ready() && Px.px_overlap(k, s, o, r, (uint)mask, Trig(q), null, 0) == 1;
    public static Collider[] OverlapSphere(Vector3 p, float r, int mask = AllLayers, QueryTriggerInteraction q = default) => Over(1, new(r, 0, 0), p, Quaternion.identity, mask, q); public static int OverlapSphereNonAlloc(Vector3 p, float r, Collider[] a, int mask = AllLayers, QueryTriggerInteraction q = default) => Over(1, new(r, 0, 0), p, Quaternion.identity, a, mask, q); public static bool CheckSphere(Vector3 p, float r, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => Check(1, new(r, 0, 0), p, Quaternion.identity, mask, q);
    public static Collider[] OverlapBox(Vector3 p, Vector3 half, Quaternion r = default, int mask = AllLayers, QueryTriggerInteraction q = default) => Over(0, half, p, Id(r), mask, q); public static int OverlapBoxNonAlloc(Vector3 p, Vector3 half, Collider[] a, Quaternion r = default, int mask = AllLayers, QueryTriggerInteraction q = default) => Over(0, half, p, Id(r), a, mask, q); public static bool CheckBox(Vector3 p, Vector3 half, Quaternion r = default, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) => Check(0, half, p, Id(r), mask, q);
    public static Collider[] OverlapCapsule(Vector3 a, Vector3 b, float rad, int mask = AllLayers, QueryTriggerInteraction q = default) { var c = Cap(a, b, rad); return Over(2, c.s, c.c, c.r, mask, q); } public static int OverlapCapsuleNonAlloc(Vector3 a, Vector3 b, float rad, Collider[] r, int mask = AllLayers, QueryTriggerInteraction q = default) { var c = Cap(a, b, rad); return Over(2, c.s, c.c, c.r, r, mask, q); } public static bool CheckCapsule(Vector3 a, Vector3 b, float rad, int mask = DefaultRaycastLayers, QueryTriggerInteraction q = default) { var c = Cap(a, b, rad); return Check(2, c.s, c.c, c.r, mask, q); }
    public static bool ComputePenetration(Collider a, Vector3 pa, Quaternion ra, Collider b, Vector3 pb, Quaternion rb, out Vector3 dir, out float dist) { dir = default; dist = 0; return World.open && a?.shape is not (null or 0) && b?.shape is not (null or 0) && Px.px_penetration(a.shape, pa, ra, b.shape, pb, rb, out dir, out dist) == 1; } public static Vector3 ClosestPoint(Vector3 p, Collider c, Vector3 pos, Quaternion rot) => c.ClosestPoint(p);

    private static SimulationMode mode;

    public static SimulationMode simulationMode
    {
        get
        {
            if (!autoSimulation)
            {
                return SimulationMode.Script;
            }
            return mode;
        }
        set
        {
            mode = value;
            autoSimulation = value != SimulationMode.Script;
        }
    }

    internal static bool PerFrame
    {
        get
        {
            if (autoSimulation)
            {
                return mode == SimulationMode.Update;
            }
            return false;
        }
    }

    public static bool reuseCollisionCallbacks { get; set; } = true;
}
