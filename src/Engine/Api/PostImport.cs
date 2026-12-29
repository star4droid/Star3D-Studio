// What the import scripts of a project (AssetPostprocessor) do to a file after it was read. The scripts run in the editor only, so what they changed is kept beside the project and goes into finished games.
using System; using System.Collections.Generic; using System.IO; using System.IO.Compression; using System.Linq; using System.Reflection; using System.Text; using System.Text.Json.Nodes; using UnityEditor;
namespace Star3D;
/// The changes that scripts made to a model: its objects as a prefab, and the parts of its meshes that differ.
static class ModelChanges {
    const int V = 1, N = 2, T = 4, C = 8, W = 16, I = 32, U0 = 64;
    sealed class Seen { public int count; public Dictionary<int, int> hash = new(); }
    static int Of<A>(A[] a) where A : unmanaged { if (a == null || a.Length == 0) return 0; var h = new HashCode(); h.AddBytes(System.Runtime.InteropServices.MemoryMarshal.AsBytes<A>(a)); return h.ToHashCode(); }
    static Vector4[] Uv(Mesh m, int i) { var l = new List<Vector4>(); m.GetUVs(i, l); return l.ToArray(); }
    static Seen Look(Mesh m) { var s = new Seen { count = m.vertexCount }; s.hash[V] = Of(m.vertices); s.hash[N] = Of(m.normals); s.hash[T] = Of(m.tangents); s.hash[C] = Of(m.colors); s.hash[W] = HashCode.Combine(Of(m.boneWeights), Of(m.bindposes)); var h = new HashCode(); for (int i = 0; i < m.subMeshCount; i++) { h.Add(Of(m.GetIndices(i))); h.Add(m.GetTopology(i)); } s.hash[I] = h.ToHashCode(); for (int i = 0; i < 8; i++) s.hash[U0 << i] = Of(Uv(m, i)); return s; }
    /// How the model is before the scripts touch it.
    internal sealed class Before { internal string json; internal Dictionary<string, object> meshes = new(); }
    internal static Before Take(ModelAsset m) { var b = new Before { json = SceneFile.WritePrefab(m.Root) }; foreach (var (k, a) in m.Parts) if (a is Mesh x) b.meshes[k] = Look(x); return b; }
    /// What differs now, or null when nothing does.
    internal static byte[] Differ(ModelAsset m, Before b) {
        var json = SceneFile.WritePrefab(m.Root); if (json == b.json) json = ""; else { /* what points to a thing in this same model does so without naming the model */ var tree = JsonNode.Parse(json); void Own(JsonNode x) { if (x is JsonArray l) foreach (var y in l) Own(y); else if (x is JsonObject q) { if (q["id"] != null && q["guid"] is JsonValue gv && gv.TryGetValue(out string gs) && gs == m.guid) q.Remove("guid"); foreach (var (_, y) in q) Own(y); } } Own(tree); json = tree.ToJsonString(); } using var o = new MemoryStream(); using (var w = new BinaryWriter(new BrotliStream(o, System.IO.Compression.CompressionLevel.Fastest, true), Encoding.UTF8)) { int n = 0; var changed = new List<(string k, Mesh x, int bits)>();
            foreach (var (k, a) in m.Parts) { if (a is not Mesh x || !b.meshes.TryGetValue(k, out var was)) continue; var now = Look(x); var old = (Seen)was; int bits = 0; foreach (var (bit, h) in now.hash) if (now.count != old.count || h != old.hash[bit]) bits |= bit; if (bits != 0) { changed.Add((k, x, bits)); n++; } }
            if (n == 0 && json == "") return null; w.Write("S3DPOST1"); w.Write(json); w.Write(n); foreach (var (k, x, bits) in changed) { w.Write(k); w.Write(bits); w.Write(x.vertexCount); if ((bits & V) != 0) Put(w, x.vertices); if ((bits & N) != 0) Put(w, x.normals); if ((bits & T) != 0) Put(w, x.tangents); if ((bits & C) != 0) Put(w, x.colors); if ((bits & W) != 0) { Put(w, x.boneWeights); Put(w, x.bindposes); } for (int i = 0; i < 8; i++) if ((bits & U0 << i) != 0) Put(w, Uv(x, i)); if ((bits & I) != 0) { w.Write(x.subMeshCount); for (int i = 0; i < x.subMeshCount; i++) { w.Write((int)x.GetTopology(i)); Put(w, x.GetIndices(i)); } } } }
        return o.ToArray(); }
    /// The objects as text, to find the files they lead to.
    internal static string Json(byte[] d) { using var r = new BinaryReader(new BrotliStream(new MemoryStream(d), CompressionMode.Decompress), Encoding.UTF8); return r.ReadString() == "S3DPOST1" ? r.ReadString() : ""; }
    static void Put<A>(BinaryWriter w, A[] a) where A : unmanaged { w.Write(a.Length); w.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes<A>(a)); }
    static A[] Get<A>(BinaryReader r) where A : unmanaged { int n = r.ReadInt32(); if (n < 0 || n > 1 << 26) throw new InvalidDataException("The kept changes of a model are damaged"); var a = new A[n]; r.BaseStream.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes<A>(a)); return a; }
    /// Puts the kept changes on a model that was just read, and gives the object it consists of then.
    internal static GameObject Put(ModelAsset m, GameObject root, byte[] d) {
        using var r = new BinaryReader(new BrotliStream(new MemoryStream(d), CompressionMode.Decompress), Encoding.UTF8); if (r.ReadString() != "S3DPOST1") return root; var json = r.ReadString(); int n = r.ReadInt32();
        for (int k = 0; k < n; k++) { var x = m.Part(r.ReadString()) as Mesh ?? new Mesh(); int bits = r.ReadInt32(), count = r.ReadInt32(); if (count != x.vertexCount) x.Clear(); if ((bits & V) != 0) x.vertices = Get<Vector3>(r); if ((bits & N) != 0) x.normals = Get<Vector3>(r); if ((bits & T) != 0) x.tangents = Get<Vector4>(r); if ((bits & C) != 0) x.colors = Get<Color>(r); if ((bits & W) != 0) { x.boneWeights = Get<BoneWeight>(r); x.bindposes = Get<Matrix4x4>(r); } for (int i = 0; i < 8; i++) if ((bits & U0 << i) != 0) x.SetUVs(i, Get<Vector4>(r).ToList()); if ((bits & I) != 0) { int subs = r.ReadInt32(); x.subMeshCount = subs; for (int i = 0; i < subs; i++) { var top = (MeshTopology)r.ReadInt32(); x.SetIndices(Get<int>(r), top, i); } } if ((bits & V) != 0) x.RecalculateBounds(); }
        if (json == "") return root; var s = new Scene(); SceneFile.Fill(s, JsonNode.Parse(json).AsObject(), m); if (s.roots.Count == 0) return root; var g = s.roots[0]; foreach (var o in s.Everything().ToArray()) o.owner = null; g.assetGuid = m.guid; return g; }
}
/// Runs the import scripts over files, once for each version of the scripts and of the file.
public static class PostImport {
    sealed class Words { readonly StringBuilder b = new(); public void Add(string s) => b.Append(s).Append((char)1); public override string ToString() => Convert.ToHexString(System.Security.Cryptography.MD5.HashData(Encoding.UTF8.GetBytes(b.ToString()))); }
    static string Print(string s) => Convert.ToHexString(System.Security.Cryptography.MD5.HashData(Encoding.UTF8.GetBytes(s))); /// The text of a prefab with what scripts changed in it, as long as the file is still the one they saw.
    internal static string Prefab(byte[] kept, string text) { if (kept == null) return text; var s = Encoding.UTF8.GetString(kept); return s.StartsWith(Print(text), StringComparison.Ordinal) ? s[32..] : text; }
    const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly string[] models = ["OnAssignMaterialModel", "OnPostprocessMeshHierarchy", "OnPostprocessGameObjectWithUserProperties", "OnPostprocessAnimation", "OnPostprocessModel", "OnPostprocessMaterial"], pictures = ["OnPostprocessTexture", "OnPostprocessSprites", "OnPostprocessCubemap"], sounds = ["OnPostprocessAudio"], prefabs = ["OnPostprocessPrefab"];
    static string[] Kinds(string f) => ModelData.Is(f) && !f.EndsWith(".glb") && !f.EndsWith(".gltf") ? models : GameFiles.IsImage(f) ? pictures : GameFiles.IsSound(f) ? sounds : f.EndsWith(".prefab") ? prefabs : null;
    static MethodInfo Way(Type t, string n) => t.GetMethod(n, Any); static List<Type> For(string[] names) => AssetPostprocessor.All.Where(t => names.Any(n => Way(t, n) != null)).ToList();
    /// Where the kept changes of a file lie. Set by the editor.
    internal static string folder; static JsonObject stamps; static string List => Path.Combine(folder, "list.json"); static string At(string guid) => Path.Combine(folder, guid + ".s3i");
    public static void Folder(string f) { folder = f; stamps = null; }
    static JsonObject Stamps { get { if (stamps != null) return stamps; try { if (File.Exists(List)) stamps = JsonNode.Parse(File.ReadAllText(List)) as JsonObject; } catch (Exception e) when (e is IOException or System.Text.Json.JsonException) { } return stamps ??= new(); } }
    internal static byte[] Kept(string guid) { try { return folder != null && guid != null && File.Exists(At(guid)) ? File.ReadAllBytes(At(guid)) : null; } catch (IOException) { return null; } }
    static string Stamp(GameFiles g, string f, List<Type> by) { var info = g.Info(f); var h = new Words(); h.Add("2"); foreach (var t in by.OrderBy(t => t.FullName)) { h.Add(t.FullName); h.Add(((AssetPostprocessor)Activator.CreateInstance(t, true)).GetVersion().ToString()); } h.Add(g.Size(f).ToString()); foreach (var k in new[] { "model", "sheet", "texture", "type", "import" }) h.Add(info?[k]?.ToJsonString() ?? ""); return h.ToString(); }
    /// The files that the scripts have not seen in their present state.
    public static List<string> Waiting() { var g = GameFiles.Current; var o = new List<string>(); if (g == null || folder == null) return o; var all = AssetPostprocessor.All.ToList(); var by = new Dictionary<string[], List<Type>>(); foreach (var k in new[] { models, pictures, sounds, prefabs }) by[k] = For(k); bool none = by.Values.All(l => l.Count == 0); if (none && Stamps.Count == 0) return o;
        foreach (var f in g.All.ToArray()) { if (Kinds(f) is not { } k || g.GuidOf(f) is not { } id) continue; if (by[k].Count == 0) { if (Stamps.ContainsKey(id)) o.Add(f); continue; } if ((string)Stamps[id] != Stamp(g, f, by[k])) o.Add(f); }
        return o; }
    static void Say(Exception e) => Debug.LogException(e is TargetInvocationException { InnerException: { } i } ? i : e);
    /// Runs the scripts over one file. True when they changed something that is seen now.
    public static bool Run(string f) {
        var g = GameFiles.Current; var id = g?.GuidOf(f); if (folder == null || id == null || Kinds(f) is not { } kind) return false; var by = For(kind); bool had = File.Exists(At(id)); if (had) { File.Delete(At(id)); Assets.Forget(id); } bool changed = had;
        if (by.Count > 0) {
            var im = AssetImporter.GetAtPath(f); var on = by.Select(t => (AssetPostprocessor)Activator.CreateInstance(t, true)).OrderBy(x => x.GetPostprocessOrder()).ToList(); foreach (var x in on) { x.assetPath = f; x.assetImporter = im; }
            object Call(AssetPostprocessor x, string n, params object[] a) { var m = Way(x.GetType(), n); if (m == null) return null; var ps = m.GetParameters(); if (ps.Length > a.Length) return null; try { return m.Invoke(m.IsStatic ? null : x, a.Take(ps.Length).ToArray()); } catch (Exception e) when (e is TargetInvocationException or ArgumentException) { Say(e); return null; } }
            byte[] keep = null;
            try {
                if (kind == models && Assets.Get(id) is ModelAsset { problem: null } m) { var root = m.Root; var before = ModelChanges.Take(m); var clips = m.Parts.Values.OfType<AnimationClip>().ToArray();
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true)) { var l = r.sharedMaterials; bool swap = false; for (int i = 0; i < l.Length; i++) { if (l[i] == null) continue; foreach (var x in on) if (Call(x, "OnAssignMaterialModel", l[i], r) is Material mine) { l[i] = mine; swap = true; break; } } if (swap) r.sharedMaterials = l; }
                    foreach (var x in on) { foreach (var a in m.Parts.Values.OfType<Material>().ToArray()) Call(x, "OnPostprocessMaterial", a); foreach (Transform t in root.transform) Call(x, "OnPostprocessMeshHierarchy", t.gameObject); foreach (var c in clips) Call(x, "OnPostprocessAnimation", root, c); Call(x, "OnPostprocessModel", root); }
                    keep = ModelChanges.Differ(m, before); }
                else if (kind == pictures && Assets.Get(id) is { } pic) {
                    if (pic is Texture2D t) { uint Sum() { uint h = 2166136261; foreach (var c in t.GetPixels32()) h = (h ^ (uint)(c.r | c.g << 8 | c.b << 16 | c.a << 24)) * 16777619; return h; } uint was = Sum(); int w = t.width, h0 = t.height; foreach (var x in on) { Call(x, "OnPostprocessTexture", t); if (t.sprites.Count > 0 && Way(x.GetType(), "OnPostprocessSprites") != null) Call(x, "OnPostprocessSprites", t, t.sprites.ToArray()); } if (t.width != w || t.height != h0 || Sum() != was) keep = t.EncodeToPNG(); }
                    else if (pic is Cubemap cube) foreach (var x in on) Call(x, "OnPostprocessCubemap", cube); }
                else if (kind == sounds && Assets.Get(id) is AudioClip clip) foreach (var x in on) Call(x, "OnPostprocessAudio", clip);
                else if (kind == prefabs && Assets.Get(id) is PrefabAsset p) { var root = p.Root; var was = SceneFile.WritePrefab(root); foreach (var x in on) Call(x, "OnPostprocessPrefab", root); var now = SceneFile.WritePrefab(root); if (now != was) keep = Encoding.UTF8.GetBytes(Print(g.Text(f)) + now); }
            } catch (Exception e) { Say(e); }
            if (keep != null) { Directory.CreateDirectory(folder); File.WriteAllBytes(At(id), keep); changed = true; } Assets.Forget(id); }
        if (by.Count == 0) Stamps.Remove(id); else Stamps[id] = Stamp(g, f, by); return changed; }
    static bool again; /// Reads a file anew the way a script or a person asked for, with the import scripts.
    public static void Again(string f) { if (again || folder == null || !AssetPostprocessor.Wanted || GameFiles.Current?.Has(f) != true) return; again = true; try { AssetPostprocessor.Before(f); if (Run(f)) EditorHost.refresh?.Invoke(); Done(); } finally { again = false; } }
    /// Writes down which files were seen.
    public static void Done() { if (folder == null || stamps == null) return; Directory.CreateDirectory(folder); File.WriteAllText(List, stamps.ToJsonString()); }
}
