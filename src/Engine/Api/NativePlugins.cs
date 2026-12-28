// Libraries written in C or C++ (.so files) that scripts call with [DllImport("name")].
using System; using System.Collections.Generic; using System.IO; using System.Reflection; using System.Runtime.InteropServices;
namespace Star3D;
public static class NativePlugins { /// Set by the editor: the file of a library of the project, by its plain name.
    public static Func<string, string> Find; static readonly Dictionary<string, IntPtr> open = new();
    /// "libfoo.so", "foo.so" and "foo" are the same library.
    public static string Plain(string n) { n = Path.GetFileName(n); if (n.EndsWith(".so")) n = n[..^3]; return n.StartsWith("lib") ? n[3..] : n; }
    /// What a library was built for: "arm64", "x64", "arm", "x86", or null when it is no such file.
    public static string Machine(string file) { try { using var f = File.OpenRead(file); Span<byte> b = stackalloc byte[20]; return f.ReadAtLeast(b, 20, false) < 20 ? null : Machine(b); } catch (IOException) { return null; } }
    public static string Machine(ReadOnlySpan<byte> b) => b.Length < 20 || b[0] != 0x7f || b[1] != 'E' || b[2] != 'L' || b[3] != 'F' ? null : (b[18] | b[19] << 8) switch { 183 => "arm64", 62 => "x64", 40 => "arm", 3 => "x86", _ => null };
    public static void Join(Assembly a) { try { NativeLibrary.SetDllImportResolver(a, Resolve); } catch (InvalidOperationException) { } }
    static IntPtr Resolve(string name, Assembly by, DllImportSearchPath? where) { if (name is "__Internal" or "c" or "libc") return IntPtr.Zero; var n = Plain(name); lock (open) { if (open.TryGetValue(n, out var h)) return h; if (Find?.Invoke(n) is { } f) { if (!NativeLibrary.TryLoad(f, out h)) throw new DllNotFoundException($"{Path.GetFileName(f)} could not be opened. It may need another library, or be built for another kind of device."); } else if (Find != null || !NativeLibrary.TryLoad("lib" + n + ".so", out h)) return IntPtr.Zero; return open[n] = h; } }
}
