using System.Runtime.InteropServices;
namespace Star3D;
/// Packs pictures the way phones read them best: squares of 4 to 8 dots become 16 bytes each.
static unsafe class Astc {
    [DllImport("star3dphys")] static extern int s3_astc_pack(byte* rgba, int w, int h, int bx, int by, float quality, int flags, int threads, byte* o, int room); [DllImport("star3dphys")] static extern int s3_astc_unpack(byte* d, int len, int w, int h, int bx, int by, int flags, int threads, byte* rgba);
    /// How many dots a square is wide.
    public static int Side(TextureCompression c) => c switch { TextureCompression.High => 4, TextureCompression.Fine => 5, TextureCompression.Low => 8, _ => 6 };
    public static int Size(int w, int h, int side) => (w + side - 1) / side * ((h + side - 1) / side) * 16;
    public static int Format(int side, bool srgb) => (side switch { 4 => 0x93B0, 5 => 0x93B2, 6 => 0x93B4, _ => 0x93B7 }) + (srgb ? 0x20 : 0);
    static int Threads(int w, int h, int want) => w * h < 65536 ? 1 : want > 0 ? want : Math.Clamp(Environment.ProcessorCount, 1, 8);
    public static byte[] Pack(byte[] p, int w, int h, int side, bool srgb, int threads = 0) { var o = new byte[Size(w, h, side)]; fixed (byte* a = p) fixed (byte* b = o) return s3_astc_pack(a, w, h, side, side, 10, srgb ? 1 : 0, Threads(w, h, threads), b, o.Length) > 0 ? o : null; }
    public static byte[] Unpack(ReadOnlySpan<byte> d, int w, int h, int side, bool srgb) { var o = new byte[w * h * 4]; fixed (byte* a = d) fixed (byte* b = o) s3_astc_unpack(a, d.Length, w, h, side, side, srgb ? 1 : 0, Threads(w, h, 0), b); return o; }
}
