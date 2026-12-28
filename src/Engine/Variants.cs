namespace Star3D;
/// The big light shader asks many questions about every dot. A variant is the same shader with the answers of one material already filled in,
/// so the phone's chip gets a short program. Lamps are 0, 1 or 2, where 2 stands for any larger number.
static class Variants {
    public const string Asked = "#define S3COAT (uCoat.x > 0.0)\n#define S3ANISO (uCoat.z != 0.0)\n#define S3SSS (uCoat.w > 0.0)\n#define S3FADE (uFade != 0.0)\n#define S3TWO (uPMin.w > 0.0)\n#define S3CASC (int(uSInfo.x))\n#define S3SOFT (uSInfo.w >= 0.5)\n#define S3QUICK false\n#define S3SUN (uSunDir.w > 0.0)\n#define S3LAMPSHADOW true\n#define S3FOG (uFog.w > 0.0)\n";
    public struct Key { public int flags, mode, env, gi, lamps, cascades; public bool coat, aniso, sss, fade, two, soft, sun, lampShadow, fog, own, ssr, simple, quick;
        public readonly long Pack() { long k = 0; int at = 0; void P(int v, int bits) { k |= (long)(v & (1 << bits) - 1) << at; at += bits; } P(flags, 11); P(mode, 2); P(env, 5); P(gi, 2); P(lamps, 2); P(cascades, 3); foreach (var b in new Bits(this)) P(b ? 1 : 0, 1); return k; } }
    readonly struct Bits(Key k) { readonly Key k = k; public E GetEnumerator() => new(k); public struct E(Key k) { readonly Key k = k; int i = -1; public bool MoveNext() => ++i < 13; public readonly bool Current => i switch { 0 => k.coat, 1 => k.aniso, 2 => k.sss, 3 => k.fade, 4 => k.two, 5 => k.soft, 6 => k.sun, 7 => k.lampShadow, 8 => k.fog, 9 => k.own, 10 => k.ssr, 11 => k.simple, _ => k.quick }; } }
    static string B(bool b) => b ? "true" : "false";
    /// The text of the shader for these answers.
    public static string Text(string fs, in Key k) { int i = fs.IndexOf(Asked, StringComparison.Ordinal); if (i < 0) return null;
        var head = $"{(k.simple ? "#define SIMPLE\n" : "")}#define S3COAT {B(k.coat)}\n#define S3ANISO {B(k.aniso)}\n#define S3SSS {B(k.sss)}\n#define S3FADE {B(k.fade)}\n#define S3TWO {B(k.two)}\n#define S3CASC {k.cascades}\n#define S3SOFT {B(k.soft)}\n#define S3QUICK {B(k.quick)}\n#define S3SUN {B(k.sun)}\n#define S3LAMPSHADOW {B(k.lampShadow)}\n#define S3FOG {B(k.fog)}\n";
        return fs[..i] + head + fs[(i + Asked.Length)..].Replace("uniform int uGi, uShow, uCkN, uSsr;", $"const int uGi = {k.gi}, uShow = 0, uCkN = 0, uSsr = {(k.ssr ? 1 : 0)};").Replace("uniform int uMode, uLightCount, uFlags;", $"const int uMode = {k.mode}, uFlags = {k.flags}; {(k.lamps > 1 ? "uniform int uLightCount;" : $"const int uLightCount = {k.lamps};")}").Replace("uniform int uEnvF;", $"const int uEnvF = {k.env};").Replace("uniform int uAmbOwn;", $"const int uAmbOwn = {(k.own ? 1 : 0)};"); }
}
