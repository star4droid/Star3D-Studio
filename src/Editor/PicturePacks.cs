using System.Text.Json.Nodes;
namespace Star3D.Editor;
/// Packs the pictures of a project for the graphics chip ahead of time, several at once, so that the first game does not wait for each of them.
static class PicturePacks {
    public static async Task Make(IEnumerable<string> files, Action<string, float> say) { var p = Project.Current; var l = files.Where(GameFiles.IsImage).Select(f => (f, m: p.Info(f)?.DeepClone() as JsonObject)).Where(x => x.m != null && TextureImport.Of(x.m) is { compression: not TextureCompression.None }).ToList(); if (l.Count == 0 || Texture2D.packs == null) return; int done = 0; string at = ""; var q = new System.Collections.Concurrent.ConcurrentQueue<(string f, JsonObject m)>(l); int n = Math.Clamp(Environment.ProcessorCount - 1, 1, 4);
        var work = Enumerable.Range(0, n).Select(_ => Task.Run(() => { while (q.TryDequeue(out var x)) { try { at = x.f; var d = File.ReadAllBytes(p.Full(x.f)); if (TextureImport.Of(x.m).Make(d, x.m, later: true) is Texture2D t) { t.FromFile(() => TextureImport.Of(x.m).Make(d, x.m) is Texture2D k && k.width == t.width && k.height == t.height ? k.Dots : null); t.Prepare(1); } } catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or OutOfMemoryException) { Debug.LogWarning(x.f + ": " + e.Message); } Interlocked.Increment(ref done); } })).ToArray(); var all = Task.WhenAll(work);
        while (!all.IsCompleted) { say(System.IO.Path.GetFileName(at), (float)done / l.Count); await Task.WhenAny(all, Task.Delay(120)); } await all; }
}
