namespace Star3D;
/// The light of every surface, written for the chip of a phone: colours and shares count with half numbers, which such a chip does twice as fast,
/// and only places, directions and the tip of a highlight count with whole ones. What one material does not ask for is not in its program at all (see Variants).
public static partial class RenderPipeline {
    /// S3H is a half number. On a computer it is an ordinary one.
    const string Halves = "#ifndef S3H\n#define S3H mediump float\n#define S3H2 mediump vec2\n#define S3H3 mediump vec3\n#define S3H4 mediump vec4\n#endif\n";
    /// What a dot needs to know of the sky, the mist and the screen.
    const string Lib = Halves + """
        const float PI = 3.14159265;
        uniform vec3 uSky, uHorizon, uGround; uniform float uAmbient, uExposure, uPlain; uniform vec4 uFog, uFogR; uniform vec3 uAmbS, uAmbE, uAmbG; uniform int uAmbOwn;
        #ifndef S3FOGM
        #define S3FOGM (uFog.w > 0.0 ? int(uFogR.x + 0.5) : 0)
        #define S3TONE (uExposure >= 0.0)
        #endif
        S3H3 sky(vec3 d) { S3H y = clamp(d.y, -1.0, 1.0); bool up = y > 0.0; S3H3 far = uHorizon, end = up ? uSky : uGround; return mix(far, end, pow(abs(y), up ? 0.45 : 0.35)); }
        S3H3 tone(S3H3 x) { if (!S3TONE) return min(x, vec3(60000.0)); S3H3 c = min(x * uExposure, vec3(100.0)); c = uPlain > 1.5 ? clamp((((c * 1.313386) * (0.2 * (c * 1.313386) + 0.0696) + 0.00544) / ((c * 1.313386) * (0.2 * (c * 1.313386) + 0.29) + 0.0816) - 0.0666667) * 1.313386, 1e-4, 1.0) : uPlain > 0.5 ? clamp(c, 1e-4, 1.0) : clamp((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14), 1e-4, 1.0); return mix(c * 12.92, 1.055 * pow(c, vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c)); }
        S3H3 fog(S3H3 c, float d) { if (S3FOGM == 0) return c; S3H f = S3FOGM == 1 ? clamp((uFogR.z - d) / max(uFogR.z - uFogR.y, 1e-4), 0.0, 1.0) : S3FOGM == 2 ? exp(-uFog.w * d) : exp(-uFog.w * uFog.w * d * d); S3H3 m = uFog.rgb; return mix(m, c, f); }

        """;
    /// Where a corner stands. Things without bones get a program without them, which is a small part of the other one.
    const string Standing = """
        #ifdef S3STILL
        #define S3PLACE mat4 m = iM; m[0].w = 0.0; m[1].w = 0.0; m[2].w = 0.0; return m;
        mat4 model() { S3PLACE }
        #else
        layout(location=5) in vec4 aJoint; layout(location=6) in vec4 aWeight; uniform int uBone; uniform highp sampler2D uBones;
        mat4 model() { if (uBone < 0) { mat4 m = iM; m[0].w = 0.0; m[1].w = 0.0; m[2].w = 0.0; return m; }
            int first = uBone == 1048576 ? int(iM[0].x) : uBone; vec4 a = vec4(0.0), b = a, c = a;
            for (int i = 0; i < 4; i++) { float w = aWeight[i]; if (w <= 0.0) continue; int t = (first + int(aJoint[i])) * 3; ivec2 p = ivec2(t % 1023, t / 1023); a += texelFetch(uBones, p, 0) * w; b += texelFetch(uBones, p + ivec2(1, 0), 0) * w; c += texelFetch(uBones, p + ivec2(2, 0), 0) * w; }
            return mat4(a.x, b.x, c.x, 0.0, a.y, b.y, c.y, 0.0, a.z, b.z, c.z, 0.0, a.w, b.w, c.w, 1.0); }
        #endif

        """;
    /// Directions leave the corner with the length of one, so that half numbers can hold them whatever the size of the thing.
    const string LitVs = "layout(location=0) in vec3 aPos; layout(location=1) in vec3 aNor; layout(location=2) in vec4 aTan; layout(location=3) in vec2 aUv; layout(location=4) in vec4 aCol; layout(location=8) in mat4 iM; uniform vec4 uColor;\n" + Standing + """
        layout(location=7) in vec2 aLm; uniform vec4 uLmT; out vec2 vLm; uniform mat4 uVP; uniform vec4 uST; out vec3 vPos, vNor, vTan, vBit; out vec2 vUv; out vec4 vCol;
        #ifdef S3NEAR
        /* one or two rings of the sun's shadow: where a corner lies in them is worked out here, once for each corner and not for each dot */
        uniform mat4 uSM[4]; uniform vec4 uSRect[4]; out vec3 vSun0, vSun1; vec3 s3Sun(int c, vec3 p, vec3 n) { vec3 s = (uSM[c] * vec4(p + n * uSRect[c].w, 1.0)).xyz * 0.5 + 0.5; return vec3(uSRect[c].xy + s.xy * uSRect[c].z, s.z); }
        #endif
        vec3 s3One(vec3 a) { return a * inversesqrt(max(dot(a, a), 1e-20)); }
        uniform vec4 uTime; uniform float uNoCol; //@VERTEX
        void main() { mat4 M = model(); vec3 pos = aPos, nor = aNor; vertexHook(pos, nor, aUv, aCol, M); vec4 w = M * vec4(pos, 1.0); vPos = w.xyz; vec3 s = vec3(dot(M[0].xyz, M[0].xyz), dot(M[1].xyz, M[1].xyz), dot(M[2].xyz, M[2].xyz)); float side = dot(cross(M[0].xyz, M[1].xyz), M[2].xyz) < 0.0 ? -1.0 : 1.0; vNor = s3One(mat3(M) * (nor / max(s, vec3(1e-12)))); vTan = s3One(mat3(M) * aTan.xyz); vBit = cross(vNor, vTan) * aTan.w * side; vUv = aUv * uST.xy + uST.zw; vCol = mix(aCol, vec4(1.0), uNoCol); if (iM[2].w > 0.0) { float tq = iM[2].w; vec3 tc = vec3(floor(tq / 65536.0), floor(mod(tq, 65536.0) / 256.0), mod(tq, 256.0)) / 255.0; vCol.rgb *= tc * tc / max(uColor.rgb, vec3(1e-4)); } vLm = uLmT.x != 0.0 ? w.xz * uLmT.xy + uLmT.zw : aLm + vec2(iM[0].w, iM[1].w); gl_Position = uVP * w;
        #ifdef S3NEAR
        vSun0 = s3Sun(0, vPos, vNor); vSun1 = S3NEAR > 1 ? s3Sun(1, vPos, vNor) : vec3(0.0);
        #endif
        }
        """;
    /// Before the surface: everything the light needs.
    const string LitHead = Variants.Asked + Lib + """
        in vec3 vPos, vNor, vTan, vBit; in vec2 vUv, vLm; in S3H4 vCol; layout(location=0) out vec4 oCol; uniform int uGi, uShow, uCkN, uSsr; uniform sampler2D uCk; uniform mat4 uCkM[4]; uniform vec4 uCkI; uniform sampler2D uLm; uniform vec4 uSh[9];
        uniform vec3 uEye, uFwd; uniform vec4 uColor, uPbr, uEmit; uniform int uMode, uLightCount, uFlags; uniform sampler2D uTex, uNorm, uOcc, uEmitTex, uMask; uniform mediump sampler2DShadow uShadow;
        uniform vec4 uSunDir, uSunCol; uniform highp sampler2D uLT; uniform ivec4 uLIa, uLIb; uniform vec4 uCoat, uSss; vec3 gT, gB, gN; vec4 LT(int i, int r) { return texelFetch(uLT, ivec2(i, r), 0); }
        #ifdef S3LAMPS
        /* a few lamps come as plain numbers, which cost nothing to read; many come in a table */
        uniform vec4 uLp[S3LAMPS * 3];
        #define S3LP(j, i, r) uLp[(j) * 3 + (r)]
        #else
        #define S3LP(j, i, r) LT(i, r)
        #endif
        uniform mat4 uSM[4]; uniform vec4 uSplit, uSInfo; uniform vec4 uSRect[4]; uniform mediump sampler2DShadow uLShadow; uniform float uLPx; uniform int uEnvF; uniform mediump samplerCube uCube, uIrr; uniform vec4 uPPos, uPMin, uPMax; uniform float uFade;
        #ifdef S3NEAR
        in vec3 vSun0, vSun1;
        #endif
        #ifndef ONEPROBE
        uniform mediump samplerCube uCube2; uniform vec4 uPPos2, uPMin2, uPMax2;
        #endif
        vec3 boxed(vec3 d, vec3 lo, vec3 hi, vec3 c) { vec3 a = (hi - vPos) / d, b = (lo - vPos) / d, m = max(a, b); return vPos + d * min(m.x, min(m.y, m.z)) - c; }
        S3H3 mirrored(vec3 d, float l) { S3H3 a = textureLod(uCube, (uEnvF & 4) != 0 ? boxed(d, uPMin.xyz, uPMax.xyz, uPPos.xyz) : d, l).rgb * uPPos.w;
        #ifndef ONEPROBE
        if (S3TWO) { S3H3 b = (uEnvF & 8) != 0 ? textureLod(uCube2, (uEnvF & 16) != 0 ? boxed(d, uPMin2.xyz, uPMax2.xyz, uPPos2.xyz) : d, l).rgb * uPPos2.w : sky(d) * uAmbient; a = mix(a, b, uPMin.w); }
        #endif
        return a; }
        S3H local(int i, vec3 n, vec3 d) { if (!S3LAMPSHADOW) return 1.0; vec4 f = LT(i, 3); if (f.x < 0.0) return 1.0; int t = int(f.x); if (f.w > 0.0) { vec3 a = abs(d); t += a.x >= a.y && a.x >= a.z ? (d.x < 0.0 ? 0 : 1) : a.y >= a.z ? (d.y < 0.0 ? 2 : 3) : (d.z < 0.0 ? 4 : 5); } vec4 p = mat4(LT(t * 4, 4), LT(t * 4 + 1, 4), LT(t * 4 + 2, 4), LT(t * 4 + 3, 4)) * vec4(vPos + n * length(d) * abs(f.w), 1.0); vec3 s = p.xyz / p.w * 0.5 + 0.5; if (p.w <= 0.0 || s.z > 1.0) return 1.0; vec2 o = vec2(t & 3, t >> 2) * 0.25, lo = o + uLPx * 1.5, hi = o + 0.25 - uLPx * 1.5, u = o + s.xy * 0.25; S3H r; if (f.z < 0.5) r = texture(uLShadow, vec3(clamp(u, lo, hi), s.z)); else r = 0.25 * (texture(uLShadow, vec3(clamp(u + vec2(-0.7, -0.4) * uLPx, lo, hi), s.z)) + texture(uLShadow, vec3(clamp(u + vec2(0.4, -0.7) * uLPx, lo, hi), s.z)) + texture(uLShadow, vec3(clamp(u + vec2(0.7, 0.4) * uLPx, lo, hi), s.z)) + texture(uLShadow, vec3(clamp(u + vec2(-0.4, 0.7) * uLPx, lo, hi), s.z))); return mix(1.0, r, f.y); }
        /* The soft edge is the mean of 3 x 3 smoothed readings. Four readings at the right places between the dots, with the right shares, give the same number. */
        S3H s3Soft(vec3 s, vec4 k, float d) { float px = uSInfo.y; vec2 uv = clamp(s.xy, k.xy + px * 2.5, k.xy + k.z - px * 2.5); S3H r;
            if (!S3SOFT) r = texture(uShadow, vec3(uv, s.z)); else { vec2 g = uv / px - 0.5, i = floor(g); S3H2 f = g - i, w0 = 2.0 - f, w1 = 1.0 + f; vec2 u0 = (i - 0.5 + 1.0 / w0) * px, u1 = (i + 1.5 + f / w1) * px; r = (w0.x * w0.y * texture(uShadow, vec3(u0, s.z)) + w1.x * w0.y * texture(uShadow, vec3(u1.x, u0.y, s.z)) + w0.x * w1.y * texture(uShadow, vec3(u0.x, u1.y, s.z)) + w1.x * w1.y * texture(uShadow, vec3(u1, s.z))) * (1.0 / 9.0); }
            S3H fade = clamp((uSplit.w - d) / (uSplit.w * 0.1), 0.0, 1.0); return mix(1.0, r, uSInfo.z * fade); }
        /* the shadow at any place */
        S3H shadowAt(vec3 at, vec3 n) { if (S3CASC < 1) return 1.0; float d = dot(at - uEye, uFwd); if (d > uSplit.w) return 1.0; int c = S3CASC == 1 || d < uSplit.x ? 0 : S3CASC == 2 || d < uSplit.y ? 1 : d < uSplit.z ? 2 : 3; if (c >= S3CASC) return 1.0; vec4 k = uSRect[c]; vec3 s = (uSM[c] * vec4(at + n * k.w, 1.0)).xyz * 0.5 + 0.5; if (s.z > 1.0) return 1.0; s.xy = k.xy + s.xy * k.z; return s3Soft(s, k, d); }
        #ifdef S3NEAR
        S3H shadow(vec3 n) { float d = dot(vPos - uEye, uFwd); if (d > uSplit.w) return 1.0; vec3 s; vec4 k; if (S3NEAR == 1 || d < uSplit.x) { s = vSun0; k = uSRect[0]; } else { s = vSun1; k = uSRect[1]; } return s.z > 1.0 ? 1.0 : s3Soft(s, k, d); }
        #else
        S3H shadow(vec3 n) { return shadowAt(vPos, n); }
        #endif
        /* The highlight of Unity's own Lit. The half way direction h is never made: h = (v + l) / |v + l|, so n.h, l.h and |v + l| all follow from n.l, n.v and l.v. */
        S3H3 brdf(vec3 n, vec3 v, vec3 l, S3H3 alb, S3H3 f0, float a2, float k, float nv) { float nl = dot(n, l); if (nl <= 0.0) return vec3(0.0); float hh = max(2.0 + 2.0 * dot(l, v), 1e-4), i = nl + nv;
        if (S3ANISO) { vec3 h = (v + l) * inversesqrt(hh); float a = sqrt(a2), nh = dot(n, h), at = max(a * (1.0 + uCoat.z), 1e-3), ab = max(a * (1.0 - uCoat.z), 1e-3), th = dot(gT, h) / at, bh = dot(gB, h) / ab, q = th * th + bh * bh + nh * nh, V = (nl * (1.0 - k) + k) * (nv * (1.0 - k) + k); return (alb + min(0.25 / (V * at * ab * q * q), 200.0) * f0) * nl; }
        float t = min(i * i / hh, 1.0) * (a2 - 1.0) + 1.00001; return (alb + min(a2 / (t * t * max(0.1, 0.25 * hh) * (k * 8.0 + 2.0)), 100.0) * f0) * nl; }
        S3H3 light(vec3 n, vec3 v, vec3 l, S3H3 alb, S3H3 f0, float a2, float k, float nv) { S3H3 c = brdf(n, v, l, alb, f0, a2, k, nv); if (S3SSS) { S3H w = dot(n, l), wrap = max((w + uCoat.w) / ((1.0 + uCoat.w) * (1.0 + uCoat.w)), 0.0) - max(w, 0.0), thru = pow(clamp(dot(v, -normalize(l + n * 0.3)), 0.0, 1.0), 4.0) * uCoat.w; c += alb * uSss.rgb * (max(wrap, 0.0) + thru); } if (S3COAT) { float nl = max(dot(gN, l), 0.0); vec3 h = normalize(v + l); float nh = clamp(dot(gN, h), 0.0, 1.0), lh = clamp(dot(l, h), 0.05, 1.0), r = clamp(1.0 - uCoat.y, 0.045, 1.0), q = r * r * r * r, t = nh * nh * (q - 1.0) + 1.0, u = 1.0 - lh, u2 = u * u, F = (0.04 + 0.96 * u2 * u2 * u) * uCoat.x; c = c * (1.0 - F) + min(q / (PI * t * t) * 0.25 / (lh * lh), 64.0) * F * PI * nl; } return c; }
        S3H3 baked(vec3 g0, vec3 g) { S3H3 n = g0; if (uGi == 3) return max(uSh[0].rgb * 0.282095 + 0.488603 * (uSh[1].rgb * n.y + uSh[2].rgb * n.z + uSh[3].rgb * n.x) + 1.092548 * (uSh[4].rgb * n.x * n.y + uSh[5].rgb * n.y * n.z + uSh[7].rgb * n.x * n.z) + uSh[6].rgb * 0.315392 * (3.0 * n.z * n.z - 1.0) + uSh[8].rgb * 0.546274 * (n.x * n.x - n.y * n.y), vec3(0.0)); if (uGi == 1) return texture(uLm, vLm).rgb; S3H3 c = texture(uLm, vec2(vLm.x, vLm.y * 0.5)).rgb, d = texture(uLm, vec2(vLm.x, vLm.y * 0.5 + 0.5)).rgb - 0.5; return c * max(dot(n, d) + 0.5, 0.0) / max(dot(g, d) + 0.5, 0.05); }
        vec3 cookie(int i) { for (int k = 0; k < uCkN; k++) if (int(uCkI[k]) == i) { vec4 p = uCkM[k] * vec4(vPos, 1.0); vec2 u = i < 0 ? fract(p.xy) : p.xy / p.w * 0.5 + 0.5; if (i >= 0 && (u.x < 0.0 || u.y < 0.0 || u.x > 1.0 || u.y > 1.0)) return vec3(0.0); return textureLod(uCk, (clamp(u, 0.004, 0.996) + vec2(k & 1, k >> 1)) * 0.5, 0.0).rgb; } return vec3(1.0); }
        struct Surf { S3H3 albedo; S3H alpha; S3H3 normal; bool bumped; S3H metallic, smoothness, occlusion; S3H3 emission; S3H cutoff; }; uniform vec4 uTime;

        """;
    /// After it: the light itself.
    const string LitTail = """

        void main() {
          vec3 E = uEye - vPos; float dd = dot(E, E), di = inversesqrt(max(dd, 1e-12)); vec3 v = E * di, gn = vNor * inversesqrt(max(dot(vNor, vNor), 1e-12)); if ((uFlags & 8) != 0 && dot(gn, E) < 0.0) gn = -gn; Surf s; s.albedo = vec3(1.0); s.alpha = 1.0; s.normal = vec3(0.0, 0.0, 1.0); s.bumped = false; s.metallic = 0.0; s.smoothness = 0.5; s.occlusion = 1.0; s.emission = vec3(0.0); s.cutoff = uPbr.z; surface(s, gn);
          if (uMode == 1 && s.alpha < s.cutoff) discard; if (S3FADE) { float g = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(0.06711056, 0.00583715)))); if (uFade > 0.0 ? g >= uFade : g < -uFade) discard; } S3H al = uMode >= 2 ? s.alpha : 1.0; S3H3 em = s.emission; if ((uFlags & 4) != 0) { oCol = vec4(tone(fog(s.albedo + em, dd * di)), uSsr > 0 && uMode < 2 ? 0.0 : al); return; }
          vec3 n = gn; if (s.bumped) n = normalize(vTan * s.normal.x + vBit * s.normal.y + gn * s.normal.z + vec3(1e-6));
          float nv = clamp(dot(n, v), 1e-3, 1.0), rough = clamp(1.0 - s.smoothness, 0.045, 1.0), a = max(rough * rough, 0.002), a2 = a * a, k = a * 0.5; S3H metal = s.metallic; S3H3 f0 = mix(vec3(0.04), s.albedo, metal), alb = s.albedo * (1.0 - metal);
          if (S3ANISO) { gT = normalize(vTan + vec3(1e-6)); gB = normalize(vBit + vec3(1e-6)); } gN = gn; S3H3 r = vec3(0.0); if (S3SUN && (uFlags & 128) == 0) { r = min(light(n, v, uSunDir.xyz, alb, f0, a2, k, nv) * uSunCol.rgb, vec3(30000.0)); if ((uFlags & 16) != 0 && (S3SSS || S3COAT || dot(n, uSunDir.xyz) > 0.0)) r *= shadow(gn); if (uCkN > 0) r *= cookie(-1); }
          for (int j = 0; j < uLightCount; j++) { int i = j < 4 ? uLIa[j] : uLIb[j - 4]; vec4 LP = S3LP(j, i, 0); vec3 d = LP.xyz - vPos; float q = dot(d, d), w = q * LP.w; if (w >= 1.0 || dot(n, d) <= 0.0 && !S3SSS && !S3COAT) continue; vec4 LC = S3LP(j, i, 1), LD = S3LP(j, i, 2); vec3 l = d * inversesqrt(max(q, 1e-6)); S3H far = 1.0 - w * w, sp = clamp(LD.w - dot(LD.xyz, l) * LC.w, 0.0, 1.0); far *= sp; float at = far * far / max(q, 0.01);
        #ifdef SIMPLE
            S3H3 c = min(alb * LC.rgb * (at * max(dot(n, l), 0.0)), vec3(30000.0));
        #else
            S3H3 c = min(light(n, v, l, alb, f0, a2, k, nv) * LC.rgb * at, vec3(30000.0));
        #endif
            if ((uFlags & 16) != 0) c *= local(i, gn, d); if (uCkN > 0) c *= cookie(i); r += c; }
          S3H occ = s.occlusion; S3H3 irr; S3H ny = n.y; if (uGi != 0 && (uEnvF & 4) != 0) irr = baked(n, gn); else if (uAmbOwn != 0) { S3H3 mid = uAmbE, end = ny > 0.0 ? uAmbS : uAmbG; irr = mix(mid, end, abs(ny)) * uAmbient; } else if ((uEnvF & 1) != 0) irr = texture(uIrr, n).rgb * uAmbient; else irr = mix(mix(uGround, uHorizon, 0.5), mix(uHorizon, uSky, 0.6), n.y * 0.5 + 0.5) * uAmbient * 0.8; S3H dim = 1.0; if (uGi != 0 && (uEnvF & 4) == 0) { S3H was = dot(irr, vec3(0.333)); irr = baked(n, gn); dim = clamp(dot(irr, vec3(0.5)) / max(was, 1e-3), 0.0, 1.0); }
          vec3 rd = reflect(-v, n); S3H3 spec; if ((uEnvF & 2) != 0) spec = mirrored(rd, rough * 5.0); else spec = mix(sky(rd), irr, rough) * uAmbient; if ((uEnvF & 4) == 0) spec *= dim; S3H4 e = rough * vec4(-1.0, -0.0275, -0.572, 0.022) + vec4(1.0, 0.0425, 1.04, -0.04); S3H b = min(e.x * e.x, exp2(-9.28 * nv)) * e.x + e.y; S3H2 ab = vec2(-1.04, 1.04) * b + e.zw;
          if (uShow > 0 && uShow < 4) { oCol = vec4(tone(uShow == 1 ? s.albedo + em : uShow == 2 ? n * 0.5 + 0.5 : uGi != 0 ? irr : vec3(0.02)), al); return; } r += (alb * irr + spec * (f0 * ab.x + ab.y)) * occ; if (S3COAT) { float cv = clamp(dot(gn, v), 1e-3, 1.0), u = 1.0 - cv, u2 = u * u, F = (0.04 + 0.96 * u2 * u2 * u) * uCoat.x; vec3 cd = reflect(-v, gn); r = r * (1.0 - F) + ((uEnvF & 2) != 0 ? mirrored(cd, (1.0 - uCoat.y) * 5.0) : sky(cd) * uAmbient) * F * occ; } r += em; if (uSsr > 0 && uMode < 2) al = clamp((dot(f0, vec3(0.333)) * ab.x + ab.y) * 4.0, 0.0, 1.0) * smoothstep(0.35, 0.75, s.smoothness); oCol = vec4(tone(fog(r, dd * di)), al); }
        """;
    /// The surface of an ordinary material: its pictures and numbers.
    const string LitSurface = """
        uniform sampler2D uHgt, uDet, uDetN; uniform vec4 uDetP; void surface(inout Surf s, vec3 gn) { vec2 U = vUv; if ((uFlags & 256) != 0) { vec3 V = normalize(uEye - vPos); vec3 q = vec3(dot(V, normalize(vTan)), dot(V, normalize(vBit)), abs(dot(V, gn))); U += (texture(uHgt, vUv).g - 0.5) * uDetP.w * q.xy / (q.z + 0.42); } S3H4 c = texture(uTex, U) * uColor * vCol; if ((uFlags & 512) != 0) c.rgb = min(c.rgb * texture(uDet, vUv * uDetP.xy).rgb * 4.5947938, vec3(1.0)); s.albedo = c.rgb; s.alpha = c.a; s.emission = uEmit.rgb; if ((uFlags & 2) != 0) s.emission *= texture(uEmitTex, U).rgb; if ((uFlags & 4) != 0) return; if ((uFlags & 1) != 0) { s.normal = texture(uNorm, U).xyz * 2.0 - 1.0; s.normal.xy *= uPbr.w; s.bumped = true; } if ((uFlags & 1024) != 0) { S3H3 dn = texture(uDetN, vUv * uDetP.xy).xyz * 2.0 - 1.0; dn.xy *= uDetP.z; s.normal = normalize(vec3(s.normal.xy + dn.xy, s.normal.z * dn.z)); s.bumped = true; } S3H rg = 1.0 - uPbr.y; s.metallic = uPbr.x; if ((uFlags & 64) != 0) { S3H4 mk = texture(uMask, U); rg *= mk.g; s.metallic *= mk.b; } s.smoothness = 1.0 - rg; if ((uFlags & 32) != 0) s.occlusion = texture(uOcc, U).r; }
        """;
    const string DepthVs = "layout(location=0) in vec3 aPos; layout(location=3) in vec2 aUv; layout(location=8) in mat4 iM;\n" + Standing + "uniform mat4 uVP; uniform vec4 uST; uniform vec4 uTime; out vec2 vUv; out vec3 vPos, vNor; out vec4 vCol;\n//@VERTEX\nvoid main() { mat4 M = model(); vec3 pos = aPos, nor = vec3(0.0, 1.0, 0.0); vertexHook(pos, nor, aUv, vec4(1.0), M); vUv = aUv * uST.xy + uST.zw; vec4 w = M * vec4(pos, 1.0); vPos = w.xyz; vNor = nor; vCol = vec4(1.0); gl_Position = uVP * w; }", DepthFs = "in vec2 vUv; uniform sampler2D uTex; uniform vec2 uCut; void main() { if (uCut.x > 0.0 && texture(uTex, vUv).a * uCut.y < uCut.x) discard; }";
    internal static ShaderProgram Lit(string name, string head, string vertex, string surface) => new(name, Vertex(LitVs, vertex == null ? null : head + vertex), (head.Contains("#define ONEPROBE") ? "#define ONEPROBE\n" : "") + LitHead + (surface == null ? LitSurface : head + surface) + LitTail);
}
