using System.Runtime.CompilerServices; using System; using System.Collections.Generic; using System.Linq;
namespace Star3D;
[Flags] public enum RigidbodyConstraints { None = 0, FreezePositionX = 2, FreezePositionY = 4, FreezePositionZ = 8, FreezeRotationX = 16, FreezeRotationY = 32, FreezeRotationZ = 64, FreezePosition = 14, FreezeRotation = 112, FreezeAll = 126 }
public enum RigidbodyInterpolation { None, Interpolate, Extrapolate }
public enum CollisionDetectionMode { Discrete, Continuous, ContinuousDynamic, ContinuousSpeculative }
/// Gives an object mass and hands its movement to the simulation.
[DisallowMultipleComponent] public sealed partial class Rigidbody : Component {
    internal nint ptr; internal readonly List<Collider> cols = new(); int seen = -1; Vector3 scale, p0, p1; Quaternion q0, q1; bool massDirty = true, propDirty = true; (Vector3 p, Quaternion q)? target; Vector3 startV, startW; bool pendingV, pendingW;
    float m = 1, ld, ad = .05f, maxW = 7, maxDep = 10, sleepT = -1; bool grav = true, kin; RigidbodyInterpolation inter; CollisionDetectionMode mode; RigidbodyConstraints lockd; bool autoCom = true, autoIn = true; Vector3 com, tensor = Vector3.one; Quaternion tensorRot = Quaternion.identity; int iters, vIters; bool detect = true;
    void P() { propDirty = true; if (ptr != 0) Props(); }
    void M() { massDirty = true; }
    [Show, Min(1e-7f)] public float mass { get => m; set { m = Mathf.Max(1e-7f, value); M(); } } [Show, Min(0)] public float linearDamping { get => ld; set { ld = Mathf.Max(0, value); P(); } } [Show, Min(0)] public float angularDamping { get => ad; set { ad = Mathf.Max(0, value); P(); } } public float drag { get => ld; set => linearDamping = value; } public float angularDrag { get => ad; set => angularDamping = value; }
    [Show] public bool useGravity { get => grav; set { grav = value; P(); if (value) WakeUp(); } } [Show] public bool isKinematic { get => kin; set { if (kin == value) return; kin = value; P(); M(); if (!value) WakeUp(); } } [Show] public RigidbodyInterpolation interpolation { get => inter; set => inter = value; } [Show] public CollisionDetectionMode collisionDetectionMode { get => mode; set { mode = value; P(); foreach (var c in cols) c.Refilter(); } } [Show] public RigidbodyConstraints constraints { get => lockd; set { lockd = value; P(); } } public bool freezeRotation { get => (lockd & RigidbodyConstraints.FreezeRotation) == RigidbodyConstraints.FreezeRotation; set => constraints = value ? lockd | RigidbodyConstraints.FreezeRotation : lockd & ~RigidbodyConstraints.FreezeRotation; }
    [Show] public Vector3 centerOfMass { get { if (ptr == 0) return com; Fresh(); Px.px_mass_get(ptr, out var c, out _, out _); return c; } set { com = value; autoCom = false; M(); } } /* after the value, so that a file decides which of them counts */ [Show] public bool automaticCenterOfMass { get => autoCom; set { autoCom = value; M(); } }
    public Vector3 inertiaTensor { get { if (ptr == 0) return tensor; Fresh(); Px.px_mass_get(ptr, out _, out var i, out _); return i; } set { tensor = value; autoIn = false; M(); } } public Quaternion inertiaTensorRotation { get { if (ptr == 0) return tensorRot; Fresh(); Px.px_mass_get(ptr, out _, out _, out var r); return r; } set { tensorRot = value; autoIn = false; M(); } } public void ResetCenterOfMass() { autoCom = true; M(); } public void ResetInertiaTensor() { autoIn = true; M(); }
    public float maxAngularVelocity { get => maxW; set { maxW = value; P(); } } public float maxDepenetrationVelocity { get => maxDep; set { maxDep = value; P(); } } public float sleepThreshold { get => sleepT < 0 ? Physics.sleepThreshold : sleepT; set { sleepT = value; P(); } } public int solverIterations { get => iters > 0 ? iters : Physics.defaultSolverIterations; set { iters = value; P(); } } public int solverVelocityIterations { get => vIters > 0 ? vIters : Physics.defaultSolverVelocityIterations; set { vIters = value; P(); } } public bool detectCollisions { get => detect; set { detect = value; foreach (var c in cols) c.Refilter(); } }
    internal override void Changed() { M(); P(); }
    Px.Body Def => new() { mass = m, drag = ld, angularDrag = ad, maxAngular = maxW, maxDepen = maxDep, sleep = sleepThreshold, kinematic = kin ? 1 : 0, gravity = grav ? 1 : 0, ccd = (int)mode, locks = (int)lockd >> 1, iterations = Math.Clamp(solverIterations, 1, 255), velIterations = Math.Clamp(solverVelocityIterations, 1, 255), autoCom = autoCom ? 1 : 0, autoInertia = autoIn ? 1 : 0, com = com, inertia = tensor, inertiaRot = tensorRot };
    void Props() { propDirty = false; Px.px_body(ptr, Def); } void Fresh() { if (ptr == 0 || !massDirty) return; massDirty = false; Px.px_mass(ptr, Def); }
    internal override void Enter() { if (!World.open || ptr != 0) return; p0 = p1 = transform.position; q0 = q1 = transform.rotation; ptr = Px.px_actor(1, p1, q1, (ulong)GetInstanceID()); World.bodies[GetInstanceID()] = this; seen = transform.version; scale = transform.lossyScale; Props(); massDirty = true; foreach (var c in GetComponentsInChildren<Collider>()) if (c.entered && c.attachedNow != this && ReferenceEquals(c.FindBody(), this)) c.Reattach(); Fresh(); if (pendingV) { pendingV = false; linearVelocity = startV; } if (pendingW) { pendingW = false; angularVelocity = startW; } }
    internal override void Leave() { if (ptr == 0) return; var p = ptr; ptr = 0; foreach (var j in World.joints.Values.Where(j => ReferenceEquals(j.madeA, this) || ReferenceEquals(j.madeB, this)).ToArray()) j.Free(); foreach (var c in cols.ToArray()) c.Drop(); cols.Clear(); World.bodies.Remove(GetInstanceID()); Px.px_release(p); foreach (var c in GetComponentsInChildren<Collider>(true)) if (c.entered && c.ptrGone) c.Enter(); }
    internal void ShapesChanged() => massDirty = true;
    /// Takes over a position the game wrote into the Transform.
    internal void Pull() { if (ptr == 0) return; var t = transform; if (t.version == seen) return; seen = t.version; p0 = p1 = t.position; q0 = q1 = t.rotation; Px.px_set_pose(ptr, p1, q1, 1); }
    internal void Before() { if (ptr == 0) return; if (inter != RigidbodyInterpolation.None) { p0 = p1; q0 = q1; } if (propDirty) Props(); Fresh(); if (target is { } x) { target = null; if (kin) Px.px_target(ptr, x.p, x.q); } }
    internal void Push(Vector3 p, Quaternion q) { p1 = p; q1 = q; if (inter == RigidbodyInterpolation.None) Place(p, q); } void Place(Vector3 p, Quaternion q) { var t = transform; t.SetPositionAndRotation(p, q); seen = t.version; }
    internal void Show(float t, float ahead) { if (inter == RigidbodyInterpolation.None || ptr == 0 || transform.version != seen) return; if (inter == RigidbodyInterpolation.Interpolate) { if (p0 == p1 && q0 == q1 && transform.position == p1) return; Place(Vector3.Lerp(p0, p1, t), Quaternion.Slerp(q0, q1, t)); } else { var v = linearVelocity; Place(p1 + v * ahead, q1); } }
    public Vector3 position { get => ptr != 0 && transform.version == seen ? p1 : transform.position; set { transform.position = value; if (ptr != 0) Pull(); } } public Quaternion rotation { get => ptr != 0 && transform.version == seen ? q1 : transform.rotation; set { transform.rotation = value; if (ptr != 0) Pull(); } }
    public Vector3 linearVelocity { get { if (ptr == 0) return startV; Px.px_velocity(ptr, out var v, out _); return v; } set { if (ptr == 0) { startV = value; pendingV = true; } else Px.px_set_velocity(ptr, value); } } public Vector3 velocity { get => linearVelocity; set => linearVelocity = value; } public Vector3 angularVelocity { get { if (ptr == 0) return startW; Px.px_velocity(ptr, out _, out var v); return v; } set { if (ptr == 0) { startW = value; pendingW = true; } else Px.px_set_angular(ptr, value); } }
    public Vector3 worldCenterOfMass => position + rotation * centerOfMass; public Vector3 GetPointVelocity(Vector3 worldPoint) => linearVelocity + Vector3.Cross(angularVelocity, worldPoint - worldCenterOfMass); public Vector3 GetRelativePointVelocity(Vector3 relativePoint) => GetPointVelocity(transform.TransformPoint(relativePoint));
    public void AddForce(Vector3 force, ForceMode mode = ForceMode.Force)
{
    if (ptr != 0)
    {
        Pushed(force, mode, turn: false);
        Fresh();
        Px.px_force(ptr, in force, (int)mode);
    }
} public void AddForce(float x, float y, float z, ForceMode mode = default) => AddForce(new Vector3(x, y, z), mode); public void AddRelativeForce(Vector3 force, ForceMode mode = default) => AddForce(rotation * force, mode); public void AddRelativeForce(float x, float y, float z, ForceMode mode = default) => AddRelativeForce(new Vector3(x, y, z), mode);
    public void AddTorque(Vector3 torque, ForceMode mode = ForceMode.Force)
{
    if (ptr != 0)
    {
        Pushed(torque, mode, turn: true);
        Fresh();
        Px.px_torque(ptr, in torque, (int)mode);
    }
} public void AddTorque(float x, float y, float z, ForceMode mode = default) => AddTorque(new Vector3(x, y, z), mode); public void AddRelativeTorque(Vector3 torque, ForceMode mode = default) => AddTorque(rotation * torque, mode); public void AddRelativeTorque(float x, float y, float z, ForceMode mode = default) => AddRelativeTorque(new Vector3(x, y, z), mode);
    public void AddForceAtPosition(Vector3 force, Vector3 position, ForceMode mode = default) { if (ptr == 0) return; Fresh(); Px.px_force_at(ptr, force, position, (int)mode); }
    public void AddExplosionForce(float explosionForce, Vector3 explosionPosition, float explosionRadius, float upwardsModifier = 0, ForceMode mode = default) { if (ptr == 0 || kin) return; var c = explosionPosition; c.y -= upwardsModifier; var near = ClosestPointOnBounds(explosionPosition); float far = (near - explosionPosition).magnitude; if (explosionRadius > 0 && far > explosionRadius) return; var d = near - c; if (d.sqrMagnitude < 1e-10f) d = worldCenterOfMass - c; if (d.sqrMagnitude < 1e-10f) d = Vector3.up; AddForceAtPosition(d.normalized * explosionForce * (explosionRadius > 0 ? 1 - Mathf.Clamp01(far / explosionRadius) : 1), near, mode); }
    public void MovePosition(Vector3 p) { if (kin && ptr != 0) target = (p, target?.q ?? rotation); else position = p; } public void MoveRotation(Quaternion rot) { if (kin && ptr != 0) target = (target?.p ?? position, rot); else rotation = rot; } public void Move(Vector3 p, Quaternion q) { MovePosition(p); MoveRotation(q); }
    public void Sleep() { if (ptr != 0) Px.px_sleep(ptr, 1); } public void WakeUp() { if (ptr != 0) Px.px_sleep(ptr, 0); } public bool IsSleeping() => ptr != 0 && Px.px_sleeping(ptr) == 1;
    public Vector3 ClosestPointOnBounds(Vector3 p) { if (cols.Count == 0) return position; var best = p; float d = float.MaxValue; foreach (var c in cols) { var q = c.ClosestPointOnBounds(p); float e = (q - p).sqrMagnitude; if (e < d) { d = e; best = q; } } return best; }
    public unsafe bool SweepTest(Vector3 direction, out RaycastHit hitInfo, float maxDistance = Mathf.Infinity, QueryTriggerInteraction queryTriggerInteraction = default) { hitInfo = default; bool any = false; if (ptr == 0) return false; foreach (var c in cols) { if (c.isTrigger || c.Form(out int kind, out var size, out _, out var lp, out var lr) == false || kind > 2) continue; Px.Hit h; if (Px.px_sweep(kind, size, position + rotation * lp, rotation * lr, direction.normalized, maxDistance, uint.MaxValue, queryTriggerInteraction == QueryTriggerInteraction.Collide || queryTriggerInteraction == 0 && Physics.queriesHitTriggers ? 1 : 0, &h, 1, ptr) == 1 && (!any || h.d < hitInfo.distance)) { hitInfo = new(h); any = true; } } return any; }

    private LayerMask exL;

    private LayerMask inL;

    private Vector3 sumF;

    private Vector3 sumT;

    private int sumAt = -1;

    private float maxV = 1E+16f;

    internal static readonly List<Rigidbody> limited = new List<Rigidbody>();

    [Header("Layer Overrides")]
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
            foreach (Collider col in cols)
            {
                col.Refilter();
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
            foreach (Collider col in cols)
            {
                col.Refilter();
            }
        }
    }

    public bool automaticInertiaTensor
    {
        get
        {
            return autoIn;
        }
        set
        {
            autoIn = value;
            M();
        }
    }

    public float maxLinearVelocity
    {
        get
        {
            return maxV;
        }
        set
        {
            maxV = Mathf.Max(0f, value);
            if (maxV < 1E+15f)
            {
                if (!limited.Contains(this))
                {
                    limited.Add(this);
                }
            }
            else
            {
                limited.Remove(this);
            }
        }
    }

    private void Pushed(Vector3 f, ForceMode k, bool turn)
    {
        if (k == ForceMode.Force || k == ForceMode.Acceleration)
        {
            if (sumAt != World.steps)
            {
                sumAt = World.steps;
                sumF = (sumT = default);
            }
            if (k == ForceMode.Acceleration && !turn)
            {
                f *= mass;
            }
            if (turn)
            {
                sumT += f;
            }
            else
            {
                sumF += f;
            }
        }
    }

    public Vector3 GetAccumulatedForce(float step = 0f)
    {
        if (sumAt != World.steps)
        {
            return default;
        }
        return sumF;
    }

    public Vector3 GetAccumulatedTorque(float step = 0f)
    {
        if (sumAt != World.steps)
        {
            return default;
        }
        return sumT;
    }

    internal static void Limit()
    {
        for (int num = limited.Count - 1; num >= 0; num--)
        {
            Rigidbody rigidbody = limited[num];
            if (rigidbody.destroyed)
            {
                limited.RemoveAt(num);
            }
            else if (rigidbody.ptr != 0 && !rigidbody.kin)
            {
                Vector3 vector = rigidbody.linearVelocity;
                if (vector.sqrMagnitude > rigidbody.maxV * rigidbody.maxV)
                {
                    rigidbody.linearVelocity = vector.normalized * rigidbody.maxV;
                }
            }
        }
    }

    public RaycastHit[] SweepTestAll(Vector3 direction, float maxDistance = float.PositiveInfinity, QueryTriggerInteraction queryTriggerInteraction = QueryTriggerInteraction.UseGlobal)
    {
        List<RaycastHit> list = new List<RaycastHit>();
        foreach (Collider col in cols)
        {
            if (!col.isTrigger)
            {
                Bounds bounds = col.bounds;
                RaycastHit[] array;
                if (col is SphereCollider)
                {
                    array = Physics.SphereCastAll(bounds.center, bounds.extents.x, direction, maxDistance, -1, queryTriggerInteraction);
                }
                else if (col is CapsuleCollider k)
                {
                    array = Caps(k, direction, maxDistance, queryTriggerInteraction);
                }
                else
                {
                    array = ((!(col is BoxCollider boxCollider)) ? Physics.BoxCastAll(bounds.center, bounds.extents, direction, Quaternion.identity, maxDistance, -1, queryTriggerInteraction) : Physics.BoxCastAll(boxCollider.transform.TransformPoint(boxCollider.center), Vector3.Scale(boxCollider.size, boxCollider.transform.lossyScale) / 2f, direction, boxCollider.transform.rotation, maxDistance, -1, queryTriggerInteraction));
                }
                IEnumerable<RaycastHit> source = array;
                list.AddRange(source.Where((RaycastHit x) => (object)x.rigidbody != this));
            }
        }
        return (from h in list
            group h by h.collider into g
            select g.MinBy((RaycastHit h) => h.distance) into h
            orderby h.distance
            select h).ToArray();
    }

    private static RaycastHit[] Caps(CapsuleCollider k, Vector3 d, float dist, QueryTriggerInteraction q)
    {
        Vector3 lossyScale = k.transform.lossyScale;
        Vector3 vector;
        if (k.direction != 0)
        {
            vector = ((k.direction == 1) ? Vector3.up : Vector3.forward);
        }
        else
        {
            vector = Vector3.right;
        }
        float height = k.height;
        float x;
        if (k.direction != 0)
        {
            x = ((k.direction == 1) ? lossyScale.y : lossyScale.z);
        }
        else
        {
            x = lossyScale.x;
        }
        float num = height * MathF.Abs(x);
        float num2 = k.radius * Mathf.Max(MathF.Abs((k.direction == 0) ? lossyScale.y : lossyScale.x), MathF.Abs((k.direction == 2) ? lossyScale.y : lossyScale.z));
        Vector3 vector2 = k.transform.TransformPoint(k.center);
        Vector3 vector3 = k.transform.rotation * vector * Mathf.Max(0f, num / 2f - num2);
        return Physics.CapsuleCastAll(vector2 - vector3, vector2 + vector3, num2, d, dist, -1, q);
    }
}
/// A shape the simulation sees. Colliders under a Rigidbody join it; the others stand still.
public abstract partial class Collider : Behaviour {
    internal nint shape, own; Rigidbody body; int seen = -1; Vector3 lp, sz; Quaternion lr; internal bool pairs; bool trig; PhysicsMaterial mat; float offset = -1; int bits = -1, lay = -1; nint matPtr;
    [Show] public bool isTrigger { get => trig; set { if (trig == value) return; trig = value; if (shape != 0) Reattach(); } } [Show] public PhysicsMaterial sharedMaterial { get => mat; set { mat = value; Refilter(); } } public PhysicsMaterial material { get { if (mat == null || mat.guid != null) mat = mat == null ? new() : new(mat.name) { dynamicFriction = mat.dynamicFriction, staticFriction = mat.staticFriction, bounciness = mat.bounciness, frictionCombine = mat.frictionCombine, bounceCombine = mat.bounceCombine }; return mat; } set => sharedMaterial = value; } public float contactOffset { get => offset < 0 ? Physics.defaultContactOffset : offset; set { offset = value; Refilter(); } }
    public Rigidbody attachedRigidbody => World.open && shape != 0 ? body : FindBody(); internal Rigidbody attachedNow => body; internal bool ptrGone => shape == 0;
    internal Rigidbody FindBody()
{
    Transform parentRaw = transform;
    while ((object)parentRaw != null)
    {
        foreach (Component part in parentRaw.gameObject.parts)
        {
            if (part is Rigidbody { destroyed: false } rigidbody)
            {
                return rigidbody;
            }
            if (part is ArticulationBody articulationBody && !part.destroyed && articulationBody.enabled)
            {
                return null;
            }
        }
        parentRaw = parentRaw.parentRaw;
    }
    return null;
}
    /// Shape of this collider, placed in its body's space: kind, size, mesh, position, rotation. False when there is nothing to build.
    internal abstract bool Form(out int kind, out Vector3 size, out nint mesh, out Vector3 p, out Quaternion q);
    internal nint Actor
{
    get
    {
        Rigidbody rigidbody = body;
        if ((object)rigidbody == null || rigidbody.ptr == 0)
        {
            ArticulationBody articulationBody = art;
            if ((object)articulationBody == null || articulationBody.ptr == 0)
            {
                return own;
            }
            return articulationBody.ptr;
        }
        return rigidbody.ptr;
    }
}
    protected void Rel(Vector3 center, out Vector3 p, out Quaternion q)
{
    Transform transform = base.transform;
    Vector3 vector = transform.TransformPoint(center);
    Transform transform2 = Base;
    if ((object)transform2 != null)
    {
        if ((object)transform2 == transform)
        {
            p = Vector3.Scale(center, transform.lossyScale);
            q = Quaternion.identity;
        }
        else
        {
            Quaternion quaternion = Quaternion.Inverse(transform2.rotation);
            p = quaternion * (vector - transform2.position);
            q = quaternion * transform.rotation;
        }
    }
    else
    {
        p = Quaternion.Inverse(transform.rotation) * (vector - transform.position);
        q = Quaternion.identity;
    }
}
    protected Vector3 Scale { get { var s = transform.lossyScale; return new(MathF.Abs(s.x), MathF.Abs(s.y), MathF.Abs(s.z)); } }
    private bool Wants
{
    get
    {
        if (!World.Listens(gameObject))
        {
            Rigidbody rigidbody = body;
            if ((object)rigidbody == null || !World.Listens(rigidbody.gameObject))
            {
                ArticulationBody articulationBody = art;
                if ((object)articulationBody != null)
                {
                    return World.Listens(articulationBody.gameObject);
                }
                return false;
            }
        }
        return true;
    }
}
    int Bits => (trig ? 1 : 0) | (Wants ? 2 : 0) | (body is { collisionDetectionMode: CollisionDetectionMode.Continuous or CollisionDetectionMode.ContinuousDynamic } ? 4 : 0) | (pairs ? 8 : 0) | (body is { detectCollisions: false } ? 16 : 0);
    internal override void Enter()
{
    if (!World.open || shape != 0)
    {
        return;
    }
    body = FindBody();
    Rigidbody rigidbody = body;
    if ((object)rigidbody != null && rigidbody.ptr == 0)
    {
        if (rigidbody.entered)
        {
            rigidbody.Enter();
        }
        if (shape != 0)
        {
            return;
        }
        if (rigidbody.ptr == 0)
        {
            body = null;
        }
    }
    art = (((object)body == null) ? FindArt() : null);
    ArticulationBody articulationBody = art;
    if ((object)articulationBody != null && articulationBody.ptr == 0)
    {
        art.Build();
        if (shape != 0)
        {
            return;
        }
        if (art.ptr == 0)
        {
            art = null;
        }
    }
    if (body == null && (object)art == null)
    {
        own = Px.px_actor(0, transform.position, transform.rotation, 0uL);
    }
    if (!Form(out var kind, out sz, out var mesh, out lp, out lr))
    {
        if (own != 0)
        {
            Px.px_release(own);
            own = 0;
        }
        World.Add(this);
        return;
    }
    bits = Bits;
    lay = gameObject.layer;
    matPtr = (mat ?? PhysicsMaterial.Plain).Ptr;
    if (kind == 4)
    {
        Rigidbody rigidbody2 = body;
        if ((((object)rigidbody2 != null && !rigidbody2.isKinematic) || (object)art != null) && !trig)
        {
            Debug.LogError("'" + name + "': a Mesh Collider on a moving Rigidbody has to be Convex, or the Rigidbody has to be Kinematic", this);
            if (own != 0)
            {
                Px.px_release(own);
                own = 0;
            }
            World.Add(this);
            return;
        }
    }
    shape = Px.px_shape(Actor, kind, in sz, mesh, in lp, in lr, matPtr, bits, lay, contactOffset, (ulong)GetInstanceID());
    exS = (inS = 0u);
    prS = 0;
    if (shape != 0 && ((int)outL != 0 || (int)inL != 0 || ((object)body != null && ((int)body.excludeLayers != 0 || (int)body.includeLayers != 0))))
    {
        Refilter();
    }
    seen = transform.version;
    World.Add(this);
    if (body != null)
    {
        body.cols.Add(this);
        body.ShapesChanged();
    }
    if ((object)art != null)
    {
        art.cols.Add(this);
        art.massDirty = true;
    }
    if (shape == 0)
    {
        int num = -1;
        Debug.LogWarning("'" + name + "': the collider's shape could not be built. " + World.Trouble(ref num), this);
    }
}
    internal override void Leave()
{
    Rigidbody rigidbody = body;
    ArticulationBody articulationBody = art;
    Drop();
    if ((object)articulationBody != null)
    {
        articulationBody.cols.Remove(this);
        articulationBody.massDirty = true;
    }
    art = null;
    if (rigidbody != null)
    {
        rigidbody.cols.Remove(this);
        rigidbody.ShapesChanged();
        if (rigidbody.ptr != 0)
        {
            rigidbody.WakeUp();
        }
    }
    body = null;
}
    internal virtual void Drop()
{
    if (World.open)
    {
        if (shape != 0 && Actor != 0)
        {
            Px.px_shape_free(Actor, shape);
        }
        if (own != 0)
        {
            Px.px_release(own);
        }
        World.Gone(this);
    }
    shape = (own = 0);
    if (!World.open)
    {
        body = null;
        art = null;
    }
} internal void Reattach() { if (!World.open || !entered) return; Leave(); Enter(); } internal override void Changed() { if (World.open && entered) Reshape(true); }
    /// Applies a new size or centre, keeping the shape where possible.
    internal void Reshape(bool force = false)
{
    if (!World.open || !entered)
    {
        return;
    }
    int kind;
    Vector3 size;
    nint mesh;
    Vector3 p;
    Quaternion q;
    if (shape == 0)
    {
        if (force)
        {
            Reattach();
        }
    }
    else if (!Form(out kind, out size, out mesh, out p, out q))
    {
        Reattach();
    }
    else
    {
        if (!force && size == sz && p == lp && Same(q, lr))
        {
            return;
        }
        if (Px.px_shape_geo(shape, kind, in size, mesh, in p, in q) == 0)
        {
            Reattach();
            return;
        }
        if ((size != sz) | force)
        {
            body?.ShapesChanged();
            if ((object)art != null)
            {
                art.massDirty = true;
            }
        }
        sz = size;
        lp = p;
        lr = q;
        if (force)
        {
            Refilter();
        }
    }
} static bool Same(Quaternion a, Quaternion b) => MathF.Abs(a.x - b.x) + MathF.Abs(a.y - b.y) + MathF.Abs(a.z - b.z) + MathF.Abs(a.w - b.w) < 1e-6f;
    internal void Refilter()
{
    if (shape != 0)
    {
        int num = Bits;
        int layer = gameObject.layer;
        nint ptr = (mat ?? PhysicsMaterial.Plain).Ptr;
        bool flag = num != bits || layer != lay || pairs;
        bits = num;
        lay = layer;
        matPtr = ptr;
        Px.px_shape_set(shape, ptr, num, layer, contactOffset);
        uint num2 = (uint)((int)outL | (int)(body?.excludeLayers ?? ((LayerMask)0)));
        uint num3 = (uint)((int)inL | (int)(body?.includeLayers ?? ((LayerMask)0)));
        if (num2 != exS || num3 != inS || prio != prS)
        {
            exS = num2;
            inS = num3;
            prS = prio;
            flag = true;
            Px.px_shape_masks(shape, num2, num3, prio);
        }
        if (flag)
        {
            Px.px_refilter(Actor);
        }
    }
}
    internal virtual void Follow()
{
    if (shape == 0)
    {
        return;
    }
    if (gameObject.layer != lay)
    {
        Refilter();
    }
    if (mat != null && mat.Ptr != matPtr)
    {
        Refilter();
    }
    Transform transform = base.transform;
    if (transform.version == seen)
    {
        return;
    }
    seen = transform.version;
    Rigidbody rigidbody = FindBody();
    if ((object)rigidbody != body && (rigidbody == null || rigidbody.ptr != 0))
    {
        Reattach();
        return;
    }
    if ((object)body == null && (object)FindArt() != art)
    {
        Reattach();
        return;
    }
    if (own != 0)
    {
        Px.px_set_pose(own, transform.position, transform.rotation, 0);
    }
    Reshape();
}
    public virtual Bounds bounds { get { if (shape != 0) { Px.px_bounds(Actor, shape, out var a, out var b); var r = new Bounds(); r.SetMinMax(a, b); return r; } return Local().Transformed(transform.localToWorldMatrix); } } internal virtual Bounds Local() => new(Vector3.zero, Vector3.one);
    /// Worked out from the numbers while no physics runs, as when a scene is being edited.
    Vector3 Near(Vector3 p) { var b = Local(); if (this is SphereCollider) { var c = transform.TransformPoint(b.center); var k = transform.lossyScale; float r = b.extents.x * Mathf.Max(MathF.Abs(k.x), Mathf.Max(MathF.Abs(k.y), MathF.Abs(k.z))); var d = p - c; return d.magnitude <= r ? p : c + d.normalized * r; } var l = transform.InverseTransformPoint(p); var q = Vector3.Max(b.min, Vector3.Min(b.max, l)); return q == l ? p : transform.TransformPoint(q); }
    public Vector3 ClosestPoint(Vector3 position) { if (shape == 0) return Near(position); return Px.px_closest(Actor, shape, position, out var r) < 0 ? ClosestPointOnBounds(position) : r; } public Vector3 ClosestPointOnBounds(Vector3 position) { var b = bounds; return Vector3.Max(b.min, Vector3.Min(b.max, position)); }
    public bool Raycast(Ray ray, out RaycastHit hitInfo, float maxDistance) { hitInfo = default; if (shape == 0 || Px.px_shape_ray(Actor, shape, ray.origin, ray.direction, maxDistance, out var h) == 0) return false; hitInfo = new(h); return true; }
    static void Arc(Vector3 c, Vector3 n, Vector3 from, float r) { var q = from.normalized * r; for (int i = 0; i < 16; i++) Gizmos.DrawLine(c + Quaternion.AngleAxis(i * 180f / 16, n) * q, c + Quaternion.AngleAxis((i + 1) * 180f / 16, n) * q); } internal static void WireCapsule(Vector3 c, Quaternion q, float r, float half) { Vector3 u = q * Vector3.up, s = q * Vector3.right, f = q * Vector3.forward, a = c + u * half, b = c - u * half; Gizmos.DrawCircle(a, u, r, 32); Gizmos.DrawCircle(b, u, r, 32); foreach (var d in new[] { s, -s, f, -f }) Gizmos.DrawLine(a + d * r, b + d * r); Arc(a, f, s, r); Arc(a, s, -f, r); Arc(b, f, -s, r); Arc(b, s, f, r); }
    /// Draws the shape's outline in the scene view.
    internal abstract void Draw(); internal virtual void Fit(Bounds b) { } internal override void Added() { if (Seen(gameObject, false) is { } b) Fit(b); }
    /// The box around what an object shows, in its own space; with everything under it when asked.
    internal static Bounds? Seen(GameObject g, bool deep) { Bounds? all = null; void One(GameObject o) { Bounds? b = null; foreach (var c in o.parts) { if (c is MeshFilter { sharedMesh: { } m } && m != null) b = m.bounds; else if (c is SkinnedMeshRenderer { sharedMesh: not null } k) b = k.localBounds; else if (c is SpriteRenderer { sprite: not null } s) { var q = s.localBounds; q.size = new(q.size.x, q.size.y, Mathf.Max(q.size.z, .2f)); b = q; } } if (b is not { } x) return; if (!ReferenceEquals(o, g)) x = x.Transformed(g.transform.worldToLocalMatrix * o.transform.localToWorldMatrix); if (all is { } y) { y.Encapsulate(x); all = y; } else all = x; } One(g); void Under(Transform t) { foreach (var k in t.kids) if (k.gameObject.activeSelf) { One(k.gameObject); Under(k); } } if (deep) Under(g.transform); return all; }
    public void FitToObject() { if (Seen(gameObject, true) is { } b) Fit(b); }

    private ArticulationBody art;

    private LayerMask outL;

    private LayerMask inL;

    private int prio;

    private uint exS;

    private uint inS;

    private int prS;

    public ArticulationBody attachedArticulationBody
    {
        get
        {
            if (!World.open || shape == 0)
            {
                return FindArt();
            }
            return art;
        }
    }

    private Transform Base
    {
        get
        {
            Rigidbody rigidbody = body;
            if ((object)rigidbody == null || rigidbody.ptr == 0)
            {
                ArticulationBody articulationBody = art;
                if ((object)articulationBody == null || articulationBody.ptr == 0)
                {
                    return null;
                }
                return art.transform;
            }
            return body.transform;
        }
    }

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
            Refilter();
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
            Refilter();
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
            Refilter();
        }
    }

    internal ArticulationBody FindArt()
    {
        Transform parentRaw = transform;
        while ((object)parentRaw != null)
        {
            foreach (Component part in parentRaw.gameObject.parts)
            {
                if (part is Rigidbody && !part.destroyed)
                {
                    return null;
                }
                if (part is ArticulationBody articulationBody && !part.destroyed && articulationBody.enabled)
                {
                    return articulationBody;
                }
            }
            parentRaw = parentRaw.parentRaw;
        }
        return null;
    }
}
public sealed class BoxCollider : Collider {
    Vector3 c, s = Vector3.one; [Show] public Vector3 center { get => c; set { c = value; Reshape(); } } [Show] public Vector3 size { get => s; set { s = value; Reshape(); } }
    internal override bool Form(out int kind, out Vector3 size, out nint mesh, out Vector3 p, out Quaternion q) { kind = 0; mesh = 0; size = Vector3.Scale(new(MathF.Abs(s.x), MathF.Abs(s.y), MathF.Abs(s.z)), Scale) * .5f; Rel(c, out p, out q); return true; } internal override void Fit(Bounds b) { c = b.center; size = new(Mathf.Max(b.size.x, .001f), Mathf.Max(b.size.y, .001f), Mathf.Max(b.size.z, .001f)); } internal override Bounds Local() => new(c, s); internal override void Draw() { Gizmos.matrix = transform.localToWorldMatrix; Gizmos.DrawWireCube(c, s); Gizmos.matrix = Matrix4x4.identity; }
}
public sealed class SphereCollider : Collider {
    Vector3 c; float r = .5f; [Show] public Vector3 center { get => c; set { c = value; Reshape(); } } [Show, Min(0)] public float radius { get => r; set { r = value; Reshape(); } } float R { get { var k = Scale; return r * Mathf.Max(k.x, Mathf.Max(k.y, k.z)); } }
    internal override bool Form(out int kind, out Vector3 size, out nint mesh, out Vector3 p, out Quaternion q) { kind = 1; mesh = 0; size = new(R, 0, 0); Rel(c, out p, out q); return true; } internal override void Fit(Bounds b) { c = b.center; radius = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) / 2; } internal override Bounds Local() => new(c, Vector3.one * r * 2); internal override void Draw() => Gizmos.DrawWireSphere(transform.TransformPoint(c), R);
}
public enum CapsuleDirection { X, Y, Z }
public sealed class CapsuleCollider : Collider {
    Vector3 c; float r = .5f, h = 2; CapsuleDirection d = CapsuleDirection.Y; [Show] public Vector3 center { get => c; set { c = value; Reshape(); } } [Show, Min(0)] public float radius { get => r; set { r = value; Reshape(); } } [Show, Min(0)] public float height { get => h; set { h = value; Reshape(); } } [Show] public CapsuleDirection axis { get => d; set { d = value; Reshape(); } } public int direction { get => (int)d; set => axis = (CapsuleDirection)value; }
    (float r, float half) Dim() { var k = Scale; float a = d == CapsuleDirection.X ? k.x : d == CapsuleDirection.Y ? k.y : k.z, b = d == CapsuleDirection.X ? Mathf.Max(k.y, k.z) : d == CapsuleDirection.Y ? Mathf.Max(k.x, k.z) : Mathf.Max(k.x, k.y); float rr = r * b; return (rr, Mathf.Max(0, h * a * .5f - rr)); } static readonly Quaternion toY = Quaternion.Euler(0, 0, 90), toZ = Quaternion.Euler(0, -90, 0); Quaternion Turn => d == CapsuleDirection.X ? Quaternion.identity : d == CapsuleDirection.Y ? toY : toZ;
    internal override bool Form(out int kind, out Vector3 size, out nint mesh, out Vector3 p, out Quaternion q) { mesh = 0; var (rr, hh) = Dim(); Rel(c, out p, out q); if (hh < 1e-4f) { kind = 1; size = new(rr, 0, 0); return true; } kind = 2; size = new(rr, hh, 0); q *= Turn; return true; } internal override void Fit(Bounds b) { var z = b.size; int i = z.x > z.y && z.x > z.z ? 0 : z.z > z.y && z.z > z.x ? 2 : 1; c = b.center; d = (CapsuleDirection)i; r = Mathf.Max(z[(i + 1) % 3], z[(i + 2) % 3]) / 2; height = z[i]; } internal override Bounds Local() { var s = Vector3.one * r * 2; if (d == CapsuleDirection.X) s.x = Mathf.Max(h, s.x); else if (d == CapsuleDirection.Y) s.y = Mathf.Max(h, s.y); else s.z = Mathf.Max(h, s.z); return new(c, s); } internal override void Draw() { var (rr, hh) = Dim(); WireCapsule(transform.TransformPoint(c), transform.rotation * Turn * Quaternion.Euler(0, 0, -90), rr, hh); }
}
/// Uses a mesh as the shape: exact but fixed in place, or its convex hull for moving bodies.
public sealed unsafe partial class MeshCollider : Collider {
    sealed class Cooked { public int stamp; public nint tri, hull; public bool triBad, hullBad; /// The meshes of the physics engine are let go on its own thread, once nothing asks for this mesh any more.
        internal void Drop() { if (tri != 0) World.spent.Enqueue(tri); if (hull != 0) World.spent.Enqueue(hull); tri = hull = 0; } ~Cooked() => Drop(); } static readonly ConditionalWeakTable<Mesh, Cooked> cooked = new(); Mesh m; bool cv; [Show] public Mesh sharedMesh { get => m; set { m = value; if (shape != 0 || entered) Reattach(); } } [Show] public bool convex { get => cv; set { if (cv == value) return; cv = value; Reattach(); } }
    /// How the shape is prepared. The engine welds corners and prepares for quick queries always; the choice is kept for scripts that ask.
    public MeshColliderCookingOptions cookingOptions { get; set; } = (MeshColliderCookingOptions)30;
    internal static nint Cook(Mesh m, bool convex) { if (!World.Have || m.vertexCount < 3) return 0; while (World.spent.TryDequeue(out var old)) Px.px_mesh_free(old); var k = cooked.GetOrCreateValue(m); if (k.stamp != m.Stamp) { k.stamp = m.Stamp; k.Drop(); k.triBad = k.hullBad = false; } if (convex) { if (k.hull == 0 && !k.hullBad) { var v = m.rawVertices; fixed (Vector3* p = v) k.hull = Px.px_convex(p, v.Length); k.hullBad = k.hull == 0; } return k.hull; } if (k.tri == 0 && !k.triBad) { var v = m.rawVertices; var t = m.triangles; if (t.Length >= 3) fixed (Vector3* p = v) fixed (int* i = t) k.tri = Px.px_mesh(p, v.Length, i, t.Length / 3); k.triBad = k.tri == 0; } return k.tri; }
    internal override bool Form(out int kind, out Vector3 size, out nint mesh, out Vector3 p, out Quaternion q) { bool hull = cv || isTrigger; kind = hull ? 3 : 4; size = hull ? Scale : transform.lossyScale; mesh = 0; Rel(Vector3.zero, out p, out q); if (m == null) return false; mesh = Cook(m, hull); return mesh != 0; } internal override Bounds Local() => m != null ? m.bounds : default;
    internal override void Draw() { if (m == null) return; var v = m.rawVertices; var t = m.triangles; if (t.Length > 9000) { var b = m.bounds; Gizmos.matrix = transform.localToWorldMatrix; Gizmos.DrawWireCube(b.center, b.size); Gizmos.matrix = Matrix4x4.identity; return; } Gizmos.matrix = transform.localToWorldMatrix; for (int i = 0; i + 2 < t.Length; i += 3) { Gizmos.DrawLine(v[t[i]], v[t[i + 1]]); Gizmos.DrawLine(v[t[i + 1]], v[t[i + 2]]); Gizmos.DrawLine(v[t[i + 2]], v[t[i]]); } Gizmos.matrix = Matrix4x4.identity; }
}
[Flags] public enum CollisionFlags { None = 0, Sides = 1, Above = 2, Below = 4, CollidedSides = 1, CollidedAbove = 2, CollidedBelow = 4 }
public class ControllerColliderHit { public CharacterController controller { get; internal set; } public Collider collider { get; internal set; } public Rigidbody rigidbody => collider?.attachedRigidbody; public GameObject gameObject => collider?.gameObject; public Transform transform => collider?.transform; public Vector3 point { get; internal set; } public Vector3 normal { get; internal set; } public Vector3 moveDirection { get; internal set; } public float moveLength { get; internal set; } }
/// Walks a capsule through the level: slides along walls, climbs steps and slopes, never tips over.
[DisallowMultipleComponent] public sealed unsafe partial class CharacterController : Collider {
    nint ctrl; float slope = 45, step = .3f, skin = .08f, min = .001f, r = .5f, h = 2, fall; Vector3 c; int at = -1; bool detect = true; void S() { if (ctrl != 0) Px.px_ctrl_set(ctrl, R, H, slope * Mathf.Deg2Rad, step * Scale.y, skin, gameObject.layer); }
    [Show, Range(0, 180)] public float slopeLimit { get => slope; set { slope = value; S(); } } [Show, Min(0)] public float stepOffset { get => step; set { step = value; S(); } } [Show, Min(.0001f)] public float skinWidth { get => skin; set { skin = value; S(); } } [Show, Min(0)] public float minMoveDistance { get => min; set => min = value; } [Show] public Vector3 center { get => c; set { c = value; at = -1; } } [Show, Min(0)] public float radius { get => r; set { r = value; S(); } } [Show, Min(0)] public float height { get => h; set { h = value; S(); } } public bool detectCollisions { get => detect; set => detect = value; }
    float R { get { var k = Scale; return r * Mathf.Max(k.x, k.z); } } float H => Mathf.Max(0, h * Scale.y - 2 * R); public bool isGrounded { get; private set; } public CollisionFlags collisionFlags { get; private set; } public Vector3 velocity { get; private set; }
    internal override bool Form(out int kind, out Vector3 size, out nint mesh, out Vector3 p, out Quaternion q) { kind = 2; size = new(R, H * .5f, 0); mesh = 0; p = default; q = Quaternion.identity; return true; } Vector3 Mid => transform.position + Vector3.Scale(c, transform.lossyScale);
    internal override void Enter() { if (!World.open || ctrl != 0) return; ctrl = Px.px_ctrl(Mid, R, H, slope * Mathf.Deg2Rad, step * Scale.y, skin, PhysicsMaterial.Plain.Ptr, 0, (ulong)GetInstanceID(), gameObject.layer); if (ctrl == 0) { Debug.LogWarning($"'{name}': the Character Controller's sizes are not usable", this); return; } shape = Px.px_ctrl_shape(ctrl); own = Px.px_ctrl_actor(ctrl); at = transform.version; World.Add(this); } internal override void Leave() => Drop(); internal override void Drop() { if (World.open && ctrl != 0) { World.Gone(this); Px.px_ctrl_free(ctrl); } ctrl = shape = own = 0; isGrounded = false; } internal override void Changed() => S();
    internal override void Follow() { if (ctrl == 0 || transform.version == at) return; at = transform.version; Px.px_ctrl_pose(ctrl, Mid); }
    public CollisionFlags Move(Vector3 motion) { if (ctrl == 0) { if (Runtime.isPlaying) Debug.LogWarning("CharacterController.Move was called on an inactive controller", this); return 0; } Follow(); float dt = Mathf.Max(1e-5f, Time.deltaTime); var from = Mid; int f = Px.px_ctrl_move(ctrl, motion, dt, min, gameObject.layer, out var p, out var hits, out int n); var list = new ControllerColliderHit[n]; for (int i = 0; i < n; i++) list[i] = new() { controller = this, collider = World.Col(hits[i].id), point = hits[i].p, normal = hits[i].n, moveDirection = hits[i].dir, moveLength = hits[i].len }; transform.position += p - from; at = transform.version; velocity = (p - from) * (1 / dt); collisionFlags = (CollisionFlags)f; isGrounded = (f & 4) != 0; foreach (var x in list) if (x.collider != null) Runtime.Notify(gameObject, "OnControllerColliderHit", x); return collisionFlags; }
    public bool SimpleMove(Vector3 speed) { if (isGrounded) fall = 0; fall += Physics.gravity.y * Time.deltaTime; speed.y = fall; Move(speed * Time.deltaTime); return isGrounded; } internal override void Fit(Bounds b) { c = b.center; r = Mathf.Max(b.size.x, b.size.z) / 2; height = b.size.y; } internal override Bounds Local() => new(c, new(r * 2, Mathf.Max(h, r * 2), r * 2)); internal override void Draw() => WireCapsule(Mid, Quaternion.identity, R, H * .5f);
}
