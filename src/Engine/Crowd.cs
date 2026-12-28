using System.Runtime.InteropServices;
namespace Star3D;
/// Many copies of one mesh with one material, kept together all the way to the graphics chip instead of being sorted one by one.
sealed class Crowd { public Matrix4x4[] m = []; public int n; static readonly Stack<Crowd> spare = new(); static readonly List<Crowd> lent = new();
    /// Below this number the usual way is as quick.
    public static int Least = 24;
    /// Can this be drawn as a crowd? Mirrored copies need their own way of drawing.
    public static bool Fits(Mesh mesh, Material mat) => mesh != null && mesh.how == null && mesh.vertexCount > 0 && mat != null && mat.surface <= SurfaceType.Cutout && mat.customShader?.lab == null && GameSettings.now?.renderer == null;
    public static Crowd Lend(int room) { var c = spare.Count > 0 ? spare.Pop() : new Crowd(); c.n = 0; c.Room(room); lent.Add(c); return c; } public static void Back() { foreach (var c in lent) if (spare.Count < 32) spare.Push(c); lent.Clear(); }
    public void Room(int k) { if (m.Length < k) Array.Resize(ref m, Math.Max(k, m.Length * 2)); }
    /// Adds a copy. The colour travels in a corner of the matrix that is always the same otherwise.
    public void Add(in Matrix4x4 a, float tint) { if (n == m.Length) Room(n + 64); m[n] = a; m[n++].m32 = tint; }
    /// The room that all copies take, or false when one of them is mirrored.
    public bool Around(in Bounds one, out Bounds all) { Vector3 lo = new(float.MaxValue, float.MaxValue, float.MaxValue), hi = -lo; float r = one.extents.magnitude; var c = one.center; var a = m.AsSpan(0, n); for (int i = 0; i < a.Length; i++) { ref var k = ref a[i]; if (k.m00 * (k.m11 * k.m22 - k.m12 * k.m21) - k.m01 * (k.m10 * k.m22 - k.m12 * k.m20) + k.m02 * (k.m10 * k.m21 - k.m11 * k.m20) < 0) { all = default; return false; } Ball(in k, c, r, out float x, out float y, out float z, out float e); lo.x = MathF.Min(lo.x, x - e); lo.y = MathF.Min(lo.y, y - e); lo.z = MathF.Min(lo.z, z - e); hi.x = MathF.Max(hi.x, x + e); hi.y = MathF.Max(hi.y, y + e); hi.z = MathF.Max(hi.z, z + e); } all = new((lo + hi) * .5f, hi - lo); return n > 0; }
    static void Ball(in Matrix4x4 k, Vector3 c, float r, out float x, out float y, out float z, out float e) { x = k.m00 * c.x + k.m01 * c.y + k.m02 * c.z + k.m03; y = k.m10 * c.x + k.m11 * c.y + k.m12 * c.z + k.m13; z = k.m20 * c.x + k.m21 * c.y + k.m22 * c.z + k.m23; float a = k.m00 * k.m00 + k.m10 * k.m10 + k.m20 * k.m20, b = k.m01 * k.m01 + k.m11 * k.m11 + k.m21 * k.m21, d = k.m02 * k.m02 + k.m12 * k.m12 + k.m22 * k.m22; e = r * MathF.Sqrt(MathF.Max(a, MathF.Max(b, d))); }
    /// Gathers the copies that these planes can see. Shadows have no colour and need the plain matrix.
    public void Seen(in Bounds one, Plane[] f, List<Matrix4x4> to, bool colour) { CollectionsMarshal.SetCount(to, n); var o = CollectionsMarshal.AsSpan(to); int k = 0; float r = one.extents.magnitude; var c = one.center; var a = m.AsSpan(0, n); for (int i = 0; i < a.Length; i++) { ref var q = ref a[i]; Ball(in q, c, r, out float x, out float y, out float z, out float e); bool go = true; for (int p = 0; p < 6; p++) { ref var g = ref f[p]; if (g.normal.x * x + g.normal.y * y + g.normal.z * z + g.distance < -e) { go = false; break; } } if (!go) continue; o[k] = q; if (!colour) o[k].m32 = 0; k++; } CollectionsMarshal.SetCount(to, k); } }
