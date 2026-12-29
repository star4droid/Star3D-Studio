using System; using System.Collections.Generic; using System.Threading; using System.Threading.Tasks;
namespace Star3D;
/// Decodes and packs pictures beside the drawing. The editor switches it on: a picture that is not ready yet shows a plain color for a moment and nothing waits for it.
public static class PictureWork {
    public static bool on; /// Something came that is not on the screen yet.
    public static event Action Arrived; static readonly SemaphoreSlim gate = new(Math.Clamp(Environment.ProcessorCount / 3, 1, 3)); static int asked, done; static readonly object key = new();
    /// How many pictures are still being made, and how many were asked for since the last time nothing was left.
    public static int Left { get { lock (key) return asked - done; } } public static float At { get { lock (key) return asked == 0 ? 1 : done / (float)asked; } } public static (int done, int all) Count { get { lock (key) return (done, asked); } }
    internal static Task Do(Action a) { lock (key) { if (asked == done) asked = done = 0; asked++; } return Task.Run(async () => { await gate.WaitAsync(); try { a(); } catch (Exception e) { Debug.LogError("A picture could not be prepared: " + e.Message); } finally { gate.Release(); lock (key) done++; Arrived?.Invoke(); } }); }
    /* sending large pictures to the chip takes its time too, so each frame sends only some */ static long spent; /// Called before each picture of the screen.
    public static void Frame() => spent = 0;
    internal static bool May() => spent < 14; internal static void Spent(long ms) => spent += ms; internal static bool waits; public static bool Waits { get { var w = waits; waits = false; return w; } }
}
public sealed partial class Texture2D {
    Task job; bool stand; byte[] fresh; static readonly byte[] plain = [118, 118, 122, 255], flat = [128, 128, 255, 255];
    /// True when the picture has to wait for its turn; a plain dot stands for it then.
    bool Standing() {
        if (!PictureWork.on || half != null || again == null || againOf != stamp) return false; if (job is { IsCompleted: false }) return Dot(); if (fresh != null) { held ??= fresh; fresh = null; }
        bool pack = squeeze != TextureCompression.None && key != null && packs != null;
        if (job == null && (pack ? held == null && !Kept() || held != null && !Kept() && width * height > 65536 : held == null && width * height > 16384)) { var how = again; string to = key; job = PictureWork.Do(() => { var d = how(); if (d == null || d.Length < width * height * 4) return; if (pack) Store(to, PackAll(2, d)); else fresh = d; }); return Dot(); }
        if (width * height > 65536 && !PictureWork.May()) { PictureWork.waits = true; return Dot(); } return false; }
    bool Kept() => GameFiles.Current is GamePack || PackFile is { } f && System.IO.File.Exists(f);
    bool Dot() { if (!stand) { stand = true; GL.TexImage(0, lin ? 32856 : 35907, 1, 1, 6408, 5121, lin ? flat : plain); GL.TexParam(10241, 9728); GL.TexParam(10240, 9728); } sent = stamp - 1; return true; }
}
