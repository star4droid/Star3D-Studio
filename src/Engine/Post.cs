using Star3D.Rendering; using System; using System.Collections.Generic; using System.Diagnostics; using System.Linq;
namespace Star3D;
/// Pictures the effects are drawn into. They are shared, and dropped when nothing used them for a while.
sealed class Target { public int fbo, tex, color, depth, w, h, fmt, samples, epoch; public bool used2; long used; static readonly Dictionary<(string, int, int), Target> pool = new(); static long frame; static int lastEpoch;
    public static Target Get(string name, int w, int h, int fmt = GL.RGBA8, int samples = 1, bool z = false, bool linear = true, bool depthTex = false, bool inside = false) { inside &= samples > 1 && GL.Implicit;
        if (lastEpoch != GL.epoch) { pool.Clear(); lastEpoch = GL.epoch; } if (pool.TryGetValue((name, w, h), out var t) && t.fmt == fmt && t.samples == samples && t.inside == inside) { t.used = frame; return t; } t?.Drop();
        t = new() { inside = inside, w = w, h = h, fmt = fmt, samples = samples, epoch = GL.epoch, used = frame, fbo = GL.NewFbo() }; pool[(name, w, h)] = t; GL.BindFbo(t.fbo);
        if (inside) { t.tex = GL.NewTexture(); GL.BindTexture(0, t.tex); Raw(fmt, w, h); Clamp(linear); GL.MsTexture(GL.COLOR0, t.tex, samples); if (z) { t.depth = GL.NewRbo(); GL.MsRbo(GL.DS_ATT, t.depth, GL.DS, w, h, samples); } if (GL.FboOk()) return t; GL.Error(); t.Drop(); pool.Remove((name, w, h)); GL.NoImplicit(); return Get(name, w, h, fmt, samples, z, linear, depthTex); }
        if (samples > 1) { t.color = GL.NewRbo(); GL.Rbo(GL.COLOR0, t.color, fmt, w, h, samples); } else if (!depthTex) { t.tex = GL.NewTexture(); GL.BindTexture(0, t.tex); Raw(fmt, w, h); Clamp(linear); GL.FboTexture(GL.COLOR0, t.tex); }
        if (depthTex) { t.tex = GL.NewTexture(); GL.BindTexture(0, t.tex); GL.TexRaw(GL.TEX2D, 0, GL.DS, w, h, 0x84F9, 0x84FA); Clamp(false); GL.FboTexture(GL.DS_ATT, t.tex); GL.NoColor(); }
        if (z) { t.depth = GL.NewRbo(); GL.Rbo(GL.DS_ATT, t.depth, GL.DS, w, h, samples); } return t; }
    static void Raw(int fmt, int w, int h) => GL.TexRaw(GL.TEX2D, 0, fmt, w, h, fmt == GL.SLIM ? 0x1907 : GL.RGBA, fmt is GL.RGBA16F or GL.SLIM ? GL.HALF : GL.UBYTE);
    /// Edges are smoothed inside the chip, so the texture can be read as it is.
    public bool inside;
    static void Clamp(bool linear) { GL.TexParam(0x2801, linear ? 0x2601 : 0x2600); GL.TexParam(0x2800, linear ? 0x2601 : 0x2600); GL.TexParam(0x2802, 0x812F); GL.TexParam(0x2803, 0x812F); }
    void Drop() { if (epoch != GL.epoch) return; GL.DelFbo(fbo); if (tex != 0) GL.DelTexture(tex); if (color != 0) GL.DelRbo(color); if (depth != 0) GL.DelRbo(depth); }
    /// Once per picture shown: lets go of what the last sixty did not need.
    public static void Tidy() { GL.Turn(); GL.Sweep(); frame++; if (frame % 30 != 0) return; foreach (var k in pool.Where(p => frame - p.Value.used > 60).Select(p => p.Key).ToArray()) { pool[k].Drop(); pool.Remove(k); } }
}
static class PostProcess {
    const string Vs = "out vec2 v; void main() { vec2 p = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2); v = p; gl_Position = vec4(p * 2.0 - 1.0, 0.0, 1.0); }", H = "in vec2 v; out vec4 o; uniform sampler2D uA; uniform vec2 uPx; ";
    static ShaderProgram P(string n, string fs) => new(n, Vs, H + fs); /* the same, counting with half numbers */ static ShaderProgram Half(string n, string fs) => new(n, Vs, "precision mediump float; " + H.Replace("in vec2", "in highp vec2").Replace("uniform vec2", "uniform highp vec2") + fs);
    static readonly ShaderProgram pre = Half("BloomStart", "uniform vec4 uT; void main() { vec3 c = vec3(0.0); float w = 0.0; for (int i = 0; i < 4; i++) { highp vec2 d = vec2(i & 1, i >> 1) * 2.0 - 1.0; vec3 s = texture(uA, v + d * uPx * 0.5).rgb; s = min(mix(vec3(0.0), s, greaterThanEqual(s, vec3(0.0))), vec3(uT.z)); float k = 1.0 / (1.0 + max(s.r, max(s.g, s.b))); c += s * k; w += k; } c = min(c / max(w, 1e-4), vec3(uT.z)); float b = max(c.r, max(c.g, c.b)), knee = uT.x * 0.5, q = clamp(b - uT.x + knee, 0.0, 2.0 * knee); q = q * q / (4.0 * knee + 1e-4); c *= max(b - uT.x, q) / max(b, 1e-4); o = vec4(max(c, vec3(0.0)), 1.0); }"), down = Half("Down", "void main() { highp vec2 p = uPx * 0.5; o = texture(uA, v) * 0.5 + (texture(uA, v - p * 2.0) + texture(uA, v + p * 2.0) + texture(uA, v + vec2(p.x, -p.y) * 2.0) + texture(uA, v + vec2(-p.x, p.y) * 2.0)) * 0.125; }"), up = Half("Up", "uniform sampler2D uB; uniform float uK; void main() { highp vec2 p = uPx; if (uK < 0.0) { o = mix(texture(uB, v), texture(uA, v), -uK); return; } vec4 s = (texture(uA, v + vec2(-p.x, p.y)) + texture(uA, v + p) + texture(uA, v - p) + texture(uA, v + vec2(p.x, -p.y))) * 0.0625 + (texture(uA, v + vec2(p.x, 0.0)) + texture(uA, v - vec2(p.x, 0.0)) + texture(uA, v + vec2(0.0, p.y)) + texture(uA, v - vec2(0.0, p.y))) * 0.125 + texture(uA, v) * 0.25; o = mix(texture(uB, v), s, uK); }"), ao = P("Occlusion", "uniform highp sampler2D uZ; uniform mat4 uIP; uniform vec4 uO; uniform vec2 uFull; vec3 at(vec2 p) { p = (floor(p / uFull) + 0.5) * uFull; vec4 q = uIP * vec4(vec3(p, texture(uZ, p).r) * 2.0 - 1.0, 1.0); return q.xyz / q.w; } void main() { float z = texture(uZ, v).r; if (z >= 1.0) { o = vec4(1.0); return; } vec3 p = at(v), l = at(v - vec2(uPx.x, 0.0)), r = at(v + vec2(uPx.x, 0.0)), d = at(v - vec2(0.0, uPx.y)), u = at(v + vec2(0.0, uPx.y)); vec3 dx = abs(l.z - p.z) < abs(r.z - p.z) ? p - l : r - p, dy = abs(d.z - p.z) < abs(u.z - p.z) ? p - d : u - p; vec3 n = normalize(cross(dx, dy)); if (dot(n, p) > 0.0 && uO.w < 0.5) n = -n; vec2 pr = vec2(uO.x) * vec2(uO.z * uPx.x / uPx.y, uO.z) / (uO.w > 0.5 ? 1.0 : max(-p.z, 0.05)); pr = min(pr, vec2(0.25)); float a = 6.2832 * fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(0.06711056, 0.00583715)))), s = 0.0; for (int i = 0; i < 12; i++) { float t = (float(i) + 0.5) / 12.0, g = a + float(i) * 2.39996; vec3 q = at(v + vec2(cos(g), sin(g)) * pr * t) - p; float dd = dot(q, q), k = max(0.0, 1.0 - dd / (uO.x * uO.x)); s += max(0.0, dot(q, n) / (sqrt(dd) + 1e-3) - 0.1) * k; } float f = clamp(1.0 - s * uO.y / 12.0 * 3.0, 0.0, 1.0); o = vec4(vec3(f), 1.0); }"), aoBlur = P("OcclusionBlur", "uniform highp sampler2D uZ; uniform mat4 uIP; float d(vec2 p) { vec4 q = uIP * vec4(0.0, 0.0, texture(uZ, p).r * 2.0 - 1.0, 1.0); return -q.z / q.w; } void main() { float c = d(v), s = 0.0, w = 0.0; for (int y = -2; y <= 1; y++) for (int x = -2; x <= 1; x++) { vec2 p = v + (vec2(x, y) + 0.5) * uPx; float k = exp(-abs(d(p) - c) / (0.02 * c + 0.01)) + 1e-4; s += texture(uA, p).r * k; w += k; } o = vec4(vec3(s / w), 1.0); }"), copy = P("Copy", "void main() { o = texture(uA, v); }"), coc = P("Focus", "uniform highp sampler2D uZ; uniform mat4 uIP; uniform vec4 uF; void main() { vec4 q = uIP * vec4(0.0, 0.0, texture(uZ, v).r * 2.0 - 1.0, 1.0); float d = -q.z / q.w; float c = uF.w < 0.0 ? smoothstep(uF.x, uF.y, d) * uF.z : clamp((1.0 - uF.x / max(d, 1e-3)) * uF.y, -uF.z, uF.z); vec3 s = min(texture(uA, v).rgb, vec3(64.0)); o = vec4(s, c); }"), bokeh = P("Bokeh", "uniform vec4 uF, uB; void main() { vec4 c = texture(uA, v); vec3 s = c.rgb; float w = 1.0; float asp = uPx.x / uPx.y; int N = int(uB.w); for (int i = 1; i < N; i++) { float t = sqrt(float(i) / uB.w), g = float(i) * 2.39996; float in_ = 1.0; if (uB.x > 2.0 && uB.y < 1.0) { float sl = 6.2831853 / uB.x, h = mod(g - uB.z, sl) - sl * 0.5; in_ = mix(cos(sl * 0.5) / cos(h), 1.0, uB.y); } vec4 q = texture(uA, v + vec2(cos(g) * asp, sin(g)) * t * in_ * uF.z); float r = q.a > c.a ? min(abs(q.a), max(abs(c.a) * 2.0, 0.0)) : abs(q.a); float k = smoothstep(t * uF.z - uPx.y * 1.5, t * uF.z + uPx.y * 0.5, r); s += q.rgb * k; w += k; } o = vec4(s / w, abs(c.a)); }"), focusMix = P("FocusMix", "uniform sampler2D uB; uniform highp sampler2D uZ; uniform mat4 uIP; uniform vec4 uF; void main() { vec4 q = uIP * vec4(0.0, 0.0, texture(uZ, v).r * 2.0 - 1.0, 1.0); float d = -q.z / q.w; float c = uF.w < 0.0 ? smoothstep(uF.x, uF.y, d) * uF.z : clamp((1.0 - uF.x / max(d, 1e-3)) * uF.y, -uF.z, uF.z); vec4 a = texture(uA, v), b = texture(uB, v); float n = texture(uB, v).a; float k = smoothstep(uPx.y * 0.5, uPx.y * 2.5, max(abs(c), c > 0.0 ? 0.0 : n)); o = vec4(mix(a.rgb, b.rgb, k), a.a); }"), motion = P("Motion", "uniform highp sampler2D uZ; uniform mat4 uRe; uniform vec4 uF; void main() { vec4 q = uRe * vec4(vec3(v, texture(uZ, v).r) * 2.0 - 1.0, 1.0); vec2 d = (v - (q.xy / q.w * 0.5 + 0.5)) * uF.x; float l = length(d); if (q.w <= 0.0) d = vec2(0.0); else if (l > uF.y) d *= uF.y / l; vec4 s = vec4(0.0); int n = int(uF.z); for (int i = 0; i < n; i++) s += texture(uA, v - d * (float(i) / float(n - 1) - 0.5)); o = s / float(n); }"), fxaa = P("Smooth", "float lu(vec3 c) { return dot(c, vec3(0.299, 0.587, 0.114)); } void main() { vec3 m = texture(uA, v).rgb; float a = lu(texture(uA, v + vec2(-1.0, -1.0) * uPx).rgb), b = lu(texture(uA, v + vec2(1.0, -1.0) * uPx).rgb), c = lu(texture(uA, v + vec2(-1.0, 1.0) * uPx).rgb), d = lu(texture(uA, v + uPx).rgb), e = lu(m); float lo = min(e, min(min(a, b), min(c, d))), hi = max(e, max(max(a, b), max(c, d))); if (hi - lo < max(0.0312, hi * 0.125)) { o = vec4(m, texture(uA, v).a); return; } vec2 g = vec2((c + d) - (a + b), (a + c) - (b + d)); float r = max((a + b + c + d) * 0.03125, 0.0078125), k = 1.0 / (min(abs(g.x), abs(g.y)) + r); g = clamp(g * k, vec2(-8.0), vec2(8.0)) * uPx; vec3 x = 0.5 * (texture(uA, v + g * (1.0 / 3.0 - 0.5)).rgb + texture(uA, v + g * (2.0 / 3.0 - 0.5)).rgb), y = x * 0.5 + 0.25 * (texture(uA, v - g * 0.5).rgb + texture(uA, v + g * 0.5).rgb); float l = lu(y); o = vec4(l < lo || l > hi ? x : y, texture(uA, v).a); }"), lut = P("Grading", """
            uniform vec4 uG, uSh, uMi, uHi, uRa, uLi, uGa, uGn, uSs, uSl, uFi; uniform vec3 uWb, uCr, uCg, uCb; uniform sampler2D uCurve; uniform int uTone, uUse; uniform vec2 uAgx;
            vec3 agx(vec3 c) { c = 0.18 * pow(max(c, vec3(1e-9)) / uAgx.y, vec3(uAgx.x / 1.193)); c = mat3(0.842479062253094, 0.0423282422610123, 0.0423756549057051, 0.0784335999999992, 0.878468636469772, 0.0784336, 0.0792237451477643, 0.0791661274605434, 0.879142973793104) * c; vec3 x = clamp((log2(max(c, vec3(1e-10))) + 12.47393) / 16.5, 0.0, 1.0), y = x * x, z = y * y; c = 15.5 * z * y - 40.14 * z * x + 31.96 * z - 6.868 * y * x + 0.4298 * y + 0.1191 * x - 0.00232; c = mat3(1.19687900512017, -0.0528968517574562, -0.0529716355144438, -0.0980208811401368, 1.15190312990417, -0.0980434501171241, -0.0990297440797205, -0.0989611768448433, 1.15107367264116) * c; return pow(clamp(c, 0.0, 1.0), vec3(2.2)); }
            float L(vec3 c) { return dot(c, vec3(0.2126, 0.7152, 0.0722)); }
            vec3 hsv(vec3 c) { vec4 p = mix(vec4(c.bg, -1.0, 2.0 / 3.0), vec4(c.gb, 0.0, -1.0 / 3.0), step(c.b, c.g)), q = mix(vec4(p.xyw, c.r), vec4(c.r, p.yzx), step(p.x, c.r)); float d = q.x - min(q.w, q.y); return vec3(abs(q.z + (q.w - q.y) / (6.0 * d + 1e-6)), d / (q.x + 1e-6), q.x); }
            vec3 rgb(vec3 c) { return c.z * mix(vec3(1.0), clamp(abs(fract(c.x + vec3(1.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0) - 1.0, 0.0, 1.0), c.y); }
            vec3 soft(vec3 a, vec3 b) { return mix(2.0 * a * b + a * a * (1.0 - 2.0 * b), sqrt(a) * (2.0 * b - 1.0) + 2.0 * a * (1.0 - b), step(vec3(0.5), b)); }
            vec3 neutral(vec3 x) { const float a = 0.2, b = 0.29, c = 0.24, d = 0.272, e = 0.02, f = 0.3; vec3 k = 1.0 / (((5.3 * (a * 5.3 + c * b) + d * e) / (5.3 * (a * 5.3 + b) + d * f)) - e / f) * vec3(1.0); x *= k; return clamp((((x * (a * x + c * b) + d * e) / (x * (a * x + b) + d * f)) - e / f) * k, 0.0, 1.0); }
            void main() { float bl = floor(v.x * 32.0); vec3 c = vec3((v.x * 32.0 - bl) * 32.0 - 0.5, v.y * 32.0 - 0.5, bl) / 31.0; c = exp2(c * 16.0 - 10.0) - 0.0009765625; c = max(c, vec3(0.0)) * uG.x;
              if ((uUse & 1) != 0) { vec3 l = mat3(0.390405, 0.0708416, 0.0231082, 0.549941, 0.963172, 0.128021, 0.00892632, 0.00135775, 0.936245) * c; l *= uWb; c = mat3(2.85847, -0.210182, -0.0418120, -1.62879, 1.15820, -0.118169, -0.0248910, 0.000324281, 1.06867) * l; }
              if ((uUse & 2) != 0) { vec3 g = log2(max(c, vec3(1e-5)) / 0.18); c = exp2(g * uG.y) * 0.18; c *= uFi.rgb; }
              c = max(c, vec3(0.0)); if ((uUse & 4) != 0) { vec3 g = pow(c, vec3(1.0 / 2.2)); float l = clamp(L(clamp(g, 0.0, 1.0)) + uSs.w, 0.0, 1.0); g = soft(g, mix(vec3(0.5), uSs.rgb, 1.0 - l)); g = soft(g, mix(vec3(0.5), uSl.rgb, l)); c = pow(max(g, vec3(0.0)), vec3(2.2)); }
              if ((uUse & 8) != 0) c = max(vec3(dot(c, uCr), dot(c, uCg), dot(c, uCb)), vec3(0.0));
              if ((uUse & 16) != 0) { float l = L(c), s = 1.0 - smoothstep(uRa.x, uRa.y, l), h = smoothstep(uRa.z, uRa.w, l); c = c * uSh.rgb * s + c * uMi.rgb * (1.0 - s - h) + c * uHi.rgb * h; }
              if ((uUse & 32) != 0) { c = c * uGn.rgb + uLi.rgb; c = sign(c) * pow(abs(c), uGa.rgb); c = max(c, vec3(0.0)); }
              if ((uUse & 2) != 0) { vec3 h = hsv(c); h.x = fract(h.x + uG.z); c = rgb(h); float l = L(c); c = max(vec3(l) + (c - l) * uG.w, vec3(0.0)); }
              if (uTone == 2) c = clamp((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14), 0.0, 1.0); else if (uTone == 1) c = neutral(c); else if (uTone == 3) c = agx(c); else c = clamp(c, 0.0, 1.0);
              c = mix(c * 12.92, 1.055 * pow(max(c, vec3(1e-5)), vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c));
              if ((uUse & 64) != 0) { vec3 q = c * (255.0 / 256.0) + 0.5 / 256.0; c = vec3(texture(uCurve, vec2(q.r, 0.25)).a, texture(uCurve, vec2(q.g, 0.25)).a, texture(uCurve, vec2(q.b, 0.25)).a); q = c * (255.0 / 256.0) + 0.5 / 256.0; c = vec3(texture(uCurve, vec2(q.r, 0.25)).r, texture(uCurve, vec2(q.g, 0.25)).g, texture(uCurve, vec2(q.b, 0.25)).b); if ((uUse & 128) != 0) { vec3 h = hsv(c); float l = clamp(L(c), 0.0, 1.0); vec4 a = texture(uCurve, vec2(h.x * 0.99609 + 0.00195, 0.75)); float k = a.g * 2.0 * texture(uCurve, vec2(clamp(h.y, 0.0, 1.0) * 0.99609 + 0.00195, 0.75)).b * 2.0 * texture(uCurve, vec2(l * 0.99609 + 0.00195, 0.75)).a * 2.0; h.x = fract(h.x + a.r - 0.5 + 1.0); c = rgb(h); l = L(c); c = clamp(vec3(l) + (c - l) * k, 0.0, 1.0); } }
              o = vec4(c, 1.0); }
            """);
    static int vao, vaoEpoch, lutEpoch, lutHash, curveTex; static readonly Dictionary<Camera, Matrix4x4> before = new();
    static void To(Target t) { GL.BindFbo(t.fbo); GL.Viewport(0, 0, t.w, t.h); } static void Draw() => GL.DrawArrays(GL.TRIANGLES, 0, 3); static void In(ShaderProgram p, string n, int unit, int tex) { GL.BindTexture(unit, tex); GL.Set(p[n], unit); }
    static bool Run(ShaderProgram p, Target to, int a, float px, float py) { if (!p.Use()) return false; To(to); In(p, "uA", 0, a); GL.Set(p["uPx"], new Vector2(px, py)); return true; }
    static Vector3 V(Color c) => new(c.r, c.g, c.b);
    /// Draws the finished picture into a framebuffer. With depth on, what is drawn there afterwards still hides behind the scene.
    public static void Run(VolumeProfile p, Target hdr, Target z, Camera cam, in RenderPipeline.View v, float exposure, int fbo, int x, int y, int w, int h, bool keepDepth, bool smooth)
{
    if (vaoEpoch != GL.epoch)
    {
        vaoEpoch = GL.epoch;
        vao = GL.NewVao();
        lutHash = 0;
        lutEpoch = 0;
    }
    GL.BindVao(vao);
    GL.Enable(3042, on: false);
    GL.Enable(2929, on: false);
    GL.DepthMask(on: false);
    GL.Enable(2884, on: false);
    GL.Enable(3089, on: false);
    Matrix4x4 m = v.proj.inverse;
    int fmt = hdr.fmt;
    float num = 1f / (float)w;
    float num2 = 1f / (float)h;
    Target target = hdr;
    AmbientOcclusion ambientOcclusion = p.ambientOcclusion;
    if (ambientOcclusion != null && ambientOcclusion.active && ambientOcclusion.intensity > 0f && z != null)
    {
        int num3 = Math.Max(1, w / 2);
        int num4 = Math.Max(1, h / 2);
        Target target2 = Target.Get("ao", num3, num4);
        Target target3 = Target.Get("ao2", num3, num4);
        if (Run(ao, target2, 0, 1f / (float)num3, 1f / (float)num4))
        {
            In(ao, "uZ", 1, z.tex);
            GL.Set(ao["uIP"], in m);
            GL.Set(ao["uFull"], new Vector2(num, num2));
            GL.Set(ao["uO"], new Vector4(ambientOcclusion.radius, ambientOcclusion.intensity, v.proj.m11 * 0.5f, v.ortho ? 1 : 0));
            Draw();
            if (Run(aoBlur, target3, target2.tex, 1f / (float)num3, 1f / (float)num4))
            {
                In(aoBlur, "uZ", 1, z.tex);
                GL.Set(aoBlur["uIP"], in m);
                Draw();
                if (Run(copy, hdr, target3.tex, num, num2))
                {
                    GL.Enable(3042);
                    GL.BlendMultiply();
                    Draw();
                    GL.Enable(3042, on: false);
                }
            }
        }
    }
    DepthOfField depthOfField = p.depthOfField;
    if (depthOfField != null && depthOfField.active && depthOfField.mode != DepthOfFieldMode.Off && (depthOfField.maxRadius > 0f || depthOfField.mode == DepthOfFieldMode.Gaussian) && z != null && !v.ortho)
    {
        int num5 = Math.Max(1, w / 2);
        int num6 = Math.Max(1, h / 2);
        float num7 = depthOfField.focalLength / 1000f;
        float num8 = Mathf.Max(depthOfField.focusDistance, num7 + 0.01f);
        float y2 = num7 * num7 / (depthOfField.aperture * Mathf.Max(num8 - num7, 0.001f)) / 0.024f;
        Vector4 v2 = new Vector4(num8, y2, depthOfField.maxRadius / 1000f);
        bool gauss = depthOfField.mode == DepthOfFieldMode.Gaussian;
        if (gauss) v2 = new Vector4(depthOfField.gaussianStart, Mathf.Max(depthOfField.gaussianStart + .01f, depthOfField.gaussianEnd), depthOfField.gaussianMaxRadius * .008f, -1f);
        Vector4 blades = new Vector4(gauss ? 0 : depthOfField.bladeCount, gauss ? 1f : depthOfField.bladeCurvature, depthOfField.bladeRotation * Mathf.Deg2Rad, gauss && !depthOfField.highQualitySampling ? 20 : 40);
        Target target4 = Target.Get("coc", num5, num6, fmt);
        Target target5 = Target.Get("bokeh", num5, num6, fmt);
        Target target6 = Target.Get("focus", w, h, fmt);
        if (Run(coc, target4, target.tex, 1f / (float)num5, 1f / (float)num6))
        {
            In(coc, "uZ", 1, z.tex);
            GL.Set(coc["uIP"], in m);
            GL.Set(coc["uF"], v2);
            Draw();
            if (Run(bokeh, target5, target4.tex, 1f / (float)num5, 1f / (float)num6))
            {
                GL.Set(bokeh["uF"], v2);
                GL.Set(bokeh["uB"], blades);
                Draw();
                Target soft = Target.Get("bokeh2", num5, num6, fmt);
                if (Run(tent, soft, target5.tex, 1f / (float)num5, 1f / (float)num6)) { Draw(); target5 = soft; }
                if (Run(focusMix, target6, target.tex, num, num2))
                {
                    In(focusMix, "uB", 2, target5.tex);
                    In(focusMix, "uZ", 1, z.tex);
                    GL.Set(focusMix["uIP"], in m);
                    GL.Set(focusMix["uF"], v2);
                    Draw();
                    target = target6;
                }
            }
        }
    }
    Matrix4x4 value = v.proj * v.view;
    Camera cam2 = v.cam;
    if ((object)cam2 != null && cam2.antialiasing == AntialiasingMode.TemporalAntiAliasing && z != null)
    {
        string text = "taa" + cam2.GetInstanceID();
        Target target7 = Target.Get(text + "a", w, h, fmt);
        Target target8 = Target.Get(text + "b", w, h, fmt);
        bool flag = (v.frame & 1) != 0;
        Target target9 = (flag ? target7 : target8);
        Target target10 = (flag ? target8 : target7);
        bool flag2 = steady.TryGetValue(cam2, out (Matrix4x4, int, int, int) value2) && value2.Item2 == w && value2.Item3 == h && value2.Item4 == v.frame - 1;
        if (Run(gather, target9, target.tex, num, num2))
        {
            In(gather, "uB", 2, target10.tex);
            In(gather, "uZ", 1, z.tex);
            int l = gather["uRe"];
            Matrix4x4 matrix4x;
            if (flag2)
            {
                (matrix4x, _, _, _) = value2;
            }
            else
            {
                matrix4x = v.still * v.view;
            }
            Matrix4x4 a = matrix4x;
            GL.Set(l, a * (v.still * v.view).inverse);
            GL.Set(gather["uF"], new Vector4(0f - v.shift.x, 0f - v.shift.y, flag2 ? 0.1f : 1f));
            Draw();
            steady[cam2] = (v.still * v.view, w, h, v.frame);
            if (steady.Count > 16)
            {
                Camera[] array = steady.Keys.Where((Camera c) => c.destroyed).ToArray();
                foreach (Camera key in array)
                {
                    steady.Remove(key);
                }
            }
            Target target11 = Target.Get("steady", w, h, fmt);
            if (Run(spread, target11, target9.tex, num, num2))
            {
                GL.Set(spread["uK"], 0.25f);
                Draw();
                target = target11;
            }
        }
    }
    MotionBlur motionBlur = p.motionBlur;
    if (motionBlur != null && motionBlur.active && motionBlur.intensity > 0f && z != null && (object)cam != null)
    {
        if (before.TryGetValue(cam, out var value3))
        {
            Target target12 = Target.Get("motion", w, h, fmt);
            if (Run(motion, target12, target.tex, num, num2))
            {
                In(motion, "uZ", 1, z.tex);
                GL.Set(motion["uRe"], value3 * value.inverse);
                GL.Set(motion["uF"], new Vector4(motionBlur.intensity, motionBlur.clamp, motionBlur.quality switch { MotionBlurQuality.High => 16, MotionBlurQuality.Medium => 12, _ => 8 }));
                Draw();
                target = target12;
            }
        }
        before[cam] = value;
        if (before.Count > 16)
        {
            Camera[] array = before.Keys.Where((Camera c) => c.destroyed).ToArray();
            foreach (Camera key2 in array)
            {
                before.Remove(key2);
            }
        }
    }
    int num10 = v.back.a < 1 && v.clear == CameraClearFlags.SolidColor && v.cam?.targetTexture is not null ? 0x100 : 0; /* a picture that others lie behind keeps what is clear in it */
    Target target13 = null;
    Bloom bloom = p.bloom;
    if (bloom != null && bloom.active && bloom.intensity > 0f)
    {
        int less = bloom.downscale == BloomDownscaleMode.Quarter ? 4 : 2;
        int num11 = Math.Max(2, w / less);
        int num12 = Math.Max(2, h / less);
        int num13 = Mathf.Clamp((int)MathF.Log2(Math.Max(num11, num12)) - 2, 1, Mathf.Clamp(bloom.maxIterations, 2, 8));
        Target[] array2 = new Target[num13];
        for (int num14 = 0; num14 < num13; num14++)
        {
            array2[num14] = Target.Get("bloom" + num14, Math.Max(1, num11 >> num14), Math.Max(1, num12 >> num14), fmt);
            Target target14 = ((num14 == 0) ? target : array2[num14 - 1]);
            if (!Run((num14 == 0) ? pre : down, array2[num14], target14.tex, 1f / (float)target14.w, 1f / (float)target14.h))
            {
                break;
            }
            if (num14 == 0)
            {
                GL.Set(pre["uT"], new Vector4(new Color(bloom.threshold, 0f, 0f).linear.r, 0f, bloom.clamp));
            }
            Draw();
        }
        target13 = array2[num13 - 1];
        for (int num15 = num13 - 2; num15 >= 0; num15--)
        {
            Target target15 = Target.Get("glow" + num15, array2[num15].w, array2[num15].h, fmt);
            if (!Run(up, target15, target13.tex, 1f / (float)target13.w, 1f / (float)target13.h))
            {
                break;
            }
            In(up, "uB", 1, array2[num15].tex);
            GL.Set(up["uK"], Mathf.Lerp(0.05f, 0.95f, bloom.scatter) * (bloom.highQualityFiltering ? 1 : -1));
            Draw();
            target13 = target15;
        }
        num10 |= 4;
    }
    Target target16 = Grade(p, exposure);
    Target target17 = (smooth ? Target.Get("ldr", w, h) : null);
    int begun = num10; again: ShaderProgram final = finalAll.With("uUse", finalUse); num10 = begun;
    if (!final.Use())
    {
        return;
    }
    if (smooth)
    {
        To(target17);
    }
    else
    {
        GL.BindFbo(fbo);
        GL.Viewport(x, y, w, h);
    }
    Texture2D.whiteTexture.Handle();
    ColorLookup colorLookup = p.colorLookup;
    int tex = ((colorLookup != null && colorLookup.active && colorLookup.picture != null) ? colorLookup.picture.Handle() : 0);
    In(final, "uA", 0, target.tex);
    In(final, "uLut", 1, target16.tex);
    In(final, "uBloom", 2, target13?.tex ?? Texture2D.whiteTexture.Handle());
    In(final, "uZ", 3, z?.tex ?? Texture2D.whiteTexture.Handle());
    if (num10 != 0)
    {
        Color linear = p.bloom.tint.linear;
        bool dust = p.bloom.dirt != null && p.bloom.dirtIntensity > 0f;
        var glow = new Vector4(linear.r, linear.g, linear.b) * p.bloom.intensity;
        glow.w = dust ? p.bloom.dirtIntensity : 0f;
        GL.Set(final["uBl"], glow);
        if (dust) In(final, "uDirt", 5, p.bloom.dirt.Handle());
    }
    Vignette vignette = p.vignette;
    if (vignette != null && vignette.active && vignette.intensity > 0f)
    {
        num10 |= 8;
        GL.Set(final["uVi"], new Vector4(vignette.intensity * 3f, vignette.smoothness * 5f, vignette.rounded ? ((float)w / (float)h) : 1f));
        GL.Set(final["uVc"], vignette.color.linear);
        GL.Set(final["uVo"], new Vector4(vignette.center.x, vignette.center.y, 0f));
    }
    LensDistortion lensDistortion = p.lensDistortion;
    if (lensDistortion != null && lensDistortion.active && MathF.Abs(lensDistortion.intensity) > 0.001f)
    {
        num10 |= 1;
        float b = 1.6f * Mathf.Max(MathF.Abs(lensDistortion.intensity * 100f), 1f);
        float num16 = (float)Math.PI / 180f * Mathf.Min(160f, b);
        GL.Set(final["uDi"], new Vector4(lensDistortion.xMultiplier, lensDistortion.yMultiplier, 1f / lensDistortion.scale, (lensDistortion.intensity >= 0f) ? num16 : (0f - num16)));
        GL.Set(final["uDc"], lensDistortion.center);
    }
    ChromaticAberration chromaticAberration = p.chromaticAberration;
    float num17 = ((chromaticAberration != null && chromaticAberration.active) ? (chromaticAberration.intensity * 0.05f) : 0f);
    if (num17 > 0f)
    {
        num10 |= 2;
    }
    FilmGrain filmGrain = p.filmGrain;
    if (filmGrain != null && filmGrain.active && filmGrain.intensity > 0f)
    {
        num10 |= 0x10;
    }
    if (filmGrain != null) { bool gt = filmGrain.type == FilmGrainLookup.Custom && filmGrain.picture != null; GL.Set(final["uGs"], new Vector4(filmGrain.type switch { FilmGrainLookup.Thin1 => 1f, FilmGrainLookup.Thin2 => 1.3f, FilmGrainLookup.Large01 => 3.2f, FilmGrainLookup.Large02 => 4f, FilmGrainLookup.Custom => 1f, _ => 1.6f + .2f * ((int)filmGrain.type - 2) } * h / 1080f, gt ? 1 : 0, gt ? (float)w / filmGrain.picture.width : 0, gt ? (float)h / filmGrain.picture.height : 0)); if (gt && (num10 & 0x10) != 0) In(final, "uGrT", 6, filmGrain.picture.Handle()); }
    GL.Set(final["uGr"], new Vector4(filmGrain.intensity * 0.3f, filmGrain.response, num17 * 3f, Stopwatch.GetTimestamp() / 100000 % 997));
    if (keepDepth && z != null && !smooth)
    {
        num10 |= 0x20;
    }
    PaniniProjection paniniProjection = p.paniniProjection;
    float d;
    float D;
    if (paniniProjection != null && paniniProjection.active && paniniProjection.distance > 0f && !v.ortho)
    {
        num10 |= 0x40;
        float y3 = 1f / v.proj.m11;
        float num18 = 1f / v.proj.m00;
        d = paniniProjection.distance;
        D = 1f + d;
        float b2 = Mathf.Min(Edge(num18, side: true) / num18, 1f);
        GL.Set(final["uPa"], new Vector4(num18, y3, d, Mathf.Lerp(1f, b2, paniniProjection.cropToFit)));
    }
    ColorLookup colorLookup2 = p.colorLookup;
    if (colorLookup2 != null && colorLookup2.active && colorLookup2.contribution > 0f && colorLookup2.picture != null && colorLookup2.picture.height > 1)
    {
        num10 |= 0x80;
        In(final, "uLook", 4, tex);
        GL.Set(final["uLk"], new Vector4(colorLookup2.picture.height, colorLookup2.contribution, 0f));
    }
    if (num10 != finalUse) { finalUse = num10; goto again; }
    if ((num10 & 0x20) != 0)
    {
        GL.Enable(2929);
        GL.DepthFunc(519);
        GL.DepthMask(on: true);
    }
    Draw();
    if ((num10 & 0x20) != 0)
    {
        GL.DepthFunc(515);
        GL.DepthMask(on: false);
        GL.Enable(2929, on: false);
    }
    if (smooth)
    {
        Camera cam3 = v.cam;
        if ((object)cam3 != null && cam3.antialiasing == AntialiasingMode.SubpixelMorphologicalAntiAliasing)
        {
            Target target18 = Target.Get("edges", w, h);
            Target target19 = Target.Get("stairs", w, h, 32856, 1, z: false, linear: false);
            if (Run(edges, target18, target17.tex, num, num2))
            {
                Draw();
                if (Run(weigh, target19, target18.tex, num, num2))
                {
                    Draw();
                    if (fill.Use())
                    {
                        GL.BindFbo(fbo);
                        GL.Viewport(x, y, w, h);
                        In(fill, "uA", 0, target17.tex);
                        In(fill, "uB", 1, target19.tex);
                        GL.Set(fill["uPx"], new Vector2(num, num2));
                        Draw();
                    }
                }
            }
            goto IL_1201;
        }
    }
    if (smooth && fxaa.Use())
    {
        GL.BindFbo(fbo);
        GL.Viewport(x, y, w, h);
        In(fxaa, "uA", 0, target17.tex);
        GL.Set(fxaa["uPx"], new Vector2(num, num2));
        Draw();
    }
    goto IL_1201;
    IL_1201:
    for (int num19 = 6; num19 >= 0; num19--)
    {
        GL.BindTexture(num19, 0);
    }
    float Edge(float num21, bool side)
    {
        float num20 = MathF.Sqrt(1f + num21 * num21);
        float num22 = 1f / num20;
        float num23 = D / (num22 + d);
        if (!side)
        {
            return num23;
        }
        return num21 * num22 * num23;
    }
}
    static Target Grade(VolumeProfile p, float exposure) {
        var t = Target.Get("lut", 1024, 32); var ca = p.colorAdjustments; var wb = p.whiteBalance; var lg = p.liftGammaGain; var sm = p.shadowsMidtonesHighlights; var st = p.splitToning; var cm = p.channelMixer; var cc = p.colorCurves; var tm = p.tonemapping;
        var hc = new HashCode(); hc.Add(exposure); foreach (var c in new VolumeComponent[] { ca, wb, lg, sm, st, cm, cc, tm }) { hc.Add(c.active); if (c.active) foreach (var f in Field.Of(c.GetType())) if (f.Read(c) is AnimationCurve q) { for (int i = 0; i <= 16; i++) hc.Add(q.Evaluate(i / 16f)); } else hc.Add(f.Read(c)); } hc.Add(RenderPipeline.unfilmed); int hash = hc.ToHashCode() | 1; if (hash == lutHash && lutEpoch == t.epoch && t.used2) return t; lutHash = hash; lutEpoch = t.epoch; t.used2 = true;
        if (!lut.Use()) return t; int use = (wb.active ? 1 : 0) | (ca.active ? 2 : 0) | (st.active ? 4 : 0) | (cm.active ? 8 : 0) | (sm.active ? 16 : 0) | (lg.active ? 32 : 0) | (cc.active ? 64 : 0) | (cc.active && new[] { cc.hueVsHue, cc.hueVsSat, cc.satVsSat, cc.lumVsSat }.Any(q => q.keys.Any(z => Math.Abs(z.value - .5f) > .002f)) ? 128 : 0); To(t); float ex = exposure * (ca.active ? MathF.Pow(2, ca.postExposure) : 1);
        GL.Set(lut["uG"], new Vector4(ex, 1 + ca.contrast / 100, ca.hueShift / 360, 1 + ca.saturation / 100)); GL.Set(lut["uFi"], ca.colorFilter.linear); GL.Set(lut["uWb"], Balance(wb.temperature, wb.tint)); Vector4 S(Vector4 q, float k) { var c = new Color(q.x, q.y, q.z).linear; float a = q.w * k; return new(Mathf.Max(0, c.r + a), Mathf.Max(0, c.g + a), Mathf.Max(0, c.b + a), 0); } GL.Set(lut["uSh"], S(sm.shadows, sm.shadows.w < 0 ? 1 : 4)); GL.Set(lut["uMi"], S(sm.midtones, sm.midtones.w < 0 ? 1 : 4)); GL.Set(lut["uHi"], S(sm.highlights, sm.highlights.w < 0 ? 1 : 4)); GL.Set(lut["uRa"], new Vector4(sm.shadowsStart, sm.shadowsEnd, sm.highlightsStart, sm.highlightsEnd));
        Vector3 Off(Vector4 q, float k) { var c = V(new Color(q.x, q.y, q.z).linear) * k; float l = c.x * .2126f + c.y * .7152f + c.z * .0722f; return new(c.x - l + q.w, c.y - l + q.w, c.z - l + q.w); } var li = Off(lg.lift, .15f); var ga = Off(lg.gamma, .8f); var gn = Off(lg.gain, .8f); GL.Set(lut["uLi"], new Vector4(li.x, li.y, li.z, 0)); GL.Set(lut["uGa"], new Vector4(1 / Mathf.Max(1 + ga.x, .001f), 1 / Mathf.Max(1 + ga.y, .001f), 1 / Mathf.Max(1 + ga.z, .001f), 0)); GL.Set(lut["uGn"], new Vector4(1 + gn.x, 1 + gn.y, 1 + gn.z, 0));
        GL.Set(lut["uSs"], new Vector4(st.shadows.r, st.shadows.g, st.shadows.b, st.balance / 100)); GL.Set(lut["uSl"], new Vector4(st.highlights.r, st.highlights.g, st.highlights.b, 0)); GL.Set(lut["uCr"], cm.redOut / 100); GL.Set(lut["uCg"], cm.greenOut / 100); GL.Set(lut["uCb"], cm.blueOut / 100); GL.Set(lut["uAgx"], new Vector2(tm.agxContrast, tm.agxMidGrey)); GL.Set(lut["uTone"], tm.active ? (int)tm.mode : RenderPipeline.unfilmed ? 0 : 2); GL.Set(lut["uUse"], use);
        if (cc.active) { var d = new byte[2048]; for (int i = 0; i < 256; i++) { byte B(AnimationCurve c) => (byte)(Mathf.Clamp01(c.Evaluate(i / 255f)) * 255 + .5f); d[i * 4] = B(cc.red); d[i * 4 + 1] = B(cc.green); d[i * 4 + 2] = B(cc.blue); d[i * 4 + 3] = B(cc.master); d[1024 + i * 4] = B(cc.hueVsHue); d[1025 + i * 4] = B(cc.hueVsSat); d[1026 + i * 4] = B(cc.satVsSat); d[1027 + i * 4] = B(cc.lumVsSat); } curveTex = new Texture2D(256, 2, d, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }.Handle(); In(lut, "uCurve", 1, curveTex); }
        Draw(); if (cc.active) GL.DelTexture(curveTex); return t; }
    static Vector3 Balance(float temperature, float tint) { float a = temperature / 65, b = tint / 65, x = .31271f - a * (a < 0 ? .1f : .05f), y = 2.87f * x - 3 * x * x - .27509507f + b * .05f; float X = x / y, Z = (1 - x - y) / y; float L = .7328f * X + .4296f - .1624f * Z, M = -.7036f * X + 1.6975f + .0061f * Z, S = .003f * X + .0136f + .9834f * Z; return new(.949237f / L, 1.03542f / M, 1.08728f / S); }

    private static readonly ShaderProgram tent = P("Tent", "void main() { vec4 c = texture(uA, v); vec2 p = uPx * 1.2; o = vec4((texture(uA, v + p).rgb + texture(uA, v - p).rgb + texture(uA, v + vec2(p.x, -p.y)).rgb + texture(uA, v + vec2(-p.x, p.y)).rgb) * 0.25, c.a); }");

    private static readonly ShaderProgram edges = P("Edges", "float lu(vec2 p) { return dot(texture(uA, p).rgb, vec3(0.299, 0.587, 0.114)); } void main() { float m = lu(v), l = lu(v - vec2(uPx.x, 0.0)), t = lu(v + vec2(0.0, uPx.y)), r = lu(v + vec2(uPx.x, 0.0)), b = lu(v - vec2(0.0, uPx.y)), ll = lu(v - vec2(2.0 * uPx.x, 0.0)), tt = lu(v + vec2(0.0, 2.0 * uPx.y)); vec2 d = abs(vec2(m - l, m - t)); vec2 e = step(vec2(0.07), d); float big = max(max(max(d.x, d.y), max(abs(m - r), abs(m - b))), max(abs(l - ll), abs(t - tt))); e *= step(vec2(0.5 * big), d); o = vec4(e, 0.0, 1.0); }");

    private static readonly ShaderProgram weigh = P("Stairs", "const int N = 24; vec2 E(vec2 c, float x, float y) { return texture(uA, c + vec2(x, y) * uPx).rg; }\nfloat at(float t, float L, float a, float b) { float m = L * 0.5; if (a != 0.0 && b != 0.0 && sign(a) != sign(b)) return mix(a, b, t / L); return t < m ? a * (1.0 - t / m) : b * (t / m - 1.0); }\nfloat cover(float p, float L, float a, float b) { return 0.25 * at(p + 0.125, L, a, b) + 0.25 * at(p + 0.375, L, a, b) + 0.25 * at(p + 0.625, L, a, b) + 0.25 * at(p + 0.875, L, a, b); }\nfloat end(float up, float dn) { return up > 0.5 && dn > 0.5 ? 0.0 : up > 0.5 ? 0.5 : dn > 0.5 ? -0.5 : 0.0; }\nvoid main() { vec2 e = texture(uA, v).rg; vec4 w = vec4(0.0);\n  if (e.g > 0.5) { float d1 = 0.0, d2 = 0.0, a = 0.0, b = 0.0; for (int i = 0; i < N; i++) { float x = -float(i); float u = E(v, x, 1.0).r, d = E(v, x, 0.0).r; d1 = float(i); if (u > 0.5 || d > 0.5) { a = end(u, d); break; } if (E(v, x - 1.0, 0.0).g < 0.5) break; } for (int i = 0; i < N; i++) { float x = float(i) + 1.0; float u = E(v, x, 1.0).r, d = E(v, x, 0.0).r; d2 = float(i); if (u > 0.5 || d > 0.5) { b = end(u, d); break; } if (E(v, x, 0.0).g < 0.5) break; } float c = cover(d1, d1 + d2 + 1.0, a, b); w.r = max(-c, 0.0); w.g = max(c, 0.0); }\n  if (e.r > 0.5) { float d1 = 0.0, d2 = 0.0, a = 0.0, b = 0.0; for (int i = 0; i < N; i++) { float y = -float(i) - 1.0; float u = E(v, -1.0, y).g, d = E(v, 0.0, y).g; d1 = float(i); if (u > 0.5 || d > 0.5) { a = end(u, d); break; } if (E(v, 0.0, y).r < 0.5) break; } for (int i = 0; i < N; i++) { float y = float(i); float u = E(v, -1.0, y).g, d = E(v, 0.0, y).g; d2 = float(i); if (u > 0.5 || d > 0.5) { b = end(u, d); break; } if (E(v, 0.0, y + 1.0).r < 0.5) break; } float c = cover(d1, d1 + d2 + 1.0, a, b); w.b = max(-c, 0.0); w.a = max(c, 0.0); }\n  o = w; }");

    private static readonly ShaderProgram fill = P("Fill", "uniform sampler2D uB; void main() { vec4 c = texture(uB, v); float t = c.r, l = c.b, b = texture(uB, v - vec2(0.0, uPx.y)).g, r = texture(uB, v + vec2(uPx.x, 0.0)).a; vec3 m = texture(uA, v).rgb; if (t + b + l + r < 1e-3) { o = vec4(m, 1.0); return; } if (max(t, b) >= max(l, r)) m = m * (1.0 - t - b) + texture(uA, v + vec2(0.0, uPx.y)).rgb * t + texture(uA, v - vec2(0.0, uPx.y)).rgb * b; else m = m * (1.0 - l - r) + texture(uA, v - vec2(uPx.x, 0.0)).rgb * l + texture(uA, v + vec2(uPx.x, 0.0)).rgb * r; o = vec4(m, texture(uA, v).a); }");

    private static readonly ShaderProgram gather = P("Gather", "uniform sampler2D uB; uniform highp sampler2D uZ; uniform mat4 uRe; uniform vec4 uF; vec3 q(vec3 c) { c = min(mix(vec3(0.0), c, greaterThanEqual(c, vec3(0.0))), vec3(65000.0)); return c / (1.0 + max(c.r, max(c.g, c.b))); } void main() { vec3 m = q(texture(uA, v - uF.xy).rgb), lo = m, hi = m, s = m, s2 = m * m; float near = 1.0; vec2 np = v; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 p = v + vec2(x, y) * uPx; float z = texture(uZ, p).r; if (z < near) { near = z; np = p; } if (x == 0 && y == 0) continue; vec3 c = q(texture(uA, p - uF.xy).rgb); lo = min(lo, c); hi = max(hi, c); s += c; s2 += c * c; } vec3 av = s / 9.0, sd = sqrt(max(s2 / 9.0 - av * av, vec3(0.0))); lo = max(lo, av - 1.25 * sd); hi = min(hi, av + 1.25 * sd); lo = min(lo, m); hi = max(hi, m); vec4 w = uRe * vec4(vec3(np, near) * 2.0 - 1.0, 1.0); vec2 u = v - (np - (w.xy / w.w * 0.5 + 0.5)); float k = uF.z; if (w.w <= 0.0 || u.x < 0.0 || u.y < 0.0 || u.x > 1.0 || u.y > 1.0) k = 1.0; vec3 h = clamp(texture(uB, u).rgb, lo, hi); vec3 c = mix(h, m, k); o = vec4(c, 1.0); }");

    private static readonly ShaderProgram spread = P("Spread", "uniform float uK; void main() { vec3 c = texture(uA, v).rgb; vec3 b = (texture(uA, v + vec2(uPx.x, 0.0)).rgb + texture(uA, v - vec2(uPx.x, 0.0)).rgb + texture(uA, v + vec2(0.0, uPx.y)).rgb + texture(uA, v - vec2(0.0, uPx.y)).rgb) * 0.25; c = clamp(c + (c - b) * uK, vec3(0.0), vec3(0.996)); o = vec4(c / (1.0 - max(c.r, max(c.g, c.b))), 1.0); }");

    private static readonly ShaderProgram mirror = P("Mirror", "uniform highp sampler2D uZ; uniform mat4 uIP, uPr; uniform vec4 uF, uM; vec3 at(vec2 p) { vec4 q = uIP * vec4(vec3(p, texture(uZ, p).r) * 2.0 - 1.0, 1.0); return q.xyz / q.w; }\nvoid main() { vec4 m = texture(uA, v); float z = texture(uZ, v).r; o = vec4(0.0); if (z >= 1.0 || m.a < 0.01) return; vec3 p = at(v), l = at(v - vec2(uPx.x, 0.0)), r = at(v + vec2(uPx.x, 0.0)), d = at(v - vec2(0.0, uPx.y)), u = at(v + vec2(0.0, uPx.y)); vec3 dx = abs(l.z - p.z) < abs(r.z - p.z) ? p - l : r - p, dy = abs(d.z - p.z) < abs(u.z - p.z) ? p - d : u - p; vec3 n = normalize(cross(dx, dy)); vec3 e = uM.w > 0.5 ? vec3(0.0, 0.0, -1.0) : normalize(p); if (dot(n, e) > 0.0) n = -n; vec3 dir = reflect(e, n); if (dir.z > 0.95) return;\n  float len = uF.y; if (dir.z > 0.0 && uM.w < 0.5) len = min(len, (-p.z - uM.z) / dir.z * 0.99); float n1 = uF.x, j = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(0.06711056, 0.00583715)))); vec3 s = p + n * (0.01 * -p.z * 0.2 + 0.01); float was = 0.0; vec2 hit = vec2(-1.0); float far = 1.0;\n  for (int i = 1; i <= 96; i++) { if (float(i) > n1) break; float t = (float(i) - 1.0 + j) / n1; t = t * t * len + 0.02; vec3 q = s + dir * t; vec4 c = uPr * vec4(q, 1.0); vec2 k = c.xy / c.w * 0.5 + 0.5; if (c.w <= 0.0 || k.x < 0.0 || k.y < 0.0 || k.x > 1.0 || k.y > 1.0) break; float dz = at(k).z - q.z; if (dz > 0.0 && dz < uF.z + (t - was) * abs(dir.z) + t * 0.02) { float a = was, b = t; for (int g = 0; g < 6; g++) { float h = (a + b) * 0.5; vec3 w = s + dir * h; vec4 y = uPr * vec4(w, 1.0); vec2 x = y.xy / y.w * 0.5 + 0.5; if (at(x).z > w.z) { b = h; k = x; } else a = h; } hit = k; far = b / len; break; } was = t; }\n  if (hit.x < 0.0 || texture(uZ, hit).r >= 1.0) return; vec2 q = min(hit, 1.0 - hit) / max(uF.w, 1e-3); float f = clamp(min(q.x, q.y), 0.0, 1.0) * (1.0 - far * far) * clamp(1.0 - dir.z, 0.0, 1.0); float fr = 0.25 + 0.75 * pow(1.0 - max(dot(-e, n), 0.0), 3.0); o = vec4(min(texture(uA, hit).rgb, vec3(32.0)), clamp(m.a * f * uM.x * max(fr, m.a), 0.0, 1.0)); }");

    static int finalUse; private static readonly ShaderProgram finalAll = P("Finish", "uniform sampler2D uBloom, uLut; uniform highp sampler2D uZ; uniform vec4 uBl, uVi, uVc, uVo, uDi, uGr; uniform int uUse; uniform vec2 uDc; uniform sampler2D uLook, uDirt, uGrT; uniform vec4 uPa, uLk; uniform vec4 uGs;\nvec2 panini(vec2 u) { vec2 p = (u * 2.0 - 1.0) * uPa.xy * uPa.w; float d = uPa.z, D = 1.0 + d, q = p.x / D, qq = q * q, disc = 1.0 + (1.0 - d * d) * qq, c = (-qq * d + sqrt(max(disc, 0.0))) / (1.0 + qq), s = (c + d) / D, y = p.y / max(s, 1e-3); return vec2(q * (c + d) / max(c, 1e-3), y / max(c, 1e-3)) / uPa.xy * 0.5 + 0.5; }\nvec3 look(vec3 c) { float n = uLk.x; vec3 q = clamp(c, 0.0, 1.0) * (n - 1.0); float b = floor(q.b), f = q.b - b; vec2 p = (vec2(q.r, q.g) + 0.5) / vec2(n * n, n); return mix(texture(uLook, p + vec2(b / n, 0.0)).rgb, texture(uLook, p + vec2(min(b + 1.0, n - 1.0) / n, 0.0)).rgb, f); }\nvec3 grade(vec3 c) { vec3 q = clamp((log2(max(c + 0.0009765625, vec3(0.0009765625))) + 10.0) / 16.0, 0.0, 1.0) * 31.0; float b = floor(q.b), f = q.b - b; vec2 p = (q.rg + 0.5) / vec2(1024.0, 32.0); return mix(texture(uLut, p + vec2(b / 32.0, 0.0)).rgb, texture(uLut, p + vec2(min(b + 1.0, 31.0) / 32.0, 0.0)).rgb, f); }\nvec2 bend(vec2 u) { u = (u - 0.5) * uDi.z + 0.5; vec2 r = uDi.xy * (u - uDc); float l = length(r); if (l < 1e-5) return u; float k; if (uDi.w > 0.0) { float w = l * uDi.w; k = tan(w) / max(l * 2.0 * tan(uDi.w * 0.5), 1e-5); } else { k = 1.0 / l * -uDi.w * atan(l * 2.0 * tan(-uDi.w * 0.5)) / max(uDi.w * uDi.w, 1e-5); k = clamp(k, 0.0, 4.0); } return u + r * (k - 1.0); }\nvoid main() { vec2 u = v; if ((uUse & 64) != 0) u = panini(u); if ((uUse & 1) != 0) u = bend(u); vec3 c; if ((uUse & 2) != 0) { vec2 d = (u * 2.0 - 1.0); d *= dot(d, d) * uGr.z / 3.0; c = vec3(texture(uA, u).r, texture(uA, u - d * 0.5).g, texture(uA, u - d).b); } else c = texture(uA, u).rgb; c = mix(vec3(0.0), c, greaterThanEqual(c, vec3(0.0)));\n  if ((uUse & 4) != 0) { vec3 gl = texture(uBloom, u).rgb * uBl.rgb; c += gl; if (uBl.w > 0.0) c += gl * texture(uDirt, u).rgb * uBl.w; } if ((uUse & 8) != 0) { vec2 d = abs(u - uVo.xy) * uVi.x; d.x *= uVi.z; float f = pow(clamp(1.0 - dot(d, d), 0.0, 1.0), uVi.y); c *= mix(uVc.rgb, vec3(1.0), f); }\n  c = grade(c); if ((uUse & 128) != 0) { vec3 k = look(c); c = mix(c, k * 12.92 * step(k, vec3(0.0031308)) + (1.055 * pow(max(k, vec3(1e-5)), vec3(1.0 / 2.4)) - 0.055) * step(vec3(0.0031308), k), uLk.y); } float n = fract(sin(dot(gl_FragCoord.xy + uGr.w, vec2(12.9898, 78.233))) * 43758.5453); if ((uUse & 16) != 0) { float l = 1.0 - sqrt(clamp(dot(c, vec3(0.2126, 0.7152, 0.0722)), 0.0, 1.0)); l = mix(1.0, l, uGr.y); float gn = n; if (uGs.y > 0.5) gn = texture(uGrT, v * uGs.zw + vec2(fract(uGr.w * 0.618), fract(uGr.w * 0.377))).a; else if (uGs.x > 1.05) { vec2 gp = gl_FragCoord.xy / uGs.x, gi = floor(gp), gf = smoothstep(0.0, 1.0, gp - gi); vec4 gh = fract(sin(vec4(dot(gi + uGr.w, vec2(12.9898, 78.233)), dot(gi + vec2(1.0, 0.0) + uGr.w, vec2(12.9898, 78.233)), dot(gi + vec2(0.0, 1.0) + uGr.w, vec2(12.9898, 78.233)), dot(gi + 1.0 + uGr.w, vec2(12.9898, 78.233)))) * 43758.5453); gn = (mix(mix(gh.x, gh.y, gf.x), mix(gh.z, gh.w, gf.x), gf.y) - 0.5) * 1.5 + 0.5; } c += c * (gn - 0.5) * 2.0 * uGr.x * l; } c += (n - 0.5) / 255.0; o = vec4(c, (uUse & 256) != 0 ? clamp(texture(uA, u).a, 0.0, 1.0) : 1.0); if ((uUse & 32) != 0) gl_FragDepth = texture(uZ, v).r; else gl_FragDepth = 0.0; }");

    private static readonly Dictionary<Camera, (Matrix4x4 vp, int w, int h, int frame)> steady = new Dictionary<Camera, (Matrix4x4, int, int, int)>();

    public static void Mirror(ScreenSpaceReflection s, int colour, int depth, in RenderPipeline.View v, int w, int h)
    {
        if (vaoEpoch != GL.epoch)
        {
            vaoEpoch = GL.epoch;
            vao = GL.NewVao();
            lutHash = 0;
            lutEpoch = 0;
        }
        if (mirror.Use())
        {
            GL.BindVao(vao);
            GL.Enable(2929, on: false);
            GL.DepthMask(on: false);
            GL.Enable(2884, on: false);
            GL.Enable(3042);
            GL.BlendAlpha();
            In(mirror, "uA", 0, colour);
            In(mirror, "uZ", 1, depth);
            GL.Set(mirror["uPx"], new Vector2(1f / (float)w, 1f / (float)h));
            GL.Set(mirror["uIP"], v.proj.inverse);
            GL.Set(mirror["uPr"], in v.proj);
            GL.Set(mirror["uF"], new Vector4(s.steps, s.maxDistance, s.thickness, s.edgeFade));
            GL.Set(mirror["uM"], new Vector4(s.intensity, 0f, v.near, v.ortho ? 1 : 0));
            Draw();
            GL.Enable(2929);
            GL.Enable(2884);
            GL.BindVao(0);
        }
    }
}
