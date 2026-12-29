using System.Runtime.InteropServices; using System.Collections.Generic; using System.Linq; using System; using System.Collections; using System.IO; using System.Threading.Tasks; using Star3D.Tilemaps; using Unity.Collections; using Star3D.Rendering;
namespace Star3D;
public sealed partial class Mesh : Asset {
    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct Vert { public Vector3 p, n; public Vector4 t; public Vector2 uv; public Color c; }
    /// The colours of the points are numbers for shaders rather than paint.
    internal bool numbers; Vector3[] v = [], n = []; Vector2[] uvs = [], uv2s = []; Vector4[] tan = []; Color[] col = []; readonly List<int[]> subs = new() { Array.Empty<int>() }; int vao, vbo, ebo, uvbo2, epoch, stamp = 1, sent; int[] first = [0], count = [0]; public Bounds bounds { get; set; }
    public Vector3[] vertices { get => (Vector3[])rawVertices?.Clone(); set => rawVertices = (Vector3[])value?.Clone(); } public Vector3[] rawVertices { get => v; set { v = value ?? []; stamp++; if (bounds.extents == Vector3.zero) RecalculateBounds(); } } public Vector3[] normals { get => (Vector3[])rawNormals?.Clone(); set => rawNormals = (Vector3[])value?.Clone(); } public Vector3[] rawNormals { get => n; set { n = value ?? []; stamp++; } } public Vector2[] uv { get => (Vector2[])rawUv?.Clone(); set => rawUv = (Vector2[])value?.Clone(); } public Vector2[] rawUv { get => uvs; set { uvs = value ?? []; stamp++; } } public Vector2[] uv2 { get => (Vector2[])rawUv2?.Clone(); set => rawUv2 = (Vector2[])value?.Clone(); } public Vector2[] rawUv2 { get => uv2s; set { uv2s = value ?? []; stamp++; } } public Vector4[] tangents { get => (Vector4[])rawTangents?.Clone(); set => rawTangents = (Vector4[])value?.Clone(); } public Vector4[] rawTangents { get => tan; set { tan = value ?? []; stamp++; } } public Color[] colors { get => (Color[])rawColors?.Clone(); set => rawColors = (Color[])value?.Clone(); } public Color[] rawColors { get => col; set { col = value ?? []; stamp++; } } public int[] triangles { get => subs.SelectMany(s => s).ToArray(); set { subs.Clear(); subs.Add(value ?? []); stamp++; RecalculateBounds(); } } public int vertexCount => v.Length; public int subMeshCount { get => subs.Count; set { while (subs.Count < value) subs.Add([]); while (subs.Count > Math.Max(1, value)) subs.RemoveAt(subs.Count - 1); stamp++; } } public void SetTriangles(int[] triangles, int submesh) { if (submesh >= subs.Count) subMeshCount = submesh + 1; subs[submesh] = (int[])triangles.Clone(); stamp++; RecalculateBounds(); } public void SetTriangles(List<int> triangles, int submesh) => SetTriangles(triangles.ToArray(), submesh); public int[] GetTriangles(int submesh) => (int[])subs[submesh].Clone(); public int[] RawTriangles(int s) => subs[s]; public void SetVertices(List<Vector3> inVertices) => rawVertices = inVertices.ToArray(); public void SetNormals(List<Vector3> inNormals) => rawNormals = inNormals.ToArray(); public void SetUVs(int channel, List<Vector2> uvs) => SetUVs(channel, uvs.ToArray()); public void SetUVs(int channel, Vector2[] uvs) { if (channel < 0 || channel > 7) throw new ArgumentOutOfRangeException(nameof(channel), "Channels go from 0 to 7"); xs[channel] = channel > 1 ? Array.ConvertAll(uvs, u => new Vector4(u.x, u.y, 0, 0)) : null; if (channel == 0) rawUv = uvs; else if (channel == 1) rawUv2 = uvs; stamp++; } public void SetUVs(int channel, List<Vector3> uvs) => SetUVs(channel, uvs.ConvertAll(u => new Vector4(u.x, u.y, u.z, 0))); public void SetUVs(int channel, Vector3[] uvs) => SetUVs(channel, Array.ConvertAll(uvs, u => new Vector4(u.x, u.y, u.z, 0))); public void SetUVs(int channel, List<Vector4> uvs) => SetUVs(channel, uvs.ToArray()); public void SetUVs(int channel, Vector4[] uvs) { SetUVs(channel, Array.ConvertAll(uvs, u => new Vector2(u.x, u.y))); xs[channel] = uvs; } readonly Vector4[][] xs = new Vector4[8][]; readonly int[] xbo = new int[4]; Vector2[] Far(int ch) => xs[ch] is { } a ? Array.ConvertAll(a, u => new Vector2(u.x, u.y)) : []; public Vector2[] uv3 { get => Far(2); set => SetUVs(2, value ?? []); } public Vector2[] uv4 { get => Far(3); set => SetUVs(3, value ?? []); } public Vector2[] uv5 { get => Far(4); set => SetUVs(4, value ?? []); } public Vector2[] uv6 { get => Far(5); set => SetUVs(5, value ?? []); } public Vector2[] uv7 { get => Far(6); set => SetUVs(6, value ?? []); } public Vector2[] uv8 { get => Far(7); set => SetUVs(7, value ?? []); } public void GetUVs(int channel, List<Vector4> l) { l.Clear(); if (xs[channel] is { } a) l.AddRange(a); else l.AddRange((channel == 0 ? uvs : channel == 1 ? uv2s : []).Select(u => new Vector4(u.x, u.y, 0, 0))); } public void GetUVs(int channel, List<Vector3> uvs) { var a = new List<Vector4>(); GetUVs(channel, a); uvs.Clear(); uvs.AddRange(a.Select(u => (Vector3)u)); } public void Clear() { v = []; n = []; uvs = []; uv2s = []; Array.Clear(xs); tan = []; col = []; subs.Clear(); subs.Add([]); stamp++; bounds = default; }
    public void RecalculateBounds() { if (v.Length == 0) { bounds = default; return; } Vector3 a = v[0], b = v[0]; foreach (var p in v) { a = Vector3.Min(a, p); b = Vector3.Max(b, p); } var r = new Bounds(); r.SetMinMax(a, b); bounds = r; }
    public void RecalculateNormals() { var r = new Vector3[v.Length]; foreach (var t in subs) for (int i = 0; i + 2 < t.Length; i += 3) { var f = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]); r[t[i]] += f; r[t[i + 1]] += f; r[t[i + 2]] += f; } for (int i = 0; i < r.Length; i++) r[i] = r[i].normalized; rawNormals = r; }
    public void RecalculateTangents() { if (uvs.Length != v.Length || n.Length != v.Length) return; var a = new Vector3[v.Length]; var b = new Vector3[v.Length]; foreach (var t in subs) for (int i = 0; i + 2 < t.Length; i += 3) { int x = t[i], y = t[i + 1], z = t[i + 2]; Vector3 e1 = v[y] - v[x], e2 = v[z] - v[x]; Vector2 d1 = uvs[y] - uvs[x], d2 = uvs[z] - uvs[x]; float r = d1.x * d2.y - d2.x * d1.y; if (MathF.Abs(r) < 1E-12f) continue; r = 1 / r; var s = (e1 * d2.y - e2 * d1.y) * r; var q = (e2 * d1.x - e1 * d2.x) * r; a[x] += s; a[y] += s; a[z] += s; b[x] += q; b[y] += q; b[z] += q; } var o = new Vector4[v.Length]; for (int i = 0; i < o.Length; i++) { var t = (a[i] - n[i] * Vector3.Dot(n[i], a[i])).normalized; if (t == Vector3.zero) t = Vector3.Cross(n[i], MathF.Abs(n[i].y) < .9f ? Vector3.up : Vector3.right).normalized; o[i] = new(t.x, t.y, t.z, Vector3.Dot(Vector3.Cross(n[i], t), b[i]) < 0 ? -1 : 1); } rawTangents = o; }
    internal int Stamp => stamp;
    // skin and shapes
    BoneWeight[] bw = []; public Matrix4x4[] bindposes { get => (Matrix4x4[])rawBindposes.Clone(); set => rawBindposes = (Matrix4x4[])value?.Clone() ?? []; } public Matrix4x4[] rawBindposes { get; set; } = []; public BoneWeight[] boneWeights { get => (BoneWeight[])rawBoneWeights.Clone(); set => rawBoneWeights = (BoneWeight[])value?.Clone(); } public BoneWeight[] rawBoneWeights { get => bw; set { bw = value ?? []; boneBox = null; skinSent = 0; stamp++; } } public bool isSkinned => bw.Length == v.Length && bw.Length > 0 && rawBindposes.Length > 0; int svbo, skinSent; Bounds[] boneBox; sealed class Shape { public string name; public Vector3[] dv, dn; } readonly List<Shape> shapes = new(); public int blendShapeCount => shapes.Count; public string GetBlendShapeName(int shapeIndex) => shapes[shapeIndex].name; public int GetBlendShapeIndex(string blendShapeName) => shapes.FindIndex(s => s.name == blendShapeName); public void AddBlendShapeFrame(string shapeName, float frameWeight, Vector3[] deltaVertices, Vector3[] deltaNormals, Vector3[] deltaTangents) => shapes.Add(new() { name = shapeName, dv = deltaVertices, dn = deltaNormals }); public void ClearBlendShapes() => shapes.Clear();
    /// The room each bone's vertices need, in that bone's own space.
    internal Bounds[] BoneBounds { get { if (boneBox != null) return boneBox; var lo = new Vector3[rawBindposes.Length]; var hi = new Vector3[rawBindposes.Length]; for (int i = 0; i < lo.Length; i++) { lo[i] = Vector3.one * float.MaxValue; hi[i] = Vector3.one * float.MinValue; } void Add(int b, float w, Vector3 p) { if (w < .02f || b >= lo.Length) return; p = rawBindposes[b].MultiplyPoint3x4(p); lo[b] = Vector3.Min(lo[b], p); hi[b] = Vector3.Max(hi[b], p); } for (int i = 0; i < bw.Length; i++) { Add(bw[i].boneIndex0, bw[i].weight0, v[i]); Add(bw[i].boneIndex1, bw[i].weight1, v[i]); Add(bw[i].boneIndex2, bw[i].weight2, v[i]); Add(bw[i].boneIndex3, bw[i].weight3, v[i]); } boneBox = new Bounds[lo.Length]; for (int i = 0; i < lo.Length; i++) { if (lo[i].x > hi[i].x) { boneBox[i].extents = Vector3.one * -1; continue; } boneBox[i].SetMinMax(lo[i], hi[i]); } return boneBox; } }
    /// Writes this mesh with its shapes applied into another one made from it.
    internal void Morph(Mesh into, IReadOnlyList<float> w) { var p = into.v; var q = into.n; Array.Copy(v, p, v.Length); Array.Copy(n, q, Math.Min(n.Length, q.Length)); for (int s = 0; s < shapes.Count && s < w.Count; s++) { float k = w[s] * .01f; if (k == 0) continue; var dv = shapes[s].dv; var dn = shapes[s].dn; for (int i = 0; i < p.Length; i++) p[i] += dv[i] * k; if (dn != null && dn.Length == q.Length) for (int i = 0; i < q.Length; i++) q[i] += dn[i] * k; } into.stamp++; } internal Mesh ForMorph() { if (n.Length != v.Length) RecalculateNormals(); if (tan.Length != v.Length) RecalculateTangents(); var m = new Mesh { name = name, v = (Vector3[])v.Clone(), n = (Vector3[])n.Clone(), uvs = uvs, uv2s = uv2s, tan = tan, col = col, bw = bw, rawBindposes = rawBindposes, bounds = bounds }; m.subs.Clear(); m.subs.AddRange(subs); return m; }
    internal Proc how; GL.Owned own; internal bool Bind()
{
    if (how != null) return how.Bind();
    if (v.Length == 0)
    {
        return false;
    }
    bool flag = epoch != GL.epoch;
    if (flag || sent != stamp)
    {
        if (flag)
        {
            skinSent = 0;
            svbo = 0;
            epoch = GL.epoch;
            vao = GL.NewVao(ref own);
            vbo = GL.NewBuffer(ref own);
            ebo = GL.NewBuffer(ref own);
        }
        if (n.Length != v.Length)
        {
            RecalculateNormals();
        }
        if (tan.Length != v.Length)
        {
            RecalculateTangents();
        }
        sent = stamp;
        Vert[] array = new Vert[v.Length];
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = new Vert
            {
                p = v[i],
                n = n[i],
                t = ((i < tan.Length) ? tan[i] : new Vector4(1f, 0f, 0f, 1f)),
                uv = ((i < uvs.Length) ? uvs[i] : default(Vector2)),
                c = ((i < col.Length) ? col[i] : Color.white)
            };
        }
        GL.BindVao(vao);
        GL.BindBuffer(34962, vbo);
        GL.Data(34962, array, 35044);
        int stride = Marshal.SizeOf<Vert>();
        GL.Attrib(0, 3, 5126, norm: false, stride, 0);
        GL.Attrib(1, 3, 5126, norm: false, stride, 12);
        GL.Attrib(2, 4, 5126, norm: false, stride, 24);
        GL.Attrib(3, 2, 5126, norm: false, stride, 40);
        GL.Attrib(4, 4, 5126, norm: false, stride, 48);
        if (isSkinned && skinSent == 0)
        {
            skinSent = 1;
            if (svbo == 0)
            {
                svbo = GL.NewBuffer(ref own);
            }
            GL.BindBuffer(34962, svbo);
            GL.Data(34962, bw, 35044);
            GL.Attrib(5, 4, 5126, norm: false, 32, 0);
            GL.Attrib(6, 4, 5126, norm: false, 32, 16);
        }
        if (uv2s.Length == v.Length)
        {
            if ((uvbo2 == 0) | flag)
            {
                uvbo2 = GL.NewBuffer(ref own);
            }
            GL.BindBuffer(34962, uvbo2);
            GL.Data(34962, uv2s, 35044);
            GL.Attrib(7, 2, 5126, norm: false, 8, 0);
        }
        if (flag)
        {
            Array.Clear(xbo);
        }
        for (int k = 0; k < 4; k++)
        {
            Vector4[] row = xs[k];
            if (row == null && k == 1 && uv2s.Length == v.Length)
            {
                GL.Attrib(13, 2, 5126, norm: false, 8, 0);
                continue;
            }
            if (row == null || row.Length != v.Length)
            {
                GL.AttribOff(12 + k);
                continue;
            }
            if (xbo[k] == 0)
            {
                xbo[k] = GL.NewBuffer(ref own);
            }
            GL.BindBuffer(34962, xbo[k]);
            GL.Data(34962, row, 35044);
            GL.Attrib(12 + k, 4, 5126, norm: false, 16, 0);
        }
        List<int> list = new List<int>();
        first = new int[subs.Count];
        count = new int[subs.Count];
        for (int j = 0; j < subs.Count; j++)
        {
            first[j] = list.Count * 4;
            count[j] = subs[j].Length;
            int[] array2 = Thin(j);
            if (array2.Length != 0)
            {
                count[j] = array2.Length;
            }
            list.AddRange((array2.Length != 0) ? array2 : subs[j]);
        }
        GL.BindBuffer(34963, ebo);
        GL.Data(34963, CollectionsMarshal.AsSpan(list), 35044);
    }
    else
    {
        GL.BindVao(vao);
    }
    return true;
}
    int wbo, wEpoch, wSent; int[] wFirst = [], wCount = []; /// Draws the edges of the triangles.
    internal void DrawWires(int sub) { if (wEpoch != GL.epoch || wSent != stamp) { if (wEpoch != GL.epoch) wbo = GL.NewBuffer(ref own); wEpoch = GL.epoch; wSent = stamp; wFirst = new int[subs.Count]; wCount = new int[subs.Count]; var l = new List<int>(); for (int s = 0; s < subs.Count; s++) { wFirst[s] = l.Count * 4; var had = new HashSet<long>(); var t = subs[s]; for (int i = 0; i + 2 < t.Length; i += 3) for (int e = 0; e < 3; e++) { int a = t[i + e], b = t[i + (e + 1) % 3]; if (had.Add((long)Math.Min(a, b) << 32 | (uint)Math.Max(a, b))) { l.Add(a); l.Add(b); } } wCount[s] = l.Count - wFirst[s] / 4; } GL.BindBuffer(GL.ELEMENT, wbo); GL.Data<int>(GL.ELEMENT, CollectionsMarshal.AsSpan(l), GL.STATIC); } else GL.BindBuffer(GL.ELEMENT, wbo); if (sub < wCount.Length && wCount[sub] > 0) GL.DrawElements(GL.LINES, wCount[sub], wFirst[sub]); GL.BindBuffer(GL.ELEMENT, ebo); }
    internal void Draw(int sub, int instances)
{
    if (how != null) { how.Draw(); return; }
    if (sub < count.Length && count[sub] > 0)
    {
        GL.DrawInstanced(count[sub], first[sub], instances, Mode(sub));
    }
} public int TriangleCount(int s) => how != null ? how.Triangles : s < subs.Count ? subs[s].Length / 3 : 0;
    /// Nearest hit of a ray given in the mesh's own space.
    public bool Raycast(Ray r, out float best) { best = float.PositiveInfinity; if (!bounds.IntersectRay(r, out _)) return false; foreach (var t in subs) for (int i = 0; i + 2 < t.Length; i += 3) { Vector3 a = v[t[i]], e1 = v[t[i + 1]] - a, e2 = v[t[i + 2]] - a, p = Vector3.Cross(r.direction, e2); float det = Vector3.Dot(e1, p); if (MathF.Abs(det) < 1E-12f) continue; var s = r.origin - a; float u = Vector3.Dot(s, p) / det; if (u < 0 || u > 1) continue; var q = Vector3.Cross(s, e1); float w = Vector3.Dot(r.direction, q) / det; if (w < 0 || u + w > 1) continue; float d = Vector3.Dot(e2, q) / det; if (d > 0 && d < best) best = d; } return best < float.PositiveInfinity; }
    static readonly Mesh[] prim = new Mesh[6]; public static Mesh Builtin(PrimitiveType t) => prim[(int)t] ??= Make(t);
    static Mesh Make(PrimitiveType t) { var vs = new List<Vector3>(); var ns = new List<Vector3>(); var us = new List<Vector2>(); var ix = new List<int>(); void Quad(Vector3 c, Vector3 x, Vector3 y, Vector3 nn, int k = 1) { int b = vs.Count; for (int j = 0; j <= k; j++) for (int i = 0; i <= k; i++) { float u = (float)i / k, w = (float)j / k; vs.Add(c + x * (u - .5f) + y * (w - .5f)); ns.Add(nn); us.Add(new(u, w)); } for (int j = 0; j < k; j++) for (int i = 0; i < k; i++) { int a = b + j * (k + 1) + i; ix.AddRange([a, a + k + 1, a + k + 2, a, a + k + 2, a + 1]); } }
        void Lathe(List<(float r, float y, Vector2 n, float v)> p, int seg) { int b = vs.Count; foreach (var q in p) for (int i = 0; i <= seg; i++) { float a = i * 2 * MathF.PI / seg, s = MathF.Sin(a), c = MathF.Cos(a); vs.Add(new(c * q.r, q.y, s * q.r)); ns.Add(new(c * q.n.x, q.n.y, s * q.n.x)); us.Add(new((float)i / seg, q.v)); } for (int j = 0; j + 1 < p.Count; j++) for (int i = 0; i < seg; i++) { int a = b + j * (seg + 1) + i, d = a + seg + 1; if (p[j + 1].r > 0) ix.AddRange([a, d, d + 1]); if (p[j].r > 0) ix.AddRange([a, d + 1, a + 1]); } }
        switch (t) { case PrimitiveType.Cube: foreach (var d in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }) { var up = MathF.Abs(d.y) > .5f ? Vector3.forward : Vector3.up; var x = Vector3.Cross(up, -d); Quad(d * .5f, x, up, d); } break; case PrimitiveType.Quad: Quad(default, Vector3.right, Vector3.up, Vector3.back); break; case PrimitiveType.Plane: Quad(default, Vector3.right * 10, Vector3.forward * 10, Vector3.up, 10); break;
            case PrimitiveType.Sphere: case PrimitiveType.Capsule: { bool cap = t == PrimitiveType.Capsule; var p = new List<(float, float, Vector2, float)>(); int k = 12; for (int i = 0; i <= k * 2 + (cap ? 1 : 0); i++) { int q = cap && i > k ? i - 1 : i; float a = -MathF.PI / 2 + q * MathF.PI / (2 * k), y = MathF.Sin(a) * .5f, r = q == 0 || q == 2 * k ? 0 : MathF.Cos(a) * .5f; if (cap) y += i > k ? .5f : -.5f; p.Add((r, y, new(MathF.Cos(a), MathF.Sin(a)), cap ? (y + 1) / 2 : y + .5f)); } Lathe(p, 32); break; }
            case PrimitiveType.Cylinder: Lathe([(.5f, -1, new(1, 0), 0), (.5f, 1, new(1, 0), 1)], 32); Lathe([(0, -1, new(0, -1), 0), (.5f, -1, new(0, -1), 1)], 32); Lathe([(.5f, 1, new(0, 1), 1), (0, 1, new(0, 1), 0)], 32); break; }
        var m = new Mesh { name = t.ToString(), guid = "builtin/" + t }; m.v = vs.ToArray(); m.n = ns.ToArray(); m.uvs = us.ToArray(); m.triangles = ix.ToArray(); m.RecalculateTangents(); return m; }

    public Mesh[] lods = Array.Empty<Mesh>();

    private MeshTopology[] tops = Array.Empty<MeshTopology>();

    private int[][] thin = Array.Empty<int[]>();

    public bool isReadable => true;

    public IndexFormat indexFormat { get; set; } = IndexFormat.UInt32;

    public Color32[] colors32
    {
        get
        {
            return ((IEnumerable<Color>)col).Select((Func<Color, Color32>)((Color c) => c)).ToArray();
        }
        set
        {
            rawColors = value?.Select((Func<Color32, Color>)((Color32 c) => c)).ToArray();
        }
    }

    public int vertexBufferCount => 1 + (isSkinned ? 1 : 0) + ((uv2s.Length != 0) ? 1 : 0);

    internal Mesh Lod(float part)
    {
        if (lods.Length == 0)
        {
            return this;
        }
        float num = 0.35f;
        int i;
        for (i = 0; i < lods.Length; i++)
        {
            if (!(part < num))
            {
                break;
            }
            num *= 0.5f;
        }
        if (i != 0)
        {
            return lods[i - 1];
        }
        return this;
    }

    public void CombineMeshes(CombineInstance[] combine, bool mergeSubMeshes = true, bool useMatrices = true, bool hasLightmapData = false)
    {
        CombineInstance[] array = combine.Where((CombineInstance c) => c.mesh != null && c.mesh.v.Length != 0).ToArray();
        int num = array.Sum((CombineInstance c) => c.mesh.v.Length);
        bool flag = array.Any((CombineInstance c) => c.mesh.n.Length != 0);
        bool flag2 = array.Any((CombineInstance c) => c.mesh.uvs.Length != 0);
        bool flag3 = array.Any((CombineInstance c) => c.mesh.uv2s.Length != 0);
        bool flag4 = array.Any((CombineInstance c) => c.mesh.tan.Length != 0);
        bool flag5 = array.Any((CombineInstance c) => c.mesh.col.Length != 0);
        Vector3[] array2 = new Vector3[num];
        Vector3[] array3 = (flag ? new Vector3[num] : Array.Empty<Vector3>());
        Vector2[] array4 = (flag2 ? new Vector2[num] : Array.Empty<Vector2>());
        Vector2[] array5 = (flag3 ? new Vector2[num] : Array.Empty<Vector2>());
        Vector4[] array6 = (flag4 ? new Vector4[num] : Array.Empty<Vector4>());
        Color[] array7 = (flag5 ? new Color[num] : Array.Empty<Color>());
        if (flag5)
        {
            Array.Fill(array7, Color.white);
        }
        List<List<int>> list = new List<List<int>>();
        int num2 = 0;
        CombineInstance[] array8 = array;
        for (int num3 = 0; num3 < array8.Length; num3++)
        {
            CombineInstance combineInstance = array8[num3];
            Mesh mesh = combineInstance.mesh;
            Matrix4x4 matrix4x = (useMatrices ? combineInstance.transform : Matrix4x4.identity);
            Matrix4x4 transpose = matrix4x.inverse.transpose;
            bool flag6 = useMatrices && matrix4x.determinant < 0f;
            for (int num4 = 0; num4 < mesh.v.Length; num4++)
            {
                array2[num2 + num4] = matrix4x.MultiplyPoint3x4(mesh.v[num4]);
                if (num4 < mesh.n.Length)
                {
                    array3[num2 + num4] = transpose.MultiplyVector(mesh.n[num4]).normalized;
                }
                if (num4 < mesh.uvs.Length)
                {
                    array4[num2 + num4] = mesh.uvs[num4];
                }
                if (num4 < mesh.uv2s.Length)
                {
                    array5[num2 + num4] = mesh.uv2s[num4];
                }
                if (num4 < mesh.col.Length)
                {
                    array7[num2 + num4] = mesh.col[num4];
                }
                if (num4 < mesh.tan.Length)
                {
                    Vector3 normalized = matrix4x.MultiplyVector(mesh.tan[num4]).normalized;
                    array6[num2 + num4] = new Vector4(normalized.x, normalized.y, normalized.z, flag6 ? (0f - mesh.tan[num4].w) : mesh.tan[num4].w);
                }
            }
            if (!mergeSubMeshes || list.Count == 0)
            {
                list.Add(new List<int>());
            }
            List<int> list2 = list[list.Count - 1];
            int[] array9 = mesh.subs[Math.Min(combineInstance.subMeshIndex, mesh.subs.Count - 1)];
            for (int num5 = 0; num5 + 2 < array9.Length; num5 += 3)
            {
                list2.Add(num2 + array9[num5]);
                list2.Add(num2 + array9[num5 + ((!flag6) ? 1 : 2)]);
                list2.Add(num2 + array9[num5 + (flag6 ? 1 : 2)]);
            }
            num2 += mesh.v.Length;
        }
        Clear();
        rawVertices = array2;
        rawNormals = array3;
        rawUv = array4;
        rawUv2 = array5;
        rawTangents = array6;
        rawColors = array7;
        if (list.Count > 0)
        {
            subs.Clear();
            foreach (List<int> item in list)
            {
                subs.Add(item.ToArray());
            }
        }
        stamp++;
        RecalculateBounds();
    }

    public void MarkDynamic()
    {
    }

    public void UploadMeshData(bool markNoLongerReadable)
    {
    }

    public void Optimize()
    {
    }

    public void SetColors(List<Color> inColors)
    {
        rawColors = inColors.ToArray();
    }

    public void SetTangents(List<Vector4> inTangents)
    {
        rawTangents = inTangents.ToArray();
    }

    public void SetVertices(Vector3[] inVertices)
    {
        rawVertices = inVertices;
    }

    public void SetNormals(Vector3[] inNormals)
    {
        rawNormals = inNormals;
    }

    public void GetVertices(List<Vector3> vertices)
    {
        vertices.Clear();
        vertices.AddRange(v);
    }

    public void GetNormals(List<Vector3> normals)
    {
        normals.Clear();
        normals.AddRange(n);
    }

    public void GetUVs(int channel, List<Vector2> l)
    {
        l.Clear();
        l.AddRange(channel == 0 ? uvs : channel == 1 ? uv2s : Far(channel));
    }

    public void SetColors(List<Color32> inColors)
    {
        colors32 = inColors.ToArray();
    }

    public void SetColors(Color[] inColors)
    {
        rawColors = inColors;
    }

    public void SetColors(Color32[] inColors)
    {
        colors32 = inColors;
    }

    public void GetColors(List<Color> colors)
    {
        colors.Clear();
        colors.AddRange(col);
    }

    public void GetColors(List<Color32> colors)
    {
        colors.Clear();
        colors.AddRange(colors32);
    }

    public void GetTangents(List<Vector4> tangents)
    {
        tangents.Clear();
        tangents.AddRange(tan);
    }

    public MeshTopology GetTopology(int submesh)
    {
        if (submesh >= tops.Length)
        {
            return MeshTopology.Triangles;
        }
        return tops[submesh];
    }

    private int[] Thin(int s)
    {
        if (s >= thin.Length)
        {
            return Array.Empty<int>();
        }
        return thin[s] ?? Array.Empty<int>();
    }

    public int[] GetIndices(int submesh)
    {
        MeshTopology topology = GetTopology(submesh);
        if (topology != MeshTopology.Lines && topology != MeshTopology.LineStrip && topology != MeshTopology.Points)
        {
            return RawTriangles(submesh);
        }
        return (int[])Thin(submesh).Clone();
    }

    public void GetIndices(List<int> indices, int submesh)
    {
        indices.Clear();
        indices.AddRange(GetIndices(submesh));
    }

    public uint GetIndexCount(int submesh)
    {
        if (GetTopology(submesh) < MeshTopology.Lines)
        {
            return (uint)subs[submesh].Length;
        }
        return (uint)Thin(submesh).Length;
    }

    public uint GetIndexStart(int submesh)
    {
        uint num = 0u;
        for (int i = 0; i < submesh; i++)
        {
            num += GetIndexCount(i);
        }
        return num;
    }

    public void SetIndices(int[] indices, MeshTopology topology, int submesh, bool calculateBounds = true, int baseVertex = 0)
    {
        if (baseVertex != 0)
        {
            indices = indices.Select((int i) => i + baseVertex).ToArray();
        }
        if (submesh >= subs.Count)
        {
            subMeshCount = submesh + 1;
        }
        if (tops.Length < subs.Count)
        {
            Array.Resize(ref tops, subs.Count);
            Array.Resize(ref thin, subs.Count);
        }
        if (topology == MeshTopology.Quads)
        {
            int[] array = new int[indices.Length / 4 * 6];
            int num = 0;
            int num2 = 0;
            for (; num + 3 < indices.Length; num += 4)
            {
                array[num2++] = indices[num];
                array[num2++] = indices[num + 1];
                array[num2++] = indices[num + 2];
                array[num2++] = indices[num];
                array[num2++] = indices[num + 2];
                array[num2++] = indices[num + 3];
            }
            indices = array;
            topology = MeshTopology.Triangles;
        }
        tops[submesh] = topology;
        if (topology == MeshTopology.Triangles)
        {
            thin[submesh] = null;
            subs[submesh] = indices;
        }
        else
        {
            thin[submesh] = indices;
            subs[submesh] = Array.Empty<int>();
        }
        stamp++;
        if (calculateBounds)
        {
            RecalculateBounds();
        }
    }

    public void SetIndices(List<int> indices, MeshTopology topology, int submesh, bool calculateBounds = true, int baseVertex = 0)
    {
        SetIndices(indices.ToArray(), topology, submesh, calculateBounds, baseVertex);
    }

    public SubMeshDescriptor GetSubMesh(int index)
    {
        int[] indices = GetIndices(index);
        int num = ((indices.Length != 0) ? indices.Min() : 0);
        int num2 = ((indices.Length != 0) ? indices.Max() : (-1));
        Bounds bounds = default;
        if (num2 >= num)
        {
            bounds = new Bounds(v[indices[0]], Vector3.zero);
            int[] array = indices;
            foreach (int num3 in array)
            {
                bounds.Encapsulate(v[num3]);
            }
        }
        return new SubMeshDescriptor
        {
            indexStart = (int)GetIndexStart(index),
            indexCount = indices.Length,
            firstVertex = num,
            vertexCount = num2 - num + 1,
            topology = GetTopology(index),
            bounds = bounds
        };
    }

    public void SetSubMesh(int s, SubMeshDescriptor d)
    {
        List<int> list = new List<int>();
        for (int i = 0; i < subs.Count; i++)
        {
            list.AddRange(GetIndices(i));
        }
        SetIndices((from num in list.Skip(d.indexStart).Take(d.indexCount)
            select num + d.baseVertex).ToArray(), d.topology, s);
    }

    public int GetBlendShapeFrameCount(int shapeIndex)
    {
        return 1;
    }

    public float GetBlendShapeFrameWeight(int shapeIndex, int frameIndex)
    {
        return 100f;
    }

    public void GetBlendShapeFrameVertices(int shapeIndex, int frameIndex, Vector3[] deltaVertices, Vector3[] deltaNormals, Vector3[] deltaTangents)
    {
        Shape shape2 = shapes[shapeIndex];
        shape2.dv.CopyTo(deltaVertices, 0);
        if (deltaNormals != null && shape2.dn != null)
        {
            shape2.dn.CopyTo(deltaNormals, 0);
        }
        if (deltaTangents != null)
        {
            Array.Clear(deltaTangents);
        }
    }

    public void SetVertices(List<Vector3> inVertices, int start, int length)
    {
        rawVertices = inVertices.GetRange(start, length).ToArray();
    }

    internal int Mode(int s)
    {
        return GetTopology(s) switch
        {
            MeshTopology.Lines => 1, 
            MeshTopology.LineStrip => 3, 
            MeshTopology.Points => 0, 
            _ => 4, 
        };
    }
}
public enum FilterMode { Point, Bilinear, Trilinear } public enum TextureWrapMode { Repeat, Clamp, Mirror, MirrorOnce = 3 }
public partial class Texture : Asset { public virtual int width { get; protected set; } public virtual int height { get; protected set; } public FilterMode filterMode = FilterMode.Trilinear; public TextureWrapMode wrapMode; internal virtual int Handle() => 0; 
    private TextureWrapMode? wu;

    private TextureWrapMode? wv;

    public int anisoLevel { get; set; } = 1;

    public TextureWrapMode wrapModeU
    {
        get
        {
            return wu ?? wrapMode;
        }
        set
        {
            wu = value;
        }
    }

    public TextureWrapMode wrapModeV
    {
        get
        {
            return wv ?? wrapMode;
        }
        set
        {
            wv = value;
        }
    }

    public TextureWrapMode wrapModeW
    {
        get
        {
            return wrapMode;
        }
        set
        {
            wrapMode = value;
        }
    }

    public Vector2 texelSize => new Vector2(1f / (float)Math.Max(1, width), 1f / (float)Math.Max(1, height));

    public uint updateCount { get; internal set; }

    public virtual TextureDimension dimension
    {
        get
        {
            if (!(this is Cubemap))
            {
                if (!(this is Texture3D))
                {
                    if (!(this is Texture2DArray))
                    {
                        return TextureDimension.Tex2D;
                    }
                    return TextureDimension.Tex2DArray;
                }
                return TextureDimension.Tex3D;
            }
            return TextureDimension.Cube;
        }
    }

    public virtual bool isReadable => true;

    public static int masterTextureLimit
    {
        get
        {
            return QualitySettings.globalTextureMipmapLimit;
        }
        set
        {
            QualitySettings.globalTextureMipmapLimit = value;
        }
    }

    public void IncrementUpdateCount()
    {
        updateCount++;
    }

    internal static void Wrap(Texture t)
    {
        GL.TexParam(10242, W(t.wrapModeU));
        GL.TexParam(10243, W(t.wrapModeV));
        static int W(TextureWrapMode m)
        {
            return m switch
            {
                TextureWrapMode.Clamp => 33071, 
                TextureWrapMode.Mirror => 33648, TextureWrapMode.MirrorOnce => GL.MirrorOnce ? 0x8743 : 33071, 
                _ => 10497, 
            };
        }
    }
}
public sealed partial class Texture2D : Texture { byte[] held; Func<byte[]> again; int againOf; Half[] half;
    /// The dots in the phone's memory. Once the graphics chip has them they are let go, when the file can give them again.
    byte[] px { get { if (held == null) { if (again != null) { try { held = again(); } catch (Exception e) { Debug.LogError($"{name}: the picture could not be read again: {e.Message}"); } } if (held == null || held.Length < width * height * 4) held = new byte[width * height * 4]; } return held; } set => held = value; }
    internal void FromFile(Func<byte[]> f) { again = half == null ? f : null; againOf = stamp; } internal byte[] Dots => px; internal Half[] Halves => half;
    /// Takes a PNG without unpacking it: only its size is read now, and the rest when somebody needs the dots. Models bring many pictures that nothing shows.
    internal bool LoadLater(byte[] d) { if (d.Length < 33 || d[0] != 0x89 || d[1] != 'P' || d[2] != 'N' || d[3] != 'G' || d[12] != 'I' || d[13] != 'H' || d[24] > 8) return false; int w = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(d.AsSpan(16)), h = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(d.AsSpan(20)); if (w < 1 || h < 1 || w > 16384 || h > 16384) return false; (width, height) = (w, h); half = null; held = null; stamp++; bool l = lin; FromFile(() => { var n = new Texture2D(1, 1, l); return n.LoadImage(d) && n.width == w && n.height == h ? n.Dots : null; }); return true; }
    /// The size of a PNG or JPEG, read from its first bytes. Nothing for kinds that have to be unpacked to be known, such as pictures with finer colours or ones that lie on their side.
    internal static (int, int)? SizeOf(byte[] d) { if (d.Length < 33) return null; if (d[0] == 0x89 && d[1] == 'P' && d[2] == 'N' && d[3] == 'G') { if (d[12] != 'I' || d[13] != 'H' || d[24] > 8) return null; int w = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(d.AsSpan(16)), h = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(d.AsSpan(20)); return w < 1 || h < 1 || w > 16384 || h > 16384 ? null : (w, h); }
        if (d[0] != 0xFF || d[1] != 0xD8) return null; for (int i = 2; i + 9 < d.Length;) { if (d[i] != 0xFF) return null; int m = d[i + 1]; if (m == 0xFF) { i++; continue; } if (m is 0x01 or >= 0xD0 and <= 0xD9) { i += 2; continue; } int n = d[i + 2] << 8 | d[i + 3]; if (m == 0xE1 && n > 8 && d.AsSpan(i + 4, 4).SequenceEqual("Exif"u8)) return null; if (m is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC)) { int h = d[i + 5] << 8 | d[i + 6], w = d[i + 7] << 8 | d[i + 8]; return w < 1 || h < 1 || d[i + 9] == 4 ? null : (w, h); } i += 2 + n; } return null; }
    internal void Expect(int w, int h) { (width, height) = (w, h); half = null; held = null; stamp++; }
    internal bool Holds => held != null; /// Sprites cut from this picture.
    public SpriteSheet sheet; List<Sprite> cut; public IReadOnlyList<Sprite> sprites
{
    get
    {
        if (cut != null)
        {
            return cut;
        }
        cut = new List<Sprite>();
        if (sheet == null)
        {
            return cut;
        }
        List<SpriteRect> list;
        if (sheet.mode != SheetMode.Single)
        {
            list = sheet.sprites;
        }
        else
        {
            int num = 1;
            list = new List<SpriteRect>(num);
            CollectionsMarshal.SetCount(list, num);
            ref SpriteRect reference = ref CollectionsMarshal.AsSpan(list)[0];
            SpriteRect spriteRect = sheet.sprites.FirstOrDefault();
            reference = ((spriteRect != null) ? Whole(spriteRect) : new SpriteRect
            {
                id = "0",
                name = name,
                rect = new Rect(0f, 0f, SheetW, SheetH)
            });
        }
        List<SpriteRect> list2 = list;
        foreach (SpriteRect item in list2)
        {
            SpriteRect spriteRect2 = ((shrunk == 1f || (item == list2[0] && item.rect.width == (float)SheetW)) ? item : item.Scaled(shrunk));
            Sprite sprite = FromAtlas(spriteRect2, sheet.pixelsPerUnit * shrunk, (sheet.mode == SheetMode.Single) ? "0" : spriteRect2.id) ?? Sprite.Make(this, spriteRect2, sheet.pixelsPerUnit * shrunk);
            sprite.guid = guid + "#Sprite/" + ((sheet.mode == SheetMode.Single) ? "0" : spriteRect2.id);
            sprite.assetPath = assetPath;
            cut.Add(sprite);
        }
        return cut;
    }
} SpriteRect Whole(SpriteRect r) { r = r.Clone(); r.name = name; r.rect = new(0, 0, SheetW, SheetH); return r; } public void Recut() { cut = null; tiles = null; } Dictionary<string, Star3D.Tilemaps.Tile> tiles; /// The tile that shows one of this picture's sprites. It needs no file of its own.
    public Star3D.Tilemaps.Tile TileOf(Sprite s) { tiles ??= new(); var k = s.guid[(s.guid.LastIndexOf('/') + 1)..]; if (!tiles.TryGetValue(k, out var t)) tiles[k] = t = new() { name = s.name, sprite = s, guid = guid + "#Tile/" + k, assetPath = assetPath }; return t; } internal Asset Part(string k) { if (k.StartsWith("Tile/")) return sprites.FirstOrDefault(s => s.guid.EndsWith("#Sprite/" + k[5..])) is { } sp ? TileOf(sp) : null; return sprites.FirstOrDefault(s => s.guid.EndsWith("#" + k)); }
    int id, epoch, stamp = 1, sent; internal int Version => HashCode.Combine(GetInstanceID(), stamp); public bool isHdr => half != null; internal bool Plain => half == null && !lin; public bool mipmaps = true; readonly bool lin; internal bool Linear => lin; public static Func<byte[], (int w, int h, byte[] rgba)?> decoder; public Texture2D(int w, int h, bool linear = false) { width = w; height = h; lin = linear; px = new byte[w * h * 4]; } public Texture2D(int w, int h, byte[] rgba, bool linear = false) { width = w; height = h; lin = linear; px = rgba; } static Texture2D Flat(string n, byte v) => new Texture2D(1, 1, [v, v, v, 255], true) { name = n, mipmaps = false }; static Texture2D bk, gy; public static Texture2D blackTexture => bk ??= Flat("Black", 0); public static Texture2D grayTexture => gy ??= Flat("Gray", 128); public static Texture2D whiteTexture { get; } = new(1, 1, [255, 255, 255, 255]); internal static Texture2D flatNormal { get; } = new(1, 1, [128, 128, 255, 255], true);
    /// A copy of the pixels at another size.
    internal byte[] Scaled(int w, int h) { var o = new byte[w * h * 4]; if (px.Length < width * height * 4) { Array.Fill(o, (byte)255); return o; } if (w == width && h == height) { Buffer.BlockCopy(px, 0, o, 0, o.Length); return o; } Parallel.For(0, h, y => { float y0 = (float)y * height / h, y1 = Math.Max(y0 + 1, (float)(y + 1) * height / h); for (int x = 0; x < w; x++) { float x0 = (float)x * width / w, x1 = Math.Max(x0 + 1, (float)(x + 1) * width / w); int r = 0, g = 0, b = 0, a = 0, n = 0; for (int j = (int)y0; j < Math.Min(height, (int)MathF.Ceiling(y1)); j++) for (int i = (int)x0; i < Math.Min(width, (int)MathF.Ceiling(x1)); i++) { int k = (j * width + i) * 4; r += px[k]; g += px[k + 1]; b += px[k + 2]; a += px[k + 3]; n++; } int q = (y * w + x) * 4; n = Math.Max(1, n); o[q] = (byte)(r / n); o[q + 1] = (byte)(g / n); o[q + 2] = (byte)(b / n); o[q + 3] = (byte)(a / n); } }); return o; }
    public bool LoadImage(byte[] d)
{
    if (HdrFile.Is(d))
    {
        (int, int, Half[]) tuple = HdrFile.Read(d);
        width = tuple.Item1;
        height = tuple.Item2;
        half = tuple.Item3;
        px = Array.Empty<byte>();
        stamp++;
        return true;
    }
    (int, int, byte[], Half[])? tuple2 = PictureFiles.Read(d);
    if (tuple2.HasValue)
    {
        (int, int, byte[], Half[]) valueOrDefault = tuple2.GetValueOrDefault();
        (width, height, _, _) = valueOrDefault;
        if (valueOrDefault.Item4 != null)
        {
            half = valueOrDefault.Item4;
            px = Array.Empty<byte>();
        }
        else
        {
            px = valueOrDefault.Item3;
            half = null;
        }
        stamp++;
        return true;
    }
    (int, int, byte[])? tuple4 = decoder?.Invoke(d);
    if (!tuple4.HasValue)
    {
        return false;
    }
    (width, height, px) = tuple4.GetValueOrDefault();
    stamp++;
    return true;
} public void SetPixel(int x, int y, Color color) { int i = (y * width + x) * 4; if (x < 0 || y < 0 || x >= width || y >= height) return; px[i] = B(color.r); px[i + 1] = B(color.g); px[i + 2] = B(color.b); px[i + 3] = B(color.a); if (half != null) { half[i] = (Half)color.r; half[i + 1] = (Half)color.g; half[i + 2] = (Half)color.b; half[i + 3] = (Half)color.a; } } static byte B(float f) => (byte)(Mathf.Clamp01(f) * 255 + .5f); public void SetPixels(Color[] colors) { for (int i = 0; i < colors.Length && i < width * height; i++) SetPixel(i % width, i / width, colors[i]); } public Color[] GetPixels() { var c = new Color[width * height]; for (int i = 0; i < c.Length; i++) c[i] = GetPixel(i % width, i / width); return c; } public Color GetPixel(int x, int y) { int i = (Mathf.Clamp(y, 0, height - 1) * width + Mathf.Clamp(x, 0, width - 1)) * 4; if (half != null) return new((float)half[i], (float)half[i + 1], (float)half[i + 2], ownHalf ? (float)half[i + 3] : 1); return new(px[i] / 255f, px[i + 1] / 255f, px[i + 2] / 255f, px[i + 3] / 255f); } public void Apply() { TakeBack(); stamp++; } public byte[] Raw => px;
    GL.Owned own; internal override int Handle()
{
    if (epoch == GL.epoch && sent == stamp && limited == QualitySettings.globalTextureMipmapLimit)
    {
        return id;
    }
    if (epoch != GL.epoch)
    {
        id = GL.NewTexture(ref own);
    }
    if (epoch != GL.epoch) stand = false; epoch = GL.epoch;
    sent = stamp;
    GL.BindTexture(20, id); if (Standing()) return id; stand = false; long since = System.Diagnostics.Stopwatch.GetTimestamp();
    if (half != null)
    {
        GL.TexHalf(width, height, half);
        if (mipmaps)
        {
            GL.Mipmap();
        }
    }
    else if (!Packed())
    {
        if (chain != null && mipmaps)
        {
            Chain();
        }
        else
        {
            GL.TexImage(0, lin ? 32856 : 35907, width, height, 6408, 5121, px);
            if (mipmaps)
            {
                GL.Mipmap();
            }
        }
    }
    int v;
    if (mipmaps)
    {
        v = filterMode switch
        {
            FilterMode.Point => 9984, 
            FilterMode.Bilinear => 9985, 
            _ => 9987, 
        };
    }
    else
    {
        v = ((filterMode == FilterMode.Point) ? 9728 : 9729);
    }
    if (again != null && againOf == stamp && chain == null && half == null) held = null;
    GL.TexParam(10241, v);
    GL.TexParam(10240, (filterMode == FilterMode.Point) ? 9728 : 9729);
    Texture.Wrap(this);
    if (GL.anisotropic && !lin && filterMode != FilterMode.Point)
    {
        GL.TexParam(34046, (int)QualitySettings.Aniso(anisoLevel));
    }
    if (mipmaps && QualitySettings.globalTextureMipmapLimit > 0)
    {
        GL.TexParam(33084, Math.Min(QualitySettings.globalTextureMipmapLimit, Math.Max(0, (int)MathF.Log2(Math.Max(width, height)) - 4)));
    }
    limited = QualitySettings.globalTextureMipmapLimit; if (PictureWork.on) PictureWork.Spent((System.Diagnostics.Stopwatch.GetTimestamp() - since) * 1000 / System.Diagnostics.Stopwatch.Frequency); job = null;
    updateCount++;
    return id;
} 
    private static float lastSide;

    private int limited;

    private static Texture2D red;

    internal byte[][] chain;

    internal TextureCompression squeeze;

    internal float shrunk = 1f;

    public static string packs;

    internal string key;

    internal bool isLinear => lin;

    TextureFormat asked = TextureFormat.RGBA32; public TextureFormat format => half != null ? asked is TextureFormat.RHalf or TextureFormat.RFloat or TextureFormat.RGHalf or TextureFormat.RGFloat or TextureFormat.RGBAFloat ? asked : TextureFormat.RGBAHalf : asked is TextureFormat.RHalf or TextureFormat.RFloat or TextureFormat.RGHalf or TextureFormat.RGFloat or TextureFormat.RGBAFloat or TextureFormat.RGBAHalf ? TextureFormat.RGBA32 : asked;

    public int mipmapCount
    {
        get
        {
            if (!mipmaps)
            {
                return 1;
            }
            return 1 + (int)MathF.Log2(Math.Max(1, Math.Max(width, height)));
        }
    }

    public bool alphaIsTransparency { get; set; }

    public static Texture2D normalTexture => flatNormal;

    public static Texture2D redTexture => red ?? (red = new Texture2D(1, 1, new byte[4] { 255, 0, 0, 255 })
    {
        name = "red"
    });

    public static Texture2D linearGrayTexture => grayTexture;

    public float importScale => shrunk;

    public long GpuBytes
    {
        get
        {
            long num = (long)width * (long)height * ((half != null) ? 8 : 4);
            if (squeeze != TextureCompression.None && half == null)
            {
                num = Astc.Size(width, height, Astc.Side(squeeze));
            }
            if (!mipmaps)
            {
                return num;
            }
            return num * 4 / 3;
        }
    }

    public Texture2D(int width, int height, TextureFormat textureFormat, bool mipChain, bool linear = false)
        : this(width, height, linear || textureFormat == TextureFormat.RGBAHalf || textureFormat == TextureFormat.RGBAFloat)
    {
        mipmaps = mipChain; asked = textureFormat is TextureFormat.R8 or TextureFormat.Alpha8 or TextureFormat.R16 or TextureFormat.RG16 or TextureFormat.RGB24 or TextureFormat.ARGB32 or TextureFormat.BGRA32 or TextureFormat.RGB565 or TextureFormat.RGBA4444 or TextureFormat.ARGB4444 or TextureFormat.RHalf or TextureFormat.RFloat or TextureFormat.RGHalf or TextureFormat.RGFloat or TextureFormat.RGBAFloat or TextureFormat.RGBAHalf ? textureFormat : TextureFormat.RGBA32;
        bool flag;
        switch (textureFormat)
        {
        case TextureFormat.RGHalf:
        case TextureFormat.RGFloat:
        case TextureFormat.RHalf:
        case TextureFormat.RGBAHalf:
        case TextureFormat.RFloat:
        case TextureFormat.RGBAFloat:
            flag = true;
            break;
        default:
            flag = false;
            break;
        }
        if (flag)
        {
            half = new Half[width * height * 4]; ownHalf = true;
        }
    } bool ownHalf;

    internal int Changes => stamp;

    public void Apply(bool updateMipmaps, bool makeNoLongerReadable = false)
    {
        TakeBack();
        stamp++;
    }

    public void ReadPixels(Rect source, int destX, int destY, bool recalculateMipMaps = true)
    {
        int num = (int)source.width;
        int num2 = (int)source.height; bool wide = RenderTexture.active is { } from && from != null && from.Wide;
        if (half != null || wide)
        {
            float[] f; if (wide) { GL.BindFbo(RenderTexture.active.Fbo()); f = GL.ReadFloats((int)source.x, (int)source.y, num, num2); GL.BindFbo(0); } else { var raw = RenderPipeline.Read((int)source.x, (int)source.y, num, num2); f = new float[raw.Length]; for (int i = 0; i < f.Length; i++) f[i] = raw[i] / 255f; }
            for (int i = 0; i < num2; i++) for (int j = 0; j < num; j++) { int X = destX + j, Y = destY + i; if (X < 0 || Y < 0 || X >= width || Y >= height) continue; int o = (Y * width + X) * 4, q = (i * num + j) * 4; for (int k = 0; k < 4; k++) if (half != null) half[o + k] = (Half)f[q + k]; else px[o + k] = (byte)(Mathf.Clamp01(f[q + k]) * 255 + .5f); }
            return;
        }
        byte[] src = RenderPipeline.Read((int)source.x, (int)source.y, num, num2);
        for (int i = 0; i < num2 && destY + i < height; i++)
        {
            if (destY + i >= 0 && destX >= 0 && destX < width)
            {
                Buffer.BlockCopy(src, i * num * 4, px, ((destY + i) * width + destX) * 4, Math.Min(num, width - destX) * 4);
            }
        }
    }

    public Color32[] GetPixels32()
    {
        if (half != null) { var o = new Color32[width * height]; for (int i = 0; i < o.Length; i++) o[i] = GetPixel(i % width, i / width); return o; }
        return MemoryMarshal.Cast<byte, Color32>((Span<byte>)px).ToArray();
    }

    public void SetPixels32(Color32[] colors)
    {
        MemoryMarshal.AsBytes((Span<Color32>)colors).CopyTo(px); if (half != null) for (int i = 0; i < Math.Min(half.Length, colors.Length * 4); i++) half[i] = (Half)(px[i] / 255f);
    }

    public Color[] GetPixels(int x, int y, int blockWidth, int blockHeight)
    {
        Color[] array = new Color[blockWidth * blockHeight];
        for (int i = 0; i < blockHeight; i++)
        {
            for (int j = 0; j < blockWidth; j++)
            {
                array[i * blockWidth + j] = GetPixel(x + j, y + i);
            }
        }
        return array;
    }

    public void SetPixels(int x, int y, int blockWidth, int blockHeight, Color[] colors)
    {
        for (int i = 0; i < blockWidth * blockHeight && i < colors.Length; i++)
        {
            SetPixel(x + i % blockWidth, y + i / blockWidth, colors[i]);
        }
    }





    public bool Reinitialize(int w, int h)
    {
        width = w;
        height = h;
        px = new byte[w * h * 4];
        half = null;
        stamp++;
        return true;
    }

    public bool Resize(int width, int height)
    {
        return Reinitialize(width, height);
    }

    public Color GetPixelBilinear(float u, float v)
    {
        float num = u * (float)width - 0.5f;
        float num2 = v * (float)height - 0.5f;
        int num3 = Mathf.FloorToInt(num);
        int num4 = Mathf.FloorToInt(num2);
        float t = num - (float)num3;
        float t2 = num2 - (float)num4;
        return Color.Lerp(Color.Lerp(P(num3, num4), P(num3 + 1, num4), t), Color.Lerp(P(num3, num4 + 1), P(num3 + 1, num4 + 1), t), t2);
        Color P(int p, int q)
        {
            if (wrapMode != TextureWrapMode.Repeat)
            {
                return GetPixel(p, q);
            }
            return GetPixel((p % width + width) % width, (q % height + height) % height);
        }
    }

    public Rect[] PackTextures(Texture2D[] textures, int padding, int maximumAtlasSize = 2048)
    {
        int num = 64;
        Rect[] array = null;
        while (num <= maximumAtlasSize && array == null)
        {
            array = Lay(textures, 1f, num, padding);
            num *= 2;
        }
        float num2 = 1f;
        while (array == null && num2 > 0.05f)
        {
            num2 *= 0.8f;
            array = Lay(textures, num2, num = maximumAtlasSize, padding);
        }
        if (array == null)
        {
            return Array.Empty<Rect>();
        }
        num = ((array[^1].width > 0f) ? num : num);
        int num3 = (int)lastSide;
        Reinitialize(num3, num3);
        for (int i = 0; i < textures.Length; i++)
        {
            int num4 = (int)array[i].width;
            int num5 = (int)array[i].height;
            byte[] src = textures[i].Scaled(num4, num5);
            for (int j = 0; j < num5; j++)
            {
                Buffer.BlockCopy(src, j * num4 * 4, px, (((int)array[i].y + j) * num3 + (int)array[i].x) * 4, num4 * 4);
            }
            array[i] = new Rect(array[i].x / (float)num3, array[i].y / (float)num3, array[i].width / (float)num3, array[i].height / (float)num3);
        }
        stamp++;
        return array;
    }

    private static Rect[] Lay(Texture2D[] t, float k, int side, int pad)
    {
        lastSide = side;
        Rect[] array = new Rect[t.Length];
        int num = 0;
        int num2 = 0;
        int num3 = 0;
        foreach (int item in from i in Enumerable.Range(0, t.Length)
            orderby t[i].height descending
            select i)
        {
            int num4 = Math.Max(1, (int)((float)t[item].width * k));
            int num5 = Math.Max(1, (int)((float)t[item].height * k));
            if (num + num4 > side)
            {
                num = 0;
                num2 += num3 + pad;
                num3 = 0;
            }
            if (num4 > side || num2 + num5 > side)
            {
                return null;
            }
            array[item] = new Rect(num, num2, num4, num5);
            num += num4 + pad;
            num3 = Math.Max(num3, num5);
        }
        return array;
    }

    public void CopyPixels(Texture2D o)
    {
        if (o.width != width || o.height != height)
        {
            throw new ArgumentException("The pictures need the same size");
        }
        if (o.half != null)
        {
            half = (Half[])o.half.Clone();
        }
        else
        {
            half = null;
            px = (byte[])o.px.Clone();
        }
        stamp++;
    }

    public Color32[] GetPixelData32()
    {
        return GetPixels32();
    }





    public static Texture2D CreateExternalTexture(int width, int height, TextureFormat format, bool mipChain, bool linear, nint nativeTex)
    {
        throw new NotSupportedException("Pictures made outside the engine cannot be used here");
    }

    internal void Take(int w, int h, byte[] p)
    {
        width = w;
        height = h;
        px = p;
        half = null;
        stamp++;
    }

    internal void Touched()
    {
        stamp++;
    }

    internal void Shrink(int w, int h)
    {
        Half[] array = new Half[w * h * 4];
        for (int i = 0; i < h; i++)
        {
            for (int j = 0; j < w; j++)
            {
                int num = j * width / w;
                int num2 = Math.Max(num + 1, (j + 1) * width / w);
                int num3 = i * height / h;
                int num4 = Math.Max(num3 + 1, (i + 1) * height / h);
                for (int k = 0; k < 4; k++)
                {
                    float num5 = 0f;
                    for (int l = num3; l < num4; l++)
                    {
                        for (int m = num; m < num2; m++)
                        {
                            num5 += (float)half[(l * width + m) * 4 + k];
                        }
                    }
                    array[(i * w + j) * 4 + k] = (Half)(num5 / (float)((num2 - num) * (num4 - num3)));
                }
            }
        }
        width = w;
        height = h;
        half = array;
        stamp++;
    }

    public void Compress(bool highQuality)
    {
        squeeze = ((!highQuality) ? TextureCompression.Normal : TextureCompression.High);
        stamp++;
    }

    /// The picture and its smaller copies as the graphics chip reads them, with the size of the squares in front.
    byte[] PackAll(int threads = 0, byte[] of = null)
    {
        int side = Astc.Side(squeeze), w = width, h = height;
        var m = new MemoryStream();
        m.Write([0x53, (byte)side, (byte)side, 1]);
        foreach (var p in mipmaps ? chain ?? TextureImport.Mips(of ?? px, width, height, !lin) : [of ?? px])
        {
            m.Write(Astc.Pack(p, w, h, side, !lin, threads) ?? throw new InvalidDataException("the picture could not be packed"));
            w = Math.Max(1, w / 2);
            h = Math.Max(1, h / 2);
        }
        return m.ToArray();
    }

    string PackFile => key != null && packs != null ? Path.Combine(packs, key + ".astc") : null;

    /// Packs the picture for the chip and keeps the result, unless that was done before. Any thread may ask.
    internal bool Prepare(int threads)
    {
        if (squeeze == TextureCompression.None || half != null || PackFile is not { } f || File.Exists(f)) return false;
        var d = PackAll(threads);
        Directory.CreateDirectory(packs);
        var part = f + "." + Environment.CurrentManagedThreadId;
        File.WriteAllBytes(part, d);
        File.Move(part, f, true);
        if (again != null && againOf == stamp) held = null;
        return true;
    }

    public (string name, byte[] data)? Packs()
    {
        if (squeeze == TextureCompression.None || half != null || key == null) return null;
        return (key, PackFile is { } f && File.Exists(f) ? File.ReadAllBytes(f) : PackAll());
    }

    static ReadOnlySpan<byte> StubMark => "S3DPIC01"u8; internal static bool IsStub(byte[] d) => d.Length >= 24 && d.AsSpan(0, 8).SequenceEqual(StubMark);
    /// What stays of a picture file inside a game: its size and the name of its packed form.
    internal byte[] Stub() { var m = new MemoryStream(); using var w = new BinaryWriter(m); w.Write(StubMark); w.Write(width); w.Write(height); w.Write(shrunk); w.Write(key); w.Flush(); return m.ToArray(); }
    internal bool FromStub(byte[] d, TextureCompression c) { if (d.Length < 24 || !d.AsSpan(0, 8).SequenceEqual(StubMark)) return false; using var r = new BinaryReader(new MemoryStream(d, 8, d.Length - 8)); Expect(r.ReadInt32(), r.ReadInt32()); shrunk = r.ReadSingle(); key = r.ReadString(); squeeze = c; return true; }
    /// The dots of the whole picture out of its packed form, for scripts that ask for them.
    internal bool Loosen() { if (Stored() is not { Length: > 4 } d || d[0] != 0x53) return false; int n = Astc.Size(width, height, d[1]); if (4 + n > d.Length) return false; held = Astc.Unpack(d.AsSpan(4, n), width, height, d[1], !lin); return true; }
    byte[] Stored() => StoredAs(key); internal static void Store(string key, byte[] d) { if (packs == null || key == null) return; Directory.CreateDirectory(packs); var f = Path.Combine(packs, key + ".astc"); var part = f + "." + Environment.CurrentManagedThreadId; File.WriteAllBytes(part, d); File.Move(part, f, true); }
    internal static byte[] StoredAs(string key) { if (key == null) return null; if (GameFiles.Current is GamePack gp && gp.Has("//pack/" + key)) return gp.Read("//pack/" + key); if (packs != null && Path.Combine(packs, key + ".astc") is var f && File.Exists(f)) return File.ReadAllBytes(f); return AssetBundle.Packed(key); }

    private bool Packed()
    {
        if (squeeze == TextureCompression.None || again == null && px.Length < width * height * 4) return false;
        byte[] d = null;
        try
        {
            d = Stored();
            if (d == null)
            {
                d = PackAll();
                if (PackFile is { } to) { Directory.CreateDirectory(packs); File.WriteAllBytes(to, d); }
            }
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException) { if (d == null) return false; }
        if (d.Length < 4 || d[0] != 0x53) return false;
        int side = d[1], w = width, h = height, at = 4, levels = mipmaps ? 1 + (int)MathF.Log2(Math.Max(w, h)) : 1;
        for (int i = 0; i < levels; i++)
        {
            int n = Astc.Size(w, h, side);
            if (at + n > d.Length) return false;
            if (GL.Astc) GL.TexPacked(i, Astc.Format(side, !lin), w, h, d.AsSpan(at, n));
            else GL.TexImage(i, lin ? 32856 : 35907, w, h, 6408, 5121, Astc.Unpack(d.AsSpan(at, n), w, h, side, !lin)); // an old chip gets the dots
            at += n;
            w = Math.Max(1, w / 2);
            h = Math.Max(1, h / 2);
        }
        return true;
    }
    private void Chain()
    {
        int num = width;
        int num2 = height;
        for (int i = 0; i < chain.Length; i++)
        {
            GL.TexImage(i, lin ? 32856 : 35907, num, num2, 6408, 5121, (i == 0) ? px : chain[i]);
            num = Math.Max(1, num / 2);
            num2 = Math.Max(1, num2 / 2);
        }
    }
}
/// A picture that cameras and videos draw into.
public partial class RenderTexture : Texture { [Show] public Vector2Int size { get => new(width, height); set { width = Mathf.Clamp(value.x, 1, 4096); height = Mathf.Clamp(value.y, 1, 4096); } } public RenderTexture() : this(512, 512) { } GL.Owned own; public void Release()
{
    if (fbo != 0 && epoch == GL.epoch)
    {
        Mark(fbo, false); GL.DelFbo(fbo);
        GL.DelTexture(color);
        GL.DelRbo(zb);
    }
    fbo = (color = (zb = 0));
    epoch = -1;
} internal RenderTextureReadWrite rw; /// Its colors are kept encoded and come out as light, like those of a picture file.
 internal bool Encoded => format is RenderTextureFormat.ARGB32 or RenderTextureFormat.Default or RenderTextureFormat.BGRA32 && GL.SrgbTargets && !enableRandomWrite && rw != RenderTextureReadWrite.Linear; static readonly HashSet<int> encoded = new(); static int encodedEpoch; internal static bool Encodes(int fbo) => encodedEpoch == GL.epoch && encoded.Contains(fbo); static void Mark(int fbo, bool on) { if (encodedEpoch != GL.epoch) { encodedEpoch = GL.epoch; encoded.Clear(); } if (on) encoded.Add(fbo); else encoded.Remove(fbo); }
 public bool Create() => true; public bool IsCreated() => fbo != 0; int fbo, color, epoch, w0, h0; public RenderTexture(int w, int h, int depth = 24) { width = w; height = h; filterMode = FilterMode.Bilinear; wrapMode = TextureWrapMode.Clamp; } internal int Fbo()
{
    if (epoch == GL.epoch && w0 == width && h0 == height)
    {
        return fbo;
    }
    Release();
    epoch = GL.epoch;
    w0 = width;
    h0 = height;
    own = null; fbo = GL.NewFbo(ref own);
    color = GL.NewTexture(ref own);
    zb = GL.NewRbo(ref own);
    var (kind, order, unit) = GL.Kind(format, enableRandomWrite); bool deepOnly = order == 0x1902; bool enc = Encoded; if (enc) kind = 0x8C43; Mark(fbo, enc);
    GL.BindTexture(20, color);
    if (enableRandomWrite && GL.CanCompute && !deepOnly)
    {
        GL.TexStorage(kind, width, height);
    }
    else
    {
        GL.TexRaw(3553, 0, kind, width, height, order, unit);
    }
    int soft = GL.Smooth(kind) ? 9729 : 9728;
    GL.TexParam(10241, soft);
    GL.TexParam(10240, soft);
    GL.TexParam(10242, 33071);
    GL.TexParam(10243, 33071);
    GL.BindFbo(fbo);
    if (deepOnly) { GL.FboTexture(GL.DEPTH_ATT, color); GL.NoColor(); return fbo; }
    GL.FboTexture(36064, color);
    GL.Rbo(33306, zb, 35056, width, height, 1);
    return fbo;
} internal override int Handle() { Fbo(); var look = (filterMode, wrapModeU, wrapModeV, color); if (look != seen) { seen = look; GL.BindTexture(20, color); int f = filterMode == FilterMode.Point || !GL.Smooth(GL.Kind(format, enableRandomWrite).fmt) ? 0x2600 : 0x2601; GL.TexParam(0x2801, f); GL.TexParam(0x2800, f); GL.TexParam(0x2802, Side(wrapModeU)); GL.TexParam(0x2803, Side(wrapModeV)); GL.BindTexture(20, 0); } return color; } (FilterMode, TextureWrapMode, TextureWrapMode, int) seen = (FilterMode.Bilinear, TextureWrapMode.Clamp, TextureWrapMode.Clamp, -1); static int Side(TextureWrapMode w) => w switch { TextureWrapMode.Repeat => 0x2901, TextureWrapMode.Mirror => 0x8370, _ => 0x812F };
    private static readonly List<(RenderTexture t, int at)> idle = new List<(RenderTexture, int)>();

    private int zb;

    public static RenderTexture active { get; set; }

    public RenderTextureFormat format { get; set; }

    public int depth { get; set; } = 24;

    public int antiAliasing { get; set; } = 1;

    public bool useMipMap { get; set; }

    public bool autoGenerateMips { get; set; } = true;

    public bool enableRandomWrite { get; set; }

    internal bool Deep
    {
        get
        {
            RenderTextureFormat renderTextureFormat = format;
            if ((renderTextureFormat == RenderTextureFormat.ARGBHalf || renderTextureFormat == RenderTextureFormat.DefaultHDR || (uint)(renderTextureFormat - 11) <= 4u) ? true : false)
            {
                return GL.HalfTargets;
            }
            return false;
        }
    }

    public void DiscardContents()
    {
    }

    public RenderTexture(int width, int height, int depthBits, RenderTextureFormat f, RenderTextureReadWrite readWrite = RenderTextureReadWrite.Default)
        : this(width, height, depthBits)
    {
        format = f;
        rw = readWrite;
        depth = depthBits;
    }

    public RenderTexture(RenderTexture textureToCopy)
        : this(textureToCopy.width, textureToCopy.height, textureToCopy.depth, textureToCopy.format, textureToCopy.rw)
    {
    }

    public static RenderTexture GetTemporary(int w, int h, int depthBuffer = 0, RenderTextureFormat f = RenderTextureFormat.ARGB32, RenderTextureReadWrite readWrite = RenderTextureReadWrite.Default, int antiAliasing = 1)
    {
        w = Math.Max(1, w);
        h = Math.Max(1, h);
        for (int i = 0; i < idle.Count; i++)
        {
            RenderTexture item = idle[i].t;
            if (item.width == w && item.height == h && item.format == f && item.rw == readWrite && !item.enableRandomWrite)
            {
                idle.RemoveAt(i);
                return item;
            }
        }
        return new RenderTexture(w, h, depthBuffer, f, readWrite)
        {
            name = "TempBuffer"
        };
    }

    public static void ReleaseTemporary(RenderTexture temp)
    {
        if ((object)temp != null && !idle.Exists(((RenderTexture t, int at) x) => (object)x.t == temp))
        {
            idle.Add((temp, Time.frameCount));
        }
    }

    internal static void Tidy()
    {
        for (int num = idle.Count - 1; num >= 0; num--)
        {
            int num2 = Time.frameCount - idle[num].at;
            if (num2 > 15 || num2 < 0)
            {
                idle[num].t.Release();
                idle.RemoveAt(num);
            }
        }
    }
}
public enum SurfaceType
{
    Opaque,
    Cutout,
    Transparent,
    Additive,
    Premultiplied,
    Multiply
} public enum MaterialShader { Lit, Unlit } public enum PointColors { Automatic, On, Off }
public sealed partial class Material : Asset {
    [FormerlySerializedAs("shader")] public MaterialShader shading; public SurfaceType surface; public bool doubleSided; public Color color = Color.white; public Texture mainTexture; [Range(0, 1)] public float metallic; [Range(0, 1)] public float smoothness = .5f; public Texture2D normalMap; [Range(0, 2)] public float normalScale = 1; public Texture2D occlusionMap; [Tooltip("Green: roughness, blue: metallic")] public Texture2D maskMap; public Color emission = Color.black; [Min(0)] public float emissionIntensity = 1; public Texture emissionMap; public Vector2 tiling = Vector2.one; public Vector2 offset; [Range(0, 1)] public float cutoff = .5f;
    public Material() { } public Material(Material source) { foreach (var f in Field.Of(typeof(Material))) f.Write(this, f.Read(source)); values = new(); overrides = new(source.overrides); source.Twin(this); } static Material def; public static Material Default => def ??= new() { color = new(.8f, .8f, .8f), name = "Default-Material", guid = "builtin/Default-Material" }; public Vector2 mainTextureOffset { get => offset; set => offset = value; } public Vector2 mainTextureScale { get => tiling; set => tiling = value; }
    /// A shader of its own, or nothing for the engine's standard surface.
    internal Dictionary<string, float[]> rows; void Put(string n, float[] v) => (rows ??= new())[n] = v;
    public void SetFloatArray(string n, IReadOnlyList<float> v) => Put(n, Shader.Row(v)); public void SetVectorArray(string n, IReadOnlyList<Vector4> v) => Put(n, Shader.Row(v)); public void SetColorArray(string n, IReadOnlyList<Color> v) => Put(n, Shader.Row(v)); public void SetMatrixArray(string n, IReadOnlyList<Matrix4x4> v) => Put(n, Shader.Row(v)); public void SetMatrix(string name, Matrix4x4 value) => Put(name, Shader.Row([value]));
    public void SetFloatArray(int n, IReadOnlyList<float> v) => SetFloatArray(Shader.NameOf(n), v); public void SetVectorArray(int n, IReadOnlyList<Vector4> v) => SetVectorArray(Shader.NameOf(n), v); public void SetColorArray(int n, IReadOnlyList<Color> v) => SetColorArray(Shader.NameOf(n), v); public void SetMatrixArray(int n, IReadOnlyList<Matrix4x4> v) => SetMatrixArray(Shader.NameOf(n), v); public void SetMatrix(int nameID, Matrix4x4 value) => SetMatrix(Shader.NameOf(nameID), value);
    public float[] GetFloatArray(string name) => rows?.GetValueOrDefault(name)?.ToArray(); public Vector4[] GetVectorArray(string name) => rows?.GetValueOrDefault(name)?.Chunk(4).Select(q => new Vector4(q[0], q[1], q[2], q[3])).ToArray(); public Matrix4x4 GetMatrix(string name) { var m = Matrix4x4.identity; if (rows?.GetValueOrDefault(name) is { Length: >= 16 } a) for (int i = 0; i < 16; i++) m[i] = a[i]; return m; }
    [HideInInspector] public Shader customShader; [HideInInspector] public List<MaterialValue> values = new(); internal MaterialValue Value(string n) { foreach (var v in values) if (v.name == n) return v; return null; } MaterialValue Own(string n) { var v = Value(n); if (v == null) { values.Add(v = new() { name = n }); if (customShader?.Property(n) is { } p) v.value = p.value; } return v; } public Material(Shader s) => shader = s; /// A material this one follows, except for what was changed here.
    [HideInInspector] public Material parent; [HideInInspector] public List<string> overrides = new(); public bool isVariant => parent != null; static readonly string[] never = ["parent", "overrides", "customShader", "values"];
    /// Notes what differs from the parent as changed here.
    public void Notice() { if (parent == null) return; foreach (var f in Field.Of(typeof(Material))) if (!never.Contains(f.Name) && !Equals(f.Read(this), f.Read(parent)) && !overrides.Contains(f.Name)) overrides.Add(f.Name); foreach (var v in values) { var q = parent.Value(v.name); var def = customShader?.Property(v.name)?.value ?? default; if ((q == null ? v.value != def || v.texture != null : v.value != q.value || v.texture != q.texture || v.st != q.st) && !overrides.Contains(v.name)) overrides.Add(v.name); } }
    /// Takes everything not changed here from the parent.
    public void Sync(int deep = 0) { if (parent == null || deep > 16) return; for (var p = parent; p != null; p = p.parent) if (p == this) { parent = null; return; } foreach (var f in Field.Of(typeof(Material))) if (!never.Contains(f.Name) && !overrides.Contains(f.Name)) f.Write(this, f.Read(parent)); customShader = parent.customShader; values.RemoveAll(v => !overrides.Contains(v.name)); foreach (var v in parent.values) if (!overrides.Contains(v.name)) values.Add(new() { name = v.name, value = v.value, texture = v.texture, st = v.st }); }
    public void Revert(string n) { overrides.Remove(n); Sync(); } public bool HasProperty(string name) => customShader != null ? customShader.Property(name) != null : Known.Contains(name) || Value(name) != null || shaderName.StartsWith("TextMeshPro/") && TextMaterial.Defaults.ContainsKey(name); bool Mine(string n) => customShader != null && customShader.Property(n) != null;
    public void SetColor(string name, Color value) { Color_(name, value); RenderSettings.Changed(this); } void Color_(string n, Color c) { if (Mine(n)) { Own(n).value = new(c.r, c.g, c.b, c.a); return; } if (n is "_BaseColor" or "_Color") color = c; else if (n == "_EmissionColor") emission = c; else if (n is "_SubsurfaceColor") subsurfaceColor = c; else Own(n).value = new(c.r, c.g, c.b, c.a); } public Color GetColor(string name) { if (Mine(name)) { var v = Value(name)?.value ?? customShader.Property(name).value; return new(v.x, v.y, v.z, v.w); } return name == "_EmissionColor" ? emission : name is "_BaseColor" or "_Color" ? color : Value(name)?.value is { } q ? new(q.x, q.y, q.z, q.w) : shaderName.StartsWith("TextMeshPro/") && TextMaterial.Defaults.TryGetValue(name, out var td) ? new(td.x, td.y, td.z, td.w) : Color.white; }
    public void SetFloat(string name, float value) { Float_(name, value); RenderSettings.Changed(this); } void Float_(string n, float v) { if (Mine(n)) { Own(n).value = new(v, v, v, v); return; } Named(n, v); } public float GetFloat(string name) => Mine(name) ? (Value(name)?.value ?? customShader.Property(name).value).x : Named(name); public void SetInt(string name, int value) => SetFloat(name, value); public int GetInt(string name) => (int)GetFloat(name); public void SetInteger(string name, int value) => SetFloat(name, value); public int GetInteger(string name) => (int)GetFloat(name); public void SetVector(string name, Vector4 v) { if (Mine(name)) Own(name).value = v; else SetColor(name, new(v.x, v.y, v.z, v.w)); } public Vector4 GetVector(string name) => Mine(name) ? Value(name)?.value ?? customShader.Property(name).value : (Vector4)GetColor(name);
    public void SetTexture(string name, Texture value) { Texture_(name, value); RenderSettings.Changed(this); } void Texture_(string n, Texture t) { if (Mine(n)) { Own(n).texture = t; return; } switch (n) { case "_BaseMap" or "_MainTex" or "_BaseColorMap": mainTexture = t; break; case "_BumpMap" or "_NormalMap": normalMap = t as Texture2D; break; case "_EmissionMap" or "_EmissiveColorMap": emissionMap = t; break; case "_OcclusionMap": occlusionMap = t as Texture2D; break; case "_ParallaxMap": heightMap = t as Texture2D; break; case "_DetailAlbedoMap": detailAlbedoMap = t as Texture2D; break; case "_DetailNormalMap": detailNormalMap = t as Texture2D; break; default: Own(n).texture = t; break; } } public Texture GetTexture(string name) => Mine(name) ? Value(name)?.texture : name switch { "_BaseMap" or "_MainTex" or "_BaseColorMap" => mainTexture, "_BumpMap" or "_NormalMap" => normalMap, "_EmissionMap" or "_EmissiveColorMap" => emissionMap, "_OcclusionMap" => occlusionMap, "_ParallaxMap" => heightMap, "_DetailAlbedoMap" => detailAlbedoMap, "_DetailNormalMap" => detailNormalMap, _ => Value(name)?.texture }; public void SetTextureOffset(string name, Vector2 value) { if (Mine(name)) { var o = Own(name); o.st = new(o.st.x, o.st.y, value.x, value.y); } else offset = value; } public void SetTextureScale(string name, Vector2 value) { if (Mine(name)) { var o = Own(name); o.st = new(value.x, value.y, o.st.z, o.st.w); } else tiling = value; }
    public void SetFloat(int nameID, float value) => SetFloat(Shader.NameOf(nameID), value); public void SetColor(int nameID, Color value) => SetColor(Shader.NameOf(nameID), value); public void SetVector(int nameID, Vector4 value) => SetVector(Shader.NameOf(nameID), value); public void SetTexture(int nameID, Texture value) => SetTexture(Shader.NameOf(nameID), value); public float GetFloat(int nameID) => GetFloat(Shader.NameOf(nameID)); public Color GetColor(int nameID) => GetColor(Shader.NameOf(nameID));

    [Header("Surface details")]
    [Tooltip("Shows only the sides that face away")]
    public bool backFacesOnly;

    public bool receiveShadows = true;

    [Tooltip("The colours that a mesh has at its points. Automatic: they tint glTF models and meshes made here, but not FBX and OBJ models, which often keep other numbers in them")]
    public PointColors vertexColors;

    public Texture2D heightMap;

    [Range(0f, 0.1f)]
    public float heightScale = 0.02f;

    [Header("Fine pattern")]
    [Tooltip("Fine pattern over the main picture. Middle gray changes nothing")]
    public Texture2D detailAlbedoMap;

    public Texture2D detailNormalMap;

    [Range(0f, 2f)]
    public float detailNormalScale = 1f;

    public Vector2 detailTiling = new Vector2(4f, 4f);

    [Header("Special surfaces")]
    [Range(0f, 1f)]
    [Tooltip("A clear varnish over the surface, as on a car")]
    public float clearCoat;

    [Range(0f, 1f)]
    public float clearCoatSmoothness = 0.95f;

    [Range(-1f, 1f)]
    [Tooltip("Stretches highlights along the surface, as on brushed metal or hair")]
    public float anisotropy;

    [Range(0f, 1f)]
    [Tooltip("Light that passes through, as in skin, wax and leaves")]
    public float subsurface;

    public Color subsurfaceColor = new Color(1f, 0.35f, 0.2f);

    [Header("Order")]
    [Tooltip("What is drawn first. -1 follows the surface type: 2000 solid, 2450 cutout, 3000 see-through")]
    public int renderQueue = -1;

    private HashSet<string> words;

    private Dictionary<string, string> tags;

    public int passCount => 1;

    public string[] shaderKeywords
    {
        get
        {
            return words?.ToArray() ?? Array.Empty<string>();
        }
        set
        {
            string[] array = shaderKeywords;
            foreach (string k in array)
            {
                DisableKeyword(k);
            }
            array = value;
            foreach (string k2 in array)
            {
                EnableKeyword(k2);
            }
        }
    }

    public bool enableInstancing { get; set; } = true;

    internal Material Twin(Material into)
    {
        if ((object)into == null)
        {
            into = new Material();
        }
        into.rows = rows == null ? null : new(rows);
        into.shading = shading;
        into.surface = surface;
        into.doubleSided = doubleSided;
        into.color = color;
        into.mainTexture = mainTexture;
        into.metallic = metallic;
        into.smoothness = smoothness;
        into.normalMap = normalMap;
        into.normalScale = normalScale;
        into.occlusionMap = occlusionMap;
        into.maskMap = maskMap;
        into.emission = emission;
        into.emissionIntensity = emissionIntensity;
        into.emissionMap = emissionMap;
        into.tiling = tiling;
        into.offset = offset;
        into.cutoff = cutoff;
        into.backFacesOnly = backFacesOnly;
        into.receiveShadows = receiveShadows;
        into.heightMap = heightMap;
        into.heightScale = heightScale;
        into.detailAlbedoMap = detailAlbedoMap;
        into.detailNormalMap = detailNormalMap;
        into.detailNormalScale = detailNormalScale;
        into.detailTiling = detailTiling;
        into.clearCoat = clearCoat;
        into.clearCoatSmoothness = clearCoatSmoothness;
        into.anisotropy = anisotropy;
        into.subsurface = subsurface;
        into.subsurfaceColor = subsurfaceColor;
        into.renderQueue = renderQueue;
        into.customShader = customShader;
        into.shaderName = shaderName;
        into.words = words == null ? null : new(words);
        into.name = name;
        into.values.Clear();
        foreach (MaterialValue value in values)
        {
            into.values.Add(new MaterialValue
            {
                name = value.name,
                value = value.value,
                texture = value.texture,
                st = value.st
            });
        }
        return into;
    }

    public bool SetPass(int pass)
    {
        Graphics.now = this;
        return true;
    }

    public void CopyPropertiesFromMaterial(Material mat)
    {
        mat.Twin(this);
    }

    public void EnableKeyword(string keyword)
    {
        Word(keyword, on: true);
    }

    public void DisableKeyword(string keyword)
    {
        Word(keyword, on: false);
    }

    public bool IsKeywordEnabled(string keyword)
    {
        return words?.Contains(keyword) ?? false;
    }

    /// Changes when a value or a keyword of this material does, however it was set.
    internal int Mark { get { int h = words?.Count ?? 0; if (words != null) foreach (var w in words) h ^= w.GetHashCode(); foreach (var v in values) { var q = v.value; h = h * 31 + BitConverter.SingleToInt32Bits(q.x) + 7 * BitConverter.SingleToInt32Bits(q.y) + 13 * BitConverter.SingleToInt32Bits(q.z) + 17 * BitConverter.SingleToInt32Bits(q.w); } return h; } }
    private void Word(string k, bool on)
    {
        if (words == null)
        {
            words = new HashSet<string>();
        }
        if (on ? (!words.Add(k)) : (!words.Remove(k)))
        {
            return;
        }
        if (Mine(k))
        {
            SetFloat(k, on ? 1 : 0);
        }
        else
        {
            if (k == null)
            {
                return;
            }
            switch (k.Length)
            {
            case 20:
                switch (k[1])
                {
                case 'A':
                    if (k == "_ALPHAPREMULTIPLY_ON")
                    {
                        surface = (on ? SurfaceType.Premultiplied : SurfaceType.Opaque);
                    }
                    break;
                case 'R':
                    if (k == "_RECEIVE_SHADOWS_OFF")
                    {
                        receiveShadows = !on;
                    }
                    break;
                }
                break;
            case 9:
                if (k == "_EMISSION")
                {
                    if (!on)
                    {
                        emissionIntensity = 0f;
                    }
                    else if (emissionIntensity == 0f)
                    {
                        emissionIntensity = 1f;
                    }
                }
                break;
            case 13:
                if (k == "_ALPHATEST_ON")
                {
                    surface = (on ? SurfaceType.Cutout : SurfaceType.Opaque);
                }
                break;
            case 14:
                if (!(k == "_ALPHABLEND_ON"))
                {
                    break;
                }
                goto IL_013a;
            case 25:
                if (!(k == "_SURFACE_TYPE_TRANSPARENT"))
                {
                    break;
                }
                goto IL_013a;
            case 17:
                {
                    if (k == "_ALPHAMODULATE_ON")
                    {
                        surface = (on ? SurfaceType.Multiply : SurfaceType.Opaque);
                    }
                    break;
                }
                IL_013a:
                surface = (on ? SurfaceType.Transparent : SurfaceType.Opaque);
                break;
            }
        }
    }

    public string GetTag(string tag, bool searchFallbacks = false, string defaultValue = "")
    {
        string text = tags?.GetValueOrDefault(tag);
        if (text == null)
        {
            if (!(tag == "RenderType"))
            {
                return defaultValue;
            }
            if (surface != SurfaceType.Opaque)
            {
                if (surface != SurfaceType.Cutout)
                {
                    return "Transparent";
                }
                return "TransparentCutout";
            }
            text = "Opaque";
        }
        return text;
    }

    public void SetOverrideTag(string tag, string val)
    {
        (tags ?? (tags = new Dictionary<string, string>()))[tag] = val;
    }

    public int FindPass(string passName)
    {
        switch (passName)
        {
        default:
            return -1;
        case "ForwardLit":
        case "FORWARD":
        case "Forward":
            return 0;
        }
    }

    public string GetPassName(int pass)
    {
        if (pass != 0)
        {
            return "";
        }
        return "ForwardLit";
    }

    public Vector2 GetTextureOffset(string name)
    {
        if (Mine(name))
        {
            MaterialValue materialValue = Value(name);
            if (materialValue != null)
            {
                return new Vector2(materialValue.st.z, materialValue.st.w);
            }
        }
        if (!Mine(name))
        {
            return offset;
        }
        return default;
    }

    public Vector2 GetTextureScale(string name)
    {
        if (!Mine(name))
        {
            return tiling;
        }
        MaterialValue materialValue = Value(name);
        if (materialValue == null)
        {
            return Vector2.one;
        }
        return new Vector2(materialValue.st.x, materialValue.st.y);
    }

    private bool Kind(string n, params ShaderPropertyType[] t)
    {
        ShaderProperty shaderProperty = customShader?.Property(n);
        if (shaderProperty != null)
        {
            return t.Contains(shaderProperty.type, null);
        }
        return false;
    }

    public bool HasColor(string name)
    {
        if (!(customShader != null))
        {
            if (!(name == "_BaseColor") && !(name == "_Color"))
            {
                return name == "_EmissionColor";
            }
            return true;
        }
        return Kind(name, new ShaderPropertyType[1]);
    }

    public bool HasFloat(string name)
    {
        if (!(customShader != null))
        {
            if (HasProperty(name) && !HasColor(name))
            {
                return !HasTexture(name);
            }
            return false;
        }
        return Kind(name, ShaderPropertyType.Float, ShaderPropertyType.Range, ShaderPropertyType.Toggle, ShaderPropertyType.Int);
    }

    public bool HasInt(string name)
    {
        return HasFloat(name);
    }

    public bool HasInteger(string name)
    {
        return HasFloat(name);
    }

    public bool HasVector(string name)
    {
        if (!(customShader != null))
        {
            return HasColor(name);
        }
        return Kind(name, ShaderPropertyType.Vector, ShaderPropertyType.Color);
    }

    public bool HasTexture(string name)
    {
        if (customShader != null)
        {
            return Kind(name, ShaderPropertyType.Texture);
        }
        bool result;
        switch (name)
        {
        case "_MainTex":
        case "_BumpMap":
        case "_BaseMap":
        case "_EmissionMap":
        case "_ParallaxMap":
        case "_DetailAlbedoMap":
        case "_DetailNormalMap":
        case "_OcclusionMap":
        case "_MetallicGlossMap":
            result = true;
            break;
        default:
            result = false;
            break;
        }
        return result;
    }

    public void Lerp(Material start, Material end, float t)
    {
        t = Mathf.Clamp01(t);
        Field[] array = Field.Of(typeof(Material));
        int num = 0;
        while (num < array.Length)
        {
            Field field = array[num];
            object obj = field.Read(start);
            object obj2 = field.Read(end);
            object obj3;
            if (obj is float num2)
            {
                if (!(obj2 is float num3))
                {
                    goto IL_00dc;
                }
                obj3 = num2 + (num3 - num2) * t;
            }
            else if (obj is Color a2)
            {
                if (!(obj2 is Color b2))
                {
                    goto IL_00dc;
                }
                obj3 = Color.LerpUnclamped(a2, b2, t);
            }
            else
            {
                if (!(obj is Vector2 a3) || !(obj2 is Vector2 b3))
                {
                    goto IL_00dc;
                }
                obj3 = Vector2.LerpUnclamped(a3, b3, t);
            }
            goto IL_00df;
            IL_00df:
            object obj4 = obj3;
            if (obj4 != null)
            {
                field.Write(this, obj4);
            }
            num++;
            continue;
            IL_00dc:
            obj3 = null;
            goto IL_00df;
        }
        foreach (MaterialValue value in start.values)
        {
            MaterialValue materialValue = end.Value(value.name);
            if (materialValue != null)
            {
                MaterialValue materialValue2 = Own(value.name);
                materialValue2.value = Vector4.LerpUnclamped(value.value, materialValue.value, t);
                materialValue2.st = Vector4.LerpUnclamped(value.st, materialValue.st, t);
            }
        }
    }

    public int ComputeCRC()
    {
        HashCode hashCode = default;
        Field[] array = Field.Of(typeof(Material));
        for (int i = 0; i < array.Length; i++)
        {
            object obj = array[i].Read(this);
            if (obj != null && !(obj is IList))
            {
                hashCode.Add(obj);
            }
        }
        foreach (MaterialValue value in values)
        {
            hashCode.Add(value.name);
            hashCode.Add(value.value);
            hashCode.Add(value.texture);
        }
        return hashCode.ToHashCode();
    }

    public bool HasProperty(int nameID)
    {
        return HasProperty(Shader.NameOf(nameID));
    }

    public Texture GetTexture(int nameID)
    {
        return GetTexture(Shader.NameOf(nameID));
    }

    public Vector4 GetVector(int nameID)
    {
        return GetVector(Shader.NameOf(nameID));
    }

    public void SetInt(int nameID, int value)
    {
        SetFloat(nameID, value);
    }

    public void SetInteger(int nameID, int value)
    {
        SetFloat(nameID, value);
    }
}
[DisallowMultipleComponent] public sealed class MeshFilter : Component { Mesh m; [Show] public Mesh sharedMesh { get => m; set => m = value; } public Mesh mesh { get => m; set => m = value; } }

/// One step of detail: these renderers show until the object gets smaller on screen than this part of the picture's height.
[Serializable] public struct LOD { [Range(0, 1), Tooltip("Used while the object fills at least this much of the screen's height")] public float screenRelativeTransitionHeight; [Range(0, 1), Tooltip("With Cross Fade, the lower part of this step in which the next one shows through")] public float fadeTransitionWidth; public Renderer[] renderers; public LOD(float screenRelativeTransitionHeight, Renderer[] renderers) { this.screenRelativeTransitionHeight = screenRelativeTransitionHeight; this.renderers = renderers; fadeTransitionWidth = 0; } internal readonly Renderer[] R => renderers ?? []; }
/// Shows a simpler model when the object is far away.
[AddComponentMenu("Rendering/LOD Group"), DisallowMultipleComponent] public sealed partial class LODGroup : Behaviour { [Show] public LODFadeMode fadeMode { get; set; } [Show, ShowIf("fadeMode", LODFadeMode.CrossFade, LODFadeMode.SpeedTree), Tooltip("Steps change over a short time instead of over a distance")] public bool animateCrossFading { get; set; } public static float crossFadeAnimationDuration { get; set; } = .5f; [Show, Min(.01f)] public float size { get; set; } = 1; [Show] public Vector3 localReferencePoint { get; set; } [Show] public List<LOD> lods { get; set; } = new(); public int lodCount => lods.Count; public LOD[] GetLODs() => lods.ToArray(); public void SetLODs(LOD[] lods) { for (int i = 1; i < lods.Length; i++) if (lods[i].screenRelativeTransitionHeight >= lods[i - 1].screenRelativeTransitionHeight) { Debug.LogError("SetLODs: Attempting to set LOD where the screen relative size is greater then or equal to a higher detail LOD level."); return; } Free(); this.lods = lods.ToList(); } int forced = -1; public void ForceLOD(int index) => forced = index; public Vector3 worldReferencePoint => transform.TransformPoint(localReferencePoint); public float worldSpaceSize => size * MathF.Abs(transform.lossyScale.y);
    public void RecalculateBounds() { Bounds b = default; bool any = false; foreach (var r in lods.SelectMany(l => l.R)) if (r != null) { if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; } } if (!any) return; localReferencePoint = transform.InverseTransformPoint(b.center); size = Mathf.Max(b.size.x, b.size.y, b.size.z) / Mathf.Max(1e-4f, transform.lossyScale.y); }
    internal static readonly List<LODGroup> all = new(); internal override void Enter() { all.Add(this); shown = -1; } internal override void Leave() { all.Remove(this); Free(); } void Free() { foreach (var r in lods.SelectMany(l => l.R)) if (r is not null) { r.tooFar = false; r.fade = 0; } }
    int shown = -1, from = -1; float since; int seenAt = -1;
    /// Which step a view shows, and how much of the next one shows through.
    internal (int now, int next, float mix) Pick(float h) { int n = lods.Count; if (forced >= 0) return (Math.Min(forced, n - 1), -1, 0); int i = lods.FindIndex(l => h >= l.screenRelativeTransitionHeight); if (i < 0) return (n, -1, 0); int least = QualitySettings.maximumLODLevel; if (i < least) return (Math.Min(least, n - 1), -1, 0); if (fadeMode == LODFadeMode.None || animateCrossFading) return (i, -1, 0); float lo = lods[i].screenRelativeTransitionHeight, hi = i == 0 ? 1 : lods[i - 1].screenRelativeTransitionHeight, w = lods[i].fadeTransitionWidth * (hi - lo); return w > 1e-5f && h < lo + w ? (i, i + 1, 1 - (h - lo) / w) : (i, -1, 0); }
    internal void Choose(in RenderPipeline.View v) { if (lods.Count == 0) return; float d = v.ortho ? 1 : Mathf.Max((worldReferencePoint - v.eye).magnitude, .01f); var (now, next, mix) = Pick(worldSpaceSize * v.proj.m11 * .5f / d * QualitySettings.lodBias);
        if (fadeMode != LODFadeMode.None && animateCrossFading && Runtime.isPlaying) { if (seenAt != Time.frameCount) { seenAt = Time.frameCount; since += Time.deltaTime; } if (shown < 0) { shown = now; since = 9; } if (now != shown) { from = shown; shown = now; since = 0; } float t = since / Mathf.Max(.01f, crossFadeAnimationDuration); if (t < 1) (now, next, mix) = (from, shown, t); }
        foreach (var l in lods) foreach (var r in l.R) if (r is not null) { r.tooFar = true; r.fade = 0; } int f = Mathf.Clamp((int)MathF.Round(mix * 32), 1, 31); if (next >= 0) { Show(next, f); Show(now, -f); } else Show(now, 0); }
    void Show(int i, int f) { if (i >= lods.Count || i < 0) return; foreach (var r in lods[i].R) if (r is not null) { r.fade = r.tooFar ? f : 0; r.tooFar = false; } }
}
public abstract partial class Renderer : Component { internal bool tooFar; internal int fade; /// Drawn instead of its own mesh while cloth moves it.
    internal Mesh over; internal LightingData.Entry lit; internal LightingData litBy; internal int litOf = -1; internal Vector4[] sh; internal Vector3 shAt; public bool enabled { get; set; } = true; [SerializeField] List<Material> materialsList = new() { null }; [Show] public ShadowCastingMode shadowCastingMode { get; set; } = ShadowCastingMode.On; [Show] public bool receiveShadows { get; set; } = true; [Show] public int sortingLayerID { get; set; } [Show] public int sortingOrder { get; set; } public string sortingLayerName { get => SortingLayer.IDToName(sortingLayerID); set => sortingLayerID = SortingLayer.NameToID(value); } internal static readonly List<Renderer> all = new(); internal override void Enter() => all.Add(this); internal override void Leave() => all.Remove(this); bool own; public abstract Bounds bounds { get; } internal abstract Mesh DrawMesh { get; }
    public Material sharedMaterial { get => materialsList.Count > 0 ? materialsList[0] : null; set { if (materialsList.Count == 0) materialsList.Add(value); else materialsList[0] = value; own = false; } } public Material[] sharedMaterials { get => materialsList.ToArray(); set { materialsList = value.ToList(); own = false; } } public Material material { get { if (!own) { for (int i = 0; i < materialsList.Count; i++) if (materialsList[i] != null) materialsList[i] = new Material(materialsList[i]) { name = materialsList[i].name + " (Instance)" }; own = true; } return sharedMaterial; } set { sharedMaterial = value; own = true; } } public Material[] materials { get { _ = material; return materialsList.ToArray(); } set { materialsList = value.ToList(); own = true; } } internal Material MaterialAt(int i, out float tint) { tint = 0; if (block != null && blocks.Count == 0) { var m = materialsList.Count == 0 ? null : materialsList[Math.Min(i, materialsList.Count - 1)]; if (m == null) m = Material.Default; if (block.Tint(m, out tint)) return m; } return MaterialAt(i); } internal Material MaterialAt(int i)
{
    Material material = ((materialsList.Count == 0) ? null : materialsList[Math.Min(i, materialsList.Count - 1)]);
    return Dressed(i, (material == null) ? Material.Default : material);
} public bool isVisible { get; internal set; } 
    private MaterialPropertyBlock block;

    private readonly Dictionary<int, MaterialPropertyBlock> blocks = new Dictionary<int, MaterialPropertyBlock>();

    private Material[] twins;

    internal Bounds? box;

    [Show]
    public uint renderingLayerMask { get; set; } = 1u;

    public bool forceRenderingOff { get; set; }

    [Show]
    [Tooltip("Hidden behind big static things")]
    public bool allowOcclusionWhenDynamic { get; set; } = true;

    [Show]
    public LightProbeUsage lightProbeUsage { get; set; } = LightProbeUsage.BlendProbes;

    [Show]
    public ReflectionProbeUsage reflectionProbeUsage { get; set; } = ReflectionProbeUsage.BlendProbes;

    [Show]
    [Tooltip("Takes the light and reflections of this place")]
    public Transform probeAnchor { get; set; }

    public Matrix4x4 localToWorldMatrix => transform.localToWorldMatrix;

    public Matrix4x4 worldToLocalMatrix => transform.worldToLocalMatrix;

    public bool isPartOfStaticBatch => gameObject.isStatic;

    public int lightmapIndex
    {
        get
        {
            if (lit != null)
            {
                return lit.map;
            }
            return -1;
        }
    }

    public virtual Bounds localBounds
    {
        get
        {
            Bounds? bounds = box;
            if (!bounds.HasValue)
            {
                Mesh drawMesh = DrawMesh;
                if ((object)drawMesh == null || !(drawMesh != null))
                {
                    return this.bounds.Transformed(transform.worldToLocalMatrix);
                }
                return drawMesh.bounds;
            }
            return bounds.GetValueOrDefault();
        }
        set
        {
            box = value;
        }
    }

    public bool HasPropertyBlock()
    {
        if (block == null)
        {
            return blocks.Count > 0;
        }
        return true;
    }

    public void SetPropertyBlock(MaterialPropertyBlock properties)
    {
        block = ((properties == null || properties.isEmpty) ? null : properties.Copy());
    }

    public void SetPropertyBlock(MaterialPropertyBlock properties, int materialIndex)
    {
        if (properties == null || properties.isEmpty)
        {
            blocks.Remove(materialIndex);
        }
        else
        {
            blocks[materialIndex] = properties.Copy();
        }
    }

    public void GetPropertyBlock(MaterialPropertyBlock properties)
    {
        Give(block, properties);
    }

    public void GetPropertyBlock(MaterialPropertyBlock properties, int materialIndex)
    {
        Give(blocks.GetValueOrDefault(materialIndex), properties);
    }

    private static void Give(MaterialPropertyBlock f, MaterialPropertyBlock t)
    {
        t.Clear();
        if (f == null)
        {
            return;
        }
        foreach (var (key, value) in f.v)
        {
            t.v[key] = value;
        }
    }

    internal Material Dressed(int i, Material m)
    {
        if (block == null && blocks.Count == 0)
        {
            return m;
        }
        if (twins == null || twins.Length <= i)
        {
            Array.Resize(ref twins, i + 1);
        }
        Material material = (twins[i] = m.Twin(twins[i]));
        block?.On(material);
        blocks.GetValueOrDefault(i)?.On(material);
        return material;
    }

    public void ResetLocalBounds()
    {
        box = null;
    }

    public void ResetBounds()
    {
        box = null;
    }

    public void GetMaterials(List<Material> m)
    {
        m.Clear();
        m.AddRange(materials);
    }

    public void GetSharedMaterials(List<Material> m)
    {
        m.Clear();
        m.AddRange(sharedMaterials);
    }

    public void SetMaterials(List<Material> l)
    {
        materials = l.ToArray();
    }

    public void SetSharedMaterials(List<Material> l)
    {
        sharedMaterials = l.ToArray();
    }

    internal Vector3 Anchor(Vector3 c)
    {
        Transform transform = probeAnchor;
        if ((object)transform == null || transform.destroyed)
        {
            return c;
        }
        return transform.position;
    }
}
[DisallowMultipleComponent] public sealed partial class MeshRenderer : Renderer { MeshFilter f; internal override Mesh DrawMesh { get { if (f is null || f.destroyed) f = GetComponent<MeshFilter>(); return f?.sharedMesh; } } public override Bounds bounds
{
    get
    {
        Mesh drawMesh = DrawMesh;
        if ((object)drawMesh == null || !(drawMesh != null))
        {
            return new Bounds(transform.position, Vector3.zero);
        }
        return (box ?? drawMesh.bounds).Transformed(transform.localToWorldMatrix);
    }
} }
[StructLayout(LayoutKind.Sequential)] public partial struct BoneWeight { internal float b0, b1, b2, b3; public float weight0, weight1, weight2, weight3; public int boneIndex0 { readonly get => (int)b0; set => b0 = value; } public int boneIndex1 { readonly get => (int)b1; set => b1 = value; } public int boneIndex2 { readonly get => (int)b2; set => b2 = value; } public int boneIndex3 { readonly get => (int)b3; set => b3 = value; } }
/// Draws a mesh that bends with bones and changes with blend shapes.
[DisallowMultipleComponent] public sealed partial class SkinnedMeshRenderer : Renderer {
    Mesh m, morph; bool stale = true; List<float> ws = new(); int morphOf; [Show] public Mesh sharedMesh { get => m; set { m = value; morph = null; stale = true; } } [Show] public Transform rootBone { get; set; } [Show] public Transform[] bones { get; set; } = []; [Show] public float[] blendShapeWeights { get => ws.ToArray(); set { ws = value?.ToList() ?? new(); stale = true; } } public float GetBlendShapeWeight(int index) => index < ws.Count ? ws[index] : 0; public void SetBlendShapeWeight(int index, float value) { while (ws.Count <= index) ws.Add(0); if (ws[index] == value) return; ws[index] = value; stale = true; } public bool updateWhenOffscreen { get; set; }
    internal override Mesh DrawMesh { get { if (m == null || m.blendShapeCount == 0) return m; if (!stale && morphOf == m.Stamp) return morph ?? m; stale = false; morphOf = m.Stamp; if (morph == null) { if (ws.All(w => w == 0)) return m; morph = m.ForMorph(); } m.Morph(morph, ws); return morph; } }
    internal bool SameBones(SkinnedMeshRenderer o) => bones.Length >= BoneCount && bones.AsSpan().SequenceEqual(o.bones) && System.Runtime.InteropServices.MemoryMarshal.AsBytes(m.rawBindposes.AsSpan()).SequenceEqual(System.Runtime.InteropServices.MemoryMarshal.AsBytes(o.m.rawBindposes.AsSpan())); internal int BoneCount => m != null && m.isSkinned ? m.rawBindposes.Length : 0; internal void Matrices(List<Vector4> to)
{
    Matrix4x4[] bindposes = m.rawBindposes;
    Matrix4x4 matrix4x = base.transform.localToWorldMatrix;
    for (int i = 0; i < bindposes.Length; i++)
    {
        Transform transform = ((i < bones.Length) ? bones[i] : null);
        Matrix4x4 matrix4x2 = (((object)transform == null || transform.destroyed) ? matrix4x : (transform.localToWorldMatrix * bindposes[i]));
        to.Add(new Vector4(matrix4x2.m00, matrix4x2.m01, matrix4x2.m02, matrix4x2.m03));
        to.Add(new Vector4(matrix4x2.m10, matrix4x2.m11, matrix4x2.m12, matrix4x2.m13));
        to.Add(new Vector4(matrix4x2.m20, matrix4x2.m21, matrix4x2.m22, matrix4x2.m23));
    }
}
    public override Bounds localBounds
{
    get
    {
        Bounds? bounds = box;
        if (!bounds.HasValue)
        {
            if (!(m != null))
            {
                return default;
            }
            return m.bounds;
        }
        return bounds.GetValueOrDefault();
    }
    set
    {
        box = value;
    }
} public override Bounds bounds
{
    get
    {
        if (m == null)
        {
            return new Bounds(base.transform.position, Vector3.zero);
        }
        if (!m.isSkinned)
        {
            return m.bounds.Transformed(base.transform.localToWorldMatrix);
        }
        Bounds? bounds = box;
        if (bounds.HasValue)
        {
            return bounds.GetValueOrDefault().Transformed((rootBone != null) ? rootBone.localToWorldMatrix : base.transform.localToWorldMatrix);
        }
        Bounds[] boneBounds = m.BoneBounds;
        Vector3 vector = Vector3.one * float.MaxValue;
        Vector3 vector2 = -vector;
        bool flag = false;
        for (int i = 0; i < boneBounds.Length && i < bones.Length; i++)
        {
            if (!(boneBounds[i].extents.x < 0f))
            {
                Transform transform = bones[i];
                if ((object)transform != null && !transform.destroyed)
                {
                    Bounds bounds2 = boneBounds[i].Transformed(transform.localToWorldMatrix);
                    vector = Vector3.Min(vector, bounds2.min);
                    vector2 = Vector3.Max(vector2, bounds2.max);
                    flag = true;
                }
            }
        }
        if (!flag)
        {
            return m.bounds.Transformed(base.transform.localToWorldMatrix);
        }
        Bounds result = default;
        result.SetMinMax(vector, vector2);
        return result;
    }
}
    /// Copies the mesh as it looks now into another mesh, in this object's space.
    public void BakeMesh(Mesh mesh) { var s = DrawMesh; if (s == null) return; var v = s.rawVertices; var n = s.rawNormals; var o = new Vector3[v.Length]; var q = new Vector3[n.Length]; if (!s.isSkinned) { o = (Vector3[])v.Clone(); q = (Vector3[])n.Clone(); } else { var inv = transform.worldToLocalMatrix; var mt = s.rawBindposes.Select((b, i) => i < bones.Length && bones[i] is { destroyed: false } t ? inv * t.localToWorldMatrix * b : Matrix4x4.identity).ToArray(); var w = s.rawBoneWeights; for (int i = 0; i < v.Length; i++) { var k = w[i]; o[i] = mt[k.boneIndex0].MultiplyPoint3x4(v[i]) * k.weight0 + mt[k.boneIndex1].MultiplyPoint3x4(v[i]) * k.weight1 + mt[k.boneIndex2].MultiplyPoint3x4(v[i]) * k.weight2 + mt[k.boneIndex3].MultiplyPoint3x4(v[i]) * k.weight3; if (i < q.Length) q[i] = (mt[k.boneIndex0].MultiplyVector(n[i]) * k.weight0 + mt[k.boneIndex1].MultiplyVector(n[i]) * k.weight1 + mt[k.boneIndex2].MultiplyVector(n[i]) * k.weight2 + mt[k.boneIndex3].MultiplyVector(n[i]) * k.weight3).normalized; } } mesh.Clear(); mesh.rawVertices = o; mesh.rawNormals = q; mesh.rawUv = s.rawUv; mesh.subMeshCount = s.subMeshCount; for (int i = 0; i < s.subMeshCount; i++) mesh.SetTriangles(s.RawTriangles(i), i); }
}
 public enum LightType
{
    Spot,
    Directional,
    Point,
    Rectangle,
    Disc
} public enum LightShadows { None, Hard, Soft }
public sealed partial class Light : Behaviour { [Show] public LightType type { get; set; } = LightType.Point; [Show] public Color color { get; set; } = Color.white; [Show, Min(0)] public float intensity { get; set; } = 1; [Show, Min(0)] public float range { get; set; } = 10; [Show, Range(1, 179)] public float spotAngle { get; set; } = 30; [Show, Range(0, 179)] public float innerSpotAngle { get; set; } = 21; [Show] public LightShadows shadows { get; set; } [Show, Range(0, 1)] public float shadowStrength { get; set; } = 1; [Show] public LightmapBakeType lightmapBakeType { get; set; } = LightmapBakeType.Mixed; [Show, Min(0), Tooltip("Size of the lamp when baking, or degrees for a sun: bigger is softer")] public float bakedShadowRadius { get; set; } [Show, Tooltip("A picture the light shines through")] public Texture2D cookie { get; set; } [Show, Min(.01f), Tooltip("Metres one picture covers, for a sun")] public float cookieSize { get; set; } = 10; [Show] public bool drawHalo { get; set; } [Show, Min(0)] public float haloSize { get; set; } = .5f; internal bool Live
{
    get
    {
        if (type >= LightType.Rectangle || lightmapBakeType == LightmapBakeType.Baked)
        {
            return !RenderPipeline.baked;
        }
        return true;
    }
} public static IReadOnlyList<Light> Lamps => all; internal static readonly List<Light> all = new(); internal override void Enter() => all.Add(this); internal override void Leave() => all.Remove(this); 
    [Show]
    [Min(0.01f)]
    [Tooltip("Width and height of an area light, which only shows when baked")]
    public Vector2 areaSize { get; set; } = new Vector2(1f, 1f);

    [Show]
    [Range(0f, 2f)]
    public float shadowBias { get; set; } = 0.05f;

    [Show]
    [Range(0f, 3f)]
    public float shadowNormalBias { get; set; } = 0.4f;

    [Show]
    [Range(0.1f, 10f)]
    public float shadowNearPlane { get; set; } = 0.2f;

    [Show]
    public LayerMask cullingMask { get; set; } = -1;

    [Show]
    [Tooltip("Lights only renderers that share a layer with it")]
    public uint renderingLayerMask { get; set; } = uint.MaxValue;

    [Show]
    [Tooltip("Colours the light by its warmth")]
    public bool useColorTemperature { get; set; }

    [Show]
    [Range(1500f, 20000f)]
    [Tooltip("Candle 1900, bulb 2700, noon 5500, shade 7500")]
    public float colorTemperature { get; set; } = 6570f;

    [Show]
    [Range(0f, 8f)]
    [Tooltip("How strong the light it throws back from surfaces is, when baking")]
    public float bounceIntensity { get; set; } = 1f;

    [Show]
    [Tooltip("Force Pixel keeps this lamp when there are more lamps than can be drawn")]
    public LightRenderMode renderMode { get; set; }

    public float shadowRadius
    {
        get
        {
            if (type != LightType.Directional)
            {
                return bakedShadowRadius;
            }
            return 0f;
        }
        set
        {
            bakedShadowRadius = value;
        }
    }

    public float shadowAngle
    {
        get
        {
            if (type != LightType.Directional)
            {
                return 0f;
            }
            return bakedShadowRadius;
        }
        set
        {
            bakedShadowRadius = value;
        }
    }

    internal Color Shine
    {
        get
        {
            if (!useColorTemperature)
            {
                return color.linear;
            }
            return color.linear * Mathf.CorrelatedColorTemperatureToRGB(colorTemperature);
        }
    }

    public static Light[] GetLights(LightType t, int layer)
    {
        return all.Where((Light l) => l.type == t && ((int)l.cullingMask & (1 << layer)) != 0).ToArray();
    }
}
public enum CameraClearFlags { Skybox = 1, SolidColor = 2, Depth = 3, Nothing = 4, [HideInInspector] Color = 2 }
public sealed partial class Camera : Behaviour { [Show] public CameraClearFlags clearFlags { get; set; } = CameraClearFlags.Skybox; [Show] public Color backgroundColor { get; set; } = new(.19f, .3f, .47f, 0); [Show] public LayerMask cullingMask { get; set; } = -1; [Show] public bool orthographic { get; set; } [Show, Min(.01f)] public float orthographicSize { get; set; } = 5; [Show, Range(1, 179)] public float fieldOfView { get; set; } = 60; [Show, Min(.01f)] public float nearClipPlane { get; set; } = .3f; [Show, Min(.02f)] public float farClipPlane { get; set; } = 1000; [Show] public Rect rect { get; set; } = new(0, 0, 1, 1); [Show] public float depth { get; set; } = -1; [Show] public bool renderPostProcessing { get; set; } = true; [Show, Tooltip("Leaves out what is hidden behind big static things")] public bool useOcclusionCulling { get; set; } = true; [Show] public AntialiasingMode antialiasing { get; set; } public RenderTexture targetTexture;
    [Show, Tooltip("Off: this camera draws without any shadows")] public bool renderShadows { get; set; } = true; /// Tiny noise against stripes in soft gradients. The last step of the picture always adds it here, as it costs next to nothing.
    public bool dithering { get; set; } = true; [Show, Tooltip("Only effects (Volume) on these layers reach this camera")] public LayerMask volumeLayerMask { get; set; } = -1; [Show, Tooltip("The place that decides which local effects are near. Empty means the camera itself")] public Transform volumeTrigger { get; set; }
    [Show, Tooltip("Base draws the picture. Overlay draws over a base camera that has it in its stack")] public Rendering.Universal.CameraRenderType renderType { get; set; } [Show, ShowIf("renderType", Rendering.Universal.CameraRenderType.Base), InspectorName("Stack"), Tooltip("Cameras that draw over this one, the lowest first")] public List<Camera> stack { get; set; } = new(); /// What this camera begins with: one that draws over another keeps the picture and starts with fresh depth.
    internal CameraClearFlags Begins => renderType == Rendering.Universal.CameraRenderType.Overlay ? CameraClearFlags.Depth : clearFlags;
    internal static readonly List<Camera> all = new(); internal override void Enter() => all.Add(this); internal override void Leave() => all.Remove(this); public static Camera main => all.Find(c => c.tag == "MainCamera"); public static Camera[] allCameras => all.ToArray(); float forced; public float aspect { get => forced > 0 ? forced : pixelRect.width / Mathf.Max(1, pixelRect.height); set => forced = value; } public void ResetAspect() => forced = 0; public Rect pixelRect { get { float w = targetTexture?.width ?? Screen.width, h = targetTexture?.height ?? Screen.height; return new(rect.x * w, rect.y * h, rect.width * w, rect.height * h); } set { float w = Math.Max(1, targetTexture?.width ?? Screen.width), h = Math.Max(1, targetTexture?.height ?? Screen.height); rect = new(value.x / w, value.y / h, value.width / w, value.height / h); } } public int pixelWidth => (int)pixelRect.width; public int pixelHeight => (int)pixelRect.height;
    public Matrix4x4 worldToCameraMatrix
{
    get
    {
        return ownView ?? View(transform);
    }
    set
    {
        ownView = value;
    }
} internal static Matrix4x4 View(Transform t) => Matrix4x4.Scale(new(1, 1, -1)) * Matrix4x4.TRS(t.position, t.rotation, Vector3.one).inverse; public Matrix4x4 projectionMatrix
{
    get
    {
        return ownProj ?? Lens;
    }
    set
    {
        ownProj = value;
    }
}
    public Vector3 WorldToViewportPoint(Vector3 position) { var c = projectionMatrix * worldToCameraMatrix * new Vector4(position.x, position.y, position.z, 1); float z = -worldToCameraMatrix.MultiplyPoint3x4(position).z; return new(c.x / c.w * .5f + .5f, c.y / c.w * .5f + .5f, z); } public Vector3 WorldToScreenPoint(Vector3 position) { var v = WorldToViewportPoint(position); var r = pixelRect; return new(r.x + v.x * r.width, r.y + v.y * r.height, v.z); } public Ray ViewportPointToRay(Vector3 pos) { var i = (projectionMatrix * worldToCameraMatrix).inverse; Vector3 a = i.MultiplyPoint(new(pos.x * 2 - 1, pos.y * 2 - 1, -1)), b = i.MultiplyPoint(new(pos.x * 2 - 1, pos.y * 2 - 1, 1)); return new(a, b - a); } public Ray ScreenPointToRay(Vector3 pos) { var r = pixelRect; return ViewportPointToRay(new((pos.x - r.x) / r.width, (pos.y - r.y) / r.height, 0)); } public Vector3 ViewportToWorldPoint(Vector3 position) { var r = ViewportPointToRay(position); return r.GetPoint((position.z - nearClipPlane) / Mathf.Max(1E-5f, Vector3.Dot(r.direction, transform.forward))); } public Vector3 ScreenToWorldPoint(Vector3 position) { var r = pixelRect; return ViewportToWorldPoint(new((position.x - r.x) / r.width, (position.y - r.y) / r.height, position.z)); } public Vector3 ScreenToViewportPoint(Vector3 position) => new((position.x - pixelRect.x) / pixelRect.width, (position.y - pixelRect.y) / pixelRect.height, position.z); 
    internal List<(CameraEvent at, CommandBuffer b)> buffers;

    private Matrix4x4? ownProj;

    private Matrix4x4? ownView;

    internal Matrix4x4? ownCull;

    private float[] layerFar;

    private Vector3 was;

    private Vector3 speed;

    private int wasAt = -1;

    public static CameraCallback onPreCull;

    public static CameraCallback onPreRender;

    public static CameraCallback onPostRender;

    private Shader instead;

    private Dictionary<Material, Material> twins;

    public int commandBufferCount => buffers?.Count ?? 0;

    public Matrix4x4 cameraToWorldMatrix => worldToCameraMatrix.inverse;

    public Matrix4x4 nonJitteredProjectionMatrix => projectionMatrix;

    private Matrix4x4 Lens
    {
        get
        {
            if (orthographic || !usePhysicalProperties)
            {
                if (!orthographic)
                {
                    return Matrix4x4.Perspective(fieldOfView, aspect, nearClipPlane, farClipPlane);
                }
                return Matrix4x4.Ortho((0f - orthographicSize) * aspect, orthographicSize * aspect, 0f - orthographicSize, orthographicSize, nearClipPlane, farClipPlane);
            }
            return Film();
        }
    }

    [Show]
    [Tooltip("Sets the view by a lens and a film size, as on a real camera")]
    public bool usePhysicalProperties { get; set; }

    [Show]
    [Min(1f)]
    [Tooltip("Millimetres")]
    public float focalLength { get; set; } = 50f;

    [Show]
    [Tooltip("Millimetres")]
    public Vector2 sensorSize { get; set; } = new Vector2(36f, 24f);

    [Show]
    [Tooltip("Moves the picture sideways without turning the camera")]
    public Vector2 lensShift { get; set; }

    [Show]
    [Tooltip("Which side of the film fills the screen")]
    public GateFitMode gateFit { get; set; } = GateFitMode.Horizontal;

    [Show]
    [Tooltip("Smooth edges for this camera")]
    public bool allowMSAA { get; set; } = true;

    [Show]
    [Tooltip("What decides which see-through thing is in front. A custom axis of (0, 1, 0) sorts a 2D game seen from above by height on the screen")]
    public TransparencySortMode transparencySortMode { get; set; }

    [Show]
    public Vector3 transparencySortAxis { get; set; } = Vector3.forward;

    public LayerMask eventMask { get; set; } = -1;

    public DepthTextureMode depthTextureMode { get; set; }

    public Matrix4x4 cullingMatrix
    {
        get
        {
            return ownCull ?? (projectionMatrix * worldToCameraMatrix);
        }
        set
        {
            ownCull = value;
        }
    }

    public float[] layerCullDistances
    {
        get
        {
            if (layerFar == null)
            {
                return new float[32];
            }
            return (float[])layerFar.Clone();
        }
        set
        {
            if (value.Length != 32)
            {
                throw new ArgumentException("There must be 32 distances");
            }
            layerFar = (value.Any((float x) => x > 0f) ? ((float[])value.Clone()) : null);
        }
    }

    public bool layerCullSpherical { get; set; }

    public int scaledPixelWidth => (int)((float)pixelWidth * ((targetTexture == null) ? QualitySettings.renderScale : 1f));

    public int scaledPixelHeight => (int)((float)pixelHeight * ((targetTexture == null) ? QualitySettings.renderScale : 1f));

    public Scene scene { get; set; }

    public CameraType cameraType { get; set; } = CameraType.Game;

    public Vector3 velocity => speed;

    public static int allCamerasCount => all.Count;

    public static Camera current { get; internal set; }

    internal bool Replaces => instead != null;

    public void AddCommandBuffer(CameraEvent evt, CommandBuffer buffer)
    {
        (buffers ?? (buffers = new List<(CameraEvent, CommandBuffer)>())).Add((evt, buffer));
    }

    public void RemoveCommandBuffer(CameraEvent evt, CommandBuffer buffer)
    {
        buffers?.RemoveAll(((CameraEvent at, CommandBuffer b) x) => x.at == evt && x.b == buffer);
    }

    public void RemoveCommandBuffers(CameraEvent evt)
    {
        buffers?.RemoveAll(((CameraEvent at, CommandBuffer b) x) => x.at == evt);
    }

    public void RemoveAllCommandBuffers()
    {
        buffers = null;
    }

    public CommandBuffer[] GetCommandBuffers(CameraEvent evt)
    {
        return buffers?.Where(((CameraEvent at, CommandBuffer b) x) => x.at == evt).Select(((CameraEvent at, CommandBuffer b) x) => x.b).ToArray() ?? Array.Empty<CommandBuffer>();
    }

    public void CopyFrom(Camera other)
    {
        clearFlags = other.clearFlags;
        backgroundColor = other.backgroundColor;
        cullingMask = other.cullingMask;
        orthographic = other.orthographic;
        orthographicSize = other.orthographicSize;
        fieldOfView = other.fieldOfView;
        nearClipPlane = other.nearClipPlane;
        farClipPlane = other.farClipPlane;
        rect = other.rect;
        depth = other.depth;
        renderPostProcessing = other.renderPostProcessing;
        useOcclusionCulling = other.useOcclusionCulling;
        antialiasing = other.antialiasing; renderShadows = other.renderShadows; dithering = other.dithering; volumeLayerMask = other.volumeLayerMask; volumeTrigger = other.volumeTrigger; renderType = other.renderType;
        targetTexture = other.targetTexture;
        forced = other.forced;
        ownProj = other.ownProj;
        ownView = other.ownView;
        transform.SetPositionAndRotation(other.transform.position, other.transform.rotation);
    }

    public bool RenderToCubemap(Cubemap cubemap, int faceMask = 63)
    {
        if (GL.epoch == 0 || cubemap == null)
        {
            return false;
        }
        (Vector3, Vector3)[] array = new (Vector3, Vector3)[6]
        {
            (Vector3.right, Vector3.up),
            (Vector3.left, Vector3.up),
            (Vector3.up, Vector3.back),
            (Vector3.down, Vector3.forward),
            (Vector3.forward, Vector3.up),
            (Vector3.back, Vector3.up)
        };
        for (int i = 0; i < 6; i++)
        {
            if ((faceMask & (1 << i)) != 0)
            {
                Quaternion quaternion = Quaternion.LookRotation(array[i].Item1, array[i].Item2);
                RenderPipeline.View v = RenderPipeline.From(this);
                v.view = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(transform.position, quaternion, Vector3.one).inverse;
                v.proj = Matrix4x4.Perspective(90f, 1f, nearClipPlane, farClipPlane);
                v.forward = quaternion * Vector3.forward;
                v.ortho = false;
                v.noPost = true;
                v.cam = null;
                cubemap.face[i] = new Texture2D(cubemap.width, cubemap.width, RenderPipeline.Snap(in v, cubemap.width, cubemap.width))
                {
                    wrapMode = TextureWrapMode.Clamp
                };
            }
        }
        cubemap.Apply();
        return true;
    }

    public void ResetProjectionMatrix()
    {
        ownProj = null;
    }

    public void ResetWorldToCameraMatrix()
    {
        ownView = null;
    }

    public void ResetCullingMatrix()
    {
        ownCull = null;
    }

    internal bool Beyond(int layer, in Bounds b)
    {
        if (layerFar == null || layerFar[layer] <= 0f)
        {
            return false;
        }
        float num = layerFar[layer];
        if (layerCullSpherical)
        {
            return b.SqrDistance(transform.position) > num * num;
        }
        return Vector3.Dot(b.center - transform.position, transform.forward) - b.extents.magnitude > num;
    }

    internal Matrix4x4 Film()
    {
        float num = aspect;
        float num2 = sensorSize.x / Mathf.Max(0.01f, sensorSize.y);
        float num3 = sensorSize.y / (2f * Mathf.Max(0.1f, focalLength));
        float num4 = num3 * num2;
        bool flag = gateFit switch
        {
            GateFitMode.Horizontal => true, 
            GateFitMode.Vertical => false, 
            GateFitMode.Fill => num > num2, 
            GateFitMode.Overscan => num < num2, 
            _ => false, 
        };
        float num5;
        float num6;
        if (gateFit == GateFitMode.None)
        {
            num5 = num3;
            num6 = num4;
        }
        else if (flag)
        {
            num6 = num4;
            num5 = num4 / num;
        }
        else
        {
            num5 = num3;
            num6 = num3 * num;
        }
        float num7 = nearClipPlane;
        Vector2 vector = new Vector2(lensShift.x * 2f * num6, lensShift.y * 2f * num5);
        return Matrix4x4.Frustum((0f - num6 + vector.x) * num7, (num6 + vector.x) * num7, (0f - num5 + vector.y) * num7, (num5 + vector.y) * num7, num7, farClipPlane);
    }

    public float GetGateFittedFieldOfView()
    {
        if (!usePhysicalProperties)
        {
            return fieldOfView;
        }
        return 2f * MathF.Atan(1f / Film().m11) * (180f / (float)Math.PI);
    }

    public static float FocalLengthToFieldOfView(float focalLength, float sensorSize)
    {
        return 2f * MathF.Atan(sensorSize / (2f * focalLength)) * (180f / (float)Math.PI);
    }

    public static float FieldOfViewToFocalLength(float fieldOfView, float sensorSize)
    {
        return sensorSize / (2f * MathF.Tan(fieldOfView * 0.5f * ((float)Math.PI / 180f)));
    }

    public static float HorizontalToVerticalFieldOfView(float horizontalFieldOfView, float aspectRatio)
    {
        return 2f * MathF.Atan(MathF.Tan(horizontalFieldOfView * 0.5f * ((float)Math.PI / 180f)) / aspectRatio) * (180f / (float)Math.PI);
    }

    public static float VerticalToHorizontalFieldOfView(float verticalFieldOfView, float aspectRatio)
    {
        return 2f * MathF.Atan(MathF.Tan(verticalFieldOfView * 0.5f * ((float)Math.PI / 180f)) * aspectRatio) * (180f / (float)Math.PI);
    }

    public void CalculateFrustumCorners(Rect viewport, float z, MonoOrStereoscopicEye eye, Vector3[] outCorners)
    {
        Matrix4x4 i = projectionMatrix.inverse;
        outCorners[0] = P(viewport.xMin, viewport.yMin);
        outCorners[1] = P(viewport.xMin, viewport.yMax);
        outCorners[2] = P(viewport.xMax, viewport.yMax);
        outCorners[3] = P(viewport.xMax, viewport.yMin);
        Vector3 P(float x, float y)
        {
            Vector3 vector = i.MultiplyPoint(new Vector3(x * 2f - 1f, y * 2f - 1f, 0.5f));
            vector.z = 0f - vector.z;
            if (!orthographic)
            {
                return vector * (z / vector.z);
            }
            return new Vector3(vector.x, vector.y, z);
        }
    }

    public Matrix4x4 CalculateObliqueMatrix(Vector4 clipPlane)
    {
        Matrix4x4 result = projectionMatrix;
        Vector4 b = result.inverse * new Vector4(MathF.Sign(clipPlane.x), MathF.Sign(clipPlane.y), 1f, 1f);
        Vector4 vector = clipPlane * (2f / Vector4.Dot(clipPlane, b));
        result.m20 = vector.x - result.m30;
        result.m21 = vector.y - result.m31;
        result.m22 = vector.z - result.m32;
        result.m23 = vector.w - result.m33;
        return result;
    }

    public Vector3 ViewportToScreenPoint(Vector3 position)
    {
        return new Vector3(pixelRect.x + position.x * pixelRect.width, pixelRect.y + position.y * pixelRect.height, position.z);
    }

    internal void Moved()
    {
        if (Time.frameCount != wasAt)
        {
            Vector3 position = transform.position;
            speed = ((wasAt < 0 || Time.deltaTime <= 0f) ? default(Vector3) : ((position - was) / Time.deltaTime));
            was = position;
            wasAt = Time.frameCount;
        }
    }

    public static int GetAllCameras(Camera[] cameras)
    {
        int num = Math.Min(cameras.Length, all.Count);
        all.CopyTo(0, cameras, 0, num);
        return num;
    }

    public void SetReplacementShader(Shader shader, string replacementTag = "")
    {
        instead = shader;
        twins = null;
    }

    public void ResetReplacementShader()
    {
        instead = null;
        twins = null;
    }

    internal Material Instead(Material m)
    {
        if (twins == null)
        {
            twins = new Dictionary<Material, Material>();
        }
        twins.TryGetValue(m, out var value);
        value = m.Twin(value);
        value.customShader = instead;
        twins[m] = value;
        return value;
    }

    public void RenderWithShader(Shader shader, string replacementTag)
    {
        Shader s2 = instead;
        SetReplacementShader(shader);
        Render();
        SetReplacementShader(s2);
    }

    public void Render()
    {
        if (forPreview) return;
        if (GL.epoch == 0)
        {
            return;
        }
        if (targetTexture == null)
        {
            if (!RenderPipeline.again.Contains(this))
            {
                RenderPipeline.again.Add(this);
            }
            return;
        }
        Rect rect = pixelRect;
        var (into, spare) = targetTexture.ForCamera(this); int fbo = into.Fbo();
        if (Runtime.isPlaying)
        {
            RenderPipeline.Before(this);
        }
        RenderPipeline.Render(RenderPipeline.From(this), SceneManager.current?.render ?? new SceneRender(), fbo, (int)rect.x, (int)rect.y, Math.Max(1, (int)rect.width), Math.Max(1, (int)rect.height));
        if (Runtime.isPlaying)
        {
            RenderPipeline.After(this);
        }
        if (spare != null) { RenderPipeline.Copy(spare, targetTexture, null, new Vector4(1, 1, 0)); RenderTexture.ReleaseTemporary(spare); }
        GL.BindFbo(0);
    }

    public enum MonoOrStereoscopicEye
    {
        Left,
        Right,
        Mono
    }

    public delegate void CameraCallback(Camera c);
}
