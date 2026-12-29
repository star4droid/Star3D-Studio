using System.IO.Compression; using System.Text; using System.Text.Json.Nodes; using Microsoft.Win32.SafeHandles; using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Star3D.Localization.Settings;
namespace Star3D;
/// A finished game in one file: a list at the front, then the files one after another. Files that are already small, such as pictures and sounds, stay as they are.
public sealed class GamePack : GameFiles {
    const string Magic = "S3DGAME1"; sealed class Item { public string guid; public long at; public int size, raw; public JsonObject info; } readonly Dictionary<string, Item> items = new(); readonly Dictionary<string, string> byGuid = new(); readonly SafeFileHandle file; readonly long start, data; public JsonObject Settings { get; } public byte[] Code { get; }
    public GamePack(SafeFileHandle f, long at = 0) { file = f; start = at; var h = Get(0, 16); if (Encoding.ASCII.GetString(h, 0, 8) != Magic) throw new InvalidDataException("This is not a Star3D game file"); int n = BitConverter.ToInt32(h, 8), raw = BitConverter.ToInt32(h, 12); var j = JsonNode.Parse(Open(Get(16, n), raw)).AsObject(); data = start + (16 + n + 15 & ~15); Settings = j["settings"].AsObject(); foreach (var x in j["files"].AsArray()) { var i = new Item { guid = (string)x["g"], at = (long)x["o"], size = (int)x["l"], raw = (int)x["n"], info = x["m"] as JsonObject }; var p = (string)x["p"]; items[p] = i; if (i.guid != null) byGuid[i.guid] = p; } Code = items.Remove("//code", out var c) ? Bytes(c) : null; foreach (var k in items.Keys.Where(k => k.StartsWith("//lib/")).ToArray()) if (items.Remove(k, out var l)) Libs[k[6..]] = Bytes(l); } /// Compiled libraries by name.
    public Dictionary<string, byte[]> Libs { get; } = new();
    internal void Close() => file.Dispose(); public override byte[] Kept(string guid) => guid != null && items.TryGetValue("//kept/" + guid, out var i) ? Bytes(i) : null;
    byte[] Get(long at, int n) => Raw(start + at, n); byte[] Raw(long at, int n) { var b = new byte[n]; int got = 0; while (got < n) { int k = RandomAccess.Read(file, b.AsSpan(got), at + got); if (k <= 0) throw new EndOfStreamException("The game file is cut short"); got += k; } return b; } static byte[] Open(byte[] b, int raw) { if (raw == 0) return b; var o = new byte[raw]; if (!BrotliDecoder.TryDecompress(b, o, out int w) || w != raw) throw new InvalidDataException("A part of the game file is damaged"); return o; } byte[] Bytes(Item i) => Open(Raw(data + i.at, i.size), i.raw);
    public override byte[] Read(string rel) => items.TryGetValue(rel, out var i) ? Bytes(i) : throw new FileNotFoundException(rel); public override bool Has(string rel) => items.ContainsKey(rel); public override string PathOf(string guid) => guid != null ? byGuid.GetValueOrDefault(guid) : null; public override string GuidOf(string rel) => items.GetValueOrDefault(rel)?.guid; public override JsonObject Info(string rel) => items.GetValueOrDefault(rel)?.info; public override IEnumerable<string> All => items.Keys.Where((string k) => !k.StartsWith("//"));
    /// Videos and raw files are copied out once, because the phone's player wants a real file.
    public override string RealFile(string rel) { var i = items[rel]; var d = Path.Combine(Application.temporaryCachePath, "files"); Directory.CreateDirectory(d); var f = Path.Combine(d, $"{i.guid}-{i.size}{Path.GetExtension(rel)}"); if (!File.Exists(f)) { File.WriteAllBytes(f + ".part", Read(rel)); File.Move(f + ".part", f, true); } return f; }
    /// Puts Assets/StreamingAssets in a real folder.
    public void Unpack(string to, string stamp) { var all = items.Keys.Where(k => k.StartsWith("Assets/StreamingAssets/")).ToArray(); if (all.Length == 0) return; var mark = Path.Combine(to, ".stamp"); if (File.Exists(mark) && File.ReadAllText(mark) == stamp) return; foreach (var k in all) { var f = Path.Combine(to, k["Assets/StreamingAssets/".Length..]); Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllBytes(f, Read(k)); } File.WriteAllText(mark, stamp); }
    static bool Small(string p) => Path.GetExtension(p).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".webp" or ".mp3" or ".ogg" or ".flac" or ".mp4" or ".webm" or ".mkv" or ".3gp" or ".mov" or ".m4v" or ".zip";
    /// Pictures that a model reads as plain numbers (normals, metal) although nobody marked them so. Their packed form would be wrong there, so they go into the game as they are.
    static HashSet<string> Whole(IEnumerable<string> files)
    {
        var o = new HashSet<string>(); if (GameFiles.Current is not { } g) return o; var all = files.ToList(); var pics = all.Where(GameFiles.IsImage).Select(p => Encoding.UTF8.GetBytes(Path.GetFileNameWithoutExtension(p))).ToList();
        foreach (var f in all) if (ModelData.Is(f) && g.Has(f))
        {
            try
            {
                var st = new ModelSettings(); if (g.Info(f)?["model"] is JsonObject j) Json.Fill(st, j, (_, _) => null); if (st.materials == ModelMaterials.None) continue;
                var b = g.Read(f); if (!f.EndsWith(".obj", StringComparison.OrdinalIgnoreCase) && !pics.Any(p => b.AsSpan().IndexOf(p) >= 0)) continue;
                var d = g.Open(f, st); foreach (var m in d.materials) { if ((g.Info(f)?["model"]?["swaps"] as JsonArray)?.Any(x => (string)x?["name"] == m.name && x["material"] != null) == true) continue; foreach (int i in new[] { m.normalTex, m.occlusionTex, m.packed ? m.metalTex : -1 }) if (i >= 0 && i < d.textures.Count && d.textures[i].rel is { } r) o.Add(r); }
            }
            catch (Exception e) when (e is IOException or InvalidDataException or NotSupportedException or System.Text.Json.JsonException) { /* the game says what is wrong with the model */ }
        }
        return o;
    }
    public static void Write(Stream o, JsonObject settings, byte[] code, IReadOnlyList<(string path, string guid, JsonObject info, Func<byte[]> read)> files, Action<float> progress = null)
{
    string tempFileName = Path.GetTempFileName();
    try
    {
        FileStream d = new FileStream(tempFileName, FileMode.Create, FileAccess.ReadWrite); var whole_ = new Lazy<HashSet<string>>(() => Whole(files.Select(f => f.path)));
        JsonArray list;
        try
        {
            list = new JsonArray();
            int num = 0;
            if (code != null)
            {
                Add("//code", null, null, code);
            }
            foreach (var file in files)
            {
                byte[] b = file.read();
                if (GameFiles.IsImage(file.path) && file.info?["texture"] is JsonObject && TextureImport.Of(file.info) is { compression: not TextureCompression.None } import && import.Make(b, file.info, later: true) is var picture && !(picture is Texture2D { Linear: false } && whole_.Value.Contains(file.path)))
                {
                    if (picture is Texture2DArray layers && layers.Packs() is { } lp) { Add("//pack/" + lp.name, null, null, lp.data); b = layers.Stub(); }
                    if (picture is Texture2D t)
                    {
                    var whole = b;
                    if (!t.Holds) t.FromFile(() => (import.Make(whole, file.info) as Texture2D)?.Dots);
                    if (t.Packs() is { } pack)
                    {
                        // the packed picture is all a game needs, so the file itself only leaves its size behind
                        Add("//pack/" + pack.name, null, null, pack.data);
                        b = t.Stub();
                    }
                    }
                }
                Add(file.path, file.guid, file.info, b);
                progress?.Invoke((float)(++num) / (float)files.Count);
            }
            byte[] bytes = Encoding.UTF8.GetBytes(new JsonObject
            {
                ["settings"] = settings.DeepClone(),
                ["files"] = list
            }.ToJsonString());
            byte[] array = new byte[BrotliEncoder.GetMaxCompressedLength(bytes.Length)];
            BrotliEncoder.TryCompress(bytes, array, out var bytesWritten, 9, 22);
            o.Write(Encoding.ASCII.GetBytes("S3DGAME1"));
            o.Write(BitConverter.GetBytes(bytesWritten));
            o.Write(BitConverter.GetBytes(bytes.Length));
            o.Write(array, 0, bytesWritten);
            for (int i = 16 + bytesWritten; i % 16 != 0; i++)
            {
                o.WriteByte(0);
            }
            d.Position = 0L;
            d.CopyTo(o);
        }
        finally
        {
            if (d != null)
            {
                ((IDisposable)d).Dispose();
            }
        }
        void Add(string p, string g, JsonObject m, byte[] subArray)
        {
            while (d.Position % 16 != 0L)
            {
                d.WriteByte(0);
            }
            long position = d.Position;
            int num2 = 0;
            if (!Small(p) && subArray.Length > 64)
            {
                byte[] array2 = new byte[BrotliEncoder.GetMaxCompressedLength(subArray.Length)];
                if (BrotliEncoder.TryCompress(subArray, array2, out var bytesWritten2, (subArray.Length > 4194304) ? 5 : 9, 22) && (double)bytesWritten2 < (double)subArray.Length * 0.95)
                {
                    num2 = subArray.Length;
                    subArray = array2[..bytesWritten2];
                }
            }
            d.Write(subArray);
            JsonObject jsonObject = new JsonObject
            {
                ["p"] = p,
                ["o"] = position,
                ["l"] = subArray.Length,
                ["n"] = num2
            };
            if (g != null)
            {
                jsonObject["g"] = g;
            }
            if (m != null)
            {
                m = (JsonObject)m.DeepClone();
                m.Remove("guid");
                if (m.Count > 0)
                {
                    jsonObject["m"] = m;
                }
            }
            list.Add(jsonObject);
        }
    }
    finally
    {
        File.Delete(tempFileName);
    }
}
    /// Opens the first scene and starts. Everything after this is Runtime.Tick and RenderPipeline.RenderGame.
    public void Start(Func<byte[], System.Reflection.Assembly> load = null) { foreach (var _ in Steps(load, 0)) { } }
    void Load(Func<byte[], System.Reflection.Assembly> load) { Application.isEditor = false; Types.SetUser([]); System.Reflection.Assembly a = null; var have = new Dictionary<string, System.Reflection.Assembly>(); if (Libs.Count > 0) { AppDomain.CurrentDomain.AssemblyResolve += (_, e) => { var n = new System.Reflection.AssemblyName(e.Name).Name; return have.GetValueOrDefault(n) ?? (Libs.TryGetValue(n, out var d) ? have[n] = System.Reflection.Assembly.Load(d) : null); }; foreach (var (n, d) in Libs) if (!have.ContainsKey(n)) { have[n] = System.Reflection.Assembly.Load(d); NativePlugins.Join(have[n]); } Types.SetUser(have.Values.SelectMany(Types.In)); } if (Code != null) { a = (load ?? System.Reflection.Assembly.Load)(Code); NativePlugins.Join(a); Types.SetUser(a.GetTypes().Concat(have.Values.SelectMany(Types.In))); } }
    /// Starts the game a little at a time, so that whoever shows it can draw a line that moves. Files are read and taken apart on the other cores, the things themselves are made here. Gives how far it is.
    public IEnumerable<float> Steps(Func<byte[], System.Reflection.Assembly> load = null, double shaders = 6) {
        Load(load); yield return .06f; Use(Settings); if (SceneManager.buildScenes.Count == 0) throw new InvalidDataException("The game has no scenes"); var first = SceneManager.buildScenes[0];
        var texts = shaders > 0 && items.ContainsKey("//shaders") ? System.Threading.Tasks.Task.Run(() => ShaderStore.Unpack(Bytes(items["//shaders"]))) : null; bool even = shaders > 0; var ahead = even ? new ReadAhead(this, [GuidOf(first), .. (Settings["start"] as JsonArray ?? []).Select(x => (string)x)]) : null; var bite = System.Diagnostics.Stopwatch.StartNew();
        if (texts != null) { while (!texts.IsCompleted) { System.Threading.Thread.Sleep(2); if (bite.ElapsedMilliseconds > 12) { yield return .08f; bite.Restart(); } } foreach (var at in ShaderStore.Make(texts.Result, shaders)) { yield return .08f + .3f * at; bite.Restart(); } }
        if (ahead != null) { while (!ahead.Done) { System.Threading.Thread.Sleep(4); if (bite.ElapsedMilliseconds > 14) { yield return .38f + .2f * ahead.At; bite.Restart(); } } var l = ahead.Order; for (int i = l.Count - 1; i >= 0; i--) { try { if (l[i] != GuidOf(first) && Assets.Get(l[i]) is { } a) { if (a is PrefabAsset m) _ = m.Root; else if (a is Texture2D t) t.Handle(); } } catch (Exception e) { Debug.LogException(e); } if (bite.ElapsedMilliseconds > 14) { yield return .58f + .37f * (l.Count - i) / l.Count; bite.Restart(); } } Forget_(); yield return .96f; }
        var s = SceneFile.Read(Text(first)); s.path = first; s.name = Path.GetFileNameWithoutExtension(first); SceneManager.Open(s); yield return .98f; foreach (var _ in Runtime.Begin(true)) yield return .985f; yield return 1; }
    /// Looks through files and all that they lead to, on some cores at once.
    sealed class ReadAhead { readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> seen = new(); readonly System.Collections.Concurrent.ConcurrentQueue<string> todo = new(); int open, read; public List<string> Order { get; } = new(); readonly System.Threading.Tasks.Task all; public bool Done => all.IsCompleted; public float At { get { int n = seen.Count; return n == 0 ? 0 : System.Threading.Volatile.Read(ref read) / (float)n; } }
        void Add(string g) { if (g == null || !seen.TryAdd(g, 0)) return; System.Threading.Interlocked.Increment(ref open); todo.Enqueue(g); }
        public ReadAhead(GamePack p, IEnumerable<string> from) { foreach (var g in from) Add(g); void Go() { while (System.Threading.Volatile.Read(ref open) > 0) { if (!todo.TryDequeue(out var g)) { System.Threading.Thread.Sleep(1); continue; } try { if (p.PathOf(g) is { } f) { lock (Order) Order.Add(g); foreach (var to in p.Ahead(g, f)) Add(to); } } catch (Exception) { /* the real reading says what is wrong */ } System.Threading.Interlocked.Increment(ref read); System.Threading.Interlocked.Decrement(ref open); } }
            all = System.Threading.Tasks.Task.WhenAll(Enumerable.Range(0, Math.Clamp(Environment.ProcessorCount - 2, 1, 4)).Select(_ => System.Threading.Tasks.Task.Run(Go))); } }
}
/// Chooses the files that a game needs: its scenes, everything they lead to, and the folders that are always taken along.
public static class GameContents {
    /// Some files and everything that they lead to.
    public static List<string> Uses(GameFiles g, IEnumerable<string> files) => Of(g, files, null, false);
    public static List<string> Of(GameFiles g, IEnumerable<string> scenes, JsonObject settings, bool every)
{
    List<string> list = g.All.Where((string p) => g.Has(p)).ToList();
    if (every)
    {
        return list.Where((string p) => !Code(p)).ToList();
    }
    HashSet<string> got = new HashSet<string>();
    Queue<string> todo = new Queue<string>();
    (string, byte[])[] array = list.Where((string p) => !Code(p)).SelectMany((string p) =>
    {
        string fileName = Path.GetFileName(p);
        string text4 = Uri.EscapeDataString(fileName);
        return (text4 == fileName) ? new (string, byte[])[1] { (p, Encoding.UTF8.GetBytes(fileName)) } : new (string, byte[])[2]
        {
            (p, Encoding.UTF8.GetBytes(fileName)),
            (p, Encoding.UTF8.GetBytes(text4))
        };
    }).ToArray();
    foreach (string scene in scenes)
    {
        Take(scene);
    }
    if (settings != null) {
    foreach (string item in list)
    {
        if (GameFiles.IsAsset(item) && LocalizationSettings.Is(g.Text(item)))
        {
            Take(item);
        }
    }
    foreach (string item2 in list)
    {
        JsonObject jsonObject = g.Info(item2);
        if (jsonObject == null)
        {
            continue;
        }
        string? text = (string?)jsonObject["address"];
        if (text == null || text.Length <= 0)
        {
            string? text2 = (string?)jsonObject["labels"];
            if (text2 == null || text2.Length <= 0)
            {
                continue;
            }
        }
        Take(item2);
    }
    foreach (string item3 in list)
    {
        if (item3.Contains("/Resources/") || item3.StartsWith("Assets/StreamingAssets/"))
        {
            Take(item3);
        }
    }
    Scan(Encoding.UTF8.GetBytes(settings.ToJsonString()));
    /* shaders that scripts look for by name */
    foreach (string item4 in list) if (item4.EndsWith(".cs") && !item4.Contains("/Editor/")) foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(g.Text(item4), "\"([^\"\\n]{3,80})\"")) if (m.Groups[1].Value.Contains('/') && g.Text(item4).Contains("Shader.Find")) Take(g.ShaderFile(m.Groups[1].Value));
    }
    string result;
    while (todo.TryDequeue(out result))
    {
        JsonObject jsonObject2 = g.Info(result);
        if (jsonObject2 != null)
        {
            Scan(Encoding.UTF8.GetBytes(jsonObject2.ToJsonString()));
        }
        if (ModelData.Is(result) && g.Kept(g.GuidOf(result)) is { } post) Scan(Encoding.UTF8.GetBytes(ModelChanges.Json(post)));
        if (GameFiles.IsImage(result) || GameFiles.IsSound(result) || GameFiles.IsVideo(result) || GameFiles.IsFont(result))
        {
            continue;
        }
        byte[] array2 = g.Read(result);
        if (result.EndsWith(".obj", StringComparison.OrdinalIgnoreCase)) Take(Path.ChangeExtension(result, ".mtl"));
        if (Model(result) || result.EndsWith(".uxml") || result.EndsWith(".uss") || result.EndsWith(".tss"))
        {
            (string, byte[])[] array3 = array;
            for (int num = 0; num < array3.Length; num++)
            {
                var (text3, array4) = array3[num];
                if (text3 != result && ((ReadOnlySpan<byte>)array2.AsSpan()).IndexOf((ReadOnlySpan<byte>)array4) >= 0)
                {
                    Take(text3);
                }
            }
        }
        else
        {
            Scan(array2);
            /* a shader names the files it includes, and the shaders it falls back to */
            if (Path.GetExtension(result).ToLowerInvariant() is ".shader" or ".compute" or ".hlsl" or ".cginc" or ".glslinc" or ".raytrace")
            {
                string code = Encoding.UTF8.GetString(array2);
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(code, "#[ \\t]*include(?:_with_pragmas)?[ \\t]+[\"<]([^\">\\n]+)[\">]")) Take(g.IncludedPath(m.Groups[1].Value, result) ?? (Path.GetFileName(m.Groups[1].Value) is { } only && result.Contains('/') && g.Has(result[..(result.LastIndexOf('/') + 1)] + only) ? result[..(result.LastIndexOf('/') + 1)] + only : null));
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(code, "(?i)\\b(?:fallback|usepass|dependency\\s+\"[^\"]*\"\\s*=)\\s*\"([^\"\\n]+)\"")) { var n = m.Groups[1].Value; Take(g.ShaderFile(n) ?? (n.Contains('/') ? g.ShaderFile(n[..n.LastIndexOf('/')]) : null)); }
            }
        }
    }
    return list.Where(got.Contains).ToList();
    void Scan(ReadOnlySpan<byte> b)
    {
        int num2 = 0;
        for (int i = 0; i <= b.Length; i++)
        {
            bool flag = i < b.Length;
            if (flag)
            {
                bool flag2;
                switch (b[i])
                {
                case 48:
                case 49:
                case 50:
                case 51:
                case 52:
                case 53:
                case 54:
                case 55:
                case 56:
                case 57:
                case 97:
                case 98:
                case 99:
                case 100:
                case 101:
                case 102:
                    flag2 = true;
                    break;
                default:
                    flag2 = false;
                    break;
                }
                flag = flag2;
            }
            if (flag)
            {
                num2++;
            }
            else
            {
                if (num2 == 32)
                {
                    Take(g.PathOf(Encoding.ASCII.GetString(b.Slice(i - 32, 32))));
                }
                num2 = 0;
            }
        }
    }
    void Take(string p)
    {
        if (p != null && !Code(p) && g.Has(p) && got.Add(p))
        {
            todo.Enqueue(p);
        }
    }
}
    static bool Code(string p) => Path.GetExtension(p) is ".cs" or ".vgraph" or ""; static bool Model(string p) => ModelData.Is(p) || p.EndsWith(".mtl");
}
/// Draws the game's cameras with smooth edges and copies the finished picture to a surface.
public sealed class GameScreen { bool drew; readonly Picture pic = new(); int w, h, s;
    /// Returns false when no camera draws anything.
    public bool Draw(int to, int nw, int nh) { int ns = RenderPipeline.effectsUsed ? 1 : Math.Min(QualitySettings.antiAliasing, GL.maxSamples); if (w != nw || h != nh || s != ns) { (w, h, s) = (nw, nh, ns); drew = false; } int fbo = pic.Open(nw, nh, ns); bool keep = drew && !Star3D.Rendering.OnDemandRendering.willCurrentFrameRender, any = keep || RenderPipeline.RenderGame(fbo, nw, nh); drew = any; if (!Application.isEditor) Star3D.Profiling.Profiler.Close(RenderPipeline.stats); if (!any) { GL.BindFbo(to); GL.Enable(GL.SCISSOR, false); GL.Clear(Color.black); return false; } int f = keep ? pic.Shown : pic.Close(); GL.Enable(GL.SCISSOR, false); GL.BindFbo(f, GL.READ_FBO); GL.BindFbo(to, GL.DRAW_FBO); GL.Blit(nw, nh); GL.BindFbo(to); return true; } }
