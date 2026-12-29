using Star3D; using Star3D.AI; using Star3D.EventSystems; using Star3D.InputSystem; using Star3D.Localization; using Star3D.UI; using Object = Star3D.Object; using Random = Star3D.Random; using System; using System.Diagnostics.CodeAnalysis; using System.Runtime.CompilerServices; using Stopwatch = System.Diagnostics.Stopwatch; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Globalization; using System.Runtime.InteropServices; using System.Text; using System.Text.Json.Nodes; using System.Threading.Tasks;
// Types that Unity keeps in other namespaces than the engine's own.
namespace Star3D.Rendering {
public enum AmbientMode
{
    Skybox = 0,
    Trilight = 1,
    Flat = 3,
    Custom = 4
}
public enum IndexFormat
{
    UInt16,
    UInt32
}
public enum LightProbeUsage
{
    Off = 0,
    BlendProbes = 1,
    UseProxyVolume = 2,
    CustomProvided = 4
}
public enum ReflectionProbeMode { Baked, Custom, Realtime }
public enum ReflectionProbeRefreshMode { OnAwake, EveryFrame, ViaScripting }
public enum ReflectionProbeUsage
{
    Off,
    BlendProbes,
    BlendProbesAndSkybox,
    Simple
}
public enum ShaderPropertyType { Color, Vector, Float, Range, Texture, Int, Toggle }
public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly }
/// Everything under this object is sorted as one piece.
[DisallowMultipleComponent] public sealed class SortingGroup : Behaviour { [Show] public int sortingLayerID { get; set; } [Show] public int sortingOrder { get; set; } public string sortingLayerName { get => SortingLayer.IDToName(sortingLayerID); set => sortingLayerID = SortingLayer.NameToID(value); } internal static int count; internal override void Enter() => count++; internal override void Leave() => count--; }
[Serializable]
public partial struct SphericalHarmonicsL2 : IEquatable<SphericalHarmonicsL2>
{
    private float[] f;

    private static readonly float[] bend = new float[9] { 3.141593f, 2.094395f, 2.094395f, 2.094395f, 0.785398f, 0.785398f, 0.785398f, 0.785398f, 0.785398f };

    public float this[int rgb, int k]
    {
        readonly get
        {
            float[] array = f;
            if (array == null)
            {
                return 0f;
            }
            return array[rgb * 9 + k];
        }
        set
        {
            (f ?? (f = new float[27]))[rgb * 9 + k] = value;
        }
    }

    public void Clear()
    {
        f = null;
    }

    public void AddAmbientLight(Color color)
    {
        this[0, 0] += color.r;
        this[1, 0] += color.g;
        this[2, 0] += color.b;
    }

    private static void Basis(Vector3 d, Span<float> b)
    {
        b[0] = 0.282095f;
        b[1] = 0.488603f * d.y;
        b[2] = 0.488603f * d.z;
        b[3] = 0.488603f * d.x;
        b[4] = 1.092548f * d.x * d.y;
        b[5] = 1.092548f * d.y * d.z;
        b[6] = 0.315392f * (3f * d.z * d.z - 1f);
        b[7] = 1.092548f * d.x * d.z;
        b[8] = 0.546274f * (d.x * d.x - d.y * d.y);
    }

    public void AddDirectionalLight(Vector3 direction, Color color, float intensity)
    {
        Span<float> b = stackalloc float[9];
        Basis(direction.normalized, b);
        for (int i = 0; i < 9; i++)
        {
            float num = b[i] * intensity * bend[i] / (float)Math.PI * ((i == 0) ? 0.282095f : 1f);
            this[0, i] += color.r * num * (float)((i == 0) ? 1 : 1);
            this[1, i] += color.g * num;
            this[2, i] += color.b * num;
        }
    }

    public readonly void Evaluate(Vector3[] directions, Color[] results)
    {
        Span<float> b = stackalloc float[9];
        for (int i = 0; i < directions.Length; i++)
        {
            Basis(directions[i].normalized, b);
            float num = this[0, 0];
            float num2 = this[1, 0];
            float num3 = this[2, 0];
            for (int j = 1; j < 9; j++)
            {
                num += this[0, j] * b[j];
                num2 += this[1, j] * b[j];
                num3 += this[2, j] * b[j];
            }
            results[i] = new Color(num, num2, num3);
        }
    }

    public readonly bool Equals(SphericalHarmonicsL2 other)
    {
        for (int i = 0; i < 27; i++)
        {
            float[] array = f;
            float num = ((array != null) ? array[i] : 0f);
            float[] array2 = other.f;
            if (num != ((array2 != null) ? array2[i] : 0f))
            {
                return false;
            }
        }
        return true;
    }

    public static SphericalHarmonicsL2 operator +(SphericalHarmonicsL2 a, SphericalHarmonicsL2 b)
    {
        SphericalHarmonicsL2 result = default;
        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 9; j++)
            {
                result[i, j] = a[i, j] + b[i, j];
            }
        }
        return result;
    }

    public static SphericalHarmonicsL2 operator *(SphericalHarmonicsL2 a, float s)
    {
        SphericalHarmonicsL2 result = default;
        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 9; j++)
            {
                result[i, j] = a[i, j] * s;
            }
        }
        return result;
    }
}
public struct SubMeshDescriptor(int start, int count, MeshTopology t = MeshTopology.Triangles)
{
    public int indexStart = start;

    public int indexCount = count;

    public int baseVertex = 0;

    public int firstVertex = 0;

    public int vertexCount = 0;

    public MeshTopology topology = t;

    public Bounds bounds = default;
}
public enum TextureDimension
{
    Unknown = -1,
    None,
    Any,
    Tex2D,
    Tex3D,
    Cube,
    Tex2DArray,
    CubeArray
}
}
namespace Star3D.SceneManagement {
public enum LoadSceneMode { Single, Additive }
public sealed partial class Scene { public string name = "Untitled", path; internal readonly List<GameObject> roots = new(); public GameObject[] GetRootGameObjects() => roots.ToArray(); public int rootCount => roots.Count; public bool isLoaded => SceneManager.loaded.Contains(this); public SceneRender render = new SceneRender(); public int buildIndex => SceneManager.buildScenes.IndexOf(path); /// Turns on every active object after loading.
    public void Wake() { foreach (var r in roots.ToArray()) r.RefreshTree(); } public IEnumerable<GameObject> Everything() { static IEnumerable<GameObject> Go(GameObject g) { yield return g; foreach (var k in g.transform.kids.ToArray()) foreach (var x in Go(k.gameObject)) yield return x; } foreach (var r in roots.ToArray()) foreach (var g in Go(r)) yield return g; } 
    public int handle => RuntimeHelpers.GetHashCode(this);

    public bool isDirty { get; set; }

    /// Stays the same when the editor makes the scene again.
    public string key;

    internal static readonly Scene none = new() { name = null };

    public bool IsValid()
    {
        return this != none;
    }

    public void GetRootGameObjects(List<GameObject> rootGameObjects)
    {
        rootGameObjects.Clear();
        rootGameObjects.AddRange(roots);
    }
}
public static partial class SceneManager {
    internal static readonly List<Scene> loaded = new(); internal static Scene current; public static List<string> buildScenes = new(); public static event Action<Scene, LoadSceneMode> sceneLoaded; internal static (string p, LoadSceneMode m)? pending; public static Func<string, string> readScene = _ => null;
    public static event Action<Scene> sceneUnloaded; public static event Action<Scene, Scene> activeSceneChanged; static readonly List<Loading> loads = new(); sealed class Loading : AsyncOperation { public string path, json; public LoadSceneMode mode; public string[] need; public int at; public string drop; }
    internal static void Quiet() { pending = null; loads.Clear(); sceneLoaded = null; sceneUnloaded = null; activeSceneChanged = null; }
    static string PathOf(string n) => buildScenes.Find(s => s == n || Path.GetFileNameWithoutExtension(s) == n) ?? AssetBundle.Scenes.FirstOrDefault(s => s == n || Path.GetFileNameWithoutExtension(s) == n); public static AsyncOperation LoadSceneAsync(string sceneName, LoadSceneMode m = default) { if (PathOf(sceneName) is not { } p) { LoadScene(sceneName, m); return null; } var l = new Loading { path = p, mode = m }; loads.Add(l); return l; } public static AsyncOperation LoadSceneAsync(int sceneBuildIndex, LoadSceneMode mode = default) { if (sceneBuildIndex < 0 || sceneBuildIndex >= buildScenes.Count) { LoadScene(sceneBuildIndex, mode); return null; } return LoadSceneAsync(buildScenes[sceneBuildIndex], mode); }
    public static AsyncOperation UnloadSceneAsync(string sceneName) { var l = new Loading { drop = sceneName }; loads.Add(l); return l; } public static AsyncOperation UnloadSceneAsync(Scene scene) => UnloadSceneAsync(scene.name); public static Scene GetSceneByName(string n) => loaded.Find(s => s.name == n); public static Scene GetSceneByBuildIndex(int i) => loaded.Find(s => s.buildIndex == i); public static bool SetActiveScene(Scene scene) { if (scene == null || !loaded.Contains(scene)) return false; var o = current; current = scene; activeSceneChanged?.Invoke(o, scene); return true; } public static void MoveGameObjectToScene(GameObject go, Scene scene) { foreach (var o in loaded) o.roots.Remove(go); scene.roots.Add(go); go.transform.SetScene(scene); }
    static void Unload(string n) { var s = loaded.Find(x => x.name == n); if (s == null || loaded.Count < 2) { Debug.LogWarning($"Scene '{n}' can't be unloaded"); return; } foreach (var g in s.roots.ToArray()) g.Kill(); loaded.Remove(s); if (current == s) current = loaded[^1]; sceneUnloaded?.Invoke(s); }
    /// Reads what a scene needs a little in each frame, so the picture keeps moving, then opens it.
    static void RunLoads() { if (loads.Count == 0) return; var l = loads[0]; if (l.drop != null) { loads.RemoveAt(0); Unload(l.drop); l.Finish(); return; } if (l.need == null) { l.json = readScene(l.path); if (l.json == null) { Debug.LogError("Scene file not found: " + l.path); loads.RemoveAt(0); l.Finish(); return; } l.need = System.Text.RegularExpressions.Regex.Matches(l.json, "\"guid\": ?\"([^\"]+)\"").Select(m => m.Groups[1].Value).Distinct().ToArray(); } var w = System.Diagnostics.Stopwatch.StartNew(); while (l.at < l.need.Length && w.ElapsedMilliseconds < 8) { if (Assets.Get(l.need[l.at++]) is PrefabAsset p) _ = p.Root; } l.progress = .9f * l.at / Math.Max(1, l.need.Length); if (l.at < l.need.Length || !l.allowSceneActivation) return; loads.RemoveAt(0); pending = (l.path, l.mode); Open_(); l.Finish(); }
    internal static bool Waiting => pending != null || loads.Count > 0; internal static void RunPending() { RunLoads(); Open_(); }
    public static Scene GetActiveScene() => current; public static int sceneCount => loaded.Count; public static Scene GetSceneAt(int index) => loaded[index]; public static int sceneCountInBuildSettings => buildScenes.Count; internal static IEnumerable<GameObject> All() => loaded.ToArray().SelectMany(s => s.Everything());
    public static void LoadScene(string sceneName, LoadSceneMode mode = default) { var p = PathOf(sceneName); if (p == null) { Debug.LogError($"Scene '{sceneName}' couldn't be loaded because it has not been added to the build scenes"); return; } pending = (p, mode); } public static void LoadScene(int sceneBuildIndex, LoadSceneMode mode = default) { if (sceneBuildIndex < 0 || sceneBuildIndex >= buildScenes.Count) Debug.LogError($"There is no build scene with index {sceneBuildIndex}"); else pending = (buildScenes[sceneBuildIndex], mode); }
    /// Makes this the only open scene. Used by the editor and by the player at start.
    public static void Open(Scene s) { loaded.Clear(); loaded.Add(s); current = s; }
    /// For the editor: another scene beside the open ones, one in the place of another, one gone, and all of them put aside for a moment.
    public static void Add(Scene s) { loaded.Add(s); current ??= s; } public static void Exchange(Scene old, Scene s) { int i = loaded.IndexOf(old); if (i < 0) return; loaded[i] = s; if (current == old) current = s; } public static void Drop(Scene s) { loaded.Remove(s); if (current == s) current = loaded.Count > 0 ? loaded[0] : null; } public static (Scene[], Scene) Hold() => (loaded.ToArray(), current); public static void Back((Scene[] all, Scene now) k) { loaded.Clear(); loaded.AddRange(k.all); current = k.now; }
    static void Open_() { if (pending is not { } q) return; pending = null; var json = readScene(q.p); if (json == null) { Debug.LogError("Scene file not found: " + q.p); return; } if (q.m == LoadSceneMode.Single) { var keep = new Scene { name = "DontDestroyOnLoad" }; foreach (var o in loaded.ToArray()) foreach (var g in o.roots.ToArray()) if (g.persistent) { o.roots.Remove(g); keep.roots.Add(g); g.transform.SetScene(keep); } else g.Kill(); loaded.Clear(); if (keep.roots.Count > 0) loaded.Add(keep); Time.levelStart = Time.time; } var s = SceneFile.Read(json); s.path = q.p; s.name = Path.GetFileNameWithoutExtension(q.p); loaded.Add(s); if (q.m == LoadSceneMode.Single) { var was = current; current = s; if (was != s) activeSceneChanged?.Invoke(was, s); } foreach (var g in s.roots.ToArray()) g.RefreshTree(); sceneLoaded?.Invoke(s, q.m); if (q.m == LoadSceneMode.Single && Runtime.isPlaying) Application.GiveBack(false); }

    public static int loadedSceneCount => loaded.Count;

    public static Scene GetSceneByPath(string scenePath)
    {
        return loaded.FirstOrDefault((Scene s) => s.path == scenePath);
    }

    public static Scene CreateScene(string sceneName)
    {
        Scene scene = new Scene
        {
            name = sceneName
        };
        loaded.Add(scene);
        return scene;
    }

    public static void MergeScenes(Scene sourceScene, Scene destinationScene)
    {
        GameObject[] rootGameObjects = sourceScene.GetRootGameObjects();
        for (int i = 0; i < rootGameObjects.Length; i++)
        {
            MoveGameObjectToScene(rootGameObjects[i], destinationScene);
        }
        loaded.Remove(sourceScene);
    }
}
}
namespace Star3D.Serialization {
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)] public sealed class FormerlySerializedAsAttribute(string oldName) : Attribute { public readonly string oldName = oldName; }
}
namespace Star3D.Profiling {
/// Measures where the time of each picture goes.
public static partial class Profiler {
    public sealed class Sample { public string name; public Sample parent; public List<Sample> kids; public long ticks, bytes, t0, b0; public int calls; public double ms => ticks * 1000.0 / Stopwatch.Frequency; public double selfMs => ms - (kids?.Sum(k => k.ms) ?? 0); public Sample Kid(string n) { if (kids != null) foreach (var k in kids) if (k.name == n) return k; var x = new Sample { name = n, parent = this }; (kids ??= new()).Add(x); return x; } }
    public sealed class Picture { public int number; public Sample root; public FrameStats draw; public double ms, scripts, physics, animation, render, gpu, other; public long bytes; public long memory; public int gc; }
    public static bool on; public const int Keep = 300; public static readonly List<Picture> pictures = new(); [ThreadStatic] static Sample cur; static int count, gcs; static long tAll;
    public static bool enabled { get => on; set => on = value; } public static void BeginSample(string name) => Begin(name); public static void EndSample() => End();
    internal static void Begin(string n) { if (!on || cur == null) return; var s = cur.Kid(n); s.calls++; s.t0 = Stopwatch.GetTimestamp(); s.b0 = GC.GetAllocatedBytesForCurrentThread(); cur = s; }
    internal static void End() { if (!on || cur?.parent == null) return; cur.ticks += Stopwatch.GetTimestamp() - cur.t0; cur.bytes += GC.GetAllocatedBytesForCurrentThread() - cur.b0; cur = cur.parent; }
    static Sample root; /// The top of the picture being measured, for a thread that joins in.
    public static void Join(bool yes) { if (!on) return; cur = yes ? root : null; }
    public static void Open() { if (!on) { cur = null; return; } root = cur = new Sample { name = "Picture" }; root.t0 = tAll = Stopwatch.GetTimestamp(); root.b0 = GC.GetAllocatedBytesForCurrentThread(); }
    public static void Close(FrameStats d) { if (!on || root == null) return; while (cur?.parent != null) End(); root.ticks = Stopwatch.GetTimestamp() - tAll; root.bytes = root.kids?.Sum(k => k.bytes) ?? 0; int g = GC.CollectionCount(0); var p = new Picture { number = ++count, root = root, draw = d, ms = root.ms, bytes = root.bytes, memory = GC.GetTotalMemory(false), gc = g - gcs }; gcs = g; double Of(params string[] n) => root.kids?.SelectMany(k => k.name == "Game" ? k.kids ?? [] : [k]).Where(k => n.Contains(k.name)).Sum(k => k.ms) ?? 0; p.scripts = Of("Start", "FixedUpdate", "Update", "LateUpdate", "Coroutines"); p.physics = Of("Physics", "Physics 2D"); p.animation = Of("Animation"); p.render = Of("Drawing", "Interface"); p.gpu = Of("Waiting for graphics"); p.other = Math.Max(0, p.ms - p.scripts - p.physics - p.animation - p.render - p.gpu); pictures.Add(p); if (pictures.Count > Keep) pictures.RemoveAt(0); root = cur = null; }
    public static void Clear() { pictures.Clear(); count = 0; }
}
}
namespace Unity.Profiling {
public readonly partial struct ProfilerMarker(string name) { public void Begin() => Profiler.Begin(name); public void End() => Profiler.End(); public Scope Auto() { Profiler.Begin(name); return new(); } public readonly struct Scope : IDisposable { public void Dispose() => Profiler.End(); } }
}
namespace Star3D {
public enum AudioType { UNKNOWN, MPEG = 13, OGGVORBIS = 14, WAV = 20, ACC = 1, AIFF = 2, IT = 10, MOD = 12, S3M = 17, XM = 21, XMA = 22, VAG = 23, AUDIOQUEUE = 24 }
public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
public enum HorizontalWrapMode { Wrap, Overflow }
public enum VerticalWrapMode { Truncate, Overflow }
/// The phone's own keyboard. The app that runs the game shows it.
public partial class TouchScreenKeyboard { public enum Status { Visible, Done, Canceled, LostFocus } internal static bool whole; /// What is marked in the line of the keyboard when it opens.
    public RangeInt selection { get; set; } public bool canGetSelection => true; public bool canSetSelection => true; public static bool hideInput { get; set; } public static bool isInPlaceEditingAllowed => false; internal static TouchScreenKeyboard live; public static event Action<TouchScreenKeyboard> opened, closed; public string text = ""; public Status status { get; private set; } public bool active { get => live == this; set { if (!value && live == this) Close(Status.Done); } } public bool multiline { get; private set; } public bool secure { get; private set; } public TouchScreenKeyboardType type { get; private set; } public string placeholder { get; private set; } = ""; public int characterLimit; public static bool isSupported => opened != null; public static bool visible => live != null; internal Action<string> changed; internal Action<Status> ended;
    public static TouchScreenKeyboard Open(string t, TouchScreenKeyboardType keyboardType = 0, bool autocorrection = true, bool multiline = false, bool secure = false, bool alert = false, string textPlaceholder = "", int limit = 0) { live?.Close(Status.LostFocus); var k = new TouchScreenKeyboard { text = t, type = keyboardType, multiline = multiline, secure = secure, placeholder = textPlaceholder, characterLimit = limit }; k.selection = whole ? new(0, t.Length) : new(t.Length, 0); whole = false; live = k; opened?.Invoke(k); return k; } /// The app reports what was typed.
    public void Typed(string t) { text = t; changed?.Invoke(t); } public void Close(Status s) { if (live != this) return; live = null; status = s; closed?.Invoke(this); ended?.Invoke(s); } }
public enum TouchScreenKeyboardType { Default, ASCIICapable, NumbersAndPunctuation, URL, NumberPad, PhonePad, NamePhonePad, EmailAddress, Social = 9, Search, DecimalPad, OneTimeCode = 12 }
/// Picks its picture by looking at its neighbours, so that edges and corners fit by themselves.
[CreateAssetMenu(menuName = "Rule Tile")] public class RuleTile : TileBase {
    public enum Output { Single, Random, Animation } public enum Transform_ { Fixed, Rotated, MirrorX, MirrorY, MirrorXY } public enum Neighbor { Any, This, NotThis }
    /// neighbors goes row by row from the top left; the middle is left out.
    [Serializable] public sealed class TilingRule { public Sprite[] sprites = []; public Output output; public Transform_ ruleTransform; public Tile.ColliderType colliderType = Tile.ColliderType.Sprite; public float animationSpeed = 1; public Neighbor[] neighbors = new Neighbor[8]; public GameObject gameObject; }
    public Sprite defaultSprite; public Tile.ColliderType defaultColliderType = Tile.ColliderType.Sprite; public GameObject defaultGameObject; public List<TilingRule> tilingRules = new(); static readonly (int x, int y)[] around = [(-1, 1), (0, 1), (1, 1), (-1, 0), (1, 0), (-1, -1), (0, -1), (1, -1)]; internal override Sprite Face => defaultSprite ?? tilingRules.SelectMany(r => r.sprites).FirstOrDefault();
    internal TileBase self; public virtual bool RuleMatch(Neighbor n, TileBase other) => n switch { Neighbor.This => ReferenceEquals(other, self ?? this), Neighbor.NotThis => !ReferenceEquals(other, self ?? this), _ => true }; internal virtual int Turns => 4; internal virtual bool Turned => true; public override void RefreshTile(Vector3Int p, ITilemap t) { for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { var q = new Vector3Int(p.x + x, p.y + y, p.z); if (x == 0 && y == 0 || t.GetTile(q) is RuleTile or RuleOverrideTile) t.RefreshTile(q); } }
    internal virtual bool Fits(TilingRule r, Vector3Int p, ITilemap t, int turn, bool mx, bool my) { for (int i = 0; i < 8 && i < r.neighbors.Length; i++) { if (r.neighbors[i] == Neighbor.Any) continue; var (x, y) = around[i]; if (mx) x = -x; if (my) y = -y; for (int k = 0; k < turn; k++) (x, y) = (y, -x); if (!RuleMatch(r.neighbors[i], t.GetTile(new Vector3Int(p.x + x, p.y + y, p.z)))) return false; } return true; }
    (TilingRule r, Matrix4x4 m) Find(Vector3Int p, ITilemap t) { Matrix4x4 S(float x, float y) => Turned ? Matrix4x4.Scale(new(x, y, 1)) : Matrix4x4.identity; foreach (var r in tilingRules) { if (Fits(r, p, t, 0, false, false)) return (r, Matrix4x4.identity); if (r.ruleTransform == Transform_.Rotated) for (int k = 1; k < Turns; k++) if (Fits(r, p, t, k, false, false)) return (r, Turned ? Matrix4x4.Rotate(Quaternion.Euler(0, 0, -360f / Turns * k)) : Matrix4x4.identity); if (r.ruleTransform is Transform_.MirrorX or Transform_.MirrorXY && Fits(r, p, t, 0, true, false)) return (r, S(-1, 1)); if (r.ruleTransform is Transform_.MirrorY or Transform_.MirrorXY && Fits(r, p, t, 0, false, true)) return (r, S(1, -1)); if (r.ruleTransform == Transform_.MirrorXY && Fits(r, p, t, 0, true, true)) return (r, S(-1, -1)); } return (null, Matrix4x4.identity); }
    public override void GetTileData(Vector3Int p, ITilemap t, ref TileData d) { d.color = Color.white; d.flags = TileFlags.LockTransform; var (r, m) = Find(p, t); d.transform = m; if (r == null || r.sprites.Length == 0) { d.sprite = defaultSprite; d.colliderType = (TileColliderType)defaultColliderType; d.gameObject = defaultGameObject; return; } d.colliderType = (TileColliderType)r.colliderType; d.gameObject = r.gameObject; d.sprite = r.output == Output.Random ? r.sprites[Math.Min(r.sprites.Length - 1, (int)(Hash.At(p, 3) * r.sprites.Length))] : r.sprites[0]; }
    public override bool GetTileAnimationData(Vector3Int p, ITilemap t, ref TileAnimationData d) { var (r, _) = Find(p, t); if (r is not { output: Output.Animation } || r.sprites.Length == 0) return false; d.animatedSprites = r.sprites; d.animationSpeed = r.animationSpeed; return true; }
}
/// A rule tile whose rules may use numbers of its own.
public class RuleTile<T> : RuleTile { public Type m_NeighborType => typeof(T); }
/// Rule tiles for maps of six sided cells: the neighbours go from the right against the clock, and two of the eight places stay free.
[CreateAssetMenu(menuName = "Hexagonal Rule Tile")] public class HexagonalRuleTile : RuleTile { static readonly (int x, int y)[][] ring = [[(1, 0), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1)], [(1, 0), (1, 1), (0, 1), (-1, 0), (0, -1), (1, -1)]]; internal override bool Fits(TilingRule r, Vector3Int p, ITilemap t, int turn, bool mx, bool my) { var a = ring[p.y & 1]; for (int i = 0; i < 6 && i < r.neighbors.Length; i++) { if (r.neighbors[i] == Neighbor.Any) continue; int k = i; if (mx) k = (9 - k) % 6; if (my) k = (6 - k) % 6; k = (k - turn + 6) % 6; var (x, y) = a[k]; if (!RuleMatch(r.neighbors[i], t.GetTile(new Vector3Int(p.x + x, p.y + y, p.z)))) return false; } return true; } internal override int Turns => 6; }
/// The same rules on slanted maps, where a turn changes the picture instead of turning it.
[CreateAssetMenu(menuName = "Isometric Rule Tile")] public class IsometricRuleTile : RuleTile { internal override bool Turned => false; }
/// Another rule tile with other pictures.
[CreateAssetMenu(menuName = "Rule Override Tile")] public class RuleOverrideTile : TileBase { [Serializable] public sealed class TileSpritePair { public Sprite m_OriginalSprite, m_OverrideSprite; } public RuleTile m_Tile; public List<TileSpritePair> m_Sprites = new(); Sprite For(Sprite s) => m_Sprites.Find(x => ReferenceEquals(x.m_OriginalSprite, s))?.m_OverrideSprite ?? s; internal override Sprite Face => For(m_Tile?.Face); public override void RefreshTile(Vector3Int p, ITilemap t) { if (m_Tile != null) m_Tile.RefreshTile(p, t); else base.RefreshTile(p, t); }
    public override void GetTileData(Vector3Int p, ITilemap t, ref TileData d) { if (m_Tile == null) return; m_Tile.self = this; try { m_Tile.GetTileData(p, t, ref d); } finally { m_Tile.self = null; } d.sprite = For(d.sprite); } public override bool GetTileAnimationData(Vector3Int p, ITilemap t, ref TileAnimationData d) { if (m_Tile == null) return false; m_Tile.self = this; try { if (!m_Tile.GetTileAnimationData(p, t, ref d)) return false; } finally { m_Tile.self = null; } d.animatedSprites = d.animatedSprites.Select(For).ToArray(); return true; } }
public struct BoundingSphere { public Vector3 position; public float radius; public BoundingSphere(Vector3 pos, float rad) { position = pos; radius = rad; } }
}
namespace Star3D.VFX {
/// Very many particles that live on the graphics chip: up to a quarter of a million of them.
public sealed partial class VisualEffect : Renderer {
    [Show, Header("Making"), Range(100, 262144)] public int capacity { get; set; } = 20000; [Show, Min(0)] public float rate { get; set; } = 4000; [Show] public Vector2 lifetime { get; set; } = new(1.5f, 3); [Show] public VfxShape shape { get; set; } = VfxShape.Sphere; [Show] public Vector3 shapeSize { get; set; } = Vector3.one; [Show, Tooltip("Speed away from the middle of the shape")] public Vector2 speed { get; set; } = new(.2f, 1); [Show, Tooltip("Speed along the object's up")] public Vector2 upSpeed { get; set; } = new(1, 2); [Show] public bool localSpace { get; set; }
    [Show, Header("Moving")] public Vector3 gravity { get; set; } = new(0, -.5f, 0); [Show, Range(0, 10)] public float drag { get; set; } = .4f; [Show, Min(0)] public float turbulence { get; set; } = 1.2f; [Show, Min(.01f)] public float turbulenceSize { get; set; } = 1.5f; [Show] public float turbulenceSpeed { get; set; } = .4f; [Show] public Transform attractor { get; set; } [Show] public float attraction { get; set; } [Show, Tooltip("Turning around the object's up")] public float swirl { get; set; } [Show] public bool ground { get; set; } [Show, Tooltip("Height of the ground in the world")] public float groundHeight { get; set; } [Show, Range(0, 1)] public float bounce { get; set; } = .4f;
    [Show, Header("Looking")] public Texture2D picture { get; set; } [Show] public bool additive { get; set; } = true; [Show] public Gradient colorOverLife { get; set; } = Fire(); [Show, Min(0)] public float brightness { get; set; } = 1; [Show] public Vector2 size { get; set; } = new(.03f, .08f); [Show] public AnimationCurve sizeOverLife { get; set; } = new(new Keyframe(0, .4f), new Keyframe(.2f, 1), new Keyframe(1, 0)); [Show, Min(0), Tooltip("Makes them longer the faster they go")] public float stretch { get; set; } [Show] public Vector3 boundsSize { get; set; } = new(10, 10, 10);
    static Gradient Fire() { var g = new Gradient(); g.SetKeys([new(new(1, .95f, .6f), 0), new(new(1, .5f, .12f), .35f), new(new(.7f, .1f, .25f), .8f), new(new(.15f, .1f, .5f), 1)], [new(0, 0), new(1, .1f), new(1, .6f), new(0, 1)]); return g; }
    internal override Mesh DrawMesh => null; public override Bounds bounds => run?.Box ?? new(transform.position, boundsSize); bool playing = true; public bool isPlaying => playing; public void Reinit() { Restart(); clear = true; time = 0; head = 0; owed = 0; } public void SendBurst(int n) => owed += n; public float time { get; private set; } internal static bool any; internal static readonly List<VisualEffect> effects = new(); internal override void Enter() { base.Enter(); effects.Add(this); Begin(); } internal override void Leave() { base.Leave(); effects.Remove(this); }
    // two sets of numbers: one is read while the other is written
    readonly int[] vbo = new int[2], vao = new int[2], draw = new int[2]; int epoch, made, now, head, lut, lutKey; bool clear; float owed; int stepped = -1; static readonly System.Diagnostics.Stopwatch wall = System.Diagnostics.Stopwatch.StartNew(); double last; public bool preview = true;
    const string Noise = "vec3 h3(vec3 p) { p = vec3(dot(p, vec3(127.1, 311.7, 74.7)), dot(p, vec3(269.5, 183.3, 246.1)), dot(p, vec3(113.5, 271.9, 124.6))); return fract(sin(p) * 43758.5453) * 2.0 - 1.0; } float gn(vec3 p) { vec3 i = floor(p), f = fract(p), u = f * f * (3.0 - 2.0 * f); return mix(mix(mix(dot(h3(i), f), dot(h3(i + vec3(1, 0, 0)), f - vec3(1, 0, 0)), u.x), mix(dot(h3(i + vec3(0, 1, 0)), f - vec3(0, 1, 0)), dot(h3(i + vec3(1, 1, 0)), f - vec3(1, 1, 0)), u.x), u.y), mix(mix(dot(h3(i + vec3(0, 0, 1)), f - vec3(0, 0, 1)), dot(h3(i + vec3(1, 0, 1)), f - vec3(1, 0, 1)), u.x), mix(dot(h3(i + vec3(0, 1, 1)), f - vec3(0, 1, 1)), dot(h3(i + vec3(1, 1, 1)), f - vec3(1, 1, 1)), u.x), u.y), u.z); } vec3 curl(vec3 p) { const float e = 0.1; float a = gn(p + vec3(0, e, 0)) - gn(p - vec3(0, e, 0)), b = gn(p + vec3(0, 0, e) + 31.4) - gn(p - vec3(0, 0, e) + 31.4), c = gn(p + vec3(e, 0, 0) + 71.7) - gn(p - vec3(e, 0, 0) + 71.7), d = gn(p + vec3(0, 0, e) + 71.7) - gn(p - vec3(0, 0, e) + 71.7), f = gn(p + vec3(0, e, 0) + 31.4) - gn(p - vec3(0, e, 0) + 31.4), g = gn(p + vec3(e, 0, 0)) - gn(p - vec3(e, 0, 0)); return vec3(a - b, d - c, f - g) / (2.0 * e); }";
    static readonly ShaderProgram step = new("VfxStep", "layout(location=0) in vec4 aP; layout(location=1) in vec4 aV; out vec4 oP; out vec4 oV; uniform vec4 uT, uL, uSh, uSp, uG, uTb, uAt, uGr; uniform ivec4 uE; uniform mat4 uM; uniform vec3 uUp, uC0; " + Noise + " float r(uint n) { n = (n ^ 61u) ^ (n >> 16); n *= 9u; n ^= n >> 4; n *= 0x27d4eb2du; n ^= n >> 15; return float(n >> 8) / 16777216.0; } void main() { int id = gl_VertexID, k = (id - uE.x + uE.z) % uE.z; if (uE.w == 1) { oP = vec4(0.0, 0.0, 0.0, 1.0); oV = vec4(0.0, 0.0, 0.0, 0.0); if (k >= uE.y) return; } vec3 p = aP.xyz, v = aV.xyz; float age = aP.w, life = aV.w, dt = uT.x; if (k < uE.y) { uint s = uint(id) * 1973u + uint(uT.z) * 9277u; float a = r(s + 1u), b = r(s + 2u), c = r(s + 3u), d = r(s + 4u), th = 6.2831853 * a, z = 2.0 * b - 1.0, q = sqrt(max(0.0, 1.0 - z * z)); vec3 dir = vec3(q * cos(th), z, q * sin(th)), l = vec3(0.0); int sh = int(uSh.w); if (sh == 1) l = dir * pow(c, 0.3333); else if (sh == 2) l = dir; else if (sh == 3) { l = vec3(a, b, c) * 2.0 - 1.0; } else if (sh == 4) { dir = vec3(cos(th), 0.0, sin(th)); l = dir * sqrt(c); } else if (sh == 5) { dir = vec3(cos(th), 0.0, sin(th)); l = dir * sqrt(c); dir = normalize(dir * sqrt(c) * 0.6 + vec3(0.0, 1.0, 0.0)); } else if (sh == 6) { l = vec3(a * 2.0 - 1.0, 0.0, 0.0); dir = vec3(0.0); } l *= uSh.xyz * 0.5; vec3 w0 = vec3(dir * mix(uSp.x, uSp.y, d) + vec3(0.0, mix(uSp.z, uSp.w, r(s + 5u)), 0.0)); p = (uM * vec4(l, 1.0)).xyz; v = mat3(uM) * w0; life = mix(uL.x, uL.y, r(s + 6u)); age = dt * (float(k) + r(s + 7u)) / float(max(uE.y, 1)); dt = age; p += v * dt; } else if (age < life) age += dt; if (age < life) { v += uG.xyz * dt; if (uTb.x > 0.0) v += curl(p / uTb.y + vec3(0.0, uTb.z * uT.y, 0.0)) * uTb.x * dt * 4.0; if (uAt.w != 0.0) { vec3 d = uAt.xyz - p; v += normalize(d + 1e-5) * uAt.w * dt; } if (uG.w != 0.0) { vec3 d = p - uC0; d -= uUp * dot(d, uUp); v += cross(uUp, d) / max(length(d), 0.1) * uG.w * dt; } v *= exp(-uL.z * dt); p += v * dt; if (uGr.x > 0.5 && p.y < uGr.y && v.y < 0.0) { p.y = uGr.y; v.y *= -uGr.z; v.xz *= 0.85; } } oP = vec4(p, age); oV = vec4(v, life); }", "out vec4 o; void main() { o = vec4(0.0); }") { feedback = ["oP", "oV"] },
        show = new("Vfx", "layout(location=0) in vec4 aP; layout(location=1) in vec4 aV; uniform mat4 uVP, uM; uniform vec3 uR, uU, uEye; uniform vec4 uS; uniform sampler2D uLut; out vec2 vUv; out vec4 vCol; void main() { vec2 c = vec2(gl_VertexID == 1 || gl_VertexID == 2 || gl_VertexID == 4 ? 1.0 : 0.0, gl_VertexID == 2 || gl_VertexID == 4 || gl_VertexID == 5 ? 1.0 : 0.0); if (aP.w >= aV.w) { gl_Position = vec4(2.0, 2.0, 2.0, 1.0); vUv = c; vCol = vec4(0.0); return; } float t = aP.w / max(aV.w, 1e-4), h = fract(sin(float(gl_InstanceID) * 12.9898) * 43758.5453); vec4 s = texture(uLut, vec2(t * 0.984375 + 0.0078125, 0.75)); vCol = texture(uLut, vec2(t * 0.984375 + 0.0078125, 0.25)); vCol.rgb = pow(vCol.rgb, vec3(2.2)) * uS.w; float z = mix(uS.x, uS.y, h) * s.r; vec3 p = (uM * vec4(aP.xyz, 1.0)).xyz, r = uR, u = uU; if (uS.z > 0.0) { vec3 v = mat3(uM) * aV.xyz; float l = length(v); if (l > 1e-3) { u = v / l; r = normalize(cross(u, p - uEye) + 1e-6); u *= 1.0 + l * uS.z; } } vec2 q = (c - 0.5) * z; gl_Position = uVP * vec4(p + r * q.x + u * q.y, 1.0); vUv = c; }", "in vec2 vUv; in vec4 vCol; out vec4 o; uniform sampler2D uTex; uniform ivec2 uK; uniform float uEx; void main() { vec4 c = vCol; if (uK.x == 1) c *= texture(uTex, vUv); else { float d = length(vUv - 0.5) * 2.0; c.a *= smoothstep(1.0, 0.0, d); } if (uEx > 0.0) { float fm = floor(uEx / 1000.0); vec3 x = c.rgb * (uEx - fm * 1000.0); x = fm > 1.5 ? clamp((((x * 1.313386) * (0.2 * (x * 1.313386) + 0.0696) + 0.00544) / ((x * 1.313386) * (0.2 * (x * 1.313386) + 0.29) + 0.0816) - 0.0666667) * 1.313386, 0.0, 1.0) : fm > 0.5 ? clamp(x, 0.0, 1.0) : clamp((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14), 0.0, 1.0); c.rgb = mix(x * 12.92, 1.055 * pow(max(x, vec3(1e-5)), vec3(1.0 / 2.4)) - 0.055, step(0.0031308, x)); } if (uK.y == 1) o = vec4(c.rgb * c.a, 0.0); else o = vec4(c.rgb * c.a, c.a); }");
    static void Two(int buf, int div) { GL.BindBuffer(GL.ARRAY, buf); GL.Attrib(0, 4, GL.FLOAT, false, 32, 0, div); GL.Attrib(1, 4, GL.FLOAT, false, 32, 16, div); }
    /// Moves every effect on by one picture. Runs before anything is drawn.
    internal static void StepAll(int frame) { foreach (var e in effects) if (e.enabled && e.gameObject.activeInHierarchy) e.Step(frame); }
    void Step(int frame) { if (stepped == frame) return; stepped = frame; double t = wall.Elapsed.TotalSeconds; float dt = Runtime.isPlaying ? Time.deltaTime : preview ? (float)Math.Min(t - last, .05) : 0; last = t; if (!Runtime.isPlaying && preview) RenderPipeline.moves = true; if (Graphed(dt)) return; int n = Mathf.Clamp(capacity, 100, 262144); if (epoch != GL.epoch || made != n) { if (epoch == GL.epoch) for (int i = 0; i < 2; i++) { GL.DelBuffer(vbo[i]); GL.DelVao(vao[i]); GL.DelVao(draw[i]); } epoch = GL.epoch; made = n; var z = new Vector4[n * 2]; for (int i = 0; i < n; i++) z[i * 2].w = 1; for (int i = 0; i < 2; i++) { vbo[i] = GL.NewBuffer(); vao[i] = GL.NewVao(); GL.BindVao(vao[i]); GL.BindBuffer(GL.ARRAY, vbo[i]); GL.Data<Vector4>(GL.ARRAY, z, GL.STREAM); Two(vbo[i], 0); draw[i] = GL.NewVao(); GL.BindVao(draw[i]); Two(vbo[i], 1); } GL.BindVao(0); GL.BindBuffer(GL.ARRAY, 0); now = 0; head = 0; lut = 0; }
        if (dt <= 0 && !clear || !step.Use()) return; time += dt; if (playing) owed += rate * dt; int emit = Mathf.Clamp((int)owed, 0, n); owed = Mathf.Min(owed - emit, n); var m = localSpace ? Matrix4x4.identity : transform.localToWorldMatrix; var back = transform.worldToLocalMatrix; Vector3 Dir(Vector3 v) => localSpace ? back.MultiplyVector(v) : v; GL.Set(step["uT"], new Vector4(dt, time, frame % 100000, 0)); GL.Set(step["uL"], new Vector4(lifetime.x, Mathf.Max(lifetime.x, lifetime.y), drag, 0)); GL.Set(step["uSh"], new Vector4(shapeSize.x, shapeSize.y, shapeSize.z, (int)shape)); GL.Set(step["uSp"], new Vector4(speed.x, speed.y, upSpeed.x, upSpeed.y)); var g = Dir(gravity); GL.Set(step["uG"], new Vector4(g.x, g.y, g.z, swirl)); GL.Set(step["uTb"], new Vector4(turbulence, Mathf.Max(.01f, turbulenceSize), turbulenceSpeed, 0)); var a = attractor != null ? localSpace ? back.MultiplyPoint3x4(attractor.position) : attractor.position : default; GL.Set(step["uAt"], new Vector4(a.x, a.y, a.z, attractor != null ? attraction : 0)); GL.Set(step["uGr"], new Vector4(ground && !localSpace ? 1 : 0, groundHeight, bounce, 0)); GL.SetI(step["uE"], head, emit, n, clear ? 1 : 0); GL.Set(step["uM"], m); GL.Set(step["uUp"], localSpace ? Vector3.up : transform.up); GL.Set(step["uC0"], localSpace ? Vector3.zero : transform.position); clear = false; head = (head + emit) % n; GL.BindVao(vao[now]); GL.Feedback(vbo[1 - now], n); now = 1 - now; GL.BindVao(0); }
    void Lut() { var h = new HashCode(); for (int i = 0; i <= 8; i++) { h.Add(colorOverLife.Evaluate(i / 8f)); h.Add(sizeOverLife.Evaluate(i / 8f)); } int k = h.ToHashCode(); if (lut != 0 && k == lutKey) { GL.BindTexture(1, lut); return; } if (lut == 0) lut = GL.NewTexture(); lutKey = k; var d = new byte[64 * 2 * 4]; for (int i = 0; i < 64; i++) { float t = i / 63f; var c = colorOverLife.Evaluate(t); d[i * 4] = (byte)(Mathf.Clamp01(c.r) * 255); d[i * 4 + 1] = (byte)(Mathf.Clamp01(c.g) * 255); d[i * 4 + 2] = (byte)(Mathf.Clamp01(c.b) * 255); d[i * 4 + 3] = (byte)(Mathf.Clamp01(c.a) * 255); d[256 + i * 4] = (byte)(Mathf.Clamp01(sizeOverLife.Evaluate(t)) * 255); } GL.BindTexture(1, lut); GL.TexImage(0, GL.RGBA8, 64, 2, GL.RGBA, GL.UBYTE, d); foreach (var (a, b) in new[] { (0x2801, 0x2601), (0x2800, 0x2601), (0x2802, 0x812F), (0x2803, 0x812F) }) GL.TexParam(a, b); }
    internal void Draw(in Matrix4x4 vp, in RenderPipeline.View v, float exposure) { if (epoch != GL.epoch || !show.Use()) return; Lut(); var q = v.view.inverse; Vector3 r = new(q.m00, q.m10, q.m20), u = new(q.m01, q.m11, q.m21); GL.Set(show["uVP"], vp); GL.Set(show["uM"], localSpace ? transform.localToWorldMatrix : Matrix4x4.identity); GL.Set(show["uR"], r.normalized); GL.Set(show["uU"], u.normalized); GL.Set(show["uEye"], v.eye); GL.Set(show["uS"], new Vector4(size.x, size.y, stretch, brightness)); GL.Set(show["uLut"], 1); GL.Set(show["uTex"], 0); GL.SetI(show["uK"], picture != null ? 1 : 0, additive ? 1 : 0); GL.Set(show["uEx"], exposure > 0 ? exposure + 1000 * RenderPipeline.Film : exposure); if (picture != null) RenderPipeline.Texture(0, picture, Texture2D.whiteTexture); GL.Enable(GL.CULL, false); GL.BlendPremul(); GL.BindVao(draw[now]); GL.DrawArraysInstanced(GL.TRIANGLES, 0, 6, made); GL.BindVao(0); GL.BlendAlpha(); GL.Enable(GL.CULL); RenderPipeline.stats.batches++; }
}
}
namespace Star3D.Localization.Tables {
/// Numbers for assets, so that a clip can hold them like any other value. 0 is none.
public static class AssetTable { /// The project is being closed: nothing of it may stay.
    internal static void Clear() { l.RemoveRange(1, l.Count - 1); at.Clear(); } static readonly List<Object> l = new() { null }; static readonly Dictionary<Object, int> at = new(ReferenceEqualityComparer.Instance as IEqualityComparer<Object>); public static float Of(Object o) { if (o is null || o.destroyed) return 0; if (!at.TryGetValue(o, out int i)) { at[o] = i = l.Count; l.Add(o); } return i; } public static Object At(float v) => v >= 0 && v < l.Count ? l[(int)v] : null; }
}
namespace Star3D.InputSystem.UI {
/// The name newer projects use for the same thing.
public partial class InputSystemUIInputModule : StandaloneInputModule { }
}
namespace Star3D.InputSystem.Layouts {
/// Shown with a button that lists every control.
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)] public sealed class InputControlAttribute : Attribute { public string layout; }
}
namespace Star3D.Rendering.Universal {
public enum AntialiasingMode
{
    None, [InspectorName("Fast (FXAA)")] FastApproximateAntialiasing, [InspectorName("Fine (SMAA)")] SubpixelMorphologicalAntiAliasing, [InspectorName("Over time (TAA)")] TemporalAntiAliasing
}
[Serializable] public sealed class Bloom : VolumeComponent { [Min(0), Tooltip("Brighter than this glows")] public float threshold = .9f; [Min(0)] public float intensity = 1; [Range(0, 1)] public float scatter = .7f; public Color tint = Color.white; [Min(0)] public float clamp = 65472; [Tooltip("Smoother glow for a little more work")] public bool highQualityFiltering = true; [Tooltip("A quarter is faster on weak phones")] public BloomDownscaleMode downscale = BloomDownscaleMode.Half; [Range(2, 8), Tooltip("How far the glow may spread")] public int maxIterations = 8; [Tooltip("Dust or smears on the lens that light up in the glow")] [InspectorName("Dirt Texture")] public Texture2D dirt; public TextureParameter dirtTexture => new FieldTexture(() => dirt, v => dirt = v); [Min(0)] public float dirtIntensity; internal override void Neutral() => intensity = 0; } public enum BloomDownscaleMode { Half, Quarter }
[Serializable] public sealed class ChannelMixer : VolumeComponent { public Vector3 redOut = new(100, 0, 0), greenOut = new(0, 100, 0), blueOut = new(0, 0, 100); public ref float redOutRedIn => ref redOut.x; public ref float redOutGreenIn => ref redOut.y; public ref float redOutBlueIn => ref redOut.z; public ref float greenOutRedIn => ref greenOut.x; public ref float greenOutGreenIn => ref greenOut.y; public ref float greenOutBlueIn => ref greenOut.z; public ref float blueOutRedIn => ref blueOut.x; public ref float blueOutGreenIn => ref blueOut.y; public ref float blueOutBlueIn => ref blueOut.z; }
[Serializable] public sealed class ChromaticAberration : VolumeComponent { [Range(0, 1)] public float intensity = .2f; internal override void Neutral() => intensity = 0; }
[Serializable] public sealed class ColorAdjustments : VolumeComponent { public float postExposure; [Range(-100, 100)] public float contrast; public Color colorFilter = Color.white; [Range(-180, 180)] public float hueShift; [Range(-100, 100)] public float saturation; }
[Serializable] public sealed class ColorCurves : VolumeComponent { public AnimationCurve master = AnimationCurve.Linear(0, 0, 1, 1), red = AnimationCurve.Linear(0, 0, 1, 1), green = AnimationCurve.Linear(0, 0, 1, 1), blue = AnimationCurve.Linear(0, 0, 1, 1); [Tooltip("Turns each color into another. The middle changes nothing")] public AnimationCurve hueVsHue = Flat(), hueVsSat = Flat(), satVsSat = Flat(), lumVsSat = Flat(); static AnimationCurve Flat() => AnimationCurve.Linear(0, .5f, 1, .5f); }
[Serializable]
public sealed class ColorLookup : VolumeComponent
{
    [Tooltip("A strip of N tiles of N x N, such as 1024 x 32")]
    [FormerlySerializedAs("texture"), InspectorName("Lookup Texture")] public Texture2D picture;

    public TextureParameter texture => new FieldTexture(() => picture, v => picture = v);

    public bool ValidateLUT() => picture != null && picture.width == picture.height * picture.height;

    [Range(0f, 1f)]
    public float contribution = 1f;

    internal override void Neutral()
    {
        contribution = 0f;
    }
}
public enum DepthOfFieldMode { Off, Gaussian, Bokeh } [Serializable] public sealed class DepthOfField : VolumeComponent { [Tooltip("Gaussian blurs only what is far and is faster. Bokeh works like a real lens")] public DepthOfFieldMode mode = DepthOfFieldMode.Bokeh; [ShowIf("mode", DepthOfFieldMode.Bokeh), Min(.1f)] public float focusDistance = 10; [ShowIf("mode", DepthOfFieldMode.Bokeh), Range(1, 32)] public float aperture = 5.6f; [ShowIf("mode", DepthOfFieldMode.Bokeh), Range(1, 300)] public float focalLength = 50; [ShowIf("mode", DepthOfFieldMode.Bokeh), Range(1, 24), Tooltip("Largest blur, in thousandths of the picture height")] public float maxRadius = 12; [ShowIf("mode", DepthOfFieldMode.Bokeh), Range(3, 9), Tooltip("The corners of the bright spots")] public int bladeCount = 5; [ShowIf("mode", DepthOfFieldMode.Bokeh), Range(0, 1), Tooltip("At 1 the spots are round")] public float bladeCurvature = 1; [ShowIf("mode", DepthOfFieldMode.Bokeh), Range(-180, 180)] public float bladeRotation; [ShowIf("mode", DepthOfFieldMode.Gaussian), Min(0)] public float gaussianStart = 10; [ShowIf("mode", DepthOfFieldMode.Gaussian), Min(0)] public float gaussianEnd = 30; [ShowIf("mode", DepthOfFieldMode.Gaussian), Range(.5f, 1.5f)] public float gaussianMaxRadius = 1; [ShowIf("mode", DepthOfFieldMode.Gaussian)] public bool highQualitySampling; internal override void Neutral() { maxRadius = 0; mode = DepthOfFieldMode.Off; } }
[Serializable] public sealed class FilmGrain : VolumeComponent { [Range(0, 1)] public float intensity = .3f; [Range(0, 1)] public float response = .8f; [Tooltip("How coarse the grain is")] public FilmGrainLookup type; [ShowIf("type", FilmGrainLookup.Custom), InspectorName("Texture")] public Texture2D picture; public TextureParameter texture => new FieldTexture(() => picture, v => picture = v); internal override void Neutral() => intensity = 0; } public enum FilmGrainLookup { Thin1, Thin2, Medium1, Medium2, Medium3, Medium4, Medium5, Medium6, Large01, Large02, Custom }
[Serializable] public sealed class LensDistortion : VolumeComponent { [Range(-1, 1)] public float intensity = .2f; [Range(0, 1)] public float xMultiplier = 1, yMultiplier = 1; public Vector2 center = new(.5f, .5f); [Range(.01f, 5)] public float scale = 1; internal override void Neutral() => intensity = 0; }
/// x, y, z push the color and w pushes the brightness.
[Serializable] public sealed class LiftGammaGain : VolumeComponent { public Vector4 lift = new(1, 1, 1, 0), gamma = new(1, 1, 1, 0), gain = new(1, 1, 1, 0); }
[Serializable] public sealed class MotionBlur : VolumeComponent { [Range(0, 1)] public float intensity = .5f; [Range(0, .2f)] public float clamp = .05f; [Tooltip("More steps give a smoother smear")] public MotionBlurQuality quality; internal override void Neutral() => intensity = 0; } public enum MotionBlurQuality { Low, Medium, High }
[Serializable]
public sealed class PaniniProjection : VolumeComponent
{
    [Range(0f, 1f)]
    public float distance = 0.5f;

    [Range(0f, 1f)]
    public float cropToFit = 1f;

    internal override void Neutral()
    {
        distance = 0f;
    }
}
[Serializable] public sealed class ShadowsMidtonesHighlights : VolumeComponent { public Vector4 shadows = new(1, 1, 1, 0), midtones = new(1, 1, 1, 0), highlights = new(1, 1, 1, 0); [Min(0)] public float shadowsStart, shadowsEnd = .3f, highlightsStart = .55f, highlightsEnd = 1; }
[Serializable] public sealed class SplitToning : VolumeComponent { public Color shadows = Color.grey, highlights = Color.grey; [Range(-100, 100)] public float balance; }
[Serializable] public sealed class Tonemapping : VolumeComponent { public TonemappingMode mode = TonemappingMode.ACES; [ShowIf("mode", TonemappingMode.AgX), Range(.5f, 2), InspectorName("Contrast")] public float agxContrast = 1.193f; [ShowIf("mode", TonemappingMode.AgX), Range(.05f, .5f), InspectorName("Middle grey")] public float agxMidGrey = .18f; }
public enum TonemappingMode { None, Neutral, ACES, [Tooltip("Very bright colours fade to white without changing their hue")] AgX }
[Serializable] public sealed class Vignette : VolumeComponent { public Color color = Color.black; public Vector2 center = new(.5f, .5f); [Range(0, 1)] public float intensity = .3f; [Range(.01f, 1)] public float smoothness = .3f; public bool rounded; internal override void Neutral() => intensity = 0; }
[Serializable] public sealed class WhiteBalance : VolumeComponent { [Range(-100, 100)] public float temperature; [Range(-100, 100)] public float tint; }
}
namespace Unity.AI.Navigation {
public enum CollectObjects { All, Volume, Children }
public sealed class NavMeshLink : NavLink { [Show, NavAgentType] public int agentTypeID { get => type; set { type = value; stale = true; } } [Show] public Transform startTransform { get => st; set { st = value; stale = true; } } [Show] public Vector3 startPoint { get => a; set { a = value; stale = true; } } [Show] public Transform endTransform { get => et; set { et = value; stale = true; } } [Show] public Vector3 endPoint { get => b; set { b = value; stale = true; } } [Show, Min(0)] public float width { get => w; set { w = value; stale = true; } } [Show] public bool bidirectional { get => both; set { both = value; stale = true; } } [Show] public bool autoUpdate { get; set; } [Show] public bool activated { get => on; set { on = value; stale = true; } } [Show, NavArea] public int area { get => ar; set { ar = value; stale = true; } } int type, ar = 2; Transform st, et; Vector3 a = new(0, 0, -2.5f), b = new(0, 0, 2.5f); float w; bool both = true, on = true;
    internal override (Vector3 a, Vector3 b) Ends() => (st != null ? st.position : transform.TransformPoint(a), et != null ? et.position : transform.TransformPoint(b)); internal override bool On => on; internal override int Area => ar; internal override bool Both => both; internal override float Width => w * Mathf.Abs(transform.lossyScale.x); internal override int Type => type; internal override bool Follow => autoUpdate; }
/// Marks how an object, and what is under it, counts when a surface is baked.
[DisallowMultipleComponent] public sealed class NavMeshModifier : Behaviour { [Show] public bool ignoreFromBuild { get; set; } [Show] public bool applyToChildren { get; set; } = true; [Show] public bool overrideArea { get; set; } [Show, NavArea, ShowIf("overrideArea")] public int area { get; set; } [Show, Tooltip("Makes, or never makes, links from this object whatever the surface says")] public bool overrideGenerateLinks { get; set; } [Show, ShowIf("overrideGenerateLinks")] public bool generateLinks { get; set; } [Show, Tooltip("Kinds of agents this is for, as their numbers. Empty means all")] public List<int> affectedAgents { get; set; } = new(); public bool AffectsAgentType(int id) => affectedAgents is not { Count: > 0 } || affectedAgents.Contains(-1) || affectedAgents.Contains(id); internal static NavMeshModifier For(GameObject g) { for (var t = g.transform; t != null; t = t.parent) foreach (var m in t.gameObject.GetComponents<NavMeshModifier>()) if (m.isActiveAndEnabled && (t.gameObject == g || m.applyToChildren)) return m; return null; } }
/// Gives the ground inside a box another area.
public sealed class NavMeshModifierVolume : Behaviour { [Show] public Vector3 size { get; set; } = new(4, 3, 4); [Show] public Vector3 center { get; set; } = new(0, 1, 0); [Show, NavArea] public int area { get; set; } = 1; internal static readonly List<NavMeshModifierVolume> all = new(); public static List<NavMeshModifierVolume> activeModifiers => all; internal override void Enter() => all.Add(this); internal override void Leave() => all.Remove(this);
    internal N.Vol Native() => Box(transform.localToWorldMatrix * Matrix4x4.Translate(center), size, area); internal static unsafe N.Vol Box(Matrix4x4 tm, Vector3 size, int area) { var v = new N.Vol { area = area == 1 ? 0 : area + 1, lo = float.MaxValue, hi = float.MinValue }; var p = new List<Vector2>(); for (int i = 0; i < 8; i++) { var q = tm.MultiplyPoint3x4(Vector3.Scale(size, new((i & 1) - .5f, (i >> 1 & 1) - .5f, (i >> 2) - .5f))); p.Add(new(q.x, q.z)); v.lo = Mathf.Min(v.lo, q.y); v.hi = Mathf.Max(v.hi, q.y); } p = p.OrderBy(a => a.x).ThenBy(a => a.y).ToList(); static float X(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x); var h = new List<Vector2>(); for (int pass = 0; pass < 2; pass++) { int s = h.Count; foreach (var q in p) { while (h.Count >= s + 2 && X(h[^2], h[^1], q) <= 1e-6f) h.RemoveAt(h.Count - 1); h.Add(q); } h.RemoveAt(h.Count - 1); p.Reverse(); } v.n = Math.Min(8, h.Count); for (int i = 0; i < v.n; i++) { v.hull[i * 2] = h[i].x; v.hull[i * 2 + 1] = h[i].y; } return v; } }
/// Finds the ground in the scene and turns it into a surface that agents walk on.
public sealed class NavMeshSurface : Behaviour {
    internal static readonly List<NavMeshSurface> all = new(); public static List<NavMeshSurface> activeSurfaces => all; NavMeshData data; NavMeshDataInstance inst; internal int Owner => inst.id;
    [Show, NavAgentType] public int agentTypeID { get; set; } [Show, NavArea] public int defaultArea { get; set; } [Show] public bool generateLinks { get; set; } [Show] public NavMeshCollectGeometry useGeometry { get; set; } [Show] public CollectObjects collectObjects { get; set; } [Show] public Vector3 size { get; set; } = new(10, 10, 10); [Show] public Vector3 center { get; set; } = new(0, 2, 0); [Show] public LayerMask layerMask { get; set; } = ~0; [Show] public bool ignoreNavMeshAgent { get; set; } = true; [Show] public bool ignoreNavMeshObstacle { get; set; } = true; [Show] public bool overrideVoxelSize { get; set; } [Show, Min(.01f)] public float voxelSize { get; set; } = 1 / 6f; [Show] public bool overrideTileSize { get; set; } [Show, Range(16, 512)] public int tileSize { get; set; } = 64; [Show, Min(0)] public float minRegionArea { get; set; } = 2;
    [Show] public NavMeshData navMeshData { get => data; set { if (data == value) return; data = value; if (entered) { RemoveData(); AddData(); } } }
    internal override void Enter() { all.Add(this); AddData(); } internal override void Leave() { all.Remove(this); RemoveData(); } public void AddData() { if (!inst.valid && data != null) inst = NavMesh.AddNavMeshData(data); } public void RemoveData() { inst.Remove(); inst = default; }
    public NavMeshBuildSettings GetBuildSettings() { var s = NavMesh.GetSettingsByID(agentTypeID); if (s.agentTypeID == -1) { Debug.LogWarning("The agent type of this surface doesn't exist any more", this); s = NavMesh.GetSettingsByID(0); } s.minRegionArea = minRegionArea; s.overrideVoxelSize = overrideVoxelSize; s.voxelSize = voxelSize; s.overrideTileSize = overrideTileSize; s.tileSize = tileSize; return s; }
    /// Everything the baker needs, gathered on the main thread.
    internal sealed class Work { public List<Bounds> only, never = new(); public nint job; public N.Set set; public int type; public Bounds box; public NavMeshBuildSettings s; public bool links; }
    unsafe Work Gather() { var st = GetBuildSettings(); var v = new List<Vector3>(); var t = new List<int>(); var ar = new List<byte>(); var scope = collectObjects == CollectObjects.Children ? gameObject.GetComponentsInChildren<Transform>().Select(x => x.gameObject) : SceneManager.All(); Bounds? zone = null; if (collectObjects == CollectObjects.Volume) zone = new Bounds(center, size).Transformed(transform.localToWorldMatrix);
        void Add(Matrix4x4 m, Vector3[] p, int[] k, int area) { int at = v.Count; foreach (var q in p) v.Add(m.MultiplyPoint3x4(q)); bool flip = m.determinant < 0; for (int i = 0; i + 2 < k.Length; i += 3) { t.Add(at + k[i]); t.Add(at + k[i + (flip ? 2 : 1)]); t.Add(at + k[i + (flip ? 1 : 2)]); ar.Add((byte)(area == 1 ? 0 : area + 1)); } }
        List<Bounds> someLinks = new(), noLinks = new(); foreach (var g in scope) { if (!g.activeInHierarchy || (layerMask.value >> g.layer & 1) == 0) continue; if (ignoreNavMeshAgent && g.Above<NavMeshAgent>() != null || ignoreNavMeshObstacle && g.GetComponent<NavMeshObstacle>() != null) continue; var mod = NavMeshModifier.For(g); if (mod != null && !mod.AffectsAgentType(agentTypeID)) mod = null; if (mod != null && mod.ignoreFromBuild) continue; if (mod != null && mod.overrideGenerateLinks) { if (g.GetComponent<Renderer>() is { } nr) (mod.generateLinks ? someLinks : noLinks).Add(nr.bounds); } int area = mod != null && mod.overrideArea ? mod.area : defaultArea;
            if (g.GetComponent<Terrain>() is { enabled: true, terrainData: { } td } && td != null) { var (tv, tt) = td.Triangles(Math.Max(1, (td.heightmapResolution - 1) / 128)); Add(Matrix4x4.Translate(g.transform.position), tv, tt, area); continue; }
            if (useGeometry == NavMeshCollectGeometry.RenderMeshes) { foreach (var r in g.GetComponents<Renderer>()) if (r.enabled && r.DrawMesh is { } m && m != null && r is MeshRenderer && (zone is not { } z || z.Intersects(r.bounds))) Add(g.transform.localToWorldMatrix, m.rawVertices, m.triangles, area); }
            else foreach (var c in g.GetComponents<Collider>()) { if (!c.enabled || c.isTrigger || c is CharacterController || c is WheelCollider) continue; switch (c) { case MeshCollider mc when mc.sharedMesh != null: Add(g.transform.localToWorldMatrix, mc.sharedMesh.rawVertices, mc.sharedMesh.triangles, area); break; case BoxCollider or SphereCollider or CapsuleCollider: { var (p, k) = Form(c); Add(Matrix4x4.identity, p, k, area); break; } } } }
        var vol = NavMeshModifierVolume.all.Where(x => x.isActiveAndEnabled && (layerMask.value >> x.gameObject.layer & 1) != 0 && (collectObjects != CollectObjects.Children || x.transform.IsChildOf(transform))).Select(x => x.Native()).ToArray(); var done = Pack(st, v, t, ar, zone, vol, generateLinks || someLinks.Count > 0); done.only = generateLinks ? null : someLinks; done.never = noLinks; return done; }
    internal static unsafe Work Pack(NavMeshBuildSettings st, List<Vector3> v, List<int> t, List<byte> ar, Bounds? zone, N.Vol[] vol, bool links) { var w = new Work { type = st.agentTypeID, set = st.Native(), s = st, links = links }; if (t.Count == 0) return w; Vector3 a = v[0], b = v[0]; foreach (var q in v) { a = Vector3.Min(a, q); b = Vector3.Max(b, q); } if (zone is { } zz) { a = Vector3.Max(a, zz.min); b = Vector3.Min(b, zz.max); if (a.x > b.x || a.y > b.y || a.z > b.z) return w; } var bx = new Bounds(); bx.SetMinMax(a, b); w.box = bx; var va = v.ToArray(); var ta = t.ToArray(); var aa = ar.ToArray(); fixed (Vector3* pv = va) fixed (int* pt = ta) fixed (byte* pa = aa) fixed (N.Vol* po = vol) w.job = N.nav_job(w.set, pv, va.Length, pt, aa.Length, pa, po, vol.Length, a.y - .01f, b.y + .01f, a.x, a.z, b.x, b.z); if (w.job == 0) Debug.LogError("This surface is too large to bake. Use a bigger voxel or tile size, or collect only a volume."); return w; }
    static (Vector3[], int[]) Form(Collider c) { var v = new List<Vector3>(); var t = new List<int>(); c.Form(out int kind, out var s, out _, out _, out _); var lb = c.Local(); var m = c.transform; if (c is BoxCollider) { for (int i = 0; i < 8; i++) v.Add(m.TransformPoint(lb.center + Vector3.Scale(lb.size, new((i & 1) - .5f, (i >> 1 & 1) - .5f, (i >> 2) - .5f)))); int[] q = [0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5]; bool flip = m.localToWorldMatrix.determinant < 0; for (int i = 0; i < 36; i += 3) { t.Add(q[i]); t.Add(q[i + (flip ? 2 : 1)]); t.Add(q[i + (flip ? 1 : 2)]); } return (v.ToArray(), t.ToArray()); }
        var mid = m.TransformPoint(lb.center); var ax = c is CapsuleCollider { axis: var d } ? m.rotation * (d == CapsuleDirection.X ? Vector3.right : d == CapsuleDirection.Y ? Vector3.up : Vector3.forward) : Vector3.up; float r = s.x, half = kind == 2 ? s.y : 0; var rot = Quaternion.FromToRotation(Vector3.up, ax); const int R = 8, K = 14; for (int i = 0; i <= R; i++) { float e = Mathf.PI * i / R - Mathf.PI / 2, y = MathF.Sin(e) * r + (i * 2 >= R ? half : -half), q = MathF.Cos(e) * r; for (int k = 0; k < K; k++) { float a = Mathf.PI * 2 * k / K; v.Add(mid + rot * new Vector3(MathF.Cos(a) * q, y, MathF.Sin(a) * q)); } } for (int i = 0; i < R; i++) for (int k = 0; k < K; k++) { int a = i * K + k, b = i * K + (k + 1) % K; t.AddRange([a, a + K, b, b, a + K, b + K]); } return (v.ToArray(), t.ToArray()); }
    internal static unsafe NavMeshData Cook(Work w, Action<float> progress) { var d = new NavMeshData { agentTypeID = w.type, set = w.set, sourceBounds = w.box }; if (w.job == 0) return d; try { int n = N.nav_job_tiles(w.job), done = 0; var r = new byte[n][]; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount - 1, 1, 6) }, i => { var p = N.nav_job_tile(w.job, i, out int len); if (p != null) { r[i] = new ReadOnlySpan<byte>(p, len).ToArray(); N.nav_free(p); } progress?.Invoke(Interlocked.Increment(ref done) / (float)n); }); d.tiles.AddRange(r.Where(x => x != null));
            if (w.links && (w.s.ledgeDropHeight > 0 || w.s.maxJumpAcrossDistance > 0) && d.tiles.Count > 0) { nint h = N.nav_world(w.set); try { foreach (var t in d.tiles) fixed (byte* p = t) N.nav_add(h, p, t.Length, 1); N.nav_update(h, int.MaxValue, 4); var o = new Vector3[8000]; int k; fixed (Vector3* p = o) k = N.nav_auto(h, w.job, 1, w.s.ledgeDropHeight, w.s.maxJumpAcrossDistance, p, 4000); bool Good(Vector3 a) { bool In(List<Bounds> l) => l.Any(b => { b.Expand(w.s.agentRadius * 2 + .3f); return b.Contains(a); }); return (w.only == null || In(w.only)) && !In(w.never); } for (int i = 0; i < k; i++) if (Good(o[i * 2])) d.found.Add((o[i * 2], o[i * 2 + 1], o[i * 2 + 1].y < o[i * 2].y - w.s.agentClimb)); } finally { N.nav_world_free(h); } } return d; } finally { N.nav_job_free(w.job); w.job = 0; } }
    /// Bakes now and uses the result. The game waits for it.
    public void BuildNavMesh() { var d = Cook(Gather(), null); d.name = name; navMeshData = d; }
    /// Bakes on other threads and hands over the finished data. The old surface stays in use until then.
    public async Task<NavMeshData> BuildAsync(Action<float> progress = null) { var w = Gather(); return await Task.Run(() => Cook(w, progress)); }
    public AsyncOperation UpdateNavMesh(NavMeshData _ = null) { var op = new AsyncOperation(); var w = Gather(); var t = Task.Run(() => Cook(w, p => op.progress = p * .99f)); Later.Add(() => { if (!t.IsCompleted) return false; if (t.Exception != null) Debug.LogException(t.Exception.InnerException, this); else if (gameObject != null) { t.Result.name = name; navMeshData = t.Result; } op.Finish(); return true; }); return op; }
}
}
