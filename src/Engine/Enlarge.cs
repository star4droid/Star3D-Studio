namespace Star3D;
/// Makes a picture that was drawn with fewer dots as large as the screen, following its edges instead of blurring them.
/// The weights are those of Snapdragon Game Super Resolution 1, Copyright (c) 2025 Qualcomm Innovation Center, Inc., BSD-3-Clause (see licenses.txt).
public static partial class RenderPipeline {
    static readonly ShaderProgram enlarge = new("Enlarge", "out vec2 v; void main() { vec2 p = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2); v = p; gl_Position = vec4(p * 2.0 - 1.0, 0.0, 1.0); }", """
        in vec2 v; out vec4 o; uniform vec4 uSize; uniform float uSharp; uniform mediump sampler2D uA;
        #define H mediump float
        #define H2 mediump vec2
        #define H4 mediump vec4
        H2 share(H2 d, H c, H k) { H x = dot(d, d) * 0.55 + clamp(abs(c) * k, 0.0, 1.0), a = x - 4.0, b = x * a - a, w = b * a * a; return vec2(w, w * c); }
        void main() { H4 c = textureLod(uA, v, 0.0); vec2 at = v * uSize.zw + vec2(-0.5, 0.5), cell = floor(at), q = cell * uSize.xy; H2 p = at - cell; H4 l = textureGather(uA, q, 1);
          if (abs(l.z - l.y) + abs(c.g - l.y) + abs(c.g - l.z) > 0.0314) { q.x += uSize.x; H4 r = textureGather(uA, q + vec2(uSize.x, 0.0), 1), u; u.xy = textureGather(uA, q - vec2(0.0, uSize.y), 1).wz; u.zw = textureGather(uA, q + vec2(0.0, uSize.y), 1).yx;
            H m = (l.y + l.z + r.x + r.w) * 0.25; l -= m; r -= m; u -= m; H g = c.g - m, k = 2.181818 / max(dot(abs(l) + abs(r) + abs(u), vec4(1.0)), 1e-3);
            H2 s = share(p + vec2(0.0, 1.0), u.x, k) + share(p + vec2(-1.0, 1.0), u.y, k) + share(p + vec2(-1.0, -2.0), u.z, k) + share(p + vec2(0.0, -2.0), u.w, k) + share(p + vec2(1.0, -1.0), l.x, k) + share(p + vec2(0.0, -1.0), l.y, k) + share(p, l.z, k) + share(p + vec2(1.0, 0.0), l.w, k) + share(p + vec2(-1.0, -1.0), r.x, k) + share(p + vec2(-2.0, -1.0), r.y, k) + share(p + vec2(-2.0, 0.0), r.z, k) + share(p + vec2(-1.0, 0.0), r.w, k);
            H y = clamp(uSharp * s.y / s.x, min(min(l.y, l.z), min(r.x, r.w)), max(max(l.y, l.z), max(r.x, r.w))); c.rgb = clamp(c.rgb + clamp(y - g, -0.09, 0.09), 0.0, 1.0); }
          o = vec4(c.rgb, 1.0); }
        """) { quiet = true };
    static int spreadVao, spreadEpoch;
    /// Whether it was done this way. The project chooses it with the upscaling filter; without it, or on a chip that can't, the picture is stretched as it is.
    static bool Sharpen(Target from, int fbo, int x, int y, int w, int h) { if (QualitySettings.upscaling is not (Rendering.Universal.UpscalingFilterSelection.FSR or Rendering.Universal.UpscalingFilterSelection.STP) || from.w >= w || from.tex == 0 || !GL.Gathers || !enlarge.Use()) return false; if (spreadEpoch != GL.epoch) { spreadEpoch = GL.epoch; spreadVao = GL.NewVao(); }
        GL.BindFbo(fbo); GL.Viewport(x, y, w, h); GL.Enable(GL.DEPTH_TEST, false); GL.Enable(GL.BLEND, false); GL.Enable(GL.CULL, false); GL.DepthMask(false); GL.BindVao(spreadVao); GL.BindTexture(0, from.tex); GL.TexParam(0x2801, 0x2601); GL.TexParam(0x2800, 0x2601); GL.Set(enlarge["uA"], 0); GL.Set(enlarge["uSize"], new Vector4(1f / from.w, 1f / from.h, from.w, from.h)); GL.Set(enlarge["uSharp"], 1 + QualitySettings.sharpness); GL.DrawArrays(GL.TRIANGLES, 0, 3); GL.DepthMask(true); GL.BindVao(0); cur = null; return true; }
}
