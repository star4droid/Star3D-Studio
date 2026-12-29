using System.Text.Json; using System.Text.Json.Nodes; using System.IO.Compression; using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using Star3D.AI; using Star3D.Audio; using Star3D.InputSystem; using Star3D.Timeline; using Star3D.UIElements; using Star3D.Video; using TMPro;
namespace Star3D;
/// Where a game's files are: a folder while it is being made, one packed file once it is finished. Both are read by the same code.
public abstract class GameFiles {
    /* files that were read and taken apart beside the drawing, until the thing itself is made */ readonly System.Collections.Concurrent.ConcurrentDictionary<string, (long at, object what)> ahead = new(); object Taken(string rel) => ahead.TryRemove(rel, out var x) && x.at == Stamp(rel) ? x.what : null; JsonNode Tree(string rel) => Taken(rel) as JsonNode ?? JsonNode.Parse(Text(rel)); public void Forget_() => ahead.Clear();
    /// Takes a model apart on any thread. It is kept until the model is asked for, or until AheadDone.
    internal ModelData AheadModel(string guid, string rel) { Ahead(guid, rel); return ahead.TryGetValue(rel, out var x) ? x.what as ModelData : null; } internal void AheadDone(string rel) => ahead.TryRemove(rel, out _);
    static readonly System.Text.RegularExpressions.Regex leads = new("\"([0-9a-f]{32})[\"#]", System.Text.RegularExpressions.RegexOptions.Compiled);
    string Beside(string rel, string x) {         x = x.Replace('\\', '/');         string rel2 = Flat(rel.Substring(0, rel.LastIndexOf('/') + 1) + x);         if (Has(rel2))         {             return rel2;         }         string fn = x.Substring(x.LastIndexOf('/') + 1);         string text = All.FirstOrDefault((string k) =>         {             if (k.EndsWith(fn, StringComparison.OrdinalIgnoreCase))             {                 if (k.Length != fn.Length)                 {                     int num = fn.Length + 1;                     return k[k.Length - num] == '/';                 }                 return true;             }             return false;         });         if (text == null)         {             return null;         }         return text;     }
    byte[] Next(string rel, string x) => Beside(rel, x) is { } p ? Read(p) : null;
    /// Takes a model apart. Pictures that lie in the project keep their place there, so that the model wears the picture of the project with its own settings.
    internal ModelData Open(string rel, ModelSettings st)
    {
        var from = new Dictionary<byte[], string>(ReferenceEqualityComparer.Instance);
        var m = ModelData.Load(Read(rel), rel, x => { if (Beside(rel, x) is not { } p) return null; var b = Read(p); lock (from) from[b] = p; return b; }, st.convertUnits, st.unityLayout);
        foreach (var t in m.textures) if (t.data != null && from.TryGetValue(t.data, out var p)) t.rel = p;
        return m;
    }
    /// Reads a file and takes it apart on any thread, so that making the thing itself is quick. Gives the files that it leads to.
    public List<string> Ahead(string guid, string rel) { var o = new List<string>(); void Lead(string t) { foreach (System.Text.RegularExpressions.Match m in leads.Matches(t)) if (m.Groups[1].Value is var g && g != guid) o.Add(g); } try { long at = Stamp(rel); var info = Info(rel); if (info != null) Lead(info.ToJsonString());
            if (ModelData.Is(rel)) { var st = new ModelSettings(); if (info?["model"] is JsonObject j) Json.Fill(st, j, (_, _) => null); if (Kept(guid) is { } kept) Lead(ModelChanges.Json(kept)); ahead[rel] = (at, Open(rel, st)); }
            else if (rel.EndsWith(".scene") || IsAsset(rel) || Path.GetExtension(rel) is ".mat" or ".prefab" or ".controller" or ".overridecontroller" or ".anim" or ".playable" or ".mask" or ".mixer" or ".terrainlayer") { var t = Text(rel); Lead(t); if (!rel.EndsWith(".prefab") && !rel.EndsWith(".scene")) ahead[rel] = (at, JsonNode.Parse(t)); } }
        catch (Exception) { /* the real reading says what is wrong */ } return o; }
    public static GameFiles Current { get; private set; } /// What import scripts of the project made of a file, or null.
    public virtual byte[] Kept(string guid) => null; /// How large a file is.
    public virtual long Size(string rel) => Read(rel).Length;
    public abstract byte[] Read(string rel); public abstract bool Has(string rel); public abstract string PathOf(string guid); public abstract string GuidOf(string rel); public abstract JsonObject Info(string rel); public abstract IEnumerable<string> All { get; } /// A real file on disk, for players that need one.
    public abstract string RealFile(string rel); public virtual long Stamp(string rel) => 0; public string Text(string rel) { var b = Read(rel); int s = b.Length > 2 && b[0] == 0xEF && b[1] == 0xBB ? 3 : 0; return System.Text.Encoding.UTF8.GetString(b, s, b.Length - s); }
    static string Flat(string p) { var l = new List<string>(); foreach (var x in p.Split('/')) if (x == "..") { if (l.Count > 0) l.RemoveAt(l.Count - 1); } else if (x is not ("." or "")) l.Add(x); return string.Join("/", l); }
    readonly Dictionary<string, (long t, string text)> subs = new(); ShaderGraph Sub(string guid) { if (PathOf(guid) is not { } rel || !rel.EndsWith(".shadersubgraph")) return null; try { long t = Stamp(rel); if (!subs.TryGetValue(guid, out var x) || x.t != t) subs[guid] = x = (t, Text(rel)); var g = ShaderGraph.FromJson(x.text); g.name = Path.GetFileNameWithoutExtension(rel); return g; } catch (Exception e) when (e is IOException or JsonException) { return null; } }
    /// Makes this the running game's files and applies the project's settings.
    public void Use(JsonObject settings) { Current = this; Lab.LabShader.include = Included; Assets.Clear(); Assets.resolve = (g, t) => Load(g, t) ?? AssetBundle.Find(g, t); ShaderGraph.finder = Sub; SceneManager.readScene = s => Has(s) ? Text(s) : AssetBundle.Scene(s); SceneManager.buildScenes = (settings["scenes"] as JsonArray)?.Select(x => (string)x).ToList() ?? new(); Application.productName = (string)settings["name"] ?? "Game"; PlayerPrefs.Reload(); GameSettings.now = new(); if (settings["player"] is JsonObject pl) Json.Fill(GameSettings.now, pl, Ref); if (GameSettings.now.productName == "") GameSettings.now.productName = Application.productName; else Application.productName = GameSettings.now.productName; Application.version = GameSettings.now.version; Application.companyName = GameSettings.now.companyName; Application.identifier = GameSettings.now.packageName; QualitySettings.Load(settings["quality"] as JsonObject); Physics_(settings); }
    private static readonly string[] images = new string[12]
{
    ".png", ".jpg", ".jpeg", ".webp", ".bmp", ".gif", ".hdr", ".tga", ".psd", ".tif",
    ".tiff", ".exr"
}; public static bool IsFont(string p) => Path.GetExtension(p).ToLowerInvariant() is ".ttf" or ".otf" or ".ttc"; public static bool IsSound(string p) => Path.GetExtension(p).ToLowerInvariant() is ".wav" or ".mp3" or ".ogg" or ".flac"; public static bool IsVideo(string p) => Path.GetExtension(p).ToLowerInvariant() is ".mp4" or ".webm" or ".mkv" or ".3gp" or ".mov" or ".m4v"; /// Files that hold one object of a class, as text.
    public static bool IsAsset(string f) => Path.GetExtension(f).ToLowerInvariant() is ".asset" or ".preset" or ".guiskin" or ".brush" or ".signal" or ".fontsettings" or ".spriteatlas" or ".cubemap";
    public static bool IsImage(string p) => images.Contains(Path.GetExtension(p).ToLowerInvariant());
    static float F(JsonNode n, float d) => n is JsonValue v && v.TryGetValue(out double x) ? (float)x : d; static JsonObject tuned; /// Puts the numbers of the project settings back that a game may have changed.
    readonly Dictionary<string, (long at, string name)> shaderNames = new(); /// The shader file whose text begins with this name.
    /* a float has too few digits for 32 layers */ static long Row_(JsonNode n) => n is JsonValue v ? v.TryGetValue<long>(out var l) ? l : v.TryGetValue<double>(out var d) ? (long)d : uint.MaxValue : uint.MaxValue; internal Shader ShaderNamed(string n) => ShaderFile(n) is { } f ? Assets.Get(GuidOf(f)) as Shader : null; internal string ShaderFile(string n) { foreach (var f in All.ToArray()) { if (!f.EndsWith(".shader")) continue; long at = Stamp(f); if (!shaderNames.TryGetValue(f, out var k) || k.at != at) { var m = System.Text.RegularExpressions.Regex.Match(Text(f), "^\\s*Shader\\s*\"([^\"]+)\"", System.Text.RegularExpressions.RegexOptions.Multiline); shaderNames[f] = k = (at, m.Success ? m.Groups[1].Value : null); } if (k.name == n) return f; } return null; }
    /// The text of a file that a shader includes: beside it, or anywhere under the same name.
    string Included(string n, string from) => IncludedPath(n, from) is { } p ? Text(p) : null; internal string IncludedPath(string n, string from) { n = n.Replace('\\', '/'); var parts = ((from.Contains('/') ? from[..from.LastIndexOf('/')] + "/" : "") + n).Split('/').ToList(); for (int i = 0; i < parts.Count; i++) if (parts[i] == "." || parts[i] == "") parts.RemoveAt(i--); else if (parts[i] == ".." && i > 0) { parts.RemoveRange(i - 1, 2); i -= 2; } var p = string.Join('/', parts); if (Has(p)) return p; if (n.StartsWith("Assets/")) return Has(n) ? n : null; if (n.StartsWith("Packages/com.unity")) return null; var last = "/" + n[(n.LastIndexOf('/') + 1)..]; var hit = All.FirstOrDefault(f => f.EndsWith(last, StringComparison.OrdinalIgnoreCase)); return hit; }
    internal static void Tune() { if (tuned != null) Physics_(tuned); ProjectTuning.Start(); } static void Physics_(JsonObject Settings) { tuned = Settings; ProjectTuning.Read(Settings["tuning"] as JsonObject); var j = Settings["physics"] as JsonObject; var g = j?["gravity"] as JsonArray; Physics.gravity = g is { Count: 3 } ? new(F(g[0], 0), F(g[1], -9.81f), F(g[2], 0)) : new(0, -9.81f, 0); var g2 = j?["gravity2D"] as JsonArray; Physics2D.gravity = g2 is { Count: 2 } ? new(F(g2[0], 0), F(g2[1], -9.81f)) : new(0, -9.81f); Physics2D.queriesHitTriggers = (bool?)j?["queriesHitTriggers2D"] ?? true; Physics.bounceThreshold = F(j?["bounceThreshold"], 2); Physics.sleepThreshold = F(j?["sleepThreshold"], .005f); Physics.defaultContactOffset = F(j?["contactOffset"], .01f); Physics.defaultSolverIterations = (int)F(j?["iterations"], 6); Physics.queriesHitTriggers = (bool?)j?["queriesHitTriggers"] ?? true; Time.fixedDeltaTime = F(j?["fixedStep"], .02f); var m = j?["layers"] as JsonArray; for (int a = 0; a < 32; a++) for (int b = 0; b <= a; b++) { bool ig = m != null && a < m.Count && (Row_(m[a]) >> b & 1) == 0; Physics.IgnoreLayerCollision(a, b, ig); Physics2D.IgnoreLayerCollision(a, b, ig); } Nav_(Settings); SortingLayer.SetNames((Settings["sortingLayers"] as JsonArray)?.Select(x => (string)x) ?? ["Default"]); if (Settings["layerNames"] is JsonArray n) for (int i = 0; i < 32 && i < n.Count; i++) LayerMask.names[i] = (string)n[i] ?? ""; else for (int i = 0; i < 32; i++) LayerMask.names[i] = i switch { 0 => "Default", 1 => "TransparentFX", 2 => "Ignore Raycast", 4 => "Water", 5 => "UI", _ => "" }; }
    /// While files come in, some hold only their place and are filled later.
    internal static bool unready;
    public Asset Load(string guid, Type t)
{
    string rel = PathOf(guid);
    if (rel == null)
    {
        return null;
    }
    if (Info(rel)?["main"] is JsonValue mv && (string)mv is { Length: 32 } main && main != guid) return Assets.Get(main, t); /* what a reader made by a script got out of this file */
    if (unready && Read(rel).Length == 0) return null;
    if (Path.GetExtension(rel).ToLowerInvariant() is ".asset" or ".lighting" or ".mixer" or ".playable" or ".preset" or ".guiskin" or ".signal" && Read(rel) is { Length: > 5 } raw && (raw[0] == (byte)'%' && raw[1] == (byte)'Y' || raw[0] == 0 && raw[1] == 0)) return null; /* a file of Unity that could not be taken over */
    Asset asset = null, early = null;
    try
    {
        switch (Path.GetExtension(rel).ToLowerInvariant())
        {
        case ".mat":
        {
            Material material = new Material { guid = guid }; early = material;
            Assets.Put(material); // a picture inside a model may belong to it while the model wears it
            Json.Fill(material, Tree(rel).AsObject(), Ref);
            material.Sync();
            asset = material;
            break;
        }
        case ".terrain":
            asset = TerrainData.Load(Read(rel), Ref);
            break;
        case ".lighting":
            asset = LightingData.Load(Read(rel));
            break;
        case ".terrainlayer":
        {
            TerrainLayer terrainLayer = new TerrainLayer();
            Json.Fill(terrainLayer, Tree(rel).AsObject(), Ref);
            asset = terrainLayer;
            break;
        }
        case ".txt":
        case ".csv":
        case ".xml":
        case ".shadersubgraph":
        case ".json":
        case ".html":
        case ".yaml":
        case ".bytes":
        case ".md":
            asset = new TextAsset(Read(rel));
            break;
        case ".vfx":
        {
            VFX.VisualEffectAsset vfx = new VFX.VisualEffectAsset(); vfx.Set(VFX.VfxGraph.FromJson(Text(rel), Ref)); asset = vfx;
            break;
        }
        case ".shadergraph":
        {
            Shader shader2 = new Shader
            {
                name = Path.GetFileNameWithoutExtension(rel),
                guid = guid
            };
            ShaderGraph.FromJson(Text(rel)).Build(shader2);
            asset = shader2;
            break;
        }
        case ".compute":
        {
            asset = new ComputeShader
            {
                name = Path.GetFileNameWithoutExtension(rel),
                source = Text(rel)
            };
            string problem = ((ComputeShader)asset).Problem;
            if (problem != null)
            {
                Debug.LogError(rel + ": " + problem);
            }
            break;
        }
        case ".shader":
        {
            Shader shader = new Shader
            {
                name = Path.GetFileNameWithoutExtension(rel),
                guid = guid
            };
            try
            {
                Shader.Parse(Text(rel), shader); if (shader.lab != null) { shader.lab.path = rel; if (shader.lab.Name != "") shader.name = shader.lab.Name; /* scripts ask for the name inside the file */ }
            }
            catch (FormatException ex2)
            {
                shader.surface = "s.albedo = vec3(1.0, 0.0, 0.8);";
                shader.vertex = "";
                shader.Changed();
                shader.Fail(ex2.Message);
                Debug.LogError(rel + ": " + ex2.Message);
            }
            asset = shader;
            break;
        }
        case ".uss":
        case ".tss":
        {
            StyleSheet styleSheet = StyleSheet.Parse(Text(rel), (string q) => Near(rel, q));
            if (styleSheet.problem != null)
            {
                Debug.LogError(rel + ": " + styleSheet.problem);
            }
            asset = styleSheet;
            break;
        }
        case ".uxml":
        {
            VisualTreeAsset visualTreeAsset = VisualTreeAsset.Parse(Text(rel), (string q) => Near(rel, q));
            if (visualTreeAsset.problem != null)
            {
                Debug.LogError(rel + ": " + visualTreeAsset.problem);
            }
            asset = visualTreeAsset;
            break;
        }
        case ".physicmaterial":
        {
            PhysicsMaterial physicsMaterial = new PhysicsMaterial();
            Json.Fill(physicsMaterial, Tree(rel).AsObject(), Ref);
            asset = physicsMaterial;
            break;
        }
        case ".wav":
        case ".mp3":
        case ".ogg":
        case ".flac":
        {
            AudioClip audioClip = new AudioClip(Read(rel));
            if (Info(rel)?["audio"] is JsonObject o3)
            {
                Json.Fill(audioClip.settings, o3, Ref);
            }
            asset = audioClip;
            break;
        }
        case ".mixer":
        {
            AudioMixer audioMixer = new AudioMixer
            {
                guid = guid
            };
            audioMixer.strips.Clear();
            audioMixer.snapshots.Clear();
            Json.Fill(audioMixer, Tree(rel).AsObject(), Ref);
            if (audioMixer.strips.Count == 0)
            {
                audioMixer.strips.Add(new MixerStrip
                {
                    name = "Master"
                });
            }
            if (audioMixer.snapshots.Count == 0)
            {
                audioMixer.snapshots.Add(new MixerShot());
            }
            asset = audioMixer;
            break;
        }
        case ".inputactions":
        {
            InputActionAsset inputActionAsset = new InputActionAsset();
            inputActionAsset.name = Path.GetFileNameWithoutExtension(rel);
            inputActionAsset.guid = guid;
            inputActionAsset.LoadFromJson(Text(rel));
            inputActionAsset.Tie();
            asset = inputActionAsset;
            break;
        }
        case ".mkv":
        case ".mov":
        case ".m4v":
        case ".mp4":
        case ".3gp":
        case ".webm":
            asset = new VideoClip(RealFile(rel));
            break;
        case ".playable":
        {
            TimelineAsset timelineAsset = new TimelineAsset { guid = guid }; early = timelineAsset; Assets.Put(timelineAsset);
            Json.Fill(timelineAsset, Tree(rel).AsObject(), Ref);
            asset = timelineAsset;
            break;
        }
        case ".rendertexture":
        {
            RenderTexture renderTexture = new RenderTexture();
            Json.Fill(renderTexture, Tree(rel).AsObject(), Ref);
            asset = renderTexture;
            break;
        }
        case ".customrendertexture":
        {
            CustomRenderTexture customRenderTexture = new CustomRenderTexture();
            Json.Fill(customRenderTexture, Tree(rel).AsObject(), Ref);
            asset = customRenderTexture;
            break;
        }
        case ".navmesh":
            asset = NavMeshData.Load(Read(rel));
            break;
        case ".physicsmaterial2d":
        {
            PhysicsMaterial2D physicsMaterial2D = new PhysicsMaterial2D();
            Json.Fill(physicsMaterial2D, Tree(rel).AsObject(), Ref);
            asset = physicsMaterial2D;
            break;
        }
        case ".glb":
        case ".fbx":
        case ".obj":
        case ".gltf":
        {
            ModelAsset modelAsset = new ModelAsset
            {
                guid = guid,
                name = Path.GetFileNameWithoutExtension(rel),
                assetPath = rel
            };
            if (Info(rel)?["model"] is JsonObject o)
            {
                Json.Fill(modelAsset.settings, o, (_, _) => null); // first what the file itself needs
            }
            try
            {
                modelAsset.source = Taken(rel) as ModelData ?? Open(rel, modelAsset.settings);
            }
            catch (Exception ex)
            {
                modelAsset.problem = ex.Message;
                modelAsset.source = new ModelData();
                Debug.LogError(rel + ": " + ex.Message);
            }
            modelAsset.after = Kept(guid); Assets.Put(early = modelAsset); if (Info(rel)?["model"] is JsonObject whole2) { var full = new ModelSettings(); Json.Fill(full, whole2, Ref); modelAsset.Wear(full); }
            asset = modelAsset;
            break;
        }
        case ".anim":
            asset = Json.Read(Tree(rel), new AnimationClip(), Ref);
            break;
        case ".controller":
            Assets.Put(early = new AnimatorController { guid = guid }); asset = Json.Read(Tree(rel), (AnimatorController)early, Ref);
            break;
        case ".overridecontroller":
            Assets.Put(early = new AnimatorOverrideController { guid = guid }); asset = Json.Read(Tree(rel), (AnimatorOverrideController)early, Ref);
            break;
        case ".mask":
            asset = Json.Read(Tree(rel), new AvatarMask(), Ref);
            break;
        case ".prefab":
            asset = new PrefabAsset
            {
                guid = guid,
                json = PostImport.Prefab(Kept(guid), Text(rel))
            };
            break;
        case ".asset": case ".preset": case ".guiskin": case ".brush": case ".signal":  case ".fontsettings": case ".spriteatlas": case ".cubemap":
        {
            if (Read(rel) is { Length: > 4 } land && land.AsSpan(0, 4).SequenceEqual("S3DT"u8)) { asset = TerrainData.Load(land, Ref); break; }
            if (Read(rel) is { } pic && PictureFile.Is(pic)) { asset = PictureFile.Load(pic); asset.name = Path.GetFileNameWithoutExtension(rel); break; }
            if (Read(rel) is var whole && Mesh.IsFile(whole)) { asset = Mesh.FromFile(whole); asset.name = Path.GetFileNameWithoutExtension(rel); break; }
            JsonObject jsonObject = Tree(rel).AsObject();
            if ((string?)jsonObject["type"] == "TMP_FontAsset") { asset = TMP_FontAsset.From(jsonObject["data"] as JsonObject, guid); break; }
            Type type = Types.Find((string?)jsonObject["type"]);
            if ((object)type != null && typeof(ScriptableObject).IsAssignableFrom(type))
            {
                ScriptableObject scriptableObject = ScriptableObject.CreateInstance(type);
                scriptableObject.guid = guid; scriptableObject.assetPath = rel; var subs = new List<(Asset a, JsonObject d)>();
                foreach (var x in jsonObject["subs"] as JsonArray ?? []) { var st = Types.Find((string)x["type"]); if (st == null || !typeof(Asset).IsAssignableFrom(st) || st.IsAbstract) continue; var sa = (Asset)Activator.CreateInstance(st, true); sa.name = (string)x["name"] ?? ""; scriptableObject.AddSub(sa, (string)x["id"]); subs.Add((sa, x["data"] as JsonObject)); }
                Assets.Put(scriptableObject); /* before its values are read: others may point back to it */
                if (jsonObject["data"] is JsonObject o2)
                {
                    Json.Fill(scriptableObject, o2, Ref);
                }
                foreach (var (sa, sd) in subs) { if (sd != null) Json.Fill(sa, sd, Ref); (sa as Material)?.Sync(); }
                asset = scriptableObject;
            }
            break;
        }
        case ".ttf":
        case ".otf":
        case ".ttc":
        {
            TMP_FontAsset tMP_FontAsset = new TMP_FontAsset
            {
                name = Path.GetFileNameWithoutExtension(rel)
            };
            if (!tMP_FontAsset.SetData(Read(rel)))
            {
                break;
            }
            tMP_FontAsset.guid = guid; Assets.Put(early = tMP_FontAsset);
            if (Info(rel)?["fallbacks"] is JsonArray jsonArray)
            {
                foreach (JsonNode item2 in jsonArray)
                {
                    if ((string?)item2 != guid && Assets.Get((string?)item2) is Font item)
                    {
                        tMP_FontAsset.fallbacks.Add(item);
                    }
                }
            }
            asset = tMP_FontAsset;
            break;
        }
        default:
            if (IsImage(rel))
            {
                JsonObject meta = Info(rel);
                asset = TextureImport.Of(meta).Make(Kept(guid) ?? Read(rel), meta, later: true); if (asset is Texture2D pic) pic.FromFile(() => PathOf(guid) is { } still && TextureImport.Of(Info(still)).Make(Kept(guid) ?? Read(still), Info(still)) is Texture2D { } n && n.width == pic.width && n.height == pic.height ? n.Dots : null);
            }
            break;
        }
    }
    catch (Exception ex3)
    {
        Debug.LogError(rel + " couldn't be read: " + ex3.Message); if (early != null) Assets.Forget(guid);
    }
    if (asset != null)
    {
        if (asset is not Shader { lab: not null }) asset.name = Path.GetFileNameWithoutExtension(rel);
        asset.assetPath = rel;
    }
    return asset;

}
    protected static void Fill(object o, JsonObject j) => Json.Fill(o, j, Ref);
    static Object Ref(JsonNode n, Type t) { var a = Assets.Get((string)n["guid"], t); return a is PrefabAsset p && t != typeof(PrefabAsset) ? typeof(Component).IsAssignableFrom(t) ? p.Root.GetComponent(t) : p.Root : t.IsInstanceOfType(a) ? a : null; }
    static void Nav_(JsonObject s) { AI.NavMesh.Defaults(); if (s["navigation"] is not JsonObject j) return; if (j["areas"] is JsonArray a) for (int i = 0; i < 32 && i < a.Count; i++) { AI.NavMesh.areas[i] = (string)a[i]?["name"]; AI.NavMesh.costs[i] = Math.Max(1, F(a[i]?["cost"], 1)); } AI.NavMesh.areas[0] ??= "Walkable"; AI.NavMesh.areas[1] ??= "Not Walkable"; AI.NavMesh.areas[2] ??= "Jump"; if (j["agents"] is JsonArray g && g.Count > 0) { AI.NavMesh.types.Clear(); foreach (var x in g) { var d = AI.NavMeshBuildSettings.Default; d.agentTypeID = (int)F(x["id"], 0); d.agentRadius = F(x["radius"], .5f); d.agentHeight = F(x["height"], 2); d.agentClimb = F(x["step"], .4f); d.agentSlope = F(x["slope"], 45); d.ledgeDropHeight = F(x["drop"], 0); d.maxJumpAcrossDistance = F(x["jump"], 0); AI.NavMesh.types.Add((d, (string)x["name"] ?? "Agent")); } } }

    private Asset Near(string from, string q)
    {
        q = Uri.UnescapeDataString(q.Replace("project://database", "").Split('?', '#')[0]).Replace('\\', '/');
        bool flag = q.StartsWith('/');
        string a = Flat(q);
        string text = Flat(from.Substring(0, from.LastIndexOf('/') + 1) + q);
        string text2;
        if (!flag && Has(text))
        {
            text2 = text;
        }
        else if (Has(a))
        {
            text2 = a;
        }
        else if (a.StartsWith("Assets/") && Has(a.Substring(7)))
        {
            text2 = a.Substring(7);
        }
        else
        {
            text2 = (Has("Assets/" + a) ? ("Assets/" + a) : All.FirstOrDefault((string x) => x.Contains("Resources/") && (x.EndsWith("/" + a) || Path.ChangeExtension(x, null).EndsWith("Resources/" + a))));
        }
        if (text2 == null)
        {
            Debug.LogWarning(from + ": there is no file '" + q + "'");
            return null;
        }
        return Assets.Get(GuidOf(text2));
    }
}
