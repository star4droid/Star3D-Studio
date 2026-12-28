using System.Runtime.InteropServices; using System; using System.Collections.Generic; using System.Diagnostics; using System.Linq; using System.Runtime.CompilerServices; using System.Threading.Tasks; using Star3D.Rendering; using Star3D.Rendering.Universal; using Star3D.Tilemaps; using Star3D.U2D; using Star3D.UI; using Star3D.Video;
namespace Star3D;
/// Prints a material onto whatever is inside its box, looking along the object's forward direction.
public sealed class DecalProjector : Behaviour { [Show] public Material material { get; set; } [Show] public Vector3 size { get; set; } = Vector3.one; [Show, Range(0, 1)] public float fadeFactor { get; set; } = 1; [Show, Min(0), Tooltip("How far it can be seen, 0 for always")] public float drawDistance { get; set; } [Show, Range(0, 180), Tooltip("Surfaces turned away more than this are left out")] public float endAngleFade { get; set; } = 80; [Show, Range(0, 180), Tooltip("Surfaces turned away more than this begin to fade")] public float startAngleFade { get; set; } = 70; [Show, Range(0, 1), ShowIf("drawDistance"), Tooltip("From which part of the draw distance on it fades")] public float fadeScale { get; set; } = .85f; public enum DecalScaleMode { ScaleInvariant, InheritFromHierarchy } [Show, Tooltip("Whether the scale of the object also makes the picture bigger")] public DecalScaleMode scaleMode { get; set; } = DecalScaleMode.InheritFromHierarchy; [Show, Tooltip("Where the middle of the box is, seen from the object")] public Vector3 pivot { get; set; } [Show, Tooltip("How often the picture repeats")] public Vector2 uvScale { get; set; } = Vector2.one; [Show, Tooltip("How far the picture is moved")] public Vector2 uvBias { get; set; } public bool IsValid() => material != null; internal override void Added() { base.Added(); scaleMode = DecalScaleMode.ScaleInvariant; } [Show] public int sortingOrder { get; set; } internal static readonly List<DecalProjector> all = new(); internal override void Enter() => all.Add(this); internal override void Leave() => all.Remove(this); public Matrix4x4 Room_ => Room; internal Matrix4x4 Room => (scaleMode == DecalScaleMode.ScaleInvariant ? Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one) : transform.localToWorldMatrix) * Matrix4x4.TRS(pivot, Quaternion.identity, size); public Bounds bounds => new Bounds(Vector3.zero, Vector3.one).Transformed(Room); }
public enum FlareShape { Picture, Glow, Ring, Polygon, Streak, Burst }
[Serializable] public sealed class FlareElement { public FlareShape shape = FlareShape.Glow; public Texture2D picture; [Tooltip("0 is on the lamp, 1 is the middle of the screen, 2 is the other side")] public float position; [Min(0)] public float size = .2f; public Vector2 stretch = Vector2.one; public Color color = Color.white; [Min(0)] public float intensity = 1; public float rotation; public bool turnWithScreen; }
/// Reflections inside the lens when a bright thing is in view. They fade when something stands in front.
public sealed partial class LensFlare : Behaviour { [Show, Min(0)] public float brightness { get; set; } = 1; [Show] public Color color { get; set; } = Color.white; [Show, Min(0), Tooltip("Size of the bright thing on the screen, for hiding it bit by bit")] public float occlusionRadius { get; set; } = .02f; [Show, Min(0), Tooltip("Fades out at this distance, 0 for never")] public float fadeDistance { get; set; } [Show] public List<FlareElement> elements { get; set; } = new(); internal static readonly List<LensFlare> all = new(); internal override void Enter() => all.Add(this); internal override void Leave() => all.Remove(this); internal override void Added() { if (elements.Count == 0) elements = Sun(); }
    static FlareElement E(FlareShape s, float at, float size, Color c, float k, Vector2? st = null) => new() { shape = s, position = at, size = size, color = c, intensity = k, stretch = st ?? Vector2.one };
    public static List<FlareElement> Sun() => [E(FlareShape.Glow, 0, .9f, new(1, .82f, .55f), .55f), E(FlareShape.Burst, 0, .55f, new(1, .93f, .8f), .5f), E(FlareShape.Streak, 0, 1.3f, new(.75f, .85f, 1), .22f, new(1, .05f)), E(FlareShape.Ring, 0, .75f, new(1, .6f, .35f), .06f), E(FlareShape.Polygon, .55f, .07f, new(.5f, .9f, .6f), .12f), E(FlareShape.Polygon, .8f, .13f, new(.9f, .6f, .35f), .07f), E(FlareShape.Glow, 1.25f, .1f, new(.4f, .7f, 1), .2f), E(FlareShape.Polygon, 1.55f, .2f, new(.45f, .55f, 1), .06f), E(FlareShape.Ring, 1.95f, .36f, new(.8f, .5f, 1), .05f)];
    public static List<FlareElement> Lamp() => [E(FlareShape.Glow, 0, .35f, new(1, .9f, .7f), .5f), E(FlareShape.Streak, 0, .5f, new(1, .95f, .85f), .25f, new(1, .04f)), E(FlareShape.Burst, 0, .2f, Color.white, .3f)]; }
/// Finds what is hidden behind big still things, on the processor, before it is drawn.
static class Hidden {
    const int W = 160, H = 96; static readonly float[] far = new float[W * H]; static Vector4[] pts = new Vector4[1024]; internal static int count; struct Big { public Mesh m; public Matrix4x4 t; public float score; } static readonly List<Big> big = new();
    internal static void Begin() { big.Clear(); count = 0; } internal static void Offer(Mesh m, in Matrix4x4 t, in Bounds b, Vector3 eye) { if (m.vertexCount > 2500) return; float s = b.extents.sqrMagnitude / Mathf.Max(.01f, b.SqrDistance(eye) + .5f); if (s > .02f) big.Add(new() { m = m, t = t, score = s }); }
    internal static bool Any => big.Count > 0;
    static bool flat; internal static void Draw(in Matrix4x4 vp, bool ortho) { flat = ortho; Array.Fill(far, float.PositiveInfinity); big.Sort((a, b) => b.score.CompareTo(a.score)); int tris = 0; foreach (var g in big) { if (tris > 9000) break; var v = g.m.rawVertices; if (pts.Length < v.Length) pts = new Vector4[v.Length * 2]; var m = vp * g.t; for (int i = 0; i < v.Length; i++) { var p = v[i]; pts[i] = new(m.m00 * p.x + m.m01 * p.y + m.m02 * p.z + m.m03, m.m10 * p.x + m.m11 * p.y + m.m12 * p.z + m.m13, m.m20 * p.x + m.m21 * p.y + m.m22 * p.z + m.m23 + 2, m.m30 * p.x + m.m31 * p.y + m.m32 * p.z + m.m33); } for (int s = 0; s < g.m.subMeshCount; s++) { var t = g.m.RawTriangles(s); tris += t.Length / 3; for (int i = 0; i + 2 < t.Length; i += 3) Tri(pts[t[i]], pts[t[i + 1]], pts[t[i + 2]]); } } }
    static void Tri(in Vector4 a, in Vector4 b, in Vector4 c) { if (a.w < .05f || b.w < .05f || c.w < .05f) return; float ax = (a.x / a.w * .5f + .5f) * W, ay = (a.y / a.w * .5f + .5f) * H, bx = (b.x / b.w * .5f + .5f) * W, by = (b.y / b.w * .5f + .5f) * H, cx = (c.x / c.w * .5f + .5f) * W, cy = (c.y / c.w * .5f + .5f) * H; float det = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay); if (MathF.Abs(det) < .01f) return; int x0 = Math.Max(0, (int)MathF.Min(ax, MathF.Min(bx, cx))), x1 = Math.Min(W - 1, (int)MathF.Max(ax, MathF.Max(bx, cx))), y0 = Math.Max(0, (int)MathF.Min(ay, MathF.Min(by, cy))), y1 = Math.Min(H - 1, (int)MathF.Max(ay, MathF.Max(by, cy))); float ia = 1 / a.w, ib = 1 / b.w, ic = 1 / c.w, id = 1 / det; for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float px = x + .5f - ax, py = y + .5f - ay, u = (px * (cy - ay) - (cx - ax) * py) * id, v = ((bx - ax) * py - px * (by - ay)) * id; if (u < 0 || v < 0 || u + v > 1) continue; float w = flat ? a.z + (b.z - a.z) * u + (c.z - a.z) * v + 1e-4f : 1 / (ia + (ib - ia) * u + (ic - ia) * v) * 1.01f; ref float q = ref far[y * W + x]; if (w < q) q = w; } }
    internal static bool Covered(in Bounds b, in Matrix4x4 vp) { float x0 = 9, x1 = -9, y0 = 9, y1 = -9, near = float.PositiveInfinity; var lo = b.min; var hi = b.max; for (int i = 0; i < 8; i++) { var p = new Vector3((i & 1) == 0 ? lo.x : hi.x, (i & 2) == 0 ? lo.y : hi.y, (i & 4) == 0 ? lo.z : hi.z); float w = vp.m30 * p.x + vp.m31 * p.y + vp.m32 * p.z + vp.m33; if (w < .05f) return false; float x = (vp.m00 * p.x + vp.m01 * p.y + vp.m02 * p.z + vp.m03) / w, y = (vp.m10 * p.x + vp.m11 * p.y + vp.m12 * p.z + vp.m13) / w; x0 = MathF.Min(x0, x); x1 = MathF.Max(x1, x); y0 = MathF.Min(y0, y); y1 = MathF.Max(y1, y); near = MathF.Min(near, flat ? vp.m20 * p.x + vp.m21 * p.y + vp.m22 * p.z + vp.m23 + 2 : w); } int a = Math.Max(0, (int)((x0 * .5f + .5f) * W) - 1), c = Math.Min(W - 1, (int)((x1 * .5f + .5f) * W) + 1), d = Math.Max(0, (int)((y0 * .5f + .5f) * H) - 1), e = Math.Min(H - 1, (int)((y1 * .5f + .5f) * H) + 1); if (a > c || d > e) return false; for (int y = d; y <= e; y++) for (int x = a; x <= c; x++) if (far[y * W + x] >= near) return false; count++; return true; }
}
public enum VfxShape { Point, Sphere, SphereSurface, Box, Circle, Cone, Line }

public static partial class RenderPipeline {
    static readonly ShaderProgram flareP = new("Flare", "uniform vec4 uB, uV; uniform float uVz, uRo; uniform highp sampler2D uZT; out vec2 v; out float vis; void main() { vec2 c = vec2(gl_VertexID == 1 || gl_VertexID == 2 || gl_VertexID == 4 ? 1.0 : -1.0, gl_VertexID == 2 || gl_VertexID == 4 || gl_VertexID == 5 ? 1.0 : -1.0); v = c; vis = 0.0; for (int i = 0; i < 16; i++) { float a = float(i) * 2.39996, r = sqrt((float(i) + 0.5) / 16.0); vec2 p = uV.xy + vec2(cos(a), sin(a)) * r * uV.zw; if (p.x < 0.0 || p.y < 0.0 || p.x > 1.0 || p.y > 1.0) continue; vis += textureLod(uZT, p, 0.0).r >= uVz ? 0.0625 : 0.0; } float s = sin(uRo), k = cos(uRo), as = uB.w / uB.z; vec2 q = vec2(c.x * uB.z, c.y * uB.w); q = vec2(q.x * k - q.y * s, q.x * s + q.y * k); gl_Position = vis <= 0.0 ? vec4(2.0, 2.0, 2.0, 1.0) : vec4(uB.xy + q * uE2, 0.0, 1.0); }".Replace("uniform float uVz, uRo;", "uniform float uVz, uRo; uniform vec2 uE2;"), "in vec2 v; in float vis; out vec4 o; uniform vec4 uCol; uniform int uKind; uniform sampler2D uTex; void main() { float r = length(v), k = 0.0; vec3 c = uCol.rgb; if (uKind == 0) { vec4 t = texture(uTex, v * 0.5 + 0.5); o = vec4(c * t.rgb * t.a * vis, 0.0); return; } if (uKind == 1) k = pow(max(1.0 - r, 0.0), 3.0) + 0.35 * exp(-r * r * 40.0); else if (uKind == 2) k = smoothstep(0.12, 0.0, abs(r - 0.82)); else if (uKind == 3) { float a = atan(v.y, v.x), n = 6.2831853 / 6.0; float d = cos(floor(0.5 + a / n) * n - a) * r; k = smoothstep(0.9, 0.84, d) * (0.45 + 0.55 * smoothstep(0.3, 0.88, d)); } else if (uKind == 4) k = pow(max(1.0 - abs(v.x), 0.0), 2.5) * exp(-v.y * v.y * 14.0); else { float a = atan(v.y, v.x); float s = pow(abs(sin(a * 4.0)), 24.0) + 0.5 * pow(abs(sin(a * 7.0 + 1.0)), 30.0); k = s * pow(max(1.0 - r, 0.0), 2.5) + pow(max(1.0 - r * 2.2, 0.0), 3.0); } o = vec4(c * k * vis, 0.0); }");
    static bool Flares(in View v) { if (v.capture || v.only != null) return false; foreach (var f in LensFlare.all) if (f.isActiveAndEnabled && f.brightness > 0 && (v.mask & 1 << f.gameObject.layer) != 0) return true; foreach (var l in Light.all) if (l.drawHalo && l.isActiveAndEnabled) return true; return false; }
    private static void DrawFlares(in View v, in Matrix4x4 vp, int w, int h)
{
    if (!flareP.Use())
    {
        return;
    }
    GL.Set(flareP["uZT"], 11);
    GL.BindTexture(11, sceneZ);
    GL.Set(flareP["uTex"], 0);
    GL.Enable(2929, on: false);
    GL.Enable(2884, on: false);
    GL.Enable(3042);
    GL.BlendPremul();
    GL.BindVao(emptyVao);
    float asp = (float)w / (float)Math.Max(1, h);
    foreach (LensFlare item in LensFlare.all)
    {
        if (!item.isActiveAndEnabled || (v.mask & (1 << item.gameObject.layer)) == 0)
        {
            continue;
        }
        Light component = item.GetComponent<Light>();
        bool flag = (object)component != null && component.type == LightType.Directional;
        Vector3 vector = (flag ? (v.eye - item.transform.forward * (v.far * 0.9f)) : item.transform.position);
        Vector4 vector2 = vp * new Vector4(vector.x, vector.y, vector.z, 1f);
        if (vector2.w <= 0f)
        {
            continue;
        }
        Vector2 vector3 = new Vector2(vector2.x / vector2.w, vector2.y / vector2.w);
        if (MathF.Abs(vector3.x) > 1.1f || MathF.Abs(vector3.y) > 1.1f)
        {
            continue;
        }
        float num = item.brightness;
        if (!flag && item.fadeDistance > 0f)
        {
            num *= Mathf.Clamp01(1f - (vector - v.eye).magnitude / item.fadeDistance);
        }
        float num2 = Mathf.Clamp01((1.1f - Mathf.Max(MathF.Abs(vector3.x), MathF.Abs(vector3.y))) * 5f);
        num *= num2;
        if (num <= 0f)
        {
            continue;
        }
        float z = (flag ? 0.99999f : (vector2.z / vector2.w * 0.5f + 0.5f - 2E-05f));
        Vector4 vis = new Vector4(vector3.x * 0.5f + 0.5f, vector3.y * 0.5f + 0.5f, item.occlusionRadius / asp, item.occlusionRadius);
        Color linear = item.color.linear;
        foreach (FlareElement element in item.elements)
        {
            Color linear2 = element.color.linear;
            float num3 = element.rotation * ((float)Math.PI / 180f);
            if (element.turnWithScreen)
            {
                num3 += MathF.Atan2(vector3.y, vector3.x * asp);
            }
            One(vector3 * (1f - element.position), element.size * element.stretch.x, element.size * element.stretch.y, num3, new Color(linear2.r * linear.r * element.intensity * num * RenderSettings.flareStrength, linear2.g * linear.g * element.intensity * num * RenderSettings.flareStrength, linear2.b * linear.b * element.intensity * num * RenderSettings.flareStrength), (int)((element.shape == FlareShape.Picture && element.picture == null) ? FlareShape.Glow : element.shape), element.picture, vis, z);
        }
    }
    foreach (Light item2 in Light.all)
    {
        if (!item2.drawHalo || !item2.isActiveAndEnabled || item2.type == LightType.Directional)
        {
            continue;
        }
        Vector3 position = item2.transform.position;
        Vector4 vector4 = vp * new Vector4(position.x, position.y, position.z, 1f);
        if (!(vector4.w <= 0.01f))
        {
            Vector2 at = new Vector2(vector4.x / vector4.w, vector4.y / vector4.w);
            float num4 = item2.haloSize * RenderSettings.haloStrength * v.proj.m11 / (v.ortho ? 1f : vector4.w);
            if (!(MathF.Abs(at.x) > 1f + num4) && !(MathF.Abs(at.y) > 1f + num4))
            {
                Color shine = item2.Shine;
                float num5 = Mathf.Min(1.5f, 0.25f + item2.intensity * 0.12f);
                One(at, num4, num4, 0f, new Color(shine.r * num5, shine.g * num5, shine.b * num5), 1, null, new Vector4(at.x * 0.5f + 0.5f, at.y * 0.5f + 0.5f, num4 * 0.12f / asp, num4 * 0.12f), vector4.z / vector4.w * 0.5f + 0.5f - 2E-05f);
            }
        }
    }
    GL.BlendAlpha();
    GL.Enable(2929);
    GL.Enable(2884);
    void One(Vector2 vector5, float sx, float sy, float rot, Color c, int kind, Texture2D t, Vector4 v2, float v3)
    {
        GL.Set(flareP["uB"], new Vector4(vector5.x, vector5.y, sx, sy));
        GL.Set(flareP["uE2"], new Vector2(1f / asp, 1f));
        GL.Set(flareP["uRo"], rot);
        GL.Set(flareP["uCol"], c);
        GL.Set(flareP["uKind"], kind);
        GL.Set(flareP["uV"], v2);
        GL.Set(flareP["uVz"], v3);
        if (kind == 0)
        {
            Texture(0, t, Texture2D.whiteTexture);
        }
        GL.DrawArrays(4, 0, 6);
        stats.batches++;
    }
}
    // --- printing onto surfaces
    static ShaderProgram decalP; private static ShaderProgram DecalP => decalP ?? (decalP = new ShaderProgram("Decal", Vertex("layout(location=0) in vec3 aPos; layout(location=1) in vec3 aNor; layout(location=2) in vec4 aTan; layout(location=3) in vec2 aUv; layout(location=4) in vec4 aCol; layout(location=8) in mat4 iM;\nlayout(location=5) in vec4 aJoint; layout(location=6) in vec4 aWeight; uniform int uBone; uniform highp sampler2D uBones; mat4 bone(float j) { int t = (uBone + int(j)) * 3; ivec2 p = ivec2(t % 1023, t / 1023); vec4 a = texelFetch(uBones, p, 0), b = texelFetch(uBones, p + ivec2(1, 0), 0), c = texelFetch(uBones, p + ivec2(2, 0), 0); return mat4(a.x, b.x, c.x, 0.0, a.y, b.y, c.y, 0.0, a.z, b.z, c.z, 0.0, a.w, b.w, c.w, 1.0); } mat4 model() { if (uBone < 0) { mat4 m = iM; m[0].w = 0.0; m[1].w = 0.0; m[2].w = 0.0; return m; } return bone(aJoint.x) * aWeight.x + bone(aJoint.y) * aWeight.y + bone(aJoint.z) * aWeight.z + bone(aJoint.w) * aWeight.w; }\nlayout(location=7) in vec2 aLm; uniform vec4 uLmT; out vec2 vLm; uniform mat4 uVP; uniform vec4 uST; out vec3 vPos, vNor, vTan, vBit; out vec2 vUv; out vec4 vCol;\nuniform vec4 uTime; //@VERTEX\nvoid main() { mat4 M = model(); vec3 pos = aPos, nor = aNor; vertexHook(pos, nor, aUv, aCol, M); vec4 w = M * vec4(pos, 1.0); vPos = w.xyz; vec3 s = vec3(dot(M[0].xyz, M[0].xyz), dot(M[1].xyz, M[1].xyz), dot(M[2].xyz, M[2].xyz)); float side = dot(cross(M[0].xyz, M[1].xyz), M[2].xyz) < 0.0 ? -1.0 : 1.0; vNor = mat3(M) * (nor / max(s, vec3(1e-12))); vTan = mat3(M) * aTan.xyz; vBit = cross(vNor, vTan) * aTan.w * side; vUv = aUv * uST.xy + uST.zw; vCol = aCol; vLm = uLmT.x != 0.0 ? w.xz * uLmT.xy + uLmT.zw : aLm + vec2(iM[0].w, iM[1].w); gl_Position = uVP * w; }", null), "const float PI = 3.14159265;\nuniform vec3 uSky, uHorizon, uGround; uniform float uAmbient, uExposure, uPlain; uniform vec4 uFog, uFogR; uniform vec3 uAmbS, uAmbE, uAmbG; uniform int uAmbOwn;\nvec3 sky(vec3 d) { float t = d.y; return t > 0.0 ? mix(uHorizon, uSky, pow(clamp(t, 0.0, 1.0), 0.45)) : mix(uHorizon, uGround, pow(clamp(-t, 0.0, 1.0), 0.35)); }\nvec3 tone(vec3 c) { if (uExposure < 0.0) return c; c *= uExposure; c = uPlain > 0.5 ? clamp(c, 0.0, 1.0) : clamp((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14), 0.0, 1.0); return mix(c * 12.92, 1.055 * pow(max(c, vec3(1e-5)), vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c)); }\nvec3 fog(vec3 c, float d) { float f = uFogR.x < 1.5 ? clamp((uFogR.z - d) / max(uFogR.z - uFogR.y, 1e-4), 0.0, 1.0) : uFogR.x < 2.5 ? exp(-uFog.w * d) : exp(-uFog.w * uFog.w * d * d); return mix(uFog.rgb, c, uFog.w > 0.0 ? f : 1.0); }\nin vec3 vPos, vNor, vTan, vBit; in vec2 vUv, vLm; in vec4 vCol; out vec4 oCol; uniform int uGi, uShow, uCkN, uSsr; uniform sampler2D uCk; uniform mat4 uCkM[4]; uniform vec4 uCkI; uniform sampler2D uLm; uniform vec4 uSh[9];\nuniform vec3 uEye, uFwd; uniform vec4 uColor, uPbr, uEmit; uniform int uMode, uLightCount, uFlags; uniform sampler2D uTex, uNorm, uOcc, uEmitTex, uMask; uniform sampler2DShadow uShadow;\nuniform vec4 uSunDir, uSunCol; uniform highp sampler2D uLT; uniform ivec4 uLIa, uLIb; uniform vec4 uCoat, uSss; vec3 gT, gB, gN; vec4 LT(int i, int r) { return texelFetch(uLT, ivec2(i, r), 0); } uniform mat4 uSM[4]; uniform vec4 uSplit, uSInfo; uniform vec4 uSRect[4]; uniform sampler2DShadow uLShadow; uniform float uLPx; uniform int uEnvF; uniform samplerCube uCube, uIrr; uniform vec4 uPPos, uPMin, uPMax;\nfloat local(int i, vec3 n, vec3 d) { vec4 f = LT(i, 3); if (f.x < 0.0) return 1.0; int t = int(f.x); if (f.w > 0.0) { vec3 a = abs(d); t += a.x >= a.y && a.x >= a.z ? (d.x < 0.0 ? 0 : 1) : a.y >= a.z ? (d.y < 0.0 ? 2 : 3) : (d.z < 0.0 ? 4 : 5); } vec4 p = mat4(LT(t * 4, 4), LT(t * 4 + 1, 4), LT(t * 4 + 2, 4), LT(t * 4 + 3, 4)) * vec4(vPos + n * length(d) * abs(f.w), 1.0); vec3 s = p.xyz / p.w * 0.5 + 0.5; if (p.w <= 0.0 || s.z > 1.0) return 1.0; vec2 o = vec2(t & 3, t >> 2) * 0.25, lo = o + uLPx * 1.5, hi = o + 0.25 - uLPx * 1.5, u = o + s.xy * 0.25; float r; if (f.z < 0.5) r = texture(uLShadow, vec3(clamp(u, lo, hi), s.z)); else r = 0.25 * (texture(uLShadow, vec3(clamp(u + vec2(-0.7, -0.4) * uLPx, lo, hi), s.z)) + texture(uLShadow, vec3(clamp(u + vec2(0.4, -0.7) * uLPx, lo, hi), s.z)) + texture(uLShadow, vec3(clamp(u + vec2(0.7, 0.4) * uLPx, lo, hi), s.z)) + texture(uLShadow, vec3(clamp(u + vec2(-0.4, 0.7) * uLPx, lo, hi), s.z))); return mix(1.0, r, f.y); }\nfloat shadow(vec3 n) { if (uSInfo.x < 0.5) return 1.0; float d = dot(vPos - uEye, uFwd); int c = d < uSplit.x ? 0 : d < uSplit.y ? 1 : d < uSplit.z ? 2 : 3; if (c >= int(uSInfo.x)) return 1.0; vec3 q = vPos + n * uSRect[c].w; vec4 p = uSM[c] * vec4(q, 1.0); vec3 s = p.xyz * 0.5 + 0.5; if (s.z > 1.0) return 1.0; vec2 a = uSRect[c].xy; float k = uSRect[c].z, px = uSInfo.y; vec2 lo = a + px * 2.0, hi = a + k - px * 2.0, uv = a + s.xy * k; float r = 0.0; if (uSInfo.w < 0.5) r = texture(uShadow, vec3(clamp(uv, lo, hi), s.z)); else { for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) r += texture(uShadow, vec3(clamp(uv + vec2(x, y) * px, lo, hi), s.z)); r /= 9.0; } float fade = clamp((uSplit.w - d) / (uSplit.w * 0.1), 0.0, 1.0); return mix(1.0, r, uSInfo.z * fade); }\nvec3 brdf(vec3 n, vec3 v, vec3 l, vec3 alb, vec3 f0, float a2, float k, float nv) { float nl = dot(n, l); if (nl <= 0.0) return vec3(0.0); vec3 h = normalize(v + l); float nh = clamp(dot(n, h), 0.0, 1.0), lh = clamp(dot(l, h), 0.0, 1.0); float t = nh * nh * (a2 - 1.0) + 1.0; float D = a2 / (PI * t * t); if (uCoat.z != 0.0) { float a = sqrt(a2), at = max(a * (1.0 + uCoat.z), 1e-3), ab = max(a * (1.0 - uCoat.z), 1e-3), th = dot(gT, h) / at, bh = dot(gB, h) / ab, q = th * th + bh * bh + nh * nh; D = 1.0 / (PI * at * ab * q * q); } float V = 0.25 / ((nl * (1.0 - k) + k) * (nv * (1.0 - k) + k)); float u = 1.0 - lh, u2 = u * u; vec3 F = f0 + (1.0 - f0) * (u2 * u2 * u); return (alb + min(D * V, 64.0) * F * PI) * nl; }\nvec3 light(vec3 n, vec3 v, vec3 l, vec3 alb, vec3 f0, float a2, float k, float nv) { vec3 c = brdf(n, v, l, alb, f0, a2, k, nv); if (uCoat.w > 0.0) { float w = dot(n, l), wrap = max((w + uCoat.w) / ((1.0 + uCoat.w) * (1.0 + uCoat.w)), 0.0) - max(w, 0.0), thru = pow(clamp(dot(v, -normalize(l + n * 0.3)), 0.0, 1.0), 4.0) * uCoat.w; c += alb * uSss.rgb * (max(wrap, 0.0) + thru); } if (uCoat.x > 0.0) { float nl = max(dot(gN, l), 0.0); vec3 h = normalize(v + l); float nh = clamp(dot(gN, h), 0.0, 1.0), lh = clamp(dot(l, h), 0.05, 1.0), r = clamp(1.0 - uCoat.y, 0.045, 1.0), q = r * r * r * r, t = nh * nh * (q - 1.0) + 1.0, u = 1.0 - lh, u2 = u * u, F = (0.04 + 0.96 * u2 * u2 * u) * uCoat.x; c = c * (1.0 - F) + min(q / (PI * t * t) * 0.25 / (lh * lh), 64.0) * F * PI * nl; } return c; }\nvec3 baked(vec3 n, vec3 g) { if (uGi == 3) return max(uSh[0].rgb * 0.282095 + 0.488603 * (uSh[1].rgb * n.y + uSh[2].rgb * n.z + uSh[3].rgb * n.x) + 1.092548 * (uSh[4].rgb * n.x * n.y + uSh[5].rgb * n.y * n.z + uSh[7].rgb * n.x * n.z) + uSh[6].rgb * 0.315392 * (3.0 * n.z * n.z - 1.0) + uSh[8].rgb * 0.546274 * (n.x * n.x - n.y * n.y), vec3(0.0)); if (uGi == 1) return texture(uLm, vLm).rgb; vec3 c = texture(uLm, vec2(vLm.x, vLm.y * 0.5)).rgb, d = texture(uLm, vec2(vLm.x, vLm.y * 0.5 + 0.5)).rgb - 0.5; return c * max(dot(n, d) + 0.5, 0.0) / max(dot(g, d) + 0.5, 0.05); }\nvec3 cookie(int i) { for (int k = 0; k < uCkN; k++) if (int(uCkI[k]) == i) { vec4 p = uCkM[k] * vec4(vPos, 1.0); vec2 u = i < 0 ? fract(p.xy) : p.xy / p.w * 0.5 + 0.5; if (i >= 0 && (u.x < 0.0 || u.y < 0.0 || u.x > 1.0 || u.y > 1.0)) return vec3(0.0); return textureLod(uCk, (clamp(u, 0.004, 0.996) + vec2(k & 1, k >> 1)) * 0.5, 0.0).rgb; } return vec3(1.0); }\nstruct Surf { vec3 albedo; float alpha; vec3 normal; bool bumped; float metallic, smoothness, occlusion; vec3 emission; float cutoff; }; uniform vec4 uTime;\n//@SURFACE\nvoid main() {\n  float dist = length(vPos - uEye); vec3 gn = vNor * inversesqrt(max(dot(vNor, vNor), 1e-12)); if ((uFlags & 8) != 0 && dot(gn, uEye - vPos) < 0.0) gn = -gn; Surf s; s.albedo = vec3(1.0); s.alpha = 1.0; s.normal = vec3(0.0, 0.0, 1.0); s.bumped = false; s.metallic = 0.0; s.smoothness = 0.5; s.occlusion = 1.0; s.emission = vec3(0.0); s.cutoff = uPbr.z; surface(s, gn);\n  if (uMode == 1 && s.alpha < s.cutoff) discard; float al = uMode >= 2 ? s.alpha : 1.0; vec3 em = s.emission; if ((uFlags & 4) != 0) { oCol = vec4(tone(fog(s.albedo + em, dist)), uSsr > 0 && uMode < 2 ? 0.0 : al); return; }\n  vec3 n = gn; if (s.bumped) n = normalize(normalize(vTan + vec3(1e-6)) * s.normal.x + normalize(vBit + vec3(1e-6)) * s.normal.y + gn * s.normal.z);\n  vec3 v = normalize(uEye - vPos); float nv = clamp(dot(n, v), 1e-3, 1.0), metal = s.metallic, rough = clamp(1.0 - s.smoothness, 0.045, 1.0), a = max(rough * rough, 0.002), a2 = a * a, k = a * 0.5; vec3 f0 = mix(vec3(0.04), s.albedo, metal), alb = s.albedo * (1.0 - metal);\n  gT = normalize(vTan + vec3(1e-6)); gB = normalize(vBit + vec3(1e-6)); gN = gn; vec3 r = vec3(0.0); if (uSunDir.w > 0.0 && (uFlags & 128) == 0) r += light(n, v, uSunDir.xyz, alb, f0, a2, k, nv) * uSunCol.rgb * ((uFlags & 16) != 0 ? shadow(gn) : 1.0) * (uCkN > 0 ? cookie(-1) : vec3(1.0));\n  for (int j = 0; j < uLightCount; j++) { int i = j < 4 ? uLIa[j] : uLIb[j - 4]; vec4 LP = LT(i, 0), LC = LT(i, 1), LD = LT(i, 2); vec3 d = LP.xyz - vPos; float q = dot(d, d), s = q * LP.w; float at = clamp(1.0 - s * s, 0.0, 1.0); at = at * at / max(q, 0.01); vec3 l = d * inversesqrt(max(q, 1e-6)); float sp = clamp(dot(LD.xyz, -l) * LC.w + LD.w, 0.0, 1.0); r += light(n, v, l, alb, f0, a2, k, nv) * LC.rgb * at * sp * sp * ((uFlags & 16) != 0 && at * sp > 0.0 ? local(i, gn, d) : 1.0) * (uCkN > 0 ? cookie(i) : vec3(1.0)); }\n  float occ = s.occlusion; vec3 irr = mix(mix(uGround, uHorizon, 0.5), mix(uHorizon, uSky, 0.6), n.y * 0.5 + 0.5) * uAmbient * 0.8; if ((uEnvF & 1) != 0) irr = texture(uIrr, n).rgb * uAmbient; if (uAmbOwn != 0) irr = (n.y > 0.0 ? mix(uAmbE, uAmbS, n.y) : mix(uAmbE, uAmbG, -n.y)) * uAmbient; float dim = 1.0; if (uGi != 0) { float was = dot(irr, vec3(0.333)); irr = baked(n, gn); dim = clamp(dot(irr, vec3(0.5)) / max(was, 1e-4), 0.0, 1.0); } vec3 rd = reflect(-v, n); vec3 spec; if ((uEnvF & 2) != 0) { if ((uEnvF & 4) != 0) { vec3 a = (uPMax.xyz - vPos) / rd, b = (uPMin.xyz - vPos) / rd, m = max(a, b); rd = vPos + rd * min(m.x, min(m.y, m.z)) - uPPos.xyz; } spec = textureLod(uCube, rd, rough * 5.0).rgb * uPPos.w; } else spec = mix(sky(rd), irr, rough) * uAmbient; if ((uEnvF & 4) == 0) spec *= dim; vec4 e = rough * vec4(-1.0, -0.0275, -0.572, 0.022) + vec4(1.0, 0.0425, 1.04, -0.04); float b = min(e.x * e.x, exp2(-9.28 * nv)) * e.x + e.y; vec2 ab = vec2(-1.04, 1.04) * b + e.zw;\n  if (uShow > 0 && uShow < 4) { oCol = vec4(tone(uShow == 1 ? s.albedo + em : uShow == 2 ? n * 0.5 + 0.5 : uGi != 0 ? irr : vec3(0.02)), al); return; } r += (alb * irr + spec * (f0 * ab.x + ab.y)) * occ; if (uCoat.x > 0.0) { float cv = clamp(dot(gn, v), 1e-3, 1.0), u = 1.0 - cv, u2 = u * u, F = (0.04 + 0.96 * u2 * u2 * u) * uCoat.x; vec3 cd = reflect(-v, gn); r = r * (1.0 - F) + ((uEnvF & 2) != 0 ? textureLod(uCube, cd, (1.0 - uCoat.y) * 5.0).rgb * uPPos.w : sky(cd) * uAmbient) * F * occ; } r += em; if (uSsr > 0 && uMode < 2) al = clamp((dot(f0, vec3(0.333)) * ab.x + ab.y) * 4.0, 0.0, 1.0) * smoothstep(0.35, 0.75, s.smoothness) + (rough < 0.05 ? 0.0 : 0.0); oCol = vec4(tone(fog(r, dist)), al); }".Replace("in vec3 vPos, vNor, vTan, vBit; in vec2 vUv, vLm; in vec4 vCol;", "vec3 vPos, vNor, vTan, vBit; vec2 vUv, vLm; vec4 vCol; uniform mat4 uDInv, uDW; uniform highp sampler2D uDZ; uniform vec4 uDS, uDF, uDST; uniform vec3 uDX, uDY, uDD;").Replace("//@SURFACE", "uniform sampler2D uHgt, uDet, uDetN; uniform vec4 uDetP; void surface(inout Surf s, vec3 gn) { vec2 U = vUv; if ((uFlags & 256) != 0) { vec3 V = normalize(uEye - vPos); vec3 q = vec3(dot(V, normalize(vTan)), dot(V, normalize(vBit)), abs(dot(V, gn))); U += (texture(uHgt, vUv).g - 0.5) * uDetP.w * q.xy / (q.z + 0.42); } vec4 c = texture(uTex, U) * uColor * vCol; if ((uFlags & 512) != 0) c.rgb = min(c.rgb * texture(uDet, vUv * uDetP.xy).rgb * 4.5947938, vec3(1.0)); s.albedo = c.rgb; s.alpha = c.a; s.emission = uEmit.rgb * ((uFlags & 2) != 0 ? texture(uEmitTex, U).rgb : vec3(1.0)); if ((uFlags & 4) != 0) return; if ((uFlags & 1) != 0) { s.normal = texture(uNorm, U).xyz * 2.0 - 1.0; s.normal.xy *= uPbr.w; s.bumped = true; } if ((uFlags & 1024) != 0) { vec3 dn = texture(uDetN, vUv * uDetP.xy).xyz * 2.0 - 1.0; dn.xy *= uDetP.z; s.normal = normalize(vec3(s.normal.xy + dn.xy, s.normal.z * dn.z)); s.bumped = true; } float rg = 1.0 - uPbr.y; s.metallic = uPbr.x; if ((uFlags & 64) != 0) { vec4 mk = texture(uMask, U); rg *= mk.g; s.metallic *= mk.b; } s.smoothness = 1.0 - rg; if ((uFlags & 32) != 0) s.occlusion = texture(uOcc, U).r; } vec3 dAt(ivec2 p) { p = clamp(p, ivec2(0), ivec2(uDS.xy) - 1); vec4 q = uDInv * vec4(vec3((vec2(p) + 0.5) / uDS.xy, texelFetch(uDZ, p, 0).r) * 2.0 - 1.0, 1.0); return q.xyz / q.w; } void decal() { ivec2 c = ivec2(gl_FragCoord.xy); if (texelFetch(uDZ, c, 0).r >= 1.0) discard; vPos = dAt(c); vec3 l = (uDW * vec4(vPos, 1.0)).xyz; if (max(abs(l.x), max(abs(l.y), abs(l.z))) > 0.5) discard; vec3 a = dAt(c + ivec2(1, 0)) - vPos, b = vPos - dAt(c - ivec2(1, 0)), d = dAt(c + ivec2(0, 1)) - vPos, e = vPos - dAt(c - ivec2(0, 1)); if (dot(b, b) < dot(a, a)) a = b; if (dot(e, e) < dot(d, d)) d = e; vNor = normalize(cross(a, d)); if (dot(vNor, uEye - vPos) < 0.0) vNor = -vNor; float f = smoothstep(uDF.y, uDF.z, dot(vNor, -uDD)); if (f <= 0.0) discard; vTan = uDX; vBit = uDY; vUv = (l.xy + 0.5) * uDST.xy + uDST.zw; vLm = vec2(0.0); vCol = vec4(1.0, 1.0, 1.0, uDF.x * f); }").Replace("void main() {", "void main() { decal();")));
    private static void Decals(in View v)
{
    if (v.capture || v.only != null || DecalProjector.all.Count + Projector.all.Count == 0)
    {
        return;
    }
    int num = 0;
    foreach (Projector item in Projector.all)
    {
        if (item.isActiveAndEnabled && !(item.material == null) && (v.mask & (1 << item.gameObject.layer)) != 0 && !item.gameObject.editorHidden)
        {
            if (num == slides.Count)
            {
                GameObject gameObject = new GameObject("projector", (Scene)null, (Type)null);
                DecalProjector decalProjector = new DecalProjector();
                gameObject.Attach(decalProjector);
                slides.Add(decalProjector);
            }
            DecalProjector decalProjector2 = slides[num++];
            Matrix4x4 m = item.Room;
            Bounds b = new Bounds(Vector3.zero, Vector3.one).Transformed(in m);
            if (Inside(in b))
            {
                decalProjector2.transform.SetPositionAndRotation(item.transform.position, item.transform.rotation);
                decalProjector2.material = item.material;
                decalProjector2.endAngleFade = 90f;
                decalProjector2.startAngleFade = 80f;
                items.Add(new Item
                {
                    decal = decalProjector2,
                    mesh = Mesh.Builtin(PrimitiveType.Cube),
                    mat = item.material,
                    m = m,
                    b = b,
                    bone = -1,
                    receive = true,
                    key = -4611686018427387904L,
                    dist = 0f
                });
            }
        }
    }
    foreach (DecalProjector item2 in DecalProjector.all)
    {
        if (item2.isActiveAndEnabled && !(item2.material == null) && !(item2.fadeFactor <= 0f) && (v.mask & (1 << item2.gameObject.layer)) != 0 && !item2.gameObject.editorHidden)
        {
            Bounds b2 = item2.bounds;
            float magnitude = (b2.center - v.eye).magnitude;
            if ((!(item2.drawDistance > 0f) || !(magnitude > item2.drawDistance)) && Inside(in b2))
            {
                items.Add(new Item
                {
                    decal = item2,
                    mesh = Mesh.Builtin(PrimitiveType.Cube),
                    mat = item2.material,
                    m = item2.Room,
                    b = b2,
                    bone = -1,
                    receive = true,
                    key = -4611686018427387904L + item2.sortingOrder,
                    dist = 0f
                });
            }
        }
    }
}
    private static void DrawDecal(in Item it, in View v, in Matrix4x4 vp)
{
    ShaderProgram shaderProgram = DecalP;
    if (!sceneOn || !shaderProgram.Use())
    {
        return;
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
    if (it.mesh.Bind())
    {
        Setup(in it);
        DecalProjector decal = it.decal;
        float num = decal.fadeFactor;
        if (decal.drawDistance > 0f)
        {
            num *= Mathf.Clamp01((decal.drawDistance - (it.b.center - v.eye).magnitude) / Mathf.Max(1e-4f, decal.drawDistance * (1f - decal.fadeScale)));
        }
        float num2 = MathF.Cos(decal.endAngleFade * ((float)Math.PI / 180f));
        GL.Set(shaderProgram["uMode"], 2);
        GL.Set(shaderProgram["uDInv"], vp.inverse);
        GL.Set(shaderProgram["uDW"], it.m.inverse);
        GL.Set(shaderProgram["uDZ"], 11);
        GL.BindTexture(11, sceneZ);
        GL.Set(shaderProgram["uDS"], sceneV);
        GL.Set(shaderProgram["uDF"], new Vector4(num, num2, Mathf.Max(num2 + 0.001f, MathF.Cos(Mathf.Min(decal.startAngleFade, decal.endAngleFade) * ((float)Math.PI / 180f)))));
        Material mat = it.mat;
        GL.Set(shaderProgram["uDST"], new Vector4(mat.tiling.x * decal.uvScale.x, mat.tiling.y * decal.uvScale.y, mat.offset.x + decal.uvBias.x, mat.offset.y + decal.uvBias.y));
        Transform transform = decal.transform;
        GL.Set(shaderProgram["uDX"], transform.right);
        GL.Set(shaderProgram["uDY"], transform.up);
        GL.Set(shaderProgram["uDD"], transform.forward);
        GL.Set(shaderProgram["uBone"], -1);
        GL.Enable(2929, on: false);
        GL.Enable(2884);
        GL.CullFace((it.m.determinant < 0f) ? 1028 : 1029);
        batch.Clear();
        batch.Add(it.m);
        Instances(batch);
        it.mesh.Draw(0, 1);
        GL.Enable(2929);
        stats.batches++;
    }
}
    // --- pictures in front of lamps
    static readonly ShaderProgram putP = new("Cookie", "uniform vec4 uAt; out vec2 v; void main() { vec2 c = vec2(gl_VertexID == 1 || gl_VertexID == 2 || gl_VertexID == 4 ? 1.0 : 0.0, gl_VertexID == 2 || gl_VertexID == 4 || gl_VertexID == 5 ? 1.0 : 0.0); v = c; gl_Position = vec4((uAt.xy + c * uAt.zw) * 2.0 - 1.0, 0.0, 1.0); }", "in vec2 v; out vec4 o; uniform sampler2D uTex; void main() { vec4 t = texture(uTex, v); o = vec4(t.rgb * t.a, 1.0); }"); static int cookies, cookieKey, cookieTex; static readonly Matrix4x4[] ckM = new Matrix4x4[4]; static Vector4 ckI;
    static void Cookies(Light sun) { cookies = 0; Span<int> of = stackalloc int[4]; var use = new Light[4]; void Add(Light l, int i) { if (cookies == 4 || l?.cookie == null) return; use[cookies] = l; ckI[cookies++] = i; } if (sun is not null) Add(sun, -1); for (int i = 0; i < chosen.Count; i++) if (chosen[i].type == LightType.Spot) Add(chosen[i], i); if (cookies == 0) return; var h = new HashCode(); h.Add(GL.epoch); for (int i = 0; i < cookies; i++) { var l = use[i]; h.Add(l.cookie.GetInstanceID()); if (l.cookie is Texture2D t2) h.Add(t2.Version); var inv = Matrix4x4.TRS(l.transform.position, l.transform.rotation, Vector3.one).inverse; ckM[i] = l.type == LightType.Directional ? Matrix4x4.Translate(new(.5f, .5f, 0)) * Matrix4x4.Scale(Vector3.one / Mathf.Max(.01f, l.cookieSize)) * inv : Matrix4x4.Perspective(Mathf.Clamp(l.spotAngle, 1, 178), 1, .05f, 100) * Matrix4x4.Scale(new(1, 1, -1)) * inv; } var t = Target.Get("cookies", 512, 512); cookieTex = t.tex; int k = h.ToHashCode(); if (k == cookieKey || !putP.Use()) return; cookieKey = k; GL.BindFbo(t.fbo); GL.Viewport(0, 0, 512, 512); GL.Enable(GL.SCISSOR, false); GL.Enable(GL.BLEND, false); GL.Enable(GL.DEPTH_TEST, false); GL.Enable(GL.CULL, false); GL.BindVao(emptyVao); GL.Set(putP["uTex"], 0); for (int i = 0; i < cookies; i++) { Texture(0, use[i].cookie, Texture2D.whiteTexture); GL.Set(putP["uAt"], new Vector4((i & 1) * .5f, (i >> 1) * .5f, .5f, .5f)); GL.DrawArrays(GL.TRIANGLES, 0, 6); } }
    static void CookieUniforms(ShaderProgram p) { GL.Set(p["uCkN"], cookies); GL.Set(p["uCk"], 16); GL.BindTexture(16, cookies > 0 ? cookieTex : 0); if (cookies == 0) return; GL.Set(p["uCkI"], ckI); GL.Set(p["uCkM"], ckM); }
}
