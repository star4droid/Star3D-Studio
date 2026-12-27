using System.Collections; using System.Reflection; using System.Linq; using System.Collections.Generic; using System.Runtime.CompilerServices; using System; using System.Diagnostics; using System.IO; using System.Text.RegularExpressions; using System.Threading; using Star3D.AI; using Star3D.AddressableAssets; using Star3D.Animations; using Star3D.Animations.Rigging; using Star3D.Cinema; using Star3D.InputSystem; using Star3D.InputSystem.OnScreen; using Star3D.Localization.Settings; using Star3D.Playables; using Star3D.Splines; using Star3D.U2D.IK; using Star3D.UI; using Star3D.UIElements; using Star3D.Video;
namespace Star3D;
public sealed partial class Scene { public string name = "Untitled", path; internal readonly List<GameObject> roots = new(); public GameObject[] GetRootGameObjects() => roots.ToArray(); public int rootCount => roots.Count; public bool isLoaded => SceneManager.loaded.Contains(this); public SceneRender render = new SceneRender(); public int buildIndex => SceneManager.buildScenes.IndexOf(path); /// Turns on every active object after loading.
    public void Wake() { foreach (var r in roots.ToArray()) r.RefreshTree(); } public IEnumerable<GameObject> Everything() { static IEnumerable<GameObject> Go(GameObject g) { yield return g; foreach (var k in g.transform.kids.ToArray()) foreach (var x in Go(k.gameObject)) yield return x; } foreach (var r in roots.ToArray()) foreach (var g in Go(r)) yield return g; } 
    public int handle => RuntimeHelpers.GetHashCode(this);

    public bool isDirty { get; set; }

    public bool IsValid()
    {
        return true;
    }

    public void GetRootGameObjects(List<GameObject> l)
    {
        l.Clear();
        l.AddRange(roots);
    }
}
public enum LoadSceneMode { Single, Additive }
public static partial class SceneManager {
    internal static readonly List<Scene> loaded = new(); internal static Scene current; public static List<string> buildScenes = new(); public static event Action<Scene, LoadSceneMode> sceneLoaded; internal static (string p, LoadSceneMode m)? pending; public static Func<string, string> readScene = _ => null;
    public static event Action<Scene> sceneUnloaded; public static event Action<Scene, Scene> activeSceneChanged; static readonly List<Loading> loads = new(); sealed class Loading : AsyncOperation { public string path, json; public LoadSceneMode mode; public string[] need; public int at; public string drop; }
    internal static void Quiet() { pending = null; loads.Clear(); sceneLoaded = null; sceneUnloaded = null; activeSceneChanged = null; }
    static string PathOf(string n) => buildScenes.Find(s => s == n || Path.GetFileNameWithoutExtension(s) == n); public static AsyncOperation LoadSceneAsync(string n, LoadSceneMode m = default) { if (PathOf(n) is not { } p) { LoadScene(n, m); return null; } var l = new Loading { path = p, mode = m }; loads.Add(l); return l; } public static AsyncOperation LoadSceneAsync(int i, LoadSceneMode m = default) { if (i < 0 || i >= buildScenes.Count) { LoadScene(i, m); return null; } return LoadSceneAsync(buildScenes[i], m); }
    public static AsyncOperation UnloadSceneAsync(string n) { var l = new Loading { drop = n }; loads.Add(l); return l; } public static AsyncOperation UnloadSceneAsync(Scene s) => UnloadSceneAsync(s.name); public static Scene GetSceneByName(string n) => loaded.Find(s => s.name == n); public static Scene GetSceneByBuildIndex(int i) => loaded.Find(s => s.buildIndex == i); public static bool SetActiveScene(Scene s) { if (s == null || !loaded.Contains(s)) return false; var o = current; current = s; activeSceneChanged?.Invoke(o, s); return true; } public static void MoveGameObjectToScene(GameObject g, Scene s) { foreach (var o in loaded) o.roots.Remove(g); s.roots.Add(g); g.transform.SetScene(s); }
    static void Unload(string n) { var s = loaded.Find(x => x.name == n); if (s == null || loaded.Count < 2) { Debug.LogWarning($"Scene '{n}' can't be unloaded"); return; } foreach (var g in s.roots.ToArray()) g.Kill(); loaded.Remove(s); if (current == s) current = loaded[^1]; sceneUnloaded?.Invoke(s); }
    /// Reads what a scene needs a little in each frame, so the picture keeps moving, then opens it.
    static void RunLoads() { if (loads.Count == 0) return; var l = loads[0]; if (l.drop != null) { loads.RemoveAt(0); Unload(l.drop); l.Finish(); return; } if (l.need == null) { l.json = readScene(l.path); if (l.json == null) { Debug.LogError("Scene file not found: " + l.path); loads.RemoveAt(0); l.Finish(); return; } l.need = System.Text.RegularExpressions.Regex.Matches(l.json, "\"guid\": ?\"([^\"]+)\"").Select(m => m.Groups[1].Value).Distinct().ToArray(); } var w = System.Diagnostics.Stopwatch.StartNew(); while (l.at < l.need.Length && w.ElapsedMilliseconds < 8) { if (Assets.Get(l.need[l.at++]) is Prefab p) _ = p.Root; } l.progress = .9f * l.at / Math.Max(1, l.need.Length); if (l.at < l.need.Length || !l.allowSceneActivation) return; loads.RemoveAt(0); pending = (l.path, l.mode); Open_(); l.Finish(); }
    internal static void RunPending() { RunLoads(); Open_(); }
    public static Scene GetActiveScene() => current; public static int sceneCount => loaded.Count; public static Scene GetSceneAt(int i) => loaded[i]; public static int sceneCountInBuildSettings => buildScenes.Count; internal static IEnumerable<GameObject> All() => loaded.ToArray().SelectMany(s => s.Everything());
    public static void LoadScene(string n, LoadSceneMode m = default) { var p = buildScenes.Find(s => s == n || Path.GetFileNameWithoutExtension(s) == n); if (p == null) { Debug.LogError($"Scene '{n}' couldn't be loaded because it has not been added to the build scenes"); return; } pending = (p, m); } public static void LoadScene(int i, LoadSceneMode m = default) { if (i < 0 || i >= buildScenes.Count) Debug.LogError($"There is no build scene with index {i}"); else pending = (buildScenes[i], m); }
    /// Makes this the only open scene. Used by the editor and by the player at start.
    public static void Open(Scene s) { loaded.Clear(); loaded.Add(s); current = s; }
    static void Open_() { if (pending is not { } q) return; pending = null; var json = readScene(q.p); if (json == null) { Debug.LogError("Scene file not found: " + q.p); return; } if (q.m == LoadSceneMode.Single) { var keep = new Scene { name = "DontDestroyOnLoad" }; foreach (var o in loaded.ToArray()) foreach (var g in o.roots.ToArray()) if (g.persistent) { o.roots.Remove(g); keep.roots.Add(g); g.transform.SetScene(keep); } else g.Kill(); loaded.Clear(); if (keep.roots.Count > 0) loaded.Add(keep); Time.levelStart = Time.time; } var s = SceneFile.Read(json); s.path = q.p; s.name = Path.GetFileNameWithoutExtension(q.p); loaded.Add(s); if (q.m == LoadSceneMode.Single) { var was = current; current = s; if (was != s) activeSceneChanged?.Invoke(was, s); } foreach (var g in s.roots.ToArray()) g.RefreshTree(); sceneLoaded?.Invoke(s, q.m); }

    public static int loadedSceneCount => loaded.Count;

    public static Scene GetSceneByPath(string p)
    {
        return loaded.FirstOrDefault((Scene s) => s.path == p);
    }

    public static Scene CreateScene(string n)
    {
        Scene scene = new Scene
        {
            name = n
        };
        loaded.Add(scene);
        return scene;
    }

    public static void MergeScenes(Scene from, Scene to)
    {
        GameObject[] rootGameObjects = from.GetRootGameObjects();
        for (int i = 0; i < rootGameObjects.Length; i++)
        {
            MoveGameObjectToScene(rootGameObjects[i], to);
        }
        loaded.Remove(from);
    }
}
public static partial class RenderSettings {
    private static SceneRender none;

    internal static Light own;

    private static Material box;

    private static SceneRender boxOf;

    private static SceneRender S => SceneManager.current?.render ?? none ?? (none = new SceneRender());

    public static bool fog
    {
        get
        {
            return S.fog;
        }
        set
        {
            S.fog = value;
        }
    }

    public static FogMode fogMode
    {
        get
        {
            return S.fogMode;
        }
        set
        {
            S.fogMode = value;
        }
    }

    public static Color fogColor
    {
        get
        {
            return S.fogColor;
        }
        set
        {
            S.fogColor = value;
        }
    }

    public static float fogDensity
    {
        get
        {
            return S.fogDensity;
        }
        set
        {
            S.fogDensity = value;
        }
    }

    public static float fogStartDistance
    {
        get
        {
            return S.fogStart;
        }
        set
        {
            S.fogStart = value;
        }
    }

    public static float fogEndDistance
    {
        get
        {
            return S.fogEnd;
        }
        set
        {
            S.fogEnd = value;
        }
    }

    public static AmbientMode ambientMode
    {
        get
        {
            return S.ambientMode;
        }
        set
        {
            S.ambientMode = value;
        }
    }

    public static float ambientIntensity
    {
        get
        {
            return S.ambientIntensity;
        }
        set
        {
            S.ambientIntensity = value;
        }
    }

    public static Color ambientLight
    {
        get
        {
            return S.ambientSky;
        }
        set
        {
            S.ambientSky = value;
        }
    }

    public static Color ambientSkyColor
    {
        get
        {
            return S.ambientSky;
        }
        set
        {
            S.ambientSky = value;
        }
    }

    public static Color ambientEquatorColor
    {
        get
        {
            return S.ambientEquator;
        }
        set
        {
            S.ambientEquator = value;
        }
    }

    public static Color ambientGroundColor
    {
        get
        {
            return S.ambientGround;
        }
        set
        {
            S.ambientGround = value;
        }
    }

    public static SphericalHarmonicsL2 ambientProbe
    {
        get
        {
            SphericalHarmonicsL2 result = default;
            SceneRender s = S;
            Color color;
            Color color2;
            Color color3;
            if (s.ambientMode == AmbientMode.Skybox)
            {
                color = s.skyColor;
                color2 = s.horizonColor;
                color3 = s.groundColor;
            }
            else
            {
                color = s.ambientSky;
                color2 = ((s.ambientMode == AmbientMode.Flat) ? color : s.ambientEquator);
                color3 = ((s.ambientMode == AmbientMode.Flat) ? color : s.ambientGround);
            }
            result.AddAmbientLight(color2.linear * s.ambientIntensity);
            Color color4 = (color.linear - color3.linear) * (0.5f * s.ambientIntensity);
            for (int i = 0; i < 3; i++)
            {
                result[i, 1] += color4[i] / 1.0233f;
            }
            return result;
        }
    }

    public static Light sun
    {
        get
        {
            Light light = own;
            if ((object)light == null || light.destroyed)
            {
                return Light.all.Where((Light l) => l.type == LightType.Directional).MaxBy((Light l) => l.intensity);
            }
            return own;
        }
        set
        {
            own = value;
        }
    }

    public static float haloStrength { get; set; } = 1f;

    public static float flareStrength { get; set; } = 1f;

    public static float reflectionIntensity
    {
        get
        {
            return S.reflectionIntensity;
        }
        set
        {
            S.reflectionIntensity = value;
        }
    }

    public static Material skybox
    {
        get
        {
            if (box == null || boxOf != S)
            {
                boxOf = S;
                box = Sky.Of(S);
            }
            return box;
        }
        set
        {
            box = value;
            boxOf = S;
            Sky.Take(S, value);
        }
    }

    internal static void Forget()
    {
        own = null;
        box = null;
        haloStrength = (flareStrength = 1f);
        none = null;
    }
}
/// What messages a script type implements. Looked up once per type.
internal sealed class ScriptInfo {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly; static readonly Dictionary<Type, ScriptInfo> all = new(); internal readonly Dictionary<string, MethodInfo> methods = new(); internal int order;
    internal static MethodInfo Find(Type t, string n) { for (; t != null && t != typeof(MonoBehaviour) && t != typeof(object); t = t.BaseType) if (t.GetMember(n, MemberTypes.Method, F) is { Length: > 0 } m) return (MethodInfo)m[0]; return null; }
    internal static ScriptInfo Of(Type t) { if (all.TryGetValue(t, out var i)) return i; i = new ScriptInfo { order = t.GetCustomAttribute<DefaultExecutionOrder>()?.order ?? 0 }; for (var b = t; b != null && b != typeof(MonoBehaviour); b = b.BaseType) foreach (var m in b.GetMethods(F)) if (!m.IsGenericMethodDefinition) i.methods.TryAdd(m.Name, m); return all[t] = i; } internal static void Clear() => all.Clear();
}
/// Drives the game: script messages in Unity's documented order.
public static class Runtime {
    public static bool isPlaying { get; private set; } internal static readonly List<(Object o, float at)> pendingDestroy = new(); static readonly List<MonoBehaviour> live = new(), starting = new(); static readonly List<Coroutine> routines = new(); static bool sorted = true; static float acc; public static Action<float> physicsStep; public static event Action afterUpdate; internal static bool wantsMouse;
    internal static void Try(Object c, Action a) { try { a(); } catch (Exception e) { Debug.LogException(e, c); } }
    static void Msg(MonoBehaviour m, string n) { if ((m.info ??= ScriptInfo.Of(m.GetType())).methods.TryGetValue(n, out var mi) && mi.GetParameters().Length == 0) try { var r = mi.Invoke(m, null); if (n == "Start" && r is IEnumerator e) StartRoutine(m, e, n); } catch (Exception e) { if (Dbg.Caught(e, m)) throw; Debug.LogException(e, m); } }
    internal static void Send(MonoBehaviour m, string n, object v) { if (ScriptInfo.Of(m.GetType()).methods.TryGetValue(n, out var mi)) try { mi.Invoke(m, mi.GetParameters().Length == 0 ? null : [v]); } catch (Exception e) { if (Dbg.Caught(e, m)) throw; Debug.LogException(e, m); } }
    private static bool Runs(MonoBehaviour m)
{
    if (!isPlaying && !m.GetType().IsDefined(typeof(ExecuteAlways), inherit: true))
    {
        return m.GetType().IsDefined(typeof(ExecuteInEditMode), inherit: true);
    }
    return true;
}
    internal static void Awaken(MonoBehaviour m) { if (m.awake || !Runs(m)) return; m.awake = true; var i = m.info = ScriptInfo.Of(m.GetType()); Action D(string n) => i.methods.TryGetValue(n, out var mi) && mi.GetParameters().Length == 0 && mi.ReturnType == typeof(void) ? mi.CreateDelegate<Action>(m) : null; m.update = D("Update"); m.fixedUpdate = D("FixedUpdate"); m.lateUpdate = D("LateUpdate"); World2D.Awoke(m, i); World.Awoke(m, i); if (!wantsMouse && i.methods.Keys.Any(k => k.StartsWith("OnMouse"))) wantsMouse = true; Msg(m, "Awake"); }
    internal static void Enabled(MonoBehaviour m, bool on) { if (!m.awake) return; if (on) { live.Add(m); sorted = false; Msg(m, "OnEnable"); if (!m.started) starting.Add(m); } else { live.Remove(m); starting.Remove(m); if (m.routines != null && !m.gameObject.activeInHierarchy) foreach (var c in m.routines) c.done = true; Msg(m, "OnDisable"); } }
    internal static void Removed(MonoBehaviour m)
{
    m.Gone();
    if (m.awake)
    {
        Msg(m, "OnDestroy");
    }
    live.Remove(m);
    starting.Remove(m);
    if (m.routines == null)
    {
        return;
    }
    foreach (Coroutine routine in m.routines)
    {
        routine.done = true;
    }
} internal static void CallReset(Component c) { if (!isPlaying && c is MonoBehaviour m) Msg(m, "Reset"); } internal static void ParentChanged(GameObject g) { if (isPlaying) foreach (var c in g.parts.ToArray()) if (c is MonoBehaviour { awake: true } m) Msg(m, "OnTransformParentChanged"); }
    public static void Validate(Component c) { c.Changed(); if (c is MonoBehaviour m) Msg(m, "OnValidate"); }
    internal static Coroutine StartRoutine(MonoBehaviour m, IEnumerator e, string name) { if (m.gameObject == null || !m.gameObject.activeInHierarchy) { Debug.LogError($"Coroutine couldn't be started because the game object '{m.name}' is inactive"); return null; } var c = new Coroutine { e = e, owner = m, method = name }; c.stack.Push(e); (m.routines ??= new()).Add(c); Step(c); if (!c.done) routines.Add(c); return c; }
    static void Step(Coroutine c) { try { while (true) { if (c.stack.Count == 0) { c.done = true; return; } var e = c.stack.Peek(); if (!e.MoveNext()) { c.stack.Pop(); if (c.stack.Count == 0) { c.done = true; return; } continue; } c.wait = e.Current; if (c.wait is WaitForSeconds w) c.until = Time.time + w.s; if (c.wait is CustomYieldInstruction) return; if (c.wait is IEnumerator n) { c.stack.Push(n); continue; } return; } } catch (Exception x) { c.done = true; if (Dbg.Caught(x, c.owner)) throw; Debug.LogException(x, c.owner); } }
    static void Routines(int phase) { int n = routines.Count; for (int i = 0; i < n; i++) { var c = routines[i]; if (c.done) continue; int p = c.wait is WaitForFixedUpdate ? 1 : c.wait is WaitForEndOfFrame ? 2 : 0; if (p != phase) continue; bool ready = c.wait switch { WaitForSeconds => Time.time >= c.until, Coroutine o => o.done, CustomYieldInstruction y => !y.keepWaiting, AsyncOperation a => a.isDone, _ => true }; if (ready) Step(c); } if (phase == 2) { routines.RemoveAll(c => c.done); foreach (var m in live) m.routines?.RemoveAll(c => c.done); } }
    static void Invokes() { foreach (var m in live.ToArray()) { if (m.invokes is not { Count: > 0 }) continue; for (int i = 0; i < m.invokes.Count; i++) { var v = m.invokes[i]; if (Time.time < v.at) continue; if (v.every > 0) m.invokes[i] = (v.m, v.at + v.every, v.every); else m.invokes.RemoveAt(i--); Msg(m, v.m); } } }
    static void Sort() { if (sorted) return; sorted = true; var s = live.OrderBy(m => m.info.order).ToArray(); live.Clear(); live.AddRange(s); } static void Starts() { for (int g = 0; g < 64 && starting.Count > 0; g++) { var s = starting.OrderBy(m => m.info.order).ToArray(); starting.Clear(); foreach (var m in s) if (!m.destroyed && !m.started && m.isActiveAndEnabled) { m.started = true; Msg(m, "Start"); } else if (!m.destroyed && !m.started && m.entered) starting.Add(m); if (s.All(m => !m.started)) break; } }
    static void Destroys(bool all) { for (int i = 0; i < pendingDestroy.Count; i++) if (all || Time.time >= pendingDestroy[i].at) { var o = pendingDestroy[i].o; pendingDestroy.RemoveAt(i--); Object.DestroyImmediate(o); } }
    public static void Play()
{
    SynchronizationContext current = SynchronizationContext.Current;
    SynchronizationContext.SetSynchronizationContext(GameSync.one);
    try
    {
        Play_();
    }
    finally
    {
        SynchronizationContext.SetSynchronizationContext(current);
    }
}
    public static void Stop()
{
    if (!isPlaying)
    {
        return;
    }
    MonoBehaviour[] array = live.ToArray();
    for (int i = 0; i < array.Length; i++)
    {
        Msg(array[i], "OnApplicationQuit");
    }
    Scene[] array2 = SceneManager.loaded.ToArray();
    for (int i = 0; i < array2.Length; i++)
    {
        GameObject[] array3 = array2[i].roots.ToArray();
        for (int j = 0; j < array3.Length; j++)
        {
            array3[j].Kill();
        }
    }
    Sound.End();
    ParticleSystem.Quiet();
    Later.Clear();
    Schedule.all.Clear();
    Notices.Forget();
    Debug.Reset();
    TMPro.TMPro_EventManager.Forget();
    Star3D.Tilemaps.Tilemap.Forget();
    Addressables.Refresh();
    LocalizationSettings.Forget();
    CinemachineImpulseSource.live.Clear();
    Star3D.InputSystem.InputSystem.Quiet();
    PlayerInput.Forget();
    OnScreenControl.Clear();
    InputActionRebindingExtensions.live.Clear();
    World.Stop();
    World2D.Stop();
    Physics2D.Forget();
    WebCamTexture.StopAll();
    if (Input.location.status != LocationServiceStatus.Stopped)
    {
        Input.location.Stop();
    }
    RenderSettings.Forget();
    Camera.onPreCull = (Camera.onPreRender = (Camera.onPostRender = null));
    RenderPipeline.again.Clear();
    Rigidbody.limited.Clear();
    Physics.simulationMode = SimulationMode.FixedUpdate;
    isPlaying = false;
    Application.isPlaying = false;
    live.Clear();
    starting.Clear();
    routines.Clear();
    pendingDestroy.Clear();
    SceneManager.Quiet();
    Host.later.Clear();
    Application.Forget();
    Application.ForgetMore();
    lock (Awaitable.waiting)
    {
        Awaitable.waiting.Clear();
    }
    Time.Steady(0.0, reset: true);
    Screen.Forget();
    Debug.lines.Clear();
    Time.Reset();
    Input.Clear();
    GuiPaint.Drop();
    GUI.Forget();
    GUILayoutUtility.Clear();
    Graphics.shots.Clear();
    Graphics.now = null;
    RenderTexture.active = null;
    Cursor.Reset();
    Time.captureFramerate = 0;
    Tween.Clear();
    TouchScreenKeyboard.live?.Close(TouchScreenKeyboard.Status.LostFocus);
    ScriptInfo.Clear();
}
    public static void Tick(float dt)
{
    SynchronizationContext current = SynchronizationContext.Current;
    SynchronizationContext.SetSynchronizationContext(GameSync.one);
    try
    {
        Frame(dt);
    }
    finally
    {
        SynchronizationContext.SetSynchronizationContext(current);
    }
}
    static void Call(MonoBehaviour m, Action a) { if (Profiler.on) Profiler.Begin(m.GetType().Name); try { a(); } catch (Exception e) { if (!Dbg.Caught(e, m)) Debug.LogException(e, m); else throw; } finally { if (Profiler.on) Profiler.End(); } }
    public static void Focus(bool on) { if (!isPlaying) return; foreach (var m in live.ToArray()) { if (on) { Send(m, "OnApplicationPause", false); Send(m, "OnApplicationFocus", true); } else { Send(m, "OnApplicationFocus", false); Send(m, "OnApplicationPause", true); } } Application.Focused(on); }
    /// Hands a message with one argument, such as a collision, to every script on an object.
    internal static void Notify(GameObject g, string n, object arg) { if (g == null) return; foreach (var c in g.parts.ToArray()) if (c is MonoBehaviour { awake: true } m) Send(m, n, arg); }

    private static readonly HashSet<Type> silent = new HashSet<Type>();

    public static void DrawGizmos(MonoBehaviour m, bool selected)
    {
        Type type = m.GetType();
        if (silent.Contains(type))
        {
            return;
        }
        if (m.info == null)
        {
            m.info = ScriptInfo.Of(type);
        }
        for (int i = 0; i < ((!selected) ? 1 : 2); i++)
        {
            if (!m.info.methods.TryGetValue((i == 0) ? "OnDrawGizmos" : "OnDrawGizmosSelected", out var value) || value.GetParameters().Length != 0)
            {
                continue;
            }
            Gizmos.color = Color.white;
            Gizmos.matrix = Matrix4x4.identity;
            try
            {
                value.Invoke(m, null);
            }
            catch (Exception ex)
            {
                silent.Add(type);
                Exception e;
                if (ex is TargetInvocationException)
                {
                    Exception innerException = ex.InnerException;
                    if (innerException != null)
                    {
                        e = innerException;
                        goto IL_00a7;
                    }
                }
                e = ex;
                goto IL_00a7;
                IL_00a7:
                Debug.LogException(e, m);
            }
            Gizmos.color = Color.white;
            Gizmos.matrix = Matrix4x4.identity;
        }
    }

    private static void Play_()
    {
        Time.Reset();
        acc = 0f;
        ScriptInfo.Clear();
        isPlaying = true;
        Application.isPlaying = true;
        World.Clear();
        wantsMouse = false;
        Starters(RuntimeInitializeLoadType.SubsystemRegistration);
        Starters(RuntimeInitializeLoadType.AfterAssembliesLoaded);
        Starters(RuntimeInitializeLoadType.BeforeSplashScreen);
        World.Start();
        World2D.Start();
        Sound.Begin();
        Starters(RuntimeInitializeLoadType.BeforeSceneLoad);
        Scene[] array = SceneManager.loaded.ToArray();
        foreach (Scene scene in array)
        {
            foreach (GameObject item in scene.Everything())
            {
                foreach (Component part in item.parts)
                {
                    if (part is MonoBehaviour { awake: false })
                    {
                        part.entered = false;
                    }
                }
            }
            GameObject[] array2 = scene.roots.ToArray();
            for (int j = 0; j < array2.Length; j++)
            {
                array2[j].RefreshTree();
            }
        }
        Sound.Awaken();
        ParticleSystem.Awaken();
        NavWorld.Awaken();
        VideoPlayer.Awaken();
        PlayableDirector.Awaken();
        Starters(RuntimeInitializeLoadType.AfterSceneLoad);
    }

    private static void Starters(RuntimeInitializeLoadType k)
    {
        Type[] every = Types.Every;
        for (int i = 0; i < every.Length; i++)
        {
            MethodInfo[] methods = every[i].GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            foreach (MethodInfo m in methods)
            {
                if (m.GetParameters().Length != 0)
                {
                    continue;
                }
                object[] customAttributes = m.GetCustomAttributes(typeof(RuntimeInitializeOnLoadMethodAttribute), inherit: false);
                if (customAttributes != null && customAttributes.Length == 1 && customAttributes[0] is RuntimeInitializeOnLoadMethodAttribute runtimeInitializeOnLoadMethodAttribute && runtimeInitializeOnLoadMethodAttribute.loadType == k)
                {
                    Try(null, () =>
                    {
                        m.Invoke(null, null);
                    });
                }
            }
        }
    }

    private static void Frame(float dt)
    {
        if (!isPlaying)
        {
            return;
        }
        if (Time.captureFramerate > 0)
        {
            dt = 1f / (float)Time.captureFramerate;
        }
        Time.unscaledDeltaTime = dt;
        Time.unscaledTime += dt;
        dt = Mathf.Min(dt, Time.maximumDeltaTime) * Time.timeScale;
        Time.frameDelta = dt;
        Time.smoothDeltaTime = ((Time.smoothDeltaTime == 0f) ? dt : Mathf.Lerp(Time.smoothDeltaTime, dt, 0.2f));
        Time.frameCount++;
        Notices.Tick();
        Debug.lines.RemoveAll(((Vector3 a, Vector3 b, Color c, float until) l) => Time.time > l.until);
        Graphics.shots.Clear();
        Host.RunLater();
        SceneManager.RunPending();
        Star3D.InputSystem.InputSystem.Update();
        PlayerInput.Watch();
        Sort();
        Profiler.Begin("Start");
        Starts();
        World.Mouse();
        Profiler.End();
        acc += dt;
        MonoBehaviour[] array;
        while (acc >= Time.fixedDeltaTime && isPlaying)
        {
            acc -= Time.fixedDeltaTime;
            Time.fixedTime += Time.fixedDeltaTime;
            Time.inFixedTimeStep = true;
            Profiler.Begin("FixedUpdate");
            array = live.ToArray();
            foreach (MonoBehaviour monoBehaviour in array)
            {
                if (monoBehaviour.fixedUpdate != null && monoBehaviour.entered)
                {
                    Call(monoBehaviour, monoBehaviour.fixedUpdate);
                }
            }
            Profiler.End();
            Animator.Tick(Time.fixedDeltaTime, physics: true);
            ConstantForce[] array2 = ConstantForce.all.ToArray();
            for (int num = 0; num < array2.Length; num++)
            {
                array2[num].Push();
            }
            Profiler.Begin("Physics");
            Rigidbody.Limit();
            if (Physics.autoSimulation && !Physics.PerFrame)
            {
                World.Step(Time.fixedDeltaTime);
            }
            Profiler.End();
            Profiler.Begin("Physics 2D");
            ConstantForce2D.Push();
            if (Physics2D.simulationMode == SimulationMode2D.FixedUpdate)
            {
                World2D.Step(Time.fixedDeltaTime);
            }
            Profiler.End();
            physicsStep?.Invoke(Time.fixedDeltaTime);
            Routines(1);
            Awaitable.Tick(1);
            Time.fixedUnscaledTime = Time.unscaledTime;
            Time.inFixedTimeStep = false;
        }
        World.Smooth(Mathf.Clamp01(acc / Time.fixedDeltaTime), acc);
        World2D.Smooth(Mathf.Clamp01(acc / Time.fixedDeltaTime));
        if (Physics.PerFrame && dt > 0f)
        {
            World.Step(dt);
        }
        if (Physics2D.simulationMode == SimulationMode2D.Update && dt > 0f)
        {
            World2D.Step(dt);
        }
        Time.time += dt;
        Time.Steady(dt);
        Starts();
        Profiler.Begin("Navigation");
        Later.Tick();
        NavWorld.Tick(dt);
        Profiler.End();
        Profiler.Begin("Update");
        array = live.ToArray();
        foreach (MonoBehaviour monoBehaviour2 in array)
        {
            if (monoBehaviour2.update != null && monoBehaviour2.entered)
            {
                Call(monoBehaviour2, monoBehaviour2.update);
            }
        }
        Profiler.End();
        Profiler.Begin("Coroutines");
        WebCamTexture.Tick();
        Schedule.Tick();
        Invokes();
        Routines(0);
        Awaitable.Tick(0);
        Profiler.End();
        Profiler.Begin("Animation");
        RigBuilder.Before();
        Animator.Tick(dt, physics: false);
        Animation.Tick(dt);
        PlayableDirector.TickAll(dt, Time.unscaledDeltaTime);
        RigBuilder.After(dt);
        SourceConstraint.TickAll();
        Profiler.End();
        Profiler.Begin("Cloth");
        Cloth.TickAll(Time.deltaTime);
        Profiler.End();
        Tween.Tick();
        Selectable.Tick();
        afterUpdate?.Invoke();
        Profiler.Begin("LateUpdate");
        array = live.ToArray();
        foreach (MonoBehaviour monoBehaviour3 in array)
        {
            if (monoBehaviour3.lateUpdate != null && monoBehaviour3.entered)
            {
                Call(monoBehaviour3, monoBehaviour3.lateUpdate);
            }
        }
        Profiler.End();
        Routines(2);
        Awaitable.Tick(2);
        SplineExtrude.TickAll();
        SplineInstantiate.TickAll();
        IKManager2D.TickAll();
        CinemachineBrain.TickAll(dt);
        Profiler.Begin("Particles");
        ParticleSystem.TickAll(dt, Time.unscaledDeltaTime);
        TrailRenderer.TickAll(dt);
        Profiler.End();
        if (!Dbg.Busy)
        {
            VideoPlayer.TickAll();
        }
        Profiler.Begin("Sound");
        Sound.Tick(Time.deltaTime);
        Profiler.End();
        GuiPaint.Run(live.Where((MonoBehaviour m) => m.info.methods.ContainsKey("OnGUI") && m.isActiveAndEnabled).ToList(), (MonoBehaviour m) =>
        {
            m.info.methods["OnGUI"].Invoke(m, null);
        });
        Destroys(all: false);
        Input.EndFrame();
    }
}

public enum RuntimePlatform { Android = 11, WindowsPlayer = 2, LinuxPlayer = 13 }
public static class PlayerPrefs { static System.Text.Json.Nodes.JsonObject d; static string F => Path.Combine(Application.persistentDataPath, "playerprefs.json"); static System.Text.Json.Nodes.JsonObject D { get { if (d == null) try { d = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(F)).AsObject(); } catch { d = new(); } return d; } } public static void SetInt(string k, int v) => D[k] = v; public static void SetFloat(string k, float v) => D[k] = v; public static void SetString(string k, string v) => D[k] = v; static T G<T>(string k, T def) { try { return D.TryGetPropertyValue(k, out var n) && n != null ? n.GetValue<T>() : def; } catch { return def; } } public static int GetInt(string k, int v = 0) => G(k, v); public static float GetFloat(string k, float v = 0) => G(k, v); public static string GetString(string k, string v = "") => G(k, v); public static bool HasKey(string k) => D.ContainsKey(k); public static void DeleteKey(string k) => D.Remove(k); public static void DeleteAll() => D.Clear(); public static void Save() { try { File.WriteAllText(F, D.ToJsonString()); } catch (Exception e) { Debug.LogWarning("PlayerPrefs were not saved: " + e.Message); } } public static void Reload() => d = null; }
