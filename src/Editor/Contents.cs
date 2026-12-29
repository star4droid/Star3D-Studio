using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json.Nodes; using System.Threading.Tasks; using Star3D.InputSystem; using Star3D.Audio;
namespace Star3D.Editor;
/// What lies inside the files of a project: the parts of a model, the sprites of a picture, the scripts on a prefab, the kind of an .asset file.
/// Finding out can mean reading a whole model, so it happens beside the interface and is remembered in Library/Contents.json until the file changes.
sealed class Contents {
    public sealed record Part(string Name, string Guid, string Type);
    [Flags] enum Has { Picture = 1, Material = 2, Mesh = 4, Clip = 8, Avatar = 16 }
    sealed class Entry { public string at; public int has = -1; public Part[] parts; }
    readonly Project p; readonly Dictionary<string, Entry> all = new(); bool changed; static Contents last; string At => Path.Combine(p.Root, "Library", "Contents.json");
    public static Contents Of(Project p) => last?.p == p ? last : last = new(p);
    Contents(Project p) {
        this.p = p; try { if (File.Exists(At) && JsonNode.Parse(File.ReadAllText(At)) is JsonObject j && (int?)j["version"] == 1) foreach (var (g, x) in j["files"].AsObject())
            all[g] = new() { at = (string)x["at"], has = (int?)x["has"] ?? -1, parts = (x["parts"] as JsonArray)?.Select(y => new Part((string)y[0], (string)y[1], (string)y[2])).ToArray() }; }
        catch (Exception e) when (e is IOException or System.Text.Json.JsonException or InvalidOperationException or UnauthorizedAccessException) { all.Clear(); }
    }
    void Save() {
        if (!changed) return; changed = false; var f = new JsonObject(); lock (all) foreach (var (g, e) in all) { if (p.PathOf(g) == null) continue; var o = new JsonObject { ["at"] = e.at }; if (e.has >= 0) o["has"] = e.has; if (e.parts != null) o["parts"] = new JsonArray(e.parts.Select(x => (JsonNode)new JsonArray(x.Name, x.Guid, x.Type)).ToArray()); f[g] = o; }
        try { Directory.CreateDirectory(Path.GetDirectoryName(At)); File.WriteAllText(At, new JsonObject { ["version"] = 1, ["files"] = f }.ToJsonString()); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
    // --- which files are worth a look
    static bool Fits(Type t, params Type[] kinds) => kinds.Any(t.IsAssignableFrom);
    static Has Wanted(Type t) => (Fits(t, typeof(Texture2D)) ? Has.Picture : 0) | (Fits(t, typeof(Material)) ? Has.Material : 0) | (Fits(t, typeof(Mesh)) ? Has.Mesh : 0) | (Fits(t, typeof(AnimationClip)) ? Has.Clip : 0) | (Fits(t, typeof(Avatar)) ? Has.Avatar : 0);
    /// Whether something of this type can lie inside this file, going by its name alone.
    public static bool May(Type t, string f) {
        if (typeof(Component).IsAssignableFrom(t)) return f.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase); if (t == typeof(GameObject)) return false;
        if (Project.IsModel(f)) return Wanted(t) != 0; if (GameFiles.IsAsset(f)) return typeof(ScriptableObject).IsAssignableFrom(t) || Fits(t, typeof(ScriptableObject), typeof(Mesh), typeof(Texture2D), typeof(Texture3D), typeof(Cubemap), typeof(TerrainData), typeof(TMPro.TMP_FontAsset));
        if (GameFiles.IsImage(f)) return t == typeof(Sprite) || typeof(ScriptableObject).IsAssignableFrom(t) && t != typeof(ScriptableObject) && t.IsAssignableFrom(typeof(Tile)); return f.EndsWith(".inputactions", StringComparison.OrdinalIgnoreCase) && t == typeof(InputActionReference) || f.EndsWith(".mixer", StringComparison.OrdinalIgnoreCase) && t == typeof(AudioMixerGroup);
    }
    static Type Kind(string n) => n switch { "TMP_FontAsset" => typeof(TMPro.TMP_FontAsset), "Mesh" => typeof(Mesh), "Texture2D" => typeof(Texture2D), "Texture3D" => typeof(Texture3D), "Cubemap" => typeof(Cubemap), "TerrainData" => typeof(TerrainData), "InputActionReference" => typeof(InputActionReference), "AudioMixerGroup" => typeof(AudioMixerGroup), "Avatar" => typeof(Avatar), "Sprite" => typeof(Sprite), "Tile" => typeof(Tile), "Material" => typeof(Material), "AnimationClip" => typeof(AnimationClip), _ => Types.Find(n) };
    static string NameOf(object o) => o switch { TMPro.TMP_FontAsset => "TMP_FontAsset", Mesh => "Mesh", Texture2D => "Texture2D", Material => "Material", AnimationClip => "AnimationClip", Avatar => "Avatar", _ => Types.NameOf(o.GetType()) };
    static IEnumerable<Part> Those(Part[] l, Type t) => l.Where(x => Kind(x.Type) is { } k && t.IsAssignableFrom(k));
    string Stamp(string f, string prefabs) { static long T(string x) { try { return File.GetLastWriteTimeUtc(x).Ticks; } catch (IOException) { return 0; } } var full = p.Full(f); return $"{T(full):x}.{T(full + ".meta"):x}" + (f.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) ? "." + prefabs : ""); }
    /// A prefab can get its scripts from the one it is made from, so a change of any of them counts for all.
    string Prefabs(IEnumerable<string> files) { long n = 0, s = 0; foreach (var f in files) if (f.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) || Project.IsModel(f)) { n++; try { s = s * 31 + File.GetLastWriteTimeUtc(p.Full(f)).Ticks; } catch (IOException) { } } return $"{n:x}{s:x}"; }
    // --- looking, on any thread
    static readonly System.Text.RegularExpressions.Regex kind = new("^\\s*\\{\\s*\"type\"\\s*:\\s*\"([^\"]+)\"", System.Text.RegularExpressions.RegexOptions.Compiled);
    /// What the first bytes of an .asset file say about it. Empty when nothing can be made of it.
    string Head(string f) {
        try { using var s = File.OpenRead(p.Full(f)); var b = new byte[256]; int n = s.ReadAtLeast(b, 256, false); var d = b.AsSpan(0, n); if (d.StartsWith("S3DT"u8)) return "TerrainData"; if (Mesh.IsFile(d.ToArray())) return "Mesh"; if (d.StartsWith("S3DP"u8)) return PictureFile.KindOf(d.ToArray());
            var t = System.Text.Encoding.UTF8.GetString(d).TrimStart('\uFEFF'); if (kind.Match(t) is { Success: true } m) return m.Groups[1].Value; if (!t.TrimStart().StartsWith('{')) return ""; return (string)JsonNode.Parse(p.Text(f))?["type"] ?? ""; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidOperationException) { return ""; }
    }
    static Has In(ModelData d) => (d.textures.Any(x => x.rel == null) ? Has.Picture : 0) | (d.materials.Count > 0 ? Has.Material : 0) | (d.meshes.Count > 0 ? Has.Mesh : 0) | (d.anims.Count > 0 ? Has.Clip : 0) | (d.anims.Count > 0 || d.nodes.Any(x => x.bone) || d.meshes.Any(x => x.skin != null) || d.nodes.Any(x => x.skin != null) ? Has.Avatar : 0);
    /// The parts, or null when the thing itself has to be made first.
    Part[] Look(Type t, string f, string g, string at) {
        Entry e; lock (all) { if (!all.TryGetValue(g, out e) || e.at != at) { all[g] = e = new() { at = at }; changed = true; } if (e.parts != null) return e.parts; }
        if (GameFiles.IsAsset(f)) { var k = Head(f); e.parts = k == "" ? [] : [new(Path.GetFileNameWithoutExtension(f), g, k)]; changed = true; return e.parts; }
        if (GameFiles.IsImage(f)) { if ((string)p.Info(f)?["type"] == "sprite") return null; e.parts = []; changed = true; return e.parts; }
        if (Project.IsModel(f)) { if (e.has >= 0 && ((Has)e.has & Wanted(t)) == 0) return []; if (p.AheadModel(g, f) is not { } d) { e.parts = []; return e.parts; } e.has = (int)In(d); changed = true; if (((Has)e.has & Wanted(t)) != 0) return null; p.AheadDone(f); return []; }
        return null;
    }
    // --- looking inside the thing itself, on the interface thread
    static Part[] Of(Asset a, string f) {
        var n = Path.GetFileNameWithoutExtension(f); switch (a) {
            case ModelAsset m: return m.Parts.Values.Where(x => x != null).Select(x => new Part(x.name, x.guid, NameOf(x))).ToArray();
            case PrefabAsset q: return q.Root is not { } r ? [] : r.GetComponents<Component>().Where(x => x != null).Select(x => NameOf(x)).Distinct().Select(x => new Part(n, a.guid, x)).ToArray();
            case Texture2D x: return x.sprites.SelectMany(s => new[] { new Part(s.name, s.guid, "Sprite"), new Part(s.name, x.TileOf(s).guid, "Tile") }).ToArray();
            case InputActionAsset i: return i.maps.SelectMany(y => y.acts).Select(y => i.Part(y.Id)).Select(y => new Part(y.name, y.guid, "InputActionReference")).ToArray();
            case AudioMixer x: return x.strips.Select(s => new Part(x.PathOf(s.id), x.Group(s.id).guid, "AudioMixerGroup")).ToArray();
            default: return []; }
    }
    Part[] Make(string f, string g, string at) { Part[] o; try { o = Of(Assets.Get(g), f); } catch (Exception x) when (x is not OutOfMemoryException) { Debug.LogException(x); o = []; } lock (all) all[g] = new() { at = at, parts = o, has = all.TryGetValue(g, out var e) && e.at == at ? e.has : -1 }; changed = true; return o; }
    /// The parts of one file at once.
    public Part[] Now(Type t, string f) { var g = p.GuidOf(f); if (g == null || !May(t, f)) return []; var at = Stamp(f, "one"); return Those((GameFiles.IsAsset(f) ? Look(t, f, g, at) : null) ?? Of(Assets.Get(g), f), t).ToArray(); }
    /// The type an .asset file holds, without loading it.
    public Type KindOf(string f) => p.GuidOf(f) is { } g && Look(typeof(ScriptableObject), f, g, Stamp(f, "")) is [var x, ..] ? Kind(x.Type) : null;
    /// Goes through files and hands over what fits as it is found, without holding up the interface. at tells how far it is.
    public async Task Search(Type t, IReadOnlyList<string> files, Action<string, Part[]> found, Action<int> at, Func<bool> stop) {
        int done = 0; var slice = System.Diagnostics.Stopwatch.StartNew(); long saved = Environment.TickCount64; var every = p.AllFiles.ToArray(); string pre = null; bool comp = typeof(Component).IsAssignableFrom(t);
        async Task Rest() { at(done); if (Environment.TickCount64 - saved > 20000) { saved = Environment.TickCount64; await Task.Run(Save); } await Works.Breathe(); slice.Restart(); }
        async Task Take(string[] part, (Part[] parts, string g, string at)[] got) {
            for (int k = 0; k < part.Length; k++) {
                var (parts, g, a) = got[k]; if (parts == null) {
                    if (stop()) { p.AheadDone(part[k]); continue; }
                    if (part[k].EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) && !Assets.Have(g)) await Warmup.Load([g], (_, _) => Works.Breathe(), stop);
                    parts = Make(part[k], g, a);
                }
                var l = Those(parts, t).ToArray(); if (l.Length > 0) found(part[k], l); done++; if (slice.ElapsedMilliseconds > 10) await Rest();
            }
        }
        try {
            // what is known already comes first and all at once
            var known = new List<(string f, Part[] parts, string g, string at)>(); var left = new List<(string f, string g, string at)>();
            await Task.Run(() => { pre = comp ? Prefabs(every) : ""; foreach (var f in files) { if (p.GuidOf(f) is not { } g) continue; var a = Stamp(f, pre); lock (all) { if (all.TryGetValue(g, out var e) && e.at == a) { if (e.parts != null) { known.Add((f, e.parts, g, a)); continue; } if (e.has >= 0 && ((Has)e.has & Wanted(t)) == 0) { known.Add((f, [], g, a)); continue; } } left.Add((f, g, a)); } } });
            await Take(known.Select(x => x.f).ToArray(), known.Select(x => (x.parts, x.g, x.at)).ToArray());
            for (int i = 0; i < left.Count && !stop();) {
                // small files go many at a time, models a few: each can be large
                bool model = Project.IsModel(left[i].f); int n = 1, most = model ? Math.Clamp(Environment.ProcessorCount / 2, 1, 3) : 64; while (n < most && i + n < left.Count && Project.IsModel(left[i + n].f) == model) n++;
                var part = left.GetRange(i, n); var got = new (Part[] parts, string g, string at)[n]; int cores = Math.Clamp(Environment.ProcessorCount / 2, 1, 3);
                await Task.Run(() => Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = cores }, k => { var (f, g, a) = part[k]; try { got[k] = (Look(t, f, g, a), g, a); } catch (Exception e) when (e is not OutOfMemoryException) { got[k] = ([], g, a); } }));
                await Take(part.Select(x => x.f).ToArray(), got); i += n; at(done);
            }
        } finally { await Task.Run(Save); }
    }
}
