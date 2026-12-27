using System; using System.Collections.Generic; using System.Linq;
namespace Star3D;
[Serializable] public struct JointMotor2D { public float motorSpeed, maxMotorTorque; } [Serializable] public struct JointAngleLimits2D { public float min, max; } [Serializable] public struct JointTranslationLimits2D { public float min, max; } [Serializable] public struct JointSuspension2D { public float dampingRatio, frequency, angle; } public enum JointLimitState2D { Inactive, LowerLimit, UpperLimit, EqualLimits } public enum JointBreakAction2D { Ignore, CallbackOnly, Disable, Destroy }
/// Ties this body to another one, or to a point of the world.
[RequireComponent(typeof(Rigidbody2D))] public abstract class Joint2D : Behaviour {
    internal ulong ptr; ulong anchorBody; Rigidbody2D other; bool coll; [Show] public Rigidbody2D connectedBody { get => other; set { other = value; Remake(); } } [Show] public bool enableCollision { get => coll; set { coll = value; Remake(); } } [Show] public float breakForce { get; set; } = float.PositiveInfinity; [Show] public float breakTorque { get; set; } = float.PositiveInfinity; [Show] public JointBreakAction2D breakAction { get; set; } = JointBreakAction2D.Destroy; public Rigidbody2D attachedRigidbody => GetComponent<Rigidbody2D>(); public Vector2 reactionForce => GetReactionForce(0); public float reactionTorque => GetReactionTorque(0); public Vector2 GetReactionForce(float dt) { if (ptr == 0) return default; B2.b2_joint_load(ptr, out var f, out _); return f; } public float GetReactionTorque(float dt) { if (ptr == 0) return 0; B2.b2_joint_load(ptr, out Vector2 _, out float t); return t; }
    internal bool Holds(Rigidbody2D r) => ptr != 0 && (ReferenceEquals(r, attachedRigidbody) || ReferenceEquals(r, other)); internal void Break() { if (ptr != 0) B2.b2_joint_del(ptr); ptr = 0; if (anchorBody != 0) B2.b2_body_del(anchorBody); anchorBody = 0; }
    internal override void Enter() { if (!World2D.open) return; if (!World2D.joints.Contains(this)) World2D.joints.Add(this); Make(); } internal override void Leave() { if (!World2D.open) return; Break(); World2D.joints.Remove(this); } protected void Remake() { if (World2D.open && entered) { Break(); Make(); } }
    internal static Vector2 In(Rigidbody2D r, Vector2 l) => (Vector2)(Vector3)r.transform.TransformPoint(new Vector3(l.x, l.y, 0)); internal static Vector2 To(Rigidbody2D r, Vector2 w) => r == null ? w : Rigidbody2D.Rot(w - r.position, -r.rotation);
    protected Vector2 Me(Vector2 anchor) => In(attachedRigidbody, anchor); protected Vector2 Other(Vector2 anchor) => other == null ? anchor : In(other, anchor); internal abstract int Fill(ref B2.JointDef d); protected virtual bool Swap => true;
    void Make() { var me = attachedRigidbody; if (ptr != 0 || me == null || me.ptr == 0 || other != null && other.ptr == 0) return; ulong o = other != null ? other.ptr : anchorBody = B2.b2_body(new() { awake = 1 }, 0); var d = new B2.JointDef { collide = coll ? 1 : 0, axis = new(1, 0) }; int k = Fill(ref d); d.a = To(other, d.a); d.b = To(me, d.b); d.axis = other == null ? d.axis : Rigidbody2D.Rot(d.axis, -other.rotation); ptr = B2.b2_joint(k, o, me.ptr, d); me.WakeUp(); if (other != null) other.WakeUp(); }
    internal virtual void Before(float dt) { if (ptr == 0) Make(); } internal void After() { if (ptr == 0 || float.IsInfinity(breakForce) && float.IsInfinity(breakTorque)) return; B2.b2_joint_load(ptr, out var f, out var t); if (f.magnitude <= breakForce && MathF.Abs(t) <= breakTorque) return; if (breakAction == JointBreakAction2D.Ignore) return; Runtime.Notify(gameObject, "OnJointBreak2D", this); if (breakAction == JointBreakAction2D.Disable) enabled = false; else if (breakAction == JointBreakAction2D.Destroy) Destroy(this); }
    protected float Turn => (attachedRigidbody.rotation - (other == null ? 0 : other.rotation)) * Mathf.Deg2Rad; internal virtual void Draw() { var me = attachedRigidbody; if (me == null) return; var (a, b) = Ends(); float z = transform.position.z; Gizmos.DrawLine(new(a.x, a.y, z), new(b.x, b.y, z)); float s = .06f; Gizmos.DrawCircle(new(a.x, a.y, z), Vector3.forward, s, 16); Gizmos.DrawCircle(new(b.x, b.y, z), Vector3.forward, s, 16); } protected virtual (Vector2 a, Vector2 b) Ends() => (transform.position, other != null ? other.transform.position : transform.position);
}
public abstract class AnchoredJoint2D : Joint2D { Vector2 an, ca; bool au = true; [Show] public Vector2 anchor { get => an; set { an = value; Remake(); } } [Show] public Vector2 connectedAnchor { get => ca; set { ca = value; Remake(); } } [Show] public bool autoConfigureConnectedAnchor { get => au; set { au = value; Remake(); } } protected (Vector2, Vector2) Anchors() { var m = Me(an); return (au ? m : Other(ca), m); } protected override (Vector2, Vector2) Ends() => Anchors(); }
public sealed class DistanceJoint2D : AnchoredJoint2D { float d = 1; bool auto = true, max; [Show] public bool autoConfigureDistance { get => auto; set { auto = value; Remake(); } } [Show, Min(.005f)] public float distance { get => d; set { d = value; Remake(); } } [Show] public bool maxDistanceOnly { get => max; set { max = value; Remake(); } } internal override int Fill(ref B2.JointDef o) { (o.a, o.b) = autoConfigureConnectedAnchor && connectedBody != null ? (Other(connectedAnchor), Me(anchor)) : (Other(connectedAnchor), Me(anchor)); if (auto) d = Mathf.Max(.005f, (o.a - o.b).magnitude); o.length = d; if (max) { o.limit = 1; o.spring = 1; o.hz = 0; o.lo = 0; o.hi = d; } return 0; } protected override (Vector2, Vector2) Ends() => (Other(connectedAnchor), Me(anchor)); }
public sealed class SpringJoint2D : AnchoredJoint2D { float d = 1, dr, f = 1; bool auto = true; [Show] public bool autoConfigureDistance { get => auto; set { auto = value; Remake(); } } [Show, Min(.005f)] public float distance { get => d; set { d = value; Remake(); } } [Show, Range(0, 1)] public float dampingRatio { get => dr; set { dr = value; Remake(); } } [Show, Min(0)] public float frequency { get => f; set { f = value; Remake(); } } internal override int Fill(ref B2.JointDef o) { o.a = Other(connectedAnchor); o.b = Me(anchor); if (auto) d = Mathf.Max(.005f, (o.a - o.b).magnitude); o.length = d; o.spring = 1; o.hz = f; o.damp = dr; return 0; } protected override (Vector2, Vector2) Ends() => (Other(connectedAnchor), Me(anchor)); }
public sealed class HingeJoint2D : AnchoredJoint2D { bool um, ul; JointMotor2D m = new() { maxMotorTorque = 10000 }; JointAngleLimits2D l = new() { min = 0, max = 359 }; float zero; [Show] public bool useMotor { get => um; set { um = value; Remake(); } } [Show] public JointMotor2D motor { get => m; set { m = value; Remake(); } } [Show] public bool useLimits { get => ul; set { ul = value; Remake(); } } [Show] public JointAngleLimits2D limits { get => l; set { l = value; Remake(); } } internal override int Fill(ref B2.JointDef o) { (o.a, o.b) = Anchors(); if (!made) { zero = Turn; made = true; } o.angle = zero; o.motor = um ? 1 : 0; o.speed = m.motorSpeed * Mathf.Deg2Rad; o.torque = m.maxMotorTorque; o.limit = ul ? 1 : 0; o.lo = Mathf.Min(l.min, l.max) * Mathf.Deg2Rad; o.hi = Mathf.Max(l.min, l.max) * Mathf.Deg2Rad; return 1; } bool made; internal override void Leave() { base.Leave(); made = false; } public float jointAngle => ptr == 0 ? 0 : B2.b2_joint_at(ptr) * Mathf.Rad2Deg; public float jointSpeed => attachedRigidbody.angularVelocity - (connectedBody == null ? 0 : connectedBody.angularVelocity); public JointLimitState2D limitState => !ul ? JointLimitState2D.Inactive : jointAngle <= l.min + .5f ? JointLimitState2D.LowerLimit : jointAngle >= l.max - .5f ? JointLimitState2D.UpperLimit : JointLimitState2D.Inactive; public float GetMotorTorque(float _) => reactionTorque; }
public sealed class SliderJoint2D : AnchoredJoint2D { float ang; bool um, ul; JointMotor2D m = new() { maxMotorTorque = 10000 }; JointTranslationLimits2D l; [Show] public float angle { get => ang; set { ang = value; Remake(); } } [Show] public bool useMotor { get => um; set { um = value; Remake(); } } [Show] public JointMotor2D motor { get => m; set { m = value; Remake(); } } [Show] public bool useLimits { get => ul; set { ul = value; Remake(); } } [Show] public JointTranslationLimits2D limits { get => l; set { l = value; Remake(); } } internal override int Fill(ref B2.JointDef o) { (o.a, o.b) = Anchors(); o.angle = Turn; o.axis = Rigidbody2D.Rot(new(1, 0), ang + (connectedBody == null ? 0 : connectedBody.rotation)); o.motor = um ? 1 : 0; o.speed = m.motorSpeed; o.force = m.maxMotorTorque; o.limit = ul ? 1 : 0; o.lo = Mathf.Min(l.min, l.max); o.hi = Mathf.Max(l.min, l.max); return 2; } public float jointTranslation => ptr == 0 ? 0 : B2.b2_joint_at(ptr); }
public sealed class FixedJoint2D : AnchoredJoint2D { float dr, f; [Show, Range(0, 1)] public float dampingRatio { get => dr; set { dr = value; Remake(); } } [Show, Min(0)] public float frequency { get => f; set { f = value; Remake(); } } internal override int Fill(ref B2.JointDef o) { (o.a, o.b) = Anchors(); o.angle = Turn; o.hz = f; o.damp = dr; return 3; } }
public sealed class WheelJoint2D : AnchoredJoint2D { JointSuspension2D s = new() { dampingRatio = .7f, frequency = 2, angle = 90 }; bool um; JointMotor2D m = new() { maxMotorTorque = 10000 }; [Show] public JointSuspension2D suspension { get => s; set { s = value; Remake(); } } [Show] public bool useMotor { get => um; set { um = value; Remake(); } } [Show] public JointMotor2D motor { get => m; set { m = value; Remake(); } }
    internal override int Fill(ref B2.JointDef o) { (o.a, o.b) = Anchors(); o.axis = Rigidbody2D.Rot(new(1, 0), s.angle + (connectedBody == null ? 0 : connectedBody.rotation)); o.spring = 1; o.hz = s.frequency; o.damp = s.dampingRatio; o.motor = um ? 1 : 0; o.speed = m.motorSpeed * Mathf.Deg2Rad; o.torque = m.maxMotorTorque; return 4; } public float jointSpeed => attachedRigidbody.angularVelocity; }
public sealed class RelativeJoint2D : Joint2D { float mf = 10000, mt = 10000, cs = .3f, ao; bool auto = true; Vector2 lo; [Show, Min(0)] public float maxForce { get => mf; set { mf = value; Remake(); } } [Show, Min(0)] public float maxTorque { get => mt; set { mt = value; Remake(); } } [Show, Range(0, 1)] public float correctionScale { get => cs; set { cs = value; Remake(); } } [Show] public bool autoConfigureOffset { get => auto; set { auto = value; Remake(); } } [Show] public Vector2 linearOffset { get => lo; set { lo = value; Remake(); } } [Show] public float angularOffset { get => ao; set { ao = value; Remake(); } } internal override int Fill(ref B2.JointDef o) { if (auto) { lo = To(connectedBody, attachedRigidbody.position); ao = Turn * Mathf.Rad2Deg; } o.offset = lo; o.angle = ao * Mathf.Deg2Rad; o.force = mf; o.torque = mt; o.rate = cs; return 5; } }
public sealed class FrictionJoint2D : AnchoredJoint2D { float mf = 1, mt = 1; [Show, Min(0)] public float maxForce { get => mf; set { mf = value; Remake(); } } [Show, Min(0)] public float maxTorque { get => mt; set { mt = value; Remake(); } } internal override int Fill(ref B2.JointDef o) { o.offset = To(connectedBody, attachedRigidbody.position); o.angle = Turn; o.force = mf; o.torque = mt; o.rate = 0; return 5; } }
public sealed class TargetJoint2D : Joint2D { Vector2 an, tg; float mf = 10000, dr = 1, f = 5; bool auto = true; [Show] public Vector2 anchor { get => an; set { an = value; Remake(); } } [Show] public Vector2 target { get => tg; set { tg = value; auto = false; if (ptr != 0) { B2.b2_joint_target(ptr, value); attachedRigidbody.WakeUp(); } } } [Show] public bool autoConfigureTarget { get => auto; set { auto = value; Remake(); } } [Show, Min(0)] public float maxForce { get => mf; set { mf = value; Remake(); } } [Show, Range(0, 1)] public float dampingRatio { get => dr; set { dr = value; Remake(); } } [Show, Min(0)] public float frequency { get => f; set { f = value; Remake(); } } internal override int Fill(ref B2.JointDef o) { var w = Me(an); o.offset = w; o.hz = f; o.damp = dr; o.force = mf; if (auto) tg = w; again = true; return 6; } bool again; internal override void Before(float dt) { base.Before(dt); if (again && ptr != 0) { again = false; B2.b2_joint_target(ptr, tg); } } }
public sealed class ConstantForce2D : Behaviour { [Show] public Vector2 force { get; set; } [Show] public Vector2 relativeForce { get; set; } [Show] public float torque { get; set; } internal static readonly List<ConstantForce2D> all = new(); internal override void Enter() => all.Add(this); internal override void Leave() => all.Remove(this); internal static void Push() { foreach (var c in all) if (c.enabled && c.GetComponent<Rigidbody2D>() is { } r) { if (c.force != Vector2.zero) r.AddForce(c.force); if (c.relativeForce != Vector2.zero) r.AddRelativeForce(c.relativeForce); if (c.torque != 0) r.AddTorque(c.torque); } } }
/// Gives its colliders a special behaviour. The colliders have "used by effector" on.
public abstract class Effector2D : Behaviour { [Show] public bool useColliderMask { get; set; } = true; [Show] public LayerMask colliderMask { get; set; } = -1; internal override void Enter() { if (World2D.open) { World2D.effectors.Add(this); Again(); } } internal override void Leave() { World2D.effectors.Remove(this); if (World2D.open) Again(); } protected void Again() { foreach (var c in GetComponents<Collider2D>()) c.Refresh(); }
    internal virtual void Act(HashSet<(int, int)> inside, float dt) { } protected IEnumerable<(Rigidbody2D r, Collider2D c)> Guests(HashSet<(int, int)> inside) { foreach (var m in GetComponents<Collider2D>()) { if (!m.usedByEffector || !m.isTrigger) continue; int i = m.GetInstanceID(); foreach (var p in inside) if (p.Item1 == i || p.Item2 == i) if (World2D.Col((ulong)(p.Item1 == i ? p.Item2 : p.Item1)) is { } o && o.attachedRigidbody is { bodyType: RigidbodyType2D.Dynamic } r && (!useColliderMask || (colliderMask & 1 << o.gameObject.layer) != 0)) yield return (r, o); } } }
public sealed class PlatformEffector2D : Effector2D { bool one = true; float arc = 180, rot; [Show] public bool useOneWay { get => one; set { one = value; Again(); } } [Show, Range(0, 360)] public float surfaceArc { get => arc; set { arc = value; Again(); } } [Show] public float rotationalOffset { get => rot; set { rot = value; Again(); } } }
public sealed class SurfaceEffector2D : Effector2D { float sp = 1; [Show] public float speed { get => sp; set { sp = value; Again(); } } }
public sealed class AreaEffector2D : Effector2D { [Show] public float forceAngle { get; set; } [Show] public bool useGlobalAngle { get; set; } [Show] public float forceMagnitude { get; set; } = 10; [Show] public float forceVariation { get; set; } [Show, Min(0)] public float drag { get; set; } [Show, Min(0)] public float angularDrag { get; set; } internal override void Act(HashSet<(int, int)> inside, float dt) { foreach (var (r, _) in Guests(inside).ToArray()) { r.AddForce(Rigidbody2D.Rot(new(forceMagnitude + Random.Range(0, forceVariation), 0), forceAngle + (useGlobalAngle ? 0 : transform.eulerAngles.z))); Drag(r, drag, angularDrag, dt); } } internal static void Drag(Rigidbody2D r, float d, float a, float dt) { if (d > 0) r.velocity *= 1 / (1 + dt * d); if (a > 0) r.angularVelocity *= 1 / (1 + dt * a); } }
public enum EffectorSelection2D { Rigidbody, Collider } public enum EffectorForceMode2D { Constant, InverseLinear, InverseSquared } public sealed class PointEffector2D : Effector2D { [Show] public float forceMagnitude { get; set; } = -10; [Show] public float forceVariation { get; set; } [Show, Min(.001f)] public float distanceScale { get; set; } = 1; [Show, Min(0)] public float drag { get; set; } [Show, Min(0)] public float angularDrag { get; set; } [Show] public EffectorForceMode2D forceMode { get; set; } = EffectorForceMode2D.InverseSquared; internal override void Act(HashSet<(int, int)> inside, float dt) { Vector2 o = transform.position; foreach (var (r, _) in Guests(inside).ToArray()) { var d = r.worldCenterOfMass - o; float l = d.magnitude; if (l < 1e-4f) continue; float k = Mathf.Max(l * distanceScale, .01f); k = forceMode switch { EffectorForceMode2D.Constant => 1, EffectorForceMode2D.InverseLinear => 1 / k, _ => 1 / (k * k) }; r.AddForce(d / l * Mathf.Min((forceMagnitude + Random.Range(0, forceVariation)) * k, 1e6f)); AreaEffector2D.Drag(r, drag, angularDrag, dt); } } }
public sealed class BuoyancyEffector2D : Effector2D { [Show] public float surfaceLevel { get; set; } [Show, Min(0)] public float density { get; set; } = 1; [Show, Min(0)] public float linearDrag { get; set; } = 5; [Show, Min(0)] public float angularDrag { get; set; } = 5; [Show] public float flowAngle { get; set; } [Show] public float flowMagnitude { get; set; } [Show] public float flowVariation { get; set; }
    internal override void Act(HashSet<(int, int)> inside, float dt) { float top = transform.TransformPoint(new Vector3(0, surfaceLevel, 0)).y; foreach (var (r, c) in Guests(inside).ToArray()) { float area = 0; Vector2 mid = default; float whole = 0; foreach (var p in c.Pieces()) { var w = p.kind == 0 ? Enumerable.Range(0, 20).Select(i => c.World(p.p[0]) + new Vector2(MathF.Cos(i * MathF.Tau / 20), MathF.Sin(i * MathF.Tau / 20)) * p.radius).ToArray() : p.kind == 1 ? Caps(c.World(p.p[0]), c.World(p.p[1]), p.radius) : p.kind == 2 ? p.p.Select(c.World).ToArray() : null; if (w == null) continue; whole += MathF.Abs(Polygon.Area(w)); var u = Under(w, top); if (u.Count < 3) continue; float a = Polygon.Area(u); if (MathF.Abs(a) < 1e-7f) continue; Vector2 m = default; for (int i = 0, j = u.Count - 1; i < u.Count; j = i++) { float z = u[j].x * u[i].y - u[i].x * u[j].y; m += (u[j] + u[i]) * z; } m /= 6 * a; a = MathF.Abs(a); mid += m * a; area += a; } if (area <= 0) continue; mid /= area; r.AddForceAtPosition(-Physics2D.gravity * (density * area), mid); if (flowMagnitude != 0 || flowVariation != 0) r.AddForceAtPosition(Rigidbody2D.Rot(new(flowMagnitude + Random.Range(0, flowVariation), 0), flowAngle), mid); float k = whole > 0 ? area / whole : 1; AreaEffector2D.Drag(r, linearDrag * k, angularDrag * k, dt); } }
    static Vector2[] Caps(Vector2 a, Vector2 b, float r) { float t = MathF.Atan2(b.y - a.y, b.x - a.x) - MathF.PI / 2; return Enumerable.Range(0, 20).Select(i => (i < 10 ? b : a) + new Vector2(MathF.Cos(t + (i < 10 ? i : i - 1) * MathF.PI / 9), MathF.Sin(t + (i < 10 ? i : i - 1) * MathF.PI / 9)) * r).ToArray(); } static List<Vector2> Under(Vector2[] p, float y) { var o = new List<Vector2>(); for (int i = 0; i < p.Length; i++) { var a = p[i]; var b = p[(i + 1) % p.Length]; if (a.y <= y) o.Add(a); if (a.y <= y != b.y <= y) o.Add(a + (b - a) * ((y - a.y) / (b.y - a.y))); } return o; } }
/// Questions and settings of the 2D physics.
public static unsafe class Physics2D { static Vector2 g = new(0, -9.81f); public static Vector2 gravity { get => g; set { g = value; if (World2D.open) B2.b2_gravity(value.x, value.y); } } public static bool queriesHitTriggers { get; set; } = true; public static bool queriesStartInColliders { get; set; } = true; public static int simulationSubSteps { get; set; } = 4; public const int IgnoreRaycastLayer = 4, DefaultRaycastLayers = ~4, AllLayers = -1;
    public static void IgnoreLayerCollision(int a, int b, bool ignore = true) { if (ignore) { World2D.matrix[a] &= ~(1u << b); World2D.matrix[b] &= ~(1u << a); } else { World2D.matrix[a] |= 1u << b; World2D.matrix[b] |= 1u << a; } World2D.Layers(); } public static bool GetIgnoreLayerCollision(int a, int b) => (World2D.matrix[a] >> b & 1) == 0; public static void IgnoreCollision(Collider2D a, Collider2D b, bool ignore = true)
{
    Note(a, b, ignore);
    B2.b2_ignore((ulong)a.GetInstanceID(), (ulong)b.GetInstanceID(), ignore ? 1 : 0);
} public static void SyncTransforms() => World2D.Sync(); public static bool Simulate(float dt) { World2D.Step(dt); return true; }
    static readonly List<RaycastHit2D> buf = new(); static void Read(B2.Hit* h, int n, Vector2 o, Vector2 d, float dist, bool sweep) { for (int i = 0; i < n; i++) { if (World2D.Col(h[i].id) is not { } c || buf.Any(x => ReferenceEquals(x.collider, c))) continue; if (!queriesStartInColliders && h[i].f <= 0) continue; buf.Add(new() { collider = c, point = h[i].p, normal = h[i].n, fraction = h[i].f, distance = h[i].f * dist, centroid = sweep ? o + d * (h[i].f * dist) : h[i].p }); } }
    static List<RaycastHit2D> Ray(Vector2 o, Vector2 d, float dist, int mask, bool trig) { buf.Clear(); if (!World2D.open) return buf; World2D.Sync(); d = d.normalized; if (d == Vector2.zero) { int k = B2.b2_overlap(&o, 1, 0, (uint)mask, trig ? 1 : 0, out var q); Read(q, k, o, d, 0, false); return buf; } dist = Mathf.Min(dist, 10000); int n = B2.b2_ray(o, d * dist, (uint)mask, trig ? 1 : 0, out var h); Read(h, n, o, d, dist, false); return buf; }
    internal static List<RaycastHit2D> Sweep(Vector2[] p, float r, Vector2 d, float dist, int mask, bool trig) { buf.Clear(); if (!World2D.open || p.Length == 0) return buf; World2D.Sync(); d = d.normalized; dist = Mathf.Min(dist, 10000); Vector2 c = default; foreach (var v in p) c += v; c /= p.Length; fixed (Vector2* q = p) { int m = B2.b2_overlap(q, Math.Min(p.Length, 8), r, (uint)mask, trig ? 1 : 0, out var h); Read(h, m, c, d, 0, true); for (int i = 0; i < buf.Count; i++) buf[i] = buf[i] with { point = c, centroid = c, normal = -d }; if (d != Vector2.zero && dist > 0) { m = B2.b2_cast(q, Math.Min(p.Length, 8), r, d * dist, (uint)mask, trig ? 1 : 0, out h); Read(h, m, c, d, dist, true); } } return buf.ToList(); }
    internal static List<Collider2D> Over(Vector2[] p, float r, int mask, bool trig) { var l = new List<Collider2D>(); if (!World2D.open || p.Length == 0) return l; World2D.Sync(); fixed (Vector2* q = p) { int n = B2.b2_overlap(q, Math.Min(p.Length, 8), r, (uint)mask, trig ? 1 : 0, out var h); for (int i = 0; i < n; i++) if (World2D.Col(h[i].id) is { } c && !l.Contains(c)) l.Add(c); } return l; }
    static Vector2[] Box(Vector2 c, Vector2 s, float a) { var x = Rigidbody2D.Rot(new(s.x / 2, 0), a); var y = Rigidbody2D.Rot(new(0, s.y / 2), a); return [c - x - y, c + x - y, c + x + y, c - x + y]; } static (Vector2[], float) Cap(Vector2 c, Vector2 s, CapsuleDirection2D d, float a) { bool v = d == CapsuleDirection2D.Vertical; float r = (v ? s.x : s.y) / 2, l = Mathf.Max(0, (v ? s.y : s.x) / 2 - r); var e = Rigidbody2D.Rot(v ? new(0, l) : new(l, 0), a); return ([c - e, c + e], r); } static int Out<T>(List<T> l, T[] o) { int n = Math.Min(l.Count, o.Length); l.CopyTo(0, o, 0, n); return n; } static List<RaycastHit2D> Deep(List<RaycastHit2D> l, float lo, float hi) { if (!float.IsInfinity(lo) || !float.IsInfinity(hi)) l.RemoveAll(h => h.collider.transform.position.z < lo || h.collider.transform.position.z > hi); return l; } const float I = float.PositiveInfinity;
    public static RaycastHit2D Raycast(Vector2 o, Vector2 d, float distance = I, int layerMask = DefaultRaycastLayers, float minDepth = -I, float maxDepth = I) => Deep(Ray(o, d, distance, layerMask, queriesHitTriggers), minDepth, maxDepth).FirstOrDefault(); public static int Raycast(Vector2 o, Vector2 d, ContactFilter2D f, RaycastHit2D[] r, float distance = I) => Out(Ray(o, d, distance, f.Mask, f.useTriggers), r); public static int Raycast(Vector2 o, Vector2 d, ContactFilter2D f, List<RaycastHit2D> r, float distance = I) { r.Clear(); r.AddRange(Ray(o, d, distance, f.Mask, f.useTriggers)); return r.Count; } public static RaycastHit2D[] RaycastAll(Vector2 o, Vector2 d, float distance = I, int layerMask = DefaultRaycastLayers) => Ray(o, d, distance, layerMask, queriesHitTriggers).ToArray(); public static int RaycastNonAlloc(Vector2 o, Vector2 d, RaycastHit2D[] r, float distance = I, int layerMask = DefaultRaycastLayers) => Out(Ray(o, d, distance, layerMask, queriesHitTriggers), r);
    public static RaycastHit2D Linecast(Vector2 a, Vector2 b, int layerMask = DefaultRaycastLayers) => Raycast(a, b - a, (b - a).magnitude, layerMask); public static RaycastHit2D[] LinecastAll(Vector2 a, Vector2 b, int layerMask = DefaultRaycastLayers) => RaycastAll(a, b - a, (b - a).magnitude, layerMask); public static RaycastHit2D GetRayIntersection(Ray r, float distance = I, int layerMask = DefaultRaycastLayers) { RaycastHit2D b = default; float z = float.MaxValue; foreach (var c in GetRayIntersectionAll(r, distance, layerMask)) if (c.distance < z) { z = c.distance; b = c; } return b; } public static RaycastHit2D[] GetRayIntersectionAll(Ray r, float distance = I, int layerMask = DefaultRaycastLayers) { var l = new List<RaycastHit2D>(); foreach (float z in SceneManager.All().Where(x => x.activeInHierarchy && x.GetComponent<Collider2D>() != null).Select(x => x.transform.position.z).Distinct().ToArray()) { if (MathF.Abs(r.direction.z) < 1e-6f) break; float t = (z - r.origin.z) / r.direction.z; if (t < 0 || t > distance) continue; var p = r.GetPoint(t); foreach (var c in OverlapPointAll(p, layerMask)) if (MathF.Abs(c.transform.position.z - z) < 1e-4f) l.Add(new() { collider = c, point = p, distance = t, centroid = p }); } return l.OrderBy(h => h.distance).ToArray(); }
    public static RaycastHit2D CircleCast(Vector2 o, float r, Vector2 d, float distance = I, int layerMask = DefaultRaycastLayers) => Sweep([o], r, d, distance, layerMask, queriesHitTriggers).FirstOrDefault(); public static RaycastHit2D[] CircleCastAll(Vector2 o, float r, Vector2 d, float distance = I, int layerMask = DefaultRaycastLayers) => Sweep([o], r, d, distance, layerMask, queriesHitTriggers).ToArray(); public static int CircleCastNonAlloc(Vector2 o, float r, Vector2 d, RaycastHit2D[] h, float distance = I, int layerMask = DefaultRaycastLayers) => Out(Sweep([o], r, d, distance, layerMask, queriesHitTriggers), h);
    public static RaycastHit2D BoxCast(Vector2 o, Vector2 s, float a, Vector2 d, float distance = I, int layerMask = DefaultRaycastLayers) => Sweep(Box(o, s, a), 0, d, distance, layerMask, queriesHitTriggers).FirstOrDefault(); public static RaycastHit2D[] BoxCastAll(Vector2 o, Vector2 s, float a, Vector2 d, float distance = I, int layerMask = DefaultRaycastLayers) => Sweep(Box(o, s, a), 0, d, distance, layerMask, queriesHitTriggers).ToArray(); public static int BoxCastNonAlloc(Vector2 o, Vector2 s, float a, Vector2 d, RaycastHit2D[] h, float distance = I, int layerMask = DefaultRaycastLayers) => Out(Sweep(Box(o, s, a), 0, d, distance, layerMask, queriesHitTriggers), h); public static RaycastHit2D CapsuleCast(Vector2 o, Vector2 s, CapsuleDirection2D c, float a, Vector2 d, float distance = I, int layerMask = DefaultRaycastLayers) { var (p, r) = Cap(o, s, c, a); return Sweep(p, r, d, distance, layerMask, queriesHitTriggers).FirstOrDefault(); } public static RaycastHit2D[] CapsuleCastAll(Vector2 o, Vector2 s, CapsuleDirection2D c, float a, Vector2 d, float distance = I, int layerMask = DefaultRaycastLayers) { var (p, r) = Cap(o, s, c, a); return Sweep(p, r, d, distance, layerMask, queriesHitTriggers).ToArray(); }
    public static Collider2D OverlapPoint(Vector2 p, int layerMask = DefaultRaycastLayers) => Over([p], 0, layerMask, queriesHitTriggers).FirstOrDefault(); public static Collider2D[] OverlapPointAll(Vector2 p, int layerMask = DefaultRaycastLayers) => Over([p], 0, layerMask, queriesHitTriggers).ToArray(); public static Collider2D OverlapCircle(Vector2 p, float r, int layerMask = DefaultRaycastLayers) => Over([p], r, layerMask, queriesHitTriggers).FirstOrDefault(); public static Collider2D[] OverlapCircleAll(Vector2 p, float r, int layerMask = DefaultRaycastLayers) => Over([p], r, layerMask, queriesHitTriggers).ToArray(); public static int OverlapCircleNonAlloc(Vector2 p, float r, Collider2D[] o, int layerMask = DefaultRaycastLayers) => Out(Over([p], r, layerMask, queriesHitTriggers), o); public static int OverlapCircle(Vector2 p, float r, ContactFilter2D f, List<Collider2D> o) { o.Clear(); o.AddRange(Over([p], r, f.Mask, f.useTriggers)); return o.Count; }
    public static Collider2D OverlapBox(Vector2 p, Vector2 s, float a, int layerMask = DefaultRaycastLayers) => Over(Box(p, s, a), 0, layerMask, queriesHitTriggers).FirstOrDefault(); public static Collider2D[] OverlapBoxAll(Vector2 p, Vector2 s, float a, int layerMask = DefaultRaycastLayers) => Over(Box(p, s, a), 0, layerMask, queriesHitTriggers).ToArray(); public static int OverlapBoxNonAlloc(Vector2 p, Vector2 s, float a, Collider2D[] o, int layerMask = DefaultRaycastLayers) => Out(Over(Box(p, s, a), 0, layerMask, queriesHitTriggers), o); public static int OverlapBox(Vector2 p, Vector2 s, float a, ContactFilter2D f, List<Collider2D> o) { o.Clear(); o.AddRange(Over(Box(p, s, a), 0, f.Mask, f.useTriggers)); return o.Count; } public static Collider2D OverlapArea(Vector2 a, Vector2 b, int layerMask = DefaultRaycastLayers) => OverlapBox((a + b) / 2, new(MathF.Abs(a.x - b.x), MathF.Abs(a.y - b.y)), 0, layerMask); public static Collider2D[] OverlapAreaAll(Vector2 a, Vector2 b, int layerMask = DefaultRaycastLayers) => OverlapBoxAll((a + b) / 2, new(MathF.Abs(a.x - b.x), MathF.Abs(a.y - b.y)), 0, layerMask); public static Collider2D OverlapCapsule(Vector2 p, Vector2 s, CapsuleDirection2D d, float a, int layerMask = DefaultRaycastLayers) { var (q, r) = Cap(p, s, d, a); return Over(q, r, layerMask, queriesHitTriggers).FirstOrDefault(); } public static Collider2D[] OverlapCapsuleAll(Vector2 p, Vector2 s, CapsuleDirection2D d, float a, int layerMask = DefaultRaycastLayers) { var (q, r) = Cap(p, s, d, a); return Over(q, r, layerMask, queriesHitTriggers).ToArray(); } public static bool IsTouching(Collider2D a, Collider2D b) => a.IsTouching(b); public static ColliderDistance2D Distance(Collider2D a, Collider2D b) => a.Distance(b); public static Vector2 ClosestPoint(Vector2 p, Collider2D c) => c.ClosestPoint(p); 
    private static readonly HashSet<(int, int)> apart = new HashSet<(int, int)>();

    public static SimulationMode2D simulationMode { get; set; }

    public static bool autoSimulation
    {
        get
        {
            return simulationMode != SimulationMode2D.Script;
        }
        set
        {
            simulationMode = ((!value) ? SimulationMode2D.Script : SimulationMode2D.FixedUpdate);
        }
    }

    public static int velocityIterations
    {
        get
        {
            return simulationSubSteps * 2;
        }
        set
        {
            simulationSubSteps = Mathf.Clamp(value / 2, 1, 16);
        }
    }

    public static int positionIterations
    {
        get
        {
            return simulationSubSteps;
        }
        set
        {
            simulationSubSteps = Mathf.Clamp(value, 1, 16);
        }
    }

    public static bool GetIgnoreCollision(Collider2D a, Collider2D b)
    {
        return apart.Contains(Pair(a, b));
    }

    private static (int, int) Pair(Collider2D a, Collider2D b)
    {
        int instanceID = a.GetInstanceID();
        int instanceID2 = b.GetInstanceID();
        if (instanceID >= instanceID2)
        {
            return (instanceID2, instanceID);
        }
        return (instanceID, instanceID2);
    }

    internal static void Note(Collider2D a, Collider2D b, bool on)
    {
        if (on)
        {
            apart.Add(Pair(a, b));
        }
        else
        {
            apart.Remove(Pair(a, b));
        }
    }

    internal static void Forget()
    {
        apart.Clear();
        simulationMode = SimulationMode2D.FixedUpdate;
    }

    public static bool IsTouchingLayers(Collider2D c, int mask = -1)
    {
        return c.IsTouchingLayers(mask);
    }

    public static int OverlapCollider(Collider2D c, List<Collider2D> l)
    {
        return OverlapCollider(c, default(ContactFilter2D).NoFilter(), l);
    }

    public static int OverlapCollider(Collider2D c, ContactFilter2D f, List<Collider2D> l)
    {
        l.Clear();
        foreach (Collider2D.Piece item in c.Pieces())
        {
            foreach (Collider2D item2 in Over(item.p.Select(c.World).ToArray(), (item.kind < 2) ? item.radius : 0f, f.Mask, f.useTriggers))
            {
                if ((object)item2 != c && !l.Contains(item2))
                {
                    l.Add(item2);
                }
            }
        }
        return l.Count;
    }

    public static int OverlapCollider(Collider2D c, ContactFilter2D f, Collider2D[] o)
    {
        List<Collider2D> list = new List<Collider2D>();
        OverlapCollider(c, f, list);
        int num = Math.Min(list.Count, o.Length);
        list.CopyTo(0, o, 0, num);
        return num;
    }

    public static int GetContacts(Collider2D c, List<ContactPoint2D> l)
    {
        return c.GetContacts(l);
    }

    public static int GetContacts(Collider2D c, ContactPoint2D[] l)
    {
        return c.GetContacts(l);
    }
}
