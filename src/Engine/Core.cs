using System.Collections; using System.Reflection; using System; using System.Collections.Generic; using System.Linq; using System.Threading; using Star3D.UI; using System.Diagnostics;
namespace Star3D;
public enum LogType { Error, Assert, Warning, Log, Exception }
public static partial class Debug {
    public static event Action<string, string, LogType> logReceived;
    private static void Send(object m, string s, LogType t)
{
    if (!quiet)
    {
        logReceived?.Invoke(m?.ToString() ?? "Null", Application.GetStackTraceLogType(t) == StackTraceLogType.None ? "" : s, t);
    }
}
    static string Trace() => new System.Diagnostics.StackTrace(2, true).ToString();
    public static void Log(object message, Object context = null) { if (Taken) logger.Log(LogType.Log, message, context); else Send(message, Trace(), LogType.Log); } public static void LogWarning(object message, Object context = null) { if (Taken) logger.Log(LogType.Warning, message, context); else Send(message, Trace(), LogType.Warning); } public static void LogError(object message, Object context = null) { if (Taken) logger.Log(LogType.Error, message, context); else Send(message, Trace(), LogType.Error); }
    public static void LogFormat(string format, params object[] args) => Send(string.Format(format, args), Trace(), LogType.Log); public static void LogException(Exception exception, Object context = null) { if (Taken) logger.LogException(exception, context); else Plain(exception); } static void Plain(Exception e) { while (e is TargetInvocationException { InnerException: not null }) e = e.InnerException; Send(e.GetType().Name + ": " + e.Message, e.StackTrace ?? "", LogType.Exception); }
    public static void Assert(bool condition, object context = null) { if (!condition) Send(context ?? "Assertion failed", Trace(), LogType.Assert); }
    internal static readonly List<(Vector3 a, Vector3 b, Color c, float until)> lines = new();
    public static void DrawLine(Vector3 start, Vector3 end) => DrawLine(start, end, Color.white); public static void DrawLine(Vector3 start, Vector3 end, Color color, float duration = 0) { if (lines.Count < 20000) lines.Add((start, end, color, Time.time + duration)); } public static void DrawRay(Vector3 start, Vector3 dir) => DrawLine(start, start + dir); public static void DrawRay(Vector3 start, Vector3 dir, Color color, float duration = 0) => DrawLine(start, start + dir, color, duration);

    internal static bool quiet;


    public static bool isDebugBuild => Application.isEditor;

    public static bool developerConsoleVisible { get; set; }

    public static event Action cleared;

    public static event Action broke;

    public static void ClearDeveloperConsole()
    {
        cleared?.Invoke();
    }

    public static void Break()
    {
        broke?.Invoke();
    }

    public static void LogWarningFormat(string format, params object[] args)
    {
        Send(string.Format(format, args), Trace(), LogType.Warning);
    }

    public static void LogErrorFormat(string format, params object[] args)
    {
        Send(string.Format(format, args), Trace(), LogType.Error);
    }

    public static void LogAssertion(object message, Object context = null)
    {
        Send(message, Trace(), LogType.Assert);
    }

    public static void AssertFormat(bool condition, string format, params object[] args)
    {
        if (!condition)
        {
            Send(string.Format(format, args), Trace(), LogType.Assert);
        }
    }

    public static void LogFormat(Object context, string format, params object[] args)
    {
        Send(string.Format(format, args), Trace(), LogType.Log);
    }


}
public static partial class Time {
    static float now; public static float time { get => inFixedTimeStep ? fixedTime : now; internal set => now = value; } public static float deltaTime => inFixedTimeStep ? fixedDeltaTime : frameDelta; public static float unscaledDeltaTime { get; internal set; } public static float unscaledTime { get; internal set; } public static float fixedTime { get; internal set; } public static float fixedDeltaTime { get; set; } = 0.02f; public static float timeScale { get; set; } = 1; public static float maximumDeltaTime { get; set; } = 1 / 3f; public static int frameCount { get; internal set; } public static bool inFixedTimeStep { get; internal set; } public static float realtimeSinceStartup => (float)clock.Elapsed.TotalSeconds; public static float timeSinceLevelLoad => time - levelStart; public static float smoothDeltaTime { get; internal set; }
    internal static float frameDelta, levelStart; static readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
    internal static void Reset() { time = unscaledTime = fixedTime = frameDelta = unscaledDeltaTime = levelStart = smoothDeltaTime = 0; frameCount = 0; timeScale = 1; fixedDeltaTime = 0.02f; inFixedTimeStep = false; }

    private static double steady;

    public static int captureFramerate { get; set; }

    public static float captureDeltaTime
    {
        get
        {
            if (captureFramerate <= 0)
            {
                return 0f;
            }
            return 1f / (float)captureFramerate;
        }
        set
        {
            captureFramerate = ((value > 0f) ? Mathf.RoundToInt(1f / value) : 0);
        }
    }

    public static double timeAsDouble => steady;

    public static double fixedTimeAsDouble => fixedTime;

    public static double unscaledTimeAsDouble => unscaledTime;

    public static double realtimeSinceStartupAsDouble => clock.Elapsed.TotalSeconds;

    public static double timeSinceLevelLoadAsDouble => time - levelStart;

    public static float fixedUnscaledTime { get; internal set; }

    public static float fixedUnscaledDeltaTime
    {
        get
        {
            if (!(timeScale > 0f))
            {
                return fixedDeltaTime;
            }
            return fixedDeltaTime / timeScale;
        }
    }

    public static int renderedFrameCount => frameCount;

    public static float maximumParticleDeltaTime { get; set; } = 0.03f;

    internal static void Steady(double dt, bool reset = false)
    {
        if (reset)
        {
            steady = 0.0;
            fixedUnscaledTime = 0f;
        }
        else
        {
            steady += dt;
        }
    }
}
public partial class Object {
    static int next; int id = System.Threading.Interlocked.Increment(ref next); internal bool destroyed; /// Ids inside a scene or prefab file, and inside the prefab this came from.
    public long fileId, prefabId; string _name = "";
    public virtual string name { get => _name; set => _name = value ?? ""; }
    public int GetInstanceID() => id; public override string ToString() => $"{name} ({GetType().Name})"; public override int GetHashCode() => id; public override bool Equals(object other) => other is Object b ? this == b : other is null && this == null;
    public static bool operator ==(Object a, Object b) { bool an = a is null || a.destroyed, bn = b is null || b.destroyed; return an || bn ? an && bn : ReferenceEquals(a, b); } public static bool operator !=(Object a, Object b) => !(a == b); public static implicit operator bool(Object o) => o != null;
    public static void Destroy(Object obj, float t = 0) { if (obj == null) return; if (obj is Transform) { Debug.LogError("Can't destroy Transform component of '" + obj.name + "'. Destroy the game object instead."); return; } Runtime.pendingDestroy.Add((obj, Time.time + t)); }
    public static void DestroyImmediate(Object obj, bool allowDestroyingAssets = false) { if (obj is null || obj.destroyed) return; if (obj is GameObject g) g.Kill(); else if (obj is Component c) c.gameObject.RemoveComponent(c); else { obj.destroyed = true; (obj as IDisposable)?.Dispose(); } }
    public static void DontDestroyOnLoad(Object target) { var g = target as GameObject ?? (target as Component)?.gameObject; if (g != null) g.transform.root.gameObject.persistent = true; }
    public static T Instantiate<T>(T original) where T : Object => (T)Cloner.Clone(original, null, null, null); public static T Instantiate<T>(T original, Transform parent) where T : Object => (T)Cloner.Clone(original, null, null, parent); public static T Instantiate<T>(T original, Vector3 position, Quaternion rotation) where T : Object => (T)Cloner.Clone(original, position, rotation, null); public static T Instantiate<T>(T original, Vector3 position, Quaternion rotation, Transform parent) where T : Object => (T)Cloner.Clone(original, position, rotation, parent);
    public static T[] FindObjectsOfType<T>(bool includeInactive = false) where T : class { var l = new List<T>(); foreach (var g in SceneManager.All()) { if (!includeInactive && !g.activeInHierarchy) continue; if (g is T t) l.Add(t); foreach (var c in g.parts) if (c is T x) l.Add(x); } return l.ToArray(); } public static T FindObjectOfType<T>(bool includeInactive = false) where T : class => FindObjectsOfType<T>(includeInactive).FirstOrDefault(); public static T FindFirstObjectByType<T>() where T : class => FindObjectOfType<T>(); public static T FindAnyObjectByType<T>() where T : class => FindObjectOfType<T>(); public static T[] FindObjectsByType<T>(FindObjectsSortMode sortMode = default) where T : class => FindObjectsOfType<T>(); public static T[] FindObjectsByType<T>(FindObjectsInactive findObjectsInactive) where T : class => FindObjectsOfType<T>(findObjectsInactive == FindObjectsInactive.Include); public static Object[] FindObjectsByType(Type type, FindObjectsInactive findObjectsInactive) => FindObjectsOfType(type, findObjectsInactive == FindObjectsInactive.Include);

    public HideFlags hideFlags { get; set; }

    public static AsyncInstantiateOperation<T> InstantiateAsync<T>(T o, int count = 1, Transform parent = null) where T : Object
    {
        AsyncInstantiateOperation<T> r = new AsyncInstantiateOperation<T>();
        Host.Post(() =>
        {
            r.Result = (from _ in Enumerable.Range(0, count)
                select (!(parent == null)) ? Instantiate(o, parent) : Instantiate(o)).ToArray();
            r.Finish();
        });
        return r;
    }
}
public enum FindObjectsSortMode { None, InstanceID }
/// A thing stored in a project file: a mesh, material, texture, prefab or ScriptableObject.
public class Asset : Object { public string guid; public string assetPath; }
public partial class ScriptableObject : Asset { /// Smaller assets kept in the same file, such as the steps of a dialogue.
    [NonSerialized] public List<Asset> subs; public Asset Sub(string key) => subs?.Find(s => s.guid.EndsWith("#" + key, StringComparison.Ordinal)); public void AddSub(Asset a, string id = null) { (subs ??= new()).Add(a); a.guid = guid + "#Sub/" + (id ?? System.Random.Shared.NextInt64(1, 1L << 50).ToString()); a.assetPath = assetPath; }
    public static T CreateInstance<T>() where T : ScriptableObject => (T)CreateInstance(typeof(T)); public static ScriptableObject CreateInstance(Type type) { var o = (ScriptableObject)Activator.CreateInstance(type); if (!Runtime.isPlaying) Field.Settle(o); return o; } }
public partial class Component : Object {
    public GameObject gameObject { get; internal set; } public Transform transform => gameObject?.transform; public override string name { get => gameObject?.name ?? ""; set { if (gameObject is not null) gameObject.name = value; } } public string tag { get => gameObject.tag; set => gameObject.tag = value; } public bool CompareTag(string t) => gameObject.tag == t;
    public T GetComponent<T>() => gameObject.GetComponent<T>(); public Component GetComponent(Type type) => gameObject.GetComponent(type); public bool TryGetComponent<T>(out T component) => gameObject.TryGetComponent(out component); public T[] GetComponents<T>() => gameObject.GetComponents<T>(); public T GetComponentInChildren<T>(bool includeInactive = false) => gameObject.GetComponentInChildren<T>(includeInactive); public T[] GetComponentsInChildren<T>(bool includeInactive = false) => gameObject.GetComponentsInChildren<T>(includeInactive); public T GetComponentInParent<T>() => GetComponentInParent<T>(false); /// Looks upward through switched off objects too.
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)] public T Above<T>() => gameObject.Above<T>(); public void SendMessage(string methodName, object value = null, SendMessageOptions options = default) => gameObject.SendMessage(methodName, value, options); public void BroadcastMessage(string methodName, object parameter = null, SendMessageOptions options = default) => gameObject.BroadcastMessage(methodName, parameter, options);
    internal virtual void Enter() { } internal virtual void Leave() { } internal bool entered;
    /// Called in the editor and in the game after a property changed.
    internal virtual void Changed() { } /// Just added to an object, by a script or in the editor.
    internal virtual void Added() { } /// Around writing to and reading from a file, or a copy.
    internal virtual void BeforeSave() { if (this is ISerializationCallbackReceiver r) try { r.OnBeforeSerialize(); } catch (Exception e) { Debug.LogException(e); } } internal virtual void AfterLoad() { if (this is ISerializationCallbackReceiver r) try { r.OnAfterDeserialize(); } catch (Exception e) { Debug.LogException(e); } }

    public int GetComponentIndex()
    {
        return gameObject.GetComponentIndex(this);
    }

    public T[] GetComponentsInParent<T>(bool includeInactive = false)
    {
        return gameObject.GetComponentsInParent<T>(includeInactive);
    }

    public void SendMessageUpwards(string methodName, object value = null, SendMessageOptions options = SendMessageOptions.RequireReceiver)
    {
        gameObject.SendMessageUpwards(methodName, value, options);
    }

    public void GetComponents<T>(List<T> results)
    {
        gameObject.GetComponents(results);
    }

    public void GetComponentsInChildren<T>(List<T> results)
    {
        gameObject.GetComponentsInChildren(results);
    }

    public void GetComponentsInChildren<T>(bool includeInactive, List<T> result)
    {
        gameObject.GetComponentsInChildren(includeInactive, result);
    }

    public bool TryGetComponent(Type type, out Component component)
    {
        return gameObject.TryGetComponent(type, out component);
    }
}
public enum SendMessageOptions { RequireReceiver, DontRequireReceiver }
public class Behaviour : Component { bool on = true; public bool enabled { get => on; set { if (on == value) return; on = value; gameObject?.Refresh(); } } public bool isActiveAndEnabled => on && gameObject != null && gameObject.activeInHierarchy; }
public sealed partial class GameObject : Object {
    internal readonly List<Component> parts = new(); bool active = true; internal bool persistent; internal Scene owner; public string tag { get; set; } = "Untagged"; public int layer { get; set; } public bool isStatic { get; set; }
    /// The prefab this object came from, and the id of the matching object inside it.
    public string prefabGuid; /// Set on the root object of a loaded prefab file.
    public string assetGuid; public bool editorHidden, editorLocked; /// Made by a component that makes it again by itself, so it isn't saved, copied or listed.
    public bool hideSaved;
    public Transform transform { get; private set; } /// An object of a prefab file is in no scene: the scene it gives has no name and is not valid.
    public Scene scene => owner ?? Scene.none;
    public GameObject() : this("GameObject") { } public GameObject(string name) : this(name, SceneManager.current) { } public GameObject(string name, params Type[] components) : this(name) { foreach (var t in components) AddComponent(t); }
    internal GameObject(string n, Scene s, Type transformType = null) { name = n; transform = transformType == null ? new Transform() : (Transform)Activator.CreateInstance(transformType); transform.gameObject = this; parts.Add(transform); if (s != null) { owner = s; s.roots.Add(this); } }
    [Obsolete("Use SetActive, activeSelf or activeInHierarchy")] public bool active_ { get => active; set => SetActive(value); } public bool activeSelf => active; public bool activeInHierarchy { get { for (var t = transform; t is not null; t = t.parentRaw) if (!t.gameObject.active) return false; return !destroyed && owner != null; } } public void SetActive(bool value) { if (active == value) return; active = value; RefreshTree(); UI.LayoutRebuilder.KidsChanged(transform.parentRaw); } internal bool ActiveRaw { set => active = value; }
    /// Swaps the plain transform for one with a size, as everything on a canvas has.
    internal RectTransform ToRect() { if (transform is RectTransform r) return r; var o = transform; r = new RectTransform { gameObject = this, parentRaw = o.parentRaw, fileId = o.fileId, prefabId = o.prefabId }; if (o.parentRaw is { } p) p.kids[p.kids.IndexOf(o)] = r; foreach (var k in o.kids) { r.kids.Add(k); k.parentRaw = r; } parts[0] = r; r.localPosition = o.localPosition; r.localEulerAngles = o.localEulerAngles; r.localScale = o.localScale; o.kids.Clear(); o.parentRaw = null; o.destroyed = true; transform = r; r.Loaded(); return r; }
    public Component AddComponent(Type componentType) { if (typeof(Transform).IsAssignableFrom(componentType)) return componentType == typeof(RectTransform) ? ToRect() : transform; if (!typeof(Component).IsAssignableFrom(componentType) || componentType.IsAbstract) { Debug.LogError("Can't add " + componentType?.Name + ": it is not a component"); return null; } if (componentType.IsDefined(typeof(DisallowMultipleComponent), true) && parts.Any(p => p.GetType() == componentType)) { Debug.LogWarning($"Can't add '{componentType.Name}' to {name} twice"); return null; } foreach (RequireComponent r in componentType.GetCustomAttributes(typeof(RequireComponent), true)) foreach (var q in r.types) if (!parts.Any(q.IsInstanceOfType)) AddComponent(q); var c = (Component)Activator.CreateInstance(componentType); if (!Runtime.isPlaying) Field.Settle(c); c.gameObject = this; parts.Add(c); if (Runtime.isPlaying && c is Camera seer) seer.renderPostProcessing = false; /* as in Unity, a camera that a script makes shows the plain picture until it asks for more */ c.Added(); Runtime.CallReset(c); Refresh(); return c; } public T AddComponent<T>() where T : Component => (T)AddComponent(typeof(T));
    internal void Attach(Component c) { c.gameObject = this; parts.Add(c); }
    public T GetComponent<T>() { foreach (var c in parts) if (c is T t) return t; return default; } public Component GetComponent(Type type) => parts.Find(type.IsInstanceOfType); public Component GetComponent(string type) => parts.Find(c => c.GetType().Name == type); public bool TryGetComponent<T>(out T component) { foreach (var c in parts) if (c is T t) { component = t; return true; } component = default; return false; } public T[] GetComponents<T>() => parts.OfType<T>().ToArray();
    /// Switched on with everything above it. True for the parts of a prefab file too, which are never active in a scene.
    internal bool Switched { get { for (var t = transform; t is not null; t = t.parentRaw) if (!t.gameObject.active) return false; return !destroyed; } }
    public T GetComponentInChildren<T>(bool includeInactive = false) => !includeInactive && !Switched ? default : Below<T>(includeInactive); T Below<T>(bool inactive) { if (!inactive && !active) return default; foreach (var c in parts) if (c is T t) return t; foreach (var k in transform.kids) { var r = k.gameObject.Below<T>(inactive); if (r != null) return r; } return default; } public T[] GetComponentsInChildren<T>(bool includeInactive = false) { var l = new List<T>(); void Go(GameObject g) { if (!includeInactive && !g.active) return; foreach (var c in g.parts) if (c is T t) l.Add(t); foreach (var k in g.transform.kids) Go(k.gameObject); } if (includeInactive || Switched) Go(this); return l.ToArray(); } public T GetComponentInParent<T>() => GetComponentInParent<T>(false); [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)] public T Above<T>() { for (var t = transform; t is not null; t = t.parentRaw) foreach (var c in t.gameObject.parts) if (c is T r) return r; return default; }
    public bool CompareTag(string t) => tag == t; public void SendMessage(string methodName, object value = null, SendMessageOptions options = default) { foreach (var c in parts.ToArray()) if (c is MonoBehaviour b) Runtime.Send(b, methodName, value); } public void BroadcastMessage(string methodName, object parameter = null, SendMessageOptions options = default) { SendMessage(methodName, parameter, options); foreach (var k in transform.kids.ToArray()) k.gameObject.BroadcastMessage(methodName, parameter, options); }
    public static GameObject Find(string n) { if (n.Contains('/')) { var p = n.Trim('/').Split('/'); foreach (var g in SceneManager.All()) if (g.transform.parentRaw is null && g.name == p[0] && g.activeInHierarchy) { var t = p.Length == 1 ? g.transform : g.transform.Find(string.Join('/', p.Skip(1))); if (t != null) return t.gameObject; } return null; } return SceneManager.All().FirstOrDefault(g => g.name == n && g.activeInHierarchy); } public static GameObject FindWithTag(string t) => SceneManager.All().FirstOrDefault(g => g.tag == t && g.activeInHierarchy); public static GameObject FindGameObjectWithTag(string tag) => FindWithTag(tag); public static GameObject[] FindGameObjectsWithTag(string t) => SceneManager.All().Where(g => g.tag == t && g.activeInHierarchy).ToArray();
    public static GameObject CreatePrimitive(PrimitiveType type) { var g = new GameObject(type.ToString()); Primitive(g, type); return g; } /// Makes an object one of the basic shapes, with the collider that fits it.
    public static void Primitive(GameObject g, PrimitiveType t) { g.AddComponent<MeshFilter>().sharedMesh = Mesh.Builtin(t); g.AddComponent<MeshRenderer>().sharedMaterial = Material.Default; switch (t) { case PrimitiveType.Cube: g.AddComponent<BoxCollider>(); break; case PrimitiveType.Sphere: g.AddComponent<SphereCollider>(); break; case PrimitiveType.Capsule or PrimitiveType.Cylinder: g.AddComponent<CapsuleCollider>(); break; default: g.AddComponent<MeshCollider>().sharedMesh = Mesh.Builtin(t); break; } }
    public void MoveComponent(Component c, int by) { int i = parts.IndexOf(c), j = Mathf.Clamp(i + by, 1, parts.Count - 1); if (i < 1 || i == j) return; parts.RemoveAt(i); parts.Insert(j, c); } public Component[] GetComponents(Type type) => parts.Where(type.IsInstanceOfType).ToArray();
    internal void RemoveComponent(Component c) { if (c.destroyed) return; if (c.entered) { c.entered = false; Runtime.Try(c, c.Leave); } if (c is MonoBehaviour m) Runtime.Removed(m); c.destroyed = true; parts.Remove(c); }
    internal void Kill() { if (destroyed) return; foreach (var k in transform.kids.ToArray()) k.gameObject.Kill(); foreach (var c in parts.ToArray()) if (c is not Transform) RemoveComponent(c); if (transform.parentRaw is { } p) { p.kids.Remove(transform); transform.parentRaw = null; UI.LayoutRebuilder.KidsChanged(p); } else owner?.roots.Remove(this); destroyed = transform.destroyed = true; owner = null; }
    /// Brings every component's running state in line with active and enabled flags.
    internal void Refresh() { bool a = activeInHierarchy; if (a) for (int i = 0; i < parts.Count; i++) if (parts[i] is MonoBehaviour m) Runtime.Awaken(m); for (int i = 0; i < parts.Count; i++) { var c = parts[i]; bool want = a && (c is not Behaviour b || b.enabled); if (want == c.entered) continue; c.entered = want; if (want) Runtime.Try(c, c.Enter); else Runtime.Try(c, c.Leave); if (c is MonoBehaviour m) Runtime.Enabled(m, want); } }
    internal void RefreshTree() { Refresh(); foreach (var k in transform.kids.ToArray()) k.gameObject.RefreshTree(); }

    public int GetComponentCount()
    {
        return parts.Count;
    }

    public Component GetComponentAtIndex(int i)
    {
        return parts[i];
    }

    public T GetComponentAtIndex<T>(int i) where T : Component
    {
        return (T)parts[i];
    }

    public int GetComponentIndex(Component c)
    {
        return parts.IndexOf(c);
    }

    public T[] GetComponentsInParent<T>(bool includeInactive = false)
    {
        List<T> list = new List<T>();
        Transform parentRaw = transform;
        while ((object)parentRaw != null)
        {
            if (includeInactive || parentRaw.gameObject.Switched)
            {
                foreach (Component part in parentRaw.gameObject.parts)
                {
                    if (part is T item)
                    {
                        list.Add(item);
                    }
                }
            }
            parentRaw = parentRaw.parentRaw;
        }
        return list.ToArray();
    }

    public void GetComponents<T>(List<T> results)
    {
        results.Clear();
        foreach (Component part in parts)
        {
            if (part is T item)
            {
                results.Add(item);
            }
        }
    }

    public void GetComponentsInChildren<T>(List<T> results)
    {
        results.Clear();
        results.AddRange(GetComponentsInChildren<T>());
    }

    public void GetComponentsInChildren<T>(bool includeInactive, List<T> results)
    {
        results.Clear();
        results.AddRange(GetComponentsInChildren<T>(includeInactive));
    }

    public void SendMessageUpwards(string methodName, object value = null, SendMessageOptions options = SendMessageOptions.RequireReceiver)
    {
        Transform parentRaw = transform;
        while ((object)parentRaw != null)
        {
            parentRaw.gameObject.SendMessage(methodName, value, options);
            parentRaw = parentRaw.parentRaw;
        }
    }

    public void SendMessage(string methodName, SendMessageOptions options)
    {
        SendMessage(methodName, null, options);
    }

    public bool TryGetComponent(Type type, out Component component)
    {
        return (object)(component = GetComponent(type)) != null;
    }
}
public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }
public enum Space { World, Self }
public partial class Transform : Component, IEnumerable {
    internal Transform parentRaw; internal readonly List<Transform> kids = new(); Vector3 lp, ls = Vector3.one; Quaternion lr = Quaternion.identity; Vector3 euler; bool dirty = true; Matrix4x4 l2w; internal int version; public bool hasChanged { get; set; } = true;
    void Dirty() { hasChanged = true; version++; if (dirty) { return; } dirty = true; foreach (var k in kids) k.Dirty(); }
    [Show] public Vector3 localPosition { get => lp; set { lp = value; Dirty(); Moved(); } } /// The place was set directly, not through anchors.
    internal virtual void Moved() { } internal virtual void Reparented(bool keep, Vector2 was) { } /// All values have been read from a file.
    internal virtual void Loaded() { dirty = false; Dirty(); } internal void PlaceRaw(Vector3 p) { if (lp == p) return; lp = p; Dirty(); } internal virtual Vector2 Box => default; public Quaternion localRotation { get => lr; set { lr = value.normalized; euler = lr.eulerAngles; Dirty(); } } [Show] public Vector3 localEulerAngles { get => euler; set { euler = value; lr = Quaternion.Euler(value); Dirty(); } } [Show] public Vector3 localScale { get => ls; set { ls = value; Dirty(); } }
    public Matrix4x4 localToWorldMatrix { get { if (dirty) { l2w = Matrix4x4.TRS(lp, lr, ls); if (parentRaw is not null) l2w = parentRaw.localToWorldMatrix * l2w; dirty = false; } return l2w; } } public Matrix4x4 worldToLocalMatrix => localToWorldMatrix.inverse;
    public Vector3 position { get { var m = localToWorldMatrix; return new(m.m03, m.m13, m.m23); } set => localPosition = parentRaw is null ? value : parentRaw.InverseTransformPoint(value); } public Quaternion rotation { get => parentRaw is null ? lr : (parentRaw.rotation * lr).normalized; set => localRotation = parentRaw is null ? value : Quaternion.Inverse(parentRaw.rotation) * value; } public Vector3 eulerAngles { get => parentRaw is null ? euler : rotation.eulerAngles; set => rotation = Quaternion.Euler(value); } public Vector3 lossyScale { get { var m = localToWorldMatrix; var i = Matrix4x4.Rotate(Quaternion.Inverse(rotation)) * m; return new(i.m00, i.m11, i.m22); } } public void SetPositionAndRotation(Vector3 p, Quaternion r) { position = p; rotation = r; }
    public Vector3 forward { get => rotation * Vector3.forward; set => rotation = Quaternion.LookRotation(value); } public Vector3 up { get => rotation * Vector3.up; set => rotation = Quaternion.FromToRotation(Vector3.up, value); } public Vector3 right { get => rotation * Vector3.right; set => rotation = Quaternion.FromToRotation(Vector3.right, value); }
    public Transform parent { get => parentRaw; set => SetParent(value); } public Transform root { get { var t = this; while (t.parentRaw is not null) t = t.parentRaw; return t; } } public int childCount => kids.Count; public Transform GetChild(int index) => kids[index]; public IEnumerator GetEnumerator() => kids.ToArray().GetEnumerator();
    public void SetParent(Transform parent, bool worldPositionStays = true) { if (parent is not null && parent.destroyed) parent = null; if (ReferenceEquals(parent, parentRaw)) return; if (parent is not null && (ReferenceEquals(parent, this) || parent.IsChildOf(this))) { Debug.LogError("An object can't become a child of itself"); return; } Vector3 wp = default, ws = default; Quaternion wr = default; var box = Box; if (worldPositionStays) { wp = position; wr = rotation; ws = lossyScale; } var was0 = parentRaw; var sc = gameObject.owner; bool was = gameObject.activeInHierarchy; if (parentRaw is not null) parentRaw.kids.Remove(this); else sc?.roots.Remove(gameObject); parentRaw = parent; if (parent is not null) { parent.kids.Add(this); SetScene(parent.gameObject.owner); } else sc?.roots.Add(gameObject); dirty = false; Dirty(); if (worldPositionStays) { position = wp; rotation = wr; if (parent is null) localScale = ws; else { var s = parent.lossyScale; localScale = new(Div(ws.x, s.x), Div(ws.y, s.y), Div(ws.z, s.z)); } } if (was != gameObject.activeInHierarchy) gameObject.RefreshTree(); Reparented(worldPositionStays, box); Runtime.ParentChanged(gameObject); UI.LayoutRebuilder.KidsChanged(was0); UI.LayoutRebuilder.KidsChanged(parent); } static float Div(float a, float b) => b == 0 ? 0 : a / b;
    internal void SetScene(Scene s) { gameObject.owner = s; foreach (var k in kids) k.SetScene(s); }
    public bool IsChildOf(Transform parent) { for (var t = this; t is not null; t = t.parentRaw) if (ReferenceEquals(t, parent)) return true; return false; } public void DetachChildren() { foreach (var k in kids.ToArray()) k.SetParent(null); }
    public Transform Find(string path) { var t = this; foreach (var n in path.Split('/')) { t = n == ".." ? t.parentRaw : t.kids.Find(k => k.name == n); if (t is null) return null; } return t; }
    public int GetSiblingIndex() => parentRaw is not null ? parentRaw.kids.IndexOf(this) : gameObject.owner?.roots.IndexOf(gameObject) ?? 0; public void SetSiblingIndex(int index) { if (parentRaw is not null) { parentRaw.kids.Remove(this); parentRaw.kids.Insert(Mathf.Clamp(index, 0, parentRaw.kids.Count), this); UI.LayoutRebuilder.KidsChanged(parentRaw); } else if (gameObject.owner is { } s) { s.roots.Remove(gameObject); s.roots.Insert(Mathf.Clamp(index, 0, s.roots.Count), gameObject); } } public void SetAsFirstSibling() => SetSiblingIndex(0); public void SetAsLastSibling() => SetSiblingIndex(int.MaxValue);
    public void Translate(Vector3 translation, Space relativeTo = Space.Self) => position += relativeTo == Space.World ? translation : rotation * translation; public void Translate(float x, float y, float z, Space relativeTo = Space.Self) => Translate(new Vector3(x, y, z), relativeTo); public void Translate(Vector3 translation, Transform relativeTo) => position += relativeTo == null ? translation : relativeTo.rotation * translation; public void Rotate(Vector3 eulers, Space relativeTo = Space.Self) { var q = Quaternion.Euler(eulers); if (relativeTo == Space.Self) localRotation *= q; else rotation = q * rotation; } public void Rotate(float xAngle, float yAngle, float zAngle, Space relativeTo = Space.Self) => Rotate(new Vector3(xAngle, yAngle, zAngle), relativeTo); public void Rotate(Vector3 axis, float angle, Space relativeTo = Space.Self) { var q = Quaternion.AngleAxis(angle, axis); if (relativeTo == Space.Self) localRotation *= q; else rotation = q * rotation; } public void RotateAround(Vector3 point, Vector3 axis, float angle) { var q = Quaternion.AngleAxis(angle, axis); position = point + q * (position - point); rotation = q * rotation; } public void LookAt(Vector3 worldPosition) => LookAt(worldPosition, Vector3.up); public void LookAt(Vector3 worldPosition, Vector3 worldUp) { var d = worldPosition - position; if (d.sqrMagnitude > 1E-12f) rotation = Quaternion.LookRotation(d, worldUp); } public void LookAt(Transform target) => LookAt(target.position);
    public Vector3 TransformPoint(Vector3 position) => localToWorldMatrix.MultiplyPoint3x4(position); public Vector3 InverseTransformPoint(Vector3 position) => worldToLocalMatrix.MultiplyPoint3x4(position); public Vector3 TransformDirection(Vector3 direction) => rotation * direction; public Vector3 InverseTransformDirection(Vector3 direction) => Quaternion.Inverse(rotation) * direction; public Vector3 TransformVector(Vector3 vector) => localToWorldMatrix.MultiplyVector(vector); public Vector3 InverseTransformVector(Vector3 vector) => worldToLocalMatrix.MultiplyVector(vector);

    public int hierarchyCapacity { get; set; }

    public int hierarchyCount
    {
        get
        {
            return N(root);
            static int N(Transform t)
            {
                int num = 1;
                foreach (Transform kid in t.kids)
                {
                    num += N(kid);
                }
                return num;
            }
        }
    }

    public void SetLocalPositionAndRotation(Vector3 p, Quaternion r)
    {
        localPosition = p;
        localRotation = r;
    }

    public void GetPositionAndRotation(out Vector3 p, out Quaternion r)
    {
        p = position;
        r = rotation;
    }

    public void GetLocalPositionAndRotation(out Vector3 p, out Quaternion r)
    {
        p = localPosition;
        r = localRotation;
    }

    private void Each(ReadOnlySpan<Vector3> a, Span<Vector3> b, Func<Vector3, Vector3> f)
    {
        if (b.Length < a.Length)
        {
            throw new ArgumentException("The result needs as many places");
        }
        for (int i = 0; i < a.Length; i++)
        {
            b[i] = f(a[i]);
        }
    }

    public void TransformPoints(ReadOnlySpan<Vector3> a, Span<Vector3> b)
    {
        Matrix4x4 matrix4x = localToWorldMatrix;
        Each(a, b, ((Matrix4x4)matrix4x).MultiplyPoint3x4);
    }

    public void TransformPoints(Span<Vector3> a)
    {
        TransformPoints(a, a);
    }

    public void TransformDirections(ReadOnlySpan<Vector3> a, Span<Vector3> b)
    {
        Quaternion r = rotation;
        Each(a, b, (Vector3 v) => r * v);
    }

    public void TransformDirections(Span<Vector3> a)
    {
        TransformDirections(a, a);
    }

    public void TransformVectors(ReadOnlySpan<Vector3> a, Span<Vector3> b)
    {
        Matrix4x4 matrix4x = localToWorldMatrix;
        Each(a, b, ((Matrix4x4)matrix4x).MultiplyVector);
    }

    public void TransformVectors(Span<Vector3> a)
    {
        TransformVectors(a, a);
    }

    public void InverseTransformPoints(ReadOnlySpan<Vector3> a, Span<Vector3> b)
    {
        Matrix4x4 matrix4x = worldToLocalMatrix;
        Each(a, b, ((Matrix4x4)matrix4x).MultiplyPoint3x4);
    }

    public void InverseTransformPoints(Span<Vector3> a)
    {
        InverseTransformPoints(a, a);
    }

    public void InverseTransformDirections(ReadOnlySpan<Vector3> a, Span<Vector3> b)
    {
        Quaternion r = Quaternion.Inverse(rotation);
        Each(a, b, (Vector3 v) => r * v);
    }

    public void InverseTransformVectors(ReadOnlySpan<Vector3> a, Span<Vector3> b)
    {
        Matrix4x4 matrix4x = worldToLocalMatrix;
        Each(a, b, ((Matrix4x4)matrix4x).MultiplyVector);
    }

    public Vector3 TransformPoint(float x, float y, float z)
    {
        return TransformPoint(new Vector3(x, y, z));
    }

    public Vector3 TransformDirection(float x, float y, float z)
    {
        return TransformDirection(new Vector3(x, y, z));
    }

    public Vector3 TransformVector(float x, float y, float z)
    {
        return TransformVector(new Vector3(x, y, z));
    }

    public Vector3 InverseTransformPoint(float x, float y, float z)
    {
        return InverseTransformPoint(new Vector3(x, y, z));
    }

    public Vector3 InverseTransformDirection(float x, float y, float z)
    {
        return InverseTransformDirection(new Vector3(x, y, z));
    }
}
public interface ISerializationCallbackReceiver { void OnBeforeSerialize(); void OnAfterDeserialize(); }
public class YieldInstruction { } public class CustomYieldInstruction : IEnumerator { public virtual bool keepWaiting => false; public object Current => null; public bool MoveNext() => keepWaiting; public void Reset() { } }
public sealed class WaitForSeconds(float seconds) : YieldInstruction { internal readonly float s = seconds; } public sealed partial class WaitForSecondsRealtime : CustomYieldInstruction { readonly float s; float end = -1; public WaitForSecondsRealtime(float time) => this.s = time; public override bool keepWaiting { get { if (end < 0) end = Time.unscaledTime + s; return Time.unscaledTime < end; } } } public sealed class WaitForEndOfFrame : YieldInstruction { } public sealed class WaitForFixedUpdate : YieldInstruction { } public sealed class WaitUntil(Func<bool> predicate) : CustomYieldInstruction { public override bool keepWaiting => !predicate(); } public sealed class WaitWhile(Func<bool> predicate) : CustomYieldInstruction { public override bool keepWaiting => predicate(); }
public sealed class Coroutine : YieldInstruction { internal IEnumerator e; internal MonoBehaviour owner; internal string method; internal bool done; internal object wait; internal float until; internal Stack<IEnumerator> stack = new(); }
public partial class MonoBehaviour : Behaviour {
    internal bool awake, started; internal Action update, fixedUpdate, lateUpdate; internal ScriptInfo info; internal List<Coroutine> routines; internal List<(string m, float at, float every)> invokes;
    public Coroutine StartCoroutine(IEnumerator routine) => Runtime.StartRoutine(this, routine, null); public Coroutine StartCoroutine(string methodName, object value = null) { var mi = ScriptInfo.Find(GetType(), methodName); if (mi == null) { Debug.LogError($"Coroutine '{methodName}' couldn't be started"); return null; } return Runtime.StartRoutine(this, (IEnumerator)mi.Invoke(this, mi.GetParameters().Length == 0 ? null : [value]), methodName); } public void StopCoroutine(Coroutine routine) { if (routine != null) routine.done = true; } public void StopCoroutine(string methodName) { if (routines != null) foreach (var c in routines) if (c.method == methodName) c.done = true; } public void StopCoroutine(IEnumerator routine) { if (routines != null) foreach (var c in routines) if (ReferenceEquals(c.e, routine)) c.done = true; } public void StopAllCoroutines() { if (routines != null) foreach (var c in routines) c.done = true; }
    public void Invoke(string methodName, float t) => (invokes ??= new()).Add((methodName, Time.time + t, 0)); public void InvokeRepeating(string methodName, float t, float repeatRate) => (invokes ??= new()).Add((methodName, Time.time + t, Mathf.Max(repeatRate, 0.00001f))); public void CancelInvoke() => invokes?.Clear(); public void CancelInvoke(string methodName) => invokes?.RemoveAll(i => i.m == methodName); public bool IsInvoking(string methodName) => invokes?.Any(i => i.m == methodName) ?? false; public static void print(object message) => Debug.Log(message);

    private CancellationTokenSource gone;

    public CancellationToken destroyCancellationToken => (gone ?? (gone = new CancellationTokenSource())).Token;

    public bool didAwake => awake;

    public bool didStart => started;

    public bool useGUILayout { get; set; } = true;

    public bool runInEditMode { get; set; }

    internal void Gone()
    {
        gone?.Cancel();
    }
}
