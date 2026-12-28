using System.Runtime.InteropServices; using Clipper2Lib; using System; using System.Collections.Generic; using System.Linq;
namespace Star3D;
static unsafe class B2 { const string D = "star3dphys";
    [StructLayout(LayoutKind.Sequential)] internal struct Body { public int type; public float x, y, angle, drag, angularDrag, gravity; public int fixedRot, bullet, sleep, awake; public float mass; public int autoMass; public float inertia; }
    [StructLayout(LayoutKind.Sequential)] internal struct Shape { public ulong id; public float density, friction, bounce, radius; public int layer, trigger, oneWay; public float up, arc, belt; }
    [StructLayout(LayoutKind.Sequential)] internal struct Pose { public float x, y, angle, vx, vy, w; public int awake; } [StructLayout(LayoutKind.Sequential)] internal struct Contact { public ulong a, b; public int kind, count; public Vector2 n, p0, p1; public float s0, s1, i0, i1, t0, t1; } [StructLayout(LayoutKind.Sequential)] internal struct Touch { public ulong a, b; public int kind; } [StructLayout(LayoutKind.Sequential)] internal struct Moved { public ulong id; public float x, y, angle; } [StructLayout(LayoutKind.Sequential)] internal struct Hit { public ulong id; public Vector2 p, n; public float f; }
    [StructLayout(LayoutKind.Sequential)] internal struct JointDef { public Vector2 a, b, axis, offset; public float angle, length, hz, damp, lo, hi, force, speed, torque, rate, hz2, damp2; public int spring, limit, motor, collide; }
    [DllImport(D)] internal static extern void b2_open(float x, float y); [DllImport(D)] internal static extern void b2_close(); [DllImport(D)] internal static extern void b2_gravity(float x, float y); [DllImport(D)] internal static extern void b2_layers(uint* m); [DllImport(D)] internal static extern void b2_ignore(ulong a, ulong b, int yes);
    [DllImport(D)] internal static extern ulong b2_body(in Body p, ulong id); [DllImport(D)] internal static extern void b2_body_set(ulong b, in Body p); [DllImport(D)] internal static extern float b2_mass(ulong b, float want, float inertia); [DllImport(D)] internal static extern float b2_inertia(ulong b); [DllImport(D)] internal static extern void b2_com(ulong b, out Vector2 l, out Vector2 w); [DllImport(D)] internal static extern void b2_body_del(ulong b);
    [DllImport(D)] internal static extern ulong b2_shape(ulong b, int kind, Vector2* p, int n, in Shape s); [DllImport(D)] internal static extern int b2_chain(ulong b, Vector2* p, int n, in Shape s, ulong* o, int cap, int loop); [DllImport(D)] internal static extern void b2_chain_del(ulong s); [DllImport(D)] internal static extern void b2_shape_del(ulong s); [DllImport(D)] internal static extern void b2_shape_set(ulong s, in Shape p);
    [DllImport(D)] internal static extern void b2_pose(ulong b, out Pose p); [DllImport(D)] internal static extern void b2_move(ulong b, float x, float y, float a); [DllImport(D)] internal static extern void b2_target(ulong b, float x, float y, float a, float dt); [DllImport(D)] internal static extern void b2_vel(ulong b, float x, float y); [DllImport(D)] internal static extern void b2_spin(ulong b, float w); [DllImport(D)] internal static extern void b2_awake(ulong b, int yes); [DllImport(D)] internal static extern void b2_force(ulong b, float x, float y, float px, float py, int impulse, int at); [DllImport(D)] internal static extern void b2_torque(ulong b, float t, int impulse);
    [DllImport(D)] internal static extern void b2_step(float dt, int sub); [DllImport(D)] internal static extern int b2_moved(out Moved* o); [DllImport(D)] internal static extern int b2_contacts(out Contact* o); [DllImport(D)] internal static extern int b2_touches(out Touch* o); [DllImport(D)] internal static extern int b2_contact(ulong shape, ulong a, ulong b, out Contact c);
    [DllImport(D)] internal static extern int b2_ray(Vector2 a, Vector2 d, uint mask, int trig, out Hit* o); [DllImport(D)] internal static extern int b2_cast(Vector2* p, int n, float r, Vector2 d, uint mask, int trig, out Hit* o); [DllImport(D)] internal static extern int b2_overlap(Vector2* p, int n, float r, uint mask, int trig, out Hit* o); [DllImport(D)] internal static extern int b2_test(ulong s, Vector2 p); [DllImport(D)] internal static extern Vector2 b2_closest(ulong s, Vector2 p); [DllImport(D)] internal static extern void b2_gap(ulong a, ulong b, out Vector2 pa, out Vector2 pb, out Vector2 n, out float d); [DllImport(D)] internal static extern void b2_box(ulong s, out Vector2 lo, out Vector2 hi);
    [DllImport(D)] internal static extern ulong b2_joint(int kind, ulong a, ulong b, in JointDef p); [DllImport(D)] internal static extern void b2_joint_del(ulong j); [DllImport(D)] internal static extern int b2_joint_ok(ulong j); [DllImport(D)] internal static extern void b2_joint_load(ulong j, out Vector2 f, out float t); [DllImport(D)] internal static extern void b2_joint_target(ulong j, Vector2 t); [DllImport(D)] internal static extern float b2_joint_at(ulong j);

    [DllImport("star3dphys")]
    internal static extern int b2_shape_masks(ulong s, uint ex, uint inc, int prio);
}
public enum RigidbodyType2D { Dynamic, Kinematic, Static } public enum ForceMode2D { Force, Impulse } public enum CollisionDetectionMode2D { Discrete, Continuous } public enum RigidbodySleepMode2D { NeverSleep, StartAwake, StartAsleep } public enum RigidbodyInterpolation2D { None, Interpolate, Extrapolate } [Flags] public enum RigidbodyConstraints2D { None = 0, FreezePositionX = 1, FreezePositionY = 2, FreezeRotation = 4, FreezePosition = 3, FreezeAll = 7 }
public sealed class PhysicsMaterial2D : Asset { [Min(0)] public float friction = .4f; [Range(0, 1)] public float bounciness; public PhysicsMaterial2D() { } public PhysicsMaterial2D(string n) => name = n; }
public struct ContactPoint2D { public Vector2 point { get; internal set; } public Vector2 normal { get; internal set; } public float separation { get; internal set; } public float normalImpulse { get; internal set; } public float tangentImpulse { get; internal set; } public Vector2 relativeVelocity { get; internal set; } public Collider2D collider { get; internal set; } public Collider2D otherCollider { get; internal set; } public Rigidbody2D rigidbody => collider?.attachedRigidbody; public Rigidbody2D otherRigidbody => otherCollider?.attachedRigidbody; public bool enabled => true; }
public sealed class Collision2D { public Collider2D collider { get; internal set; } public Collider2D otherCollider { get; internal set; } public Rigidbody2D rigidbody => collider?.attachedRigidbody; public Rigidbody2D otherRigidbody => otherCollider?.attachedRigidbody; public Transform transform => rigidbody is { } r && r != null ? r.transform : collider?.transform; public GameObject gameObject => transform?.gameObject; public Vector2 relativeVelocity { get; internal set; } public ContactPoint2D[] contacts { get; internal set; } = []; public int contactCount => contacts.Length; public ContactPoint2D GetContact(int index) => contacts[index]; public int GetContacts(ContactPoint2D[] o) { int n = Math.Min(o.Length, contacts.Length); Array.Copy(contacts, o, n); return n; } public int GetContacts(List<ContactPoint2D> o) { o.Clear(); o.AddRange(contacts); return o.Count; } public bool enabled => true; }
public partial struct RaycastHit2D { public Collider2D collider { get; internal set; } public Vector2 point { get; set; } public Vector2 centroid { get; set; } public Vector2 normal { get; set; } public float distance { get; set; } public float fraction { get; set; } public Rigidbody2D rigidbody => collider?.attachedRigidbody; public Transform transform => rigidbody is { } r && r != null ? r.transform : collider?.transform; public static implicit operator bool(RaycastHit2D h) => h.collider != null; }
public struct ColliderDistance2D { public Vector2 pointA, pointB, normal; public float distance; public bool isOverlapped => distance < 0; public bool isValid; }
[Serializable] public partial struct ContactFilter2D { public bool useTriggers, useLayerMask; public LayerMask layerMask; public ContactFilter2D NoFilter() { useTriggers = true; useLayerMask = false; layerMask = -1; return this; } public void SetLayerMask(LayerMask m) { layerMask = m; useLayerMask = true; } internal readonly int Mask => useLayerMask ? layerMask : -1; }
static unsafe class World2D {
    internal static bool open; static readonly Dictionary<int, Collider2D> cols = new(); internal static readonly Dictionary<int, Rigidbody2D> bodies = new(); internal static readonly List<Joint2D> joints = new(); internal static readonly List<Effector2D> effectors = new(); static readonly HashSet<(int, int)> touching = new(), inside = new(); static readonly HashSet<GameObject> listeners = new(); static bool used; internal static readonly uint[] matrix = Enumerable.Repeat(uint.MaxValue, 32).ToArray();
    internal static Collider2D Col(ulong id) => cols.GetValueOrDefault((int)id); static void Open() { B2.b2_open(Physics2D.gravity.x, Physics2D.gravity.y); open = true; Physics2D.Tune(); Layers(); } internal static void Layers() { if (!open) return; fixed (uint* p = matrix) B2.b2_layers(p); foreach (var c in cols.Values) c.Refresh(); }
    internal static void Start() { if (!World.Have) return; var all = SceneManager.All().Where(g => g.activeInHierarchy).ToArray(); Open(); foreach (var g in all) foreach (var c in g.parts.ToArray()) if (c is Rigidbody2D r && c.entered) r.Enter(); foreach (var g in all) foreach (var c in g.parts.ToArray()) if (c is Collider2D k && c.entered) k.Enter(); foreach (var g in all) foreach (var c in g.parts.ToArray()) if (c is Joint2D j && c.entered) j.Enter(); foreach (var g in all) foreach (var c in g.parts.ToArray()) if (c is Effector2D e && c.entered) effectors.Add(e); }
    internal static void Stop() { if (!open) return; open = false; foreach (var c in cols.Values) c.Lost(); foreach (var b in bodies.Values) b.ptr = 0; foreach (var j in joints) j.ptr = 0; cols.Clear(); bodies.Clear(); joints.Clear(); effectors.Clear(); touching.Clear(); inside.Clear(); listeners.Clear(); B2.b2_close(); }
    internal static void Add(Collider2D c) => cols[c.GetInstanceID()] = c; internal static void Gone(Collider2D c) { int i = c.GetInstanceID(); cols.Remove(i); foreach (var set in new[] { touching, inside }) { bool hit = set == touching; foreach (var p in set.Where(p => p.Item1 == i || p.Item2 == i).ToArray()) { set.Remove(p); var a = c; var b = cols.GetValueOrDefault(p.Item1 == i ? p.Item2 : p.Item1); if (b is null || b.destroyed) continue; if (hit) Tell(b, "OnCollisionExit2D", new Collision2D { collider = a, otherCollider = b }); else Tell(b, "OnTriggerExit2D", a); } } }
    static readonly string[] names = ["OnCollisionEnter2D", "OnCollisionExit2D", "OnCollisionStay2D"]; internal static void Awoke(MonoBehaviour m, ScriptInfo i) { if (i.methods.ContainsKey("OnCollisionStay2D") || i.methods.ContainsKey("OnTriggerStay2D")) listeners.Add(m.gameObject); }
    internal static void Sync(bool step = false) { if (!open) return; foreach (var b in bodies.Values) b.Pull(step); foreach (var c in cols.Values.ToArray()) { c.Tiling(); c.Follow(); } }
    internal static void Step(float dt) { if (!open || cols.Count == 0 && bodies.Count == 0) return; Sync(true); foreach (var b in bodies.Values) b.Before(); foreach (var e in effectors.ToArray()) if (e.enabled) e.Act(inside, dt); foreach (var j in joints.ToArray()) j.Before(dt); B2.b2_step(dt, Physics2D.simulationSubSteps); int n = B2.b2_moved(out var m); for (int i = 0; i < n; i++) if (bodies.TryGetValue((int)m[i].id, out var b)) b.Push(m[i].x, m[i].y, m[i].angle); foreach (var j in joints.ToArray()) j.After(); Dispatch(); foreach (var e in effectors.ToArray()) if (e.enabled) e.Late(touching, dt); }
    internal static void Smooth(float t) { if (open) foreach (var b in bodies.Values) b.Show(t); }
    static bool Hears(Collider2D c) => listeners.Contains(c.gameObject) || c.attachedRigidbody is { } r && r != null && listeners.Contains(r.gameObject); static void Tell(Collider2D c, string n, object a) { if (c is null || c.destroyed) return; var g = c.gameObject; Runtime.Notify(g, n, a); if (c.attachedRigidbody is { } r && r != null && r.gameObject != g) Runtime.Notify(r.gameObject, n, a); }
    static Vector2 Rel(Collider2D a, Collider2D b, Vector2 p) { static Vector2 V(Collider2D c, Vector2 p) => c.attachedRigidbody is { } r && r != null ? r.WasAt(p) : default; return V(b, p) - V(a, p); }
    static (Collision2D, Collision2D) Pair(Collider2D a, Collider2D b, in B2.Contact c) { var rv = Rel(a, b, c.p0); var x = new Collision2D { collider = b, otherCollider = a, relativeVelocity = -rv, contacts = new ContactPoint2D[c.count] }; var y = new Collision2D { collider = a, otherCollider = b, relativeVelocity = rv, contacts = new ContactPoint2D[c.count] }; for (int k = 0; k < c.count; k++) { var p = new ContactPoint2D { point = k == 0 ? c.p0 : c.p1, normal = -c.n, separation = k == 0 ? c.s0 : c.s1, normalImpulse = k == 0 ? c.i0 : c.i1, tangentImpulse = k == 0 ? c.t0 : c.t1, relativeVelocity = -rv, collider = b, otherCollider = a }; x.contacts[k] = p; p.normal = c.n; p.relativeVelocity = rv; p.collider = a; p.otherCollider = b; y.contacts[k] = p; } return (x, y); }
    static readonly Dictionary<(int, int), int> count = new();
    static void Dispatch() { int n = B2.b2_contacts(out var c); var l = new List<(Collider2D a, Collider2D b, int kind, Collision2D x, Collision2D y)>(); for (int i = 0; i < n; i++) { var o = c[i]; var a = Col(o.a); var b = Col(o.b); if (a is null || b is null) continue; int ia = (int)o.a, ib = (int)o.b; var k = ia < ib ? (ia, ib) : (ib, ia); int v = count.GetValueOrDefault(k) + (o.kind == 0 ? 1 : -1); if (v <= 0) count.Remove(k); else count[k] = v; if (o.kind == 0 ? !touching.Add(k) : v > 0 || !touching.Remove(k)) continue; var (x, y) = Pair(a, b, o); l.Add((a, b, o.kind, x, y)); }
        n = B2.b2_touches(out var t); var tl = new List<(Collider2D a, Collider2D b, string s)>(); for (int i = 0; i < n; i++) { var a = Col(t[i].a); var b = Col(t[i].b); if (a is null || b is null) continue; var k = ((int)t[i].a, (int)t[i].b); if (t[i].kind == 0 ? inside.Add(k) : inside.Remove(k)) tl.Add((a, b, t[i].kind == 0 ? "OnTriggerEnter2D" : "OnTriggerExit2D")); }
        foreach (var (a, b, kind, x, y) in l) { Tell(a, names[kind], x); Tell(b, names[kind], y); } foreach (var (a, b, s) in tl) { Tell(a, s, b); Tell(b, s, a); }
        if (listeners.Count == 0) return; foreach (var k in touching.ToArray()) { var a = cols.GetValueOrDefault(k.Item1); var b = cols.GetValueOrDefault(k.Item2); if (a is null || b is null || !(Hears(a) || Hears(b))) continue; if (!Contact(a, b, out var q)) continue; var (x, y) = Pair(a, b, q); Tell(a, "OnCollisionStay2D", x); Tell(b, "OnCollisionStay2D", y); } foreach (var k in inside.ToArray()) { var a = cols.GetValueOrDefault(k.Item1); var b = cols.GetValueOrDefault(k.Item2); if (a is null || b is null || !(Hears(a) || Hears(b))) continue; Tell(a, "OnTriggerStay2D", b); Tell(b, "OnTriggerStay2D", a); } }
    internal static bool Contact(Collider2D a, Collider2D b, out B2.Contact c) { foreach (var s in a.shapes) if (B2.b2_contact(s, (ulong)a.GetInstanceID(), (ulong)b.GetInstanceID(), out c) != 0) return true; c = default; return false; }
    internal static bool Touching(Collider2D a, Collider2D b) { int x = a.GetInstanceID(), y = b.GetInstanceID(); var k = x < y ? (x, y) : (y, x); return touching.Contains(k) || inside.Contains(k); } internal static IEnumerable<Collider2D> With(Collider2D a) { int i = a.GetInstanceID(); foreach (var p in touching.Concat(inside)) if (p.Item1 == i || p.Item2 == i) if (cols.GetValueOrDefault(p.Item1 == i ? p.Item2 : p.Item1) is { } o) yield return o; }
}
[DisallowMultipleComponent] public sealed partial class Rigidbody2D : Component {
    internal ulong ptr; RigidbodyType2D type; float m = 1, ld, ad = .05f, gs = 1; bool auto, sim = true; RigidbodyConstraints2D con; CollisionDetectionMode2D cd; RigidbodySleepMode2D sm = RigidbodySleepMode2D.StartAwake; Vector2 v0; float w0; internal Vector3 last; internal float lastA; Vector2 from, to; float fromA, toA; bool eased; (Vector2 p, float a, bool r)? target; Vector2 was; float wasW; Vector2 wasC; internal bool massDirty = true;
    [Show] public RigidbodyType2D bodyType { get => type; set { type = value; Set(); massDirty = true; } } [Show] public bool simulated { get => sim; set { if (sim == value) return; sim = value; if (!World2D.open || !entered) return; if (sim) { Make(); foreach (var c in Colliders()) c.Rebuild(); } else { Drop(); } } } [Show] public bool useAutoMass { get => auto; set { auto = value; massDirty = true; } } [Show, Min(.0001f)] public float mass { get => ptr != 0 && auto ? Weigh() : m; set { m = Mathf.Max(1e-4f, value); massDirty = true; } } [Show, Min(0)] public float drag { get => ld; set { ld = value; Set(); } } [Show, Min(0)] public float angularDrag { get => ad; set { ad = value; Set(); } } [Show] public float gravityScale { get => gs; set { gs = value; Set(); } } [Show] public CollisionDetectionMode2D collisionDetectionMode { get => cd; set { cd = value; Set(); } } [Show] public RigidbodySleepMode2D sleepMode { get => sm; set { sm = value; Set(); } } [Show] public RigidbodyInterpolation2D interpolation { get; set; } [Show] public RigidbodyConstraints2D constraints { get => con; set { con = value; Set(); } }
    public float linearDamping { get => ld; set => drag = value; } public float angularDamping { get => ad; set => angularDrag = value; } public bool isKinematic { get => type == RigidbodyType2D.Kinematic; set => bodyType = value ? RigidbodyType2D.Kinematic : RigidbodyType2D.Dynamic; } public bool freezeRotation { get => (con & RigidbodyConstraints2D.FreezeRotation) != 0; set => constraints = value ? con | RigidbodyConstraints2D.FreezeRotation : con & ~RigidbodyConstraints2D.FreezeRotation; }
    internal static float AngleOf(Transform t) { var r = t.right; return MathF.Atan2(r.y, r.x); } B2.Pose Now { get { B2.b2_pose(ptr, out var p); return p; } }
    public Vector2 velocity { get { if (ptr == 0) return v0; var p = Now; return new(p.vx, p.vy); } set { v0 = value; if (ptr != 0) B2.b2_vel(ptr, value.x, value.y); } } public Vector2 linearVelocity { get => velocity; set => velocity = value; } public float linearVelocityX { get => velocity.x; set => velocity = new(value, velocity.y); } public float linearVelocityY { get => velocity.y; set => velocity = new(velocity.x, value); } public float angularVelocity { get => (ptr == 0 ? w0 : Now.w) * Mathf.Rad2Deg; set { w0 = value * Mathf.Deg2Rad; if (ptr != 0) B2.b2_spin(ptr, w0); } }
    public Vector2 position { get { if (ptr == 0) return transform.position; var p = Now; return new(p.x, p.y); } set { if (ptr == 0) { transform.position = new(value.x, value.y, transform.position.z); return; } var p = Now; B2.b2_move(ptr, value.x, value.y, p.angle); Put(value, p.angle); } } public float rotation { get => (ptr == 0 ? AngleOf(transform) : Now.angle) * Mathf.Rad2Deg; set { if (ptr == 0) { Turn(value * Mathf.Deg2Rad); return; } var p = Now; B2.b2_move(ptr, p.x, p.y, value * Mathf.Deg2Rad); Put(new(p.x, p.y), value * Mathf.Deg2Rad); } } void Jump(Vector2 p, float a) { from = to = p; fromA = toA = a; } /* put somewhere by a script: it wakes up, or it would hang in the air, and the object follows with the next step */ void Put(Vector2 p, float a) { B2.b2_awake(ptr, 1); Jump(p, a); eased = true; }
    void Turn(float a) => transform.rotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg);
    B2.Body Def() { var p = transform.position; return new() { type = type switch { RigidbodyType2D.Dynamic => 2, RigidbodyType2D.Kinematic => 1, _ => 0 }, x = p.x, y = p.y, angle = AngleOf(transform), drag = ld, angularDrag = ad, gravity = gs, fixedRot = freezeRotation ? 1 : 0, bullet = cd == CollisionDetectionMode2D.Continuous ? 1 : 0, sleep = sm == RigidbodySleepMode2D.NeverSleep ? 1 : 0, awake = sm == RigidbodySleepMode2D.StartAsleep ? 0 : 1 }; } void Set() { if (ptr != 0) B2.b2_body_set(ptr, Def()); }
    void Make() { if (ptr != 0) return; ptr = B2.b2_body(Def(), (ulong)GetInstanceID()); World2D.bodies[GetInstanceID()] = this; last = transform.position; lastA = AngleOf(transform); Jump(last, lastA); massDirty = true; if (v0 != Vector2.zero) velocity = v0; if (w0 != 0) B2.b2_spin(ptr, w0); } void Drop() { if (ptr == 0) return; foreach (var c in Colliders()) c.Clear(); foreach (var j in World2D.joints.Where(j => j.Holds(this)).ToArray()) j.Break(); B2.b2_body_del(ptr); ptr = 0; World2D.bodies.Remove(GetInstanceID()); }
    internal override void Enter() { if (!World2D.open || !sim) return; Make(); foreach (var c in Colliders()) c.Rebuild(); } internal override void Leave() { if (!World2D.open) return; var l = Colliders(); Drop(); gone = true; foreach (var c in l) if (c.entered && !c.destroyed) c.Rebuild(); gone = false; } internal bool gone; internal Collider2D[] Colliders() => GetComponentsInChildren<Collider2D>().Where(c => ReferenceEquals(c.FindBody(), this)).ToArray();
    float Weigh() { massDirty = false; return B2.b2_mass(ptr, auto ? 0 : m, 0); } /* a question to the physics must not move the picture of a body, or it stands still on that picture and leaps on the next */ internal void Pull(bool step) { if (ptr == 0) return; var p = transform.position; float a = AngleOf(transform); if ((p - last).sqrMagnitude > 1e-10f || MathF.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, lastA * Mathf.Rad2Deg)) > .01f) { B2.b2_move(ptr, p.x, p.y, a); B2.b2_awake(ptr, 1); last = p; lastA = a; Jump(p, a); } else if (eased && step) { transform.position = last = new(to.x, to.y, p.z); Turn(toA); lastA = AngleOf(transform); eased = false; } if (massDirty) Weigh(); }
    internal void Before() { if (ptr == 0) return; if (target is { } t) { var q = Now; B2.b2_target(ptr, t.p.x, t.p.y, t.a, Time.fixedDeltaTime); target = null; back = (new(q.vx, q.vy), q.w); } var n = Now; was = new(n.vx, n.vy); wasW = n.w; B2.b2_com(ptr, out _, out wasC); if ((con & RigidbodyConstraints2D.FreezePosition) != 0) { bool fx = (con & RigidbodyConstraints2D.FreezePositionX) != 0, fy = (con & RigidbodyConstraints2D.FreezePositionY) != 0; B2.b2_vel(ptr, fx ? 0 : n.vx, fy ? 0 : n.vy); } from = to; fromA = toA; } (Vector2, float)? back; internal Vector2 WasAt(Vector2 p) { var r = p - wasC; return was + new Vector2(-r.y, r.x) * wasW; }
    internal void Push(float x, float y, float a) { if ((con & RigidbodyConstraints2D.FreezePosition) != 0) { bool fx = (con & RigidbodyConstraints2D.FreezePositionX) != 0, fy = (con & RigidbodyConstraints2D.FreezePositionY) != 0; if (fx) x = to.x; if (fy) y = to.y; var n = Now; B2.b2_move(ptr, x, y, a); B2.b2_vel(ptr, fx ? 0 : n.vx, fy ? 0 : n.vy); } if (back is { } b) { back = null; if (type == RigidbodyType2D.Kinematic) { B2.b2_vel(ptr, 0, 0); B2.b2_spin(ptr, 0); } } to = new(x, y); toA = a; transform.position = last = new(x, y, transform.position.z); Turn(a); lastA = AngleOf(transform); eased = false; }
    internal void Show(float t) { if (ptr == 0 || interpolation == RigidbodyInterpolation2D.None || from == to && fromA == toA) return; var p = interpolation == RigidbodyInterpolation2D.Interpolate ? Vector2.Lerp(from, to, t) : to + (to - from) * t; float a = Mathf.LerpAngle(fromA * Mathf.Rad2Deg, toA * Mathf.Rad2Deg, interpolation == RigidbodyInterpolation2D.Interpolate ? t : 1 + t) * Mathf.Deg2Rad; transform.position = last = new(p.x, p.y, transform.position.z); Turn(a); lastA = AngleOf(transform); eased = true; }
    public void MovePosition(Vector2 position) => target = (position, target?.a ?? (ptr == 0 ? 0 : Now.angle), true); public void MoveRotation(float angle) => target = (target?.p ?? position, angle * Mathf.Deg2Rad, true); public void MovePositionAndRotation(Vector2 p, float deg) => target = (p, deg * Mathf.Deg2Rad, true); public void SetRotation(float angle) => rotation = angle;
    public void AddForce(Vector2 force, ForceMode2D mode = ForceMode2D.Force) { if (ptr == 0) return; Fresh(); B2.b2_force(ptr, force.x, force.y, 0, 0, mode == ForceMode2D.Impulse ? 1 : 0, 0); } public void AddRelativeForce(Vector2 relativeForce, ForceMode2D mode = ForceMode2D.Force) => AddForce(GetRelativeVector(relativeForce), mode); public void AddForceAtPosition(Vector2 force, Vector2 position, ForceMode2D mode = ForceMode2D.Force) { if (ptr == 0) return; Fresh(); B2.b2_force(ptr, force.x, force.y, position.x, position.y, mode == ForceMode2D.Impulse ? 1 : 0, 1); } public void AddForceX(float f, ForceMode2D m = ForceMode2D.Force) => AddForce(new(f, 0), m); public void AddForceY(float f, ForceMode2D m = ForceMode2D.Force) => AddForce(new(0, f), m); public void AddTorque(float torque, ForceMode2D mode = ForceMode2D.Force) { if (ptr == 0) return; Fresh(); B2.b2_torque(ptr, torque, mode == ForceMode2D.Impulse ? 1 : 0); } void Fresh() { if (massDirty) Weigh(); }
    public void Sleep() { if (ptr != 0) B2.b2_awake(ptr, 0); } public void WakeUp() { if (ptr != 0) B2.b2_awake(ptr, 1); } public bool IsSleeping() => ptr != 0 && Now.awake == 0; public bool IsAwake() => !IsSleeping(); public Vector2 GetPoint(Vector2 point) => Rot(point - position, -rotation); public Vector2 GetRelativePoint(Vector2 relativePoint) => position + Rot(relativePoint, rotation); public Vector2 GetVector(Vector2 vector) => Rot(vector, -rotation); public Vector2 GetRelativeVector(Vector2 relativeVector) => Rot(relativeVector, rotation); public Vector2 GetPointVelocity(Vector2 point) { var r = point - worldCenterOfMass; float w = angularVelocity * Mathf.Deg2Rad; return velocity + new Vector2(-r.y, r.x) * w; } internal static Vector2 Rot(Vector2 v, float deg) { var (s, c) = MathF.SinCos(deg * Mathf.Deg2Rad); return new(v.x * c - v.y * s, v.x * s + v.y * c); }
    public Vector2 centerOfMass { get { if (ptr == 0) return default; Fresh(); B2.b2_com(ptr, out var l, out _); return l; } } public Vector2 worldCenterOfMass { get { if (ptr == 0) return position; Fresh(); B2.b2_com(ptr, out _, out var w); return w; } } public float inertia { get { if (ptr == 0) return 0; Fresh(); return B2.b2_inertia(ptr); } } public int attachedColliderCount => Colliders().Length; public int GetAttachedColliders(List<Collider2D> results) { results.Clear(); results.AddRange(Colliders()); return results.Count; }
    public bool IsTouching(Collider2D collider) => Colliders().Any(x => x.IsTouching(collider)); public bool IsTouchingLayers(int layerMask = -1) => Colliders().Any(x => x.IsTouchingLayers(layerMask)); public int GetContacts(List<ContactPoint2D> contacts) { contacts.Clear(); var t = new List<ContactPoint2D>(); foreach (var c in Colliders()) { c.GetContacts(t); contacts.AddRange(t); } return contacts.Count; } public int GetContacts(ContactPoint2D[] contacts) { var l = new List<ContactPoint2D>(); GetContacts(l); int n = Math.Min(contacts.Length, l.Count); l.CopyTo(0, contacts, 0, n); return n; } public int Cast(Vector2 direction, List<RaycastHit2D> results, float dist = 10000) { results.Clear(); foreach (var c in Colliders()) { var t = new List<RaycastHit2D>(); c.Cast(direction, t, dist); results.AddRange(t.Where(h => h.rigidbody != this)); } results.Sort((a, b) => a.distance.CompareTo(b.distance)); return results.Count; } public int Cast(Vector2 direction, RaycastHit2D[] results, float distance = 10000) { var l = new List<RaycastHit2D>(); Cast(direction, l, distance); int n = Math.Min(results.Length, l.Count); l.CopyTo(0, results, 0, n); return n; } public int Cast(Vector2 direction, ContactFilter2D contactFilter, List<RaycastHit2D> results, float distance = 10000) { Cast(direction, results, distance); results.RemoveAll(h => (contactFilter.Mask & 1 << h.collider.gameObject.layer) == 0 || !contactFilter.useTriggers && h.collider.isTrigger); return results.Count; }

    private LayerMask exL;

    private LayerMask inL;

    private PhysicsMaterial2D mt;

    [Show]
    [Tooltip("Meets these layers even where the collision table says no")]
    public LayerMask includeLayers
    {
        get
        {
            return inL;
        }
        set
        {
            inL = value;
            Collider2D[] array = Colliders();
            for (int i = 0; i < array.Length; i++)
            {
                array[i].Refresh();
            }
        }
    }

    [Show]
    [Tooltip("Passes through these layers")]
    public LayerMask excludeLayers
    {
        get
        {
            return exL;
        }
        set
        {
            exL = value;
            Collider2D[] array = Colliders();
            for (int i = 0; i < array.Length; i++)
            {
                array[i].Refresh();
            }
        }
    }

    [Show]
    public PhysicsMaterial2D sharedMaterial
    {
        get
        {
            return mt;
        }
        set
        {
            mt = value;
            Collider2D[] array = Colliders();
            for (int i = 0; i < array.Length; i++)
            {
                array[i].Rebuild();
            }
        }
    }

    public Vector2 totalForce { get; set; }

    public float totalTorque { get; set; }

    public Vector2 ClosestPoint(Vector2 position)
    {
        Vector2 result = position;
        float num = float.MaxValue;
        Collider2D[] array = Colliders();
        for (int i = 0; i < array.Length; i++)
        {
            Vector2 vector = array[i].ClosestPoint(position);
            float sqrMagnitude = (vector - position).sqrMagnitude;
            if (sqrMagnitude < num)
            {
                num = sqrMagnitude;
                result = vector;
            }
        }
        return result;
    }

    public ColliderDistance2D Distance(Collider2D collider)
    {
        ColliderDistance2D result = default;
        bool flag = false;
        Collider2D[] array = Colliders();
        for (int i = 0; i < array.Length; i++)
        {
            ColliderDistance2D colliderDistance2D = array[i].Distance(collider);
            if (colliderDistance2D.isValid && (!flag || colliderDistance2D.distance < result.distance))
            {
                result = colliderDistance2D;
                flag = true;
            }
        }
        return result;
    }

    public Vector2 GetRelativePointVelocity(Vector2 relativePoint)
    {
        return GetPointVelocity(GetRelativePoint(relativePoint));
    }

    public bool OverlapPoint(Vector2 point)
    {
        return Colliders().Any((Collider2D c) => c.OverlapPoint(point));
    }

    public int OverlapCollider(ContactFilter2D contactFilter, List<Collider2D> results)
    {
        results.Clear();
        List<Collider2D> list = new List<Collider2D>();
        Collider2D[] array = Colliders();
        for (int i = 0; i < array.Length; i++)
        {
            Physics2D.OverlapCollider(array[i], contactFilter, list);
            foreach (Collider2D item in list)
            {
                if ((object)item.attachedRigidbody != this && !results.Contains(item))
                {
                    results.Add(item);
                }
            }
        }
        return results.Count;
    }

    public SlideResults Slide(Vector2 v, float dt, SlideMovement m)
    {
        SlideResults result = new SlideResults
        {
            remainingVelocity = v
        };
        if (m.useStartPosition)
        {
            position = m.startPosition;
        }
        Vector2 at = position;
        Collider2D[] cs = ((!(m.selectedCollider != null)) ? (from c in Colliders()
            where !c.isTrigger
            select c).ToArray() : new Collider2D[1] { m.selectedCollider });
        int mask = (m.useLayerMask ? ((int)m.layerMask) : (-1));
        Vector2 vector = v * dt;
        for (int num = 0; num < Math.Max(1, m.maxIterations); num++)
        {
            if (!(vector.magnitude > 1E-05f))
            {
                break;
            }
            result.iterationsUsed = num + 1;
            float magnitude = vector.magnitude;
            Vector2 vector2 = vector / magnitude;
            RaycastHit2D slideHit = Hit(vector2, magnitude);
            if ((object)slideHit.collider == null)
            {
                at += vector;
                vector = default;
                break;
            }
            float num2 = Mathf.Max(0f, slideHit.distance - 0.01f);
            at += vector2 * Mathf.Min(num2, magnitude);
            result.slideHit = slideHit;
            vector = vector2 * Mathf.Max(0f, magnitude - num2);
            if (Vector2.Angle(slideHit.normal, m.surfaceUp) <= m.surfaceSlideAngle || Vector2.Dot(vector, slideHit.normal) < 0f)
            {
                vector -= slideHit.normal * Vector2.Dot(vector, slideHit.normal);
            }
        }
        if (m.surfaceAnchor != default(Vector2))
        {
            RaycastHit2D surfaceHit = Hit(m.surfaceAnchor.normalized, m.surfaceAnchor.magnitude);
            if ((object)surfaceHit.collider != null && Vector2.Dot(v, m.surfaceUp) <= 0.01f)
            {
                at += m.surfaceAnchor.normalized * Mathf.Max(0f, surfaceHit.distance - 0.01f);
                result.surfaceHit = surfaceHit;
            }
        }
        if ((object)result.surfaceHit.collider == null && m.gravity != default(Vector2))
        {
            Vector2 vector3 = m.gravity * dt;
            float magnitude2 = vector3.magnitude;
            RaycastHit2D surfaceHit2 = Hit(vector3 / magnitude2, magnitude2);
            at += (((object)surfaceHit2.collider == null) ? vector3 : (vector3 / magnitude2 * Mathf.Max(0f, surfaceHit2.distance - 0.01f)));
            if ((object)surfaceHit2.collider != null)
            {
                result.surfaceHit = surfaceHit2;
            }
        }
        result.remainingVelocity = ((dt > 0f) ? (vector / dt) : default(Vector2));
        result.position = at;
        if (!m.useNoMove)
        {
            if (m.useSimulationMove)
            {
                MovePosition(at);
            }
            else
            {
                position = at;
            }
        }
        return result;
        RaycastHit2D Hit(Vector2 d, float far)
        {
            RaycastHit2D result2 = default;
            float num3 = float.MaxValue;
            Collider2D[] array = cs;
            foreach (Collider2D c in array)
            {
                foreach (Collider2D.Piece item in c.Pieces())
                {
                    foreach (RaycastHit2D item2 in Physics2D.Sweep(item.p.Select((Vector2 q) => c.World(q) + (at - position)).ToArray(), (item.kind < 2) ? item.radius : 0f, d, far + 0.01f, mask, trig: false))
                    {
                        if ((object)item2.collider.attachedRigidbody != this && !cs.Contains(item2.collider, null) && item2.distance < num3 && Vector2.Dot(item2.normal, d) < -0.0001f)
                        {
                            num3 = item2.distance;
                            result2 = item2;
                        }
                    }
                }
            }
            return result2;
        }
    }

    [Serializable]
    public struct SlideMovement
    {
        public int maxIterations;

        public float surfaceSlideAngle;

        public float gravitySlipAngle;

        public Vector2 surfaceUp;

        public Vector2 surfaceAnchor;

        public Vector2 gravity;

        public Vector2 startPosition;

        public bool useStartPosition;

        public bool useNoMove;

        public bool useSimulationMove;

        public LayerMask layerMask;

        public bool useLayerMask;

        public Collider2D selectedCollider;

        public SlideMovement()
        {
            startPosition = default;
            useStartPosition = false;
            useNoMove = false;
            useSimulationMove = false;
            useLayerMask = false;
            selectedCollider = null;
            maxIterations = 3;
            surfaceSlideAngle = (gravitySlipAngle = 90f);
            surfaceUp = Vector2.up;
            surfaceAnchor = new Vector2(0f, -0.5f);
            gravity = new Vector2(0f, -9.81f);
            layerMask = -1;
        }
    }

    public struct SlideResults
    {
        public Vector2 remainingVelocity;

        public Vector2 position;

        public int iterationsUsed;

        public RaycastHit2D slideHit;

        public RaycastHit2D surfaceHit;
    }
}
public abstract unsafe partial class Collider2D : Behaviour {
    internal readonly List<ulong> shapes = new(); bool chain; ulong own; Rigidbody2D body; bool trig, eff, comp; float dens = 1; PhysicsMaterial2D mat; Vector2 off; (Vector3 p, float a, Vector3 s) seen; int lay = -1; internal bool made;
    [Show] public bool isTrigger { get => trig; set { if (trig == value) return; trig = value; Rebuild(); } } [Show] public PhysicsMaterial2D sharedMaterial { get => mat; set { mat = value; Refresh(); } } [Show] public Vector2 offset { get => off; set { off = value; Rebuild(); } } [Show, Min(0)] public float density { get => dens; set { dens = value; Refresh(); if (body is not null) body.massDirty = true; } } [Show] public bool usedByEffector { get => eff; set { eff = value; Refresh(); } } public bool usedByComposite { get => comp; set { if (comp == value) return; op = value ? CompositeOperation.Merge : CompositeOperation.None; comp = value; Rebuild(); Whole()?.Rebuild(); } } public enum CompositeOperation { None, Merge, Intersect, Difference, Flip } CompositeOperation op; int order; [Show, Tooltip("How its shape joins the Composite Collider above it")] public CompositeOperation compositeOperation { get => op; set { if (op == value) return; op = value; comp = value != CompositeOperation.None; Rebuild(); Whole()?.Rebuild(); } } [Show, ShowIf("usedByComposite"), Tooltip("Lower ones join first")] public int compositeOrder { get => order; set { if (order == value) return; order = value; Whole()?.Rebuild(); } } public PhysicsMaterial2D material { get { if (mat == null || mat.guid != null) mat = new() { friction = friction, bounciness = bounciness }; return mat; } set => sharedMaterial = value; } public float friction
{
    get
    {
        PhysicsMaterial2D physicsMaterial2D = mat ?? attachedRigidbody?.sharedMaterial;
        if ((object)physicsMaterial2D == null || !(physicsMaterial2D != null))
        {
            return 0.4f;
        }
        return physicsMaterial2D.friction;
    }
} public float bounciness
{
    get
    {
        PhysicsMaterial2D physicsMaterial2D = mat ?? attachedRigidbody?.sharedMaterial;
        if ((object)physicsMaterial2D == null || !(physicsMaterial2D != null))
        {
            return 0f;
        }
        return physicsMaterial2D.bounciness;
    }
} public int shapeCount => shapes.Count; public CompositeCollider2D composite => comp ? Whole() : null;
    public Rigidbody2D attachedRigidbody => World2D.open && made ? body : FindBody(); internal Rigidbody2D FindBody() { for (var t = transform; t is not null; t = t.parentRaw) foreach (var c in t.gameObject.parts) if (c is Rigidbody2D { destroyed: false, gone: false } r) return r; return null; } CompositeCollider2D Whole() { for (var t = transform; t is not null; t = t.parentRaw) foreach (var c in t.gameObject.parts) if (c is CompositeCollider2D k && !ReferenceEquals(k, this) && k.enabled) return k; return null; }
    /// One solid piece in this object's own space. kind as in physics2d.cpp; 9 is a closed outline.
    internal readonly record struct Piece(int kind, Vector2[] p, float radius = 0); internal abstract IEnumerable<Piece> Pieces(); protected float Thick => 0;
    internal Vector2 World(Vector2 l) { var w = transform.TransformPoint(new Vector3(l.x + off.x, l.y + off.y, 0)); return new(w.x, w.y); } internal float Grow(bool x = true, bool y = true) { var s = transform.lossyScale; return Mathf.Max(x ? MathF.Abs(s.x) : 0, y ? MathF.Abs(s.y) : 0); }
    B2.Shape Def() { var e = eff ? GetComponent<Effector2D>() : null; bool one = e is PlatformEffector2D { enabled: true, useOneWay: true }; return new() { id = (ulong)GetInstanceID(), density = dens, friction = e is SurfaceEffector2D { enabled: true, useFriction: false, forceScale: < 1 } ? 0 : friction, bounce = e is SurfaceEffector2D { enabled: true, useBounce: false } ? 0 : bounciness, layer = gameObject.layer, trigger = trig ? 1 : 0, oneWay = one ? 1 : 0, up = one ? ((PlatformEffector2D)e).rotationalOffset * Mathf.Deg2Rad : 0, arc = one ? ((PlatformEffector2D)e).surfaceArc * Mathf.Deg2Rad : 0, belt = e is SurfaceEffector2D { enabled: true, forceScale: >= 1 } sf ? sf.Now : 0 }; }
    internal void Refresh()
{
    if (!World2D.open || shapes.Count == 0)
    {
        return;
    }
    B2.Shape p = Def();
    foreach (ulong shape in shapes)
    {
        B2.b2_shape_set(shape, in p);
    }
    lay = gameObject.layer;
    Masks();
}
    internal void Clear() { if (chain) { var seen = new HashSet<ulong>(); foreach (var s in shapes) B2.b2_chain_del(s); } else foreach (var s in shapes) B2.b2_shape_del(s); shapes.Clear(); chain = false; if (own != 0) { B2.b2_body_del(own); own = 0; } made = false; } internal void Lost() { shapes.Clear(); own = 0; made = false; chain = false; body = null; }
    internal unsafe void Rebuild()
{
    if (!World2D.open || !entered)
    {
        return;
    }
    Clear();
    Rigidbody2D rigidbody2D = body;
    if ((object)rigidbody2D != null && !rigidbody2D.destroyed)
    {
        body.massDirty = true;
    }
    body = FindBody();
    rigidbody2D = body;
    if (((object)rigidbody2D != null && !rigidbody2D.simulated) || (comp && (object)Whole() != null))
    {
        return;
    }
    Transform transform = base.transform;
    seen = (p: transform.position, a: Rigidbody2D.AngleOf(transform), s: transform.lossyScale);
    lay = gameObject.layer;
    ulong b;
    Vector2 vector;
    float num;
    if ((object)body != null)
    {
        if (body.ptr == 0L)
        {
            return;
        }
        b = body.ptr;
        vector = body.transform.position;
        num = Rigidbody2D.AngleOf(body.transform);
    }
    else
    {
        vector = transform.position;
        num = seen.a;
        B2.Body p = new B2.Body
        {
            x = vector.x,
            y = vector.y,
            angle = num,
            awake = 1
        };
        b = (own = B2.b2_body(in p, (ulong)GetInstanceID()));
    }
    made = true;
    (float Sin, float Cos) tuple = MathF.SinCos(0f - num);
    float item = tuple.Sin;
    float item2 = tuple.Cos;
    B2.Shape s = Def();
    foreach (Piece item3 in Pieces())
    {
        if (item3.p.Length == 0)
        {
            continue;
        }
        Vector2[] array = new Vector2[item3.p.Length];
        for (int i = 0; i < array.Length; i++)
        {
            Vector2 vector2 = World(item3.p[i]) - vector;
            array[i] = new Vector2(vector2.x * item2 - vector2.y * item, vector2.x * item + vector2.y * item2);
        }
        s.radius = item3.radius;
        fixed (Vector2* p2 = array)
        {
            if (item3.kind is 9 or 10)
            {
                chain = true;
                ulong[] array2 = new ulong[array.Length + 1];
                int count;
                fixed (ulong* o = array2)
                {
                    count = B2.b2_chain(b, p2, array.Length, in s, o, array2.Length, item3.kind == 9 ? 1 : 0);
                }
                shapes.AddRange(array2.Take(count));
            }
            else
            {
                ulong num2 = B2.b2_shape(b, item3.kind, p2, array.Length, in s);
                if (num2 != 0L)
                {
                    shapes.Add(num2);
                }
            }
        }
    }
    if ((int)outL != 0 || (int)inL != 0 || ((object)body != null && ((int)body.excludeLayers != 0 || (int)body.includeLayers != 0)))
    {
        Masks();
    }
    if ((object)body != null)
    {
        body.massDirty = true;
    }
}
    internal override void Enter() { if (!World2D.open) return; World2D.Add(this); Rebuild(); if (comp) Whole()?.Rebuild(); } internal override void Leave() { if (!World2D.open) return; World2D.Gone(this); Clear(); if (body is { destroyed: false }) body.massDirty = true; body = null; if (comp) Whole()?.Rebuild(); }
    internal virtual void Follow() { if (!made) return; if (lay != gameObject.layer) Refresh(); var t = transform; if (body is null) { var p = t.position; float a = Rigidbody2D.AngleOf(t); var s = t.lossyScale; if (s != seen.s) { Rebuild(); return; } if (p != seen.p || a != seen.a) { seen = (p, a, s); B2.b2_move(own, p.x, p.y, a); } } else if (t.lossyScale is var z && z != seen.s) Rebuild(); }
    public Bounds bounds { get { Vector2 a = new(1e9f, 1e9f), b = -a; foreach (var p in Pieces()) foreach (var v in p.kind == 10 ? p.p[1..^1] : p.p) { var w = World(v); var r = new Vector2(p.radius, p.radius); a = Vector2.Min(a, w - r); b = Vector2.Max(b, w + r); } return a.x > b.x ? new(transform.position, Vector3.zero) : new(new((a.x + b.x) / 2, (a.y + b.y) / 2, transform.position.z), new(b.x - a.x, b.y - a.y, 0)); } }
    public bool OverlapPoint(Vector2 point) { foreach (var s in shapes) if (B2.b2_test(s, point) != 0) return true; return false; } public Vector2 ClosestPoint(Vector2 position) { if (OverlapPoint(position)) return position; var best = position; float d = float.MaxValue; foreach (var s in shapes) { var q = B2.b2_closest(s, position); float e = (q - position).sqrMagnitude; if (e < d) { d = e; best = q; } } return best; } public ColliderDistance2D Distance(Collider2D collider) { var r = new ColliderDistance2D { distance = float.MaxValue }; foreach (var a in shapes) foreach (var b in collider.shapes) { B2.b2_gap(a, b, out var pa, out var pb, out var n, out var d); if (d < r.distance) r = new() { pointA = pa, pointB = pb, normal = n, distance = d, isValid = true }; } return r; }
    public bool IsTouching(Collider2D collider) => World2D.Touching(this, collider); public bool IsTouchingLayers(int layerMask = -1) => World2D.With(this).Any(c => (layerMask & 1 << c.gameObject.layer) != 0); public int GetContacts(List<ContactPoint2D> contacts) { contacts.Clear(); foreach (var c in World2D.With(this).ToArray()) if (World2D.Contact(this, c, out var q)) for (int k = 0; k < q.count; k++) contacts.Add(new() { point = k == 0 ? q.p0 : q.p1, normal = -q.n, separation = k == 0 ? q.s0 : q.s1, normalImpulse = k == 0 ? q.i0 : q.i1, tangentImpulse = k == 0 ? q.t0 : q.t1, collider = c, otherCollider = this }); return contacts.Count; } public int GetContacts(ContactPoint2D[] contacts) { var l = new List<ContactPoint2D>(); GetContacts(l); int n = Math.Min(contacts.Length, l.Count); l.CopyTo(0, contacts, 0, n); return n; } public int OverlapCollider(ContactFilter2D contactFilter, List<Collider2D> results) { results.Clear(); foreach (var p in Pieces()) foreach (var c in Physics2D.Over(p.p.Select(World).ToArray(), p.radius, contactFilter.Mask, contactFilter.useTriggers)) if (c != this && !results.Contains(c)) results.Add(c); return results.Count; } public int Overlap(List<Collider2D> o) => OverlapCollider(new ContactFilter2D().NoFilter(), o);
    public int Cast(Vector2 d, List<RaycastHit2D> o, float dist = 10000) { o.Clear(); d = d.normalized; foreach (var p in Pieces()) { if (p.kind == 9) continue; foreach (var h in Physics2D.Sweep(p.p.Select(World).ToArray(), p.radius, d, dist, -1, true)) if (h.collider != this && !o.Any(x => x.collider == h.collider)) o.Add(h); } o.Sort((a, b) => a.distance.CompareTo(b.distance)); return o.Count; } public int Cast(Vector2 direction, RaycastHit2D[] results, float distance = 10000) { var l = new List<RaycastHit2D>(); Cast(direction, l, distance); int n = Math.Min(results.Length, l.Count); l.CopyTo(0, results, 0, n); return n; } public int Raycast(Vector2 direction, RaycastHit2D[] results, float distance = 10000) { var l = Physics2D.RaycastAll(bounds.center, direction, distance).Where(h => h.collider != this).ToArray(); int n = Math.Min(results.Length, l.Length); Array.Copy(l, results, n); return n; }
    internal virtual void Draw() { foreach (var p in Pieces()) { float z = transform.position.z; Vector3 W(Vector2 v) { var w = World(v); return new(w.x, w.y, z); } if (p.kind == 0) Gizmos.DrawCircle(W(p.p[0]), Vector3.forward, p.radius, 40); else if (p.kind == 1) { var a = W(p.p[0]); var b = W(p.p[1]); var d = (b - a).normalized; if (d == Vector3.zero) { Gizmos.DrawCircle(a, Vector3.forward, p.radius, 40); continue; } var n = new Vector3(-d.y, d.x, 0) * p.radius; Gizmos.DrawLine(a + n, b + n); Gizmos.DrawLine(a - n, b - n); for (int k = 0; k < 2; k++) { var c = k == 0 ? b : a; var f = k == 0 ? d : -d; var e = new Vector3(-f.y, f.x, 0); for (int i = 0; i < 12; i++) { float u = MathF.PI * i / 12, v = MathF.PI * (i + 1) / 12; Gizmos.DrawLine(c + (e * MathF.Cos(u) + f * MathF.Sin(u)) * p.radius, c + (e * MathF.Cos(v) + f * MathF.Sin(v)) * p.radius); } } } else if (p.kind == 3) Gizmos.DrawLine(W(p.p[0]), W(p.p[1])); else if (p.kind == 10) for (int i = 1; i + 2 < p.p.Length; i++) Gizmos.DrawLine(W(p.p[i]), W(p.p[i + 1])); else for (int i = 0; i < p.p.Length; i++) Gizmos.DrawLine(W(p.p[i]), W(p.p[(i + 1) % p.p.Length])); } }
    /// Lets a new collider start with the size of the object's sprite.
    /// How many times larger a tiled or sliced sprite is drawn than its picture, or null.
    protected Vector2? Stretched() { if (gameObject.parts.OfType<SpriteRenderer>().FirstOrDefault() is { } r && r.sprite != null && r.drawMode != SpriteDrawMode.Simple && r.sprite.bounds.size is { x: > 1e-5f, y: > 1e-5f } b) return new(r.size.x / b.x, r.size.y / b.y); return null; } Vector2? tiled; internal void Tiling() { if (this is not (BoxCollider2D { autoTiling: true } or PolygonCollider2D { autoTiling: true })) return; var t = Stretched(); if (t != tiled) { tiled = t; Rebuild(); } }
    protected (Vector2 c, Vector2 s)? Sprite() { if (gameObject.parts.OfType<SpriteRenderer>().FirstOrDefault() is { } r && r.sprite != null) { var b = r.localBounds; return (b.center, b.size); } return null; }

    private LayerMask outL;

    private LayerMask inL;

    private int prio;

    [Show]
    [Tooltip("Decides when two colliders do not agree: the higher number wins")]
    public int layerOverridePriority
    {
        get
        {
            return prio;
        }
        set
        {
            prio = value;
            Refresh();
        }
    }

    [Show]
    [Tooltip("Meets these layers even where the collision table says no")]
    public LayerMask includeLayers
    {
        get
        {
            return inL;
        }
        set
        {
            inL = value;
            Refresh();
        }
    }

    [Show]
    [Tooltip("Passes through these layers")]
    public LayerMask excludeLayers
    {
        get
        {
            return outL;
        }
        set
        {
            outL = value;
            Refresh();
        }
    }

    public Mesh CreateMesh(bool useBodyPosition, bool useBodyRotation)
    {
        List<Vector3> list = new List<Vector3>();
        List<int> list2 = new List<int>();
        foreach (Piece p in Pieces())
        {
            Vector2[] array = ((p.kind == 0) ? (from i in Enumerable.Range(0, 24)
                select p.p[0] + new Vector2(MathF.Cos((float)i * ((float)Math.PI * 2f) / 24f), MathF.Sin((float)i * ((float)Math.PI * 2f) / 24f)) * p.radius).ToArray() : p.p);
            if (array.Length >= 3)
            {
                int count = list.Count;
                Vector2[] array2 = array;
                foreach (Vector2 l in array2)
                {
                    Vector2 vector = World(l);
                    list.Add(new Vector3(vector.x, vector.y, 0f));
                }
                int[] array3 = Polygon.Triangulate(array);
                foreach (int num2 in array3)
                {
                    list2.Add(count + num2);
                }
            }
        }
        Mesh mesh = new Mesh();
        mesh.name = "Collider";
        mesh.rawVertices = list.ToArray();
        mesh.triangles = list2.ToArray();
        mesh.RecalculateNormals();
        return mesh;
    }

    private void Masks()
    {
        bool flag = false;
        int ex = (int)outL | (int)(attachedRigidbody?.excludeLayers ?? ((LayerMask)0));
        int inc = (int)inL | (int)(attachedRigidbody?.includeLayers ?? ((LayerMask)0));
        foreach (ulong shape in shapes)
        {
            flag |= B2.b2_shape_masks(shape, (uint)ex, (uint)inc, prio) == 1;
        }
        if (flag)
        {
            World2D.Layers();
        }
    }
}
public sealed class BoxCollider2D : Collider2D { bool tile; [Show, Tooltip("Follows the size of a tiled or sliced Sprite Renderer")] public bool autoTiling { get => tile; set { tile = value; Rebuild(); } } Vector2 sz = Vector2.one; float er; [Show] public Vector2 size { get => sz; set { sz = value; Rebuild(); } } [Show, Min(0)] public float edgeRadius { get => er; set { er = value; Rebuild(); } } internal override IEnumerable<Piece> Pieces() { var sz = tile && Stretched() is { } ts ? new Vector2(this.sz.x * ts.x, this.sz.y * ts.y) : this.sz; float x = Mathf.Max(MathF.Abs(sz.x), 1e-3f) / 2, y = Mathf.Max(MathF.Abs(sz.y), 1e-3f) / 2; yield return new(2, [new(-x, -y), new(x, -y), new(x, y), new(-x, y)], er); } internal override void Added() { if (Sprite() is { } s) { offset = s.c; size = s.s; } } }
public sealed class CircleCollider2D : Collider2D { float r = .5f; [Show, Min(.0001f)] public float radius { get => r; set { r = value; Rebuild(); } } internal override IEnumerable<Piece> Pieces() { yield return new(0, [Vector2.zero], Mathf.Max(r * Grow(), 1e-4f)); } internal override void Added() { if (Sprite() is { } s) { offset = s.c; radius = Mathf.Max(s.s.x, s.s.y) / 2; } } }
public enum CapsuleDirection2D { Vertical, Horizontal } public sealed class CapsuleCollider2D : Collider2D { Vector2 sz = new(1, 2); CapsuleDirection2D dir; [Show] public Vector2 size { get => sz; set { sz = value; Rebuild(); } } [Show] public CapsuleDirection2D direction { get => dir; set { dir = value; Rebuild(); } } internal override IEnumerable<Piece> Pieces() { var s = transform.lossyScale; float w = MathF.Abs(sz.x * s.x), h = MathF.Abs(sz.y * s.y); bool v = dir == CapsuleDirection2D.Vertical; float r = Mathf.Max((v ? w : h) / 2, 1e-4f), l = Mathf.Max(0, (v ? h : w) / 2 - r), k = v ? MathF.Abs(s.y) : MathF.Abs(s.x); l = k > 1e-6f ? l / k : 0; yield return new(1, v ? [new(0, -l), new(0, l)] : [new(-l, 0), new(l, 0)], r); } internal override void Added() { if (Sprite() is { } s) { offset = s.c; dir = s.s.x > s.s.y ? CapsuleDirection2D.Horizontal : CapsuleDirection2D.Vertical; size = s.s; } } }
public sealed partial class PolygonCollider2D : Collider2D { bool tile; [Show, Tooltip("Follows the size of a tiled or sliced Sprite Renderer")] public bool autoTiling { get => tile; set { tile = value; Rebuild(); } } /// An even shape with so many sides.
    public void CreatePrimitive(int sides, Vector2? scale = null, Vector2? at = null) { if (sides < 3) throw new ArgumentOutOfRangeException(nameof(sides), "A shape needs 3 sides or more"); var k = scale ?? Vector2.one; if (at is { } o) offset = o; paths = [Enumerable.Range(0, sides).Select(i => { float t = MathF.PI / 2 + i * MathF.Tau / sides; return new Vector2(MathF.Cos(t) * k.x, MathF.Sin(t) * k.y); }).ToArray()]; } List<Vector2[]> ps = new() { new Vector2[] { new(0, .5f), new(-.5f, -.5f), new(.5f, -.5f) } }; [Show] public List<Vector2[]> paths { get => ps; set { ps = value ?? new(); Rebuild(); } } public Vector2[] points { get => ps.Count > 0 ? (Vector2[])ps[0].Clone() : []; set { if (ps.Count == 0) ps.Add(value); else ps[0] = value; Rebuild(); } } public int pathCount { get => ps.Count; set { while (ps.Count < value) ps.Add([]); while (ps.Count > value) ps.RemoveAt(ps.Count - 1); Rebuild(); } } public Vector2[] GetPath(int index) => ps[index]; public void SetPath(int index, Vector2[] points) { ps[index] = points; Rebuild(); } public void SetPath(int index, List<Vector2> points) => SetPath(index, points.ToArray()); public int GetTotalPointCount() => ps.Sum(p => p.Length); internal override IEnumerable<Piece> Pieces() { var ts = tile ? Stretched() ?? Vector2.one : Vector2.one; foreach (var p in ps) foreach (var c in Convex.Split(ts == Vector2.one ? p : p.Select(v => new Vector2(v.x * ts.x, v.y * ts.y)).ToArray())) yield return new(2, c); } internal override void Draw() { float z = transform.position.z; foreach (var p in ps) for (int i = 0; i < p.Length; i++) { var a = World(p[i]); var b = World(p[(i + 1) % p.Length]); Gizmos.DrawLine(new(a.x, a.y, z), new(b.x, b.y, z)); } } internal override void Added() { if (gameObject.parts.OfType<SpriteRenderer>().FirstOrDefault() is { } r && r.sprite != null) paths = r.sprite.shapes.Select(s => (Vector2[])s.Clone()).ToList(); } }
public sealed partial class EdgeCollider2D : Collider2D { float er; [Show, Min(0), Tooltip("Makes the line thick")] public float edgeRadius { get => er; set { er = value; Rebuild(); } } Vector2[] ps = [new(-.5f, 0), new(.5f, 0)]; [Show] public Vector2[] points { get => (Vector2[])ps.Clone(); set { ps = (Vector2[])value?.Clone() ?? []; Rebuild(); } } public int pointCount => ps.Length; public int edgeCount => Math.Max(0, ps.Length - 1); public bool SetPoints(List<Vector2> p) { points = p.ToArray(); return true; } internal override IEnumerable<Piece> Pieces() { if (Ghosts && er <= 0 && ps.Length > 1) { var c = Chain(); yield return new(10, c); yield return new(10, [.. c.Reverse()]); yield break; } for (int i = 0; i + 1 < ps.Length; i++) yield return er > 0 ? new(1, [ps[i], ps[i + 1]], er * Grow()) : new(3, [ps[i], ps[i + 1]]); } }
/// Joins the colliders under it that ask for it into one smooth outline.
public sealed class CompositeCollider2D : Collider2D { public enum GeometryType { Outlines, Polygons } public enum GenerationType { Synchronous, Manual } GeometryType g; GenerationType gen; float far = .0005f, off0 = .00005f, er; List<Vector2[]> made0; bool ask = true;
    [Show] public GeometryType geometryType { get => g; set { g = value; Rebuild(); } } [Show, Tooltip("Manual waits for GenerateGeometry in a script")] public GenerationType generationType { get => gen; set => gen = value; } [Show, Min(0), Tooltip("Points nearer to each other than this become one")] public float vertexDistance { get => far; set { far = value; ask = true; Rebuild(); } } [Show, Min(0), Tooltip("Gaps narrower than this are closed")] public float offsetDistance { get => off0; set { off0 = value; ask = true; Rebuild(); } } [Show, Min(0), ShowIf("geometryType", GeometryType.Outlines)] public float edgeRadius { get => er; set { er = value; Rebuild(); } }
    public void GenerateGeometry() { ask = true; Rebuild(); } public int pathCount => Made().Count; public int pointCount => Made().Sum(p => p.Length); public int GetPathPointCount(int index) => Made()[index].Length; public int GetPath(int index, Vector2[] points) { var p = Made()[index]; int n = Math.Min(p.Length, points.Length); Array.Copy(p, points, n); return n; } public int GetPath(int index, List<Vector2> points) { points.Clear(); points.AddRange(Made()[index]); return points.Count; } List<Vector2[]> Made() => made0 ??= Join();
    static Vector2[] Ring(Piece p, List<Vector2> w) { if (p.kind == 0) { var o = w[0]; return Enumerable.Range(0, 24).Select(i => o + new Vector2(MathF.Cos(i * MathF.Tau / 24), MathF.Sin(i * MathF.Tau / 24)) * p.radius).ToArray(); } if (p.kind == 1) { var a = w[0]; var b = w[1]; float t = MathF.Atan2(b.y - a.y, b.x - a.x) - MathF.PI / 2; return Enumerable.Range(0, 26).Select(i => { float u = t + (i % 26) * MathF.PI / 12.5f; return (i < 13 ? b : a) + new Vector2(MathF.Cos(u), MathF.Sin(u)) * p.radius; }).ToArray(); } return p.kind is 3 or 10 ? null : w.ToArray(); }
    /// The shapes of the children, joined in their order, as closed outlines in this object's own space.
    List<Vector2[]> Join() { var inv = transform.worldToLocalMatrix; Vector2 L(Vector2 w) { var p = inv.MultiplyPoint3x4(new(w.x, w.y, transform.position.z)); return new(p.x - offset.x, p.y - offset.y); } var all = new PathsD();
        foreach (var c in GetComponentsInChildren<Collider2D>().Where(c => !ReferenceEquals(c, this) && c.usedByComposite && c.enabled).OrderBy(c => c.compositeOrder)) { var one = new PathsD(); foreach (var p in c.Pieces()) { if (Ring(p, p.p.Select(v => c.World(v)).ToList()) is not { } r) continue; var q = r.Select(L).ToArray(); if (Polygon.Area(q) < 0) Array.Reverse(q); one.Add(new PathD(q.Select(v => new PointD(v.x, v.y)))); } if (one.Count == 0) continue; all = Clipper.BooleanOp(c.compositeOperation switch { CompositeOperation.Intersect => ClipType.Intersection, CompositeOperation.Difference => ClipType.Difference, CompositeOperation.Flip => ClipType.Xor, _ => ClipType.Union }, all, one, FillRule.NonZero, 4); }
        if (all.Count == 0) return []; if (off0 > .001f) all = Clipper.InflatePaths(Clipper.InflatePaths(all, off0, JoinType.Miter, EndType.Polygon, 2, 4), -off0, JoinType.Miter, EndType.Polygon, 2, 4); return Clipper.SimplifyPaths(all, Math.Max(.002, far)).Where(p => p.Count >= 3).Select(p => p.Select(v => new Vector2((float)v.x, (float)v.y)).ToArray()).ToList(); }
    internal override IEnumerable<Piece> Pieces() { if (gen == GenerationType.Synchronous || ask || made0 == null) { ask = false; made0 = Join(); } if (g == GeometryType.Outlines) { foreach (var p in made0) { yield return Outline(p); if (er > 0) for (int i = 0; i < p.Length; i++) yield return new(1, [p[i], p[(i + 1) % p.Length]], er * Grow()); } yield break; }
        foreach (var (outer, holes) in Nest(made0)) foreach (var x in Convex.Split(Polygon.Bridge(outer, holes))) yield return new(2, x); }
    static IEnumerable<(Vector2[] o, List<Vector2[]> h)> Nest(List<Vector2[]> l) { var outs = l.Where(p => Polygon.Area(p) > 0).ToList(); var inner = l.Where(p => Polygon.Area(p) < 0).ToList(); foreach (var o in outs) yield return (o, inner.Where(h => Polygon.Contains(o, h[0]) && !outs.Any(q => !ReferenceEquals(q, o) && Polygon.Contains(q, h[0]) && Math.Abs(Polygon.Area(q)) < Math.Abs(Polygon.Area(o)))).ToList()); }
    internal static Piece Outline(Vector2[] p) { if (p.Length == 3) p = [p[0], (p[0] + p[1]) / 2, p[1], p[2]]; return new(9, p); } }
/// Cuts any simple outline into convex pieces of at most eight corners.
static class Convex { internal static List<Vector2[]> Split(Vector2[] p) { var o = new List<Vector2[]>(); if (p.Length < 3) return o; var q = Polygon.Area(p) < 0 ? p.Reverse().ToArray() : p; if (q.Length <= 8 && Is(q)) { o.Add(q); return o; } var t = Polygon.Triangulate(q); var l = new List<List<int>>(); for (int i = 0; i < t.Length; i += 3) l.Add([t[i], t[i + 2], t[i + 1]]);
        for (bool again = true; again;) { again = false; for (int i = 0; i < l.Count && !again; i++) for (int j = i + 1; j < l.Count && !again; j++) { var a = l[i]; var b = l[j]; if (a.Count + b.Count - 2 > 8) continue; for (int k = 0; k < a.Count && !again; k++) { int u = a[k], v = a[(k + 1) % a.Count]; int m = b.IndexOf(v); if (m < 0 || b[(m + 1) % b.Count] != u) continue; var c = new List<int>(); for (int z = 0; z < a.Count; z++) c.Add(a[(k + 1 + z) % a.Count]); for (int z = 2; z < b.Count; z++) c.Add(b[(m + z) % b.Count]); if (!Is(c.Select(x => q[x]).ToArray())) continue; l[i] = c; l.RemoveAt(j); again = true; } } } foreach (var c in l) o.Add(c.Select(x => q[x]).ToArray()); return o; }
    static bool Is(Vector2[] p) { for (int i = 0; i < p.Length; i++) { var a = p[i]; var b = p[(i + 1) % p.Length]; var c = p[(i + 2) % p.Length]; if ((b.x - a.x) * (c.y - b.y) - (b.y - a.y) * (c.x - b.x) < -1e-6f) return false; } return true; } }
