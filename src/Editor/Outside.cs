// What another app changed in the files of a project while the editor was away.
using Avalonia.Threading;
namespace Star3D.Editor;
public static class Outside {
    static readonly HashSet<string> changed = new(); static bool front = true, taking; static DispatcherTimer soon;
    /// Whether the project that is open lies in this folder or is it.
    public static bool Open(string path) => Project.Current is { } p && Root.Now?.Main != null && (p.Root == path || p.Root.StartsWith(path + "/", StringComparison.Ordinal));
    /// Called from any thread with the full path of a file or folder.
    public static void Add(string path) { lock (changed) changed.Add(path); Dispatcher.UIThread.Post(Soon); }
    /// The editor came to the front, or went away.
    public static void Front(bool yes) { front = yes; if (yes) Soon(); }
    static void Soon() { lock (changed) if (changed.Count == 0) return; if (soon == null) { soon = new() { Interval = TimeSpan.FromMilliseconds(700) }; soon.Tick += (_, _) => { soon.Stop(); _ = Take(); }; } soon.Stop(); soon.Start(); }
    /// Takes in what changed. A running game goes on with what it had until it is stopped.
    public static async Task Take() {
        if (!front || taking || Root.Now is not { } root) return; if (root.Main is not { } m) { lock (changed) changed.Clear(); root.Listed(); return; } if (EditorState.Playing || Project.Current.Compiling || WaitBox.Open) { Soon(); return; }
        taking = true; try {
            string[] l; lock (changed) { l = changed.ToArray(); changed.Clear(); } var p = Project.Current; var mine = l.Where(x => x == p.Root || x.StartsWith(p.Root + "/", StringComparison.Ordinal)).ToArray(); if (mine.Length == 0) return;
            if (mine.Any(x => x == Path.Combine(p.Root, "ProjectSettings.json"))) { if (EditorState.Dirty && await Main.AskSave() is var r) { if (r == null) return; if (r == true) EditorState.Save(); } p.Frozen = true; await root.OpenProject(p.Root); return; }
            mine = mine.Where(x => x == p.AssetsDir || x.StartsWith(p.AssetsDir + "/", StringComparison.Ordinal)).ToArray(); if (mine.Length == 0) return;
            using var w = Works.Begin(L.T("Taking in changed files")); await Works.Breathe(); m.CodeChanged(); p.Scan(); var now = new HashSet<string>(); foreach (var x in mine) { var f = x.EndsWith(".meta") ? x[..^5] : x; if (Directory.Exists(f)) foreach (var y in Directory.EnumerateFiles(f, "*", SearchOption.AllDirectories)) now.Add(p.Rel(y)); else now.Add(p.Rel(f)); }
            bool code = false, things = false, scene = false; foreach (var rel in now) { if (rel.EndsWith(".cs") || rel.EndsWith(".vgraph") || rel.EndsWith(".dll") || rel.EndsWith(".asmdef")) { code = true; continue; } if (rel == EditorState.ScenePath) { scene = true; continue; } if (p.GuidOf(rel) is { } g) { var had = Assets.Loaded.Any(a => a.guid == g || a.guid?.StartsWith(g + "#", StringComparison.Ordinal) == true); await Task.Run(() => p.Ahead(g, rel)); if (had) { Assets.Forget(g); things = true; } } }
            if (scene && File.Exists(p.Full(EditorState.ScenePath))) { if (!EditorState.Dirty || await Ui.Confirm(L.T("Another app changed this scene"), L.T("Your own changes in it are not saved yet. Open the changed scene without them?"), L.T("Open"))) { EditorState.OpenScene(EditorState.ScenePath); things = false; } }
            if (things) EditorState.SwapAssets(); m.Refresh(); if (code) await m.Compile(); else await m.ImportScripts();
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Debug.LogException(e); } finally { taking = false; lock (changed) if (changed.Count > 0) Soon(); } }
}
