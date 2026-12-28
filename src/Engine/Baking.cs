using System.IO.Compression; using System.Runtime.InteropServices; using System.Text; using System; using System.Collections.Generic; using System.Linq; using System.Runtime.CompilerServices; using System.Threading; using System.Threading.Tasks;
namespace Star3D;
/// How a lamp takes part in baking: Mixed keeps its direct light live and bakes what bounces, Baked goes wholly into the pictures.
public enum LightmapBakeType { Realtime = 4, Baked = 2, Mixed = 1 }
[Serializable] public sealed class BakeSettings { [Tooltip("Light points for each metre of surface"), Range(1, 60)] public float texelsPerUnit = 12; [Tooltip("Pixels of one side of a picture")] public int maxPicture = 1024; [Range(8, 2048)] public int samples = 128; [Range(0, 8)] public int bounces = 3; [Range(0, 5)] public float indirectIntensity = 1; [Tooltip("Keeps which way the light comes from, so bumps show")] public bool directional = true; public bool denoise = true; public bool ambientOcclusion; [Min(.01f)] public float occlusionDistance = 1; }
/// Points where the light is measured, for things that move.
public sealed class LightProbeGroup : Component { [Show] public List<Vector3> positions { get; set; } = new(); public Vector3[] probePositions { get => positions.ToArray(); set => positions = value.ToList(); } public static int Count => all.Count; public static int Points => all.Sum(g => g.positions.Count); internal static readonly List<LightProbeGroup> all = new(); internal override void Enter() => all.Add(this); internal override void Leave() => all.Remove(this); internal override void Added() { if (positions.Count == 0) Fill(new(Vector3.up * 1.5f, new(8, 3, 8)), 4); }
    /// Lays a regular grid of points in this box, given in the object's own space.
    public void Fill(Bounds b, float step) { positions.Clear(); int N(float s) => Mathf.Clamp(Mathf.RoundToInt(s / Mathf.Max(.05f, step)) + 1, 2, 64); int x = N(b.size.x), y = N(b.size.y), z = N(b.size.z); for (int j = 0; j < y; j++) for (int k = 0; k < z; k++) for (int i = 0; i < x; i++) positions.Add(b.min + new Vector3(b.size.x * i / (x - 1), b.size.y * j / (y - 1), b.size.z * k / (z - 1))); } }
/// The way a mesh is laid flat, so that every spot of it has a place of its own in a light picture.
sealed class Layout2 { public int verts, tris; public int[] src; public int[][] subs; public Vector2[] uv; public int w, h; readonly Dictionary<Mesh, (int stamp, Mesh m)> made = new();
    internal Mesh Apply(Mesh m) { if (made.TryGetValue(m, out var x) && x.stamp == m.Stamp) return x.m; if (m.vertexCount != verts || Enumerable.Range(0, m.subMeshCount).Sum(m.TriangleCount) != tris || m.subMeshCount != subs.Length) return null; T[] Re<T>(T[] a) { if (a.Length != verts) return []; var o = new T[src.Length]; for (int i = 0; i < o.Length; i++) o[i] = a[src[i]]; return o; } if (m.rawNormals.Length != m.vertexCount) m.RecalculateNormals(); if (m.rawTangents.Length != m.vertexCount) m.RecalculateTangents(); var r = new Mesh { name = m.name }; r.rawVertices = Re(m.rawVertices); r.rawNormals = Re(m.rawNormals); r.rawUv = Re(m.rawUv); r.rawTangents = Re(m.rawTangents); r.rawColors = Re(m.rawColors); r.rawUv2 = uv; for (int s = 0; s < subs.Length; s++) r.SetTriangles(subs[s], s); r.bounds = m.bounds; made[m] = (m.Stamp, r); return r; }
    /// Cuts a mesh into nearly flat pieces and packs them. Sizes are in light points.
    
    /// Lays boxes on shelves, tallest first. A width of 0 looks for a square.
    internal static (int x, int y)[] Pack(List<(int w, int h)> l, int width, out int w, out int h) { if (width == 0) width = Math.Max(l.Max(q => q.w), (int)MathF.Ceiling(MathF.Sqrt(l.Sum(q => (float)q.w * q.h)) * 1.05f)); var o = new (int, int)[l.Count]; int x = 0, y = 0, row = 0; w = 0; foreach (int i in Enumerable.Range(0, l.Count).OrderByDescending(i => l[i].h).ThenByDescending(i => l[i].w)) { if (x > 0 && x + l[i].w > width) { x = 0; y += row; row = 0; } o[i] = (x, y); x += l[i].w; row = Math.Max(row, l[i].h); w = Math.Max(w, x); } h = y + row; return o; } 
    internal static (Vector3[] v, Vector3[] n, Vector2[] uv, Vector2[] uv2, int[][] subs)? Flat(Mesh m, float angle = 88f, int margin = 4)
    {
        try
        {
            Layout2 l = Make(m, Vector3.one, 420f / Mathf.Max(1E-06f, m.bounds.size.magnitude), MathF.Cos(Mathf.Clamp(angle, 1f, 89f) * ((float)Math.PI / 180f)), Math.Clamp(margin, 1, 64));
            float num = Math.Max(1, Math.Max(l.w, l.h));
            for (int i = 0; i < l.uv.Length; i++)
            {
                l.uv[i] /= num;
            }
            if (l.src.Length > 400000)
            {
                return null;
            }
            return (P<Vector3>(m.rawVertices), P<Vector3>(m.rawNormals), P<Vector2>(m.rawUv), l.uv, l.subs);
            T[] P<T>(T[] a)
            {
                if (a.Length != 0)
                {
                    return l.src.Select((int num2) => a[num2]).ToArray();
                }
                return a;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("No second picture places could be made: " + ex.Message);
            return null;
        }
    }

    internal static Layout2 Make(Mesh m, Vector3 scale, float density, float cos = -1f, int gap = 4)
    {
        float num = ((cos < 0f) ? 0.66f : MathF.Max(cos, 0.1f));
        float num2 = ((cos < 0f) ? 0.75f : cos);
        Vector3[] v = m.rawVertices.Select((Vector3 p) => Vector3.Scale(p, scale)).ToArray();
        int subMeshCount = m.subMeshCount;
        List<(int, int, int, int)> list = new List<(int, int, int, int)>();
        for (int num3 = 0; num3 < subMeshCount; num3++)
        {
            int[] triangles = m.RawTriangles(num3);
            for (int num4 = 0; num4 + 2 < triangles.Length; num4 += 3)
            {
                list.Add((triangles[num4], triangles[num4 + 1], triangles[num4 + 2], num3));
            }
        }
        int count = list.Count;
        if (count == 0)
        {
            return null;
        }
        int[] array = new int[v.Length];
        float num5 = 1f / Mathf.Max(1E-06f, Vector3.Scale(m.bounds.size, new Vector3(MathF.Abs(scale.x), MathF.Abs(scale.y), MathF.Abs(scale.z))).magnitude * 2E-05f);
        Dictionary<(int, int, int), int> dictionary = new Dictionary<(int, int, int), int>();
        for (int num6 = 0; num6 < v.Length; num6++)
        {
            (int, int, int) key = ((int)MathF.Round(v[num6].x * num5), (int)MathF.Round(v[num6].y * num5), (int)MathF.Round(v[num6].z * num5));
            if (!dictionary.TryGetValue(key, out array[num6]))
            {
                dictionary[key] = (array[num6] = num6);
            }
        }
        float num7 = ((!(scale.x * scale.y * scale.z < 0f)) ? 1 : (-1));
        Vector3[] array2 = new Vector3[count];
        float[] area = new float[count];
        for (int num8 = 0; num8 < count; num8++)
        {
            Vector3 vector = Vector3.Cross(v[list[num8].Item2] - v[list[num8].Item1], v[list[num8].Item3] - v[list[num8].Item1]) * num7;
            area[num8] = vector.magnitude;
            array2[num8] = ((area[num8] > 0f) ? (vector / area[num8]) : Vector3.up);
        }
        Dictionary<long, (int, int)> dictionary2 = new Dictionary<long, (int, int)>();
        for (int num9 = 0; num9 < count; num9++)
        {
            (int, int)[] array3 = new (int, int)[3]
            {
                (list[num9].Item1, list[num9].Item2),
                (list[num9].Item2, list[num9].Item3),
                (list[num9].Item3, list[num9].Item1)
            };
            for (int num10 = 0; num10 < array3.Length; num10++)
            {
                (int, int) tuple = array3[num10];
                int item = tuple.Item1;
                int item2 = tuple.Item2;
                long key2 = E(array[item], array[item2]);
                dictionary2[key2] = (dictionary2.TryGetValue(key2, out var value) ? (value.Item1, (value.Item2 < 0) ? num9 : value.Item2) : (num9, -1));
            }
        }
        int[] array4 = new int[count];
        Array.Fill(array4, -1);
        List<(List<int>, Vector3)> list2 = new List<(List<int>, Vector3)>();
        int[] array5 = (from i in Enumerable.Range(0, count)
            orderby area[i] descending
            select i).ToArray();
        Queue<int> queue = new Queue<int>();
        int[] array6 = array5;
        foreach (int num11 in array6)
        {
            if (array4[num11] >= 0)
            {
                continue;
            }
            int count2 = list2.Count;
            List<int> list3 = new List<int>();
            Vector3 vector2 = array2[num11];
            queue.Enqueue(num11);
            array4[num11] = count2;
            int result;
            while (queue.TryDequeue(out result))
            {
                list3.Add(result);
                (int, int)[] array3 = new (int, int)[3]
                {
                    (list[result].Item1, list[result].Item2),
                    (list[result].Item2, list[result].Item3),
                    (list[result].Item3, list[result].Item1)
                };
                for (int num12 = 0; num12 < array3.Length; num12++)
                {
                    (int, int) tuple2 = array3[num12];
                    int item3 = tuple2.Item1;
                    int item4 = tuple2.Item2;
                    (int, int) tuple3 = dictionary2[E(array[item3], array[item4])];
                    int num13;
                    if (tuple3.Item1 != result)
                    {
                        (num13, _) = tuple3;
                    }
                    else
                    {
                        num13 = tuple3.Item2;
                    }
                    int num14 = num13;
                    if (num14 >= 0 && array4[num14] < 0 && (area[num14] <= 0f || (Vector3.Dot(array2[num14], vector2) > num && Vector3.Dot(array2[num14], array2[result]) > num2)))
                    {
                        array4[num14] = count2;
                        queue.Enqueue(num14);
                    }
                }
            }
            list2.Add((list3, vector2));
        }
        Layout2 layout = new Layout2
        {
            verts = v.Length,
            tris = count
        };
        List<int> src = new List<int>();
        List<Vector2> uv = new List<Vector2>();
        List<int>[] array7 = (from _ in Enumerable.Range(0, subMeshCount)
            select new List<int>()).ToArray();
        List<(int, int, Vector2, int, int)> list4 = new List<(int, int, Vector2, int, int)>();
        Dictionary<int, int> map = new Dictionary<int, int>();
        foreach (var (list5, vector3) in list2)
        {
            map.Clear();
            int count3 = src.Count;
            Vector3 x = default;
            float num15 = 0f;
            foreach (int item7 in list5)
            {
                (int, int)[] array3 = new (int, int)[2]
                {
                    (list[item7].Item1, list[item7].Item2),
                    (list[item7].Item2, list[item7].Item3)
                };
                for (int num10 = 0; num10 < array3.Length; num10++)
                {
                    (int, int) tuple6 = array3[num10];
                    int item5 = tuple6.Item1;
                    int item6 = tuple6.Item2;
                    Vector3 vector4 = v[item6] - v[item5];
                    vector4 -= vector3 * Vector3.Dot(vector4, vector3);
                    if (vector4.sqrMagnitude > num15 * 1.001f)
                    {
                        num15 = vector4.sqrMagnitude;
                        x = vector4;
                    }
                }
            }
            (int, int, int, int) tuple7 = list[list5[0]];
            Vector3 vector5 = v[tuple7.Item2] - v[tuple7.Item1];
            Vector3 vector6 = v[tuple7.Item3] - v[tuple7.Item2];
            Vector3 vector7 = v[tuple7.Item1] - v[tuple7.Item3];
            if (D(vector5, vector6) < 0.01f)
            {
                x = vector5;
            }
            else if (D(vector6, vector7) < 0.01f)
            {
                x = vector6;
            }
            else if (D(vector7, vector5) < 0.01f)
            {
                x = vector7;
            }
            x -= vector3 * Vector3.Dot(x, vector3);
            x = ((x.sqrMagnitude > 0f) ? x.normalized : Vector3.Cross(vector3, (MathF.Abs(vector3.y) < 0.9f) ? Vector3.up : Vector3.right).normalized);
            Vector3 y = Vector3.Cross(vector3, x);
            Vector2 lo = Vector2.one * float.MaxValue;
            Vector2 hi = Vector2.one * float.MinValue;
            foreach (int item8 in list5)
            {
                (int, int, int, int) tuple8 = list[item8];
                array7[tuple8.Item4].AddRange(new int[3]
                {
                    K(tuple8.Item1),
                    K(tuple8.Item2),
                    K(tuple8.Item3)
                });
            }
            list4.Add((count3, src.Count, lo, (int)MathF.Ceiling(hi.x - lo.x - 0.01f) + gap, (int)MathF.Ceiling(hi.y - lo.y - 0.01f) + gap));
            int K(int i)
            {
                if (map.TryGetValue(i, out var value2))
                {
                    return value2;
                }
                value2 = (map[i] = src.Count);
                src.Add(i);
                Vector2 vector8 = new Vector2(Vector3.Dot(v[i], x), Vector3.Dot(v[i], y)) * density;
                uv.Add(vector8);
                lo = Vector2.Min(lo, vector8);
                hi = Vector2.Max(hi, vector8);
                return value2;
            }
        }
        (int, int)[] array8 = Pack(list4.Select(((int from, int to, Vector2 lo, int w, int h) q) => (w: q.w, h: q.h)).ToList(), 0, out layout.w, out layout.h);
        for (int num16 = 0; num16 < list4.Count; num16++)
        {
            (int, int, Vector2, int, int) tuple9 = list4[num16];
            var (num17, num18) = array8[num16];
            var (num19, _, _, _, _) = tuple9;
            for (; num19 < tuple9.Item2; num19++)
            {
                uv[num19] = uv[num19] - tuple9.Item3 + new Vector2((float)num17 + (float)gap * 0.5f, (float)num18 + (float)gap * 0.5f);
            }
        }
        layout.src = src.ToArray();
        layout.uv = uv.ToArray();
        layout.subs = array7.Select((List<int> s) => s.ToArray()).ToArray();
        return layout;
        static float D(Vector3 p, Vector3 q)
        {
            return MathF.Abs(Vector3.Dot(p.normalized, q.normalized));
        }
        static long E(int a, int b)
        {
            if (a >= b)
            {
                return ((long)b << 32) | (uint)a;
            }
            return ((long)a << 32) | (uint)b;
        }
    }
}
/// Baked light of one scene: pictures for things that stay and measured points for things that move.
public sealed partial class LightingData : Asset {
    internal sealed class Entry { public string key; public int layout, map; public int x, y; public bool land; public int side; } internal sealed partial class Picture : Texture { public int w, h; public uint[] px; int id, epoch; public override int width => w; public override int height => h; internal override unsafe int Handle() { if (epoch == GL.epoch) return id; epoch = GL.epoch; id = GL.NewTexture(); GL.BindTexture(0, id); GL.TexImage(0, 0x8C3A, w, h, 0x1907, 0x8C3B, MemoryMarshal.AsBytes<uint>(px)); GL.TexParam(0x2801, 0x2601); GL.TexParam(0x2800, 0x2601); GL.TexParam(0x2802, 0x812F); GL.TexParam(0x2803, 0x812F); return id; } }
    internal bool directional; internal int size; internal readonly List<Picture> maps = new(); internal readonly List<Layout2> layouts = new(); internal readonly List<Entry> entries = new(); internal Vector3[] points = []; internal Vector4[][] sh = []; internal Dictionary<string, Entry> byKey; public string Dimensions => maps.Count == 0 ? "" : $"{maps[0].w} x {size}"; public long bytes => maps.Sum(m => (long)m.px.Length * 4) + sh.Length * 156L; /// The average light at a place.
    public Color Colour(Vector3 p) { var s = At(p); return s == null ? Color.gray : new Color(s[0].x * .28f, s[0].y * .28f, s[0].z * .28f).gamma with { a = 1 }; } public int pictureCount => maps.Count; public int probeCount => points.Length; public int renderers => entries.Count; public string bakedAt { get; internal set; } = "";
    internal static uint Encode(float r, float g, float b) { static uint F(float v, int m) { if (!(v > 0)) return 0; v = MathF.Min(v, 60000); int e = (int)MathF.Floor(MathF.Log2(v)); if (e < -14) return (uint)MathF.Min((1 << m) - 1, MathF.Round(v * MathF.Pow(2, 14) * (1 << m))); uint q = (uint)MathF.Round((v / MathF.Pow(2, e) - 1) * (1 << m)); if (q == 1u << m) { q = 0; e++; } return (uint)(e + 15) << m | q; } return F(r, 6) | F(g, 6) << 11 | F(b, 5) << 22; }
    internal static Vector3 Decode(uint p) { static float F(uint v, int m) { uint e = v >> m, f = v & (1u << m) - 1; return e == 0 ? f / (float)(1 << m) * MathF.Pow(2, -14) : (1 + f / (float)(1 << m)) * MathF.Pow(2, (int)e - 15); } return new(F(p & 2047, 6), F(p >> 11 & 2047, 6), F(p >> 22, 5)); }
    public byte[] Save() { using var ms = new MemoryStream(); ms.Write("S3DLIT1\0"u8); using (var z = new DeflateStream(ms, System.IO.Compression.CompressionLevel.Fastest, true)) using (var w = new BinaryWriter(z)) { w.Write(bakedAt); w.Write(directional); w.Write(size); w.Write(maps.Count); foreach (var m in maps) { w.Write(m.w); w.Write(m.h); w.Write(MemoryMarshal.AsBytes<uint>(m.px)); } w.Write(layouts.Count); foreach (var l in layouts) { w.Write(l.verts); w.Write(l.tris); w.Write(l.src.Length); w.Write(MemoryMarshal.AsBytes<int>(l.src)); w.Write(MemoryMarshal.AsBytes<Vector2>(l.uv)); w.Write(l.subs.Length); foreach (var s in l.subs) { w.Write(s.Length); w.Write(MemoryMarshal.AsBytes<int>(s)); } } w.Write(entries.Count); foreach (var e in entries) { w.Write(e.key); w.Write(e.layout); w.Write(e.map); w.Write(e.x); w.Write(e.y); w.Write(e.land); w.Write(e.side); } w.Write(points.Length); w.Write(MemoryMarshal.AsBytes<Vector3>(points)); foreach (var c in sh) w.Write(MemoryMarshal.AsBytes<Vector4>(c)); } return ms.ToArray(); }
    public static LightingData Load(byte[] d) { if (d.Length < 8 || !d.AsSpan(0, 8).SequenceEqual("S3DLIT1\0"u8)) throw new InvalidDataException("This is not a lighting file"); using var r = new BinaryReader(new DeflateStream(new MemoryStream(d, 8, d.Length - 8), CompressionMode.Decompress)); int N(int most = 1 << 26) { int n = r.ReadInt32(); if (n < 0 || n > most) throw new InvalidDataException("The lighting file is damaged"); return n; } T[] A<T>(int n) where T : unmanaged { var a = new T[n]; var s = MemoryMarshal.AsBytes<T>(a); r.BaseStream.ReadExactly(s); return a; } var x = new LightingData { bakedAt = r.ReadString(), directional = r.ReadBoolean(), size = r.ReadInt32() }; for (int i = N(4096); i > 0; i--) { int w = N(16384), h = N(16384); x.maps.Add(new() { w = w, h = h, px = A<uint>(w * h) }); } for (int i = N(); i > 0; i--) { var l = new Layout2 { verts = r.ReadInt32(), tris = r.ReadInt32() }; int n = N(); l.src = A<int>(n); l.uv = A<Vector2>(n); l.subs = new int[N(4096)][]; for (int s = 0; s < l.subs.Length; s++) l.subs[s] = A<int>(N()); x.layouts.Add(l); } for (int i = N(); i > 0; i--) x.entries.Add(new() { key = r.ReadString(), layout = r.ReadInt32(), map = r.ReadInt32(), x = r.ReadInt32(), y = r.ReadInt32(), land = r.ReadBoolean(), side = r.ReadInt32() }); x.points = A<Vector3>(N(1 << 20)); x.sh = x.points.Select(_ => A<Vector4>(9)).ToArray(); return x; }
    /// Names an object by the saved number of its topmost parent and its way down from there.
    internal static string Key(Transform t) { var b = new StringBuilder(); for (; t.parent is not null; t = t.parent) b.Insert(0, "/" + t.gameObject.name + "#" + t.GetSiblingIndex()); return t.gameObject.fileId + b.ToString(); }
    internal Entry Find(Component c) { byKey ??= entries.GroupBy(e => e.key).ToDictionary(g => g.Key, g => g.First()); return byKey.GetValueOrDefault(Key(c.transform)); }
    /// The light at a place, as nine numbers for each colour.
    internal Vector4[] At(Vector3 p) { if (points.Length == 0) return null; Span<float> d = stackalloc float[9]; Span<int> k = stackalloc int[9]; d.Fill(float.MaxValue); int n = Math.Min(8, points.Length); for (int i = 0; i < points.Length; i++) { float q = (points[i] - p).sqrMagnitude; if (q >= d[8]) continue; int j = 8; while (j > 0 && d[j - 1] > q) { d[j] = d[j - 1]; k[j] = k[j - 1]; j--; } d[j] = q; k[j] = i; } float far = points.Length > 8 ? MathF.Sqrt(d[8]) : MathF.Sqrt(d[n - 1]) * 1.01f + 1e-3f, sum = 0; var o = new Vector4[9]; for (int i = 0; i < n; i++) { float r = Mathf.Max(1e-4f, MathF.Sqrt(d[i])), w = Mathf.Max(0, far - r) / (far * r); w *= w; if (w <= 0) continue; sum += w; var s = sh[k[i]]; for (int c = 0; c < 9; c++) o[c] += s[c] * w; } if (sum <= 0) return sh[k[0]]; for (int c = 0; c < 9; c++) o[c] *= 1 / sum; return o; }
}
/// Works out the light of a scene by following rays, on all processor cores, away from the picture.
public sealed class Baker {
    public float progress { get; private set; } public string step { get; private set; } = ""; public string error { get; private set; } public LightingData result { get; private set; } public Task work { get; private set; } volatile bool stop; public void Cancel() => stop = true; public bool cancelled => stop; readonly BakeSettings o;
    sealed class Mat { public Vector3 color, emit; public byte[] tex, etex; public int n; public Vector2 tile, off; public float cut; public bool two; } struct Tri { public Vector3 a, e1, e2, n, na, nb, nc; public Vector2 ua, ub, uc; public int mat; } struct Node { public Vector3 lo, hi; public int at, count; } struct Lamp { public LightType type; public Vector3 pos, dir, col; public float inv, k, c, radius; public bool baked; 
    public float bounce;

    public Vector3 ax;

    public Vector3 ay;

    public readonly Vector3 Spot(float u, float v)
    {
        if (type == LightType.Disc)
        {
            float num = MathF.Sqrt(u);
            float x = (float)Math.PI * 2f * v;
            return ax * (num * MathF.Cos(x)) + ay * (num * MathF.Sin(x));
        }
        return ax * (u - 0.5f) + ay * (v - 0.5f);
    }

    public readonly float Face(Vector3 to)
    {
        float num = Vector3.Dot(dir, -to.normalized);
        if (!(num <= 0f))
        {
            return num * ax.magnitude * ay.magnitude * ((type == LightType.Disc) ? ((float)Math.PI) : 1f);
        }
        return 0f;
    }
}
    readonly List<Tri> tri = new(); Tri[] tris; Node[] nodes; readonly List<Mat> mats = new(); readonly List<Lamp> lamps = new(); Vector3 skyC, horC, groC; float amb; SkyType sky; Texture2D pan; float skyRot; Vector3 skyMul; sealed class Job { public string key; public Mesh mesh; public Matrix4x4 m; public Vector3 scale; public Terrain land; public LightingData.Entry e; public float fine = 1; } readonly List<Job> jobs = new(); readonly List<Vector3> probes = new(); public int objects => jobs.Count;
    static readonly float[] lin = Enumerable.Range(0, 256).Select(i => new Color(i / 255f, 0, 0).linear.r).ToArray(); static Vector3 V(Color c) { var l = c.linear; return new(l.r, l.g, l.b); }
    public Baker(Scene s)
{
    o = s.render.bake;
    Dictionary<Material, int> ids = new Dictionary<Material, int>();
    foreach (Renderer r in Renderer.all)
    {
        if (!(r is MeshRenderer) || !r.enabled || !r.gameObject.isStatic || !r.gameObject.activeInHierarchy)
        {
            continue;
        }
        Mesh drawMesh = r.DrawMesh;
        if ((object)drawMesh == null || drawMesh.vertexCount == 0 || r.gameObject.editorHidden)
        {
            continue;
        }
        Matrix4x4 m = r.transform.localToWorldMatrix;
        LODGroup componentInParent = r.Above<LODGroup>();
        if (componentInParent != null && componentInParent.lods.Count > 0 && !componentInParent.lods[0].R.Contains(r) && componentInParent.lods.Any((LOD l) => l.R.Contains(r)))
        {
            continue;
        }
        if (r.shadowCastingMode != ShadowCastingMode.Off)
        {
            for (int num = 0; num < drawMesh.subMeshCount; num++)
            {
                Material material = r.MaterialAt(num);
                if (material.surface <= SurfaceType.Cutout)
                {
                    Add(drawMesh, num, in m, Mt(material));
                }
                int Mt(Material material2)
                {
                    if (ids.TryGetValue(material2, out var value))
                    {
                        return value;
                    }
                    value = (ids[material2] = mats.Count);
                    Mat mat = new Mat
                    {
                        tile = material2.tiling,
                        off = material2.offset,
                        two = material2.doubleSided,
                        cut = ((material2.surface == SurfaceType.Cutout) ? material2.cutoff : (-1f))
                    };
                    if (material2.customShader != null)
                    {
                        ShaderProperty shaderProperty = material2.customShader.properties.FirstOrDefault((ShaderProperty q) => q.type == ShaderPropertyType.Color);
                        mat.color = ((shaderProperty != null) ? V(material2.GetColor(shaderProperty.name)) : (Vector3.one * 0.6f));
                        ShaderProperty shaderProperty2 = material2.customShader.properties.FirstOrDefault((ShaderProperty q) => q.type == ShaderPropertyType.Texture);
                        if (shaderProperty2 != null && material2.GetTexture(shaderProperty2.name) is Texture2D texture2D)
                        {
                            mat.tex = texture2D.Scaled(mat.n = 64, 64);
                        }
                    }
                    else
                    {
                        mat.color = V(material2.color) * (1f - material2.metallic * 0.5f);
                        mat.emit = V(material2.emission) * material2.emissionIntensity;
                        if (material2.mainTexture is Texture2D texture2D2)
                        {
                            mat.n = 64;
                            mat.tex = texture2D2.Scaled(64, 64);
                        }
                        if (material2.emissionMap is Texture2D texture2D3)
                        {
                            mat.n = 64;
                            mat.etex = texture2D3.Scaled(64, 64);
                        }
                        if (material2.shading == MaterialShader.Unlit)
                        {
                            mat.emit = mat.color;
                            mat.etex = mat.tex;
                            mat.color = default;
                        }
                    }
                    mats.Add(mat);
                    return value;
                }
            }
        }
        /* 0 or lit by probes: it still throws shadows and light but gets no place in the pictures */ if (r is MeshRenderer { receiveGI: ReceiveGI.LightProbes } or MeshRenderer { scaleInLightmap: <= 0 }) continue;
        if (r.shadowCastingMode != ShadowCastingMode.ShadowsOnly && Enumerable.Range(0, drawMesh.subMeshCount).Any((int k) => r.MaterialAt(k).surface <= SurfaceType.Cutout))
        {
            jobs.Add(new Job
            {
                key = LightingData.Key(r.transform),
                mesh = drawMesh,
                m = m,
                scale = r.transform.lossyScale, fine = (r as MeshRenderer)?.scaleInLightmap ?? 1
            });
        }
    }
    foreach (Terrain item2 in Terrain.all)
    {
        if (item2.terrainData == null || !item2.enabled || !item2.gameObject.isStatic)
        {
            continue;
        }
        int count = mats.Count;
        mats.Add(new Mat
        {
            color = new Vector3(0.18f, 0.2f, 0.12f)
        });
        TerrainData d = item2.terrainData;
        int n = Math.Min(256, d.heightmapResolution - 1);
        Vector3 p = item2.transform.position;
        for (int num2 = 0; num2 < n; num2++)
        {
            for (int num3 = 0; num3 < n; num3++)
            {
                Vector3 a = P(num3, num2);
                Vector3 b = P(num3, num2 + 1);
                Vector3 vector = P(num3 + 1, num2 + 1);
                Vector3 c = P(num3 + 1, num2);
                Put(a, b, vector, count);
                Put(a, vector, c, count);
                Vector3 P(int i, int j)
                {
                    float num6 = (float)i / (float)n;
                    float num7 = (float)j / (float)n;
                    return p + new Vector3(num6 * d.size.x, d.GetInterpolatedHeight(num6, num7), num7 * d.size.z);
                }
            }
        }
        jobs.Add(new Job
        {
            key = LightingData.Key(item2.transform),
            land = item2
        });
    }
    foreach (Light item3 in Light.all)
    {
        if (item3.lightmapBakeType != LightmapBakeType.Realtime && item3.isActiveAndEnabled && !(item3.intensity <= 0f))
        {
            Lamp item = new Lamp
            {
                type = item3.type,
                pos = item3.transform.position,
                dir = item3.transform.forward,
                col = new Vector3(item3.Shine.r, item3.Shine.g, item3.Shine.b) * item3.intensity,
                bounce = item3.bounceIntensity,
                inv = 1f / Mathf.Max(0.0001f, item3.range * item3.range),
                c = 1f,
                radius = item3.bakedShadowRadius,
                baked = (item3.lightmapBakeType == LightmapBakeType.Baked || item3.type >= LightType.Rectangle),
                ax = item3.transform.right * item3.areaSize.x,
                ay = item3.transform.up * ((item3.type == LightType.Disc) ? item3.areaSize.x : item3.areaSize.y)
            };
            if (item3.type == LightType.Spot)
            {
                float num4 = MathF.Cos(item3.spotAngle * 0.5f * ((float)Math.PI / 180f));
                float num5 = MathF.Cos(Mathf.Min(item3.innerSpotAngle, item3.spotAngle) * 0.5f * ((float)Math.PI / 180f));
                item.k = 1f / Mathf.Max(0.001f, num5 - num4);
                item.c = (0f - num4) * item.k;
            }
            lamps.Add(item);
        }
    }
    foreach (LightProbeGroup item4 in LightProbeGroup.all)
    {
        if (!item4.gameObject.activeInHierarchy)
        {
            continue;
        }
        foreach (Vector3 position in item4.positions)
        {
            probes.Add(item4.transform.TransformPoint(position));
        }
    }
    SceneRender render = s.render;
    skyC = V(render.skyColor);
    horC = V(render.horizonColor);
    groC = V(render.groundColor);
    amb = render.ambientIntensity;
    sky = render.sky;
    skyRot = render.skyRotation * ((float)Math.PI / 180f);
    skyMul = V(render.skyTint) * render.skyExposure;
    if (sky == SkyType.Panorama && render.skyTexture != null)
    {
        pan = render.skyTexture;
    }
    else if (sky == SkyType.Material && RenderPipeline.Paints(render.skyMaterial))
    {
        pan = RenderPipeline.SkyPicture(render); sky = SkyType.Panorama; skyRot = 0; skyMul = Vector3.one;
    }
    else
    {
        sky = SkyType.Gradient;
    }
    if (render.ambientMode != AmbientMode.Skybox)
    {
        bool flag = render.ambientMode != AmbientMode.Trilight;
        sky = SkyType.Gradient;
        skyC = V(render.ambientSky);
        horC = (flag ? skyC : V(render.ambientEquator));
        groC = (flag ? skyC : V(render.ambientGround));
    }
}
    void Put(Vector3 a, Vector3 b, Vector3 c, int mat) { var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-20f) return; n = n.normalized; tri.Add(new() { a = a, e1 = b - a, e2 = c - a, n = n, na = n, nb = n, nc = n, mat = mat }); }
    void Add(Mesh me, int sub, in Matrix4x4 m, int mat) { var v = me.rawVertices; var u = me.rawUv; var t = me.RawTriangles(sub); bool uv = u.Length == v.Length, flip = m.determinant < 0; for (int i = 0; i + 2 < t.Length; i += 3) { int x = t[i], y = t[i + 1], z = t[i + 2]; if (flip) (y, z) = (z, y); Vector3 a = m.MultiplyPoint3x4(v[x]), b = m.MultiplyPoint3x4(v[y]), c = m.MultiplyPoint3x4(v[z]); var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-20f) continue; n = n.normalized; tri.Add(new() { a = a, e1 = b - a, e2 = c - a, n = n, mat = mat, ua = uv ? u[x] : default, ub = uv ? u[y] : default, uc = uv ? u[z] : default }); } }
    // --- the tree of boxes that finds what a ray meets
    void Tree() { int n = tri.Count; var c = new Vector3[n]; var lo = new Vector3[n]; var hi = new Vector3[n]; var ix = new int[n]; for (int i = 0; i < n; i++) { var t = tri[i]; Vector3 b = t.a + t.e1, d = t.a + t.e2; lo[i] = Vector3.Min(t.a, Vector3.Min(b, d)); hi[i] = Vector3.Max(t.a, Vector3.Max(b, d)); c[i] = (lo[i] + hi[i]) * .5f; ix[i] = i; } var l = new List<Node> { default }; var todo = new Stack<(int node, int from, int to)>(); if (n > 0) todo.Push((0, 0, n)); const int B = 12; Span<int> cnt = stackalloc int[B]; Span<Vector3> bl = stackalloc Vector3[B], bh = stackalloc Vector3[B]; Span<float> right = stackalloc float[B]; static float Half(Vector3 s) => s.x * s.y + s.y * s.z + s.z * s.x;
        while (todo.TryPop(out var w)) { Vector3 a = Vector3.one * float.MaxValue, b = -a, ca = a, cb = b; for (int i = w.from; i < w.to; i++) { int q = ix[i]; a = Vector3.Min(a, lo[q]); b = Vector3.Max(b, hi[q]); ca = Vector3.Min(ca, c[q]); cb = Vector3.Max(cb, c[q]); } int count = w.to - w.from, mid = -1; if (count > 4) { var e = cb - ca; int ax = e.x > e.y && e.x > e.z ? 0 : e.y > e.z ? 1 : 2; if (e[ax] > 0) { cnt.Clear(); bl.Fill(Vector3.one * float.MaxValue); bh.Fill(Vector3.one * float.MinValue); float k = B * .9999f / e[ax]; for (int i = w.from; i < w.to; i++) { int q = ix[i], j = (int)((c[q][ax] - ca[ax]) * k); cnt[j]++; bl[j] = Vector3.Min(bl[j], lo[q]); bh[j] = Vector3.Max(bh[j], hi[q]); } Vector3 rl = Vector3.one * float.MaxValue, rh = -rl; int rc = 0; for (int j = B - 1; j > 0; j--) { rl = Vector3.Min(rl, bl[j]); rh = Vector3.Max(rh, bh[j]); rc += cnt[j]; right[j] = rc == 0 ? float.MaxValue : Half(rh - rl) * rc; } rl = Vector3.one * float.MaxValue; rh = -rl; int lc = 0, cut = -1; float best = float.MaxValue; for (int j = 1; j < B; j++) { rl = Vector3.Min(rl, bl[j - 1]); rh = Vector3.Max(rh, bh[j - 1]); lc += cnt[j - 1]; if (lc == 0 || lc == count) continue; float cost = Half(rh - rl) * lc + right[j]; if (cost < best) { best = cost; cut = j; } } if (cut > 0 && (count > 16 || best < Half(b - a) * count)) { int i = w.from, j = w.to - 1; while (i <= j) if ((int)((c[ix[i]][ax] - ca[ax]) * k) < cut) i++; else { (ix[i], ix[j]) = (ix[j], ix[i]); j--; } mid = i; } } if (mid < 0 && count > 16) mid = (w.from + w.to) / 2; }
            if (mid < 0) { l[w.node] = new() { lo = a, hi = b, at = w.from, count = count }; continue; } int kid = l.Count; l.Add(default); l.Add(default); l[w.node] = new() { lo = a, hi = b, at = kid, count = 0 }; todo.Push((kid, w.from, mid)); todo.Push((kid + 1, mid, w.to)); } nodes = l.ToArray(); tris = ix.Select(i => tri[i]).ToArray(); tri.Clear(); }
    static float Box(in Node n, in Vector3 p, in Vector3 inv, float most) { float x0 = (n.lo.x - p.x) * inv.x, x1 = (n.hi.x - p.x) * inv.x, y0 = (n.lo.y - p.y) * inv.y, y1 = (n.hi.y - p.y) * inv.y, z0 = (n.lo.z - p.z) * inv.z, z1 = (n.hi.z - p.z) * inv.z; float a = MathF.Max(MathF.Max(MathF.Min(x0, x1), MathF.Min(y0, y1)), MathF.Max(MathF.Min(z0, z1), 0)), b = MathF.Min(MathF.Min(MathF.Max(x0, x1), MathF.Max(y0, y1)), MathF.Min(MathF.Max(z0, z1), most)); return a <= b * 1.0000004f ? a : float.PositiveInfinity; }
    [System.Runtime.CompilerServices.SkipLocalsInit] int Trace(Vector3 p, Vector3 d, ref float t, out float u, out float v, bool any) { u = v = 0; int hit = -1; if (tris.Length == 0) return -1; static float I(float x) => 1 / (MathF.Abs(x) < 1e-9f ? x < 0 ? -1e-9f : 1e-9f : x); var inv = new Vector3(I(d.x), I(d.y), I(d.z)); Span<int> st = stackalloc int[128]; int sp = 0, n = 0; if (Box(nodes[0], p, inv, t) == float.PositiveInfinity) return -1; while (true) { ref var q = ref nodes[n]; if (q.count > 0) { for (int i = q.at; i < q.at + q.count; i++) { ref var r = ref tris[i]; float hx = d.y * r.e2.z - d.z * r.e2.y, hy = d.z * r.e2.x - d.x * r.e2.z, hz = d.x * r.e2.y - d.y * r.e2.x, det = r.e1.x * hx + r.e1.y * hy + r.e1.z * hz; if (det > -1e-14f && det < 1e-14f) continue; float f = 1 / det, sx = p.x - r.a.x, sy = p.y - r.a.y, sz = p.z - r.a.z, a = f * (sx * hx + sy * hy + sz * hz); if (a < 0 || a > 1) continue; float qx = sy * r.e1.z - sz * r.e1.y, qy = sz * r.e1.x - sx * r.e1.z, qz = sx * r.e1.y - sy * r.e1.x, b = f * (d.x * qx + d.y * qy + d.z * qz); if (b < 0 || a + b > 1) continue; float w = f * (r.e2.x * qx + r.e2.y * qy + r.e2.z * qz); if (w <= 1e-5f || w >= t) continue; var m = mats[r.mat]; if (m.cut >= 0 && m.tex != null && Alpha(m, r, a, b) < m.cut) continue; t = w; u = a; v = b; hit = i; if (any) return hit; } }
            else { float a = Box(nodes[q.at], p, inv, t), b = Box(nodes[q.at + 1], p, inv, t); if (a != float.PositiveInfinity) { if (b != float.PositiveInfinity) { if (a <= b) { st[sp++] = q.at + 1; n = q.at; } else { st[sp++] = q.at; n = q.at + 1; } } else n = q.at; continue; } if (b != float.PositiveInfinity) { n = q.at + 1; continue; } } if (sp == 0) return hit; n = st[--sp]; } }
    static int Px(Mat m, in Tri r, float u, float v) { var q = r.ua * (1 - u - v) + r.ub * u + r.uc * v; float x = q.x * m.tile.x + m.off.x, y = q.y * m.tile.y + m.off.y; int i = Math.Clamp((int)((x - MathF.Floor(x)) * m.n), 0, m.n - 1), j = Math.Clamp((int)((y - MathF.Floor(y)) * m.n), 0, m.n - 1); return (j * m.n + i) * 4; } static float Alpha(Mat m, in Tri r, float u, float v) => m.tex[Px(m, r, u, v) + 3] / 255f; static Vector3 Tex(byte[] t, int k) => new(lin[t[k]], lin[t[k + 1]], lin[t[k + 2]]);
    Vector3 Sky(Vector3 d) { if (sky == SkyType.Panorama) { float cs = MathF.Cos(skyRot), sn = MathF.Sin(skyRot); float x = cs * d.x - sn * d.z, z = sn * d.x + cs * d.z; float u = MathF.Atan2(x, z) / (2 * MathF.PI) + .5f, v = MathF.Asin(Mathf.Clamp(d.y, -1, 1)) / MathF.PI + .5f; var c = pan.GetPixel((int)(u * pan.width), (int)(v * pan.height)); var l = pan.isHdr ? new Vector3(c.r, c.g, c.b) : V(c); l = Vector3.Min(l, Vector3.one * 50); return Vector3.Scale(l, skyMul) * amb; } float t = d.y; return (t > 0 ? Vector3.Lerp(horC, skyC, MathF.Pow(t, .45f)) : Vector3.Lerp(horC, groC, MathF.Pow(-t, .35f))) * amb; }
    struct Rng(uint s) { uint x = s * 747796405u + 2891336453u; public float Next() { x ^= x << 13; x ^= x >> 17; x ^= x << 5; return (x >> 8) * (1f / 16777216); } }
    static void Basis(Vector3 n, out Vector3 t, out Vector3 b) { float s = n.z >= 0 ? 1 : -1, a = -1 / (s + n.z), c = n.x * n.y * a; t = new(1 + s * n.x * n.x * a, s * c, -s * n.x); b = new(c, s + n.y * n.y * a, -n.y); }
    /// What the lamps send to a point, without the ones whose direct light stays live when asked.
    private Vector3 Lamps(Vector3 p, Vector3 n, bool bakedOnly, ref Rng g, ref Vector3 from)
{
    Vector3 vector = default;
    foreach (Lamp lamp in lamps)
    {
        if (bakedOnly && !lamp.baked)
        {
            continue;
        }
        float num = 1f;
        Vector3 vector2;
        float num2;
        if (lamp.type == LightType.Directional)
        {
            vector2 = -lamp.dir;
            num2 = float.PositiveInfinity;
            if (lamp.radius > 0f)
            {
                Basis(vector2, out var t, out var b);
                float x = (float)Math.PI * 2f * g.Next();
                float num3 = MathF.Tan(lamp.radius * 0.5f * ((float)Math.PI / 180f)) * MathF.Sqrt(g.Next());
                vector2 = (vector2 + (t * MathF.Cos(x) + b * MathF.Sin(x)) * num3).normalized;
            }
        }
        else
        {
            Vector3 pos = lamp.pos;
            if (lamp.type >= LightType.Rectangle)
            {
                pos += lamp.Spot(g.Next(), g.Next());
            }
            Vector3 vector3 = pos - p;
            float sqrMagnitude = vector3.sqrMagnitude;
            float num4 = sqrMagnitude * lamp.inv;
            if (num4 >= 1f)
            {
                continue;
            }
            num = (1f - num4 * num4) * (1f - num4 * num4) / Mathf.Max(sqrMagnitude, 0.01f);
            if (lamp.type >= LightType.Rectangle)
            {
                num *= lamp.Face(vector3);
            }
            if (lamp.radius > 0f && lamp.type < LightType.Rectangle)
            {
                float num5 = 1f - 2f * g.Next();
                float x2 = (float)Math.PI * 2f * g.Next();
                float num6 = MathF.Sqrt(Mathf.Max(0f, 1f - num5 * num5));
                vector3 += new Vector3(num6 * MathF.Cos(x2), num6 * MathF.Sin(x2), num5) * lamp.radius;
            }
            num2 = vector3.magnitude;
            vector2 = vector3 / Mathf.Max(num2, 1E-05f);
            float num7 = Mathf.Clamp01(Vector3.Dot(lamp.dir, -vector2) * lamp.k + lamp.c);
            num *= num7 * num7;
        }
        float num8 = Vector3.Dot(n, vector2);
        if (!(num8 <= 0f) && !(num <= 0f))
        {
            num2 -= 0.001f;
            if (Trace(p, vector2, ref num2, out var _, out var _, any: true) < 0)
            {
                Vector3 vector4 = lamp.col * (num8 * num * (bakedOnly ? 1f : lamp.bounce));
                vector += vector4;
                from += vector2 * (vector4.x + vector4.y + vector4.z);
            }
        }
    }
    return vector;
}
    /// Light arriving at a point from one direction, after as many bounces as asked. Tells when the ray met the back of something.
    Vector3 Ray(Vector3 p, Vector3 d, ref Rng g, out bool back, out float dist) { back = false; dist = float.PositiveInfinity; Vector3 sum = default, thru = Vector3.one; for (int k = 0; ; k++) { float t = float.PositiveInfinity; int h = Trace(p, d, ref t, out float u, out float v, false); if (k == 0) dist = t; if (h < 0) return sum + Vector3.Scale(thru, Sky(d)); ref var q = ref tris[h]; var m = mats[q.mat]; var n = q.n; if (Vector3.Dot(n, d) > 0) { if (!m.two) { if (k == 0) back = true; return sum; } n = -n; } int px = m.tex != null || m.etex != null ? Px(m, q, u, v) : 0; if (m.emit.x + m.emit.y + m.emit.z > 0) sum += Vector3.Scale(thru, m.etex != null ? Vector3.Scale(m.emit, Tex(m.etex, px)) : m.emit); if (k >= o.bounces) return sum; var al = m.tex != null ? Vector3.Scale(m.color, Tex(m.tex, px)) : m.color; thru = Vector3.Scale(thru, al); p = p + d * t + n * (1e-4f + t * 1e-5f); Vector3 _f = default; sum += Vector3.Scale(thru, Lamps(p, n, false, ref g, ref _f)); float keep = Mathf.Max(thru.x, thru.y, thru.z); if (keep < .02f) return sum; if (k > 0) { if (g.Next() > keep) return sum; thru /= keep; } d = Cos(n, g.Next(), g.Next()); } }
    static Vector3 Cos(Vector3 n, float a, float b) { Basis(n, out var t, out var s); float r = MathF.Sqrt(a), f = 2 * MathF.PI * b; return (t * (r * MathF.Cos(f)) + s * (r * MathF.Sin(f)) + n * MathF.Sqrt(Mathf.Max(0, 1 - a))).normalized; }
    // --- pictures
    struct Spot { public Vector3 p, n; public float off; public byte on; } sealed class Sheet { public Spot[] s; public Vector3[] col, dir, sharp; public bool[] ok; }
    public Task Start() => work = Task.Run(() => { try { Run(); } catch (Exception e) { error = e.Message; Debug.LogException(e); } });
    void Run() { step = "Preparing"; Tree(); int size = Mathf.Clamp(o.maxPicture, 64, 4096); var data = new LightingData { directional = o.directional, size = size, bakedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm") }; float dens = Mathf.Max(.05f, o.texelsPerUnit); var known = new Dictionary<(Mesh, Vector3, float), int>(); foreach (var j in jobs) { if (stop) return; if (j.land != null) { var z = j.land.terrainData.size; j.e = new() { key = j.key, land = true, layout = -1, side = Mathf.Clamp((int)(Mathf.Max(z.x, z.z) * dens * .25f), 32, Math.Min(size, 1024)) }; continue; } var rs = new Vector3(MathF.Round(j.scale.x, 3), MathF.Round(j.scale.y, 3), MathF.Round(j.scale.z, 3)); if (!known.TryGetValue((j.mesh, rs, j.fine), out int li)) { float d = Mathf.Max(.05f, dens * j.fine); Layout2 l; for (int go = 0; ; go++) { l = Layout2.Make(j.mesh, rs, d); if (l == null || l.w <= size && l.h <= size || go > 12) break; d *= Mathf.Min(.8f, size * .95f / Math.Max(l.w, l.h)); } if (l == null || l.w > size || l.h > size) { known[(j.mesh, rs, j.fine)] = -1; continue; } li = data.layouts.Count; data.layouts.Add(l); known[(j.mesh, rs, j.fine)] = li; } if (li >= 0) j.e = new() { key = j.key, layout = li }; }
        // rooms in the pictures
        var live = jobs.Where(j => j.e != null).Select(j => (j, w: j.e.land ? j.e.side : data.layouts[j.e.layout].w, h: j.e.land ? j.e.side : data.layouts[j.e.layout].h)).OrderByDescending(q => q.h).ThenByDescending(q => q.w).ToList(); int map = 0, x = 0, y = 0, row = 0; foreach (var (j, w, h) in live) { if (x + w > size) { x = 0; y += row; row = 0; } if (y + h > size) { map++; x = y = row = 0; } j.e.map = map; j.e.x = x; j.e.y = y; x += w; row = Math.Max(row, h); } int maps = live.Count == 0 ? 0 : map + 1; int tall = size; if (maps == 1) { tall = 64; while (tall < y + row) tall *= 2; tall = Math.Min(tall, size); }
        for (int k = 0; k < maps; k++) { var sh = new Sheet { s = new Spot[size * tall] }; foreach (var (j, _, _) in live) if (j.e.map == k) Lay(sh, size, tall, j, data); step = "Light pictures"; Shine(sh, size, tall, (float)k / (maps + .15f), 1 / (maps + .15f)); if (stop) return; var px = new uint[size * tall * (o.directional ? 2 : 1)]; for (int i = 0; i < size * tall; i++) { var c = sh.col[i]; px[i] = LightingData.Encode(c.x, c.y, c.z); if (o.directional) { var d = sh.dir[i] * .5f + Vector3.one * .5f; px[size * tall + i] = LightingData.Encode(d.x, d.y, d.z); } } data.maps.Add(new() { w = size, h = tall * (o.directional ? 2 : 1), px = px }); }
        foreach (var l in data.layouts) for (int i = 0; i < l.uv.Length; i++) l.uv[i] = new(l.uv[i].x / size, l.uv[i].y / tall); data.entries.AddRange(live.Select(q => q.j.e)); data.size = tall; step = "Light probes"; Probes(data); if (stop) return; progress = 1; result = data; }
    void Lay(Sheet sh, int W, int H, Job j, LightingData data) { var e = j.e; var s = sh.s; if (e.land) { var t = j.land; var d = t.terrainData; var p = t.transform.position; for (int y = 0; y < e.side; y++) for (int x = 0; x < e.side; x++) { float u = (x + .5f - 1) / (e.side - 2), v = (y + .5f - 1) / (e.side - 2); u = Mathf.Clamp01(u); v = Mathf.Clamp01(v); s[(e.y + y) * W + e.x + x] = new() { p = p + new Vector3(u * d.size.x, d.GetInterpolatedHeight(u, v), v * d.size.z), n = d.GetInterpolatedNormal(u, v), off = .02f + d.size.x / d.heightmapResolution * .15f, on = 1 }; } return; }
        var l = data.layouts[e.layout]; var me = j.mesh; if (me.rawNormals.Length != me.vertexCount) lock (me) me.RecalculateNormals(); var vs = me.rawVertices; var ns = me.rawNormals; var m = j.m; var it = m.inverse; float flip = m.determinant < 0 ? -1 : 1; var best = new Dictionary<int, float>(); foreach (var sub in l.subs) for (int i = 0; i < sub.Length; i += 3) { int a = sub[i], b = sub[i + 1], c = sub[i + 2]; Vector2 A = l.uv[a], B = l.uv[b], C2 = l.uv[c]; float det = (B.x - A.x) * (C2.y - A.y) - (C2.x - A.x) * (B.y - A.y); if (MathF.Abs(det) < 1e-9f) continue; Vector3 P(int q) => m.MultiplyPoint3x4(vs[l.src[q]]); Vector3 N(int q) { var n = ns[l.src[q]]; return new Vector3(it.m00 * n.x + it.m10 * n.y + it.m20 * n.z, it.m01 * n.x + it.m11 * n.y + it.m21 * n.z, it.m02 * n.x + it.m12 * n.y + it.m22 * n.z).normalized; } Vector3 pa = P(a), pb = P(b), pc = P(c), na = N(a), nb = N(b), nc = N(c), fn = Vector3.Cross(pb - pa, pc - pa).normalized * flip; float texel = MathF.Sqrt(Vector3.Cross(pb - pa, pc - pa).magnitude / Mathf.Max(1e-9f, MathF.Abs(det)));
            int x0 = (int)MathF.Floor(Mathf.Min(A.x, B.x, C2.x) - 1), x1 = (int)MathF.Ceiling(Mathf.Max(A.x, B.x, C2.x) + 1), y0 = (int)MathF.Floor(Mathf.Min(A.y, B.y, C2.y) - 1), y1 = (int)MathF.Ceiling(Mathf.Max(A.y, B.y, C2.y) + 1); for (int y = Math.Max(0, y0); y < Math.Min(l.h, y1); y++) for (int x = Math.Max(0, x0); x < Math.Min(l.w, x1); x++) { var p = new Vector2(x + .5f, y + .5f); float w1 = ((p.x - A.x) * (C2.y - A.y) - (C2.x - A.x) * (p.y - A.y)) / det, w2 = ((B.x - A.x) * (p.y - A.y) - (p.x - A.x) * (B.y - A.y)) / det, w0 = 1 - w1 - w2, dd = 0; if (w0 < 0 || w1 < 0 || w2 < 0) { Near(p, A, B, C2, out w0, out w1, out w2); dd = (A * w0 + B * w1 + C2 * w2 - p).sqrMagnitude; if (dd > .52f) continue; } int k = (e.y + y) * W + e.x + x; if (s[k].on != 0 && best.TryGetValue(k, out float was) && was <= dd) continue; best[k] = dd; var n = (na * w0 + nb * w1 + nc * w2).normalized; if (Vector3.Dot(n, fn) < 0) n = fn; s[k] = new() { p = pa * w0 + pb * w1 + pc * w2 + fn * (texel * .02f + 1e-3f), n = n, off = texel, on = 1 }; } } }
    static void Near(Vector2 p, Vector2 a, Vector2 b, Vector2 c, out float wa, out float wb, out float wc) { static (float d, float t) S(Vector2 p, Vector2 a, Vector2 b) { var e = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, e) / Mathf.Max(1e-12f, e.sqrMagnitude)); return ((a + e * t - p).sqrMagnitude, t); } var x = S(p, a, b); var y = S(p, b, c); var z = S(p, c, a); if (x.d <= y.d && x.d <= z.d) { wa = 1 - x.t; wb = x.t; wc = 0; } else if (y.d <= z.d) { wa = 0; wb = 1 - y.t; wc = y.t; } else { wc = 1 - z.t; wa = z.t; wb = 0; } }
    void Shine(Sheet sh, int W, int H, float at, float part) { int n = W * H; sh.col = new Vector3[n]; sh.dir = new Vector3[n]; sh.sharp = new Vector3[n]; sh.ok = new bool[n]; int rows = 0; int S = Math.Max(8, o.samples); bool anyBaked = lamps.Any(l => l.baked); Parallel.For(0, H, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) }, (y, st) => { if (stop) { st.Stop(); return; } for (int x = 0; x < W; x++) { int k = y * W + x; var s = sh.s[k]; if (s.on == 0) continue; var g = new Rng((uint)k + 1); Vector3 sum = default, dir = default; int backs = 0; float occ = 0; float r0 = g.Next(), r1 = g.Next(); for (int i = 0; i < S; i++) { float a = (i + r0) / S % 1, b = (i * .61803398875f + r1) % 1; var d = Cos(s.n, a, b); var c = Ray(s.p, d, ref g, out bool back, out float dist); if (back) { backs++; continue; } if (o.ambientOcclusion && dist < o.occlusionDistance) occ += 1 - dist / o.occlusionDistance; float mx = Mathf.Max(c.x, c.y, c.z); if (mx > 40) c *= 40 / mx; sum += c; dir += d * (c.x + c.y + c.z); } if (backs > S / 2) continue; sh.ok[k] = true; int good = S - backs; sum *= o.indirectIntensity / good * (1 - occ / good); dir *= o.indirectIntensity / good; if (anyBaked) { Basis(s.n, out var t, out var bt); Vector3 da = default, df = default; int q = 0; for (int i = 0; i < 16; i++) { var off = (t * ((i % 4 + .5f) / 4 - .5f) + bt * ((i / 4 + .5f) / 4 - .5f)) * s.off; float far = off.magnitude; if (far > 1e-6f && Trace(s.p, off / far, ref far, out _, out _, true) >= 0) continue; da += Lamps(s.p + off, s.n, true, ref g, ref df); q++; } if (q > 0) { sh.sharp[k] = da / q; dir += df / q; } } sh.col[k] = sum; sh.dir[k] = dir; } progress = at + part * Interlocked.Increment(ref rows) / H; });
        if (stop) return; if (o.denoise) Smooth(sh, W, H); for (int i = 0; i < n; i++) { sh.col[i] += sh.sharp[i]; float m = sh.dir[i].magnitude, l = sh.col[i].x + sh.col[i].y + sh.col[i].z; sh.dir[i] = l > 1e-6f ? sh.dir[i] / Mathf.Max(l, m) : default; }
        for (int pass = 0; pass < 6; pass++) { var ok = (bool[])sh.ok.Clone(); for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int k = y * W + x; if (ok[k]) continue; Vector3 c = default, d = default; int q = 0; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int a = x + i, b = y + j; if (a < 0 || b < 0 || a >= W || b >= H || !ok[b * W + a]) continue; c += sh.col[b * W + a]; d += sh.dir[b * W + a]; q++; } if (q == 0) continue; sh.col[k] = c / q; sh.dir[k] = d / q; sh.ok[k] = true; } } }
    /// Takes the grain out of the bounced light without crossing corners.
    static void Smooth(Sheet sh, int W, int H) { for (int pass = 0; pass < 4; pass++) { int step = 1 << pass; var c = sh.col; var d = sh.dir; var c2 = new Vector3[c.Length]; var d2 = new Vector3[c.Length]; Parallel.For(0, H, y => { for (int x = 0; x < W; x++) { int k = y * W + x; if (!sh.ok[k]) continue; var s = sh.s[k]; float lum = c[k].x + c[k].y + c[k].z; Vector3 a = default, b = default; float w = 0; float reach = s.off * step * 4; for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++) { int p = x + i * step, q = y + j * step; if (p < 0 || q < 0 || p >= W || q >= H) continue; int z = q * W + p; if (!sh.ok[z]) continue; var t = sh.s[z]; float nd = Vector3.Dot(s.n, t.n); if (nd < .8f) continue; var dp = t.p - s.p; if (dp.sqrMagnitude > reach * reach) continue; float l2 = c[z].x + c[z].y + c[z].z, dl = MathF.Abs(l2 - lum) / (lum + l2 + .02f); float f = (i == 0 ? 3 : Math.Abs(i) == 1 ? 2 : 1) * (j == 0 ? 3 : Math.Abs(j) == 1 ? 2 : 1) * MathF.Pow(nd, 16) * MathF.Exp(-dl * dl * (12 << pass)); a += c[z] * f; b += d[z] * f; w += f; } c2[k] = a / w; d2[k] = b / w; } }); sh.col = c2; sh.dir = d2; } }
    static readonly float[] conv = [1, 2 / 3f, 2 / 3f, 2 / 3f, .25f, .25f, .25f, .25f, .25f]; internal static void Harm(Vector3 d, Span<float> y) { y[0] = .282095f; y[1] = .488603f * d.y; y[2] = .488603f * d.z; y[3] = .488603f * d.x; y[4] = 1.092548f * d.x * d.y; y[5] = 1.092548f * d.y * d.z; y[6] = .315392f * (3 * d.z * d.z - 1); y[7] = 1.092548f * d.x * d.z; y[8] = .546274f * (d.x * d.x - d.y * d.y); }
    private void Probes(LightingData data)
{
    Vector4[][] ok = new Vector4[probes.Count][];
    int S = Math.Max(64, o.samples * 4);
    int n = 0;
    Parallel.For(0, probes.Count, new ParallelOptions
    {
        MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1)
    }, (int k, ParallelLoopState st) =>
    {
        if (stop)
        {
            st.Stop();
        }
        else
        {
            Rng g = new Rng((uint)(k * 7919 + 3));
            Vector4[] array = new Vector4[9];
            Span<float> y = stackalloc float[9];
            int num = 0;
            float dist;
            for (int i = 0; i < S; i++)
            {
                float num2 = 1f - 2f * ((float)i + 0.5f) / (float)S;
                float x = (float)i * 2.3999631f;
                float num3 = MathF.Sqrt(1f - num2 * num2);
                Vector3 d = new Vector3(num3 * MathF.Cos(x), num2, num3 * MathF.Sin(x));
                Vector3 vector = Ray(probes[k], d, ref g, out var back, out dist);
                if (back)
                {
                    num++;
                }
                else
                {
                    vector *= o.indirectIntensity;
                    Harm(d, y);
                    for (int j = 0; j < 9; j++)
                    {
                        array[j] += (Vector4)vector * (y[j] * 4f * (float)Math.PI / (float)S);
                    }
                }
            }
            if (num <= S / 4)
            {
                foreach (Lamp lamp in lamps)
                {
                    if (lamp.baked)
                    {
                        float num4 = 1f;
                        float t = float.PositiveInfinity;
                        Vector3 vector2;
                        if (lamp.type == LightType.Directional)
                        {
                            vector2 = -lamp.dir;
                        }
                        else
                        {
                            Vector3 vector3 = lamp.pos - probes[k];
                            float sqrMagnitude = vector3.sqrMagnitude;
                            float num5 = sqrMagnitude * lamp.inv;
                            if (num5 >= 1f)
                            {
                                continue;
                            }
                            num4 = (1f - num5 * num5) * (1f - num5 * num5) / Mathf.Max(sqrMagnitude, 0.01f);
                            if (lamp.type >= LightType.Rectangle)
                            {
                                num4 *= lamp.Face(vector3);
                            }
                            t = vector3.magnitude;
                            vector2 = vector3 / Mathf.Max(t, 1E-05f);
                            float num6 = Mathf.Clamp01(Vector3.Dot(lamp.dir, -vector2) * lamp.k + lamp.c);
                            num4 *= num6 * num6;
                        }
                        if (!(num4 <= 0f) && Trace(probes[k], vector2, ref t, out dist, out var _, any: true) < 0)
                        {
                            Harm(vector2, y);
                            for (int l = 0; l < 9; l++)
                            {
                                array[l] += (Vector4)(lamp.col * num4) * (y[l] * (float)Math.PI);
                            }
                        }
                    }
                }
                for (int m = 0; m < 9; m++)
                {
                    array[m] *= conv[m];
                }
                ok[k] = array;
                progress = Mathf.Max(progress, 0.87f + 0.13f * (float)Interlocked.Increment(ref n) / (float)probes.Count);
            }
        }
    });
    int[] source = (from i in Enumerable.Range(0, probes.Count)
        where ok[i] != null
        select i).ToArray();
    data.points = source.Select((int i) => probes[i]).ToArray();
    data.sh = source.Select((int i) => ok[i]).ToArray();
}
}
