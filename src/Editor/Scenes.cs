using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json.Nodes; using Star3D.UI; using UnityEditor.SceneManagement;
namespace Star3D.Editor;
/// Several scenes open beside each other. One of them is the active one: new objects and the light settings belong to it.
public static partial class EditorState {
    const char Sheet = '\u0002', Cell = '\u0001'; sealed record Part_(string key, string path, string name, bool dirty, string json);
    static Scene[] Open_ => Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).ToArray(); /// The scenes that are open for editing, in the order of the tree.
    public static Scene[] Scenes => Open_; static string KeyOf(Scene s) => s.key ??= Guid.NewGuid().ToString("N");
    /// Everything that is open as one text: the number of the active scene, then each scene with its file.
    static string Whole() { var all = Open_; return Array.IndexOf(all, Scene) + string.Concat(all.Select(s => Sheet + KeyOf(s) + Cell + s.path + Cell + s.name + Cell + SceneFile.Write(s))); }
    static (int active, List<Part_> parts) Cut(string whole) { var l = whole.Split(Sheet); return (int.Parse(l[0]), l.Skip(1).Select(x => { var c = x.Split(Cell, 4); return new Part_(c[0], c[1] == "" ? null : c[1], c[2], false, c[3]); }).ToList()); }
    static Scene Made(Part_ p, bool dirty) { var s = SceneFile.Read(p.json); s.key = p.key; s.path = p.path; s.name = p.name; s.isDirty = dirty; return s; }
    static void CloseAll() { foreach (var s in Open_) Close(s); }
    /// Closes what is open and opens this text in its place: all scenes of it, or one scene alone.
    static void Replace(string text) {
        if (text[0] == '{') { CloseAll(); var s = SceneFile.Read(text); s.path = ScenePath; s.name = Path.GetFileNameWithoutExtension(ScenePath ?? "Untitled"); s.isDirty = Dirty; SceneManager.Open(s); s.Wake(); }
        else { var (active, parts) = Cut(text); var dirty = Open_.Where(s => s.isDirty && s.key != null).Select(s => s.key).ToHashSet(); CloseAll(); bool first = true; Scene now = null; for (int i = 0; i < parts.Count; i++) { var s = Made(parts[i], dirty.Contains(parts[i].key)); if (first) SceneManager.Open(s); else SceneManager.Add(s); first = false; if (i == active) now = s; } if (now != null) SceneManager.SetActiveScene(now); ScenePath = Scene.path; foreach (var s in Open_) s.Wake(); }
        SceneReplaced?.Invoke(); HierarchyChanged?.Invoke(); }
    /// Brings every open scene back to what this text says of it. Scenes that were opened later stay as they are.
    static void Return(string now, string want, out SceneFile.Changes small) {
        small = null; var was = Cut(now).parts.ToDictionary(p => p.key, p => p.json); var other = Cut(want).parts.Where(p => was.TryGetValue(p.key, out var j) && j != p.json).ToList(); if (other.Count == 0) { small = new(); return; }
        if (other.Count == 1 && Open_.First(s => s.key == other[0].key) is var one && SceneFile.Patch(one, was[one.key], other[0].json) is { } ch) { one.isDirty = true; small = ch; return; }
        foreach (var p in other) { var old = Open_.First(s => s.key == p.key); Close(old); var s = Made(p with { path = old.path, name = old.name }, true); SceneManager.Exchange(old, s); s.Wake(); } SceneReplaced?.Invoke(); HierarchyChanged?.Invoke(); }
    /// After a change: the scenes that differ have something to save.
    static void Mark(byte[] before, byte[] after) { var a = Cut(Unpack(before)).parts.ToDictionary(p => p.key, p => p.json); foreach (var p in Cut(Unpack(after)).parts) if (!a.TryGetValue(p.key, out var j) || j != p.json) if (Open_.FirstOrDefault(s => s.key == p.key) is { } s) s.isDirty = true; }
    static bool CanOpen => !Playing && PrefabPath == null && Scene != null;
    /// Opens another scene next to the ones that are open.
    public static Scene OpenBeside(string rel) { if (!CanOpen) return null; if (SceneManager.GetSceneByPath(rel) is { } here) return here; string j; try { j = File.ReadAllText(Project.Current.Full(rel)); } catch (IOException e) { Debug.LogError(e.Message); return null; } LeavePreview(); End(); EditorSceneManager.Told("opening+", rel); return Beside(Fresh_(j), rel, false); }
    static Scene Beside(string json, string rel, bool dirty) { var s = SceneFile.Read(json); s.path = rel; s.name = Path.GetFileNameWithoutExtension(rel ?? "Untitled"); s.isDirty = dirty; KeyOf(s); SceneManager.Add(s); s.Wake(); if (dirty) SetDirty(true); HierarchyChanged?.Invoke(); SceneReplaced?.Invoke(); EditorSceneManager.Told("opened+", rel, s); return s; }
    /// A new scene without a file next to the others. Only one scene without a file can be open.
    public static Scene NewBeside(bool full) { if (!CanOpen) return null; if (Open_.Any(s => s.path == null)) { Ui.Toast(L.T("Save the scene that has no file first")); return null; } LeavePreview(); End(); return Beside(Fresh_(full ? SceneFile.Write(Project.DefaultScene()) : SceneFile.Write(new Scene())), null, true); }
    /// Takes a scene away from the open ones. What was not saved in it is lost.
    public static bool CloseBeside(Scene s) { var all = Open_; if (!CanOpen || all.Length < 2 || !all.Contains(s)) return false; LeavePreview(); End(); EditorSceneManager.Told("closing", s.path, s); var gone = s.Everything().Select(g => g.fileId).ToHashSet(); sel.RemoveAll(gone.Contains); Close(s); if (s == Scene) SceneManager.SetActiveScene(all.First(x => x != s)); SceneManager.Drop(s); ScenePath = Scene.path; SetDirty(Open_.Any(x => x.isDirty)); HierarchyChanged?.Invoke(); SelectionChanged?.Invoke(); SceneReplaced?.Invoke(); EditorSceneManager.Told("closed", s.path, s); return true; }
    public static void Activate(Scene s) { if (Playing) { SceneManager.SetActiveScene(s); HierarchyChanged?.Invoke(); return; } if (!CanOpen || s == Scene || !Open_.Contains(s)) return; LeavePreview(); End(); SceneManager.SetActiveScene(s); ScenePath = s.path; Project.Current.Settings["last"] = s.path; HierarchyChanged?.Invoke(); SceneReplaced?.Invoke(); }
    /// Reads the file again and forgets what was not saved.
    public static void Discard(Scene s) { if (!CanOpen || s.path == null) return; string j; try { j = File.ReadAllText(Project.Current.Full(s.path)); } catch (IOException e) { Debug.LogError(e.Message); return; } LeavePreview(); Begin(L.T("Discard changes")); var gone = s.Everything().Select(g => g.fileId).ToHashSet(); Close(s); var n = Made(new(KeyOf(s), s.path, s.name, false, Fresh_(j)), false); SceneManager.Exchange(s, n); n.Wake(); End(); n.isDirty = false; SetDirty(Open_.Any(x => x.isDirty)); HierarchyChanged?.Invoke(); SceneReplaced?.Invoke(); SelectionChanged?.Invoke(); }
    static bool Write(Scene s) { EditorSceneManager.Told("saving", s.path, s); Project.Write(Project.Current.Full(s.path), SceneFile.Write(s)); s.isDirty = false; EditorSceneManager.Told("saved", s.path, s); return true; }
    /// Saves one of the open scenes in its file.
    public static bool Save(Scene s) { if (Playing || PrefabPath != null || s.path == null) return false; LeavePreview(); try { if (!UnityEditor.AssetModificationProcessor.Saving([s.path]).Contains(s.path)) return false; Write(s); SetDirty(Open_.Any(x => x.isDirty)); HierarchyChanged?.Invoke(); return true; } catch (IOException e) { Debug.LogError("The scene was not saved: " + e.Message); return false; } }
    /// Moves objects out of their parents and into a scene.
    public static void MoveTo(Scene s, IEnumerable<GameObject> l) { foreach (var g in l) { if (g.transform.parent != null) g.transform.SetParent(null); if (g.scene != s) SceneManager.MoveGameObjectToScene(g, s); } }
    /// Two files can hold the same numbers when one was copied from the other. The one that comes later gets new ones.
    static string Fresh_(string json) {
        var used = new HashSet<long>(); foreach (var g in Open_.SelectMany(s => s.Everything())) { used.Add(g.fileId); foreach (var c in g.GetComponents<Component>()) if (c != null) used.Add(c.fileId); } var d = JsonNode.Parse(json).AsObject(); var map = new Dictionary<long, long>(); if (d["objects"] is not JsonArray objects) return json;
        void Need(JsonNode n) { if (n is JsonValue v && v.TryGetValue(out long id) && used.Contains(id) && !map.ContainsKey(id)) { long now; do now = System.Random.Shared.NextInt64(1, 1L << 50); while (!used.Add(now)); map[id] = now; } }
        foreach (var o in objects) { Need(o["id"]); foreach (var k in new[] { "components", "added" }) foreach (var c in o[k] as JsonArray ?? new()) Need(c["id"]); foreach (var (_, v) in o["ids"] as JsonObject ?? new()) Need(v); } if (map.Count == 0) return json;
        void Put(JsonObject o, string k) { if (o[k] is JsonValue v && v.TryGetValue(out long id) && map.TryGetValue(id, out var now)) o[k] = now; } void Refs(JsonNode n) { if (n is JsonArray a) foreach (var x in a) Refs(x); else if (n is JsonObject o) { if (o.Count == 1 && o.ContainsKey("id")) Put(o, "id"); else foreach (var (_, v) in o) Refs(v); } }
        foreach (var n in objects) { var o = n.AsObject(); Put(o, "id"); Put(o, "parent"); foreach (var k in new[] { "components", "added" }) foreach (var c in o[k] as JsonArray ?? new()) { Put(c.AsObject(), "id"); Refs(c["data"]); } if (o["ids"] is JsonObject ids) foreach (var k in ids.Select(x => x.Key).ToArray()) Put(ids, k); if (o["mods"] is JsonObject mods) foreach (var (_, m) in mods) Refs(m["data"]); } Refs(d["render"]); return d.ToJsonString(); }
}
