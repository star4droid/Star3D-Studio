using System.Collections.Generic; using System; using System.Linq; using System.Numerics;
namespace Star3D;
/// Lets a mesh hang, fold and blow in the wind. Points that are pinned follow the object or its bones.
[DisallowMultipleComponent] public sealed partial class Cloth : Behaviour {
    ClothSkinningCoefficient[] co; float[] reach, keepOut; Vector3[] hn; float rest; bool asleep; Vector3[] slept;
    [Show, Range(0, 1), Tooltip("How much it sticks to what it touches")] public float friction { get; set; } = .5f; [Show, Min(0), Tooltip("Slower than this it lies still, and costs nothing")] public float sleepThreshold { get; set; } = .1f; [Show, Tooltip("Keeps points from going further from the fixed ones than the cloth is long")] public bool useTethers { get; set; } = true; [Show, Range(0, 1), Tooltip("How much of the movement of its object it feels")] public float worldVelocityScale { get; set; } = 1; [Show, Range(0, 1)] public float worldAccelerationScale { get; set; } = 1; [Show, Range(30, 240), Tooltip("Steps in a second. More are steadier and cost more")] public float clothSolverFrequency { get; set; } = 120; public float stiffnessFrequency { get; set; } = 10; public float collisionMassScale { get; set; } public bool useVirtualParticles { get; set; } public bool enableContinuousCollision { get; set; } = true;
    /// How far each point may go, and how far it may sink into the body, one for each corner of the mesh.
    [Show, HideInInspector] public float[] distances { get; set; } = []; public ClothSkinningCoefficient[] coefficients { get { int n = SourceMesh?.vertexCount ?? 0; if (co != null && co.Length == n) return (ClothSkinningCoefficient[])co.Clone(); var o = new ClothSkinningCoefficient[n]; for (int i = 0; i < n; i++) o[i] = new() { maxDistance = distances.Length == n ? distances[i] : pinned.Contains(i) ? 0 : maxDistance > 0 ? maxDistance : float.MaxValue, collisionSphereDistance = float.MaxValue }; return o; } set { co = value; distances = value.Select(c => Mathf.Min(c.maxDistance, 1e6f)).ToArray(); src = null; } } public ClothSphereColliderPair[] sphereColliders { get => colliders.OfType<SphereCollider>().Select(s => new ClothSphereColliderPair(s)).ToArray(); set { colliders.RemoveAll(c => c is SphereCollider); foreach (var p in value) { if (p.first != null) colliders.Add(p.first); if (p.second != null) colliders.Add(p.second); } } } public CapsuleCollider[] capsuleColliders { get => colliders.OfType<CapsuleCollider>().ToArray(); set { colliders.RemoveAll(c => c is CapsuleCollider); colliders.AddRange(value.Where(c => c != null)); } }
    /// The points as they hang now, from the middle of the object.
    public Vector3[] vertices => wv != null ? (Vector3[])wv.Clone() : SourceMesh?.rawVertices ?? []; public Vector3[] normals => made != null ? made.rawNormals : SourceMesh?.rawNormals ?? []; public void SetEnabledFading(bool on, float interpolationTime = .5f) => enabled = on; (Vector3 p, Quaternion q)? place; float tetherAll;
    [Show, Range(0, 1), Tooltip("How firmly it keeps its size")] public float stretchingStiffness { get; set; } = 1; [Show, Range(0, 1), Tooltip("How firmly it stays flat")] public float bendingStiffness { get; set; } = .1f; [Show, Range(0, 1)] public float damping { get; set; } = .03f; [Show] public bool useGravity { get; set; } = true; [Show] public Vector3 externalAcceleration { get; set; } [Show, Tooltip("Pushes by chance, up to this much")] public Vector3 randomAcceleration { get; set; } [Show, Tooltip("Air that moves past it")] public Vector3 wind { get; set; } [Show, Min(0), Tooltip("How far a loose point may go from where it would be, 0 for any distance")] public float maxDistance { get; set; } [Show, Min(.001f), Tooltip("Space kept from colliders")] public float thickness { get; set; } = .02f; [Show, Range(1, 16)] public int solverIterations { get; set; } = 6; [Show, Tooltip("Spheres and capsules it does not go through")] public List<Collider> colliders { get; set; } = new(); [Show] public bool ground { get; set; } [Show] public float groundHeight { get; set; } [Show, HideInInspector] public List<int> pinned { get; set; } = new();
    internal static readonly List<Cloth> all = new(); internal override void Enter() => all.Add(this); internal override void Leave() { all.Remove(this); Drop(); }
    Renderer r; Mesh src, made; int stamp; int[] weld, first; Vector3[] p, was, home; float[] free; (int a, int b, float len)[] edges, bends; int[] tri; Vector3[] wn, wv; float noise; bool cold = true; void Drop() { if (r is not null) r.over = null; made = null; src = null; }
    public Mesh SourceMesh { get { r = r is null || r.destroyed ? GetComponent<SkinnedMeshRenderer>() ?? (Renderer)GetComponent<MeshRenderer>() : r; return r?.DrawMesh; } }
    public void ClearTransformMotion() => cold = true; internal static void TickAll(float dt) { foreach (var c in all.ToArray()) if (c.isActiveAndEnabled) c.Tick(dt); else if (c.r is not null) c.r.over = null; }
    /// Points at the same place count as one, so the cloth does not fall apart along its seams.
    public static int[] Weld(Mesh m, out int[] first) { var v = m.rawVertices; var o = new int[v.Length]; var f = new List<int>(); float q = 1 / Mathf.Max(1e-6f, m.bounds.size.magnitude * 1e-4f); var at = new Dictionary<(int, int, int), int>(); for (int i = 0; i < v.Length; i++) { var k = ((int)MathF.Round(v[i].x * q), (int)MathF.Round(v[i].y * q), (int)MathF.Round(v[i].z * q)); if (!at.TryGetValue(k, out o[i])) { at[k] = o[i] = f.Count; f.Add(i); } } first = f.ToArray(); return o; }
    void Build(Mesh m) { src = m; stamp = m.Stamp; weld = Weld(m, out first); int n = first.Length; p = new Vector3[n]; was = new Vector3[n]; home = new Vector3[n]; free = new float[n]; wn = new Vector3[n]; wv = new Vector3[m.vertexCount]; Array.Fill(free, 1); foreach (int i in pinned) if (i >= 0 && i < weld.Length) free[weld[i]] = 0; reach = null; keepOut = null; if (distances.Length == weld.Length) { reach = new float[n]; Array.Fill(reach, float.MaxValue); for (int i = 0; i < weld.Length; i++) reach[weld[i]] = Mathf.Min(reach[weld[i]], distances[i]); for (int i = 0; i < n; i++) if (reach[i] <= 0) free[i] = 0; } if (co != null && co.Length == weld.Length && co.Any(c => c.collisionSphereDistance < 1e6f)) { keepOut = new float[n]; Array.Fill(keepOut, float.MaxValue); for (int i = 0; i < weld.Length; i++) keepOut[weld[i]] = Mathf.Min(keepOut[weld[i]], co[i].collisionSphereDistance); } var sc = transform.lossyScale; var t = m.triangles; tri = t.Select(i => weld[i]).ToArray(); var v = m.rawVertices; float L(int a, int b) => Vector3.Scale(v[first[a]] - v[first[b]], sc).magnitude; var e = new Dictionary<long, int>(); var el = new List<(int, int, float)>(); var bl = new List<(int, int, float)>(); for (int i = 0; i + 2 < tri.Length; i += 3) for (int k = 0; k < 3; k++) { int a = tri[i + k], b = tri[i + (k + 1) % 3], c = tri[i + (k + 2) % 3]; if (a == b) continue; long key = a < b ? (long)a << 32 | (uint)b : (long)b << 32 | (uint)a; if (e.TryGetValue(key, out int o)) { if (o != c && o >= 0) { bl.Add((o, c, L(o, c))); e[key] = -1; } } else { e[key] = c; el.Add((a, b, L(a, b))); } } edges = el.ToArray(); bends = bl.ToArray(); Tethers(n); if (n < 4000) { edges = Shuffle(edges); bends = Shuffle(bends); } made = m.ForMorph(); made.rawBoneWeights = []; cold = true; }
    (int a, int b, float len)[] ties = [];
    /// The longest that each loose point may be from its nearest fixed one, along the cloth.
    void Tethers(int n) { ties = []; if (!Array.Exists(free, x => x == 0)) return; var d = new float[n]; var from = new int[n]; Array.Fill(d, float.MaxValue); var near = new List<(int, float)>[n]; for (int i = 0; i < n; i++) near[i] = new(); foreach (var (a, b, l) in edges) { near[a].Add((b, l)); near[b].Add((a, l)); } foreach (var (a, b, l) in bends) { near[a].Add((b, l)); near[b].Add((a, l)); } var q = new PriorityQueue<int, float>(); for (int i = 0; i < n; i++) if (free[i] == 0) { d[i] = 0; from[i] = i; q.Enqueue(i, 0); } while (q.TryDequeue(out int i, out float at)) { if (at > d[i]) continue; foreach (var (j, l) in near[i]) if (d[i] + l < d[j]) { d[j] = d[i] + l; from[j] = from[i]; q.Enqueue(j, d[j]); } } ties = Enumerable.Range(0, n).Where(i => free[i] > 0 && d[i] < float.MaxValue).Select(i => (from[i], i, d[i])).ToArray(); }
    static T[] Shuffle<T>(T[] a) { var g = new System.Random(7); for (int i = a.Length - 1; i > 0; i--) { int j = g.Next(i + 1); (a[i], a[j]) = (a[j], a[i]); } return a; }
    void Home() { var v = src.rawVertices; if (r is SkinnedMeshRenderer { BoneCount: > 0 } s) { var bw = src.rawBoneWeights; var bp = src.rawBindposes; var bm = new Matrix4x4[bp.Length]; for (int i = 0; i < bm.Length; i++) bm[i] = i < s.bones.Length && s.bones[i] != null ? s.bones[i].localToWorldMatrix * bp[i] : transform.localToWorldMatrix; for (int i = 0; i < first.Length; i++) { int k = first[i]; var w = bw[k]; home[i] = bm[w.boneIndex0].MultiplyPoint3x4(v[k]) * w.weight0 + (w.weight1 > 0 ? bm[w.boneIndex1].MultiplyPoint3x4(v[k]) * w.weight1 : default) + (w.weight2 > 0 ? bm[w.boneIndex2].MultiplyPoint3x4(v[k]) * w.weight2 : default) + (w.weight3 > 0 ? bm[w.boneIndex3].MultiplyPoint3x4(v[k]) * w.weight3 : default); } return; } var m = transform.localToWorldMatrix; for (int i = 0; i < first.Length; i++) home[i] = m.MultiplyPoint3x4(v[first[i]]); }
    private void Tick(float dt)
{
    if (dt <= 0f)
    {
        return;
    }
    if ((object)r != null)
    {
        r.over = null;
    }
    Mesh sourceMesh = SourceMesh;
    if (sourceMesh == null || sourceMesh.vertexCount == 0)
    {
        return;
    }
    if (sourceMesh != src || sourceMesh.Stamp != stamp || made == null)
    {
        Build(sourceMesh);
    }
    Home();
    if (cold)
    {
        cold = false;
        Array.Copy(home, p, p.Length);
        Array.Copy(home, was, p.Length);
    }
    // moving the whole object drags the cloth less when it should feel less of it
    if (place is { } pl && (worldVelocityScale < 1f || worldAccelerationScale < 1f))
    {
        Quaternion turn = transform.rotation * Quaternion.Inverse(pl.q);
        float carry = 1f - worldVelocityScale;
        for (int i = 0; i < p.Length; i++)
        {
            Vector3 to = transform.position + turn * (p[i] - pl.p) - p[i];
            p[i] += to * carry;
            was[i] += to * Mathf.Lerp(carry, 1f, (1f - worldAccelerationScale) * worldVelocityScale);
        }
    }
    bool still = place is { } old && (old.p - transform.position).sqrMagnitude < 1E-10f && Quaternion.Dot(old.q, transform.rotation) is > 0.9999999f or < -0.9999999f;
    place = (transform.position, transform.rotation);
    if (sleepThreshold > 0f && still && rest > 0.5f && wind == Vector3.zero && randomAcceleration == Vector3.zero && Same())
    {
        r.over = made;
        return;
    }
    dt = Mathf.Min(dt, 0.033f);
    int num = Mathf.Clamp(Mathf.CeilToInt(dt * Mathf.Max(30f, clothSolverFrequency) - 0.01f), 1, 8);
    float num2 = dt / (float)num;
    noise += dt;
    Vector3 vector = (useGravity ? Physics.gravity : Vector3.zero) + externalAcceleration;
    float num3 = MathF.Exp((0f - damping) * 12f * num2);
    int num4 = p.Length;
    float k = 1f - MathF.Pow(1f - stretchingStiffness * 0.98f, 1f / (float)solverIterations * 2f);
    float num5 = bendingStiffness * bendingStiffness * 0.6f;
    for (int i = 0; i < num; i++)
    {
        float num6 = noise + (float)i * num2;
        Vector3 vector2 = ((randomAcceleration.sqrMagnitude > 0f) ? new Vector3((Mathf.PerlinNoise(num6 * 3f, 0.5f) * 2f - 1f) * randomAcceleration.x, (Mathf.PerlinNoise(num6 * 3f, 7.5f) * 2f - 1f) * randomAcceleration.y, (Mathf.PerlinNoise(num6 * 3f, 19.5f) * 2f - 1f) * randomAcceleration.z) : default(Vector3));
        Vector3 vector3 = (wind + WindZone.At(transform.position)) * (0.7f + 0.6f * Mathf.PerlinNoise(num6 * 1.7f, 3.3f));
        if (vector3.sqrMagnitude > 0f)
        {
            Array.Clear(wn);
            for (int j = 0; j + 2 < tri.Length; j += 3)
            {
                int num7 = tri[j];
                int num8 = tri[j + 1];
                int num9 = tri[j + 2];
                Vector3 vector4 = Vector3.Cross(p[num8] - p[num7], p[num9] - p[num7]);
                wn[num7] += vector4;
                wn[num8] += vector4;
                wn[num9] += vector4;
            }
        }
        for (int l = 0; l < num4; l++)
        {
            if (free[l] == 0f)
            {
                was[l] = p[l];
                p[l] = home[l];
                continue;
            }
            Vector3 vector5 = (p[l] - was[l]) * num3;
            was[l] = p[l];
            Vector3 vector6 = vector + vector2;
            if (vector3.sqrMagnitude > 0f)
            {
                Vector3 normalized = wn[l].normalized;
                Vector3 vector7 = p[l];
                float num10 = Mathf.PerlinNoise(vector7.x * 1.1f + vector7.z * 0.7f + num6 * 2.3f, vector7.y * 1.3f - num6 * 1.9f) * 2.4f - 0.4f;
                Vector3 vector8 = vector3 * num10 - vector5 / num2;
                vector6 += normalized * (Vector3.Dot(normalized, vector8) * 2.2f) + vector8 * 0.15f;
            }
            p[l] += vector5 + vector6 * (num2 * num2);
        }
        for (int m = 0; m < solverIterations; m++)
        {
            Solve(edges, k);
            if (num5 > 0f)
            {
                Solve(bends, num5);
            }
            if (useTethers) foreach (var (a, b, len) in ties) { Vector3 q = p[b] - p[a]; float far = len * 1.02f, sq = q.sqrMagnitude; if (sq > far * far) p[b] = p[a] + q * (far / MathF.Sqrt(sq)); }
            if (reach != null || keepOut != null) for (int n = 0; n < num4; n++) { if (free[n] == 0f) continue; if (reach != null && reach[n] < 1e5f) { Vector3 q = p[n] - home[n]; float sq = q.sqrMagnitude; if (sq > reach[n] * reach[n]) p[n] = home[n] + q * (reach[n] / MathF.Sqrt(sq)); } if (keepOut != null && keepOut[n] < 1e5f) { Vector3 o = Out(n); float into = Vector3.Dot(p[n] - home[n], o); if (into < -keepOut[n]) p[n] += o * (-keepOut[n] - into); } }
            else if (maxDistance > 0f)
            {
                for (int n = 0; n < num4; n++)
                {
                    Vector3 vector9 = p[n] - home[n];
                    float sqrMagnitude = vector9.sqrMagnitude;
                    if (free[n] > 0f && sqrMagnitude > maxDistance * maxDistance)
                    {
                        p[n] = home[n] + vector9 * (maxDistance / MathF.Sqrt(sqrMagnitude));
                    }
                }
            }
            if (m == solverIterations - 1 || m % 3 == 2)
            {
                Hit();
            }
        }
        if (selfCollisionDistance > 0f)
        {
            Apart();
        }
    }
    float fastest = 0f;
    for (int i = 0; i < num4; i++) fastest = Mathf.Max(fastest, (p[i] - was[i]).sqrMagnitude);
    rest = MathF.Sqrt(fastest) / num2 < sleepThreshold ? rest + dt : 0f;
    hasOut = false;
    Matrix4x4 worldToLocalMatrix = transform.worldToLocalMatrix;
    for (int num11 = 0; num11 < wv.Length; num11++)
    {
        wv[num11] = worldToLocalMatrix.MultiplyPoint3x4(p[weld[num11]]);
    }
    made.rawVertices = wv;
    made.RecalculateBounds();
    Normals();
    r.over = made;
}
    bool hasOut; Vector3 Out(int i) { if (!hasOut || hn == null || hn.Length != home.Length) { hn = new Vector3[home.Length]; for (int k = 0; k + 2 < tri.Length; k += 3) { int a = tri[k], b = tri[k + 1], c = tri[k + 2]; var q = Vector3.Cross(home[b] - home[a], home[c] - home[a]); hn[a] += q; hn[b] += q; hn[c] += q; } for (int k = 0; k < hn.Length; k++) hn[k] = hn[k].normalized; hasOut = true; } return hn[i]; }
    int seenHash; bool Same() { var h = new HashCode(); h.Add(externalAcceleration); h.Add(useGravity); h.Add(WindZone.At(transform.position)); foreach (var c in colliders) if (c != null) { h.Add(c.enabled); h.Add(c.transform.localToWorldMatrix); } if (r is SkinnedMeshRenderer s) foreach (var b in s.bones) if (b != null) h.Add(b.localToWorldMatrix); int v = h.ToHashCode(); bool same = v == seenHash; seenHash = v; if (!same) rest = 0; return same; }
    /// Shared by points at the same place, so seams do not show.
    void Normals() { Array.Clear(wn); for (int i = 0; i + 2 < tri.Length; i += 3) { int a = tri[i], b = tri[i + 1], c = tri[i + 2]; var q = Vector3.Cross(p[b] - p[a], p[c] - p[a]); wn[a] += q; wn[b] += q; wn[c] += q; } var o = made.rawNormals; if (o.Length != wv.Length) o = new Vector3[wv.Length]; var rs = src.rawNormals; var inv = Quaternion.Inverse(transform.rotation); for (int i = 0; i < o.Length; i++) o[i] = (inv * wn[weld[i]]).normalized; made.rawNormals = o; }
    void Solve((int a, int b, float len)[] l, float k) { foreach (var (a, b, len) in l) { float w = free[a] + free[b]; if (w == 0) continue; var d = p[b] - p[a]; float q = MathF.Sqrt(d.sqrMagnitude); if (q < 1e-7f) continue; d *= (q - len) / (q * w) * k; if (free[a] > 0) p[a] += d; if (free[b] > 0) p[b] -= d; } }
    void Hit() { foreach (var c in colliders) { if (c == null || !c.enabled) continue; Vector3 a, b; float rad; var s = c.transform.lossyScale; if (c is SphereCollider sp) { a = b = c.transform.TransformPoint(sp.center); rad = sp.radius * Mathf.Max(MathF.Abs(s.x), MathF.Abs(s.y), MathF.Abs(s.z)); } else if (c is CapsuleCollider cc) { var ax = cc.direction == 0 ? Vector3.right : cc.direction == 1 ? Vector3.up : Vector3.forward; float len = MathF.Abs(cc.direction == 0 ? s.x : cc.direction == 1 ? s.y : s.z), wide = cc.direction == 0 ? Mathf.Max(MathF.Abs(s.y), MathF.Abs(s.z)) : cc.direction == 1 ? Mathf.Max(MathF.Abs(s.x), MathF.Abs(s.z)) : Mathf.Max(MathF.Abs(s.x), MathF.Abs(s.y)); rad = cc.radius * wide; float half = Mathf.Max(0, cc.height * len * .5f - rad); var mid = c.transform.TransformPoint(cc.center); var d = c.transform.rotation * ax * half; a = mid - d; b = mid + d; } else continue; rad += thickness; var ab = b - a; float l2 = ab.sqrMagnitude; for (int i = 0; i < p.Length; i++) { if (free[i] == 0) continue; float t = l2 < 1e-9f ? 0 : Mathf.Clamp01(Vector3.Dot(p[i] - a, ab) / l2); var q = p[i] - (a + ab * t); float d2 = q.sqrMagnitude; if (d2 >= rad * rad || d2 < 1e-12f) continue; p[i] += q * (rad / MathF.Sqrt(d2) - 1); was[i] = Vector3.Lerp(was[i], p[i], friction * .6f); } } if (ground) for (int i = 0; i < p.Length; i++) if (free[i] > 0 && p[i].y < groundHeight + thickness) { p[i].y = groundHeight + thickness; was[i] = Vector3.Lerp(was[i], p[i], friction); } }

    private int[] cell;

    private int[] chain;

    [Show]
    [Min(0f)]
    [Tooltip("Space the cloth keeps from itself, 0 to let it pass through")]
    public float selfCollisionDistance { get; set; }

    [Show]
    [Range(0f, 1f)]
    public float selfCollisionStiffness { get; set; } = 0.5f;

    private void Apart()
    {
        int num = p.Length;
        int size = Math.Max(16, (int)BitOperations.RoundUpToPowerOf2((uint)(num * 2)));
        if (cell == null || cell.Length != size)
        {
            cell = new int[size];
        }
        if (chain == null || chain.Length != num)
        {
            chain = new int[num];
        }
        Array.Fill(cell, -1);
        float num2 = selfCollisionDistance;
        float num3 = 1f / num2;
        float num4 = num2 * num2;
        Vector3[] vertices = src.rawVertices;
        Vector3 lossyScale = transform.lossyScale;
        for (int i = 0; i < num; i++)
        {
            int num5 = (int)MathF.Floor(p[i].x * num3);
            int num6 = (int)MathF.Floor(p[i].y * num3);
            int num7 = (int)MathF.Floor(p[i].z * num3);
            for (int j = -1; j <= 1; j++)
            {
                for (int k = -1; k <= 1; k++)
                {
                    for (int l = -1; l <= 1; l++)
                    {
                        for (int num8 = cell[H(num5 + j, num6 + k, num7 + l)]; num8 >= 0; num8 = chain[num8])
                        {
                            float num9 = free[i] + free[num8];
                            if (num9 != 0f)
                            {
                                Vector3 vector = p[i] - p[num8];
                                float sqrMagnitude = vector.sqrMagnitude;
                                if (!(sqrMagnitude >= num4) && !(sqrMagnitude < 1E-12f) && !(Vector3.Scale(vertices[first[i]] - vertices[first[num8]], lossyScale).sqrMagnitude < num4 * 1.2f))
                                {
                                    sqrMagnitude = MathF.Sqrt(sqrMagnitude);
                                    vector *= (num2 - sqrMagnitude) / (sqrMagnitude * num9) * selfCollisionStiffness;
                                    if (free[i] > 0f)
                                    {
                                        p[i] += vector;
                                        was[i] = Vector3.Lerp(was[i], p[i], 0.1f);
                                    }
                                    if (free[num8] > 0f)
                                    {
                                        p[num8] -= vector;
                                        was[num8] = Vector3.Lerp(was[num8], p[num8], 0.1f);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            int num10 = H(num5, num6, num7);
            chain[i] = cell[num10];
            cell[num10] = i;
        }
        int H(int x, int y, int z)
        {
            return ((x * 73856093) ^ (y * 19349663) ^ (z * 83492791)) & (size - 1);
        }
    }
}
/// How far a point of a cloth may go, and how deep it may sink in.
[Serializable] public struct ClothSkinningCoefficient { public float maxDistance, collisionSphereDistance; }
[Serializable] public struct ClothSphereColliderPair { public SphereCollider first { get; set; } public SphereCollider second { get; set; } public ClothSphereColliderPair(SphereCollider a, SphereCollider b = null) { first = a; second = b; } }
