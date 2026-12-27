using System.Globalization; using System.Runtime.CompilerServices; using System.Runtime.InteropServices; using System; using System.Numerics; using System.Collections.Generic; using System.Linq;
namespace Star3D;
public static class Mathf {
    public const float PI = MathF.PI, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI, Epsilon = 1.401298E-45f, Infinity = float.PositiveInfinity, NegativeInfinity = float.NegativeInfinity;
    public static float Sin(float f) => MathF.Sin(f); public static float Cos(float f) => MathF.Cos(f); public static float Tan(float f) => MathF.Tan(f);
    public static float Asin(float f) => MathF.Asin(f); public static float Acos(float f) => MathF.Acos(f); public static float Atan(float f) => MathF.Atan(f); public static float Atan2(float y, float x) => MathF.Atan2(y, x);
    public static float Sqrt(float f) => MathF.Sqrt(f); public static float Abs(float f) => MathF.Abs(f); public static int Abs(int f) => Math.Abs(f); public static float Pow(float f, float p) => MathF.Pow(f, p); public static float Exp(float f) => MathF.Exp(f); public static float Log(float f) => MathF.Log(f); public static float Log(float f, float b) => MathF.Log(f, b); public static float Log10(float f) => MathF.Log10(f);
    public static float Min(float a, float b) => a < b ? a : b; public static float Max(float a, float b) => a > b ? a : b; public static int Min(int a, int b) => a < b ? a : b; public static int Max(int a, int b) => a > b ? a : b;
    public static float Min(params float[] v) { float m = v.Length > 0 ? v[0] : 0; foreach (var x in v) if (x < m) m = x; return m; } public static float Max(params float[] v) { float m = v.Length > 0 ? v[0] : 0; foreach (var x in v) if (x > m) m = x; return m; }
    public static float Floor(float f) => MathF.Floor(f); public static float Ceil(float f) => MathF.Ceiling(f); public static float Round(float f) => MathF.Round(f); public static int FloorToInt(float f) => (int)MathF.Floor(f); public static int CeilToInt(float f) => (int)MathF.Ceiling(f); public static int RoundToInt(float f) => (int)MathF.Round(f);
    public static float Sign(float f) => f >= 0 ? 1 : -1; public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v; public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v; public static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t; public static float InverseLerp(float a, float b, float v) => a != b ? Clamp01((v - a) / (b - a)) : 0;
    public static float MoveTowards(float c, float t, float d) => Abs(t - c) <= d ? t : c + Sign(t - c) * d; public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3 - 2 * t); return b * t + a * (1 - t); }
    public static float Repeat(float t, float l) => Clamp(t - Floor(t / l) * l, 0, l); public static float PingPong(float t, float l) { t = Repeat(t, l * 2); return l - Abs(t - l); } public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360); return d > 180 ? d - 360 : d; }
    public static float LerpAngle(float a, float b, float t) => a + DeltaAngle(a, b) * Clamp01(t); public static float MoveTowardsAngle(float c, float t, float d) { float x = DeltaAngle(c, t); return -d < x && x < d ? t : MoveTowards(c, c + x, d); }
    public static bool Approximately(float a, float b) => Abs(b - a) < Max(1E-06f * Max(Abs(a), Abs(b)), Epsilon * 8); public static int ClosestPowerOfTwo(int v) { int n = NextPowerOfTwo(v); return n - v > v - n / 2 ? n / 2 : n; } public static float GammaToLinearSpace(float v) => new Color(v, 0, 0).linear.r; public static float LinearToGammaSpace(float v) => new Color(v, 0, 0).gamma.r; public static bool IsPowerOfTwo(int v) => v > 0 && (v & (v - 1)) == 0; public static int NextPowerOfTwo(int v) { int p = 1; while (p < v) p <<= 1; return p; }
    public static float SmoothDamp(float c, float t, ref float v, float s, float max = Infinity) => SmoothDamp(c, t, ref v, s, max, Time.deltaTime);
    public static float SmoothDamp(float current, float target, ref float vel, float smooth, float max, float dt) { smooth = Max(0.0001f, smooth); float o = 2f / smooth, x = o * dt, e = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x), ch = current - target, orig = target, mc = max * smooth; ch = Clamp(ch, -mc, mc); target = current - ch; float tmp = (vel + o * ch) * dt; vel = (vel - o * tmp) * e; float r = target + (ch + tmp) * e; if (orig - current > 0 == r > orig) { r = orig; vel = dt > 0 ? (r - orig) / dt : 0; } return r; }
    static readonly int[] P = MakePerm(); static int[] MakePerm() { var r = new System.Random(1337); var a = Enumerable.Range(0, 256).ToArray(); for (int i = 255; i > 0; i--) { int j = r.Next(i + 1); (a[i], a[j]) = (a[j], a[i]); } return a.Concat(a).ToArray(); }
    public static float PerlinNoise(float x, float y) { int X = FloorToInt(x) & 255, Y = FloorToInt(y) & 255; x -= Floor(x); y -= Floor(y); static float F(float t) => t * t * t * (t * (t * 6 - 15) + 10); static float G(int h, float x, float y) { h &= 7; float u = h < 4 ? x : y, v = h < 4 ? y : x; return ((h & 1) == 0 ? u : -u) + ((h & 2) == 0 ? v : -v); } float u = F(x), v = F(y); int A = P[X] + Y, B = P[X + 1] + Y; float n = LerpUnclamped(LerpUnclamped(G(P[A], x, y), G(P[B], x - 1, y), u), LerpUnclamped(G(P[A + 1], x, y - 1), G(P[B + 1], x - 1, y - 1), u), v); return Clamp01(n * 0.5f + 0.5f); }
    internal static string S(float f) => f.ToString("0.00", CultureInfo.InvariantCulture);

    public static float PerlinNoise1D(float x)
    {
        return PerlinNoise(x, 0f);
    }

    public static float SmoothDampAngle(float a, float to, ref float v, float time, float max = float.PositiveInfinity, float dt = -1f)
    {
        return SmoothDamp(a, a + DeltaAngle(a, to), ref v, time, max, (dt < 0f) ? Time.deltaTime : dt);
    }

    public static Color CorrelatedColorTemperatureToRGB(float k)
    {
        k = Clamp(k, 1000f, 40000f) / 100f;
        float num = ((k <= 66f) ? 255f : (329.69873f * Pow(k - 60f, -0.13320476f)));
        float num2 = ((k <= 66f) ? (99.4708f * Log(k) - 161.11957f) : (288.12216f * Pow(k - 60f, -0.075514846f)));
        return new Color(b: Clamp01(((k >= 66f) ? 255f : ((k <= 19f) ? 0f : (138.51773f * Log(k - 10f) - 305.0448f))) / 255f), r: Clamp01(num / 255f), g: Clamp01(num2 / 255f)).linear;
    }
}
[Serializable] public struct Vector2 : IEquatable<Vector2> { public static Vector2 Min(Vector2 a, Vector2 b) => new(MathF.Min(a.x, b.x), MathF.Min(a.y, b.y)); public static Vector2 Max(Vector2 a, Vector2 b) => new(MathF.Max(a.x, b.x), MathF.Max(a.y, b.y));
    public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; }
    public static Vector2 zero => default; public static Vector2 one => new(1, 1); public static Vector2 up => new(0, 1); public static Vector2 down => new(0, -1); public static Vector2 left => new(-1, 0); public static Vector2 right => new(1, 0);
    public readonly float sqrMagnitude => x * x + y * y; public readonly float magnitude => MathF.Sqrt(x * x + y * y); public readonly Vector2 normalized { get { float m = magnitude; return m > 1E-05f ? this / m : zero; } } public void Normalize() => this = normalized; public void Set(float a, float b) { x = a; y = b; }
    public float this[int i] { readonly get => i == 0 ? x : i == 1 ? y : throw new IndexOutOfRangeException(); set { if (i == 0) x = value; else if (i == 1) y = value; else throw new IndexOutOfRangeException(); } }
    public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y; public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude; public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { t = Mathf.Clamp01(t); return a + (b - a) * t; } public static Vector2 MoveTowards(Vector2 c, Vector2 t, float d) { var v = t - c; float m = v.magnitude; return m <= d || m == 0 ? t : c + v / m * d; } public static float Angle(Vector2 a, Vector2 b) { float d = MathF.Sqrt(a.sqrMagnitude * b.sqrMagnitude); return d < 1E-15f ? 0 : MathF.Acos(Mathf.Clamp(Dot(a, b) / d, -1, 1)) * Mathf.Rad2Deg; } public static float SignedAngle(Vector2 a, Vector2 b) => Angle(a, b) * Mathf.Sign(a.x * b.y - a.y * b.x); public static Vector2 ClampMagnitude(Vector2 v, float m) => v.sqrMagnitude > m * m ? v.normalized * m : v; public static Vector2 Perpendicular(Vector2 v) => new(-v.y, v.x); public static Vector2 Scale(Vector2 a, Vector2 b) => new(a.x * b.x, a.y * b.y); public static Vector2 Reflect(Vector2 d, Vector2 n) => d - n * (2 * Dot(n, d));
    public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.x + b.x, a.y + b.y); public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.x - b.x, a.y - b.y); public static Vector2 operator -(Vector2 a) => new(-a.x, -a.y); public static Vector2 operator *(Vector2 a, float f) => new(a.x * f, a.y * f); public static Vector2 operator *(float f, Vector2 a) => new(a.x * f, a.y * f); public static Vector2 operator *(Vector2 a, Vector2 b) => new(a.x * b.x, a.y * b.y); public static Vector2 operator /(Vector2 a, float f) => new(a.x / f, a.y / f); public static bool operator ==(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 9.99999944E-11f; public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
    public static implicit operator Vector3(Vector2 v) => new(v.x, v.y, 0); public static implicit operator Vector2(Vector3 v) => new(v.x, v.y); public readonly bool Equals(Vector2 o) => x == o.x && y == o.y; public override readonly bool Equals(object o) => o is Vector2 v && Equals(v); public override readonly int GetHashCode() => HashCode.Combine(x, y); public override readonly string ToString() => $"({Mathf.S(x)}, {Mathf.S(y)})";

    public static Vector2 positiveInfinity => new Vector2(float.PositiveInfinity, float.PositiveInfinity);

    public static Vector2 negativeInfinity => new Vector2(float.NegativeInfinity, float.NegativeInfinity);

    public static Vector2 LerpUnclamped(Vector2 a, Vector2 b, float t)
    {
        return new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
    }

    public static Vector2 SmoothDamp(Vector2 a, Vector2 to, ref Vector2 v, float time, float max = float.PositiveInfinity, float dt = -1f)
    {
        Vector3 v2 = v;
        Vector3 vector = Vector3.SmoothDamp(a, to, ref v2, time, max, (dt < 0f) ? Time.deltaTime : dt);
        v = v2;
        return vector;
    }

    public static float SqrMagnitude(Vector2 a)
    {
        return a.sqrMagnitude;
    }

    public readonly float SqrMagnitude()
    {
        return sqrMagnitude;
    }
}
[Serializable] public struct Vector3 : IEquatable<Vector3> {
    public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; } public Vector3(float x, float y) { this.x = x; this.y = y; z = 0; }
    public static Vector3 zero => default; public static Vector3 one => new(1, 1, 1); public static Vector3 up => new(0, 1, 0); public static Vector3 down => new(0, -1, 0); public static Vector3 left => new(-1, 0, 0); public static Vector3 right => new(1, 0, 0); public static Vector3 forward => new(0, 0, 1); public static Vector3 back => new(0, 0, -1); public static Vector3 positiveInfinity => new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
    public readonly float sqrMagnitude => x * x + y * y + z * z; public readonly float magnitude => MathF.Sqrt(x * x + y * y + z * z); public readonly Vector3 normalized { get { float m = magnitude; return m > 1E-05f ? this / m : zero; } } public void Normalize() => this = normalized; public void Set(float a, float b, float c) { x = a; y = b; z = c; }
    public float this[int i] { readonly get => i switch { 0 => x, 1 => y, 2 => z, _ => throw new IndexOutOfRangeException() }; set { switch (i) { case 0: x = value; break; case 1: y = value; break; case 2: z = value; break; default: throw new IndexOutOfRangeException(); } } }
    public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z; public static Vector3 Cross(Vector3 a, Vector3 b) => new(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude; public static float Magnitude(Vector3 v) => v.magnitude; public static float SqrMagnitude(Vector3 v) => v.sqrMagnitude; public static Vector3 Normalize(Vector3 v) => v.normalized;
    public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => LerpUnclamped(a, b, Mathf.Clamp01(t)); public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) => new(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
    public static Vector3 Slerp(Vector3 a, Vector3 b, float t) { t = Mathf.Clamp01(t); float ma = a.magnitude, mb = b.magnitude; if (ma < 1E-6f || mb < 1E-6f) return LerpUnclamped(a, b, t); Vector3 na = a / ma, nb = b / mb; float d = Mathf.Clamp(Dot(na, nb), -1, 1); if (d > 0.9995f) return LerpUnclamped(a, b, t); float th = MathF.Acos(d) * t; var r = nb - na * d; if (r.sqrMagnitude < 1E-10f) r = Cross(na, MathF.Abs(na.x) < .9f ? right : up); return (na * MathF.Cos(th) + r.normalized * MathF.Sin(th)) * Mathf.LerpUnclamped(ma, mb, t); }
    public static Vector3 MoveTowards(Vector3 c, Vector3 t, float d) { var v = t - c; float m = v.magnitude; return m <= d || m == 0 ? t : c + v / m * d; } public static float Angle(Vector3 a, Vector3 b) { float d = MathF.Sqrt(a.sqrMagnitude * b.sqrMagnitude); return d < 1E-15f ? 0 : MathF.Acos(Mathf.Clamp(Dot(a, b) / d, -1, 1)) * Mathf.Rad2Deg; } public static float SignedAngle(Vector3 a, Vector3 b, Vector3 axis) => Angle(a, b) * Mathf.Sign(Dot(axis, Cross(a, b)));
    public static Vector3 Project(Vector3 v, Vector3 n) { float s = Dot(n, n); return s < Mathf.Epsilon ? zero : n * (Dot(v, n) / s); } public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) => v - Project(v, n); public static Vector3 Reflect(Vector3 d, Vector3 n) => d - n * (2 * Dot(n, d)); public static Vector3 ClampMagnitude(Vector3 v, float m) => v.sqrMagnitude > m * m ? v.normalized * m : v; public static Vector3 Scale(Vector3 a, Vector3 b) => new(a.x * b.x, a.y * b.y, a.z * b.z); public void Scale(Vector3 b) => this = Scale(this, b); public static Vector3 Min(Vector3 a, Vector3 b) => new(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Min(a.z, b.z)); public static Vector3 Max(Vector3 a, Vector3 b) => new(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y), Mathf.Max(a.z, b.z));
    public static Vector3 SmoothDamp(Vector3 c, Vector3 t, ref Vector3 v, float s, float max = float.PositiveInfinity) => SmoothDamp(c, t, ref v, s, max, Time.deltaTime); public static Vector3 SmoothDamp(Vector3 c, Vector3 t, ref Vector3 v, float s, float max, float dt) => new(Mathf.SmoothDamp(c.x, t.x, ref v.x, s, max, dt), Mathf.SmoothDamp(c.y, t.y, ref v.y, s, max, dt), Mathf.SmoothDamp(c.z, t.z, ref v.z, s, max, dt));
    public static Vector3 RotateTowards(Vector3 c, Vector3 t, float rad, float mag) { float a = Angle(c, t) * Mathf.Deg2Rad; var r = a < 1E-6f ? t : Slerp(c.normalized, t.normalized, Mathf.Min(1, rad / a)); return r.normalized * Mathf.MoveTowards(c.magnitude, t.magnitude, mag); }
    public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z); public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z); public static Vector3 operator -(Vector3 a) => new(-a.x, -a.y, -a.z); public static Vector3 operator *(Vector3 a, float f) => new(a.x * f, a.y * f, a.z * f); public static Vector3 operator *(float f, Vector3 a) => new(a.x * f, a.y * f, a.z * f); public static Vector3 operator /(Vector3 a, float f) => new(a.x / f, a.y / f, a.z / f); public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 9.99999944E-11f; public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
    public readonly bool Equals(Vector3 o) => x == o.x && y == o.y && z == o.z; public override readonly bool Equals(object o) => o is Vector3 v && Equals(v); public override readonly int GetHashCode() => HashCode.Combine(x, y, z); public override readonly string ToString() => $"({Mathf.S(x)}, {Mathf.S(y)}, {Mathf.S(z)})";

    public static Vector3 negativeInfinity => new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);

    public static Vector3 SlerpUnclamped(Vector3 a, Vector3 b, float t)
    {
        float num = a.magnitude;
        float num2 = b.magnitude;
        if (num < 1E-06f || num2 < 1E-06f)
        {
            return LerpUnclamped(a, b, t);
        }
        Vector3 vector = a / num;
        Vector3 b2 = b / num2;
        float num3 = MathF.Acos(Mathf.Clamp(Dot(vector, b2), -1f, 1f));
        if (num3 < 0.0001f)
        {
            return LerpUnclamped(a, b, t);
        }
        Vector3 vector2 = Cross(vector, b2);
        if (vector2.sqrMagnitude < 1E-10f)
        {
            vector2 = Cross(vector, (MathF.Abs(vector.y) < 0.9f) ? up : right);
        }
        return Quaternion.AngleAxis(num3 * t * (180f / (float)Math.PI), vector2.normalized) * vector * (num + (num2 - num) * t);
    }

    public static void OrthoNormalize(ref Vector3 n, ref Vector3 t)
    {
        n = n.normalized;
        if (n == zero)
        {
            n = right;
        }
        t -= n * Dot(n, t);
        t = ((t.sqrMagnitude > 1E-12f) ? t.normalized : Cross(n, (MathF.Abs(n.y) < 0.9f) ? up : right).normalized);
    }

    public static void OrthoNormalize(ref Vector3 n, ref Vector3 t, ref Vector3 b)
    {
        OrthoNormalize(ref n, ref t);
        b -= n * Dot(n, b) + t * Dot(t, b);
        b = ((b.sqrMagnitude > 1E-12f) ? b.normalized : Cross(n, t));
    }
}
[Serializable] public struct Vector4 { public static bool operator ==(Vector4 a, Vector4 b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w; public static bool operator !=(Vector4 a, Vector4 b) => !(a == b); public override readonly bool Equals(object o) => o is Vector4 v && this == v; public override readonly int GetHashCode() => HashCode.Combine(x, y, z, w); public static Vector4 Lerp(Vector4 a, Vector4 b, float t) { t = Mathf.Clamp01(t); return new(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t, a.w + (b.w - a.w) * t); } public float x, y, z, w; public Vector4(float x, float y, float z, float w = 0) { this.x = x; this.y = y; this.z = z; this.w = w; } public static Vector4 operator -(Vector4 a) => new(-a.x, -a.y, -a.z, -a.w); public static Vector4 operator /(Vector4 a, float k) => new(a.x / k, a.y / k, a.z / k, a.w / k); public static Vector4 zero => default; public static Vector4 one => new(1, 1, 1, 1); public float this[int i] { readonly get => i switch { 0 => x, 1 => y, 2 => z, 3 => w, _ => throw new IndexOutOfRangeException() }; set { switch (i) { case 0: x = value; break; case 1: y = value; break; case 2: z = value; break; case 3: w = value; break; default: throw new IndexOutOfRangeException(); } } } public static float Dot(Vector4 a, Vector4 b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w; public static Vector4 operator +(Vector4 a, Vector4 b) => new(a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w); public static Vector4 operator -(Vector4 a, Vector4 b) => new(a.x - b.x, a.y - b.y, a.z - b.z, a.w - b.w); public static Vector4 operator *(Vector4 a, float f) => new(a.x * f, a.y * f, a.z * f, a.w * f); public static implicit operator Vector4(Vector3 v) => new(v.x, v.y, v.z, 0); public static implicit operator Vector3(Vector4 v) => new(v.x, v.y, v.z); public static implicit operator Vector4(Color c) => new(c.r, c.g, c.b, c.a); public override readonly string ToString() => $"({Mathf.S(x)}, {Mathf.S(y)}, {Mathf.S(z)}, {Mathf.S(w)})"; 
    public readonly float magnitude => MathF.Sqrt(sqrMagnitude);

    public readonly float sqrMagnitude => x * x + y * y + z * z + w * w;

    public readonly Vector4 normalized
    {
        get
        {
            float num = magnitude;
            if (!(num > 1E-05f))
            {
                return default;
            }
            return this / num;
        }
    }

    public void Normalize()
    {
        this = normalized;
    }

    public static Vector4 Normalize(Vector4 a)
    {
        return a.normalized;
    }

    public void Set(float x, float y, float z, float w)
    {
        this.x = x;
        this.y = y;
        this.z = z;
        this.w = w;
    }

    public void Scale(Vector4 s)
    {
        this = Scale(this, s);
    }

    public static Vector4 Scale(Vector4 a, Vector4 b)
    {
        return new Vector4(a.x * b.x, a.y * b.y, a.z * b.z, a.w * b.w);
    }

    public static float Distance(Vector4 a, Vector4 b)
    {
        return (a - b).magnitude;
    }

    public static float Magnitude(Vector4 a)
    {
        return a.magnitude;
    }

    public static float SqrMagnitude(Vector4 a)
    {
        return a.sqrMagnitude;
    }

    public static Vector4 LerpUnclamped(Vector4 a, Vector4 b, float t)
    {
        return new Vector4(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t, a.w + (b.w - a.w) * t);
    }

    public static Vector4 Max(Vector4 a, Vector4 b)
    {
        return new Vector4(MathF.Max(a.x, b.x), MathF.Max(a.y, b.y), MathF.Max(a.z, b.z), MathF.Max(a.w, b.w));
    }

    public static Vector4 Min(Vector4 a, Vector4 b)
    {
        return new Vector4(MathF.Min(a.x, b.x), MathF.Min(a.y, b.y), MathF.Min(a.z, b.z), MathF.Min(a.w, b.w));
    }

    public static Vector4 MoveTowards(Vector4 a, Vector4 b, float d)
    {
        Vector4 vector = b - a;
        float num = vector.magnitude;
        if (!(num <= d) && num != 0f)
        {
            return a + vector * (d / num);
        }
        return b;
    }

    public static Vector4 Project(Vector4 a, Vector4 b)
    {
        return b * (Dot(a, b) / Dot(b, b));
    }
}
[Serializable] public struct Vector2Int { public int x, y; public Vector2Int(int x, int y) { this.x = x; this.y = y; } public static Vector2Int zero => default; public static Vector2Int one => new(1, 1); public static Vector2Int up => new(0, 1); public static Vector2Int down => new(0, -1); public static Vector2Int left => new(-1, 0); public static Vector2Int right => new(1, 0); public static Vector2Int operator +(Vector2Int a, Vector2Int b) => new(a.x + b.x, a.y + b.y); public static Vector2Int operator -(Vector2Int a, Vector2Int b) => new(a.x - b.x, a.y - b.y); public static bool operator ==(Vector2Int a, Vector2Int b) => a.x == b.x && a.y == b.y; public static bool operator !=(Vector2Int a, Vector2Int b) => !(a == b); public static implicit operator Vector2(Vector2Int v) => new(v.x, v.y); public override readonly bool Equals(object o) => o is Vector2Int v && this == v; public override readonly int GetHashCode() => HashCode.Combine(x, y); public override readonly string ToString() => $"({x}, {y})"; 
    public readonly float magnitude => MathF.Sqrt(sqrMagnitude);

    public readonly int sqrMagnitude => x * x + y * y;

    public int this[int i]
    {
        readonly get
        {
            return i switch
            {
                1 => y, 
                0 => x, 
                _ => throw new IndexOutOfRangeException(), 
            };
        }
        set
        {
            switch (i)
            {
            case 0:
                x = value;
                break;
            case 1:
                y = value;
                break;
            default:
                throw new IndexOutOfRangeException();
            }
        }
    }

    public void Set(int x, int y)
    {
        this.x = x;
        this.y = y;
    }

    public void Scale(Vector2Int s)
    {
        x *= s.x;
        y *= s.y;
    }

    public static Vector2Int Scale(Vector2Int a, Vector2Int b)
    {
        return new Vector2Int(a.x * b.x, a.y * b.y);
    }

    public void Clamp(Vector2Int lo, Vector2Int hi)
    {
        x = Math.Clamp(x, lo.x, hi.x);
        y = Math.Clamp(y, lo.y, hi.y);
    }

    public static float Distance(Vector2Int a, Vector2Int b)
    {
        return (a - b).magnitude;
    }

    public static Vector2Int Max(Vector2Int a, Vector2Int b)
    {
        return new Vector2Int(Math.Max(a.x, b.x), Math.Max(a.y, b.y));
    }

    public static Vector2Int Min(Vector2Int a, Vector2Int b)
    {
        return new Vector2Int(Math.Min(a.x, b.x), Math.Min(a.y, b.y));
    }

    public static Vector2Int FloorToInt(Vector2 v)
    {
        return new Vector2Int(Mathf.FloorToInt(v.x), Mathf.FloorToInt(v.y));
    }

    public static Vector2Int CeilToInt(Vector2 v)
    {
        return new Vector2Int(Mathf.CeilToInt(v.x), Mathf.CeilToInt(v.y));
    }

    public static Vector2Int RoundToInt(Vector2 v)
    {
        return new Vector2Int(Mathf.RoundToInt(v.x), Mathf.RoundToInt(v.y));
    }

    public static Vector2Int operator *(Vector2Int a, Vector2Int b)
    {
        return new Vector2Int(a.x * b.x, a.y * b.y);
    }

    public static explicit operator Vector3Int(Vector2Int v)
    {
        return new Vector3Int(v.x, v.y);
    }
}
[Serializable] public struct Vector3Int { public int x, y, z; public Vector3Int(int x, int y, int z = 0) { this.x = x; this.y = y; this.z = z; } public static Vector3Int zero => default; public static Vector3Int one => new(1, 1, 1); public static Vector3Int operator +(Vector3Int a, Vector3Int b) => new(a.x + b.x, a.y + b.y, a.z + b.z); public static Vector3Int operator -(Vector3Int a, Vector3Int b) => new(a.x - b.x, a.y - b.y, a.z - b.z); public static bool operator ==(Vector3Int a, Vector3Int b) => a.x == b.x && a.y == b.y && a.z == b.z; public static bool operator !=(Vector3Int a, Vector3Int b) => !(a == b); public static implicit operator Vector3(Vector3Int v) => new(v.x, v.y, v.z); public override readonly bool Equals(object o) => o is Vector3Int v && this == v; public override readonly int GetHashCode() => HashCode.Combine(x, y, z); public override readonly string ToString() => $"({x}, {y}, {z})"; 
    public readonly float magnitude => MathF.Sqrt(sqrMagnitude);

    public readonly int sqrMagnitude => x * x + y * y + z * z;

    public static Vector3Int up => new Vector3Int(0, 1);

    public static Vector3Int down => new Vector3Int(0, -1);

    public static Vector3Int left => new Vector3Int(-1, 0);

    public static Vector3Int right => new Vector3Int(1, 0);

    public static Vector3Int forward => new Vector3Int(0, 0, 1);

    public static Vector3Int back => new Vector3Int(0, 0, -1);

    public int this[int i]
    {
        readonly get
        {
            return i switch
            {
                2 => z, 
                1 => y, 
                0 => x, 
                _ => throw new IndexOutOfRangeException(), 
            };
        }
        set
        {
            switch (i)
            {
            case 0:
                x = value;
                break;
            case 1:
                y = value;
                break;
            case 2:
                z = value;
                break;
            default:
                throw new IndexOutOfRangeException();
            }
        }
    }

    public void Set(int x, int y, int z)
    {
        this.x = x;
        this.y = y;
        this.z = z;
    }

    public void Scale(Vector3Int s)
    {
        x *= s.x;
        y *= s.y;
        z *= s.z;
    }

    public static Vector3Int Scale(Vector3Int a, Vector3Int b)
    {
        return new Vector3Int(a.x * b.x, a.y * b.y, a.z * b.z);
    }

    public void Clamp(Vector3Int lo, Vector3Int hi)
    {
        x = Math.Clamp(x, lo.x, hi.x);
        y = Math.Clamp(y, lo.y, hi.y);
        z = Math.Clamp(z, lo.z, hi.z);
    }

    public static float Distance(Vector3Int a, Vector3Int b)
    {
        return (a - b).magnitude;
    }

    public static Vector3Int Max(Vector3Int a, Vector3Int b)
    {
        return new Vector3Int(Math.Max(a.x, b.x), Math.Max(a.y, b.y), Math.Max(a.z, b.z));
    }

    public static Vector3Int Min(Vector3Int a, Vector3Int b)
    {
        return new Vector3Int(Math.Min(a.x, b.x), Math.Min(a.y, b.y), Math.Min(a.z, b.z));
    }

    public static Vector3Int FloorToInt(Vector3 v)
    {
        return new Vector3Int(Mathf.FloorToInt(v.x), Mathf.FloorToInt(v.y), Mathf.FloorToInt(v.z));
    }

    public static Vector3Int CeilToInt(Vector3 v)
    {
        return new Vector3Int(Mathf.CeilToInt(v.x), Mathf.CeilToInt(v.y), Mathf.CeilToInt(v.z));
    }

    public static Vector3Int RoundToInt(Vector3 v)
    {
        return new Vector3Int(Mathf.RoundToInt(v.x), Mathf.RoundToInt(v.y), Mathf.RoundToInt(v.z));
    }

    public static Vector3Int operator *(Vector3Int a, Vector3Int b)
    {
        return new Vector3Int(a.x * b.x, a.y * b.y, a.z * b.z);
    }

    public static explicit operator Vector2Int(Vector3Int v)
    {
        return new Vector2Int(v.x, v.y);
    }
}
[Serializable] public struct Quaternion : IEquatable<Quaternion> {
    public float x, y, z, w; public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } public static Quaternion identity => new(0, 0, 0, 1);
    public static Quaternion AngleAxis(float deg, Vector3 axis) { axis = axis.normalized; float h = deg * Mathf.Deg2Rad * .5f, s = MathF.Sin(h); return axis == Vector3.zero ? identity : new(axis.x * s, axis.y * s, axis.z * s, MathF.Cos(h)); }
    public static Quaternion Euler(float x, float y, float z) { x *= Mathf.Deg2Rad * .5f; y *= Mathf.Deg2Rad * .5f; z *= Mathf.Deg2Rad * .5f; float sx = MathF.Sin(x), cx = MathF.Cos(x), sy = MathF.Sin(y), cy = MathF.Cos(y), sz = MathF.Sin(z), cz = MathF.Cos(z); return new(cy * sx * cz + sy * cx * sz, sy * cx * cz - cy * sx * sz, cy * cx * sz - sy * sx * cz, cy * cx * cz + sy * sx * sz); } public static Quaternion Euler(Vector3 e) => Euler(e.x, e.y, e.z);
    public Vector3 eulerAngles
{
    readonly get
    {
        double num = x;
        double num2 = y;
        double num3 = z;
        double num4 = w;
        double num5 = Math.Sqrt(num * num + num2 * num2 + num3 * num3 + num4 * num4);
        if (num5 < 1E-12)
        {
            return default;
        }
        num /= num5;
        num2 /= num5;
        num3 /= num5;
        num4 /= num5;
        double num6 = 2.0 * (num4 * num - num2 * num3);
        double num7 = 2.0 * (num4 * num2 + num * num3);
        double num8 = 1.0 - 2.0 * (num * num + num2 * num2);
        double num9 = Math.Sqrt(num7 * num7 + num8 * num8);
        float a;
        float a2;
        float a3;
        if (num9 < 0.0001)
        {
            a = MathF.CopySign(90f, (float)num6);
            a2 = (float)(2.0 * Math.Atan2(num2, num4) * (180.0 / Math.PI));
            a3 = 0f;
        }
        else
        {
            a = (float)(Math.Atan2(num6, num9) * (180.0 / Math.PI));
            a2 = (float)(Math.Atan2(num7, num8) * (180.0 / Math.PI));
            a3 = (float)(Math.Atan2(2.0 * (num4 * num3 + num * num2), 1.0 - 2.0 * (num * num + num3 * num3)) * (180.0 / Math.PI));
        }
        return new Vector3(N(a), N(a2), N(a3));
        static float N(float num10)
        {
            num10 %= 360f;
            if (num10 < 0f)
            {
                num10 += 360f;
            }
            if (!(num10 > 359.9999f) && !(num10 < 5E-05f))
            {
                return num10;
            }
            return 0f;
        }
    }
    set
    {
        this = Euler(value);
    }
}
    public readonly Quaternion normalized { get { float m = MathF.Sqrt(x * x + y * y + z * z + w * w); return m < 1E-10f ? identity : new(x / m, y / m, z / m, w / m); } }
    public static float Dot(Quaternion a, Quaternion b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w; public static float Angle(Quaternion a, Quaternion b) { float d = Mathf.Min(MathF.Abs(Dot(a, b)), 1); return d > 0.999999f ? 0 : MathF.Acos(d) * 2 * Mathf.Rad2Deg; } public static Quaternion Inverse(Quaternion q) { float n = Dot(q, q); return n == 0 ? identity : new(-q.x / n, -q.y / n, -q.z / n, q.w / n); }
    public static Quaternion Slerp(Quaternion a, Quaternion b, float t) => SlerpUnclamped(a, b, Mathf.Clamp01(t)); public static Quaternion SlerpUnclamped(Quaternion a, Quaternion b, float t) { float d = Dot(a, b); if (d < 0) { b = new(-b.x, -b.y, -b.z, -b.w); d = -d; } float s0, s1; if (d > 0.9995f) { s0 = 1 - t; s1 = t; } else { float th = MathF.Acos(d), s = MathF.Sin(th); s0 = MathF.Sin((1 - t) * th) / s; s1 = MathF.Sin(t * th) / s; } return new Quaternion(a.x * s0 + b.x * s1, a.y * s0 + b.y * s1, a.z * s0 + b.z * s1, a.w * s0 + b.w * s1).normalized; } public static Quaternion Lerp(Quaternion a, Quaternion b, float t) { t = Mathf.Clamp01(t); float s = Dot(a, b) < 0 ? -t : t, u = 1 - t; return new Quaternion(a.x * u + b.x * s, a.y * u + b.y * s, a.z * u + b.z * s, a.w * u + b.w * s).normalized; } public static Quaternion RotateTowards(Quaternion a, Quaternion b, float d) { float g = Angle(a, b); return g == 0 ? b : SlerpUnclamped(a, b, Mathf.Min(1, d / g)); }
    public static Quaternion LookRotation(Vector3 f) => LookRotation(f, Vector3.up); public static Quaternion LookRotation(Vector3 f, Vector3 up) { f = f.normalized; if (f == Vector3.zero) return identity; var r = Vector3.Cross(up, f); if (r.sqrMagnitude < 1E-8f) return FromToRotation(Vector3.forward, f); r = r.normalized; return FromBasis(r, Vector3.Cross(f, r), f); }
    internal static Quaternion FromBasis(Vector3 r, Vector3 u, Vector3 f) { float t = r.x + u.y + f.z; Quaternion q; if (t > 0) { float s = MathF.Sqrt(t + 1) * 2; q = new((u.z - f.y) / s, (f.x - r.z) / s, (r.y - u.x) / s, s / 4); } else if (r.x > u.y && r.x > f.z) { float s = MathF.Sqrt(1 + r.x - u.y - f.z) * 2; q = new(s / 4, (r.y + u.x) / s, (f.x + r.z) / s, (u.z - f.y) / s); } else if (u.y > f.z) { float s = MathF.Sqrt(1 + u.y - r.x - f.z) * 2; q = new((r.y + u.x) / s, s / 4, (u.z + f.y) / s, (f.x - r.z) / s); } else { float s = MathF.Sqrt(1 + f.z - r.x - u.y) * 2; q = new((f.x + r.z) / s, (u.z + f.y) / s, s / 4, (r.y - u.x) / s); } return q.normalized; }
    public static Quaternion FromToRotation(Vector3 a, Vector3 b) { a = a.normalized; b = b.normalized; float d = Vector3.Dot(a, b); if (d < -0.999999f) return AngleAxis(180, Vector3.Cross(MathF.Abs(a.x) < .9f ? Vector3.right : Vector3.up, a)); var c = Vector3.Cross(a, b); return new Quaternion(c.x, c.y, c.z, 1 + d).normalized; }
    public readonly void ToAngleAxis(out float angle, out Vector3 axis) { var q = normalized; angle = 2 * MathF.Acos(Mathf.Clamp(q.w, -1, 1)) * Mathf.Rad2Deg; float s = MathF.Sqrt(1 - q.w * q.w); axis = s < 1E-4f ? Vector3.right : new(q.x / s, q.y / s, q.z / s); }
    public static Quaternion operator *(Quaternion a, Quaternion b) => new(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z, a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z); public static Vector3 operator *(Quaternion q, Vector3 v) { var u = new Vector3(q.x, q.y, q.z); var t = Vector3.Cross(u, v) * 2; return v + t * q.w + Vector3.Cross(u, t); } public static bool operator ==(Quaternion a, Quaternion b) => Dot(a, b) > 0.999999f; public static bool operator !=(Quaternion a, Quaternion b) => !(a == b); public readonly bool Equals(Quaternion o) => x == o.x && y == o.y && z == o.z && w == o.w; public override readonly bool Equals(object o) => o is Quaternion q && Equals(q); public override readonly int GetHashCode() => HashCode.Combine(x, y, z, w); public override readonly string ToString() => $"({x:0.00000}, {y:0.00000}, {z:0.00000}, {w:0.00000})";

    public float this[int i]
    {
        readonly get
        {
            return i switch
            {
                0 => x, 
                1 => y, 
                2 => z, 
                3 => w, 
                _ => throw new IndexOutOfRangeException(), 
            };
        }
        set
        {
            switch (i)
            {
            case 0:
                x = value;
                break;
            case 1:
                y = value;
                break;
            case 2:
                z = value;
                break;
            case 3:
                w = value;
                break;
            default:
                throw new IndexOutOfRangeException();
            }
        }
    }

    public void Normalize()
    {
        this = normalized;
    }

    public static Quaternion Normalize(Quaternion q)
    {
        return q.normalized;
    }

    public void Set(float x, float y, float z, float w)
    {
        this.x = x;
        this.y = y;
        this.z = z;
        this.w = w;
    }

    public void SetFromToRotation(Vector3 a, Vector3 b)
    {
        this = FromToRotation(a, b);
    }

    public void SetLookRotation(Vector3 f)
    {
        this = LookRotation(f);
    }

    public void SetLookRotation(Vector3 f, Vector3 up)
    {
        this = LookRotation(f, up);
    }

    public static Quaternion LerpUnclamped(Quaternion a, Quaternion b, float t)
    {
        float num = ((!(Dot(a, b) < 0f)) ? 1 : (-1));
        return new Quaternion(a.x + (b.x * num - a.x) * t, a.y + (b.y * num - a.y) * t, a.z + (b.z * num - a.z) * t, a.w + (b.w * num - a.w) * t).normalized;
    }
}
/// Column-major, like GL. m[row, column].
[Serializable, StructLayout(LayoutKind.Sequential)] public struct Matrix4x4 {
    public float m00, m10, m20, m30, m01, m11, m21, m31, m02, m12, m22, m32, m03, m13, m23, m33;
    public static Matrix4x4 identity => new() { m00 = 1, m11 = 1, m22 = 1, m33 = 1 };
    public static Matrix4x4 TRS(Vector3 t, Quaternion q, Vector3 s) { float x2 = q.x * 2, y2 = q.y * 2, z2 = q.z * 2, xx = q.x * x2, yy = q.y * y2, zz = q.z * z2, xy = q.x * y2, xz = q.x * z2, yz = q.y * z2, wx = q.w * x2, wy = q.w * y2, wz = q.w * z2; return new() { m00 = (1 - yy - zz) * s.x, m10 = (xy + wz) * s.x, m20 = (xz - wy) * s.x, m01 = (xy - wz) * s.y, m11 = (1 - xx - zz) * s.y, m21 = (yz + wx) * s.y, m02 = (xz + wy) * s.z, m12 = (yz - wx) * s.z, m22 = (1 - xx - yy) * s.z, m03 = t.x, m13 = t.y, m23 = t.z, m33 = 1 }; }
    public static Matrix4x4 Translate(Vector3 v) => TRS(v, Quaternion.identity, Vector3.one); public static Matrix4x4 Rotate(Quaternion q) => TRS(Vector3.zero, q, Vector3.one); public static Matrix4x4 Scale(Vector3 v) => TRS(Vector3.zero, Quaternion.identity, v);
    public static Matrix4x4 Perspective(float fov, float aspect, float n, float f) { float c = 1 / MathF.Tan(fov * Mathf.Deg2Rad / 2); return new() { m00 = c / aspect, m11 = c, m22 = -(f + n) / (f - n), m23 = -2 * f * n / (f - n), m32 = -1 }; } public static Matrix4x4 Ortho(float l, float r, float b, float t, float n, float f) => new() { m00 = 2 / (r - l), m11 = 2 / (t - b), m22 = -2 / (f - n), m03 = -(r + l) / (r - l), m13 = -(t + b) / (t - b), m23 = -(f + n) / (f - n), m33 = 1 };
    public static Matrix4x4 operator *(in Matrix4x4 a, in Matrix4x4 b) { Unsafe.SkipInit(out Matrix4x4 r); ref float A = ref Unsafe.AsRef(in a.m00), B = ref Unsafe.AsRef(in b.m00), R = ref r.m00; for (int c = 0; c < 4; c++) for (int w = 0; w < 4; w++) Unsafe.Add(ref R, c * 4 + w) = Unsafe.Add(ref A, w) * Unsafe.Add(ref B, c * 4) + Unsafe.Add(ref A, 4 + w) * Unsafe.Add(ref B, c * 4 + 1) + Unsafe.Add(ref A, 8 + w) * Unsafe.Add(ref B, c * 4 + 2) + Unsafe.Add(ref A, 12 + w) * Unsafe.Add(ref B, c * 4 + 3); return r; }
    public static Vector4 operator *(in Matrix4x4 m, Vector4 v) => new(m.m00 * v.x + m.m01 * v.y + m.m02 * v.z + m.m03 * v.w, m.m10 * v.x + m.m11 * v.y + m.m12 * v.z + m.m13 * v.w, m.m20 * v.x + m.m21 * v.y + m.m22 * v.z + m.m23 * v.w, m.m30 * v.x + m.m31 * v.y + m.m32 * v.z + m.m33 * v.w);
    public readonly Vector3 MultiplyPoint3x4(Vector3 v) => new(m00 * v.x + m01 * v.y + m02 * v.z + m03, m10 * v.x + m11 * v.y + m12 * v.z + m13, m20 * v.x + m21 * v.y + m22 * v.z + m23); public readonly Vector3 MultiplyPoint(Vector3 v) { var p = MultiplyPoint3x4(v); float w = m30 * v.x + m31 * v.y + m32 * v.z + m33; return MathF.Abs(w) > 1E-12f ? p / w : p; } public readonly Vector3 MultiplyVector(Vector3 v) => new(m00 * v.x + m01 * v.y + m02 * v.z, m10 * v.x + m11 * v.y + m12 * v.z, m20 * v.x + m21 * v.y + m22 * v.z);
    public readonly float determinant { get { float a = m22 * m33 - m23 * m32, b = m21 * m33 - m23 * m31, c = m21 * m32 - m22 * m31, d = m20 * m33 - m23 * m30, e = m20 * m32 - m22 * m30, f = m20 * m31 - m21 * m30; return m00 * (m11 * a - m12 * b + m13 * c) - m01 * (m10 * a - m12 * d + m13 * e) + m02 * (m10 * b - m11 * d + m13 * f) - m03 * (m10 * c - m11 * e + m12 * f); } }
    public readonly Matrix4x4 inverse { get { var s = new System.Numerics.Matrix4x4(m00, m10, m20, m30, m01, m11, m21, m31, m02, m12, m22, m32, m03, m13, m23, m33); return System.Numerics.Matrix4x4.Invert(s, out var r) ? new() { m00 = r.M11, m10 = r.M12, m20 = r.M13, m30 = r.M14, m01 = r.M21, m11 = r.M22, m21 = r.M23, m31 = r.M24, m02 = r.M31, m12 = r.M32, m22 = r.M33, m32 = r.M34, m03 = r.M41, m13 = r.M42, m23 = r.M43, m33 = r.M44 } : default; } }
    public readonly Vector4 GetColumn(int i) => i switch { 0 => new(m00, m10, m20, m30), 1 => new(m01, m11, m21, m31), 2 => new(m02, m12, m22, m32), _ => new(m03, m13, m23, m33) }; public readonly Vector4 GetRow(int i) => i switch { 0 => new(m00, m01, m02, m03), 1 => new(m10, m11, m12, m13), 2 => new(m20, m21, m22, m23), _ => new(m30, m31, m32, m33) };

    public Quaternion rotation
    {
        get
        {
            Vector3 f = new Vector3(m02, m12, m22);
            Vector3 up = new Vector3(m01, m11, m21);
            if (!(f.sqrMagnitude < 1E-12f))
            {
                return Quaternion.LookRotation(f, up);
            }
            return Quaternion.identity;
        }
    }

    public Vector3 lossyScale => new Vector3(new Vector3(m00, m10, m20).magnitude, new Vector3(m01, m11, m21).magnitude, new Vector3(m02, m12, m22).magnitude);

    public float this[int r, int c]
    {
        readonly get
        {
            return (r * 4 + c) switch
            {
                0 => m00, 
                1 => m01, 
                2 => m02, 
                3 => m03, 
                4 => m10, 
                5 => m11, 
                6 => m12, 
                7 => m13, 
                8 => m20, 
                9 => m21, 
                10 => m22, 
                11 => m23, 
                12 => m30, 
                13 => m31, 
                14 => m32, 
                15 => m33, 
                _ => throw new IndexOutOfRangeException("Invalid matrix index!"), 
            };
        }
        set
        {
            switch (r * 4 + c)
            {
            case 0:
                m00 = value;
                break;
            case 1:
                m01 = value;
                break;
            case 2:
                m02 = value;
                break;
            case 3:
                m03 = value;
                break;
            case 4:
                m10 = value;
                break;
            case 5:
                m11 = value;
                break;
            case 6:
                m12 = value;
                break;
            case 7:
                m13 = value;
                break;
            case 8:
                m20 = value;
                break;
            case 9:
                m21 = value;
                break;
            case 10:
                m22 = value;
                break;
            case 11:
                m23 = value;
                break;
            case 12:
                m30 = value;
                break;
            case 13:
                m31 = value;
                break;
            case 14:
                m32 = value;
                break;
            case 15:
                m33 = value;
                break;
            default:
                throw new IndexOutOfRangeException("Invalid matrix index!");
            }
        }
    }

    public float this[int i]
    {
        readonly get
        {
            return this[i % 4, i / 4];
        }
        set
        {
            this[i % 4, i / 4] = value;
        }
    }

    public readonly bool isIdentity => Equals(identity);

    public readonly Matrix4x4 transpose => new Matrix4x4
    {
        m00 = m00,
        m01 = m10,
        m02 = m20,
        m03 = m30,
        m10 = m01,
        m11 = m11,
        m12 = m21,
        m13 = m31,
        m20 = m02,
        m21 = m12,
        m22 = m22,
        m23 = m32,
        m30 = m03,
        m31 = m13,
        m32 = m23,
        m33 = m33
    };

    public static Matrix4x4 zero => default;

    public void SetRow(int i, Vector4 v)
    {
        this[i, 0] = v.x;
        this[i, 1] = v.y;
        this[i, 2] = v.z;
        this[i, 3] = v.w;
    }

    public void SetColumn(int i, Vector4 v)
    {
        this[0, i] = v.x;
        this[1, i] = v.y;
        this[2, i] = v.z;
        this[3, i] = v.w;
    }

    public readonly Vector3 GetPosition()
    {
        return new Vector3(m03, m13, m23);
    }

    public readonly Plane TransformPlane(Plane p)
    {
        Matrix4x4 matrix4x = inverse;
        float x = p.normal.x;
        float y = p.normal.y;
        float z = p.normal.z;
        float distance = p.distance;
        Vector3 normal = new Vector3(matrix4x.m00 * x + matrix4x.m10 * y + matrix4x.m20 * z + matrix4x.m30 * distance, matrix4x.m01 * x + matrix4x.m11 * y + matrix4x.m21 * z + matrix4x.m31 * distance, matrix4x.m02 * x + matrix4x.m12 * y + matrix4x.m22 * z + matrix4x.m32 * distance);
        return new Plane
        {
            normal = normal,
            distance = matrix4x.m03 * x + matrix4x.m13 * y + matrix4x.m23 * z + matrix4x.m33 * distance
        };
    }

    public void SetTRS(Vector3 p, Quaternion r, Vector3 s)
    {
        this = TRS(p, r, s);
    }

    public readonly bool ValidTRS()
    {
        if (m30 == 0f && m31 == 0f && m32 == 0f)
        {
            return m33 == 1f;
        }
        return false;
    }

    public static Matrix4x4 LookAt(Vector3 from, Vector3 to, Vector3 up)
    {
        return TRS(from, Quaternion.LookRotation(to - from, up), Vector3.one);
    }

    public static Matrix4x4 Frustum(float l, float r, float b, float t, float n, float f)
    {
        return new Matrix4x4
        {
            m00 = 2f * n / (r - l),
            m02 = (r + l) / (r - l),
            m11 = 2f * n / (t - b),
            m12 = (t + b) / (t - b),
            m22 = (0f - (f + n)) / (f - n),
            m23 = -2f * f * n / (f - n),
            m32 = -1f
        };
    }

    public static bool Inverse3DAffine(Matrix4x4 a, ref Matrix4x4 o)
    {
        if (MathF.Abs(a.determinant) < 1E-25f)
        {
            return false;
        }
        o = a.inverse;
        return true;
    }

    public static Matrix4x4 Inverse(Matrix4x4 m)
    {
        return m.inverse;
    }

    public static Matrix4x4 Transpose(Matrix4x4 m)
    {
        return m.transpose;
    }
}
[Serializable] public struct Color {  public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; } public static Color white => new(1, 1, 1); public static Color black => new(0, 0, 0); public static Color red => new(1, 0, 0); public static Color green => new(0, 1, 0); public static Color blue => new(0, 0, 1); public static Color yellow => new(1, .92156863f, .015686275f); public static Color cyan => new(0, 1, 1); public static Color magenta => new(1, 0, 1); public static Color gray => new(.5f, .5f, .5f); public static Color grey => gray; public static Color clear => default;
    public readonly Color linear { get { static float L(float c) => c <= .04045f ? c / 12.92f : MathF.Pow((c + .055f) / 1.055f, 2.4f); return new(L(r), L(g), L(b), a); } } public readonly Color gamma { get { static float G(float c) => c <= .0031308f ? c * 12.92f : 1.055f * MathF.Pow(c, 1 / 2.4f) - .055f; return new(G(r), G(g), G(b), a); } } public readonly float grayscale => .299f * r + .587f * g + .114f * b; public static Color Lerp(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t); }
    public static Color HSVToRGB(float h, float s, float v) { h = Mathf.Repeat(h, 1) * 6; int i = (int)h; float f = h - i, p = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f)); return (i % 6) switch { 0 => new(v, t, p), 1 => new(q, v, p), 2 => new(p, v, t), 3 => new(p, q, v), 4 => new(t, p, v), _ => new(v, p, q) }; } public static void RGBToHSV(Color c, out float h, out float s, out float v) { float mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), mn = Mathf.Min(c.r, Mathf.Min(c.g, c.b)), d = mx - mn; v = mx; s = mx == 0 ? 0 : d / mx; h = d == 0 ? 0 : mx == c.r ? (c.g - c.b) / d : mx == c.g ? 2 + (c.b - c.r) / d : 4 + (c.r - c.g) / d; h = Mathf.Repeat(h / 6, 1); }
    public static Color operator *(Color a, float f) => new(a.r * f, a.g * f, a.b * f, a.a * f); public static Color operator *(Color a, Color b) => new(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a); public static Color operator +(Color a, Color b) => new(a.r + b.r, a.g + b.g, a.b + b.b, a.a + b.a); public static Color operator -(Color a, Color b) => new(a.r - b.r, a.g - b.g, a.b - b.b, a.a - b.a); public static bool operator ==(Color a, Color b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a; public static bool operator !=(Color a, Color b) => !(a == b); public override readonly string ToString() => $"RGBA({r:0.000}, {g:0.000}, {b:0.000}, {a:0.000})"; 
    public float r;

    public float g;

    public float b;

    public float a;

    public readonly float maxColorComponent => MathF.Max(r, MathF.Max(g, b));

    public float this[int i]
    {
        readonly get
        {
            return i switch
            {
                0 => r, 
                1 => g, 
                2 => b, 
                3 => a, 
                _ => throw new IndexOutOfRangeException(), 
            };
        }
        set
        {
            switch (i)
            {
            case 0:
                r = value;
                break;
            case 1:
                g = value;
                break;
            case 2:
                b = value;
                break;
            case 3:
                a = value;
                break;
            default:
                throw new IndexOutOfRangeException();
            }
        }
    }

    public static Color LerpUnclamped(Color a, Color b, float t)
    {
        return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
    }
}
[Serializable] public struct Rect { public readonly bool Overlaps(Rect o) => o.xMax > x && o.x < xMax && o.yMax > y && o.y < yMax; public float x, y, width, height; public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; } public float xMin
{
    readonly get
    {
        return x;
    }
    set
    {
        float num = xMax;
        x = value;
        width = num - x;
    }
} public float yMin
{
    readonly get
    {
        return y;
    }
    set
    {
        float num = yMax;
        y = value;
        height = num - y;
    }
} public float xMax
{
    readonly get
    {
        return x + width;
    }
    set
    {
        width = value - x;
    }
} public float yMax
{
    readonly get
    {
        return y + height;
    }
    set
    {
        height = value - y;
    }
} public Vector2 center
{
    readonly get
    {
        return new Vector2(x + width / 2f, y + height / 2f);
    }
    set
    {
        x = value.x - width / 2f;
        y = value.y - height / 2f;
    }
} public Vector2 size
{
    readonly get
    {
        return new Vector2(width, height);
    }
    set
    {
        width = value.x;
        height = value.y;
    }
} public readonly bool Contains(Vector2 p) => p.x >= x && p.x < xMax && p.y >= y && p.y < yMax; 
    public Vector2 min
    {
        readonly get
        {
            return new Vector2(x, y);
        }
        set
        {
            xMin = value.x;
            yMin = value.y;
        }
    }

    public Vector2 max
    {
        readonly get
        {
            return new Vector2(xMax, yMax);
        }
        set
        {
            xMax = value.x;
            yMax = value.y;
        }
    }

    public Vector2 position
    {
        readonly get
        {
            return new Vector2(x, y);
        }
        set
        {
            x = value.x;
            y = value.y;
        }
    }

    public static Rect zero => default;

    public Rect(Vector2 p, Vector2 s)
        : this(p.x, p.y, s.x, s.y)
    {
    }

    public Rect(Rect o)
        : this(o.x, o.y, o.width, o.height)
    {
    }

    public void Set(float x, float y, float w, float h)
    {
        this.x = x;
        this.y = y;
        width = w;
        height = h;
    }

    public static Rect MinMaxRect(float x0, float y0, float x1, float y1)
    {
        return new Rect(x0, y0, x1 - x0, y1 - y0);
    }

    public static Vector2 NormalizedToPoint(Rect r, Vector2 n)
    {
        return new Vector2(Mathf.Lerp(r.x, r.xMax, n.x), Mathf.Lerp(r.y, r.yMax, n.y));
    }

    public static Vector2 PointToNormalized(Rect r, Vector2 p)
    {
        return new Vector2(Mathf.InverseLerp(r.x, r.xMax, p.x), Mathf.InverseLerp(r.y, r.yMax, p.y));
    }

    public readonly bool Contains(Vector3 p)
    {
        return Contains(new Vector2(p.x, p.y));
    }

    public static bool operator ==(Rect a, Rect b)
    {
        if (a.x == b.x && a.y == b.y && a.width == b.width)
        {
            return a.height == b.height;
        }
        return false;
    }

    public static bool operator !=(Rect a, Rect b)
    {
        return !(a == b);
    }

    public override readonly bool Equals(object o)
    {
        if (o is Rect rect)
        {
            return this == rect;
        }
        return false;
    }

    public override readonly int GetHashCode()
    {
        return HashCode.Combine(x, y, width, height);
    }

    public override readonly string ToString()
    {
        return $"(x:{x:F2}, y:{y:F2}, width:{width:F2}, height:{height:F2})";
    }
}
[Serializable] public struct Bounds { public float SqrDistance(Vector3 p) { var d = p - center; float x = MathF.Max(0, MathF.Abs(d.x) - extents.x), y = MathF.Max(0, MathF.Abs(d.y) - extents.y), z = MathF.Max(0, MathF.Abs(d.z) - extents.z); return x * x + y * y + z * z; } public void Expand(float a) => Expand(new Vector3(a, a, a)); public void Expand(Vector3 a) => extents += a * .5f; public Vector3 center, extents; public Bounds(Vector3 c, Vector3 size) { center = c; extents = size * .5f; } public Vector3 size { readonly get => extents * 2; set => extents = value * .5f; } public readonly Vector3 min => center - extents; public readonly Vector3 max => center + extents; public void SetMinMax(Vector3 a, Vector3 b) { extents = (b - a) * .5f; center = a + extents; } public void Encapsulate(Vector3 p) => SetMinMax(Vector3.Min(min, p), Vector3.Max(max, p)); public void Encapsulate(Bounds b) { Encapsulate(b.min); Encapsulate(b.max); } public readonly bool Contains(Vector3 p) { var a = min; var b = max; return p.x >= a.x && p.x <= b.x && p.y >= a.y && p.y <= b.y && p.z >= a.z && p.z <= b.z; } public readonly bool Intersects(Bounds o) { Vector3 a = min, b = max, c = o.min, d = o.max; return a.x <= d.x && b.x >= c.x && a.y <= d.y && b.y >= c.y && a.z <= d.z && b.z >= c.z; }
    public readonly bool IntersectRay(Ray r, out float t) { float t0 = 0, t1 = float.PositiveInfinity; t = 0; Vector3 a = min, b = max; for (int i = 0; i < 3; i++) { float d = r.direction[i], o = r.origin[i]; if (MathF.Abs(d) < 1E-9f) { if (o < a[i] || o > b[i]) return false; } else { float p = (a[i] - o) / d, q = (b[i] - o) / d; if (p > q) (p, q) = (q, p); t0 = MathF.Max(t0, p); t1 = MathF.Min(t1, q); if (t0 > t1) return false; } } t = t0; return true; }
    public readonly Bounds Transformed(in Matrix4x4 m) { var c = m.MultiplyPoint3x4(center); var e = extents; return new() { center = c, extents = new(MathF.Abs(m.m00) * e.x + MathF.Abs(m.m01) * e.y + MathF.Abs(m.m02) * e.z, MathF.Abs(m.m10) * e.x + MathF.Abs(m.m11) * e.y + MathF.Abs(m.m12) * e.z, MathF.Abs(m.m20) * e.x + MathF.Abs(m.m21) * e.y + MathF.Abs(m.m22) * e.z) }; } 
    public readonly Vector3 ClosestPoint(Vector3 p)
    {
        Vector3 vector = center - extents;
        Vector3 vector2 = center + extents;
        return new Vector3(Mathf.Clamp(p.x, vector.x, vector2.x), Mathf.Clamp(p.y, vector.y, vector2.y), Mathf.Clamp(p.z, vector.z, vector2.z));
    }
}
public struct Ray { public Vector3 origin, direction; public Ray(Vector3 o, Vector3 d) { origin = o; direction = d.normalized; } public readonly Vector3 GetPoint(float t) => origin + direction * t; }
public struct Plane { public Vector3 normal; public float distance; public Plane(Vector3 n, Vector3 p) { normal = n.normalized; distance = -Vector3.Dot(normal, p); } public readonly bool Raycast(Ray r, out float t) { float d = Vector3.Dot(r.direction, normal); t = 0; if (MathF.Abs(d) < 1E-7f) return false; t = -(Vector3.Dot(r.origin, normal) + distance) / d; return t > 0; } public readonly float GetDistanceToPoint(Vector3 p) => Vector3.Dot(normal, p) + distance; 
    public readonly Plane flipped => new Plane
    {
        normal = -normal,
        distance = 0f - distance
    };

    public Plane(Vector3 n, float d)
    {
        normal = n.normalized;
        distance = d;
    }

    public Plane(Vector3 a, Vector3 b, Vector3 c)
    {
        normal = Vector3.Cross(b - a, c - a).normalized;
        distance = 0f - Vector3.Dot(normal, a);
    }

    public void Flip()
    {
        normal = -normal;
        distance = 0f - distance;
    }

    public readonly Vector3 ClosestPointOnPlane(Vector3 p)
    {
        return p - normal * GetDistanceToPoint(p);
    }

    public readonly bool GetSide(Vector3 p)
    {
        return GetDistanceToPoint(p) > 0f;
    }

    public readonly bool SameSide(Vector3 a, Vector3 b)
    {
        return GetSide(a) == GetSide(b);
    }

    public void Set3Points(Vector3 a, Vector3 b, Vector3 c)
    {
        this = new Plane(a, b, c);
    }

    public void SetNormalAndPosition(Vector3 n, Vector3 p)
    {
        this = new Plane(n, p);
    }

    public void Translate(Vector3 t)
    {
        distance += Vector3.Dot(normal, t);
    }
}
public static class Random {  public static void InitState(int seed)
{
    st = Seeded(seed);
} public static float value => (float)(Next() & 0x7FFFFF) / 8388607f; public static float Range(float a, float b)
{
    float num = value;
    return a * num + b * (1f - num);
} public static int Range(int a, int b)
{
    if (a != b)
    {
        if (a >= b)
        {
            return (int)(a - Next() % (uint)((long)a - (long)b));
        }
        return (int)(a + Next() % (uint)((long)b - (long)a));
    }
    return a;
} public static Vector3 onUnitSphere { get { float z = Range(-1f, 1f), t = Range(0, 2 * Mathf.PI), s = MathF.Sqrt(1 - z * z); return new(s * MathF.Cos(t), s * MathF.Sin(t), z); } } public static Vector3 insideUnitSphere => onUnitSphere * MathF.Cbrt(value); public static Vector2 insideUnitCircle { get { float t = Range(0, 2 * Mathf.PI), s = MathF.Sqrt(value); return new(s * MathF.Cos(t), s * MathF.Sin(t)); } } public static Quaternion rotation => Quaternion.FromToRotation(Vector3.forward, onUnitSphere) * Quaternion.AngleAxis(Range(0f, 360f), Vector3.forward); public static Color ColorHSV() => Color.HSVToRGB(value, value, value); 
    private static State st = Seeded(Environment.TickCount);

    public static State state
    {
        get
        {
            return st;
        }
        set
        {
            st = value;
        }
    }

    public static Quaternion rotationUniform => rotation;

    private static State Seeded(int seed)
    {
        State result = default;
        result.a = (uint)seed;
        result.b = result.a * 1812433253 + 1;
        result.c = result.b * 1812433253 + 1;
        result.d = result.c * 1812433253 + 1;
        return result;
    }

    private static uint Next()
    {
        uint num = st.a ^ (st.a << 11);
        st.a = st.b;
        st.b = st.c;
        st.c = st.d;
        return st.d = st.d ^ (st.d >> 19) ^ num ^ (num >> 8);
    }

    [Serializable]
    public struct State
    {
        internal uint a;

        internal uint b;

        internal uint c;

        internal uint d;
    }
}

[Serializable] public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } public static implicit operator Color(Color32 c) => new(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f); public static implicit operator Color32(Color c) => new((byte)(Mathf.Clamp01(c.r) * 255 + .5f), (byte)(Mathf.Clamp01(c.g) * 255 + .5f), (byte)(Mathf.Clamp01(c.b) * 255 + .5f), (byte)(Mathf.Clamp01(c.a) * 255 + .5f)); 
    public byte this[int i]
    {
        readonly get
        {
            return i switch
            {
                0 => r, 
                1 => g, 
                2 => b, 
                3 => a, 
                _ => throw new IndexOutOfRangeException(), 
            };
        }
        set
        {
            switch (i)
            {
            case 0:
                r = value;
                break;
            case 1:
                g = value;
                break;
            case 2:
                b = value;
                break;
            case 3:
                a = value;
                break;
            default:
                throw new IndexOutOfRangeException();
            }
        }
    }

    public static Color32 LerpUnclamped(Color32 a, Color32 b, float t)
    {
        return new Color32((byte)((float)(int)a.r + (float)(b.r - a.r) * t), (byte)((float)(int)a.g + (float)(b.g - a.g) * t), (byte)((float)(int)a.b + (float)(b.b - a.b) * t), (byte)((float)(int)a.a + (float)(b.a - a.a) * t));
    }

    public static Color32 Lerp(Color32 a, Color32 b, float t)
    {
        return LerpUnclamped(a, b, Mathf.Clamp01(t));
    }

    public override readonly string ToString()
    {
        return $"RGBA({r}, {g}, {b}, {a})";
    }
}
[Serializable] public struct BoundsInt { public Vector3Int position, size; public BoundsInt(Vector3Int p, Vector3Int s) { position = p; size = s; } public BoundsInt(int x, int y, int z, int w, int h, int d) { position = new(x, y, z); size = new(w, h, d); } public readonly int xMin => position.x; public readonly int yMin => position.y; public readonly int zMin => position.z; public readonly int xMax => position.x + size.x; public readonly int yMax => position.y + size.y; public readonly int zMax => position.z + size.z; public readonly Vector3Int min => position; public readonly Vector3Int max => new(xMax, yMax, zMax); public readonly Vector3 center => new(position.x + size.x / 2f, position.y + size.y / 2f, position.z + size.z / 2f); public readonly bool Contains(Vector3Int p) => p.x >= xMin && p.y >= yMin && p.z >= zMin && p.x < xMax && p.y < yMax && p.z < zMax; public readonly IEnumerable<Vector3Int> allPositionsWithin { get { for (int z = zMin; z < zMax; z++) for (int y = yMin; y < yMax; y++) for (int x = xMin; x < xMax; x++) yield return new(x, y, z); } } 
    public void SetMinMax(Vector3Int a, Vector3Int b)
    {
        position = a;
        size = b - a;
    }

    public void ClampToBounds(BoundsInt b)
    {
        position = Vector3Int.Max(Vector3Int.Min(b.max, position), b.min);
        size = Vector3Int.Min(b.max - position, size);
    }
}
[Serializable] public struct RectInt { public int x, y, width, height; public RectInt(int x, int y, int w, int h) { this.x = x; this.y = y; width = w; height = h; } public RectInt(Vector2Int p, Vector2Int s) : this(p.x, p.y, s.x, s.y) { } public int xMin
{
    readonly get
    {
        return x;
    }
    set
    {
        int num = xMax;
        x = value;
        width = num - x;
    }
} public int yMin
{
    readonly get
    {
        return y;
    }
    set
    {
        int num = yMax;
        y = value;
        height = num - y;
    }
} public int xMax
{
    readonly get
    {
        return x + width;
    }
    set
    {
        width = value - x;
    }
} public int yMax
{
    readonly get
    {
        return y + height;
    }
    set
    {
        height = value - y;
    }
} public Vector2Int position
{
    readonly get
    {
        return new Vector2Int(x, y);
    }
    set
    {
        x = value.x;
        y = value.y;
    }
} public Vector2Int size
{
    readonly get
    {
        return new Vector2Int(width, height);
    }
    set
    {
        width = value.x;
        height = value.y;
    }
} public Vector2 center => new(x + width * .5f, y + height * .5f); public bool Contains(Vector2Int p) => p.x >= x && p.y >= y && p.x < xMax && p.y < yMax; public bool Overlaps(RectInt o) => o.x < xMax && o.xMax > x && o.y < yMax && o.yMax > y; public override string ToString() => $"(x:{x}, y:{y}, width:{width}, height:{height})"; 
    public Vector2Int min
    {
        readonly get
        {
            return new Vector2Int(x, y);
        }
        set
        {
            xMin = value.x;
            yMin = value.y;
        }
    }

    public Vector2Int max
    {
        readonly get
        {
            return new Vector2Int(xMax, yMax);
        }
        set
        {
            xMax = value.x;
            yMax = value.y;
        }
    }

    public readonly IEnumerable<Vector2Int> allPositionsWithin
    {
        get
        {
            for (int j = y; j < y + height; j++)
            {
                for (int i = x; i < x + width; i++)
                {
                    yield return new Vector2Int(i, j);
                }
            }
        }
    }

    public void SetMinMax(Vector2Int a, Vector2Int b)
    {
        x = a.x;
        y = a.y;
        width = b.x - a.x;
        height = b.y - a.y;
    }

    public void ClampToBounds(RectInt b)
    {
        position = new Vector2Int(Math.Max(Math.Min(b.xMax, x), b.xMin), Math.Max(Math.Min(b.yMax, y), b.yMin));
        size = new Vector2Int(Math.Min(b.xMax - x, width), Math.Min(b.yMax - y, height));
    }
}
