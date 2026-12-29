// Shaders take long to be made on a phone. Finished programs are kept as the chip wants them, and the ones a game is known to need are made while it starts.
using System; using System.Collections.Concurrent; using System.Collections.Generic; using System.IO; using System.IO.Compression; using System.Linq; using System.Runtime.InteropServices; using System.Security.Cryptography; using System.Text; using System.Threading.Tasks;
namespace Star3D;
public static unsafe partial class GL {
    static delegate* unmanaged<int, int, int*, int*, void*, void> binGet; static delegate* unmanaged<int, int, void*, int, void> binPut; static delegate* unmanaged<int, int, int, void> progSet; static delegate* unmanaged<int, int*, void> intGet; static delegate* unmanaged<int, int, byte*> strGet; static bool binaries, beside; static string chip = "";
    static void LoadStore() { binaries = beside = false; intGet = (delegate* unmanaged<int, int*, void>)finder("glGetIntegerv"); strGet = (delegate* unmanaged<int, int, byte*>)finder("glGetStringi"); binGet = (delegate* unmanaged<int, int, int*, int*, void*, void>)finder("glGetProgramBinary"); binPut = (delegate* unmanaged<int, int, void*, int, void>)finder("glProgramBinary"); progSet = (delegate* unmanaged<int, int, int, void>)finder("glProgramParameteri");
        string S(int n) => Marshal.PtrToStringUTF8((nint)getString(n)) ?? ""; chip = S(0x1F00) + "|" + S(0x1F01) + "|" + S(0x1F02); if (binGet != null && binPut != null && progSet != null) { int n = 0; intGet(0x87FE, &n); binaries = n > 0; } int all = 0; intGet(0x821D, &all); for (int i = 0; i < all; i++) { var e = Marshal.PtrToStringUTF8((nint)strGet(0x1F03, i)); if (e is "GL_KHR_parallel_shader_compile" or "GL_ARB_parallel_shader_compile") beside = true; } }
    /// A name for one program on this chip.
    internal static string KeyOf(string vs, string fs, string[] keep) => Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(string.Join('\0', chip, vs, fs, string.Join(',', keep ?? [])))));
    /// A program from what was kept of it, or 0.
    internal static int FromStore(byte[] d) { if (!binaries || d == null || d.Length < 8) return 0; int p = createProgram(), ok = 0; fixed (byte* b = d) binPut(p, BitConverter.ToInt32(d, 0), b + 4, d.Length - 4); getProgramiv(p, 0x8B82, &ok); while (getError() != 0) { } if (ok != 0) { Live.Program.Add(p); return p; } deleteProgram(p); return 0; }
    internal static byte[] ToStore(int p) { if (!binaries) return null; int n = 0, f = 0, got = 0; getProgramiv(p, 0x8741, &n); if (n <= 0 || n > 8 << 20) return null; var d = new byte[n + 4]; fixed (byte* b = d) binGet(p, n, &got, &f, b + 4); while (getError() != 0) { } if (got <= 0) return null; BitConverter.GetBytes(f).CopyTo(d, 0); return got == n ? d : d[..(got + 4)]; }
    /// Hands the text of a program to the driver without waiting for it.
    internal static (int p, int v, int f) Begin(string vs, string fs, string[] keep) { int Part(int type, string src) { int s = createShader(type); var b = Encoding.UTF8.GetBytes(src); fixed (byte* p_ = b) { byte* q = p_; int l = b.Length; shaderSource(s, 1, &q, &l); } compileShader(s); return s; } int p = createProgram(), v = Part(0x8B31, vs), f = Part(0x8B30, fs); if (binaries) progSet(p, 0x8257, 1); attachShader(p, v); attachShader(p, f); if (keep != null) { var ptr = stackalloc byte*[keep.Length]; for (int i = 0; i < keep.Length; i++) ptr[i] = (byte*)Marshal.StringToCoTaskMemUTF8(keep[i]); tfVaryings(p, keep.Length, ptr, 0x8C8C); linkProgram(p); for (int i = 0; i < keep.Length; i++) Marshal.FreeCoTaskMem((nint)ptr[i]); } else linkProgram(p); return (p, v, f); }
    /// Whether the driver works on several programs at once and tells when one is done.
    internal static bool Beside => beside; internal static bool Finished(int p) { if (!beside) return true; int ok = 0; getProgramiv(p, 0x91B1, &ok); return ok != 0; }
    /// Takes the program once it is done. 0 when its text was wrong.
    internal static int End((int p, int v, int f) w) { int ok = 0; getProgramiv(w.p, 0x8B82, &ok); deleteShader(w.v); deleteShader(w.f); if (ok != 0) { Live.Program.Add(w.p); return w.p; } deleteProgram(w.p); return 0; }
}
/// The finished programs, and the list of those that a project uses.
public static class ShaderStore {
    /// Where finished programs lie. Null keeps none.
    public static string folder; static readonly Dictionary<string, int> ready = new(); static int epoch; static readonly ConcurrentDictionary<string, byte> writing = new();
    /// How many came from the store since the start, for the reports.
    public static int Taken { get; private set; }
    static string At(string k) => Path.Combine(folder, k[..2], k);
    static byte[] Read(string k) { try { return folder != null && File.Exists(At(k)) ? File.ReadAllBytes(At(k)) : null; } catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; } }
    internal static int Take(string vs, string fs, string[] keep, out string key) { key = null; if (epoch != GL.epoch) { epoch = GL.epoch; ready.Clear(); } if (folder == null && ready.Count == 0) return 0; key = GL.KeyOf(vs, fs, keep); if (ready.Remove(key, out var p)) return p; p = GL.FromStore(Read(key)); if (p != 0) Taken++; return p; }
    internal static void Keep(int p, string key) { if (folder == null || key == null || !writing.TryAdd(key, 0)) return; var d = GL.ToStore(p); if (d == null) { writing.TryRemove(key, out _); return; } var f = At(key); Task.Run(() => { try { Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllBytes(f + ".part", d); File.Move(f + ".part", f, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } finally { writing.TryRemove(key, out _); } }); }
    /// Throws away what has not been used for long, or belongs to a driver that is gone.
    public static void Tidy() { var at = folder; if (at == null) return; Task.Run(() => { try { if (!Directory.Exists(at)) return; var all = new DirectoryInfo(at).GetFiles("*", SearchOption.AllDirectories).OrderByDescending(x => x.LastWriteTimeUtc).ToList(); long sum = 0; foreach (var x in all) { sum += x.Length; if (sum > 96 << 20 || x.LastWriteTimeUtc < DateTime.UtcNow.AddDays(-60)) x.Delete(); } } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }); }
    // --- which programs a project uses
    public sealed record Text(string name, string vs, string fs, string[] keep);
    /// Counts up while programs are noted. 0 notes nothing.
    internal static int turn; static readonly List<ShaderProgram> noted = new(); internal static void Note(ShaderProgram p) { if (noted.Count < 700) noted.Add(p); } static int turns;
    public static void Listen(bool on) { if (on) { noted.Clear(); turn = ++turns; } else turn = 0; }
    /// The programs used since listening began, together with those known before.
    public static List<Text> Used => noted.Where(p => p.Ready).Select(p => new Text(p.Name, p.VertexText, p.FragmentText, p.feedback)).ToList();
    /// Several lists as one file, the first ones first.
    public static byte[] Pack(List<Text> l, byte[] before) { foreach (var x in Unpack(before)) l.Add(x); var seen = new HashSet<string>(); l = l.Where(x => seen.Add(x.vs + "\0" + x.fs)).Take(600).ToList(); if (l.Count == 0) return null; using var o = new MemoryStream(); using (var w = new BinaryWriter(new BrotliStream(o, System.IO.Compression.CompressionLevel.Fastest, true), Encoding.UTF8)) { w.Write("S3SH1"); w.Write(l.Count); foreach (var x in l) { w.Write(x.name ?? ""); w.Write(x.vs); w.Write(x.fs); w.Write(x.keep?.Length ?? 0); foreach (var k in x.keep ?? []) w.Write(k); } } return o.ToArray(); }
    public static List<Text> Unpack(byte[] d) { var o = new List<Text>(); if (d == null) return o; try { using var r = new BinaryReader(new BrotliStream(new MemoryStream(d), CompressionMode.Decompress), Encoding.UTF8); if (r.ReadString() != "S3SH1") return o; for (int n = r.ReadInt32(); n > 0; n--) { var name = r.ReadString(); var vs = r.ReadString(); var fs = r.ReadString(); var k = new string[r.ReadInt32()]; for (int i = 0; i < k.Length; i++) k[i] = r.ReadString(); o.Add(new(name, vs, fs, k.Length == 0 ? null : k)); } } catch (Exception e) when (e is IOException or InvalidDataException) { } return o; }
    /// Makes programs ahead of time, a little with each step. Gives how far it is.
    public static IEnumerable<float> Make(List<Text> l, double most) {
        if (epoch != GL.epoch) { epoch = GL.epoch; ready.Clear(); } var w = System.Diagnostics.Stopwatch.StartNew(); var bite = System.Diagnostics.Stopwatch.StartNew(); var run = new List<(string key, (int, int, int) w)>(); int done = 0, side = GL.Beside ? 12 : 1;
        for (int i = 0; i < l.Count || run.Count > 0;) {
            if (w.Elapsed.TotalSeconds > most && i < l.Count) i = l.Count;
            while (i < l.Count && run.Count < side) { var x = l[i++]; var (vs, fs) = ShaderProgram.Whole(x.vs, x.fs, false); var key = GL.KeyOf(vs, fs, x.keep); if (ready.ContainsKey(key)) { done++; continue; } int p = GL.FromStore(Read(key)); if (p != 0) { Taken++; ready[key] = p; done++; if (bite.ElapsedMilliseconds > 12) break; continue; } run.Add((key, GL.Begin(vs, fs, x.keep))); }
            bool any = false; for (int k = run.Count - 1; k >= 0; k--) if (GL.Finished(run[k].w.Item1)) { any = true; int p = GL.End(run[k].w); if (p != 0) { ready[run[k].key] = p; Keep(p, run[k].key); } run.RemoveAt(k); done++; }
            if (any && bite.ElapsedMilliseconds < 12) continue; yield return done / (float)Math.Max(1, l.Count); bite.Restart(); }
        yield return 1; }
}
