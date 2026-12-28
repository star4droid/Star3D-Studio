using System.Runtime.InteropServices; using System; using System.Collections.Generic; using System.Diagnostics; using System.Linq; using System.Runtime.CompilerServices; using System.Threading.Tasks; using Star3D.Rendering; using Star3D.Rendering.Universal; using Star3D.Tilemaps; using Star3D.U2D; using Star3D.UI; using Star3D.Video;
namespace Star3D;
/// Immediate-mode lines and meshes for the editor and for scripts' Gizmos.
public static partial class Gizmos {
    [StructLayout(LayoutKind.Sequential)] internal struct V { public Vector3 p; public Color c; } internal static readonly List<V> lines = new(), overlay = new(); internal static readonly List<(Mesh m, Matrix4x4 t, Color c, bool lit)> solids = new(); internal static readonly List<(Mesh m, Color c)> sheets = new(); /// A see-through surface that things in front of it hide.
    public static void DrawSheet(Mesh m, Color c) => sheets.Add((m, c)); public static Color color = Color.white; public static Matrix4x4 matrix = Matrix4x4.identity; public static bool onTop;
    internal static int[] Mark() => [lines.Count, overlay.Count, solids.Count, sheets.Count, icons.Count];
    internal static void Back(int[] n) { static void Cut<T>(List<T> l, int k) { if (l.Count > k) l.RemoveRange(k, l.Count - k); } Cut(lines, n[0]); Cut(overlay, n[1]); Cut(solids, n[2]); Cut(sheets, n[3]); Cut(icons, n[4]); }
    public static void Reset()
{
    lines.Clear();
    overlay.Clear();
    solids.Clear();
    sheets.Clear();
    icons.Clear();
    color = Color.white;
    matrix = Matrix4x4.identity;
    onTop = false;
}
    public static void DrawLine(Vector3 from, Vector3 to) { var l = onTop ? overlay : lines; l.Add(new() { p = matrix.MultiplyPoint3x4(from), c = color }); l.Add(new() { p = matrix.MultiplyPoint3x4(to), c = color }); } public static void DrawRay(Vector3 from, Vector3 direction) => DrawLine(from, from + direction);
    public static void DrawWireCube(Vector3 center, Vector3 size) { size *= .5f; for (int i = 0; i < 4; i++) { float a = (i & 1) == 0 ? -1 : 1, b = (i & 2) == 0 ? -1 : 1; DrawLine(center + new Vector3(-size.x, a * size.y, b * size.z), center + new Vector3(size.x, a * size.y, b * size.z)); DrawLine(center + new Vector3(a * size.x, -size.y, b * size.z), center + new Vector3(a * size.x, size.y, b * size.z)); DrawLine(center + new Vector3(a * size.x, b * size.y, -size.z), center + new Vector3(a * size.x, b * size.y, size.z)); } }
    public static void DrawCircle(Vector3 c, Vector3 n, float r, int seg = 48, float from = 0, float arc = 360) { var q = Quaternion.FromToRotation(Vector3.up, n); Vector3 P(int i) { float a = (from + arc * i / seg) * Mathf.Deg2Rad; return c + q * new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r); } for (int i = 0; i < seg; i++) DrawLine(P(i), P(i + 1)); } public static void DrawWireSphere(Vector3 center, float radius) { DrawCircle(center, Vector3.up, radius); DrawCircle(center, Vector3.right, radius); DrawCircle(center, Vector3.forward, radius); }
    public static void DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale) => solids.Add((mesh, matrix * Matrix4x4.TRS(position, rotation, scale), color, false)); public static void DrawCube(Vector3 center, Vector3 size) => DrawMesh(Mesh.Builtin(PrimitiveType.Cube), center, Quaternion.identity, size); public static void DrawSphere(Vector3 center, float radius) => DrawMesh(Mesh.Builtin(PrimitiveType.Sphere), center, Quaternion.identity, Vector3.one * (radius * 2));

    internal static readonly List<(Vector3 p, string name, Color c)> icons = new List<(Vector3, string, Color)>();

    public static float exposure { get; set; } = 1f;

    public static IReadOnlyList<(Vector3 p, string name, Color c)> Icons => icons;

    public static void DrawWireMesh(Mesh mesh, Vector3 position = default(Vector3), Quaternion? r = null, Vector3? s = null)
    {
        DrawWireMesh(mesh, -1, position, r ?? Quaternion.identity, s ?? Vector3.one);
    }

    public static void DrawWireMesh(Mesh mesh, int submeshIndex, Vector3 position, Quaternion rotation, Vector3 scale)
    {
        if (mesh == null)
        {
            return;
        }
        Matrix4x4 matrix4x = matrix;
        matrix *= Matrix4x4.TRS(position, rotation, scale);
        Vector3[] vertices = mesh.rawVertices;
        HashSet<long> hashSet = new HashSet<long>();
        for (int i = 0; i < mesh.subMeshCount; i++)
        {
            if (submeshIndex >= 0 && i != submeshIndex)
            {
                continue;
            }
            int[] triangles = mesh.RawTriangles(i);
            for (int j = 0; j + 2 < triangles.Length; j += 3)
            {
                for (int k = 0; k < 3; k++)
                {
                    int num = triangles[j + k];
                    int num2 = triangles[j + (k + 1) % 3];
                    if (hashSet.Add(((long)Math.Min(num, num2) << 32) | (uint)Math.Max(num, num2)))
                    {
                        DrawLine(vertices[num], vertices[num2]);
                    }
                }
            }
        }
        matrix = matrix4x;
    }

    public static void DrawMesh(Mesh mesh)
    {
        DrawMesh(mesh, Vector3.zero, Quaternion.identity, Vector3.one);
    }

    public static void DrawMesh(Mesh mesh, Vector3 position)
    {
        DrawMesh(mesh, position, Quaternion.identity, Vector3.one);
    }

    public static void DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation)
    {
        DrawMesh(mesh, position, rotation, Vector3.one);
    }

    public static void DrawLineList(ReadOnlySpan<Vector3> p)
    {
        for (int i = 0; i + 1 < p.Length; i += 2)
        {
            DrawLine(p[i], p[i + 1]);
        }
    }

    public static void DrawLineStrip(ReadOnlySpan<Vector3> p, bool looped)
    {
        for (int i = 0; i + 1 < p.Length; i++)
        {
            DrawLine(p[i], p[i + 1]);
        }
        if (looped && p.Length > 2)
        {
            DrawLine(p[p.Length - 1], p[0]);
        }
    }

    public static void DrawFrustum(Vector3 center, float fov, float maxRange, float minRange, float aspect)
    {
        Vector3[] array = C(minRange);
        Vector3[] array2 = C(maxRange);
        DrawLineStrip(array, looped: true);
        DrawLineStrip(array2, looped: true);
        for (int i = 0; i < 4; i++)
        {
            DrawLine(array[i], array2[i]);
        }
        Vector3[] C(float z)
        {
            float num = z * MathF.Tan(fov * 0.5f * ((float)Math.PI / 180f));
            float num2 = num * aspect;
            return new Vector3[4]
            {
                center + new Vector3(0f - num2, 0f - num, z),
                center + new Vector3(0f - num2, num, z),
                center + new Vector3(num2, num, z),
                center + new Vector3(num2, 0f - num, z)
            };
        }
    }

    public static void DrawIcon(Vector3 center, string name, bool allowScaling = true, Color? tint = null)
    {
        icons.Add((matrix.MultiplyPoint3x4(center), name, tint ?? Color.white));
    }
}
public struct FrameStats { public int hidden, batches, instances, triangles, shadowBatches; }
public static partial class RenderPipeline {
    private const string Lib = "const float PI = 3.14159265;\nuniform vec3 uSky, uHorizon, uGround; uniform float uAmbient, uExposure; uniform vec4 uFog, uFogR; uniform vec3 uAmbS, uAmbE, uAmbG; uniform int uAmbOwn;\nvec3 sky(vec3 d) { float t = d.y; return t > 0.0 ? mix(uHorizon, uSky, pow(clamp(t, 0.0, 1.0), 0.45)) : mix(uHorizon, uGround, pow(clamp(-t, 0.0, 1.0), 0.35)); }\nvec3 tone(vec3 c) { if (uExposure < 0.0) return c; c *= uExposure; c = clamp((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14), 0.0, 1.0); return mix(c * 12.92, 1.055 * pow(max(c, vec3(1e-5)), vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c)); }\nvec3 fog(vec3 c, float d) { float f = uFogR.x < 1.5 ? clamp((uFogR.z - d) / max(uFogR.z - uFogR.y, 1e-4), 0.0, 1.0) : uFogR.x < 2.5 ? exp(-uFog.w * d) : exp(-uFog.w * uFog.w * d * d); return mix(uFog.rgb, c, uFog.w > 0.0 ? f : 1.0); }\n";
    const string LitVs = """
        layout(location=0) in vec3 aPos; layout(location=1) in vec3 aNor; layout(location=2) in vec4 aTan; layout(location=3) in vec2 aUv; layout(location=4) in vec4 aCol; layout(location=8) in mat4 iM;
        layout(location=5) in vec4 aJoint; layout(location=6) in vec4 aWeight; uniform vec4 uColor; uniform int uBone; uniform highp sampler2D uBones; mat4 bone(float j) { int t = (uBone + int(j)) * 3; ivec2 p = ivec2(t % 1023, t / 1023); vec4 a = texelFetch(uBones, p, 0), b = texelFetch(uBones, p + ivec2(1, 0), 0), c = texelFetch(uBones, p + ivec2(2, 0), 0); return mat4(a.x, b.x, c.x, 0.0, a.y, b.y, c.y, 0.0, a.z, b.z, c.z, 0.0, a.w, b.w, c.w, 1.0); } mat4 model() { if (uBone < 0) { mat4 m = iM; m[0].w = 0.0; m[1].w = 0.0; m[2].w = 0.0; return m; } return bone(aJoint.x) * aWeight.x + bone(aJoint.y) * aWeight.y + bone(aJoint.z) * aWeight.z + bone(aJoint.w) * aWeight.w; }
        layout(location=7) in vec2 aLm; uniform vec4 uLmT; out vec2 vLm; uniform mat4 uVP; uniform vec4 uST; out vec3 vPos, vNor, vTan, vBit; out vec2 vUv; out vec4 vCol;
        uniform vec4 uTime; //@VERTEX
        void main() { mat4 M = model(); vec3 pos = aPos, nor = aNor; vertexHook(pos, nor, aUv, aCol, M); vec4 w = M * vec4(pos, 1.0); vPos = w.xyz; vec3 s = vec3(dot(M[0].xyz, M[0].xyz), dot(M[1].xyz, M[1].xyz), dot(M[2].xyz, M[2].xyz)); float side = dot(cross(M[0].xyz, M[1].xyz), M[2].xyz) < 0.0 ? -1.0 : 1.0; vNor = mat3(M) * (nor / max(s, vec3(1e-12))); vTan = mat3(M) * aTan.xyz; vBit = cross(vNor, vTan) * aTan.w * side; vUv = aUv * uST.xy + uST.zw; vCol = aCol; if (iM[2].w > 0.0) { float tq = iM[2].w; vec3 tc = vec3(floor(tq / 65536.0), floor(mod(tq, 65536.0) / 256.0), mod(tq, 256.0)) / 255.0; vCol.rgb *= tc * tc / max(uColor.rgb, vec3(1e-4)); } vLm = uLmT.x != 0.0 ? w.xz * uLmT.xy + uLmT.zw : aLm + vec2(iM[0].w, iM[1].w); gl_Position = uVP * w; }
        """;
    private const string LitFs = Variants.Asked + "const float PI = 3.14159265;\nuniform vec3 uSky, uHorizon, uGround; uniform float uAmbient, uExposure; uniform vec4 uFog, uFogR; uniform vec3 uAmbS, uAmbE, uAmbG; uniform int uAmbOwn;\nvec3 sky(vec3 d) { float t = d.y; return t > 0.0 ? mix(uHorizon, uSky, pow(clamp(t, 0.0, 1.0), 0.45)) : mix(uHorizon, uGround, pow(clamp(-t, 0.0, 1.0), 0.35)); }\nvec3 tone(vec3 c) { if (uExposure < 0.0) return c; c *= uExposure; c = clamp((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14), 0.0, 1.0); return mix(c * 12.92, 1.055 * pow(max(c, vec3(1e-5)), vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c)); }\nvec3 fog(vec3 c, float d) { float f = uFogR.x < 1.5 ? clamp((uFogR.z - d) / max(uFogR.z - uFogR.y, 1e-4), 0.0, 1.0) : uFogR.x < 2.5 ? exp(-uFog.w * d) : exp(-uFog.w * uFog.w * d * d); return mix(uFog.rgb, c, uFog.w > 0.0 ? f : 1.0); }\nin vec3 vPos, vNor, vTan, vBit; in vec2 vUv, vLm; in vec4 vCol; layout(location=0) out vec4 oCol; uniform int uGi, uShow, uCkN, uSsr; uniform sampler2D uCk; uniform mat4 uCkM[4]; uniform vec4 uCkI; uniform sampler2D uLm; uniform vec4 uSh[9];\nuniform vec3 uEye, uFwd; uniform vec4 uColor, uPbr, uEmit; uniform int uMode, uLightCount, uFlags; uniform sampler2D uTex, uNorm, uOcc, uEmitTex, uMask; uniform sampler2DShadow uShadow;\nuniform vec4 uSunDir, uSunCol; uniform highp sampler2D uLT; uniform ivec4 uLIa, uLIb; uniform vec4 uCoat, uSss; vec3 gT, gB, gN; vec4 LT(int i, int r) { return texelFetch(uLT, ivec2(i, r), 0); } uniform mat4 uSM[4]; uniform vec4 uSplit, uSInfo; uniform vec4 uSRect[4]; uniform sampler2DShadow uLShadow; uniform float uLPx; uniform int uEnvF; uniform samplerCube uCube, uIrr; uniform vec4 uPPos, uPMin, uPMax; uniform float uFade;\n#ifndef ONEPROBE\nuniform samplerCube uCube2; uniform vec4 uPPos2, uPMin2, uPMax2;\n#endif\nvec3 boxed(vec3 d, vec3 lo, vec3 hi, vec3 c) { vec3 a = (hi - vPos) / d, b = (lo - vPos) / d, m = max(a, b); return vPos + d * min(m.x, min(m.y, m.z)) - c; }\nvec3 mirrored(vec3 d, float l) { vec3 a = textureLod(uCube, (uEnvF & 4) != 0 ? boxed(d, uPMin.xyz, uPMax.xyz, uPPos.xyz) : d, l).rgb * uPPos.w;\n#ifndef ONEPROBE\nif (S3TWO) { vec3 b = (uEnvF & 8) != 0 ? textureLod(uCube2, (uEnvF & 16) != 0 ? boxed(d, uPMin2.xyz, uPMax2.xyz, uPPos2.xyz) : d, l).rgb * uPPos2.w : sky(d) * uAmbient; a = mix(a, b, uPMin.w); }\n#endif\nreturn a; }\nfloat local(int i, vec3 n, vec3 d) { if (!S3LAMPSHADOW) return 1.0; vec4 f = LT(i, 3); if (f.x < 0.0) return 1.0; int t = int(f.x); if (f.w > 0.0) { vec3 a = abs(d); t += a.x >= a.y && a.x >= a.z ? (d.x < 0.0 ? 0 : 1) : a.y >= a.z ? (d.y < 0.0 ? 2 : 3) : (d.z < 0.0 ? 4 : 5); } vec4 p = mat4(LT(t * 4, 4), LT(t * 4 + 1, 4), LT(t * 4 + 2, 4), LT(t * 4 + 3, 4)) * vec4(vPos + n * length(d) * abs(f.w), 1.0); vec3 s = p.xyz / p.w * 0.5 + 0.5; if (p.w <= 0.0 || s.z > 1.0) return 1.0; vec2 o = vec2(t & 3, t >> 2) * 0.25, lo = o + uLPx * 1.5, hi = o + 0.25 - uLPx * 1.5, u = o + s.xy * 0.25; float r; if (f.z < 0.5) r = texture(uLShadow, vec3(clamp(u, lo, hi), s.z)); else r = 0.25 * (texture(uLShadow, vec3(clamp(u + vec2(-0.7, -0.4) * uLPx, lo, hi), s.z)) + texture(uLShadow, vec3(clamp(u + vec2(0.4, -0.7) * uLPx, lo, hi), s.z)) + texture(uLShadow, vec3(clamp(u + vec2(0.7, 0.4) * uLPx, lo, hi), s.z)) + texture(uLShadow, vec3(clamp(u + vec2(-0.4, 0.7) * uLPx, lo, hi), s.z))); return mix(1.0, r, f.y); }\nfloat shadow(vec3 n) { if (S3CASC < 1) return 1.0; float d = dot(vPos - uEye, uFwd); int c = S3CASC == 1 || d < uSplit.x ? 0 : S3CASC == 2 || d < uSplit.y ? 1 : d < uSplit.z ? 2 : 3; if (d > uSplit.w) return 1.0; if (c >= S3CASC) return 1.0; vec3 q = vPos + n * uSRect[c].w; vec4 p = uSM[c] * vec4(q, 1.0); vec3 s = p.xyz * 0.5 + 0.5; if (s.z > 1.0) return 1.0; vec2 a = uSRect[c].xy; float k = uSRect[c].z, px = uSInfo.y; vec2 lo = a + px * 2.0, hi = a + k - px * 2.0, uv = a + s.xy * k; float r = 0.0; if (!S3SOFT) r = texture(uShadow, vec3(clamp(uv, lo, hi), s.z)); else if (S3QUICK) r = 0.25 * (texture(uShadow, vec3(clamp(uv + vec2(-0.9, -0.35) * px, lo, hi), s.z)) + texture(uShadow, vec3(clamp(uv + vec2(0.35, -0.9) * px, lo, hi), s.z)) + texture(uShadow, vec3(clamp(uv + vec2(0.9, 0.35) * px, lo, hi), s.z)) + texture(uShadow, vec3(clamp(uv + vec2(-0.35, 0.9) * px, lo, hi), s.z))); else { for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) r += texture(uShadow, vec3(clamp(uv + vec2(x, y) * px, lo, hi), s.z)); r /= 9.0; } float fade = clamp((uSplit.w - d) / (uSplit.w * 0.1), 0.0, 1.0); return mix(1.0, r, uSInfo.z * fade); }\nvec3 brdf(vec3 n, vec3 v, vec3 l, vec3 alb, vec3 f0, float a2, float k, float nv) { float nl = dot(n, l); if (nl <= 0.0) return vec3(0.0); vec3 h = normalize(v + l); float nh = clamp(dot(n, h), 0.0, 1.0), lh = clamp(dot(l, h), 0.0, 1.0); float t = nh * nh * (a2 - 1.0) + 1.0;\n#ifdef SIMPLE\nreturn (alb + f0 * min(a2 / (t * t * max(0.1, lh * lh) * (sqrt(sqrt(a2)) * 4.0 + 2.0)), 16.0)) * nl;\n#endif\nfloat D = a2 / (PI * t * t); if (S3ANISO) { float a = sqrt(a2), at = max(a * (1.0 + uCoat.z), 1e-3), ab = max(a * (1.0 - uCoat.z), 1e-3), th = dot(gT, h) / at, bh = dot(gB, h) / ab, q = th * th + bh * bh + nh * nh; D = 1.0 / (PI * at * ab * q * q); } float V = 0.25 / ((nl * (1.0 - k) + k) * (nv * (1.0 - k) + k)); float u = 1.0 - lh, u2 = u * u; vec3 F = f0 + (1.0 - f0) * (u2 * u2 * u); return (alb + min(D * V, 64.0) * F * PI) * nl; }\nvec3 light(vec3 n, vec3 v, vec3 l, vec3 alb, vec3 f0, float a2, float k, float nv) { vec3 c = brdf(n, v, l, alb, f0, a2, k, nv); if (S3SSS) { float w = dot(n, l), wrap = max((w + uCoat.w) / ((1.0 + uCoat.w) * (1.0 + uCoat.w)), 0.0) - max(w, 0.0), thru = pow(clamp(dot(v, -normalize(l + n * 0.3)), 0.0, 1.0), 4.0) * uCoat.w; c += alb * uSss.rgb * (max(wrap, 0.0) + thru); } if (S3COAT) { float nl = max(dot(gN, l), 0.0); vec3 h = normalize(v + l); float nh = clamp(dot(gN, h), 0.0, 1.0), lh = clamp(dot(l, h), 0.05, 1.0), r = clamp(1.0 - uCoat.y, 0.045, 1.0), q = r * r * r * r, t = nh * nh * (q - 1.0) + 1.0, u = 1.0 - lh, u2 = u * u, F = (0.04 + 0.96 * u2 * u2 * u) * uCoat.x; c = c * (1.0 - F) + min(q / (PI * t * t) * 0.25 / (lh * lh), 64.0) * F * PI * nl; } return c; }\nvec3 baked(vec3 n, vec3 g) { if (uGi == 3) return max(uSh[0].rgb * 0.282095 + 0.488603 * (uSh[1].rgb * n.y + uSh[2].rgb * n.z + uSh[3].rgb * n.x) + 1.092548 * (uSh[4].rgb * n.x * n.y + uSh[5].rgb * n.y * n.z + uSh[7].rgb * n.x * n.z) + uSh[6].rgb * 0.315392 * (3.0 * n.z * n.z - 1.0) + uSh[8].rgb * 0.546274 * (n.x * n.x - n.y * n.y), vec3(0.0)); if (uGi == 1) return texture(uLm, vLm).rgb; vec3 c = texture(uLm, vec2(vLm.x, vLm.y * 0.5)).rgb, d = texture(uLm, vec2(vLm.x, vLm.y * 0.5 + 0.5)).rgb - 0.5; return c * max(dot(n, d) + 0.5, 0.0) / max(dot(g, d) + 0.5, 0.05); }\nvec3 cookie(int i) { for (int k = 0; k < uCkN; k++) if (int(uCkI[k]) == i) { vec4 p = uCkM[k] * vec4(vPos, 1.0); vec2 u = i < 0 ? fract(p.xy) : p.xy / p.w * 0.5 + 0.5; if (i >= 0 && (u.x < 0.0 || u.y < 0.0 || u.x > 1.0 || u.y > 1.0)) return vec3(0.0); return textureLod(uCk, (clamp(u, 0.004, 0.996) + vec2(k & 1, k >> 1)) * 0.5, 0.0).rgb; } return vec3(1.0); }\nstruct Surf { vec3 albedo; float alpha; vec3 normal; bool bumped; float metallic, smoothness, occlusion; vec3 emission; float cutoff; }; uniform vec4 uTime;\n//@SURFACE\nvoid main() {\n  float dist = length(vPos - uEye); vec3 gn = vNor * inversesqrt(max(dot(vNor, vNor), 1e-12)); if ((uFlags & 8) != 0 && dot(gn, uEye - vPos) < 0.0) gn = -gn; Surf s; s.albedo = vec3(1.0); s.alpha = 1.0; s.normal = vec3(0.0, 0.0, 1.0); s.bumped = false; s.metallic = 0.0; s.smoothness = 0.5; s.occlusion = 1.0; s.emission = vec3(0.0); s.cutoff = uPbr.z; surface(s, gn);\n  if (uMode == 1 && s.alpha < s.cutoff) discard; if (S3FADE) { float g = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(0.06711056, 0.00583715)))); if (uFade > 0.0 ? g >= uFade : g < -uFade) discard; } float al = uMode >= 2 ? s.alpha : 1.0; vec3 em = s.emission; if ((uFlags & 4) != 0) { oCol = vec4(tone((S3FOG ? fog(s.albedo + em, dist) : s.albedo + em)), uSsr > 0 && uMode < 2 ? 0.0 : al); return; }\n  vec3 n = gn; if (s.bumped) n = normalize(normalize(vTan + vec3(1e-6)) * s.normal.x + normalize(vBit + vec3(1e-6)) * s.normal.y + gn * s.normal.z);\n  vec3 v = normalize(uEye - vPos); float nv = clamp(dot(n, v), 1e-3, 1.0), metal = s.metallic, rough = clamp(1.0 - s.smoothness, 0.045, 1.0), a = max(rough * rough, 0.002), a2 = a * a, k = a * 0.5; vec3 f0 = mix(vec3(0.04), s.albedo, metal), alb = s.albedo * (1.0 - metal);\n  gT = normalize(vTan + vec3(1e-6)); gB = normalize(vBit + vec3(1e-6)); gN = gn; vec3 r = vec3(0.0); if (S3SUN && (uFlags & 128) == 0) r += light(n, v, uSunDir.xyz, alb, f0, a2, k, nv) * uSunCol.rgb * ((uFlags & 16) != 0 ? shadow(gn) : 1.0) * (uCkN > 0 ? cookie(-1) : vec3(1.0));\n  for (int j = 0; j < uLightCount; j++) { int i = j < 4 ? uLIa[j] : uLIb[j - 4]; vec4 LP = LT(i, 0); vec3 d = LP.xyz - vPos; float q = dot(d, d), s = q * LP.w; if (s >= 1.0 || dot(n, d) <= 0.0 && !S3SSS && !S3COAT) continue; vec4 LC = LT(i, 1), LD = LT(i, 2); float at = clamp(1.0 - s * s, 0.0, 1.0); at = at * at / max(q, 0.01); vec3 l = d * inversesqrt(max(q, 1e-6)); float sp = clamp(dot(LD.xyz, -l) * LC.w + LD.w, 0.0, 1.0); r += light(n, v, l, alb, f0, a2, k, nv) * LC.rgb * at * sp * sp * ((uFlags & 16) != 0 && at * sp > 0.0 ? local(i, gn, d) : 1.0) * (uCkN > 0 ? cookie(i) : vec3(1.0)); }\n  float occ = s.occlusion; vec3 irr = mix(mix(uGround, uHorizon, 0.5), mix(uHorizon, uSky, 0.6), n.y * 0.5 + 0.5) * uAmbient * 0.8; if ((uEnvF & 1) != 0) irr = texture(uIrr, n).rgb * uAmbient; if (uAmbOwn != 0) irr = (n.y > 0.0 ? mix(uAmbE, uAmbS, n.y) : mix(uAmbE, uAmbG, -n.y)) * uAmbient; float dim = 1.0; if (uGi != 0) { float was = dot(irr, vec3(0.333)); irr = baked(n, gn); dim = clamp(dot(irr, vec3(0.5)) / max(was, 1e-4), 0.0, 1.0); } vec3 rd = reflect(-v, n); vec3 spec; if ((uEnvF & 2) != 0) spec = mirrored(rd, rough * 5.0); else spec = mix(sky(rd), irr, rough) * uAmbient; if ((uEnvF & 4) == 0) spec *= dim; vec4 e = rough * vec4(-1.0, -0.0275, -0.572, 0.022) + vec4(1.0, 0.0425, 1.04, -0.04); float b = min(e.x * e.x, exp2(-9.28 * nv)) * e.x + e.y; vec2 ab = vec2(-1.04, 1.04) * b + e.zw;\n  if (uShow > 0 && uShow < 4) { oCol = vec4(tone(uShow == 1 ? s.albedo + em : uShow == 2 ? n * 0.5 + 0.5 : uGi != 0 ? irr : vec3(0.02)), al); return; } r += (alb * irr + spec * (f0 * ab.x + ab.y)) * occ; if (S3COAT) { float cv = clamp(dot(gn, v), 1e-3, 1.0), u = 1.0 - cv, u2 = u * u, F = (0.04 + 0.96 * u2 * u2 * u) * uCoat.x; vec3 cd = reflect(-v, gn); r = r * (1.0 - F) + ((uEnvF & 2) != 0 ? mirrored(cd, (1.0 - uCoat.y) * 5.0) : sky(cd) * uAmbient) * F * occ; } r += em; if (uSsr > 0 && uMode < 2) al = clamp((dot(f0, vec3(0.333)) * ab.x + ab.y) * 4.0, 0.0, 1.0) * smoothstep(0.35, 0.75, s.smoothness) + (rough < 0.05 ? 0.0 : 0.0); oCol = vec4(tone((S3FOG ? fog(r, dist) : r)), al); }";
    const string DepthVs = "layout(location=0) in vec3 aPos; layout(location=3) in vec2 aUv; layout(location=8) in mat4 iM; layout(location=5) in vec4 aJoint; layout(location=6) in vec4 aWeight; uniform int uBone; uniform highp sampler2D uBones; mat4 bone(float j) { int t = ((uBone == 1048576 ? int(iM[0].x) : uBone) + int(j)) * 3; ivec2 p = ivec2(t % 1023, t / 1023); vec4 a = texelFetch(uBones, p, 0), b = texelFetch(uBones, p + ivec2(1, 0), 0), c = texelFetch(uBones, p + ivec2(2, 0), 0); return mat4(a.x, b.x, c.x, 0.0, a.y, b.y, c.y, 0.0, a.z, b.z, c.z, 0.0, a.w, b.w, c.w, 1.0); } mat4 model() { if (uBone < 0) return iM; return bone(aJoint.x) * aWeight.x + bone(aJoint.y) * aWeight.y + bone(aJoint.z) * aWeight.z + bone(aJoint.w) * aWeight.w; } uniform mat4 uVP; uniform vec4 uST; uniform vec4 uTime; out vec2 vUv; out vec3 vPos, vNor; out vec4 vCol;\n//@VERTEX\nvoid main() { mat4 M = model(); vec3 pos = aPos, nor = vec3(0.0, 1.0, 0.0); vertexHook(pos, nor, aUv, vec4(1.0), M); vUv = aUv * uST.xy + uST.zw; vec4 w = M * vec4(pos, 1.0); vPos = w.xyz; vNor = nor; vCol = vec4(1.0); gl_Position = uVP * w; }", DepthFs = "in vec2 vUv; uniform sampler2D uTex; uniform vec2 uCut; void main() { if (uCut.x > 0.0 && texture(uTex, vUv).a * uCut.y < uCut.x) discard; }";
    const string SkyVs = "out vec2 v; void main() { vec2 p = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2); v = p * 2.0 - 1.0; gl_Position = vec4(v, 1.0, 1.0); }";
    const string LineVs = "layout(location=0) in vec3 aPos; layout(location=4) in vec4 aCol; uniform mat4 uVP; out vec4 c; void main() { c = aCol; gl_Position = uVP * vec4(aPos, 1.0); }", LineFs = "in vec4 c; out vec4 o; void main() { o = c; }";
    const string SolidVs = "layout(location=0) in vec3 aPos; layout(location=1) in vec3 aNor; layout(location=8) in mat4 iM; uniform mat4 uVP; out vec3 n; void main() { n = mat3(iM) * aNor; gl_Position = uVP * iM * vec4(aPos, 1.0); }", SolidFs = "in vec3 n; out vec4 o; uniform vec4 uColor; void main() { float l = 0.72 + 0.28 * dot(normalize(n + vec3(1e-6)), normalize(vec3(0.3, 0.9, -0.4))); o = vec4(uColor.rgb * l, uColor.a); }";
    const string GridFs = "in vec3 w; out vec4 o; uniform vec3 uEye; uniform float uStep; float g(vec2 p, float s) { vec2 q = p / s, d = fwidth(q) * 1.2, a = abs(fract(q - 0.5) - 0.5) / max(d, vec2(1e-6)); return 1.0 - min(min(a.x, a.y), 1.0); } void main() { float d = length(w - uEye), f = clamp(1.0 - d / (uStep * 120.0), 0.0, 1.0); float a = max(g(w.xz, uStep) * 0.25, g(w.xz, uStep * 10.0) * 0.5) * f; vec3 c = vec3(0.75); vec2 e = fwidth(w.xz) * 1.5; if (abs(w.z) < e.y) { c = vec3(0.9, 0.3, 0.33); a = max(a, 0.8 * f); } if (abs(w.x) < e.x) { c = vec3(0.3, 0.52, 0.95); a = max(a, 0.8 * f); } if (a < 0.004) discard; o = vec4(c, a); }", GridVs = "layout(location=0) in vec3 aPos; layout(location=8) in mat4 iM; uniform mat4 uVP; out vec3 w; void main() { vec4 p = iM * vec4(aPos, 1.0); w = p.xyz; gl_Position = uVP * p; gl_Position.z += 0.0006 * gl_Position.w; }";
    const string NoVertex = "void vertexHook(inout vec3 pos, inout vec3 nor, vec2 uv, vec4 color, mat4 M) { }";
    static string Vertex(string src, string hook) => src.Replace("//@VERTEX", hook ?? NoVertex); internal static ShaderProgram Lit(string name, string head, string vertex, string surface)
{
    return new ShaderProgram(name, Vertex("layout(location=0) in vec3 aPos; layout(location=1) in vec3 aNor; layout(location=2) in vec4 aTan; layout(location=3) in vec2 aUv; layout(location=4) in vec4 aCol; layout(location=8) in mat4 iM;\nlayout(location=5) in vec4 aJoint; layout(location=6) in vec4 aWeight; uniform vec4 uColor; uniform int uBone; uniform highp sampler2D uBones; mat4 bone(float j) { int t = ((uBone == 1048576 ? int(iM[0].x) : uBone) + int(j)) * 3; ivec2 p = ivec2(t % 1023, t / 1023); vec4 a = texelFetch(uBones, p, 0), b = texelFetch(uBones, p + ivec2(1, 0), 0), c = texelFetch(uBones, p + ivec2(2, 0), 0); return mat4(a.x, b.x, c.x, 0.0, a.y, b.y, c.y, 0.0, a.z, b.z, c.z, 0.0, a.w, b.w, c.w, 1.0); } mat4 model() { if (uBone < 0) { mat4 m = iM; m[0].w = 0.0; m[1].w = 0.0; m[2].w = 0.0; return m; } return bone(aJoint.x) * aWeight.x + bone(aJoint.y) * aWeight.y + bone(aJoint.z) * aWeight.z + bone(aJoint.w) * aWeight.w; }\nlayout(location=7) in vec2 aLm; uniform vec4 uLmT; out vec2 vLm; uniform mat4 uVP; uniform vec4 uST; out vec3 vPos, vNor, vTan, vBit; out vec2 vUv; out vec4 vCol;\nuniform vec4 uTime; //@VERTEX\nvoid main() { mat4 M = model(); vec3 pos = aPos, nor = aNor; vertexHook(pos, nor, aUv, aCol, M); vec4 w = M * vec4(pos, 1.0); vPos = w.xyz; vec3 s = vec3(dot(M[0].xyz, M[0].xyz), dot(M[1].xyz, M[1].xyz), dot(M[2].xyz, M[2].xyz)); float side = dot(cross(M[0].xyz, M[1].xyz), M[2].xyz) < 0.0 ? -1.0 : 1.0; vNor = mat3(M) * (nor / max(s, vec3(1e-12))); vTan = mat3(M) * aTan.xyz; vBit = cross(vNor, vTan) * aTan.w * side; vUv = aUv * uST.xy + uST.zw; vCol = aCol; if (iM[2].w > 0.0) { float tq = iM[2].w; vec3 tc = vec3(floor(tq / 65536.0), floor(mod(tq, 65536.0) / 256.0), mod(tq, 256.0)) / 255.0; vCol.rgb *= tc * tc / max(uColor.rgb, vec3(1e-4)); } vLm = uLmT.x != 0.0 ? w.xz * uLmT.xy + uLmT.zw : aLm + vec2(iM[0].w, iM[1].w); gl_Position = uVP * w; }", (vertex == null) ? null : (head + vertex)), (head.Contains("#define ONEPROBE") ? "#define ONEPROBE\n" : "") + Variants.Asked + "const float PI = 3.14159265;\nuniform vec3 uSky, uHorizon, uGround; uniform float uAmbient, uExposure; uniform vec4 uFog, uFogR; uniform vec3 uAmbS, uAmbE, uAmbG; uniform int uAmbOwn;\nvec3 sky(vec3 d) { float t = d.y; return t > 0.0 ? mix(uHorizon, uSky, pow(clamp(t, 0.0, 1.0), 0.45)) : mix(uHorizon, uGround, pow(clamp(-t, 0.0, 1.0), 0.35)); }\nvec3 tone(vec3 c) { if (uExposure < 0.0) return c; c *= uExposure; c = clamp((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14), 0.0, 1.0); return mix(c * 12.92, 1.055 * pow(max(c, vec3(1e-5)), vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c)); }\nvec3 fog(vec3 c, float d) { float f = uFogR.x < 1.5 ? clamp((uFogR.z - d) / max(uFogR.z - uFogR.y, 1e-4), 0.0, 1.0) : uFogR.x < 2.5 ? exp(-uFog.w * d) : exp(-uFog.w * uFog.w * d * d); return mix(uFog.rgb, c, uFog.w > 0.0 ? f : 1.0); }\nin vec3 vPos, vNor, vTan, vBit; in vec2 vUv, vLm; in vec4 vCol; layout(location=0) out vec4 oCol; uniform int uGi, uShow, uCkN, uSsr; uniform sampler2D uCk; uniform mat4 uCkM[4]; uniform vec4 uCkI; uniform sampler2D uLm; uniform vec4 uSh[9];\nuniform vec3 uEye, uFwd; uniform vec4 uColor, uPbr, uEmit; uniform int uMode, uLightCount, uFlags; uniform sampler2D uTex, uNorm, uOcc, uEmitTex, uMask; uniform sampler2DShadow uShadow;\nuniform vec4 uSunDir, uSunCol; uniform highp sampler2D uLT; uniform ivec4 uLIa, uLIb; uniform vec4 uCoat, uSss; vec3 gT, gB, gN; vec4 LT(int i, int r) { return texelFetch(uLT, ivec2(i, r), 0); } uniform mat4 uSM[4]; uniform vec4 uSplit, uSInfo; uniform vec4 uSRect[4]; uniform sampler2DShadow uLShadow; uniform float uLPx; uniform int uEnvF; uniform samplerCube uCube, uIrr; uniform vec4 uPPos, uPMin, uPMax; uniform float uFade;\n#ifndef ONEPROBE\nuniform samplerCube uCube2; uniform vec4 uPPos2, uPMin2, uPMax2;\n#endif\nvec3 boxed(vec3 d, vec3 lo, vec3 hi, vec3 c) { vec3 a = (hi - vPos) / d, b = (lo - vPos) / d, m = max(a, b); return vPos + d * min(m.x, min(m.y, m.z)) - c; }\nvec3 mirrored(vec3 d, float l) { vec3 a = textureLod(uCube, (uEnvF & 4) != 0 ? boxed(d, uPMin.xyz, uPMax.xyz, uPPos.xyz) : d, l).rgb * uPPos.w;\n#ifndef ONEPROBE\nif (S3TWO) { vec3 b = (uEnvF & 8) != 0 ? textureLod(uCube2, (uEnvF & 16) != 0 ? boxed(d, uPMin2.xyz, uPMax2.xyz, uPPos2.xyz) : d, l).rgb * uPPos2.w : sky(d) * uAmbient; a = mix(a, b, uPMin.w); }\n#endif\nreturn a; }\nfloat local(int i, vec3 n, vec3 d) { if (!S3LAMPSHADOW) return 1.0; vec4 f = LT(i, 3); if (f.x < 0.0) return 1.0; int t = int(f.x); if (f.w > 0.0) { vec3 a = abs(d); t += a.x >= a.y && a.x >= a.z ? (d.x < 0.0 ? 0 : 1) : a.y >= a.z ? (d.y < 0.0 ? 2 : 3) : (d.z < 0.0 ? 4 : 5); } vec4 p = mat4(LT(t * 4, 4), LT(t * 4 + 1, 4), LT(t * 4 + 2, 4), LT(t * 4 + 3, 4)) * vec4(vPos + n * length(d) * abs(f.w), 1.0); vec3 s = p.xyz / p.w * 0.5 + 0.5; if (p.w <= 0.0 || s.z > 1.0) return 1.0; vec2 o = vec2(t & 3, t >> 2) * 0.25, lo = o + uLPx * 1.5, hi = o + 0.25 - uLPx * 1.5, u = o + s.xy * 0.25; float r; if (f.z < 0.5) r = texture(uLShadow, vec3(clamp(u, lo, hi), s.z)); else r = 0.25 * (texture(uLShadow, vec3(clamp(u + vec2(-0.7, -0.4) * uLPx, lo, hi), s.z)) + texture(uLShadow, vec3(clamp(u + vec2(0.4, -0.7) * uLPx, lo, hi), s.z)) + texture(uLShadow, vec3(clamp(u + vec2(0.7, 0.4) * uLPx, lo, hi), s.z)) + texture(uLShadow, vec3(clamp(u + vec2(-0.4, 0.7) * uLPx, lo, hi), s.z))); return mix(1.0, r, f.y); }\nfloat shadow(vec3 n) { if (S3CASC < 1) return 1.0; float d = dot(vPos - uEye, uFwd); int c = S3CASC == 1 || d < uSplit.x ? 0 : S3CASC == 2 || d < uSplit.y ? 1 : d < uSplit.z ? 2 : 3; if (d > uSplit.w) return 1.0; if (c >= S3CASC) return 1.0; vec3 q = vPos + n * uSRect[c].w; vec4 p = uSM[c] * vec4(q, 1.0); vec3 s = p.xyz * 0.5 + 0.5; if (s.z > 1.0) return 1.0; vec2 a = uSRect[c].xy; float k = uSRect[c].z, px = uSInfo.y; vec2 lo = a + px * 2.0, hi = a + k - px * 2.0, uv = a + s.xy * k; float r = 0.0; if (!S3SOFT) r = texture(uShadow, vec3(clamp(uv, lo, hi), s.z)); else if (S3QUICK) r = 0.25 * (texture(uShadow, vec3(clamp(uv + vec2(-0.9, -0.35) * px, lo, hi), s.z)) + texture(uShadow, vec3(clamp(uv + vec2(0.35, -0.9) * px, lo, hi), s.z)) + texture(uShadow, vec3(clamp(uv + vec2(0.9, 0.35) * px, lo, hi), s.z)) + texture(uShadow, vec3(clamp(uv + vec2(-0.35, 0.9) * px, lo, hi), s.z))); else { for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) r += texture(uShadow, vec3(clamp(uv + vec2(x, y) * px, lo, hi), s.z)); r /= 9.0; } float fade = clamp((uSplit.w - d) / (uSplit.w * 0.1), 0.0, 1.0); return mix(1.0, r, uSInfo.z * fade); }\nvec3 brdf(vec3 n, vec3 v, vec3 l, vec3 alb, vec3 f0, float a2, float k, float nv) { float nl = dot(n, l); if (nl <= 0.0) return vec3(0.0); vec3 h = normalize(v + l); float nh = clamp(dot(n, h), 0.0, 1.0), lh = clamp(dot(l, h), 0.0, 1.0); float t = nh * nh * (a2 - 1.0) + 1.0;\n#ifdef SIMPLE\nreturn (alb + f0 * min(a2 / (t * t * max(0.1, lh * lh) * (sqrt(sqrt(a2)) * 4.0 + 2.0)), 16.0)) * nl;\n#endif\nfloat D = a2 / (PI * t * t); if (S3ANISO) { float a = sqrt(a2), at = max(a * (1.0 + uCoat.z), 1e-3), ab = max(a * (1.0 - uCoat.z), 1e-3), th = dot(gT, h) / at, bh = dot(gB, h) / ab, q = th * th + bh * bh + nh * nh; D = 1.0 / (PI * at * ab * q * q); } float V = 0.25 / ((nl * (1.0 - k) + k) * (nv * (1.0 - k) + k)); float u = 1.0 - lh, u2 = u * u; vec3 F = f0 + (1.0 - f0) * (u2 * u2 * u); return (alb + min(D * V, 64.0) * F * PI) * nl; }\nvec3 light(vec3 n, vec3 v, vec3 l, vec3 alb, vec3 f0, float a2, float k, float nv) { vec3 c = brdf(n, v, l, alb, f0, a2, k, nv); if (S3SSS) { float w = dot(n, l), wrap = max((w + uCoat.w) / ((1.0 + uCoat.w) * (1.0 + uCoat.w)), 0.0) - max(w, 0.0), thru = pow(clamp(dot(v, -normalize(l + n * 0.3)), 0.0, 1.0), 4.0) * uCoat.w; c += alb * uSss.rgb * (max(wrap, 0.0) + thru); } if (S3COAT) { float nl = max(dot(gN, l), 0.0); vec3 h = normalize(v + l); float nh = clamp(dot(gN, h), 0.0, 1.0), lh = clamp(dot(l, h), 0.05, 1.0), r = clamp(1.0 - uCoat.y, 0.045, 1.0), q = r * r * r * r, t = nh * nh * (q - 1.0) + 1.0, u = 1.0 - lh, u2 = u * u, F = (0.04 + 0.96 * u2 * u2 * u) * uCoat.x; c = c * (1.0 - F) + min(q / (PI * t * t) * 0.25 / (lh * lh), 64.0) * F * PI * nl; } return c; }\nvec3 baked(vec3 n, vec3 g) { if (uGi == 3) return max(uSh[0].rgb * 0.282095 + 0.488603 * (uSh[1].rgb * n.y + uSh[2].rgb * n.z + uSh[3].rgb * n.x) + 1.092548 * (uSh[4].rgb * n.x * n.y + uSh[5].rgb * n.y * n.z + uSh[7].rgb * n.x * n.z) + uSh[6].rgb * 0.315392 * (3.0 * n.z * n.z - 1.0) + uSh[8].rgb * 0.546274 * (n.x * n.x - n.y * n.y), vec3(0.0)); if (uGi == 1) return texture(uLm, vLm).rgb; vec3 c = texture(uLm, vec2(vLm.x, vLm.y * 0.5)).rgb, d = texture(uLm, vec2(vLm.x, vLm.y * 0.5 + 0.5)).rgb - 0.5; return c * max(dot(n, d) + 0.5, 0.0) / max(dot(g, d) + 0.5, 0.05); }\nvec3 cookie(int i) { for (int k = 0; k < uCkN; k++) if (int(uCkI[k]) == i) { vec4 p = uCkM[k] * vec4(vPos, 1.0); vec2 u = i < 0 ? fract(p.xy) : p.xy / p.w * 0.5 + 0.5; if (i >= 0 && (u.x < 0.0 || u.y < 0.0 || u.x > 1.0 || u.y > 1.0)) return vec3(0.0); return textureLod(uCk, (clamp(u, 0.004, 0.996) + vec2(k & 1, k >> 1)) * 0.5, 0.0).rgb; } return vec3(1.0); }\nstruct Surf { vec3 albedo; float alpha; vec3 normal; bool bumped; float metallic, smoothness, occlusion; vec3 emission; float cutoff; }; uniform vec4 uTime;\n//@SURFACE\nvoid main() {\n  float dist = length(vPos - uEye); vec3 gn = vNor * inversesqrt(max(dot(vNor, vNor), 1e-12)); if ((uFlags & 8) != 0 && dot(gn, uEye - vPos) < 0.0) gn = -gn; Surf s; s.albedo = vec3(1.0); s.alpha = 1.0; s.normal = vec3(0.0, 0.0, 1.0); s.bumped = false; s.metallic = 0.0; s.smoothness = 0.5; s.occlusion = 1.0; s.emission = vec3(0.0); s.cutoff = uPbr.z; surface(s, gn);\n  if (uMode == 1 && s.alpha < s.cutoff) discard; if (S3FADE) { float g = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(0.06711056, 0.00583715)))); if (uFade > 0.0 ? g >= uFade : g < -uFade) discard; } float al = uMode >= 2 ? s.alpha : 1.0; vec3 em = s.emission; if ((uFlags & 4) != 0) { oCol = vec4(tone((S3FOG ? fog(s.albedo + em, dist) : s.albedo + em)), uSsr > 0 && uMode < 2 ? 0.0 : al); return; }\n  vec3 n = gn; if (s.bumped) n = normalize(normalize(vTan + vec3(1e-6)) * s.normal.x + normalize(vBit + vec3(1e-6)) * s.normal.y + gn * s.normal.z);\n  vec3 v = normalize(uEye - vPos); float nv = clamp(dot(n, v), 1e-3, 1.0), metal = s.metallic, rough = clamp(1.0 - s.smoothness, 0.045, 1.0), a = max(rough * rough, 0.002), a2 = a * a, k = a * 0.5; vec3 f0 = mix(vec3(0.04), s.albedo, metal), alb = s.albedo * (1.0 - metal);\n  gT = normalize(vTan + vec3(1e-6)); gB = normalize(vBit + vec3(1e-6)); gN = gn; vec3 r = vec3(0.0); if (S3SUN && (uFlags & 128) == 0) r += light(n, v, uSunDir.xyz, alb, f0, a2, k, nv) * uSunCol.rgb * ((uFlags & 16) != 0 ? shadow(gn) : 1.0) * (uCkN > 0 ? cookie(-1) : vec3(1.0));\n  for (int j = 0; j < uLightCount; j++) { int i = j < 4 ? uLIa[j] : uLIb[j - 4]; vec4 LP = LT(i, 0); vec3 d = LP.xyz - vPos; float q = dot(d, d), s = q * LP.w; if (s >= 1.0 || dot(n, d) <= 0.0 && !S3SSS && !S3COAT) continue; vec4 LC = LT(i, 1), LD = LT(i, 2); float at = clamp(1.0 - s * s, 0.0, 1.0); at = at * at / max(q, 0.01); vec3 l = d * inversesqrt(max(q, 1e-6)); float sp = clamp(dot(LD.xyz, -l) * LC.w + LD.w, 0.0, 1.0); r += light(n, v, l, alb, f0, a2, k, nv) * LC.rgb * at * sp * sp * ((uFlags & 16) != 0 && at * sp > 0.0 ? local(i, gn, d) : 1.0) * (uCkN > 0 ? cookie(i) : vec3(1.0)); }\n  float occ = s.occlusion; vec3 irr = mix(mix(uGround, uHorizon, 0.5), mix(uHorizon, uSky, 0.6), n.y * 0.5 + 0.5) * uAmbient * 0.8; if ((uEnvF & 1) != 0) irr = texture(uIrr, n).rgb * uAmbient; if (uAmbOwn != 0) irr = (n.y > 0.0 ? mix(uAmbE, uAmbS, n.y) : mix(uAmbE, uAmbG, -n.y)) * uAmbient; float dim = 1.0; if (uGi != 0) { float was = dot(irr, vec3(0.333)); irr = baked(n, gn); dim = clamp(dot(irr, vec3(0.5)) / max(was, 1e-4), 0.0, 1.0); } vec3 rd = reflect(-v, n); vec3 spec; if ((uEnvF & 2) != 0) spec = mirrored(rd, rough * 5.0); else spec = mix(sky(rd), irr, rough) * uAmbient; if ((uEnvF & 4) == 0) spec *= dim; vec4 e = rough * vec4(-1.0, -0.0275, -0.572, 0.022) + vec4(1.0, 0.0425, 1.04, -0.04); float b = min(e.x * e.x, exp2(-9.28 * nv)) * e.x + e.y; vec2 ab = vec2(-1.04, 1.04) * b + e.zw;\n  if (uShow > 0 && uShow < 4) { oCol = vec4(tone(uShow == 1 ? s.albedo + em : uShow == 2 ? n * 0.5 + 0.5 : uGi != 0 ? irr : vec3(0.02)), al); return; } r += (alb * irr + spec * (f0 * ab.x + ab.y)) * occ; if (S3COAT) { float cv = clamp(dot(gn, v), 1e-3, 1.0), u = 1.0 - cv, u2 = u * u, F = (0.04 + 0.96 * u2 * u2 * u) * uCoat.x; vec3 cd = reflect(-v, gn); r = r * (1.0 - F) + ((uEnvF & 2) != 0 ? mirrored(cd, (1.0 - uCoat.y) * 5.0) : sky(cd) * uAmbient) * F * occ; } r += em; if (uSsr > 0 && uMode < 2) al = clamp((dot(f0, vec3(0.333)) * ab.x + ab.y) * 4.0, 0.0, 1.0) * smoothstep(0.35, 0.75, s.smoothness) + (rough < 0.05 ? 0.0 : 0.0); oCol = vec4(tone((S3FOG ? fog(r, dist) : r)), al); }".Replace("//@SURFACE", (surface == null) ? "uniform sampler2D uHgt, uDet, uDetN; uniform vec4 uDetP; void surface(inout Surf s, vec3 gn) { vec2 U = vUv; if ((uFlags & 256) != 0) { vec3 V = normalize(uEye - vPos); vec3 q = vec3(dot(V, normalize(vTan)), dot(V, normalize(vBit)), abs(dot(V, gn))); U += (texture(uHgt, vUv).g - 0.5) * uDetP.w * q.xy / (q.z + 0.42); } vec4 c = texture(uTex, U) * uColor * vCol; if ((uFlags & 512) != 0) c.rgb = min(c.rgb * texture(uDet, vUv * uDetP.xy).rgb * 4.5947938, vec3(1.0)); s.albedo = c.rgb; s.alpha = c.a; s.emission = uEmit.rgb * ((uFlags & 2) != 0 ? texture(uEmitTex, U).rgb : vec3(1.0)); if ((uFlags & 4) != 0) return; if ((uFlags & 1) != 0) { s.normal = texture(uNorm, U).xyz * 2.0 - 1.0; s.normal.xy *= uPbr.w; s.bumped = true; } if ((uFlags & 1024) != 0) { vec3 dn = texture(uDetN, vUv * uDetP.xy).xyz * 2.0 - 1.0; dn.xy *= uDetP.z; s.normal = normalize(vec3(s.normal.xy + dn.xy, s.normal.z * dn.z)); s.bumped = true; } float rg = 1.0 - uPbr.y; s.metallic = uPbr.x; if ((uFlags & 64) != 0) { vec4 mk = texture(uMask, U); rg *= mk.g; s.metallic *= mk.b; } s.smoothness = 1.0 - rg; if ((uFlags & 32) != 0) s.occlusion = texture(uOcc, U).r; }" : (head + surface)));
} internal static (string vs, string fs) LitText(Variants.Key? k) => (lit.VertexText, k is { } q ? Variants.Text(lit.FragmentText, q) : lit.FragmentText); internal static ShaderProgram Caster(string name, string head, string vertex, string clip) => new(name, Vertex(DepthVs, vertex == null ? null : head + vertex), clip == null ? DepthFs : clip);
    static readonly ShaderProgram lit = Lit("Lit", "", null, null), depth = Caster("Depth", "", null, null), line = new("Line", LineVs, LineFs), solid = new("Solid", SolidVs, SolidFs), grid = new("Grid", GridVs, GridFs), wire = new("Wires", Vertex(DepthVs, null).Replace("gl_Position = uVP * w; }", "gl_Position = uVP * w; gl_Position.z -= 0.0004 * gl_Position.w; }"), "out vec4 o; void main() { o = vec4(0.02, 0.05, 0.09, 0.75); }");
    struct Item { public Crowd crowd; public DecalProjector decal; public VisualEffect fx; public FlowRenderer flow; public Mesh mesh; public int sub; public Material mat; public Matrix4x4 m; public Bounds b; public float dist; public bool receive; public int flip, bone; public ReflectionProbe probe, probe2; public int pw, fade; public float tint; public SpriteRenderer sprite; public Canvas canvas; public Star3D.Tilemaps.TilemapRenderer tiles; public long key; public long group, gkey; public float gdist; public bool owner; public Texture lm; public int lx, ly, ls; public Vector4 lt; public Vector4[] sh; public readonly bool Flat
{
    get
    {
        if ((object)sprite == null && (object)tiles == null)
        {
            return (object)shape != null;
        }
        return true;
    }
} public readonly bool Late
{
    get
    {
        if ((object)decal == null && (object)fx == null && (object)canvas == null && !Flat)
        {
            return mat.surface >= SurfaceType.Transparent || mat.renderQueue > 2500 && mat.customShader is { lab: not null };
        }
        return true;
    }
} 
    public SpriteShapeRenderer shape;

    public long lkey;

    public int layer;

    public uint rl;

    public readonly int Layer2
    {
        get
        {
            if ((object)sprite == null)
            {
                if ((object)tiles == null)
                {
                    return shape.sortingLayerID;
                }
                return tiles.sortingLayerID;
            }
            return sprite.sortingLayerID;
        }
    }
}
    static int Tie(in Item a, in Item b) { if (a.canvas is not null && b.canvas is not null) return a.canvas.renderOrder.CompareTo(b.canvas.renderOrder); if (a.sprite is not null && b.sprite is not null) { int t = a.sprite.sprite.texture.GetInstanceID().CompareTo(b.sprite.sprite.texture.GetInstanceID()); return t != 0 ? t : a.sprite.GetInstanceID().CompareTo(b.sprite.GetInstanceID()); } return a.mat.GetInstanceID().CompareTo(b.mat.GetInstanceID()); }
    static Material spriteMat; static Material SpriteMat => spriteMat ??= new() { name = "Sprites-Default", shading = MaterialShader.Unlit, surface = SurfaceType.Transparent }; private static float Depth(in View v, Vector3 p)
{
    Camera cam = v.cam;
    if ((object)cam == null || cam.transparencySortMode != TransparencySortMode.CustomAxis)
    {
        Camera cam2 = v.cam;
        if ((object)cam2 == null || cam2.transparencySortMode != TransparencySortMode.Orthographic)
        {
            cam2 = v.cam;
            if ((object)cam2 == null || cam2.transparencySortMode != TransparencySortMode.Perspective)
            {
                if (!v.ortho)
                {
                    return (p - v.eye).sqrMagnitude;
                }
                return Vector3.Dot(p - v.eye, v.forward);
            }
            return (p - v.eye).sqrMagnitude;
        }
        return Vector3.Dot(p - v.eye, v.forward);
    }
    return Vector3.Dot(p - v.eye, cam.transparencySortAxis);
}
    static void Group(ref Item it, Renderer r, in View v) { if (SortingGroup.count == 0) return; SortingGroup g = null; for (var t = r.transform; t is not null; t = t.parent) if (t.gameObject.GetComponent<SortingGroup>() is { enabled: true } x) g = x; if (g is null) return; it.group = g.GetInstanceID(); it.gkey = SortKey(g.sortingLayerID, g.sortingOrder); it.gdist = Depth(v, g.transform.position); }
    static readonly List<Item> items = new(), casters = new(); static readonly List<Matrix4x4> batch = new(); static int ibo, lineVao, lineVbo, emptyVao, epoch, shadowTex, shadowFbo, shadowSize; public static FrameStats stats; static readonly Vector4[] srect = new Vector4[4]; static readonly Matrix4x4[] sm = new Matrix4x4[4]; static Vector4 split; static int cascades;
    public struct View { public Matrix4x4 view, proj; public Vector3 eye, forward; public float near, far; public bool ortho; public int mask; public CameraClearFlags clear; public Color back; public bool still_, capture, noPost, smooth, noFog; /// 1 plain colours, 2 normals, 3 baked light, 4 wires on top, 5 only wires.
        public int show; public Camera cam; /// Draws only these, lit by one light from this direction, when set.
        public IReadOnlyList<Renderer> only; public Vector3 lightFrom; 
    /// Draws also what is switched off.
    public bool even; public Matrix4x4 still;

    public Vector2 shift;

    public int frame;
}
    static void Prepare() { if (epoch == GL.epoch) return; epoch = GL.epoch; ibo = GL.NewBuffer(); lineVao = GL.NewVao(); lineVbo = GL.NewBuffer(); emptyVao = GL.NewVao(); shadowSize = 0; localSize = 0; hdrFormat = 0; }
    static bool Shown(GameObject g) { for (var t = g.transform; t is not null; t = t.parent) if (!t.gameObject.activeSelf) return false; return true; } static Light studio; static Light Studio(Vector3 d) { if (studio is null || studio.destroyed) { studio = new Light { type = LightType.Directional, shadows = LightShadows.Soft }; new GameObject("studio", (Scene)null).Attach(studio); } studio.transform.rotation = Quaternion.LookRotation(d); return studio; }
    static readonly List<Vector4> boneData = new(); static readonly Dictionary<(Transform, int), List<(SkinnedMeshRenderer r, int at)>> boneSets = new();
    /// Where the bones of this body are kept. The parts of one figure (head, arms, clothes) mostly hang on the same bones, so these are worked out once.
    static int Skeleton(SkinnedMeshRenderer r) { int at = boneData.Count / 3; if (r.bones.Length > 0 && r.bones[0] is { } first) { var k = (first, r.BoneCount); if (!boneSets.TryGetValue(k, out var l)) boneSets[k] = l = new(); foreach (var (o, i) in l) if (r.SameBones(o)) return i; l.Add((r, at)); } r.Matrices(boneData); return at; }
    /// A small picture of numbers that is written anew for every picture. Four take turns, so that none is written while the chip still reads it.
    sealed class Numbers(int unit) { readonly int[] id = new int[4], w = new int[4], h = new int[4]; int at, epoch = -1; public int Now { get { if (epoch != GL.epoch) Make(); return id[at]; } }
        void Make() { epoch = GL.epoch; at = 0; for (int i = 0; i < 4; i++) { id[i] = GL.NewTexture(); GL.BindTexture(unit, id[i]); (w[i], h[i]) = (1, 1); GL.TexImage(0, 0x8814, 1, 1, GL.RGBA, GL.FLOAT, default); foreach (var (k, x) in new[] { (0x2801, 0x2600), (0x2800, 0x2600), (0x2802, 0x812F), (0x2803, 0x812F) }) GL.TexParam(k, x); } }
        public void Put(int nw, int nh, ReadOnlySpan<byte> d) { if (epoch != GL.epoch) Make(); at = (at + 1) & 3; GL.BindTexture(unit, id[at]); if (w[at] != nw || h[at] < nh) { (w[at], h[at]) = (nw, nh); GL.TexImage(0, 0x8814, nw, nh, GL.RGBA, GL.FLOAT, d); } else GL.TexPart(0, 0, nw, nh, GL.RGBA, GL.FLOAT, d); GL.uploads++; GL.uploaded += d.Length; } }
    static readonly Numbers bones_ = new(5), lamps_ = new(16); static int BoneTex() => bones_.Now; static void Bones() { int rows = (boneData.Count + 1022) / 1023; while (boneData.Count < rows * 1023) boneData.Add(default); bones_.Put(1023, rows, MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(boneData))); }
    /// In the first picture of a scene everything is drawn, also what stands behind the camera, so that shaders, pictures and shapes are ready before the game moves on and not when something comes into view.
    static int look; internal static void Look(int l) { if (l == look) return; look = l; warmed = null; } static bool warming; static Scene warmed; static void Warm(in View v) { warming = false; if (!Runtime.isPlaying || v.cam is null || v.capture || v.only != null || v.cam.targetTexture != null || ReferenceEquals(warmed, SceneManager.current)) return; warmed = SceneManager.current; warming = true; }
    static readonly Plane[] fr = new Plane[6]; static void Frustum(in Matrix4x4 m) { Vector4 a = m.GetRow(3); for (int i = 0; i < 6; i++) { var r = m.GetRow(i / 2); var p = (i & 1) == 0 ? a + r : a - r; Vector3 n = p; float l = n.magnitude; fr[i] = new() { normal = n / l, distance = p.w / l }; } } static bool Inside(in Bounds b, int planes = 6) { for (int i = 0; i < planes; i++) { var n = fr[i].normal; if (Vector3.Dot(n, b.center) + fr[i].distance + MathF.Abs(n.x) * b.extents.x + MathF.Abs(n.y) * b.extents.y + MathF.Abs(n.z) * b.extents.z < 0) return false; } return true; }
    /// One thing of the drawing list where it lies: it is a large record, and copying it for every question costs more than the question.
    static ref Item It(int i) => ref CollectionsMarshal.AsSpan(items)[i];
    static Item[] lying = []; static int[] order = []; static Comparison<int> inOrder, inShadow;
    /// Puts the list in order by moving numbers around instead of the records themselves, each of which is moved once.
    static void Arrange(List<Item> l, Comparison<int> by) { int n = l.Count; if (n < 2) return; if (lying.Length < n) { lying = new Item[n * 3 / 2 + 16]; order = new int[lying.Length]; } l.CopyTo(lying); for (int i = 0; i < n; i++) order[i] = i; var o = order.AsSpan(0, n); o.Sort(by); var to = CollectionsMarshal.AsSpan(l); for (int i = 0; i < n; i++) to[i] = lying[o[i]]; Array.Clear(lying, 0, n); }
    static int InShadow(in Item a, in Item b) { bool x = Bare(a.mat), y = Bare(b.mat); int c = y.CompareTo(x); if (c != 0) return c; c = (a.bone < 0).CompareTo(b.bone < 0); if (c != 0) return c; c = a.mesh.GetInstanceID().CompareTo(b.mesh.GetInstanceID()); if (c != 0) return c; c = a.sub.CompareTo(b.sub); if (c == 0 && !x) c = a.mat.GetInstanceID().CompareTo(b.mat.GetInstanceID()); return c != 0 ? c : a.bone.CompareTo(b.bone); }
    static int InOrder(in Item a, in Item b7)
    {
        bool late = a.Late;
        bool late2 = b7.Late;
        if (late != late2)
        {
            if (!late)
            {
                return -1;
            }
            return 1;
        }
        if (late)
        {
            int num9;
            if (a.group != 0L && a.group == b7.group)
            {
                num9 = a.key.CompareTo(b7.key);
                if (num9 == 0)
                {
                    int num10 = b7.dist.CompareTo(a.dist);
                    if (num10 == 0)
                    {
                        return Tie(in a, in b7);
                    }
                    return num10;
                }
                return num9;
            }
            long num11 = ((a.group != 0L) ? a.gkey : a.key);
            long value = ((b7.group != 0L) ? b7.gkey : b7.key);
            num9 = num11.CompareTo(value);
            if (num9 != 0)
            {
                return num9;
            }
            if ((object)a.mat != null && (object)b7.mat != null)
            {
                num9 = Queue(a.mat).CompareTo(Queue(b7.mat));
                if (num9 != 0)
                {
                    return num9;
                }
            }
            float value2 = ((a.group != 0L) ? a.gdist : a.dist);
            num9 = ((b7.group != 0L) ? b7.gdist : b7.dist).CompareTo(value2);
            if (num9 != 0)
            {
                return num9;
            }
            if (a.group != b7.group)
            {
                return a.group.CompareTo(b7.group);
            }
            return Tie(in a, in b7);
        }
        int num12 = Queue(a.mat).CompareTo(Queue(b7.mat));
        if (num12 != 0)
        {
            return num12;
        }
        num12 = a.mat.GetInstanceID().CompareTo(b7.mat.GetInstanceID());
        if (num12 != 0)
        {
            return num12;
        }
        num12 = a.mesh.GetInstanceID().CompareTo(b7.mesh.GetInstanceID());
        if (num12 != 0)
        {
            return num12;
        }
        num12 = a.sub.CompareTo(b7.sub);
        if (num12 != 0)
        {
            return num12;
        }
        num12 = a.flip.CompareTo(b7.flip);
        if (num12 != 0)
        {
            return num12;
        }
        num12 = a.receive.CompareTo(b7.receive);
        if (num12 != 0)
        {
            return num12;
        }
        num12 = a.lkey.CompareTo(b7.lkey);
        if (num12 != 0)
        {
            return num12;
        }
        num12 = (((object)a.lm != null) ? a.lm.GetInstanceID() : 0).CompareTo(((object)b7.lm != null) ? b7.lm.GetInstanceID() : 0);
        if (num12 == 0) num12 = a.fade.CompareTo(b7.fade); if (num12 == 0 && (object)a.probe == b7.probe) num12 = a.pw.CompareTo(b7.pw); if (num12 == 0 && (object)a.probe == b7.probe && (object)a.probe2 != b7.probe2) num12 = (a.probe2?.GetInstanceID() ?? 0).CompareTo(b7.probe2?.GetInstanceID() ?? 0); return (num12 == 0 && !(a.probe == b7.probe)) ? (((object)a.probe != null) ? a.probe.GetInstanceID() : 0).CompareTo(((object)b7.probe != null) ? b7.probe.GetInstanceID() : 0) : num12;
    }
    static void Instances(List<Matrix4x4> l) { GL.Fresh<Matrix4x4>(GL.ARRAY, CollectionsMarshal.AsSpan(l)); Stand(0); }
    static void Stand(int first) { for (int i = 0; i < 4; i++) GL.Attrib(8 + i, 4, GL.FLOAT, false, 64, first * 64 + i * 16, 1); }
    /// Where everything of a pass stands, worked out before the first drawing and handed to the chip in one go.
    static readonly List<Matrix4x4> stands = new(); static (int next, int first, int count)[] runs = new (int, int, int)[256];
    static void Room(int n) { stands.Clear(); if (runs.Length < n) runs = new (int, int, int)[n * 2]; }
    internal static void Texture(int unit, Texture t, Texture2D fallback) => GL.BindTexture(unit, (t == null ? fallback : t).Handle() is var h && h != 0 ? h : fallback.Handle());
    /// Draws one camera into the framebuffer. Sizes are in pixels.
    
    
    /// Draws a view into a small picture of its own and reads it back.
    public static byte[] Snap(in View v, int w, int h)
{
    Target target = Target.Get("snap", w, h, 32856, 1, z: true);
    FrameStats frameStats = stats;
    Render(in v, new SceneRender(), target.fbo, 0, 0, w, h);
    stats = frameStats;
    GL.BindFbo(target.fbo);
    byte[] result = GL.ReadPixels(0, 0, w, h);
    GL.BindFbo(0);
    return result;
}
    private static void Occlude(in View v, in Matrix4x4 vp)
{
    Hidden.Begin();
    foreach (Item item in items)
    {
        Item current = item;
        if (!current.Late && current.bone < 0 && current.owner && current.mat.surface == SurfaceType.Opaque && (object)current.mesh != null)
        {
            Hidden.Offer(current.mesh, in current.m, in current.b, v.eye);
        }
    }
    foreach (OcclusionPortal item2 in OcclusionPortal.all)
    {
        if (!item2.open && item2.enabled)
        {
            Matrix4x4 t = item2.Room;
            Hidden.Offer(Mesh.Builtin(PrimitiveType.Cube), in t, new Bounds(Vector3.zero, Vector3.one).Transformed(in t), v.eye);
        }
    }
    if (Hidden.Any)
    {
        Hidden.Draw(in vp, v.ortho);
        Matrix4x4 m = vp;
        items.RemoveAll((Item i) => (object)i.canvas == null && i.key != long.MinValue && Hidden.Covered(in i.b, in m));
        stats.hidden += Hidden.count;
    }
} /// Counts pictures shown, so that what moves by itself moves once for each.
    static int tick; /// The last picture went through the effects, so smoothing the edges of the screen itself would be wasted.
    internal static bool effectsUsed; static bool lastEffects;
    
    static readonly List<Light> chosen = new(); private static readonly Vector4[] lsh = new Vector4[32]; static readonly Matrix4x4[] lsm = new Matrix4x4[16]; static int localTex, localFbo, localSize; static float exposure; static int hdrFormat; static readonly Star3D.Rendering.VolumeProfile plain = new();
    /// The eight lamps that matter most for this camera.
    private static void Pick(in View v)
{
    chosen.Clear();
    if (v.only != null)
    {
        return;
    }
    Vector3 eye = v.eye;
    foreach (Light item in Light.all)
    {
        LightType type = item.type;
        if ((type == LightType.Spot || type == LightType.Point) && item.intensity > 0f && item.Live && ((int)item.cullingMask & v.mask) != 0 && Inside(new Bounds(item.transform.position, Vector3.one * item.range * 2f)))
        {
            chosen.Add(item);
        }
    }
    if (chosen.Count > 1)
    {
        chosen.Sort((Light a, Light b) => Rank(b, eye).CompareTo(Rank(a, eye)));
    }
    if (chosen.Count > Math.Min(32, QualitySettings.pixelLightCount))
    {
        int num = Math.Min(32, QualitySettings.pixelLightCount);
        chosen.RemoveRange(num, chosen.Count - num);
    }
    static float Rank(Light l, Vector3 e)
    {
        return ((l.renderMode == LightRenderMode.ForcePixel) ? 1000000f : ((l.renderMode == LightRenderMode.ForceVertex) ? 1E-06f : 1f)) * l.intensity / (1f + Mathf.Max(0f, (l.transform.position - e).magnitude - l.range));
    }
}
    private static void LightUniforms()
{
    GL.BindTexture(16, lamps_.Now);
    GL.Set(cur["uLT"], 16);
    GL.Set(cur["uLPx"], 1f / (float)Math.Max(1, localSize));
    GL.Set(cur["uLShadow"], 9);
    GL.BindTexture(9, (localSize != 0) ? localTex : ShadowTexture());
    lightsOn = long.MinValue;
    UseLights(0L);
}
    /// Shadows of lamps share one picture of 4 x 4 tiles: a spot takes one, a point light takes six.
    private static void LocalShadows()
{
    for (int i = 0; i < 32; i++)
    {
        lsh[i] = new Vector4(-1f, 0f, 0f);
    }
    int num = 0;
    bool flag = false;
    foreach (Light item in chosen)
    {
        flag |= item.shadows != LightShadows.None;
    }
    if (!flag || casters.Count == 0)
    {
        return;
    }
    int num2 = Math.Max(1024, QualitySettings.shadowResolution);
    if (localSize != num2)
    {
        if (localSize != 0)
        {
            GL.DelTexture(localTex);
            GL.DelFbo(localFbo);
        }
        localSize = num2;
        (localTex, localFbo) = DepthPicture(num2, 9);
    }
    GL.BindFbo(localFbo);
    if (!DepthState(num2))
    {
        return;
    }
    int num3 = num2 / 4;
    for (int j = 0; j < chosen.Count; j++)
    {
        Light light = chosen[j];
        if (light.shadows == LightShadows.None)
        {
            continue;
        }
        bool flag2 = light.type == LightType.Point;
        int num4 = ((!flag2) ? 1 : 6);
        if (num + num4 <= 16)
        {
            Vector3 position = light.transform.position;
            float n = Mathf.Min(light.shadowNearPlane * 0.5f, light.range * 0.05f);
            float num5 = (flag2 ? 92f : Mathf.Min(light.spotAngle + 2f, 175f));
            float num6 = 2f * MathF.Tan(num5 * 0.5f * ((float)Math.PI / 180f)) / (float)num3 * 1.6f * light.shadowNormalBias / 0.4f;
            GL.PolygonOffset(1.5f * light.shadowBias / 0.05f, 2f * light.shadowBias / 0.05f);
            lsh[j] = new Vector4(num, light.shadowStrength, (light.shadows == LightShadows.Soft) ? 1 : 0, flag2 ? num6 : (0f - num6));
            int num7 = 0;
            while (num7 < num4)
            {
                Quaternion q = (flag2 ? Quaternion.LookRotation(axes[num7], (num7 == 2 || num7 == 3) ? Vector3.forward : Vector3.up) : light.transform.rotation);
                lsm[num] = Matrix4x4.Perspective(num5, 1f, n, light.range) * Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(position, q, Vector3.one).inverse;
                GL.Viewport(num % 4 * num3, num / 4 * num3, num3, num3);
                Cast(in lsm[num]);
                num7++;
                num++;
            }
        }
    }
    GL.Enable(32823, on: false);
}
    static readonly Vector3[] axes = [new(1, 0, 0), new(-1, 0, 0), new(0, 1, 0), new(0, -1, 0), new(0, 0, 1), new(0, 0, -1)];
    /// The probe that wins at a place, the one behind it, and how much of the second shows (in 16ths).
    static (ReflectionProbe a, ReflectionProbe b, int w) ProbeFor(in Bounds b, ReflectionProbeUsage use) { ReflectionProbe best = null, next = null; static bool Over(ReflectionProbe p, ReflectionProbe q) => q is null || p.importance > q.importance || p.importance == q.importance && p.size.x * p.size.y * p.size.z < q.size.x * q.size.y * q.size.z; foreach (var p in ReflectionProbe.all) { if (!p.enabled || p.map is not { Alive: true } || !p.bounds.Contains(b.center)) continue; if (Over(p, best)) { next = best; best = p; } else if (Over(p, next)) next = p; } if (best is null || use == ReflectionProbeUsage.Simple || best.blendDistance <= 0) return (best, null, 0); var o = b.center - best.bounds.center; var e = best.bounds.extents; float d = Mathf.Min(e.x - MathF.Abs(o.x), Mathf.Min(e.y - MathF.Abs(o.y), e.z - MathF.Abs(o.z))); int w = 16 - (int)MathF.Round(16 * Mathf.Clamp01(d / best.blendDistance)); if (next is null && use == ReflectionProbeUsage.BlendProbes) w = 0; return (best, w > 0 ? next : null, w); }
    static object probeOn; static object probeOn2; static int probeW, envCube; static EnvMap skyEnv, ownEnv; static bool capturing; static readonly object noProbe = new();
     static int envFlags; static float reflect;
    static void UseProbe(ReflectionProbe p, ReflectionProbe q = null, int w = 0) { if (ReferenceEquals(p ?? noProbe, probeOn) && ReferenceEquals(q, probeOn2) && w == probeW) return; probeOn = p ?? noProbe; probeOn2 = q; probeW = w; if (p is null) { GL.BindTex(7, GL.CUBE, envCube); GL.Set(cur["uEnvF"], envFlags); GL.Set(cur["uPPos"], new Vector4(0, 0, 0, reflect)); GL.Set(cur["uPMin"], default(Vector4)); return; } int f = envFlags & 1 | 2 | (p.boxProjection ? 4 : 0); var c = p.transform.position; var b = p.bounds; GL.BindTex(7, GL.CUBE, p.map.cube); GL.Set(cur["uPPos"], new Vector4(c.x, c.y, c.z, p.intensity)); var lo = (Vector4)b.min; lo.w = w / 16f; GL.Set(cur["uPMin"], lo); GL.Set(cur["uPMax"], (Vector4)b.max); if (w > 0) { if (q is not null) { f |= 8 | (q.boxProjection ? 16 : 0); c = q.transform.position; b = q.bounds; GL.BindTex(20, GL.CUBE, q.map.cube); GL.Set(cur["uPPos2"], new Vector4(c.x, c.y, c.z, q.intensity)); GL.Set(cur["uPMin2"], (Vector4)b.min); GL.Set(cur["uPMax2"], (Vector4)b.max); } else if (envCube != 0) { f |= 8; GL.BindTex(20, GL.CUBE, envCube); GL.Set(cur["uPPos2"], new Vector4(0, 0, 0, reflect)); } } GL.Set(cur["uEnvF"], f); }
    /// Keeps the pictures that shiny things reflect up to date.
    
    
    static int slimEpoch = -1; static bool slimOk; internal static bool slim = true; /// Light without transparency fits in half the memory, which a phone feels in every picture.
    static int SceneFormat(int samples) { int f = HdrFormat(samples); if (f != GL.RGBA16F || !slim || ssr) return f; if (slimEpoch != GL.epoch) { slimEpoch = GL.epoch; int b = GL.NewFbo(), r = GL.NewRbo(); GL.BindFbo(b); GL.Rbo(GL.COLOR0, r, GL.SLIM, 8, 8, Math.Max(1, samples)); slimOk = GL.FboOk(); GL.DelFbo(b); GL.DelRbo(r); slimOk &= GL.Error() == 0; } return slimOk ? GL.SLIM : f; }
    static int HdrFormat(int samples) { if (hdrFormat != 0) return hdrFormat; hdrFormat = GL.RGBA8; if (GL.HalfTargets) { int f = GL.NewFbo(), r = GL.NewRbo(); GL.BindFbo(f); GL.Rbo(GL.COLOR0, r, GL.RGBA16F, 8, 8, samples); if (GL.FboOk()) hdrFormat = GL.RGBA16F; GL.DelFbo(f); GL.DelRbo(r); GL.Error(); } return hdrFormat; }
    static ShaderProgram cur; static int serial; static Action<ShaderProgram> begin; static readonly System.Diagnostics.Stopwatch wall = System.Diagnostics.Stopwatch.StartNew(); /// Set when something drawn changes by itself, so the editor keeps drawing.
    public static bool moves; static Vector4 Clock() { float t = Runtime.isPlaying ? Time.time : (float)(wall.Elapsed.TotalSeconds % 3600); return new(t, MathF.Sin(t), MathF.Cos(t), Runtime.isPlaying ? Time.deltaTime : 1 / 60f); }
    /// Makes the program of this material the current one and gives it what is the same for the whole picture.
    /// The program made for a plain material or one shader, before a variant of it was taken.
    static ShaderProgram whole; internal static bool onlyWhole; static bool lampShadows, sunSoft, sunOn, fogOn, ownAmbient, answers; static long keyOn; static ShaderProgram keyFrom, keyGave;
    static int FlagsOf(in Item it, Material mat) { int f = (it.lkey & 0x1000000000000000L) != 0 ? 128 : 0; if (mat.customShader is { } cs && cs != null && cs.Program() != null) return f | (cs.unlit ? 4 : 0) | (mat.doubleSided ? 8 : 0) | (it.receive ? 16 : 0); return f | (mat.normalMap != null ? 1 : 0) | (mat.emissionMap != null ? 2 : 0) | (mat.shading == MaterialShader.Unlit ? 4 : 0) | (mat.doubleSided || mat.backFacesOnly ? 8 : 0) | (it.receive && mat.receiveShadows ? 16 : 0) | (mat.heightMap != null ? 256 : 0) | (mat.detailAlbedoMap != null ? 512 : 0) | (mat.detailNormalMap != null ? 1024 : 0) | (mat.occlusionMap != null ? 32 : 0) | (mat.maskMap != null ? 64 : 0); }
    static Variants.Key KeyOf(in Item it) { var mat = it.mat; var k = new Variants.Key { flags = FlagsOf(in it, mat), mode = (int)mat.surface }; if ((k.flags & 4) != 0) { k.fade = it.fade != 0; k.fog = fogOn; k.ssr = ssr; return k; }
        if (it.probe is null) k.env = envFlags; else { k.env = envFlags & 1 | 2 | (it.probe.boxProjection ? 4 : 0); if (it.pw > 0) { k.two = true; if (it.probe2 is not null) k.env |= 8 | (it.probe2.boxProjection ? 16 : 0); else if (envCube != 0) k.env |= 8; } }
        k.gi = it.lm is not null ? it.lm.height > it.ls ? 2 : 1 : it.sh is not null ? 3 : 0; if ((it.lkey & -1152921504606846977L) == 0 && !special) k.lamps = Math.Min(8, chosen.Count); else for (int j = 0; j < 8; j++) if ((it.lkey >> j * 6 & 0x3F) != 0) k.lamps++; k.lamps = Math.Min(k.lamps, 2);
        bool lit = (k.flags & 16) != 0; k.sun = sunOn && (k.flags & 128) == 0; if (k.sun && lit) { k.cascades = cascades; k.soft = cascades > 0 && sunSoft; k.quick = k.soft && quickSoft; } k.lampShadow = lit && k.lamps > 0 && lampShadows; k.coat = mat.clearCoat > 0; k.aniso = mat.anisotropy != 0; k.sss = mat.subsurface > 0; k.fade = it.fade != 0; k.fog = fogOn; k.own = ownAmbient; k.ssr = ssr; k.simple = ShaderProgram.simple; return k; }
    /// The short program for this thing, or the whole one when it can't be made.
    static ShaderProgram Short(ShaderProgram p, in Item it) { if (!answers) return p; var key = KeyOf(in it); long n = key.Pack(); if (p == keyFrom && n == keyOn && keyGave != null) return keyGave; ShaderProgram v = null; if (p.variants != null && p.variants.TryGetValue(n, out v) && v.Ready) { } else { if (v != null && v.Broken) return p; if ((p.variants?.Count ?? 0) > 200) return p; if (v == null) { var text = Variants.Text(p.FragmentText, in key); (p.variants ??= new())[n] = v = new ShaderProgram(p.Name + " " + n.ToString("x"), p.VertexText, text ?? p.FragmentText) { solo = true, quiet = true }; } if (!v.Use()) return p; } keyFrom = p; keyOn = n; keyGave = v; return v; }
    private static bool Choose(Material m) => Choose(m, default, false); private static bool Choose(Material m, in Item it, bool cut)
{
    Shader customShader = m.customShader;
    ShaderProgram shaderProgram = (((object)customShader != null && customShader != null) ? (customShader.Program() ?? lit) : lit);
    whole = shaderProgram; if (cut) shaderProgram = Short(shaderProgram, in it);
    if (shaderProgram == cur)
    {
        return true;
    }
    if (!shaderProgram.Use())
    {
        Shader customShader2 = m.customShader;
        if ((object)customShader2 != null && customShader2 != null && customShader2.Problem == null)
        {
            customShader2.Fail(shaderProgram.Error);
        }
        shaderProgram = whole = lit;
        if (shaderProgram == cur)
        {
            return true;
        }
        if (!shaderProgram.Use())
        {
            return false;
        }
    }
    cur = shaderProgram; worn = null;
    if (shaderProgram.serial != serial)
    {
        shaderProgram.serial = serial;
        begin(shaderProgram);
    }
    probeOn = null;
    giOn = noProbe;
    lightsOn = long.MinValue;
    return true;
}
    static bool sceneOn; static int sceneC, sceneZ; static Vector4 sceneV, sceneR; internal static void SceneUniforms(ShaderProgram q) { GL.Set(q["uScreen"], sceneV); GL.Set(q["uZ"], sceneR); GL.Set(q["uSceneColor"], 10); GL.Set(q["uSceneDepth"], 11); if (sceneOn) { GL.BindTexture(10, sceneC); GL.BindTexture(11, sceneZ); } else { Texture(10, null, Texture2D.blackTexture); Texture(11, null, Texture2D.whiteTexture); } }
    static object giOn; static void Gi(in Item it) { object k = it.lm ?? (object)it.sh; if (giOn == k && k is null) return; giOn = k; if (it.lm is not null) { GL.Set(cur["uGi"], it.lm.height > it.ls ? 2 : 1); GL.Set(cur["uLm"], 15); GL.BindTexture(15, it.lm.Handle()); GL.Set(cur["uLmT"], it.lt); } else if (it.sh is not null) { GL.Set(cur["uGi"], 3); GL.Set(cur["uSh"], it.sh); GL.Set(cur["uLmT"], default(Vector4)); } else { GL.Set(cur["uGi"], 0); GL.Set(cur["uLmT"], default(Vector4)); } }
    /// Whether any open scene has baked light.
    internal static bool baked; static int bakeSerial, bakeHash; static void Baked() { int h = 17; baked = false; foreach (var s in SceneManager.loaded) if (s.render.lightingData is { } d && d != null) { baked = true; h = h * 31 + d.GetInstanceID() + s.GetHashCode(); } if (h != bakeHash) { bakeHash = h; bakeSerial++; } } public static void ForgetBaked() => bakeHash = 0;
    static Material worn; static int wornWay;
    private static void Setup(in Item it)
{
    Material mat = it.mat;
    UseProbe(it.probe, it.probe2, it.pw); GL.Set(cur["uFade"], it.fade / 32f);
    Gi(in it);
    UseLights(it.lkey);
    int num = (((it.lkey & 0x1000000000000000L) != 0L) ? 128 : 0);
    // the next thing often wears the same material, and then the chip knows all of this already
    int way = HashCode.Combine(num, it.flip, it.receive, it.fade); if (ReferenceEquals(mat, worn) && way == wornWay && mat.customShader is null) return; worn = mat; wornWay = way;
    GL.Set(cur["uSsr"], ssr ? 1 : 0);
    GL.Set(cur["uCoat"], new Vector4(mat.clearCoat, mat.clearCoatSmoothness, Mathf.Clamp(mat.anisotropy, -0.95f, 0.95f), mat.subsurface));
    if (mat.subsurface > 0f)
    {
        GL.Set(cur["uSss"], mat.subsurfaceColor.linear);
    }
    Shader customShader = mat.customShader;
    if ((object)customShader != null && whole != lit)
    {
        moves |= customShader.animated;
        GL.Enable(2884, !mat.doubleSided);
        GL.CullFace((it.flip == 1 != mat.backFacesOnly) ? 1029 : 1028);
        Mix_(mat);
        GL.Set(cur["uFlags"], num | (customShader.unlit ? 4 : 0) | (mat.doubleSided ? 8 : 0) | (it.receive ? 16 : 0));
        GL.Set(cur["uMode"], (int)mat.surface);
        GL.Set(cur["uPbr"], new Vector4(mat.metallic, mat.smoothness, mat.cutoff, mat.normalScale));
        GL.Set(cur["uST"], new Vector4(mat.tiling.x, mat.tiling.y, mat.offset.x, mat.offset.y));
        customShader.Feed(cur, mat);
        return;
    }
    GL.Enable(2884, !mat.doubleSided);
    GL.CullFace((it.flip == 1 != mat.backFacesOnly) ? 1029 : 1028);
    Mix_(mat);
    int num2 = (int)(((mat.normalMap != null) ? 1u : 0u) | (uint)((mat.emissionMap != null) ? 2 : 0) | (uint)((mat.shading == MaterialShader.Unlit) ? 4 : 0) | (uint)((mat.doubleSided || mat.backFacesOnly) ? 8 : 0) | (uint)((it.receive && mat.receiveShadows) ? 16 : 0) | (uint)num | (uint)((mat.heightMap != null) ? 256 : 0) | (uint)((mat.detailAlbedoMap != null) ? 512 : 0) | (uint)((mat.detailNormalMap != null) ? 1024 : 0) | (uint)((mat.occlusionMap != null) ? 32 : 0)) | ((mat.maskMap != null) ? 64 : 0);
    GL.Set(cur["uFlags"], num2);
    GL.Set(cur["uMode"], (int)mat.surface);
    GL.Set(cur["uColor"], mat.color.linear);
    GL.Set(cur["uPbr"], new Vector4(mat.metallic, mat.smoothness, mat.cutoff, mat.normalScale));
    Color v = mat.emission.linear * mat.emissionIntensity;
    GL.Set(cur["uEmit"], v);
    GL.Set(cur["uST"], new Vector4(mat.tiling.x, mat.tiling.y, mat.offset.x, mat.offset.y));
    Texture(0, mat.mainTexture, Texture2D.whiteTexture);
    if ((num2 & 0x700) != 0)
    {
        GL.Set(cur["uDetP"], new Vector4(mat.detailTiling.x, mat.detailTiling.y, mat.detailNormalScale, mat.heightScale));
        GL.Set(cur["uHgt"], 17);
        GL.Set(cur["uDet"], 18);
        GL.Set(cur["uDetN"], 19);
        if ((num2 & 0x100) != 0)
        {
            Texture(17, mat.heightMap, Texture2D.grayTexture);
        }
        if ((num2 & 0x200) != 0)
        {
            Texture(18, mat.detailAlbedoMap, Texture2D.grayTexture);
        }
        if ((num2 & 0x400) != 0)
        {
            Texture(19, mat.detailNormalMap, Texture2D.flatNormal);
        }
    }
    if ((num2 & 1) != 0)
    {
        Texture(1, mat.normalMap, Texture2D.flatNormal);
    }
    if ((num2 & 0x40) != 0)
    {
        Texture(6, mat.maskMap, Texture2D.whiteTexture);
    }
    if ((num2 & 0x20) != 0)
    {
        Texture(2, mat.occlusionMap, Texture2D.whiteTexture);
    }
    if ((num2 & 2) != 0)
    {
        Texture(3, mat.emissionMap, Texture2D.whiteTexture);
    }
}
    static int ShadowTexture() { int want = QualitySettings.shadowResolution; if (shadowSize == want) return shadowTex; if (shadowSize != 0) { GL.DelTexture(shadowTex); GL.DelFbo(shadowFbo); } shadowSize = want; (shadowTex, shadowFbo) = DepthPicture(want, 4); return shadowTex; }
    static (int, int) DepthPicture(int size, int unit) { int t = GL.NewTexture(); GL.BindTexture(unit, t); GL.TexImage(0, GL.DEPTH24, size, size, GL.DEPTH_COMP, GL.UINT, default); GL.TexParam(0x2801, 0x2601); GL.TexParam(0x2800, 0x2601); GL.TexParam(0x2802, 0x812F); GL.TexParam(0x2803, 0x812F); GL.TexParam(0x884C, 0x884E); GL.TexParam(0x884D, 0x203); int f = GL.NewFbo(); GL.BindFbo(f); GL.FboTexture(GL.DEPTH_ATT, t); GL.NoColor(); GL.Clear(Color.black, false); return (t, f); }
    static bool DepthState(int size) { GL.Enable(GL.SCISSOR, false); GL.Enable(GL.DEPTH_TEST); GL.DepthFunc(0x203); GL.DepthMask(true); GL.Enable(GL.BLEND, false); GL.Viewport(0, 0, size, size); GL.Clear(Color.black, false); if (!depth.Use()) return false; GL.BindTexture(5, BoneTex()); GL.Enable(GL.POLY_OFFSET); GL.PolygonOffset(1.5f, 2); GL.Enable(GL.CULL, false); Arrange(casters, inShadow ??= (x, y) => InShadow(in lying[x], in lying[y])); return true; }
    /// Bodies with bones that share mesh and material are drawn together: their place comes from the bones, so the free corner of the matrix tells where each one's bones begin.
    internal static bool together = true; static bool Alike(Material m) => together && (m.customShader is null || m.customShader == null); static Matrix4x4 Boned(Matrix4x4 m, int bone) { m.m00 = bone; return m; }
    /// Throws a shadow by its shape alone: then the material does not matter, shapes that differ only in it are drawn together, and the chip need not look at a single dot.
    static bool Bare(Material m) => m.surface != SurfaceType.Cutout && (m.customShader is null || m.customShader == null); static readonly ShaderProgram depthBare = new("Depth only", depth.VertexText, "void main() { }");
    static void Cast(in Matrix4x4 m) { Frustum(m); Room(casters.Count); int n = 0; var cs_ = CollectionsMarshal.AsSpan(casters);
            for (int i = 0; i < cs_.Length;) { ref var it = ref cs_[i]; int first = stands.Count, j = i; if (it.crowd is { } cw) { var one = it.mesh.bounds; batch.Clear(); cw.Seen(in one, fr, batch, false); stands.AddRange(batch); j++; } else { bool bare = Bare(it.mat), join = it.bone >= 0 && Alike(it.mat); while (j < cs_.Length && cs_[j].crowd is null && cs_[j].mesh == it.mesh && cs_[j].sub == it.sub && (cs_[j].mat == it.mat || bare && Bare(cs_[j].mat)) && (it.bone < 0 ? cs_[j].bone < 0 : join && cs_[j].bone >= 0 || j == i) && stands.Count - first < 1023) { if (Inside(cs_[j].b)) stands.Add(join ? Boned(cs_[j].m, cs_[j].bone) : cs_[j].m); j++; } } if (stands.Count > first) runs[n++] = (i, first, stands.Count - first); i = j; }
            if (n == 0) return; int store = GL.Fresh<Matrix4x4>(GL.ARRAY, CollectionsMarshal.AsSpan(stands)); ShaderProgram on = null;
            for (int q = 0; q < n; q++) { var (i, first, count) = runs[q]; ref var it = ref cs_[i]; if (!it.mesh.Bind()) continue; GL.BindBuffer(GL.ARRAY, store); Stand(first); int bone = it.bone >= 0 && Alike(it.mat) ? 1 << 20 : it.bone;
                if (it.mat.customShader is { } cs && cs != null && (cs.lab != null ? cs.lab.Caster(it.mat) : cs.Caster(it.mat.surface == SurfaceType.Cutout)) is { } dp && dp.Use()) { on = null; GL.Set(dp["uVP"], m); GL.Set(dp["uProc"], it.mesh.how != null ? 1 : 0); GL.Set(dp["uTime"], Clock()); GL.Set(dp["uBones"], 5); GL.Set(dp["uBone"], it.bone); GL.Set(dp["uPbr"], new Vector4(it.mat.metallic, it.mat.smoothness, it.mat.cutoff, it.mat.normalScale)); GL.Set(dp["uST"], new Vector4(it.mat.tiling.x, it.mat.tiling.y, it.mat.offset.x, it.mat.offset.y)); cs.Feed(dp, it.mat); if (it.mesh.Bind()) { GL.BindBuffer(GL.ARRAY, store); Stand(first); it.mesh.Draw(it.sub, count); stats.shadowBatches++; } continue; }
                bool cut = it.mat.surface == SurfaceType.Cutout; var p = cut ? depth : depthBare; if (on != p) { if (!p.Use()) { p = depth; if (!p.Use()) return; } on = p; GL.Set(p["uVP"], m); GL.Set(p["uTex"], 0); GL.Set(p["uBones"], 5); }
                GL.Set(p["uBone"], bone); if (p == depth) { GL.Set(p["uCut"], cut ? new Vector2(it.mat.cutoff, it.mat.color.a) : Vector2.zero); GL.Set(p["uST"], new Vector4(it.mat.tiling.x, it.mat.tiling.y, it.mat.offset.x, it.mat.offset.y)); if (cut) Texture(0, it.mat.mainTexture, Texture2D.whiteTexture); }
                it.mesh.Draw(it.sub, count); stats.shadowBatches++; } }
    private static void Shadows(Light sun, in View v, in Matrix4x4 vp)
{
    ShadowTexture();
    cascades = Mathf.Clamp(QualitySettings.shadowCascades, 1, 4);
    float num = Mathf.Min(QualitySettings.shadowDistance, v.far);
    float near = v.near;
    int num2 = ((cascades == 1) ? 1 : 2);
    int num3 = shadowSize / num2;
    Span<float> span = stackalloc float[4];
    for (int i = 0; i < 4; i++)
    {
        float num4 = ((float)i + 1f) / (float)cascades;
        span[i] = ((i >= cascades - 1) ? num : Mathf.Lerp(near + (num - near) * num4, near * MathF.Pow(num / Mathf.Max(near, 0.05f), num4), 0.75f));
    }
    split = new Vector4(span[0], span[1], span[2], num);
    Matrix4x4 inverse = vp.inverse;
    Vector3[] array = new Vector3[4];
    Vector3[] array2 = new Vector3[4];
    for (int j = 0; j < 4; j++)
    {
        float x = (j & 1) * 2 - 1;
        float y = (j & 2) - 1;
        array[j] = inverse.MultiplyPoint(new Vector3(x, y, -1f));
        array2[j] = inverse.MultiplyPoint(new Vector3(x, y, 1f));
    }
    Matrix4x4 b = Matrix4x4.Rotate(Quaternion.Inverse(sun.transform.rotation));
    GL.BindFbo(shadowFbo);
    if (!DepthState(shadowSize))
    {
        cascades = 0;
        return;
    }
    GL.PolygonOffset(1.5f * sun.shadowBias / 0.05f, 2f * sun.shadowBias / 0.05f);
    float num5 = near;
    Span<Vector3> span2 = stackalloc Vector3[8];
    for (int k = 0; k < cascades; k++)
    {
        Vector3 vector = default;
        for (int l = 0; l < 4; l++)
        {
            Vector3 vector2 = array2[l] - array[l];
            float num6 = v.far - v.near;
            span2[l] = array[l] + vector2 * ((num5 - v.near) / num6);
            span2[l + 4] = array[l] + vector2 * ((span[k] - v.near) / num6);
            vector += span2[l] + span2[l + 4];
        }
        vector /= 8f;
        float num7 = 0f;
        Span<Vector3> span3 = span2;
        for (int m = 0; m < span3.Length; m++)
        {
            Vector3 vector3 = span3[m];
            num7 = Mathf.Max(num7, (vector3 - vector).magnitude);
        }
        num7 = MathF.Ceiling(num7 * 8f) / 8f;
        float num8 = num7 * 2f / (float)num3;
        Vector3 vector4 = b.MultiplyPoint3x4(vector);
        vector4.x = MathF.Floor(vector4.x / num8) * num8;
        vector4.y = MathF.Floor(vector4.y / num8) * num8;
        Matrix4x4 b2 = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.Translate(-vector4) * b;
        float num9 = num7 + 100f;
        sm[k] = Matrix4x4.Ortho(0f - num7, num7, 0f - num7, num7, 0f - num9, num7) * b2;
        int num10 = k % num2;
        int num11 = k / num2;
        srect[k] = new Vector4((float)num10 / (float)num2, (float)num11 / (float)num2, 1f / (float)num2, num8 * 1.5f * sun.shadowNormalBias / 0.4f);
        GL.Viewport(num10 * num3, num11 * num3, num3, num3);
        Cast(in sm[k]);
        num5 = span[k];
    }
    GL.Enable(32823, on: false);
}
    static void Grid(in View v, in Matrix4x4 vp) { if (!grid.Use()) return; float hgt = MathF.Max(MathF.Abs(v.eye.y), .5f), step = MathF.Pow(10, MathF.Floor(MathF.Log10(hgt / 1.5f))); step = Mathf.Max(step, .1f); GL.Enable(GL.CULL, false); GL.Set(grid["uVP"], vp); GL.Set(grid["uEye"], v.eye); GL.Set(grid["uStep"], step); var q = Mesh.Builtin(PrimitiveType.Plane); if (!q.Bind()) return; batch.Clear(); batch.Add(Matrix4x4.TRS(new(v.eye.x, 0, v.eye.z), Quaternion.identity, Vector3.one * step * 24)); Instances(batch); q.Draw(0, 1); }
    static void Wires(in Matrix4x4 vp) { if (!wire.Use()) return; GL.Set(wire["uVP"], vp); GL.Set(wire["uBones"], 5); GL.BindTexture(5, BoneTex()); GL.Enable(GL.DEPTH_TEST); GL.DepthFunc(0x203); GL.DepthMask(false); GL.Enable(GL.BLEND); GL.BlendAlpha(); foreach (var it in items) { if (it.mesh is null || it.decal is not null || it.fx is not null || it.Flat || it.canvas is not null || it.flow is not null || !it.mesh.Bind()) continue; batch.Clear(); batch.Add(it.m); GL.Set(wire["uBone"], it.bone); Instances(batch); it.mesh.DrawWires(it.sub); } GL.BindVao(0); GL.DepthMask(true); }
    static void Lines(List<Gizmos.V> l, in Matrix4x4 vp) { if (l.Count == 0 || !line.Use()) return; GL.Set(line["uVP"], vp); GL.BindVao(lineVao); GL.BindBuffer(GL.ARRAY, lineVbo); GL.Data<Gizmos.V>(GL.ARRAY, CollectionsMarshal.AsSpan(l), GL.STREAM); GL.Attrib(0, 3, GL.FLOAT, false, 28, 0); GL.Attrib(4, 4, GL.FLOAT, false, 28, 12); GL.DrawArrays(GL.LINES, 0, l.Count); }
    static void DebugLines(in Matrix4x4 vp) { if (Debug.lines.Count == 0) return; var c = Gizmos.color; var m = Gizmos.matrix; bool o = Gizmos.onTop; Gizmos.matrix = Matrix4x4.identity; Gizmos.onTop = false; foreach (var (a, b, col, _) in Debug.lines) { Gizmos.color = col; Gizmos.DrawLine(a, b); } Gizmos.color = c; Gizmos.matrix = m; Gizmos.onTop = o; }
    static void Overlays(in Matrix4x4 vp) { GL.Enable(GL.CULL, false); if (Gizmos.sheets.Count > 0 && solid.Use()) { GL.Set(solid["uVP"], vp); GL.Enable(GL.BLEND); GL.BlendAlpha(); GL.DepthMask(false); foreach (var (m, c) in Gizmos.sheets) if (m.Bind()) { batch.Clear(); batch.Add(Matrix4x4.identity); GL.Set(solid["uColor"], c); Instances(batch); m.Draw(0, 1); } GL.DepthMask(true); } Lines(Gizmos.lines, vp); if (!topLater) OnTop(in vp); }
    static void OnTop(in Matrix4x4 vp) { GL.Enable(GL.DEPTH_TEST, false); Lines(Gizmos.overlay, vp); if (Gizmos.solids.Count > 0 && solid.Use()) { GL.Set(solid["uVP"], vp); GL.Enable(GL.CULL); GL.CullFace(0x404); foreach (var (m, t, c, _) in Gizmos.solids) if (m.Bind()) { batch.Clear(); batch.Add(t); GL.Set(solid["uColor"], c); GL.Enable(GL.CULL, m != Mesh.Builtin(PrimitiveType.Quad)); Instances(batch); m.Draw(0, 1); } } GL.Enable(GL.DEPTH_TEST); }
    public static View From(Camera c)
{
    View result = new View
    {
        view = c.worldToCameraMatrix,
        proj = c.projectionMatrix,
        eye = c.transform.position,
        forward = c.transform.forward,
        near = c.nearClipPlane,
        far = c.farClipPlane,
        ortho = c.orthographic,
        mask = c.cullingMask,
        clear = c.clearFlags,
        back = c.backgroundColor,
        cam = c,
        noPost = !c.renderPostProcessing
    };
    AntialiasingMode antialiasing = c.antialiasing;
    result.smooth = (antialiasing == AntialiasingMode.FXAA || antialiasing == AntialiasingMode.SMAA) && c.targetTexture == null;
    return result;
}
    /// The game picture: every camera, lowest depth first. Returns false when there is no camera to draw.
    public static void NextFrame()
{
    tick++;
    CustomRenderTexture.PaintAll();
} public static bool RenderGame(int fbo, int w, int h)
{
    tick++;
    Screen.SetSize(w, h);
    if (Runtime.isPlaying)
    {
        Application.BeforeRender();
    }
    CustomRenderTexture.PaintAll();
    Profiler.Begin("Interface");
    Canvas.UpdateAll();
    Profiler.End();
    stats = default;
    SceneRender rs = SceneManager.current?.render ?? new SceneRender();
    bool result = false; bool effects = false;
    Camera[] array = (from c in Camera.all.Concat(again.Where((Camera c) => !c.destroyed && !Camera.all.Contains(c)))
        orderby c.depth
        select c).ToArray();
    again.Clear();
    Target small = null; int bw = w, bh = h; if (Shrinks(true) && array.Any((Camera c) => c.targetTexture == null)) { (bw, bh) = Small(w, h); small = SmallTarget(bw, bh); }
    RenderPipelineManager.Frame(false);
    Camera[] array2 = array;
    foreach (Camera camera in array2)
    {
        Rect pixelRect = camera.pixelRect;
        Gizmos.Reset();
        int num2 = small?.fbo ?? fbo;
        if (camera.targetTexture != null)
        {
            num2 = camera.targetTexture.Fbo();
        }
        else
        {
            result = true;
        }
        if (small != null && camera.targetTexture == null) { float kx = bw / (float)w, ky = bh / (float)h; pixelRect = new Rect(MathF.Round(pixelRect.x * kx), MathF.Round(pixelRect.y * ky), MathF.Round(pixelRect.width * kx), MathF.Round(pixelRect.height * ky)); }
        int num3 = Math.Max(1, (int)pixelRect.width);
        int num4 = Math.Max(1, (int)pixelRect.height);
        screen = (fbo: num2, w: camera.targetTexture?.width ?? bw, h: camera.targetTexture?.height ?? bh);
        if (Runtime.isPlaying)
        {
            Before(camera);
        }
        foreach (PixelPerfectCamera item in PixelPerfectCamera.all)
        {
            if (item.enabled && (object)item.gameObject == camera.gameObject)
            {
                item.Fit(camera);
                pixelRect = camera.pixelRect;
                num3 = Math.Max(1, (int)pixelRect.width);
                num4 = Math.Max(1, (int)pixelRect.height);
                snapTo = ((item.gridSnapping != PixelPerfectCamera.GridSnapping.None) ? item : null);
            }
        }
        if (camera.targetTexture == null) lastEffects = false; View v = From(camera);
        if (camera.antialiasing == AntialiasingMode.TAA)
        {
            v.still = v.proj;
            v.frame = tick;
            int i = tick % 8 + 1;
            v.shift = new Vector2(H(i, 2) / (float)num3, H(i, 3) / (float)num4);
            v.proj = Matrix4x4.Translate(new Vector3(v.shift.x * 2f, v.shift.y * 2f, 0f)) * v.proj;
        }
        Render(in v, rs, num2, (int)pixelRect.x, (int)pixelRect.y, num3, num4);
        if (Runtime.isPlaying)
        {
            Filters(camera, num2, (int)pixelRect.x, (int)pixelRect.y, num3, num4);
            After(camera);
            GL.BindFbo(small?.fbo ?? fbo);
        }
        if (camera.targetTexture == null) effects |= lastEffects; snapTo = null;
    }
    if (small != null) { Spread(small, fbo, 0, 0, w, h); GL.Viewport(0, 0, w, h); GL.ClearDepth(); }
    effectsUsed = effects; GpuClock.Mark("Interface"); RenderPipelineManager.Frame(true);
    screen = default;
    Overlay(fbo, w, h);
    Target.Tidy();
    RenderTexture.Tidy();
    Action action = afterFrame;
    if (action != null)
    {
        afterFrame = null;
        action();
        GL.BindFbo(fbo);
    }
    return result;
    static float H(int num7, int b)
    {
        float num5 = 1f;
        float num6 = 0f;
        while (num7 > 0)
        {
            num5 /= (float)b;
            num6 += num5 * (float)(num7 % b);
            num7 /= b;
        }
        return num6 - 0.5f;
    }
}

    internal static Action afterFrame;

    private static readonly ShaderProgram copyP = new ShaderProgram("Copy", "out vec2 u; uniform vec4 uST; void main() { vec2 p = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2); u = p * uST.xy + uST.zw; gl_Position = vec4(p * 2.0 - 1.0, 0.0, 1.0); }", "in vec2 u; out vec4 o; uniform sampler2D uTex; uniform int uEnc; void main() { vec4 c = texture(uTex, u); if (uEnc == 1) c.rgb = mix(c.rgb * 12.92, 1.055 * pow(max(c.rgb, vec3(1e-5)), vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c.rgb)); o = c; }");

    internal static (int fbo, int w, int h) screen;

    private static readonly List<DecalProjector> slides = new List<DecalProjector>();

    private static readonly ShaderProgram lampP = new ShaderProgram("Light 2D", "layout(location=0) in vec3 aPos; layout(location=3) in vec2 aUv; layout(location=4) in vec4 aCol; uniform mat4 uVP; out vec2 vUv; out float vK; void main() { vUv = aUv; vK = aCol.a; gl_Position = uVP * vec4(aPos, 1.0); }", "in vec2 vUv; in float vK; out vec4 o; uniform sampler2D uTex; uniform vec4 uC, uP, uQ; uniform int uKind; void main() { float k = 1.0; vec3 c = uC.rgb; if (uKind == 0) { float d = length(vUv); k = clamp((uP.y - d) / max(uP.y - uP.x, 1e-4), 0.0, 1.0); float a = abs(atan(vUv.x, vUv.y)) * 57.29578 * 2.0; k *= uQ.y >= 359.9 ? 1.0 : clamp((uQ.y - a) / max(uQ.y - uQ.x, 1e-3), 0.0, 1.0); k = mix(k, k * k * (3.0 - 2.0 * k), 0.5); k = pow(k, 0.5 + uC.a * 2.0); } else if (uKind == 1) k = pow(vK, 0.5 + uC.a * 2.0); else if (uKind == 2) { vec4 t = texture(uTex, vUv); c *= t.rgb; k = t.a; } else { o = vec4(0.0, 0.0, 0.0, uC.a); return; } o = vec4(c * k * uP.w, uQ.z > 0.5 ? k : 0.0); }");

    private static bool lit2D;

    private static readonly Dictionary<int, int> layerMap = new Dictionary<int, int>();

    private static readonly List<(int tex, float x)> maps2 = new List<(int, float)>();

    private static int[] mapTex = new int[4];

    private static Vector4 mapAt;

    private static readonly List<Vector2> tv = new List<Vector2>();

    private static readonly List<Vector2> tu = new List<Vector2>();

    private static readonly List<Color> tc = new List<Color>();

    private static readonly List<int> ti = new List<int>();

    internal static readonly List<Camera> again = new List<Camera>();

    private const string SkyFs = "const float PI = 3.14159265;\nuniform vec3 uSky, uHorizon, uGround; uniform float uAmbient, uExposure; uniform vec4 uFog, uFogR; uniform vec3 uAmbS, uAmbE, uAmbG; uniform int uAmbOwn;\nvec3 sky(vec3 d) { float t = d.y; return t > 0.0 ? mix(uHorizon, uSky, pow(clamp(t, 0.0, 1.0), 0.45)) : mix(uHorizon, uGround, pow(clamp(-t, 0.0, 1.0), 0.35)); }\nvec3 tone(vec3 c) { if (uExposure < 0.0) return c; c *= uExposure; c = clamp((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14), 0.0, 1.0); return mix(c * 12.92, 1.055 * pow(max(c, vec3(1e-5)), vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c)); }\nvec3 fog(vec3 c, float d) { float f = uFogR.x < 1.5 ? clamp((uFogR.z - d) / max(uFogR.z - uFogR.y, 1e-4), 0.0, 1.0) : uFogR.x < 2.5 ? exp(-uFog.w * d) : exp(-uFog.w * uFog.w * d * d); return mix(uFog.rgb, c, uFog.w > 0.0 ? f : 1.0); }\nin vec2 v; out vec4 o; uniform mat4 uInv; uniform vec3 uEye; uniform vec4 uSunDir, uSunCol, uSkyP; uniform int uSkyM; uniform sampler2D uPan, uF0, uF1, uF2, uF3, uF4, uF5; vec3 six(vec3 d) { vec3 a = abs(d); if (a.z >= a.x && a.z >= a.y) { vec2 q = vec2(d.z > 0.0 ? d.x : -d.x, d.y) / a.z * 0.5 + 0.5; return d.z > 0.0 ? textureLod(uF0, q, 0.0).rgb : textureLod(uF1, q, 0.0).rgb; } if (a.x >= a.y) { vec2 q = vec2(d.x > 0.0 ? -d.z : d.z, d.y) / a.x * 0.5 + 0.5; return d.x < 0.0 ? textureLod(uF2, q, 0.0).rgb : textureLod(uF3, q, 0.0).rgb; } vec2 q = vec2(d.x, d.y > 0.0 ? -d.z : d.z) / a.y * 0.5 + 0.5; return d.y > 0.0 ? textureLod(uF4, q, 0.0).rgb : textureLod(uF5, q, 0.0).rgb; } void main() { vec4 p = uInv * vec4(v, 1.0, 1.0); vec3 d = normalize(p.xyz / p.w - uEye); if (uSkyM > 0) { float r = uSkyP.w; vec3 e = vec3(cos(r) * d.x - sin(r) * d.z, d.y, sin(r) * d.x + cos(r) * d.z); vec3 c = uSkyM == 1 ? textureLod(uPan, vec2(atan(e.x, e.z) / 6.2831853 + 0.5, asin(clamp(e.y, -1.0, 1.0)) / 3.14159265 + 0.5), 0.0).rgb : six(e); o = vec4(tone(c * uSkyP.rgb), 1.0); return; } vec3 c = sky(d); float s = max(dot(d, uSunDir.xyz), 0.0); c += uSunCol.rgb * (smoothstep(0.9994, 0.9998, s) * 4.0 + pow(s, 300.0) * 0.25) * step(0.0, uSunDir.w - 0.5); o = vec4(tone(c), 1.0); }";

    private const string PlainSurface = "uniform sampler2D uHgt, uDet, uDetN; uniform vec4 uDetP; void surface(inout Surf s, vec3 gn) { vec2 U = vUv; if ((uFlags & 256) != 0) { vec3 V = normalize(uEye - vPos); vec3 q = vec3(dot(V, normalize(vTan)), dot(V, normalize(vBit)), abs(dot(V, gn))); U += (texture(uHgt, vUv).g - 0.5) * uDetP.w * q.xy / (q.z + 0.42); } vec4 c = texture(uTex, U) * uColor * vCol; if ((uFlags & 512) != 0) c.rgb = min(c.rgb * texture(uDet, vUv * uDetP.xy).rgb * 4.5947938, vec3(1.0)); s.albedo = c.rgb; s.alpha = c.a; s.emission = uEmit.rgb * ((uFlags & 2) != 0 ? texture(uEmitTex, U).rgb : vec3(1.0)); if ((uFlags & 4) != 0) return; if ((uFlags & 1) != 0) { s.normal = texture(uNorm, U).xyz * 2.0 - 1.0; s.normal.xy *= uPbr.w; s.bumped = true; } if ((uFlags & 1024) != 0) { vec3 dn = texture(uDetN, vUv * uDetP.xy).xyz * 2.0 - 1.0; dn.xy *= uDetP.z; s.normal = normalize(vec3(s.normal.xy + dn.xy, s.normal.z * dn.z)); s.bumped = true; } float rg = 1.0 - uPbr.y; s.metallic = uPbr.x; if ((uFlags & 64) != 0) { vec4 mk = texture(uMask, U); rg *= mk.g; s.metallic *= mk.b; } s.smoothness = 1.0 - rg; if ((uFlags & 32) != 0) s.occlusion = texture(uOcc, U).r; }";

    private static readonly ShaderProgram skyP = new ShaderProgram("Sky", "out vec2 v; void main() { vec2 p = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2); v = p * 2.0 - 1.0; gl_Position = vec4(v, 1.0, 1.0); }", "const float PI = 3.14159265;\nuniform vec3 uSky, uHorizon, uGround; uniform float uAmbient, uExposure; uniform vec4 uFog, uFogR; uniform vec3 uAmbS, uAmbE, uAmbG; uniform int uAmbOwn;\nvec3 sky(vec3 d) { float t = d.y; return t > 0.0 ? mix(uHorizon, uSky, pow(clamp(t, 0.0, 1.0), 0.45)) : mix(uHorizon, uGround, pow(clamp(-t, 0.0, 1.0), 0.35)); }\nvec3 tone(vec3 c) { if (uExposure < 0.0) return c; c *= uExposure; c = clamp((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14), 0.0, 1.0); return mix(c * 12.92, 1.055 * pow(max(c, vec3(1e-5)), vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c)); }\nvec3 fog(vec3 c, float d) { float f = uFogR.x < 1.5 ? clamp((uFogR.z - d) / max(uFogR.z - uFogR.y, 1e-4), 0.0, 1.0) : uFogR.x < 2.5 ? exp(-uFog.w * d) : exp(-uFog.w * uFog.w * d * d); return mix(uFog.rgb, c, uFog.w > 0.0 ? f : 1.0); }\nin vec2 v; out vec4 o; uniform mat4 uInv; uniform vec3 uEye; uniform vec4 uSunDir, uSunCol, uSkyP; uniform int uSkyM; uniform sampler2D uPan, uF0, uF1, uF2, uF3, uF4, uF5; vec3 six(vec3 d) { vec3 a = abs(d); if (a.z >= a.x && a.z >= a.y) { vec2 q = vec2(d.z > 0.0 ? d.x : -d.x, d.y) / a.z * 0.5 + 0.5; return d.z > 0.0 ? textureLod(uF0, q, 0.0).rgb : textureLod(uF1, q, 0.0).rgb; } if (a.x >= a.y) { vec2 q = vec2(d.x > 0.0 ? -d.z : d.z, d.y) / a.x * 0.5 + 0.5; return d.x < 0.0 ? textureLod(uF2, q, 0.0).rgb : textureLod(uF3, q, 0.0).rgb; } vec2 q = vec2(d.x, d.y > 0.0 ? -d.z : d.z) / a.y * 0.5 + 0.5; return d.y > 0.0 ? textureLod(uF4, q, 0.0).rgb : textureLod(uF5, q, 0.0).rgb; } void main() { vec4 p = uInv * vec4(v, 1.0, 1.0); vec3 d = normalize(p.xyz / p.w - uEye); if (uSkyM > 0) { float r = uSkyP.w; vec3 e = vec3(cos(r) * d.x - sin(r) * d.z, d.y, sin(r) * d.x + cos(r) * d.z); vec3 c = uSkyM == 1 ? textureLod(uPan, vec2(atan(e.x, e.z) / 6.2831853 + 0.5, asin(clamp(e.y, -1.0, 1.0)) / 3.14159265 + 0.5), 0.0).rgb : six(e); o = vec4(tone(c * uSkyP.rgb), 1.0); return; } vec3 c = sky(d); float s = max(dot(d, uSunDir.xyz), 0.0); c += uSunCol.rgb * (smoothstep(0.9994, 0.9998, s) * 4.0 + pow(s, 300.0) * 0.25) * step(0.0, uSunDir.w - 0.5); o = vec4(tone(c), 1.0); }");

    private const int Most = 32;

    private static readonly Vector4[] table = new Vector4[320];

    internal static Vector3? eyeNow;

    private static bool special;

    private static bool ssr;

    private static long lightsOn;

    private static int litNow;

    internal static PixelPerfectCamera snapTo;

    internal static void ForgetSky()
    {
        if (skyEnv != null)
        {
            skyEnv.key = 0;
        }
    }

    private static void Plain(int w, int h)
    {
        GL.Viewport(0, 0, w, h);
        GL.Enable(3089, on: false);
        GL.Enable(2929, on: false);
        GL.Enable(3042, on: false);
        GL.Enable(2884, on: false);
        GL.DepthMask(on: false);
    }

    private static void Flat(Matrix4x4 vp, Vector3 eye, Action draw)
    {
        Prepare();
        ShadowTexture();
        float num = exposure;
        Action<ShaderProgram> action = begin;
        int num2 = cascades;
        exposure = -1f;
        cascades = 0;
        chosen.Clear();
        serial++;
        SceneRender rs = new SceneRender
        {
            ambientIntensity = 1f
        };
        begin = (ShaderProgram p) =>
        {
            cur = p;
            Env(p, rs);
            GL.Set(p["uTime"], Clock());
            GL.Set(p["uShow"], 0);
            GL.Set(p["uFog"], default(Vector4));
            GL.Set(p["uVP"], in vp);
            GL.Set(p["uEye"], eye);
            GL.Set(p["uFwd"], Vector3.forward);
            GL.Set(p["uSunDir"], default(Vector4));
            GL.Set(p["uSunCol"], default(Color));
            GL.Set(p["uSInfo"], default(Vector4));
            GL.Set(p["uTex"], 0);
            GL.Set(p["uNorm"], 1);
            GL.Set(p["uOcc"], 2);
            GL.Set(p["uEmitTex"], 3);
            GL.Set(p["uMask"], 6);
            GL.Set(p["uShadow"], 4);
            GL.Set(p["uBones"], 5);
            GL.BindTexture(5, BoneTex());
            GL.BindTexture(4, ShadowTexture());
            LightUniforms();
            probeOn = null;
            giOn = noProbe;
            GL.Set(p["uLm"], 15);
            GL.Set(p["uCkN"], 0);
            SkyMaps(rs);
        };
        cur = null;
        try
        {
            draw();
        }
        finally
        {
            exposure = num;
            begin = action;
            cascades = num2;
            cur = null;
            serial++;
            GL.BindVao(0);
            GL.Use(0);
            GL.DepthMask(on: true);
            GL.Enable(3042, on: false);
            GL.Enable(2884, on: false);
            GL.Enable(2929, on: false);
            GL.BindTexture(0, 0);
        }
    }

    static int onlyPass = -1; static bool blitting;
    private static void One(Mesh mesh, int sub, Matrix4x4 m, Material mat)
    {
        if (mesh != null && mat.customShader is { lab: not null } ls && ls != null) { if (!blitting) { labView = new View { view = Matrix4x4.identity, proj = Matrix4x4.identity, near = .1f, far = 100 }; labSize = new(1, 1); } batch.Clear(); batch.Add(m); var li = new Item { mesh = mesh, sub = sub, mat = mat, m = m, bone = -1 }; if (DrawLab(in li, ls, batch, false, onlyPass)) return; }
        if (!(mesh == null) && Choose(mat) && mesh.Bind())
        {
            Item it = new Item
            {
                mesh = mesh,
                sub = sub,
                mat = mat,
                m = m,
                bone = -1
            };
            Setup(in it);
            GL.Set(cur["uBone"], -1);
            batch.Clear();
            batch.Add(m);
            Instances(batch);
            mesh.Draw(sub, 1);
            stats.batches++;
            stats.instances++;
        }
    }

    internal static void Copy(Texture src, RenderTexture dst, Material mat, Vector4 st, int pass = -1)
    {
        if (GL.epoch == 0)
        {
            return;
        }
        if (dst == null)
        {
            Screen_(src, mat);
            return;
        }
        Prepare();
        if (src == null)
        {
            src = Texture2D.whiteTexture;
        }
        RenderTexture renderTexture = null;
        int fbo = dst.Fbo();
        if ((mat != null && !(src is RenderTexture)) || (object)src == dst)
        {
            renderTexture = RenderTexture.GetTemporary(src.width, src.height);
            Copy(src, renderTexture, null, new Vector4(1f, 1f, 0f));
            src = renderTexture;
        }
        int t = src.Handle();
        GL.BindFbo(fbo);
        Plain(dst.width, dst.height);
        if (mat == null)
        {
            if (copyP.Use())
            {
                GL.BindVao(emptyVao);
                GL.BindTexture(0, t);
                GL.Set(copyP["uTex"], 0);
                GL.Set(copyP["uST"], st);
                GL.Set(copyP["uEnc"], (src is Texture2D texture2D && !texture2D.isLinear) ? 1 : 0);
                GL.DrawArrays(4, 0, 3);
                GL.Use(0);
                GL.BindVao(0);
            }
        }
        else
        {
            Material m = mat.Twin(null);
            m.mainTexture = src;
            m.SetTexture("_MainTex", src);
            m.SetTexture("_BaseMap", src); m.SetTexture("_BlitTexture", src); bool asked = m.customShader is { lab: not null };
            m.doubleSided = true;
            m.surface = SurfaceType.Opaque;
            Flat(Matrix4x4.Ortho(-0.5f, 0.5f, -0.5f, 0.5f, -1f, 1f), new Vector3(0f, 0f, -10f), () =>
            {
                GL.BindFbo(fbo);
                Plain(dst.width, dst.height);
                if (asked) { labSize = new(dst.width, dst.height); onlyPass = pass; blitting = true; } try { One(Mesh.Builtin(PrimitiveType.Quad), 0, Matrix4x4.identity, m); } finally { onlyPass = -1; blitting = false; }
            });
        }
        GL.BindFbo(0);
        if (renderTexture != null)
        {
            RenderTexture.ReleaseTemporary(renderTexture);
        }
    }

    /// Puts a finished picture where the camera draws. A target with many samples takes no copies on a phone, so there it is drawn.
    static void Onto(RenderTexture t, int fbo, int x, int y, int w, int h) { GL.Enable(GL.SCISSOR, false); if (GL.Takes(fbo)) { GL.BindFbo(t.Fbo(), GL.READ_FBO); GL.BindFbo(fbo, GL.DRAW_FBO); GL.BlitTo(w, h, x, y); GL.BindFbo(fbo); return; }
        Prepare(); int tex = t.Handle(); GL.BindFbo(fbo); Plain(w, h); GL.Viewport(x, y, w, h); if (!copyP.Use()) return; GL.BindVao(emptyVao); GL.BindTexture(0, tex); GL.Set(copyP["uTex"], 0); GL.Set(copyP["uST"], new Vector4(1, 1, 0)); GL.Set(copyP["uEnc"], 0); GL.DrawArrays(4, 0, 3); GL.Use(0); GL.BindVao(0); }

    private static void Screen_(Texture src, Material mat)
    {
        if (screen.w <= 0)
        {
            Debug.LogWarning("Graphics.Blit to the screen only works while a camera draws.");
            return;
        }
        RenderTexture temporary = RenderTexture.GetTemporary(screen.w, screen.h);
        Copy(src, temporary, mat, new Vector4(1f, 1f, 0f));
        Onto(temporary, screen.fbo, 0, 0, screen.w, screen.h);
        RenderTexture.ReleaseTemporary(temporary);
    }

    internal static byte[] Shoot(int w, int h)
    {
        if (GL.epoch == 0)
        {
            return new byte[w * h * 4];
        }
        Target target = Target.Get("shoot", w, h, 32856, 1, z: true);
        FrameStats frameStats = stats;
        int width = Screen.width;
        int height = Screen.height;
        RenderGame(target.fbo, w, h);
        Screen.SetSize(width, height);
        stats = frameStats;
        GL.BindFbo(target.fbo);
        byte[] array = GL.ReadPixels(0, 0, w, h);
        for (int i = 3; i < array.Length; i += 4)
        {
            array[i] = byte.MaxValue;
        }
        GL.BindFbo(0);
        return array;
    }

    internal static byte[] Read(int x, int y, int w, int h)
    {
        RenderTexture active = RenderTexture.active;
        if ((object)active != null && active != null)
        {
            GL.BindFbo(active.Fbo());
            byte[] result = GL.ReadPixels(x, y, w, h);
            GL.BindFbo(0);
            return result;
        }
        int width = Screen.width;
        byte[] src = Shoot(width, Screen.height);
        byte[] array = new byte[w * h * 4];
        for (int i = 0; i < h; i++)
        {
            if (y + i >= 0 && y + i < Screen.height && x >= 0 && x < width)
            {
                Buffer.BlockCopy(src, ((y + i) * width + x) * 4, array, i * w * 4, Math.Min(w, width - x) * 4);
            }
        }
        return array;
    }

    private static void Shots(in View v)
    {
        if (v.only != null)
        {
            return;
        }
        foreach (Graphics.Shot shot in Graphics.shots)
        {
            Graphics.Shot current = shot;
            if ((v.mask & (1 << current.layer)) != 0 && (!(current.cam != null) || (object)current.cam == v.cam) && !(current.mesh == null) && (current.mesh.how != null || current.mesh.vertexCount != 0))
            {
                if (current.crowd is { } cw) { var one = current.mesh.bounds; if (cw.Around(in one, out var all)) { var it = new Item { crowd = cw, mesh = current.mesh, sub = current.sub, mat = current.mat, m = current.m, b = all, dist = Depth(in v, all.center), receive = current.receive, flip = v.capture ? 1 : 0, bone = -1 }; if (!current.only && Inside(in all)) items.Add(it); if (current.cast) casters.Add(it); } else for (int i = 0; i < cw.n; i++) { var one_ = current; one_.crowd = null; one_.m = cw.m[i]; one_.tint = one_.m.m32; one_.m.m32 = 0; One(one_, in v); } continue; }
                One(current, in v);
            }
        }
    }
    private static void One(Graphics.Shot current, in View v)
    {
        {
            {
                Bounds b = current.mesh.bounds.Transformed(in current.m);
                Item item = new Item
                {
                    mesh = current.mesh,
                    sub = current.sub,
                    mat = current.mat,
                    tint = current.tint,
                    m = current.m,
                    b = b,
                    dist = Depth(in v, b.center),
                    receive = current.receive,
                    flip = (((current.m.determinant < 0f) ^ v.capture) ? 1 : 0),
                    bone = -1
                };
                if (!current.only && Inside(in b))
                {
                    items.Add(item);
                }
                if (current.cast && current.mat.surface <= SurfaceType.Cutout && !(current.mat.customShader is { lab: { casts: false } }))
                {
                    casters.Add(item);
                }
            }
        }
    }

    /// The camera that stands for the editor's own view, for the passes of scripts.
    internal static Camera sceneEye;

    private static void Buffers(in View v, CameraEvent at, int fbo, int x, int y, int w, int h)
    {
        bool flag = Features(in v, at, fbo, x, y, w, h);
        if (((object)v.cam == null || v.cam.buffers == null || v.capture) && !flag)
        {
            return;
        }
        if (!v.capture && v.cam?.buffers is { } mine) foreach (var (cameraEvent, b) in mine)
        {
            if (cameraEvent == at)
            {
                Run(b, v.proj * v.view, w, h, fbo, x, y);
                flag = true;
            }
        }
        if (flag)
        {
            GL.BindFbo(fbo);
            GL.Viewport(x, y, w, h);
            GL.Enable(3089);
            GL.Scissor(x, y, w, h);
            GL.Enable(2929);
            GL.DepthFunc(515);
            GL.DepthMask(at < CameraEvent.BeforeForwardAlpha);
            GL.Enable(3042, at >= CameraEvent.BeforeForwardAlpha);
            GL.BlendAlpha();
            GL.Enable(2884);
            cur = null;
            serial++;
        }
    }

    private static void Run(CommandBuffer b, Matrix4x4 vp, int w, int h, int fbo, int x, int y)
    {
        CommandBuffer.Ctx ctx = new CommandBuffer.Ctx
        {
            vp = vp,
            fbo = fbo,
            x = x,
            y = y,
            w = w,
            h = h,
            home = (fbo, x, y, w, h)
        };
        cur = null;
        foreach (Action<CommandBuffer.Ctx> item in b.todo)
        {
            try
            {
                item(ctx);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
        foreach (RenderTexture value in ctx.temps.Values)
        {
            RenderTexture.ReleaseTemporary(value);
        }
        cur = null;
    }

    internal static void Execute(CommandBuffer b)
    {
        if (GL.epoch != 0)
        {
            Flat(Matrix4x4.identity, default, () =>
            {
                Run(b, Matrix4x4.identity, RenderTexture.active?.width ?? Math.Max(1, screen.w), RenderTexture.active?.height ?? Math.Max(1, screen.h), RenderTexture.active?.Fbo() ?? screen.fbo, 0, 0);
            });
            GL.BindFbo(0);
        }
    }

    internal static void Do(CommandBuffer.Ctx c, Mesh mesh, int sub, Matrix4x4[] m, Material mat)
    {
        GL.BindFbo(c.fbo);
        GL.Viewport(c.x, c.y, c.w, c.h);
        GL.Enable(3089, on: false);
        bool flag = mat.surface >= SurfaceType.Transparent;
        GL.Enable(2929);
        GL.DepthFunc(515);
        GL.DepthMask(!flag);
        GL.Enable(3042, flag);
        serial++;
        cur = null;
        if (Choose(mat))
        {
            GL.Set(cur["uVP"], in c.vp);
            foreach (Matrix4x4 m2 in m)
            {
                One(mesh, sub, m2, mat);
            }
            cur = null;
            serial++;
        }
    }

    static bool sceneLast; static bool Filters(Camera c) { foreach (var p in c.gameObject.parts) if (p is MonoBehaviour { awake: true, enabled: true } b && ScriptInfo.Of(b.GetType()).methods.ContainsKey("OnRenderImage")) return true; return false; }
    private static void Filters(Camera c, int fbo, int x, int y, int w, int h)
    {
        List<MonoBehaviour> list = null;
        foreach (Component part in c.gameObject.parts)
        {
            if (part is MonoBehaviour { awake: not false, enabled: not false } monoBehaviour && ScriptInfo.Of(monoBehaviour.GetType()).methods.ContainsKey("OnRenderImage"))
            {
                (list ?? (list = new List<MonoBehaviour>())).Add(monoBehaviour);
            }
        }
        if (list == null)
        {
            return;
        }
        RenderTexture renderTexture = RenderTexture.GetTemporary(w, h);
        GL.BindFbo(renderTexture.Fbo(), 36009);
        GL.BindFbo(fbo, 36008);
        GL.Enable(3089, on: false);
        GL.BlitFrom(x, y, w, h);
        sceneOn = sceneLast;
        foreach (MonoBehaviour item in list)
        {
            RenderTexture temporary = RenderTexture.GetTemporary(w, h);
            RenderTexture active = RenderTexture.active;
            RenderTexture.active = temporary;
            try
            {
                ScriptInfo.Of(item.GetType()).methods["OnRenderImage"].Invoke(item, new object[2] { renderTexture, temporary });
            }
            catch (Exception ex)
            {
                Debug.LogException(ex.InnerException ?? ex, item);
            }
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(renderTexture);
            renderTexture = temporary;
        }
        sceneOn = false;
        Onto(renderTexture, fbo, x, y, w, h);
        RenderTexture.ReleaseTemporary(renderTexture);
    }

    private static void Tell(Camera c, string n)
    {
        Component[] array = c.gameObject.parts.ToArray();
        for (int i = 0; i < array.Length; i++)
        {
            if (array[i] is MonoBehaviour { awake: not false, enabled: not false } monoBehaviour)
            {
                Runtime.Send(monoBehaviour, n, null);
            }
        }
    }

    private static void Tri2(Vector2[] v, Vector2[] u, int[] t, in Matrix4x4 m, float[] k = null)
    {
        while (svn + v.Length > sv.Length)
        {
            Array.Resize(ref sv, sv.Length * 2);
        }
        while (sin + t.Length > si.Length)
        {
            Array.Resize(ref si, si.Length * 2);
        }
        int num = svn;
        for (int i = 0; i < v.Length; i++)
        {
            sv[svn++] = new SV
            {
                p = m.MultiplyPoint3x4(v[i]),
                u = ((u == null) ? default(Vector2) : u[i]),
                c = (uint)(Mathf.Clamp01((k == null) ? 1f : k[i]) * 255f + 0.5f) << 24
            };
        }
        foreach (int num2 in t)
        {
            si[sin++] = num + num2;
        }
    }

    private static void Lights2D(in View v, in Matrix4x4 vp, int w, int h)
    {
        lit2D = false;
        if (v.only != null || v.capture)
        {
            return;
        }
        bool flag = false;
        foreach (Light2D item in Light2D.all)
        {
            flag |= item.enabled && (v.mask & (1 << item.gameObject.layer)) != 0;
        }
        if (!flag || !items.Exists((Item i) => i.Flat))
        {
            return;
        }
        layerMap.Clear();
        List<ulong> list = new List<ulong>();
        int w2 = Math.Max(1, w / 2);
        int h2 = Math.Max(1, h / 2);
        List<Light2D> list2 = new List<Light2D>();
        foreach (Light2D item2 in Light2D.all)
        {
            if (item2.enabled && item2.intensity > 0f && (v.mask & (1 << item2.gameObject.layer)) != 0 && (item2.lightType == Light2D.LightType.Global || Inside(new Bounds(item2.transform.position, Vector3.one * (item2.Reach * 2f * Mathf.Max(MathF.Abs(item2.transform.lossyScale.x), MathF.Abs(item2.transform.lossyScale.y)))))))
            {
                list2.Add(item2);
            }
        }
        list2.Sort((Light2D a, Light2D b) => a.lightOrder.CompareTo(b.lightOrder));
        if (list2.Count > 64)
        {
            list2.RemoveRange(64, list2.Count - 64);
        }
        foreach (Item item3 in items)
        {
            if (!item3.Flat)
            {
                continue;
            }
            int layer = item3.Layer2;
            if (layerMap.ContainsKey(layer))
            {
                continue;
            }
            ulong num = 0uL;
            for (int num2 = 0; num2 < list2.Count; num2++)
            {
                int[] targetSortingLayers = list2[num2].targetSortingLayers;
                if (targetSortingLayers == null || targetSortingLayers.Length <= 0 || Array.IndexOf(targetSortingLayers, layer) >= 0)
                {
                    num |= (ulong)(1L << num2);
                }
            }
            int num3 = list.IndexOf(num);
            if (num3 < 0)
            {
                if (list.Count == 4)
                {
                    num3 = 3;
                }
                else
                {
                    num3 = list.Count;
                    list.Add(num);
                }
            }
            layerMap[layer] = num3;
        }
        int fmt = HdrFormat(1);
        for (int num4 = 0; num4 < list.Count; num4++)
        {
            Target target = Target.Get("light2d" + num4, w2, h2, fmt);
            GL.BindFbo(target.fbo);
            GL.Viewport(0, 0, w2, h2);
            GL.Enable(3089, on: false);
            GL.Enable(2929, on: false);
            GL.DepthMask(on: false);
            GL.Enable(2884, on: false);
            Color color = Color.black;
            for (int num5 = 0; num5 < list2.Count; num5++)
            {
                if (((list[num4] >> num5) & 1) != 0L && list2[num5].lightType == Light2D.LightType.Global)
                {
                    Color color2 = list2[num5].color.linear * list2[num5].intensity;
                    color = new Color(color.r + color2.r, color.g + color2.g, color.b + color2.b);
                }
            }
            Color c = color;
            c.a = 1f;
            GL.ClearSome(dep: false, col: true, c);
            for (int num6 = 0; num6 < list2.Count; num6++)
            {
                if (((list[num4] >> num6) & 1) != 0L && list2[num6].lightType != Light2D.LightType.Global)
                {
                    Lamp2(list2[num6], in vp, target, w2, h2, fmt);
                }
            }
            mapTex[num4] = target.tex;
        }
        lit2D = true;
        svn = (sin = 0);
    }

    private static void Lamp2(Light2D l, in Matrix4x4 vp, Target map, int w, int h, int fmt)
    {
        if (!lampP.Use())
        {
            return;
        }
        if (l.shadowsEnabled && l.shadowIntensity > 0f && ShadowCaster2D.all.Count > 0)
        {
            Target target = Target.Get("light2dOne", w, h, fmt, 1, z: true);
            GL.BindFbo(target.fbo);
            GL.Viewport(0, 0, w, h);
            GL.StencilMaskAll();
            GL.Clear(Color.clear);
            Shine(l, in vp, over: false, blend: false);
            Shade(l, in vp);
            GL.BindFbo(map.fbo);
            GL.Viewport(0, 0, w, h);
            if (copyP.Use())
            {
                GL.Enable(3042);
                if (l.overlapOperation == Light2D.OverlapOperation.AlphaBlend)
                {
                    GL.BlendPremul();
                }
                else
                {
                    GL.BlendOne();
                }
                GL.BindVao(emptyVao);
                GL.BindTexture(0, target.tex);
                GL.Set(copyP["uTex"], 0);
                GL.Set(copyP["uST"], new Vector4(1f, 1f, 0f));
                GL.Set(copyP["uEnc"], 0);
                GL.DrawArrays(4, 0, 3);
                GL.BindVao(0);
            }
        }
        else
        {
            GL.Enable(3042);
            Shine(l, in vp, l.overlapOperation == Light2D.OverlapOperation.AlphaBlend, blend: true);
        }
    }

    private static void Shine(Light2D l, in Matrix4x4 vp, bool over, bool blend, float k = 1f)
    {
        if (!lampP.Use())
        {
            return;
        }
        if (blend)
        {
            if (over)
            {
                GL.BlendPremul();
            }
            else
            {
                GL.BlendOne();
            }
        }
        else
        {
            GL.Enable(3042, on: false);
        }
        GL.Set(lampP["uVP"], in vp);
        Color linear = l.color.linear;
        GL.Set(lampP["uC"], new Vector4(linear.r, linear.g, linear.b, l.falloffIntensity));
        GL.Set(lampP["uP"], new Vector4(l.pointLightInnerRadius, l.pointLightOuterRadius, 0f, l.intensity * k));
        GL.Set(lampP["uQ"], new Vector4(l.pointLightInnerAngle, l.pointLightOuterAngle, 1f));
        GL.Set(lampP["uTex"], 0);
        svn = (sin = 0);
        Matrix4x4 m = l.transform.localToWorldMatrix;
        Texture2D tex = null;
        switch (l.lightType)
        {
        case Light2D.LightType.Point:
        {
            float pointLightOuterRadius = l.pointLightOuterRadius;
            Vector2[] array3 = new Vector2[4]
            {
                new Vector2(0f - pointLightOuterRadius, 0f - pointLightOuterRadius),
                new Vector2(pointLightOuterRadius, 0f - pointLightOuterRadius),
                new Vector2(pointLightOuterRadius, pointLightOuterRadius),
                new Vector2(0f - pointLightOuterRadius, pointLightOuterRadius)
            };
            Tri2(array3, array3, new int[6] { 0, 1, 2, 0, 2, 3 }, in m);
            GL.Set(lampP["uKind"], 0);
            break;
        }
        case Light2D.LightType.Sprite:
        {
            Sprite lightCookieSprite = l.lightCookieSprite;
            if ((object)lightCookieSprite == null || lightCookieSprite == null)
            {
                return;
            }
            tex = lightCookieSprite.texture;
            Tri2(lightCookieSprite.vertices, lightCookieSprite.uv, ((IEnumerable<ushort>)lightCookieSprite.triangles).Select((Func<ushort, int>)((ushort result) => result)).ToArray(), in m);
            GL.Set(lampP["uKind"], 2);
            break;
        }
        default:
        {
            Vector2[] p = l.Outline;
            if (p.Length < 3)
            {
                return;
            }
            if (Polygon.Area(p) < 0f)
            {
                Array.Reverse(p = (Vector2[])p.Clone());
            }
            Tri2(p, null, Polygon.Triangulate(p), in m);
            float f = l.shapeLightFalloffSize;
            if (f > 0f)
            {
                int n = p.Length;
                Vector2 N(int i) { var d = p[(i + 1) % n] - p[(i % n + n) % n]; return new Vector2(d.y, -d.x).normalized * f; }
                for (int i = 0; i < n; i++)
                {
                    Vector2 vector = p[i];
                    Vector2 vector2 = p[(i + 1) % n];
                    Vector2 vector3 = N(i);
                    Tri2(new Vector2[4]
                    {
                        vector,
                        vector2,
                        vector2 + vector3,
                        vector + vector3
                    }, null, new int[6] { 0, 1, 2, 0, 2, 3 }, in m, new float[4] { 1f, 1f, 0f, 0f });
                    Vector2 a = N((i + n - 1) % n);
                    if (a.x * vector3.y - a.y * vector3.x > 0f)
                    {
                        Vector2[] array = new Vector2[7];
                        float[] array2 = new float[7];
                        array[0] = vector;
                        array2[0] = 1f;
                        for (int j = 0; j <= 5; j++)
                        {
                            array[j + 1] = vector + Vector2.Lerp(a, vector3, (float)j / 5f).normalized * f;
                        }
                        Tri2(array, null, Enumerable.Range(1, 5).SelectMany((int num) => new int[3]
                        {
                            0,
                            num,
                            num + 1
                        }).ToArray(), in m, array2);
                    }
                }
            }
            GL.Set(lampP["uKind"], 1);
            break;
        }
        }
        FlushSprites(tex);
    }

    private static void Shade(Light2D l, in Matrix4x4 vp)
    {
        svn = (sin = 0);
        Vector2 vector = l.transform.position;
        float num = l.Reach * 2f * Mathf.Max(1f, MathF.Abs(l.transform.lossyScale.x)) + 1f;
        foreach (ShadowCaster2D item in ShadowCaster2D.all)
        {
            if (!item.enabled || !item.castsShadows)
            {
                continue;
            }
            Matrix4x4 localToWorldMatrix = item.transform.localToWorldMatrix;
            float z = l.transform.position.z;
            foreach (Vector2[] item2 in item.Outlines())
            {
                int num2 = item2.Length;
                if (num2 < 3)
                {
                    continue;
                }
                Vector2[] array = new Vector2[num2];
                float num3 = float.MaxValue;
                for (int i = 0; i < num2; i++)
                {
                    Vector3 vector2 = localToWorldMatrix.MultiplyPoint3x4(item2[i]);
                    array[i] = new Vector2(vector2.x, vector2.y);
                    num3 = Mathf.Min(num3, (array[i] - vector).magnitude);
                }
                if (num3 > num)
                {
                    continue;
                }
                if (Polygon.Area(array) < 0f)
                {
                    Array.Reverse(array);
                }
                Matrix4x4 m = Matrix4x4.Translate(new Vector3(0f, 0f, z));
                if (Polygon.Contains(array, vector) && !item.selfShadows)
                {
                    continue;
                }
                for (int j = 0; j < num2; j++)
                {
                    Vector2 vector3 = array[j];
                    Vector2 vector4 = array[(j + 1) % num2];
                    Vector2 vector5 = vector4 - vector3;
                    if (Vector2.Dot(new Vector2(vector5.y, 0f - vector5.x), vector3 - vector) > 0f != item.selfShadows)
                    {
                        Tri2(new Vector2[4]
                        {
                            vector3,
                            vector4,
                            vector4 + (vector4 - vector).normalized * num * 4f,
                            vector3 + (vector3 - vector).normalized * num * 4f
                        }, null, new int[6] { 0, 1, 2, 0, 2, 3 }, in m);
                    }
                }
                if (item.selfShadows)
                {
                    Tri2(array, null, Polygon.Triangulate(array), in m);
                }
            }
        }
        if (sin != 0)
        {
            GL.Set(lampP["uKind"], 3);
            GL.Set(lampP["uC"], new Vector4(0f, 0f, 0f, l.shadowIntensity));
            GL.Enable(3042);
            GL.BlendDim();
            GL.Enable(2960);
            GL.StencilFunc(514, 0, 255u);
            GL.StencilOp(7682);
            FlushSprites(null);
            GL.Enable(2960, on: false);
        }
    }

    private static void Volumes2D(in View v, in Matrix4x4 vp)
    {
        if (!lit2D)
        {
            return;
        }
        foreach (Light2D item in Light2D.all)
        {
            if (item.enabled && item.volumetricEnabled && item.volumeIntensity > 0f && item.lightType != Light2D.LightType.Global && (v.mask & (1 << item.gameObject.layer)) != 0)
            {
                GL.Enable(3042);
                GL.Enable(2884, on: false);
                GL.Enable(2929, on: false);
                Shine(item, in vp, over: false, blend: true, item.volumeIntensity);
                GL.Enable(2929);
                GL.Enable(2884);
                cur = null;
            }
        }
        GL.BlendAlpha();
    }

    internal static void Before(Camera c)
    {
        Camera.current = c;
        Camera.onPreCull?.Invoke(c);
        Tell(c, "OnPreCull");
        Camera.onPreRender?.Invoke(c);
        Tell(c, "OnPreRender");
        c.Moved();
        RenderPipelineManager.Camera_(c, false);
    }

    internal static void After(Camera c)
    {
        Tell(c, "OnPostRender");
        Camera.onPostRender?.Invoke(c);
        RenderPipelineManager.Camera_(c, true);
        Camera.current = null;
    }

    public static void Render(in View v, SceneRender rs, int fbo, int x, int y, int w, int h, Action overlay = null, bool editorGrid = false)
    {
        Profiler.Begin("Drawing");
        try
        {
            Draw_(in v, rs, fbo, x, y, w, h, overlay, editorGrid);
            if (!v.capture && v.only == null) Boards();
        }
        finally
        {
            Profiler.End();
        }
    }

    private static void Draw_(in View v, SceneRender rs, int fbo, int x, int y, int w, int h, Action overlay, bool editorGrid)
    {
        eyeNow = v.eye;
        Prepare();
        ShadowTexture();
        if (!v.capture && v.only == null)
        {
            Capture(rs);
        }
        Matrix4x4 vp = v.proj * v.view;
        items.Clear();
        casters.Clear();
        Warm(in v); boneData.Clear(); boneSets.Clear();
        Frustum((v.cam?.ownCull).GetValueOrDefault(vp));
        Baked();
        if (!v.capture && v.only == null && VisualEffect.effects.Count > 0)
        {
            VisualEffect.StepAll(tick);
        }
        else if (!v.capture && v.only != null) foreach (Renderer o in v.only) if (o is VisualEffect { destroyed: false } e) e.Watch(tick);
        if (v.only == null)
        {
            foreach (LODGroup item in LODGroup.all)
            {
                if (item.enabled)
                {
                    item.Choose(in v);
                }
            }
        }
        foreach (Renderer item2 in v.only ?? Renderer.all)
        {
            if (item2.destroyed || !item2.enabled || item2.tooFar || item2.forceRenderingOff || (v.only != null && !v.even && !Shown(item2.gameObject)) || (v.mask & (1 << item2.gameObject.layer)) == 0 || item2.gameObject.editorHidden)
            {
                continue;
            }
            if (item2 is VisualEffect { visualEffectAsset: not null }) continue;
            if (item2 is VisualEffect { bounds: var b } visualEffect)
            {
                if (visualEffect.isVisible = v.only == null && !v.capture && Inside(in b))
                {
                    items.Add(new Item
                    {
                        fx = visualEffect,
                        mat = SpriteMat,
                        mesh = Mesh.Builtin(PrimitiveType.Quad),
                        b = b,
                        bone = -1,
                        dist = Depth(in v, visualEffect.transform.position),
                        key = SortKey(visualEffect.sortingLayerID, visualEffect.sortingOrder)
                    });
                }
                continue;
            }
            if (item2 is FlowRenderer flowRenderer)
            {
                if (!flowRenderer.Any)
                {
                    flowRenderer.isVisible = false;
                    continue;
                }
                Bounds b2 = flowRenderer.bounds;
                flowRenderer.asked = Time.frameCount;
                if ((flowRenderer.isVisible = Inside(in b2)) | warming)
                {
                    flowRenderer.drawnAt = Time.frameCount;
                    for (int i = 0; i < flowRenderer.Parts; i++)
                    {
                        Item it = new Item
                        {
                            flow = flowRenderer,
                            sub = i,
                            mesh = Mesh.Builtin(PrimitiveType.Quad),
                            mat = flowRenderer.PartMaterial(i),
                            m = Matrix4x4.identity,
                            b = b2,
                            dist = Depth(in v, flowRenderer.transform.position) + flowRenderer.Fudge,
                            receive = flowRenderer.receiveShadows,
                            bone = -1,
                            key = SortKey(flowRenderer.sortingLayerID, flowRenderer.sortingOrder)
                        };
                        Group(ref it, item2, in v);
                        items.Add(it);
                    }
                }
                continue;
            }
            if (item2 is TilemapRenderer { bounds: var b3 } tilemapRenderer)
            {
                Tilemap component = tilemapRenderer.GetComponent<Tilemap>();
                if (tilemapRenderer.isVisible = (object)component != null && component.enabled && Inside(in b3))
                {
                    Item it2 = new Item
                    {
                        tiles = tilemapRenderer,
                        mat = tilemapRenderer.Dressed(0, (tilemapRenderer.sharedMaterial == null) ? SpriteMat : tilemapRenderer.sharedMaterial),
                        m = tilemapRenderer.transform.localToWorldMatrix,
                        b = b3,
                        dist = Depth(in v, tilemapRenderer.transform.position),
                        key = SortKey(tilemapRenderer.sortingLayerID, tilemapRenderer.sortingOrder)
                    };
                    Group(ref it2, item2, in v);
                    items.Add(it2);
                }
                continue;
            }
            if (item2 is SpriteShapeRenderer spriteShapeRenderer)
            {
                if ((object)spriteShapeRenderer.Of != null)
                {
                    Bounds b4 = spriteShapeRenderer.bounds;
                    if (spriteShapeRenderer.isVisible = Inside(in b4))
                    {
                        Item it3 = new Item
                        {
                            shape = spriteShapeRenderer,
                            mat = spriteShapeRenderer.Dressed(0, (spriteShapeRenderer.sharedMaterial == null) ? SpriteMat : spriteShapeRenderer.sharedMaterial),
                            m = spriteShapeRenderer.transform.localToWorldMatrix,
                            b = b4,
                            dist = Depth(in v, spriteShapeRenderer.transform.position),
                            key = SortKey(spriteShapeRenderer.sortingLayerID, spriteShapeRenderer.sortingOrder)
                        };
                        Group(ref it3, item2, in v);
                        items.Add(it3);
                    }
                }
                continue;
            }
            if (item2 is SpriteRenderer spriteRenderer)
            {
                if (!(spriteRenderer.sprite == null) && !(spriteRenderer.sprite.texture == null))
                {
                    Bounds b5 = spriteRenderer.bounds;
                    if (spriteRenderer.isVisible = Inside(in b5))
                    {
                        Item it4 = new Item
                        {
                            sprite = spriteRenderer,
                            mat = spriteRenderer.Dressed(0, (spriteRenderer.sharedMaterial == null) ? SpriteMat : spriteRenderer.sharedMaterial),
                            m = spriteRenderer.transform.localToWorldMatrix,
                            b = b5,
                            dist = Depth(in v, (spriteRenderer.spriteSortPoint == SpriteSortPoint.Pivot) ? spriteRenderer.transform.position : b5.center),
                            key = SortKey(spriteRenderer.sortingLayerID, spriteRenderer.sortingOrder)
                        };
                        Group(ref it4, item2, in v);
                        items.Add(it4);
                    }
                }
                continue;
            }
            Mesh mesh = item2.over ?? item2.DrawMesh;
            if (mesh == null || mesh.vertexCount == 0)
            {
                continue;
            }
            Matrix4x4 m = item2.transform.localToWorldMatrix;
            int num = -1;
            Bounds b6;
            if (v.still_ && !item2.gameObject.isStatic) continue;
            if ((object)item2.over == null && item2 is SkinnedMeshRenderer { BoneCount: >0 } skinnedMeshRenderer)
            {
                b6 = skinnedMeshRenderer.bounds;
                num = Skeleton(skinnedMeshRenderer);
            }
            else
            {
                b6 = (item2.box ?? mesh.bounds).Transformed(in m);
            }
            if ((object)v.cam != null && v.cam.Beyond(item2.gameObject.layer, in b6))
            {
                item2.isVisible = false;
                continue;
            }
            bool flag6 = (item2.isVisible = Inside(in b6)) | warming;
            int num2 = ((num < 0 && m.determinant < 0f) ? 1 : 0);
            float dist = Depth(in v, b6.center);
            var (probe, probe2, pw) = ((v.capture && !bouncing) || !flag6 || ReflectionProbe.all.Count == 0 || item2.reflectionProbeUsage == ReflectionProbeUsage.Off) ? default : ProbeFor(((object)item2.probeAnchor == null) ? b6 : new Bounds(item2.Anchor(b6.center), Vector3.zero), item2.reflectionProbeUsage);
            Texture texture = null;
            int lx = 0;
            int ly = 0;
            Vector4[] sh = null;
            LightingData lightingData = null;
            if (baked && v.only == null)
            {
                LightingData lightingData2 = item2.gameObject.owner?.render.lightingData;
                if ((object)lightingData2 != null && lightingData2 != null)
                {
                    lightingData = lightingData2;
                    if (num < 0 && item2.gameObject.isStatic)
                    {
                        if (item2.litOf != bakeSerial)
                        {
                            item2.litOf = bakeSerial;
                            item2.lit = lightingData.Find(item2);
                        }
                        LightingData.Entry entry = item2.lit;
                        if (entry != null && !entry.land && entry.map < lightingData.maps.Count)
                        {
                            Mesh mesh2 = lightingData.layouts[entry.layout].Apply(mesh);
                            if ((object)mesh2 != null)
                            {
                                mesh = mesh2;
                                texture = lightingData.maps[entry.map];
                                lx = entry.x;
                                ly = entry.y;
                            }
                        }
                    }
                    if (((texture == null) & flag6) && lightingData.points.Length != 0)
                    {
                        if (item2.sh == null || item2.litBy != lightingData || (item2.shAt - b6.center).sqrMagnitude > 1E-06f)
                        {
                            item2.sh = lightingData.At(b6.center);
                            item2.shAt = b6.center;
                            item2.litBy = lightingData;
                        }
                        sh = item2.sh;
                    }
                }
            }
            if (mesh.lods.Length != 0 && texture == null && (object)item2.over == null)
            {
                mesh = mesh.Lod(v.ortho ? (b6.size.magnitude * v.proj.m11 * 0.5f) : (b6.size.magnitude * v.proj.m11 * 0.5f / Mathf.Max(0.01f, (b6.center - v.eye).magnitude)));
            }
            for (int j = 0; j < mesh.subMeshCount; j++)
            {
                Material material = item2.MaterialAt(j, out float tint);
                Item it5 = new Item
                {
                    owner = item2.gameObject.isStatic,
                    layer = item2.gameObject.layer + 1,
                    rl = item2.renderingLayerMask,
                    lm = texture,
                    lx = lx,
                    ly = ly,
                    ls = (lightingData?.size ?? 0),
                    sh = sh,
                    mesh = mesh,
                    sub = j,
                    mat = material,
                    m = m,
                    b = b6,
                    dist = dist,
                    receive = item2.receiveShadows,
                    flip = (v.capture ? (1 - num2) : num2),
                    bone = num,
                    probe = probe,
                    probe2 = probe2,
                    pw = pw,
                    fade = item2.fade,
                    tint = tint,
                    key = SortKey(item2.sortingLayerID, item2.sortingOrder)
                };
                Group(ref it5, item2, in v);
                if (flag6 && item2.shadowCastingMode != ShadowCastingMode.ShadowsOnly)
                {
                    items.Add(it5);
                }
                if (item2.shadowCastingMode != ShadowCastingMode.Off && material.surface <= SurfaceType.Cutout)
                {
                    casters.Add(it5);
                }
            }
        }
        if (v.only == null && (object)v.cam != null)
        {
            foreach (VideoPlayer item3 in VideoPlayer.all)
            {
                if (item3.isActiveAndEnabled && item3.Sheet(in v, out var at, out var mat, out var near))
                {
                    items.Add(new Item
                    {
                        mesh = Mesh.Builtin(PrimitiveType.Quad),
                        mat = mat,
                        m = at,
                        b = new Bounds(at.MultiplyPoint3x4(default), Vector3.one),
                        dist = (near ? 0f : 1E+12f),
                        bone = -1,
                        key = (near ? long.MaxValue : 0)
                    });
                }
            }
        }
        if (v.only == null && !v.capture)
        {
            foreach (Canvas item4 in Canvas.all)
            {
                if (item4.isRootCanvas && (v.mask & (1 << item4.gameObject.layer)) != 0 && ((object)v.cam == null || (!item4.Overlay && (item4.renderMode == RenderMode.WorldSpace || item4.worldCamera == v.cam))) && Inside(in item4.area))
                {
                    items.Add(new Item
                    {
                        canvas = item4,
                        mat = SpriteMat,
                        m = item4.transform.localToWorldMatrix,
                        b = item4.area,
                        dist = Depth(in v, item4.transform.position),
                        key = SortKey(item4.sortingLayerID, item4.sortingOrder)
                    });
                }
            }
        }
        if (v.only == null)
        {
            foreach (Terrain item5 in Terrain.all)
            {
                if ((v.mask & (1 << item5.gameObject.layer)) != 0 && !item5.gameObject.editorHidden)
                {
                    Collect(item5, in v);
                }
            }
        }
        Shots(in v);
        Camera cam = v.cam;
        if ((object)cam != null && cam.Replaces)
        {
            Span<Item> span = CollectionsMarshal.AsSpan(items);
            for (int k = 0; k < span.Length; k++)
            {
                if (!span[k].Flat && (object)span[k].canvas == null && (object)span[k].flow == null && (object)span[k].fx == null)
                {
                    span[k].mat = cam.Instead(span[k].mat);
                }
            }
        }
        Decals(in v);
        if (boneData.Count > 0)
        {
            Bones();
        }
        Camera cam2;
        if (!v.capture && v.only == null)
        {
            cam2 = v.cam;
            if ((object)cam2 != null && cam2.useOcclusionCulling && items.Count > 12)
            {
                Occlude(in v, in vp);
            }
        }
        Light light = null;
        if (v.only != null)
        {
            light = Studio(v.lightFrom);
        }
        else
        {
            foreach (Light item6 in Light.all)
            {
                if (item6.type == LightType.Directional && item6.Live && ((object)light == null || (object)item6 == RenderSettings.own || (item6.intensity > light.intensity && (object)light != RenderSettings.own)))
                {
                    light = item6;
                }
            }
        }
        Profiler.Begin("Shadows"); GpuClock.Mark("Shadows");
        cascades = 0;
        if ((object)light != null && light.shadows != LightShadows.None && QualitySettings.shadows != ShadowQuality.Disable && casters.Count > 0)
        {
            Shadows(light, in v, in vp);
        }
        Pick(in v);
        if (v.only == null)
        {
            LocalShadows();
        }
        Profiler.End();
        LightTable();
        LightSets(light);
        Cookies((v.only != null) ? null : light);
        VolumeProfile volumeProfile = ((v.capture || v.noPost || now is { effects: false } || v.only != null || v.clear > CameraClearFlags.SolidColor) ? null : Volume.At(v.eye, v.mask));
        if (volumeProfile != null && !volumeProfile.components.Any((VolumeComponent c) => c.active))
        {
            volumeProfile = null;
        }
        bool flag8 = (!v.capture && items.Exists((Item item) =>
        {
            if ((object)item.canvas == null && !item.Flat)
            {
                Shader customShader = item.mat.customShader;
                if ((object)customShader != null && customShader != null && (customShader.lab != null || customShader.Program() != null) && customShader.needsScene)
                {
                    return true;
                }
            }
            return (object)item.decal != null;
        })) || Flares(in v) || v.cam is { } dc && (dc.depthTextureMode != 0 || dc.gameObject != null && Filters(dc)) && !v.capture;
        ScreenSpaceReflection screenSpaceReflection = volumeProfile?.screenSpaceReflection;
        ssr = screenSpaceReflection != null && screenSpaceReflection.active && screenSpaceReflection.intensity > 0f && GL.HalfTargets;
        cam2 = v.cam;
        bool flag9 = (object)cam2 != null && cam2.antialiasing == AntialiasingMode.TAA && v.frame != 0;
        if (!v.capture && v.only == null) Rendering.Universal.FeatureRunner.Begin(in v, v.cam ?? (Runtime.isPlaying ? null : sceneEye), (object)v.cam == null, w, h, true, 1); else if (!Rendering.Universal.FeatureRunner.busy) Rendering.Universal.FeatureRunner.Any = false;
        bool own = Rendering.Universal.FeatureRunner.Any;
        flag8 |= own && Rendering.Universal.FeatureRunner.Depth;
        bool flag10 = (volumeProfile != null || v.smooth) | flag8 | flag9 | own;
        lastEffects = flag10; Now = (fbo, x, y, w, h, flag10 && HdrFormat(1) == GL.RGBA16F);
        sceneOn = sceneLast = false;
        int num3 = fbo;
        int num4 = x;
        int num5 = y;
        Target target = null;
        if (flag10)
        {
            if ((object)volumeProfile == null)
            {
                volumeProfile = plain;
            }
            cam2 = v.cam;
            int num6 = (((object)cam2 != null && !cam2.allowMSAA) ? 1 : Math.Min(QualitySettings.antiAliasing, GL.maxSamples));
            bool deep = editorGrid || overlay != null || Debug.lines.Count > 0 || Gizmos.lines.Count > 0 || Gizmos.sheets.Count > 0 || Gizmos.solids.Count > 0 || flag9 || volumeProfile.ambientOcclusion.active || volumeProfile.depthOfField.active || volumeProfile.motionBlur.active; target = Target.Get("scene", w, h, own ? HdrFormat(num6) : SceneFormat(num6), Math.Max(1, num6), z: true, inside: !deep && !flag8 && !ssr && !own);
            num3 = target.fbo;
            num4 = (num5 = 0);
        }
        exposure = ((flag10 || v.capture) ? (-1f) : rs.exposure);
        Lights2D(in v, in vp, w, h);
        GpuClock.Mark("Scene"); mapAt = new Vector4(1f / (float)w, 1f / (float)h, num4, num5);
        GL.BindFbo(num3);
        GL.Viewport(num4, num5, w, h);
        GL.Enable(3089);
        GL.Scissor(num4, num5, w, h);
        GL.Enable(2929);
        GL.DepthFunc(515);
        GL.DepthMask(on: true);
        GL.Enable(3042, on: false);
        GL.Enable(2884);
        GL.CullFace(1028);
        if (v.clear != CameraClearFlags.Nothing)
        {
            GL.Clear(flag10 ? v.back.linear : v.back, v.clear != CameraClearFlags.Depth);
        }
        Arrange(items, inOrder ??= (x, y) => InOrder(in lying[x], in lying[y]));
        int num7 = items.FindIndex((Item item) => item.Late);
        if (num7 < 0)
        {
            num7 = items.Count;
        }
        Vector4 vector = (((object)light == null) ? Vector4.zero : ((Vector4)(-light.transform.forward)));
        vector.w = (((object)light != null) ? 1 : 0);
        Color color = (((object)light == null) ? Color.black : (light.Shine * light.intensity));
        serial++;
        View bv = v;
        Vector4 bs = vector;
        Color bc = color;
        Light bsun = light;
        begin = (ShaderProgram p) =>
        {
            View view2 = bv;
            Vector4 v2 = bs;
            Color v3 = bc;
            Light light2 = bsun;
            cur = p;
            Env(p, rs);
            GL.Set(p["uTime"], Clock());
            labView = view2; labSize = new(w, h); GL.Set(p["uShow"], view2.show);
            if (view2.noFog)
            {
                GL.Set(p["uFog"], default(Vector4));
            }
            GL.Set(p["uVP"], in vp);
            GL.Set(p["uEye"], view2.eye);
            GL.Set(p["uFwd"], view2.forward);
            GL.Set(p["uSunDir"], v2);
            GL.Set(p["uSunCol"], v3);
            GL.Set(p["uSInfo"], new Vector4(cascades, 1f / (float)Math.Max(1, shadowSize), light2?.shadowStrength ?? 0f, ((object)light2 != null && light2.shadows == LightShadows.Soft && QualitySettings.shadows == ShadowQuality.All) ? 1 : 0));
            GL.Set(p["uSplit"], split);
            GL.Set(p["uSM"], sm);
            GL.Set(p["uSRect"], srect);
            GL.Set(p["uTex"], 0);
            GL.Set(p["uNorm"], 1);
            GL.Set(p["uOcc"], 2);
            GL.Set(p["uEmitTex"], 3);
            GL.Set(p["uMask"], 6);
            CookieUniforms(p);
            GL.Set(p["uShadow"], 4);
            GL.Set(p["uBones"], 5);
            GL.BindTexture(5, BoneTex());
            GL.BindTexture(4, ShadowTexture());
            LightUniforms();
            probeOn = null;
            giOn = noProbe;
            GL.Set(p["uLm"], 15);
            SkyMaps(rs);
            if (view2.only != null)
            {
                GL.Set(p["uLightCount"], 0);
            }
        };
        cur = null; keyGave = null; 
        EnvNow(rs); answers = v.show == 0 && cookies == 0 && !onlyWhole; sunOn = light is not null; sunSoft = light is { shadows: LightShadows.Soft } && QualitySettings.shadows == ShadowQuality.All; fogOn = rs.fog && !v.noFog; ownAmbient = rs.ambientMode != AmbientMode.Skybox; lampShadows = false; for (int li = 0; li < chosen.Count; li++) lampShadows |= lsh[li].x >= 0;
        maskDrawn = false;
        View view = v;
        Buffers(in v, CameraEvent.BeforeForwardOpaque, num3, num4, num5, w, h);
        Profiler.Begin("Solid things");
        if (v.show != 5)
        {
            Pass(0, num7);
        }
        Profiler.End();
        Buffers(in v, CameraEvent.AfterForwardOpaque, num3, num4, num5, w, h);
        Buffers(in v, CameraEvent.BeforeSkybox, num3, num4, num5, w, h);
        if (v.clear == CameraClearFlags.Skybox)
        {
            DrawSky(v.cam?.GetComponent<Skybox>()?.Over(rs) ?? rs, in vp, in v, vector, color);
            serial++;
        }
        Buffers(in v, CameraEvent.AfterSkybox, num3, num4, num5, w, h);
        if (ssr)
        {
            ssr = false;
            Target target2 = Target.Get("grab", w, h, target.fmt);
            Target target3 = Target.Get("grabDepth", w, h, 33190, 1, z: false, linear: false, depthTex: true);
            GL.Enable(3089, on: false);
            GL.BindFbo(target.fbo, 36008);
            GL.BindFbo(target2.fbo, 36009);
            GL.Blit(w, h);
            GL.BindFbo(target3.fbo, 36009);
            GL.BlitDepth(w, h);
            GL.BindFbo(target.fbo);
            GL.Viewport(0, 0, w, h);
            PostProcess.Mirror(screenSpaceReflection, target2.tex, target3.tex, in v, w, h);
            GL.Enable(3089);
            GL.Scissor(0, 0, w, h);
            cur = null;
            serial++;
        }
        if (flag8)
        {
            Target target4 = Target.Get("grab", w, h, target.fmt);
            Target target5 = Target.Get("grabDepth", w, h, 33190, 1, z: false, linear: false, depthTex: true);
            GL.Enable(3089, on: false);
            GL.BindFbo(target.fbo, 36008);
            GL.BindFbo(target4.fbo, 36009);
            GL.Blit(w, h);
            GL.BindFbo(target5.fbo, 36009);
            GL.BlitDepth(w, h);
            GL.BindFbo(target.fbo);
            GL.Viewport(0, 0, w, h);
            GL.Enable(3089);
            GL.Scissor(0, 0, w, h);
            sceneOn = true;
            sceneC = target4.tex;
            sceneZ = target5.tex;
        }
        sceneV = new Vector4(w, h, 1f / (float)w, 1f / (float)h);
        sceneR = new Vector4(v.near, v.far, 0f, v.ortho ? 1 : 0);
        GL.Enable(3042);
        GL.DepthMask(on: false);
        Buffers(in v, CameraEvent.BeforeForwardAlpha, num3, num4, num5, w, h);
        Profiler.Begin("See-through things");
        if (v.show != 5)
        {
            Pass(num7, items.Count);
        }
        Volumes2D(in v, in vp);
        Profiler.End();
        Buffers(in v, CameraEvent.AfterForwardAlpha, num3, num4, num5, w, h);
        Buffers(in v, CameraEvent.BeforeImageEffects, num3, num4, num5, w, h);
        if (flag8 && Flares(in v))
        {
            DrawFlares(in v, in vp, w, h);
        }
        sceneLast = sceneOn; sceneOn &= own;
        GL.BlendAlpha();
        if (flag10)
        {
            bool flag11 = editorGrid || overlay != null || Debug.lines.Count > 0 || Gizmos.lines.Count > 0 || Gizmos.sheets.Count > 0 || Gizmos.solids.Count > 0;
            bool num8 = (flag11 | flag9) || volumeProfile.ambientOcclusion.active || volumeProfile.depthOfField.active || volumeProfile.motionBlur.active;
            GL.Enable(3089, on: false);
            Target target6 = target.inside || target.samples <= 1 ? target : Target.Get("flat", w, h, target.fmt);
            Target target7 = (num8 ? Target.Get("depth", w, h, 33190, 1, z: false, linear: false, depthTex: true) : null);
            GL.BindFbo(target.fbo, 36008);
            if (target6 != target) { GL.BindFbo(target6.fbo, 36009); GL.Blit(w, h); }
            if (target7 != null)
            {
                GL.BindFbo(target7.fbo, 36009);
                GL.BlitDepth(w, h);
            }
            if (v.clear is (CameraClearFlags.Skybox or CameraClearFlags.SolidColor) && target.samples > 1) { GL.BindFbo(target.fbo); GL.Done(!target.inside); }
            // the finished picture covers all of it, so what stands there need not be read back into the chip first
            if (screen.fbo == fbo && x == 0 && y == 0 && w == screen.w && h == screen.h && v.clear is (CameraClearFlags.Skybox or CameraClearFlags.SolidColor)) { GL.BindFbo(fbo); GL.Done(true); }
            Profiler.Begin("Effects"); GpuClock.Mark("Effects");
            PostProcess.Run(volumeProfile, target6, target7, v.cam, in v, rs.exposure, fbo, x, y, w, h, flag11, v.smooth);
            Profiler.End();
            GL.BindFbo(fbo);
            GL.Viewport(x, y, w, h);
            GL.Enable(3089);
            GL.Scissor(x, y, w, h);
            GL.Enable(2929);
            GL.DepthFunc(515);
            GL.Enable(3042);
            GL.DepthMask(on: false);
            GL.BlendAlpha();
        }
        Buffers(in v, CameraEvent.AfterImageEffects, fbo, x, y, w, h);
        Buffers(in v, CameraEvent.AfterEverything, fbo, x, y, w, h);
        sceneOn = false;
        if (v.show >= 4)
        {
            Wires(in vp);
        }
        if (editorGrid)
        {
            Grid(in v, in vp);
        }
        overlay?.Invoke();
        DebugLines(in vp);
        Overlays(in vp);
        GL.DepthMask(on: true);
        GL.Enable(3042, on: false);
        GL.Enable(3089, on: false);
        GL.Enable(2884, on: false);
        GL.Enable(2929, on: false);
        GL.BindVao(0);
        GL.Use(0);
        GL.BindTexture(0, 0);
        void Pass(int a, int num10)
        {
            cur = null;
            int store = Places(a, num10, in view);
            int num9 = a;
            while (num9 < num10)
            {
                ref readonly Item it6 = ref It(num9);
                if ((object)it6.canvas != null)
                {
                    it6.canvas.Draw(in vp, (exposure < 0f) ? (-1f / Mathf.Max(rs.exposure, 0.001f)) : 1f, depth: true);
                    cur = null;
                    num9++;
                }
                else if ((object)it6.decal != null)
                {
                    DrawDecal(in it6, in view, in vp);
                    cur = null;
                    num9++;
                }
                else if ((object)it6.fx != null)
                {
                    it6.fx.Draw(in vp, in view, exposure);
                    cur = null;
                    num9++;
                }
                else if ((object)it6.flow != null)
                {
                    DrawFlow(in it6, in view, in vp, rs);
                    cur = null;
                    num9++;
                }
                else if (it6.Flat)
                {
                    num9 = SpriteRun(num9, num10, in vp, in view, rs);
                    cur = null;
                }
                else
                {
                    var (l, first, count) = runs[num9 - a];
                    if (count == 0) { num9 = l; continue; } if (it6.mat.customShader is { lab: not null } ls && ls != null && DrawLab(in it6, ls, Part(first, count), it6.Late)) { } else if (Choose(it6.mat, in it6, true) && it6.mesh.Bind())
                    {
                        Setup(in it6);
                        GL.Set(cur["uBone"], it6.bone >= 0 && Alike(it6.mat) ? 1 << 20 : it6.bone);
                        GL.BindBuffer(GL.ARRAY, store); Stand(first);
                        it6.mesh.Draw(it6.sub, count);
                        stats.batches++;
                        stats.instances += count;
                        stats.triangles += it6.mesh.TriangleCount(it6.sub) * count;
                    }
                    num9 = l;
                }
            }
        }
    }

    static List<Matrix4x4> Part(int first, int count) { batch.Clear(); batch.AddRange(CollectionsMarshal.AsSpan(stands).Slice(first, count)); return batch; }
    static bool Solid(in Item i) => i.crowd is null && !i.Flat && i.canvas is null && i.flow is null && i.decal is null && i.fx is null;
    /// Finds what can be drawn together between two places of the list, and gives the chip where all of it stands.
    static int Places(int a, int b, in View view)
    {
        Room(b - a); var all = CollectionsMarshal.AsSpan(items); bool framed = false;
        for (int i = a; i < b;)
        {
            ref var it = ref all[i]; int first = stands.Count, l = i + 1;
            if (it.crowd is { } cw) { if (!framed) { framed = true; Frustum((view.cam?.ownCull).GetValueOrDefault(view.proj * view.view)); } var one = it.mesh.bounds; batch.Clear(); cw.Seen(in one, fr, batch, true); stands.AddRange(batch); }
            else if (Solid(in it))
            {
                bool join = it.bone >= 0 && Alike(it.mat);
                for (l = i; l < b && l - i < 1023; l++)
                {
                    ref var x = ref all[l]; if (l > i && !(Solid(in x) && x.mat == it.mat && x.mesh == it.mesh && x.sub == it.sub && x.flip == it.flip && x.receive == it.receive && (object)x.probe == it.probe && (object)x.probe2 == it.probe2 && x.pw == it.pw && x.fade == it.fade && (object)x.lm == it.lm && x.sh == it.sh && x.lkey == it.lkey && (it.bone < 0 ? x.bone < 0 : join && x.bone >= 0))) break;
                    var m = x.m; if (it.lm is not null && it.mesh != null) { m.m30 = (float)x.lx / it.lm.width; m.m31 = (float)x.ly / it.ls; } m.m32 = x.tint; stands.Add(join ? Boned(m, x.bone) : m);
                }
            }
            runs[i - a] = (l, first, stands.Count - first); i = l;
        }
        return stands.Count > 0 ? GL.Fresh<Matrix4x4>(GL.ARRAY, CollectionsMarshal.AsSpan(stands)) : 0;
    }

    private static void Env(ShaderProgram p, SceneRender r)
    {
        Color linear = r.skyColor.linear;
        Color linear2 = r.horizonColor.linear;
        Color linear3 = r.groundColor.linear;
        Color linear4 = r.fogColor.linear;
        GL.Set(p["uSky"], new Vector3(linear.r, linear.g, linear.b));
        GL.Set(p["uHorizon"], new Vector3(linear2.r, linear2.g, linear2.b));
        GL.Set(p["uGround"], new Vector3(linear3.r, linear3.g, linear3.b));
        GL.Set(p["uAmbient"], r.ambientIntensity);
        GL.Set(p["uExposure"], exposure);
        int l = p["uFog"];
        float r2 = linear4.r;
        float g = linear4.g;
        float b = linear4.b;
        float w;
        if (r.fog)
        {
            w = ((r.fogMode == FogMode.Linear) ? 1f : r.fogDensity);
        }
        else
        {
            w = 0f;
        }
        GL.Set(l, new Vector4(r2, g, b, w));
        GL.Set(p["uFogR"], new Vector4((float)r.fogMode, r.fogStart, r.fogEnd));
        GL.Set(p["uAmbOwn"], (r.ambientMode != AmbientMode.Skybox) ? 1 : 0);
        if (r.ambientMode != AmbientMode.Skybox)
        {
            bool flag = r.ambientMode != AmbientMode.Trilight;
            Color linear5 = r.ambientSky.linear;
            Color color = (flag ? linear5 : r.ambientEquator.linear);
            Color color2 = (flag ? linear5 : r.ambientGround.linear);
            GL.Set(p["uAmbS"], new Vector3(linear5.r, linear5.g, linear5.b));
            GL.Set(p["uAmbE"], new Vector3(color.r, color.g, color.b));
            GL.Set(p["uAmbG"], new Vector3(color2.r, color2.g, color2.b));
        }
    }

    private static void LightTable()
    {
        int num = 0;
        foreach (Light item in chosen)
        {
            Vector3 position = item.transform.position;
            Color color = item.Shine * item.intensity;
            table[num] = new Vector4(position.x, position.y, position.z, 1f / Mathf.Max(0.0001f, item.range * item.range));
            if (item.type == LightType.Spot)
            {
                float num2 = MathF.Cos(item.spotAngle * 0.5f * ((float)Math.PI / 180f));
                float num3 = MathF.Cos(Mathf.Min(item.innerSpotAngle, item.spotAngle) * 0.5f * ((float)Math.PI / 180f));
                float num4 = 1f / Mathf.Max(0.001f, num3 - num2);
                Vector3 forward = item.transform.forward;
                table[64 + num] = new Vector4(color.r, color.g, color.b, num4);
                table[128 + num] = new Vector4(forward.x, forward.y, forward.z, (0f - num2) * num4);
            }
            else
            {
                table[64 + num] = new Vector4(color.r, color.g, color.b);
                table[128 + num] = new Vector4(0f, 0f, 0f, 1f);
            }
            table[192 + num] = lsh[num];
            num++;
        }
        for (int i = 0; i < 16; i++)
        {
            for (int j = 0; j < 4; j++)
            {
                table[256 + i * 4 + j] = lsm[i].GetColumn(j);
            }
        }
        lamps_.Put(64, 5, MemoryMarshal.AsBytes((Span<Vector4>)table));
    }

    private static void UseLights(long key)
    {
        if (key == lightsOn)
        {
            return;
        }
        lightsOn = key;
        int i = 0;
        Span<int> span = stackalloc int[8];
        if ((key & -1152921504606846977L) == 0L && !special)
        {
            for (; i < 8 && i < chosen.Count; i++)
            {
                span[i] = i;
            }
        }
        else
        {
            for (int j = 0; j < 8; j++)
            {
                int num = (int)((key >> j * 6) & 0x3F);
                if (num != 0)
                {
                    span[i++] = num - 1;
                }
            }
        }
        GL.Set(cur["uLightCount"], i);
        GL.SetI(cur["uLIa"], span[0], span[1], span[2], span[3]);
        GL.SetI(cur["uLIb"], span[4], span[5], span[6], span[7]);
    }

    private static void LightSets(Light sun)
    {
        bool flag = (object)sun != null && ((int)sun.cullingMask != -1 || sun.renderingLayerMask != uint.MaxValue);
        special = chosen.Count > 8;
        foreach (Light item in chosen)
        {
            special |= (int)item.cullingMask != -1 || item.renderingLayerMask != uint.MaxValue;
        }
        if (!special && !flag)
        {
            return;
        }
        Span<(float, int)> span = stackalloc(float, int)[8];
        Span<Item> span2 = CollectionsMarshal.AsSpan(items);
        for (int i = 0; i < span2.Length; i++)
        {
            ref Item reference = ref span2[i];
            long num = 0L;
            int num2 = ((reference.layer > 0) ? (1 << reference.layer - 1) : (-1));
            uint num3 = ((reference.rl == 0) ? uint.MaxValue : reference.rl);
            if (flag && (((int)sun.cullingMask & num2) == 0 || (sun.renderingLayerMask & num3) == 0))
            {
                num |= 0x1000000000000000L;
            }
            if (special)
            {
                int num4 = 0;
                for (int j = 0; j < chosen.Count; j++)
                {
                    Light light = chosen[j];
                    if (((int)light.cullingMask & num2) == 0 || (light.renderingLayerMask & num3) == 0)
                    {
                        continue;
                    }
                    Vector3 position = light.transform.position;
                    float sqrMagnitude = (reference.b.ClosestPoint(position) - position).sqrMagnitude;
                    if (sqrMagnitude > light.range * light.range)
                    {
                        continue;
                    }
                    float num5 = light.intensity * light.color.maxColorComponent / (1f + sqrMagnitude);
                    if (num4 < 8)
                    {
                        span[num4++] = (num5, j);
                        continue;
                    }
                    int index = 0;
                    for (int k = 1; k < 8; k++)
                    {
                        if (span[k].Item1 < span[index].Item1)
                        {
                            index = k;
                        }
                    }
                    if (num5 > span[index].Item1)
                    {
                        span[index] = (num5, j);
                    }
                }
                span.Slice(0, num4).Sort(((float r, int i) a, (float r, int i) b) => a.i.CompareTo(b.i));
                for (int num6 = 0; num6 < num4; num6++)
                {
                    num |= (long)(span[num6].Item2 + 1) << num6 * 6;
                }
            }
            reference.lkey = num;
        }
    }

    static bool EnvNow(SceneRender rs) { bool flag = rs.sky != SkyType.Gradient && (skyEnv?.Alive ?? false), own = rs.defaultReflectionMode == DefaultReflectionMode.Custom && (ownEnv?.Alive ?? false); envCube = own ? ownEnv.cube : flag ? skyEnv.cube : 0; envFlags = (flag ? 1 : 0) | (envCube != 0 ? 2 : 0); return flag; }
    private static void SkyMaps(SceneRender rs)
    {
        bool flag = EnvNow(rs);
        GL.Set(cur["uCube"], 7); GL.Set(cur["uCube2"], 20);
        GL.Set(cur["uIrr"], 8);
        GL.BindTex(7, 34067, envCube);
        GL.BindTex(8, 34067, flag ? skyEnv.irr : 0);
        GL.Set(cur["uEnvF"], envFlags);
        GL.Set(cur["uPPos"], new Vector4(0f, 0f, 0f, rs.ambientIntensity * rs.reflectionIntensity));
        reflect = rs.ambientIntensity * rs.reflectionIntensity;
        probeOn = noProbe;
    }

    static bool bouncing;
    static void Panorama(EnvMap map, int res, Texture2D pic) { var own = new SceneRender { sky = SkyType.Panorama, skyTexture = pic }; float was = exposure; exposure = -1; map.Build(res, Vector3.zero, .1f, 10, (View v, int f, int n) => { GL.Viewport(0, 0, n, n); GL.Enable(GL.BLEND, false); GL.Enable(GL.DEPTH_TEST, false); GL.Enable(GL.SCISSOR, false); DrawSky(own, v.proj * v.view, in v, default, default); }); exposure = was; }
    private static void Capture(SceneRender rs)
    {
        if (capturing)
        {
            return;
        }
        capturing = true;
        try
        {
            if (rs.sky != SkyType.Gradient)
            {
                HashCode hashCode = default;
                hashCode.Add(rs.sky);
                hashCode.Add(rs.skyRotation);
                hashCode.Add(rs.skyExposure);
                hashCode.Add(rs.skyTint);
                foreach (Texture2D skyTexture in rs.SkyTextures)
                {
                    hashCode.Add((!(skyTexture == null)) ? skyTexture.Version : 0);
                }
                int num = hashCode.ToHashCode();
                if (skyEnv == null)
                {
                    skyEnv = new EnvMap();
                }
                if (!skyEnv.Alive || skyEnv.key != num)
                {
                    skyEnv.key = num;
                    float num2 = exposure;
                    exposure = -1f;
                    skyEnv.Build(RenderSettings.defaultReflectionResolution, Vector3.zero, 0.1f, 10f, (View v, int f, int n) =>
                    {
                        GL.Viewport(0, 0, n, n);
                        GL.Enable(3042, on: false);
                        GL.Enable(2929, on: false);
                        GL.Enable(3089, on: false);
                        DrawSky(rs, v.proj * v.view, in v, default, default);
                    });
                    exposure = num2;
                }
            }
            if (rs.defaultReflectionMode == DefaultReflectionMode.Custom && rs.customReflection is { } cr && cr != null) { ownEnv ??= new EnvMap(); int k = HashCode.Combine(cr.GetInstanceID(), cr.ToPanorama().Version); if (!ownEnv.Alive || ownEnv.key != k) { ownEnv.key = k; Panorama(ownEnv, RenderSettings.defaultReflectionResolution, cr.ToPanorama()); } } else { ownEnv?.Free(); }
            foreach (ReflectionProbe p in ReflectionProbe.all)
            {
                if (!p.enabled)
                {
                    continue;
                }
                EnvMap map = p.map;
                if (map != null && map.Alive && !p.Due)
                {
                    continue;
                }
                ReflectionProbe reflectionProbe = p;
                if (reflectionProbe.map == null)
                {
                    reflectionProbe.map = new EnvMap();
                }
                p.Done();
                if (p.mode == ReflectionProbeMode.Custom)
                {
                    if (p.customTexture == null)
                    {
                        p.map.Free();
                        continue;
                    }
                    Panorama(p.map, p.resolution, p.customTexture);
                }
                else
                {
                    FrameStats frameStats = stats;
                    float far = QualitySettings.shadowDistance; var was = (rs.sky, exposure); float ex = exposure;
                    p.map.hdr = p.hdr; bool whole = p.timeSlicingMode == ReflectionProbeTimeSlicingMode.AllFacesAtOnce || p.refreshMode != ReflectionProbeRefreshMode.EveryFrame || !p.map.Alive;
                    void One(int bounce) { bouncing = bounce > 0; try { QualitySettings.shadowDistance = Mathf.Min(far, p.shadowDistance); p.map.Build(p.resolution, p.transform.position, p.nearClipPlane, p.farClipPlane, (View v, int f, int n) => { v.mask = p.cullingMask; v.still_ = !p.renderDynamicObjects; if (p.clearFlags == ReflectionProbeClearFlags.SolidColor) { v.clear = CameraClearFlags.SolidColor; v.back = p.backgroundColor; } Render(in v, rs, f, 0, 0, n, n); }, whole ? -1 : p.slice); } finally { bouncing = false; QualitySettings.shadowDistance = far; } }
                    One(0); if (whole) for (int k = 1; k < rs.reflectionBounces; k++) One(k); else p.slice = (p.slice + 1) % 6;
                    stats = frameStats;
                }
            }
        }
        finally
        {
            capturing = false;
        }
    }

    private static void DrawSky(SceneRender rs, in Matrix4x4 vp, in View v, Vector4 sunDir, Color sunCol)
    {
        ShaderProgram p = skyP.With("uSkyM", (int)rs.sky);
        if (!p.Use())
        {
            return;
        }
        GL.Enable(2884, on: false);
        GL.DepthMask(on: false);
        GL.BindVao(emptyVao);
        Env(p, rs);
        GL.Set(p["uInv"], vp.inverse);
        GL.Set(p["uEye"], v.ortho ? (v.eye - v.forward * 1000f) : v.eye);
        GL.Set(p["uSunDir"], sunDir);
        GL.Set(p["uSunCol"], sunCol);
        if (rs.sky != SkyType.Gradient)
        {
            Color color = rs.skyTint.linear * rs.skyExposure;
            GL.Set(p["uSkyP"], new Vector4(color.r, color.g, color.b, rs.skyRotation * ((float)Math.PI / 180f)));
            if (rs.sky == SkyType.Panorama)
            {
                Texture(0, rs.skyTexture, Texture2D.whiteTexture);
                GL.Set(p["uPan"], 0);
            }
            else
            {
                int num = 0;
                foreach (Texture2D skyTexture in rs.SkyTextures)
                {
                    Texture(num, skyTexture, Texture2D.whiteTexture);
                    GL.Set(p["uF" + num], num);
                    num++;
                }
            }
        }
        GL.DrawArrays(4, 0, 3);
        GL.DepthMask(on: true);
        GL.Enable(2884);
    }

    private static int Queue(Material m)
    {
        if (m.renderQueue >= 0)
        {
            return m.renderQueue;
        }
        if (m.customShader is { lab: { } lab } && m.customShader != null) return lab.queue;
        return m.surface switch
        {
            SurfaceType.Opaque => 2000, 
            SurfaceType.Cutout => 2450, 
            _ => 3000, 
        };
    }

    private static void Mix_(Material m)
    {
        if (m.customShader is { lab: { Main: { } mx } } && m.customShader != null) { LabMix(mx, m); return; }
        switch (m.surface)
        {
        case SurfaceType.Additive:
            GL.BlendAdd();
            break;
        case SurfaceType.Premultiplied:
            GL.BlendPremul();
            break;
        case SurfaceType.Multiply:
            GL.BlendMultiply();
            break;
        default:
            GL.BlendAlpha();
            break;
        }
    }

    private static void SpriteState(in Matrix4x4 vp, in View v, SceneRender rs)
    {
        spriteVp = vp; Env(flat, rs);
        GL.Set(flat["uVP"], in vp);
        GL.Set(flat["uEye"], v.eye);
        bool plain = ReferenceEquals(flat, sprite); GL.Set(flat["uTex"], plain ? 0 : PicUnit); GL.Set(flat["uFwd"], v.forward);
        GL.Set(flat["uCut"], 0f);
        GL.Set(flat["uL2"], plain ? 1 : LampUnit);
        GL.Set(flat["uL2A"], mapAt);
        litNow = -2;
        GL.Enable(2884, on: false);
        GL.BlendAlpha();
    }

    private static void Light2(in Item it, Texture2D tex)
    {
        int num = ((lit2D && ((object)it.mat == SpriteMat || it.mat.shading == MaterialShader.Lit)) ? layerMap.GetValueOrDefault(it.Layer2, -1) : (-1));
        if (num != litNow)
        {
            FlushSprites(tex);
            litNow = num;
            GL.Set(flat["uL2On"], (num >= 0) ? 1 : 0);
            if (num >= 0)
            {
                GL.BindTexture(ReferenceEquals(flat, sprite) ? 1 : LampUnit, mapTex[num]);
            }
        }
    }

    private static Matrix4x4 Snapped(Matrix4x4 m)
    {
        if ((object)snapTo == null)
        {
            return m;
        }
        Vector3 vector = snapTo.RoundToPixel(new Vector3(m.m03, m.m13, m.m23));
        m.m03 = vector.x;
        m.m13 = vector.y;
        return m;
    }

    private static int SpriteRun(int i, int end, in Matrix4x4 vp, in View v, SceneRender rs)
    {
        if (!sprite.Use())
        {
            while (i < end && It(i).Flat)
            {
                i++;
            }
            return i;
        }
        flat = sprite;
        SpriteState(in vp, in v, rs);
        Texture2D tex = null;
        SpriteMaskInteraction spriteMaskInteraction = SpriteMaskInteraction.None;
        Material material = null;
        svn = (sin = 0);
        while (i < end && It(i).Flat)
        {
            ref readonly Item it = ref It(i);
            SpriteRenderer spriteRenderer = it.sprite;
            Texture2D texture2D = (((object)spriteRenderer == null) ? tex : spriteRenderer.sprite.texture);
            var want = it.mat.customShader is { } own && own != null && own.Flat(false, it.mat) is { } op && op.Use() ? op : sprite;
            if (!ReferenceEquals(want, flat) || !ReferenceEquals(want, sprite) && it.mat != material)
            {
                flat.Use();
                FlushSprites(tex);
                flat = want;
                flat.Use();
                SpriteState(in vp, in v, rs);
                if (!ReferenceEquals(want, sprite))
                {
                    moves |= it.mat.customShader.animated;
                    it.mat.customShader.FeedFlat(flat, it.mat, PicUnit, Clock());
                }
                material = null;
            }
            Light2(in it, tex);
            SpriteMaskInteraction spriteMaskInteraction2 = spriteRenderer?.maskInteraction ?? (((object)it.tiles != null) ? it.tiles.maskInteraction : it.shape.maskInteraction);
            ulong num = ((spriteMaskInteraction2 == SpriteMaskInteraction.None) ? 0 : MaskSet(it.key));
            bool flag = spriteMaskInteraction2 != spriteMaskInteraction || (spriteMaskInteraction2 != SpriteMaskInteraction.None && num != maskNow);
            if (((texture2D != tex) | flag) || it.mat != material)
            {
                FlushSprites(tex);
                tex = texture2D;
                if (it.mat != material)
                {
                    material = it.mat;
                    Mix_(material);
                }
            }
            if (flag)
            {
                spriteMaskInteraction = spriteMaskInteraction2;
                if (spriteMaskInteraction2 == SpriteMaskInteraction.None)
                {
                    GL.Enable(2960, on: false);
                }
                else
                {
                    if (num != maskNow || !maskDrawn)
                    {
                        sprite.Use();
                        var back = flat;
                        if (!ReferenceEquals(back, sprite))
                        {
                            flat = sprite;
                            SpriteState(in vp, in v, rs);
                        }
                        DrawMasks(num);
                        if (!ReferenceEquals(back, sprite))
                        {
                            flat = back;
                            flat.Use();
                            Light2(in it, tex);
                            Mix_(material);
                        }
                    }
                    GL.Enable(2960);
                    GL.StencilFunc((spriteMaskInteraction2 == SpriteMaskInteraction.VisibleInsideMask) ? 514 : 517, 1, 255u);
                    GL.StencilOp(7680);
                }
            }
            if ((object)it.shape != null)
            {
                foreach (SpriteShapeController.Part item in it.shape.Of.Make())
                {
                    if (item.tex != tex)
                    {
                        FlushSprites(tex);
                        tex = item.tex;
                    }
                    Put(item.v, item.u, item.t, in it.m, fx: false, fy: false, it.shape.color * material.color);
                }
                stats.instances++;
            }
            else if ((object)spriteRenderer == null)
            {
                Tiles(in it, in v, ref tex);
            }
            else
            {
                var (v2, u, t) = spriteRenderer.Geometry;
                Put(v2, u, t, Snapped(it.m), spriteRenderer.flipX, spriteRenderer.flipY, spriteRenderer.color * material.color);
                stats.instances++;
            }
            i++;
        }
        FlushSprites(tex);
        flat = sprite;
        GL.Enable(2960, on: false);
        GL.Enable(2884);
        return i;
    }
}
