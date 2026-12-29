using System.Collections; using System.Globalization; using System.Text.Json; using System.Text.Json.Nodes; using System; using System.Collections.Generic; using System.Linq; using System.Runtime.CompilerServices; using Star3D.Playables; using System.Text.Encodings.Web;
namespace Star3D;
/// A component whose script is missing or doesn't compile. Its data is kept, so nothing is lost when the script comes back.
public sealed class MissingScript : Component { public string typeName; internal JsonNode data; internal bool on = true; }
public static class Types {
    static readonly Dictionary<string, Type> built = new(); static Dictionary<string, Type> user = new(); static Types()
{
    built = new Dictionary<string, Type>();
    user = new Dictionary<string, Type>();
    Every__BackingField = Array.Empty<Type>();
    Type[] types = typeof(Types).Assembly.GetTypes();
    foreach (Type type in types)
    {
        if (typeof(Object).IsAssignableFrom(type))
        {
            built[type.Name] = type;
        }
    }
}
    /// The classes of a library that can be made here; ones that need something missing are left out.
    public static IEnumerable<Type> In(System.Reflection.Assembly a) { try { return a.GetTypes(); } catch (System.Reflection.ReflectionTypeLoadException e) { return e.Types.Where(t => t != null); } }
    public static event Action changed; public static void SetUser(IEnumerable<Type> t)
{
    Every = t.ToArray();
    Dictionary<string, Type> dictionary = new Dictionary<string, Type>();
    foreach (Type item in t)
    {
        if (typeof(PlayableBehaviour).IsAssignableFrom(item) || typeof(Star3D.Timeline.TrackAsset).IsAssignableFrom(item) || typeof(Object).IsAssignableFrom(item))
        {
            dictionary[item.FullName] = item;
        }
    }
    user = dictionary;
    changed?.Invoke();
}
    /// A type that has moved to another namespace since a file was saved.
    internal static Type Named(string full) { if (full == null) return null; string n = full[(full.LastIndexOfAny(['.', '+']) + 1)..]; return Find(n) ?? Every.FirstOrDefault(t => t.Name == n) ?? typeof(Types).Assembly.GetTypes().FirstOrDefault(t => t.Name == n && t.IsPublic); } public static Type Find(string n) => user.TryGetValue(n, out var t) || built.TryGetValue(n, out t) ? t : null; public static string NameOf(Type t) => built.TryGetValue(t.Name, out var b) && b == t ? t.Name : t.FullName; public static IEnumerable<Type> Components => built.Values.Concat(user.Values).Where(t => typeof(Component).IsAssignableFrom(t) && !t.IsAbstract); public static IEnumerable<Type> User => user.Values;

    [CompilerGenerated]
    private static Type[] Every__BackingField;

    public static Type[] Every
    {
        [CompilerGenerated]
        get
        {
            return Every__BackingField;
        }
        [CompilerGenerated]
        private set
        {
            Every__BackingField = value;
        }
    }
}
public class PrefabAsset : Asset { string text; public string json { get => text; set => text = value; } GameObject root; bool loading; public GameObject Root { get { if (root is null && !loading) { loading = true; try { root = Load(); } finally { loading = false; } } return root; } } protected virtual GameObject Load() { var s = new Scene(); SceneFile.Fill(s, JsonNode.Parse(json).AsObject(), this); var g = s.roots.Count > 0 ? s.roots[0] : new GameObject(string.IsNullOrEmpty(name) ? "Missing Prefab" : name); if (s.roots.Count == 0) g.transform.SetParent(null); foreach (var o in s.Everything().ToArray()) o.owner = null; g.assetGuid = guid; if (!string.IsNullOrEmpty(name) && guid != null) g.name = name; return g; } public void Reset(string j) { json = j; root = null; } internal bool Built => root is not null; internal void Unbuild() => root = null; }
/// A file of plain text or raw bytes.
public class TextAsset : Asset { System.Runtime.InteropServices.GCHandle pin; internal unsafe void* Pinned() { if (bytes.Length == 0) return null; if (!pin.IsAllocated) pin = System.Runtime.InteropServices.GCHandle.Alloc(bytes, System.Runtime.InteropServices.GCHandleType.Pinned); return (void*)pin.AddrOfPinnedObject(); } ~TextAsset() { if (pin.IsAllocated) pin.Free(); } public byte[] bytes { get; } = []; string t; public string text => t ??= new StreamReader(new MemoryStream(bytes)).ReadToEnd(); public TextAsset() { } public TextAsset(string text) { bytes = System.Text.Encoding.UTF8.GetBytes(text); } public TextAsset(byte[] b) => bytes = b; public override string ToString() => text; }
public static class Assets { public static Func<string, Type, Asset> finder; public static Func<string, Type, Asset> resolve = (_, _) => null; static readonly Dictionary<string, Asset> cache = new(); public static void Clear() => cache.Clear(); public static void Forget(string g) => cache.Remove(g); public static void Put(Asset a) => cache[a.guid] = a; internal static bool Have(string guid) => guid != null && cache.TryGetValue(guid, out var had) && had != null; public static IEnumerable<Asset> Loaded => cache.Values; public static Asset Get(string guid, Type t = null) { if (string.IsNullOrEmpty(guid)) return null; if (guid.StartsWith("builtin/")) return Builtin(guid); if (guid.IndexOf('#') is > 0 and var cut) return Get(guid[..cut]) switch { ModelAsset m => m.Part(guid[(cut + 1)..]), Texture2D tx => tx.Part(guid[(cut + 1)..]), Audio.AudioMixer mx => mx.Part(guid[(cut + 1)..]), InputSystem.InputActionAsset ia => ia.Part(guid[(cut + 1)..]), ScriptableObject so => so.Sub(guid[(cut + 1)..]), _ => null }; if (cache.TryGetValue(guid, out var a) && a != null) return a; a = resolve(guid, t); if (a != null) { a.guid = guid; cache[guid] = a; } return a; }
    static Asset Builtin(string g) { var n = g[8..]; if (Enum.TryParse<PrimitiveType>(n, out var p)) return Mesh.Builtin(p); return n == "Default-Material" ? Material.Default : n == "Default-Font" ? Font.Default : n == "Default-Particle" ? RenderPipeline.DotMat : n == "Default-Particle-Texture" ? RenderPipeline.DotTexture : n == "Default-Line" ? RenderPipeline.GlowMat : n.StartsWith("UI/") ? UI.Skin.Get(n[3..]) : null; } }
public static class Json {
    static JsonNode N(float f) => float.IsFinite(f) ? JsonValue.Create(f) : JsonValue.Create(f.ToString(CultureInfo.InvariantCulture)); static JsonArray A(params float[] f) => new(f.Select(N).ToArray());
    static float F(JsonNode n) => n is JsonValue v ? v.TryGetValue(out float f) ? f : v.TryGetValue(out double d) ? (float)d : v.TryGetValue(out long g) ? g : v.TryGetValue(out int h) ? h : v.TryGetValue(out string s) && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out f) ? f : 0 : 0; static float F(JsonNode n, int i) => n is JsonArray a && i < a.Count ? F(a[i]) : 0;
    public static JsonNode Write(object v, Type t, Func<Object, JsonNode> refs) {
        if (typeof(Object).IsAssignableFrom(t)) return v is Object { } o && o != null ? refs(o) : null; if (v == null) v = Field.New(t); if (Field.Element(t) is { } e) { var a = new JsonArray(); foreach (var x in (IList)v) a.Add(Write(x, e, refs)); return a; }
        switch (v) { case float f: return N(f); case double d: return double.IsFinite(d) ? JsonValue.Create(d) : JsonValue.Create(d.ToString(CultureInfo.InvariantCulture)); case bool b: return b; case string s: return s; case Enum x: return x.ToString(); case char c: return c.ToString(); case ulong u: return u.ToString(); case Vector2 p: return A(p.x, p.y); case Vector3 p: return A(p.x, p.y, p.z); case Vector4 p: return A(p.x, p.y, p.z, p.w); case Quaternion p: return A(p.x, p.y, p.z, p.w); case Color p: return A(p.r, p.g, p.b, p.a); case Rect p: return A(p.x, p.y, p.width, p.height); case Bounds p: return A(p.center.x, p.center.y, p.center.z, p.extents.x, p.extents.y, p.extents.z); case Vector2Int p: return new JsonArray(p.x, p.y); case Vector3Int p: return new JsonArray(p.x, p.y, p.z); case LayerMask m: return m.value; case Matrix4x4 mx: { var ma = new float[16]; for (int i = 0; i < 16; i++) ma[i] = mx[i]; return A(ma); } case PropertyName pn: return PropertyName.IsNullOrEmpty(pn) ? "" : pn.ToString() is var ps ? ps[..ps.LastIndexOf(':')] : null; }
        if (t.IsPrimitive) return Convert.ToInt64(v); return Block(v, refs); }
    public static JsonObject Block(object v, Func<Object, JsonNode> refs)
{
    (v as Component)?.BeforeSave();
    JsonObject jsonObject = new JsonObject();
    Field[] array = Field.Of(v.GetType());
    foreach (Field field in array)
    {
        jsonObject[field.Name] = (field.ByRef ? WriteRef(field.Read(v), field.Type, refs) : Write(field.Read(v), field.Type, refs));
    }
    return jsonObject;
}
    public static object Read(JsonNode n, Type t, object old, Func<JsonNode, Type, Object> refs) {
        if (typeof(Object).IsAssignableFrom(t)) return n is JsonObject ? refs(n, t) : null;
        if (Field.Element(t) is { } e) { var a = n as JsonArray ?? new(); var l = t.IsArray ? (IList)Array.CreateInstance(e, a.Count) : (IList)Activator.CreateInstance(t); for (int i = 0; i < a.Count; i++) { var x = Read(a[i], e, null, refs); if (t.IsArray) l[i] = x; else l.Add(x); } return l; }
        if (t == typeof(Matrix4x4)) { var mx = Matrix4x4.identity; if (n is JsonArray { Count: 16 }) for (int i = 0; i < 16; i++) mx[i] = F(n, i); return mx; } if (t == typeof(PropertyName)) return new PropertyName(n?.ToString() ?? ""); if (t == typeof(string)) return n is JsonValue sv && sv.TryGetValue(out string str) ? str : n?.ToString() ?? ""; if (t == typeof(float)) return F(n); if (t == typeof(double)) return n is JsonValue dv && dv.TryGetValue(out double dd) ? dd : (double)F(n); if (t == typeof(bool)) return n is JsonValue bv && bv.TryGetValue(out bool bb) && bb; if (t.IsEnum) return Enum.TryParse(t, n?.ToString() ?? "", out var en) ? en : t == typeof(AntialiasingMode) ? n?.ToString() switch { "FXAA" => AntialiasingMode.FastApproximateAntialiasing, "SMAA" => AntialiasingMode.SubpixelMorphologicalAntiAliasing, "TAA" => AntialiasingMode.TemporalAntiAliasing, _ => AntialiasingMode.None } : Activator.CreateInstance(t); if (t == typeof(char)) return n?.ToString() is { Length: > 0 } cs ? cs[0] : '\0';
        if (t == typeof(Vector2)) return new Vector2(F(n, 0), F(n, 1)); if (t == typeof(Vector3)) return new Vector3(F(n, 0), F(n, 1), F(n, 2)); if (t == typeof(Vector4)) return new Vector4(F(n, 0), F(n, 1), F(n, 2), F(n, 3)); if (t == typeof(Quaternion)) return new Quaternion(F(n, 0), F(n, 1), F(n, 2), F(n, 3)); if (t == typeof(Color)) return new Color(F(n, 0), F(n, 1), F(n, 2), F(n, 3)); if (t == typeof(Rect)) return new Rect(F(n, 0), F(n, 1), F(n, 2), F(n, 3)); if (t == typeof(Bounds)) return new Bounds { center = new(F(n, 0), F(n, 1), F(n, 2)), extents = new(F(n, 3), F(n, 4), F(n, 5)) }; if (t == typeof(Vector2Int)) return new Vector2Int((int)F(n, 0), (int)F(n, 1)); if (t == typeof(Vector3Int)) return new Vector3Int((int)F(n, 0), (int)F(n, 1), (int)F(n, 2)); if (t == typeof(LayerMask)) return new LayerMask { value = (int)F(n) };
        if (t.IsPrimitive) try { return Convert.ChangeType(n is JsonValue lv && lv.TryGetValue(out long l) ? l : decimal.Parse(n?.ToString() ?? "0", CultureInfo.InvariantCulture), t, CultureInfo.InvariantCulture); } catch { return Activator.CreateInstance(t); }
        var b = t == typeof(Star3D.Timeline.TrackAsset) && n is JsonObject tn ? Star3D.Timeline.TrackAsset.Make(Enum.TryParse<Star3D.Timeline.TrackType>((string)tn["kind"], out var tk) ? tk : 0, (string)tn["own"]) : old ?? Field.New(t); if (n is JsonObject o) Fill(b, o, refs); return b; }
    /// Sets the fields that are present. A value that no longer fits its field keeps the default.
    public static void Fill(object target, JsonObject o, Func<JsonNode, Type, Object> refs)
{
    Field[] array = Field.Of(target.GetType());
    foreach (Field field in array)
    {
        if (!o.TryGetPropertyValue(field.Name, out JsonNode jsonNode) && (field.OldName == null || !o.TryGetPropertyValue(field.OldName, out jsonNode)))
        {
            continue;
        }
        try
        {
            if (field.ByRef)
            {
                field.Write(target, ReadRef(jsonNode, field.Type, refs));
            }
            else
            {
                field.Write(target, Read(jsonNode, field.Type, Field.IsBlock(field.Type) ? field.Read(target) : null, refs));
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"{target.GetType().Name}.{field.Name} was not loaded: {ex.Message}");
        }
    }
    Field.Settle(target); (target as Component)?.AfterLoad();
}
    public static T Read<T>(JsonNode n, T into, Func<JsonNode, Type, Object> refs) { if (n is JsonObject o) Fill(into, o, refs); return into; }
    public static bool Same(JsonNode a, JsonNode b) => JsonNode.DeepEquals(a, b); public static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true, IndentSize = 1, TypeInfoResolver = JsonSerializerOptions.Default.TypeInfoResolver, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static JsonNode WriteRef(object v, Type t, Func<Object, JsonNode> refs)
    {
        if (v == null)
        {
            return null;
        }
        Type type = Field.Element(t);
        if ((object)type != null)
        {
            JsonArray jsonArray = new JsonArray();
            {
                foreach (object item in (IList)v)
                {
                    jsonArray.Add(WriteRef(item, type, refs));
                }
                return jsonArray;
            }
        }
        return new JsonObject
        {
            ["$class"] = v.GetType().FullName,
            ["data"] = Block(v, refs)
        };
    }

    private static object ReadRef(JsonNode n, Type t, Func<JsonNode, Type, Object> refs)
    {
        Type type = Field.Element(t);
        if ((object)type != null)
        {
            JsonArray jsonArray = (n as JsonArray) ?? new JsonArray();
            IList list;
            if (!t.IsArray)
            {
                list = (IList)Activator.CreateInstance(t);
            }
            else
            {
                IList list2 = Array.CreateInstance(type, jsonArray.Count);
                list = list2;
            }
            IList list3 = list;
            for (int i = 0; i < jsonArray.Count; i++)
            {
                object value = ReadRef(jsonArray[i], type, refs);
                if (t.IsArray)
                {
                    list3[i] = value;
                }
                else
                {
                    list3.Add(value);
                }
            }
            return list3;
        }
        if (n is JsonObject jsonObject)
        {
            string nm = (string?)jsonObject["$class"];
            if (nm != null)
            {
                Type type2 = Types.Every.FirstOrDefault((Type x) => x.FullName == nm) ?? typeof(Json).Assembly.GetType(nm) ?? Types.Named(nm);
                if (type2 == null || !t.IsAssignableFrom(type2))
                {
                    Debug.LogWarning("The class " + nm + " is gone, so its value was left out");
                    return null;
                }
                object obj = Activator.CreateInstance(type2, nonPublic: true);
                if (jsonObject["data"] is JsonObject o)
                {
                    Fill(obj, o, refs);
                }
                return obj;
            }
        }
        return null;
    }
}
public static class SceneFile {
    static long NewId(HashSet<long> used) { long id; do id = System.Random.Shared.NextInt64(1, 1L << 50); while (!used.Add(id)); return id; }
    /// What went back to an earlier value without making anything again.
    public sealed class Changes { public readonly List<(Component c, string field)> fields = new(); public bool heads, render; }
    /// Turns the open scene back into a saved one by writing only what differs. Returns nothing, having touched nothing, when objects or components came or went.
    public static Changes Patch(Scene s, string now, string want) { var a = JsonNode.Parse(now).AsObject(); var b = JsonNode.Parse(want).AsObject(); if (a["objects"] is not JsonArray ao || b["objects"] is not JsonArray bo || ao.Count != bo.Count) return null; var r = new Changes(); var map = new Dictionary<long, Object>(); foreach (var g in s.Everything()) { map[g.fileId] = g; foreach (var c in g.parts) if (c.fileId != 0) map[c.fileId] = c; } var todo = new List<Action>(); static bool Has(JsonNode x, JsonNode y, string k) => Json.Same(x[k], y[k]);
        for (int i = 0; i < ao.Count; i++) { var x = ao[i]; var y = bo[i]; if (Json.Same(x, y)) continue; if (!Has(x, y, "id") || !Has(x, y, "parent") || x["prefab"] != null || y["prefab"] != null || !map.TryGetValue((long)y["id"], out var go) || go is not GameObject g) return null; bool head = false; foreach (var k in new[] { "name", "active", "tag", "layer", "static" }) if (!Has(x, y, k)) head = true; if (head) { r.heads = true; var h = y; todo.Add(() => { g.name = (string)h["name"]; g.tag = (string)h["tag"] ?? "Untagged"; g.layer = (int?)h["layer"] ?? 0; g.isStatic = (bool?)h["static"] ?? false; g.SetActive((bool?)h["active"] ?? true); }); }
            var xc = x["components"] as JsonArray; var yc = y["components"] as JsonArray; if (xc == null || yc == null || xc.Count != yc.Count) return null; for (int k = 0; k < xc.Count; k++) { var p = xc[k]; var q = yc[k]; if (!Has(p, q, "id") || !Has(p, q, "type")) return null; if (Json.Same(p, q)) continue; if (!map.TryGetValue((long)q["id"], out var co) || co is not Component c || c is MissingScript || p["data"] is not JsonObject pd || q["data"] is not JsonObject qd || pd.Any(z => !qd.ContainsKey(z.Key))) return null; var diff = new JsonObject(); foreach (var (n, v) in qd) if (!Json.Same(pd[n], v)) { diff[n] = v?.DeepClone(); r.fields.Add((c, n)); } bool en = (bool?)q["enabled"] ?? true; if (en != ((bool?)p["enabled"] ?? true)) { r.fields.Add((c, "enabled")); todo.Add(() => SetOn(c, en)); } if (diff.Count > 0) todo.Add(() => { Json.Fill(c, diff, (n, t) => n == null ? null : Resolve(n, t, map, null)); if (c is Transform t2) t2.Loaded(); Runtime.Validate(c); }); } }
        if (!Has(a, b, "render")) { r.render = true; if (b["render"] is JsonObject rs) todo.Add(() => Json.Fill(s.render, rs, (j, t) => (string)j?["guid"] is { } ag ? Assets.Get(ag, t) : null)); } foreach (var t in todo) t(); return r; }
    static JsonNode Ref(Object o) { switch (o) { case GameObject { assetGuid: not null } g: return new JsonObject { ["guid"] = g.assetGuid }; case Component c when c.gameObject.transform.root.gameObject is { assetGuid: not null } r: return new JsonObject { ["guid"] = r.assetGuid, ["id"] = c.fileId }; case Asset a: return a.guid == null ? null : new JsonObject { ["guid"] = a.guid }; case GameObject { assetGuid: null } g2 when g2.transform.root.gameObject.assetGuid is { } rg: return new JsonObject { ["guid"] = rg, ["id"] = g2.fileId }; default: return o.fileId == 0 ? null : new JsonObject { ["id"] = o.fileId }; } }
    public static JsonNode AssetRef(Object o) => Ref(o); /// A copy that belongs to no scene and runs nothing, for looking at.
    public static GameObject Dummy(GameObject g) { var c = (GameObject)Cloner.Copy(g, null, out _); foreach (var x in Tree(c)) x.owner = null; return c; }
    static JsonObject Data(Component c, Func<Object, JsonNode> r) => c is MissingScript m ? (JsonObject)(m.data?.DeepClone() ?? new JsonObject()) : Json.Block(c, r); static bool On(Component c) => c is Behaviour b ? b.enabled : c is not Renderer r2 || r2.enabled; static string TypeName(Component c) => c is MissingScript m ? m.typeName : Types.NameOf(c.GetType());
    static JsonObject Part(Component c, Func<Object, JsonNode> r) { var o = new JsonObject { ["id"] = c.fileId, ["type"] = TypeName(c) }; if (!(c is MissingScript m ? m.on : On(c))) o["enabled"] = false; o["data"] = Data(c, r); return o; }
    static JsonObject Head(GameObject g) { var o = new JsonObject { ["name"] = g.name }; if (!g.activeSelf) o["active"] = false; if (g.tag != "Untagged") o["tag"] = g.tag; if (g.layer != 0) o["layer"] = g.layer; if (g.isStatic) o["static"] = true; return o; }
    static IEnumerable<GameObject> Tree(GameObject g) { yield return g; foreach (var k in g.transform.kids) if (!k.gameObject.hideSaved) foreach (var x in Tree(k.gameObject)) yield return x; }
    public static string Write(Scene s) => Save(s.roots, s.render).ToJsonString(Json.Pretty); public static string WritePrefab(GameObject g) => Save([g], null).ToJsonString(Json.Pretty);
    
    static JsonObject Plain(GameObject g, bool isRoot) { var o = Head(g); o.Insert(0, "id", g.fileId); if (!isRoot) o["parent"] = g.transform.parentRaw.gameObject.fileId; o["components"] = new JsonArray(g.parts.Where(c => (c.hideFlags & HideFlags.DontSaveInEditor) == 0).Select(c => (JsonNode)Part(c, Ref)).ToArray()); return o; }
    /// Saves an instance as the prefab's id plus only what differs from it.
    static JsonObject Instance(GameObject root, PrefabAsset p, bool isRoot, Action<GameObject> extra) {
        var theirs = Tree(p.Root).SelectMany(g => g.parts.Cast<Object>().Prepend(g)).ToDictionary(o => o.fileId); var mine = new Dictionary<long, Object>(); var outside = new List<GameObject>(); void Collect(GameObject g) { if (g != root && (g.prefabId == 0 || g.prefabGuid != null || !theirs.ContainsKey(g.prefabId))) { outside.Add(g); return; } mine[g.prefabId] = g; foreach (var c in g.parts) if (c.prefabId != 0) mine[c.prefabId] = c; foreach (var k in g.transform.kids) if (!k.gameObject.hideSaved) Collect(k.gameObject); } Collect(root);
        JsonNode Mine(Object x) => x.prefabId != 0 && mine.TryGetValue(x.prefabId, out var m) && ReferenceEquals(m, x) ? new JsonObject { ["p"] = x.prefabId } : Ref(x); JsonNode Theirs(Object x) => theirs.TryGetValue(x.fileId, out var m) && ReferenceEquals(m, x) ? new JsonObject { ["p"] = x.fileId } : Ref(x);
        var ids = new JsonObject(); foreach (var (k, v) in mine) ids[k.ToString()] = v.fileId; var mods = new JsonObject(); var added = new JsonArray(); var gone = new JsonArray(theirs.Keys.Where(k => !mine.ContainsKey(k)).Select(k => (JsonNode)k).ToArray());
        foreach (var (k, v) in mine) { var m = new JsonObject(); if (v is GameObject g) { var a = Head(g); var b = Head((GameObject)theirs[k]); foreach (var n in a.Select(x => x.Key).Union(b.Select(x => x.Key))) if (!Json.Same(a[n], b[n])) m[n] = a[n]?.DeepClone() ?? (n == "active" ? true : n == "tag" ? "Untagged" : n == "layer" ? 0 : false); foreach (var c in g.parts) if (c.prefabId == 0 || !theirs.ContainsKey(c.prefabId)) { var q = Part(c, Mine); q["on"] = k; added.Add(q); } } else if (v is Component c && theirs.TryGetValue(k, out var t)) { var tc = (Component)t; var a = Data(c, Mine); var b = Data(tc, Theirs); var d = new JsonObject(); foreach (var (n, val) in a) if (!Json.Same(val, b[n]) || c == root.transform && n is "localPosition" or "localEulerAngles") d[n] = val?.DeepClone(); if (d.Count > 0) m["data"] = d; if (On(c) != On(tc)) m["enabled"] = On(c); } if (m.Count > 0) mods[k.ToString()] = m; }
        var o = new JsonObject { ["id"] = root.fileId, ["prefab"] = p.guid }; if (!isRoot) o["parent"] = root.transform.parentRaw.gameObject.fileId; o["ids"] = ids; if (mods.Count > 0) o["mods"] = mods; if (added.Count > 0) o["added"] = added; if (gone.Count > 0) o["removed"] = gone; foreach (var g in outside) extra(g); return o; }
    static long Mix(long a, long b) => (long)((ulong)(a * -7046029254386353131L + b) >> 14) + 1;
    public static Scene Read(string json) { var s = new Scene(); Fill(s, JsonNode.Parse(json).AsObject(), null); return s; }
    /// Builds objects without waking them. The caller activates the scene.
    internal static void Fill(Scene s, JsonObject d, PrefabAsset self) {
        if (d["render"] is JsonObject rs) Json.Fill(s.render, rs, (j, t) => (string)j?["guid"] is { } ag ? Assets.Get(ag, t) : null); var map = new Dictionary<long, Object>(); var todo = new List<(Component c, JsonObject data, Dictionary<long, Object> local)>(); var parents = new List<(GameObject g, long parent)>();
        foreach (var n in d["objects"] as JsonArray ?? new()) { var o = n.AsObject(); GameObject g; long id = (long)o["id"];
            if ((string)o["prefab"] is { } pg) { if (Assets.Get(pg) is not PrefabAsset p || p == self || p.Root is null) { g = new GameObject("Missing Prefab", s) { fileId = id }; map[id] = g; } else { g = (GameObject)Cloner.Copy(p.Root, s, out var made); g.prefabGuid = pg; g.assetGuid = null; var ids = o["ids"] as JsonObject; var local = new Dictionary<long, Object>(); foreach (var (src, x) in made) { x.prefabId = src.fileId; x.fileId = (long?)ids?[src.fileId.ToString()] ?? Mix(id, src.fileId); if (x is GameObject inner && !ReferenceEquals(inner, g)) inner.prefabGuid = null; local[src.fileId] = x; if (x.fileId != 0) map[x.fileId] = x; } g.fileId = id; map[id] = g;
                    foreach (var r in o["removed"] as JsonArray ?? new()) if (local.Remove((long)r, out var x)) { if (x is GameObject xg) xg.Kill(); else if (x is Component xc && xc.gameObject != null) xc.gameObject.RemoveComponent(xc); }
                    foreach (var (k, m) in o["mods"] as JsonObject ?? new()) if (local.TryGetValue(long.Parse(k), out var x)) { var mo = m.AsObject(); if (x is GameObject xg) ReadHead(xg, mo); else if (x is Component xc) { if (mo["enabled"] is { } en) SetOn(xc, (bool)en); if (mo["data"] is JsonObject md) todo.Add((xc, md, local)); } }
                    foreach (var a in o["added"] as JsonArray ?? new()) if (local.TryGetValue((long)a["on"], out var x) && x is GameObject xg) ReadPart(xg, a.AsObject(), map, todo, local); } }
            else { var parts = o["components"] as JsonArray ?? new(); var tn = parts.Count > 0 ? (string)parts[0]["type"] : null; g = new GameObject("", s, tn == "RectTransform" ? Types.Find(tn) : null) { fileId = id }; map[id] = g; ReadHead(g, o); foreach (var c in parts) ReadPart(g, c.AsObject(), map, todo, null); }
            if (o["parent"] is { } pr) parents.Add((g, (long)pr)); }
        foreach (var (g, pr) in parents) if (map.TryGetValue(pr, out var x) && x is GameObject pg2 && !pg2.transform.IsChildOf(g.transform)) { s.roots.Remove(g); g.transform.parentRaw = pg2.transform; pg2.transform.kids.Add(g.transform); }
        foreach (var (c, data, local) in todo) Json.Fill(c, data, (n, t) => Resolve(n, t, map, local)); foreach (var g in map.Values.OfType<GameObject>()) g.transform.Loaded(); }
    static Object Resolve(JsonNode n, Type t, Dictionary<long, Object> map, Dictionary<long, Object> local) { Object r = null; if (n["p"] is { } p) local?.TryGetValue((long)p, out r); else if ((string)n["guid"] is { } g) { var a = Assets.Get(g, t); if (a is PrefabAsset pf) { r = pf.Root; if (n["id"] is { } pi) r = Tree(pf.Root).SelectMany(x => x.parts.Cast<Object>().Prepend(x)).FirstOrDefault(x => x.fileId == (long)pi); } else r = a; } else if (n["id"] is { } id) map.TryGetValue((long)id, out r); if (r is GameObject go && typeof(Component).IsAssignableFrom(t)) r = go.GetComponent(t); return r is not null && t.IsInstanceOfType(r) ? r : null; }
    static void ReadHead(GameObject g, JsonObject o) { if (o["name"] is { } n) g.name = (string)n; if (o["active"] is { } a) g.ActiveRaw = (bool)a; if (o["tag"] is { } t) g.tag = (string)t; if (o["layer"] is { } l) g.layer = (int)l; if (o["static"] is { } s) g.isStatic = (bool)s; }
    static void SetOn(Component c, bool v) { if (c is Behaviour b) b.enabled = v; else if (c is Renderer r) r.enabled = v; }
    static void ReadPart(GameObject g, JsonObject o, Dictionary<long, Object> map, List<(Component, JsonObject, Dictionary<long, Object>)> todo, Dictionary<long, Object> local) { var tn = (string)o["type"]; var t = Types.Find(tn); Component c; bool on = (bool?)o["enabled"] ?? true; if (t != null && typeof(Transform).IsAssignableFrom(t)) c = g.transform; else if (t == null || !typeof(Component).IsAssignableFrom(t) || t.IsAbstract) { c = new MissingScript { typeName = tn, data = o["data"]?.DeepClone(), on = on }; g.Attach(c); } else { try { c = (Component)Activator.CreateInstance(t); } catch (Exception e) { Debug.LogException(e); return; } g.Attach(c); SetOn(c, on); } c.fileId = (long?)o["id"] ?? 0; if (c.fileId != 0) map[c.fileId] = c; if (c is not MissingScript && o["data"] is JsonObject d) todo.Add((c, d, local)); }

    private static JsonObject Save(IEnumerable<GameObject> roots, SceneRender rs)
    {
        List<GameObject> list = roots.SelectMany(Tree).ToList();
        HashSet<long> hashSet = new HashSet<long>();
        foreach (GameObject item in list)
        {
            foreach (Object item2 in item.parts.Cast<Object>().Prepend(item))
            {
                if (item2.fileId == 0L || !hashSet.Add(item2.fileId))
                {
                    item2.fileId = NewId(hashSet);
                }
            }
        }
        JsonArray list2 = new JsonArray();
        HashSet<GameObject> top = roots.ToHashSet();
        foreach (GameObject root in roots)
        {
            Go(root);
        }
        JsonObject jsonObject = new JsonObject { ["version"] = 1 };
        if (rs != null)
        {
            jsonObject["render"] = Json.Block(rs, Ref);
        }
        jsonObject["objects"] = list2;
        return jsonObject;
        void Go(GameObject g)
        {
            list2.Add((g.prefabGuid != null && Assets.Get(g.prefabGuid) is PrefabAsset p) ? Instance(g, p, top.Contains(g), (GameObject k) =>
            {
                Go(k);
            }) : Plain(g, top.Contains(g)));
            if (g.prefabGuid == null || !(Assets.Get(g.prefabGuid) is PrefabAsset))
            {
                foreach (Transform kid in g.transform.kids)
                {
                    if (!kid.gameObject.hideSaved)
                    {
                        Go(kid.gameObject);
                    }
                }
            }
        }
    }
}
static class Cloner {
    static IEnumerable<GameObject> Tree(GameObject g) { yield return g; foreach (var k in g.transform.kids) if (!k.gameObject.hideSaved) foreach (var x in Tree(k.gameObject)) yield return x; }
    internal static Object Copy(GameObject src, Scene s, out Dictionary<Object, Object> map)
{
    Dictionary<Object, Object> m = new Dictionary<Object, Object>();
    GameObject result = Make(src, null);
    foreach (var (obj3, obj4) in m)
    {
        if (obj3 is Component component && !(component is MissingScript))
        {
            component.BeforeSave();
            Field[] array = Field.Of(obj3.GetType());
            foreach (Field field in array)
            {
                field.Write(obj4, field.ByRef ? DeepRef(field.Read(obj3), field.Type, m) : Deep(field.Read(obj3), field.Type, m));
            }
            ((Component)obj4).AfterLoad();
        }
    }
    foreach (Object value in m.Values)
    {
        if (value is Transform transform)
        {
            transform.Loaded();
        }
    }
    map = m;
    return result;
    GameObject Make(GameObject g, Transform parent)
    {
        GameObject gameObject = new GameObject(g.name, ((object)parent == null) ? s : null, g.transform.GetType())
        {
            tag = g.tag,
            layer = g.layer,
            isStatic = g.isStatic,
            prefabGuid = g.prefabGuid,
            prefabId = g.prefabId
        };
        gameObject.ActiveRaw = g.activeSelf;
        gameObject.owner = s;
        m[g] = gameObject;
        m[g.transform] = gameObject.transform;
        gameObject.transform.prefabId = g.transform.prefabId;
        if ((object)parent != null)
        {
            gameObject.transform.parentRaw = parent;
            parent.kids.Add(gameObject.transform);
        }
        foreach (Component part in g.parts)
        {
            if (!(part is Transform))
            {
                Component component2 = ((part is MissingScript missingScript) ? new MissingScript
                {
                    typeName = missingScript.typeName,
                    data = missingScript.data?.DeepClone(),
                    on = missingScript.on
                } : ((Component)Activator.CreateInstance(part.GetType())));
                component2.prefabId = part.prefabId;
                gameObject.Attach(component2);
                m[part] = component2;
                if (part is Behaviour behaviour)
                {
                    ((Behaviour)component2).enabled = behaviour.enabled;
                }
                else if (part is Renderer renderer)
                {
                    ((Renderer)component2).enabled = renderer.enabled;
                }
            }
        }
        foreach (Transform kid in g.transform.kids)
        {
            if (!kid.gameObject.hideSaved)
            {
                Make(kid.gameObject, gameObject.transform);
            }
        }
        return gameObject;
    }
}
    private static object Deep(object v, Type t, Dictionary<Object, Object> m)
{
    if (v == null)
    {
        return null;
    }
    if (v is Object obj)
    {
        if (!m.TryGetValue(obj, out var value))
        {
            return obj;
        }
        return value;
    }
    Type type = Field.Element(t);
    if ((object)type != null)
    {
        IList list = (IList)v;
        if (t.IsArray)
        {
            Array array = Array.CreateInstance(type, list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                array.SetValue(Deep(list[i], type, m), i);
            }
            return array;
        }
        IList list2 = (IList)Activator.CreateInstance(t);
        {
            foreach (object item in list)
            {
                list2.Add(Deep(item, type, m));
            }
            return list2;
        }
    }
    if (Field.IsBlock(t))
    {
        object obj2 = Field.New(t);
        Field[] array2 = Field.Of(t);
        foreach (Field field in array2)
        {
            field.Write(obj2, field.ByRef ? DeepRef(field.Read(v), field.Type, m) : Deep(field.Read(v), field.Type, m));
        }
        return obj2;
    }
    return v;
}
    internal static Object Clone(Object o, Vector3? p, Quaternion? r, Transform parent)
{
    if (o == null)
    {
        throw new ArgumentException("The object you want to instantiate is null.");
    }
    if (o is Material m)
    {
        return new Material(m);
    }
    if (o is ScriptableObject scriptableObject)
    {
        ScriptableObject scriptableObject2 = (ScriptableObject)Activator.CreateInstance(scriptableObject.GetType());
        Field[] array = Field.Of(scriptableObject.GetType());
        foreach (Field field in array)
        {
            field.Write(scriptableObject2, field.ByRef ? DeepRef(field.Read(scriptableObject), field.Type, new Dictionary<Object, Object>()) : Deep(field.Read(scriptableObject), field.Type, new Dictionary<Object, Object>()));
        }
        scriptableObject2.name = scriptableObject.name + "(Clone)";
        return scriptableObject2;
    }
    GameObject gameObject = (o as GameObject) ?? (o as Component)?.gameObject;
    if (gameObject == null)
    {
        return o;
    }
    GameObject gameObject2 = (GameObject)Copy(gameObject, SceneManager.current, out var map);
    gameObject2.name = gameObject.name + "(Clone)";
    if (Runtime.isPlaying)
    {
        foreach (Object value in map.Values)
        {
            value.prefabId = 0L;
        }
    }
    if (gameObject.assetGuid != null && !Runtime.isPlaying)
    {
        gameObject2.prefabGuid = gameObject.assetGuid;
        foreach (var (obj3, obj4) in map)
        {
            obj4.prefabId = obj3.fileId;
            if (obj4 is GameObject gameObject3 && (object)gameObject3 != gameObject2)
            {
                gameObject3.prefabGuid = null;
            }
        }
    }
    if (parent != null)
    {
        gameObject2.transform.SetParent(parent, worldPositionStays: false);
    }
    if (p.HasValue)
    {
        gameObject2.transform.position = p.Value;
    }
    if (r.HasValue)
    {
        gameObject2.transform.rotation = r.Value;
    }
    gameObject2.RefreshTree();
    return map[o];
}

    private static object DeepRef(object v, Type t, Dictionary<Object, Object> m)
    {
        if (v == null)
        {
            return null;
        }
        Type type = Field.Element(t);
        if ((object)type != null)
        {
            IList list = (IList)v;
            if (t.IsArray)
            {
                Array array = Array.CreateInstance(type, list.Count);
                for (int i = 0; i < list.Count; i++)
                {
                    array.SetValue(DeepRef(list[i], type, m), i);
                }
                return array;
            }
            IList list2 = (IList)Activator.CreateInstance(t);
            {
                foreach (object item in list)
                {
                    list2.Add(DeepRef(item, type, m));
                }
                return list2;
            }
        }
        object obj = Activator.CreateInstance(v.GetType(), nonPublic: true);
        Field[] array2 = Field.Of(v.GetType());
        foreach (Field field in array2)
        {
            field.Write(obj, field.ByRef ? DeepRef(field.Read(v), field.Type, m) : Deep(field.Read(v), field.Type, m));
        }
        return obj;
    }
}
