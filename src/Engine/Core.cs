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
    public static void Log(object m, Object c = null) { if (Taken) logger.Log(LogType.Log, m, c); else Send(m, Trace(), LogType.Log); } public static void LogWarning(object m, Object c = null) { if (Taken) logger.Log(LogType.Warning, m, c); else Send(m, Trace(), LogType.Warning); } public static void LogError(object m, Object c = null) { if (Taken) logger.Log(LogType.Error, m, c); else Send(m, Trace(), LogType.Error); }
    public static void LogFormat(string f, params object[] a) => Send(string.Format(f, a), Trace(), LogType.Log); public static void LogException(Exception e, Object c = null) { if (Taken) logger.LogException(e, c); else Plain(e); } static void Plain(Exception e) { while (e is TargetInvocationException { InnerException: not null }) e = e.InnerException; Send(e.GetType().Name + ": " + e.Message, e.StackTrace ?? "", LogType.Exception); }
    public static void Assert(bool c, object m = null) { if (!c) Send(m ?? "Assertion failed", Trace(), LogType.Assert); }
    internal static readonly List<(Vector3 a, Vector3 b, Color c, float until)> lines = new();
    public static void DrawLine(Vector3 a, Vector3 b) => DrawLine(a, b, Color.white); public static void DrawLine(Vector3 a, Vector3 b, Color c, float duration = 0) { if (lines.Count < 20000) lines.Add((a, b, c, Time.time + duration)); } public static void DrawRay(Vector3 a, Vector3 d) => DrawLine(a, a + d); public static void DrawRay(Vector3 a, Vector3 d, Color c, float duration = 0) => DrawLine(a, a + d, c, duration);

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

    public static void LogWarningFormat(string f, params object[] a)
    {
        Send(string.Format(f, a), Trace(), LogType.Warning);
    }

    public static void LogErrorFormat(string f, params object[] a)
    {
        Send(string.Format(f, a), Trace(), LogType.Error);
    }

    public static void LogAssertion(object m, Object c = null)
    {
        Send(m, Trace(), LogType.Assert);
    }

    public static void AssertFormat(bool c, string f, params object[] a)
    {
        if (!c)
        {
            Send(string.Format(f, a), Trace(), LogType.Assert);
        }
    }

    public static void LogFormat(Object c, string f, params object[] a)
    {
        Send(string.Format(f, a), Trace(), LogType.Log);
    }


}
public static partial class Time {
    public static float time { get; internal set; } public static float deltaTime => inFixedTimeStep ? fixedDeltaTime : frameDelta; public static float unscaledDeltaTime { get; internal set; } public static float unscaledTime { get; internal set; } public static float fixedTime { get; internal set; } public static float fixedDeltaTime { get; set; } = 0.02f; public static float timeScale { get; set; } = 1; public static float maximumDeltaTime { get; set; } = 1 / 3f; public static int frameCount { get; internal set; } public static bool inFixedTimeStep { get; internal set; } public static float realtimeSinceStartup => (float)clock.Elapsed.TotalSeconds; public static float timeSinceLevelLoad => time - levelStart; public static float smoothDeltaTime { get; internal set; }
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
    static int next; int id = ++next; internal bool destroyed; /// Ids inside a scene or prefab file, and inside the prefab this came from.
    public long fileId, prefabId; string _name = "";
    public virtual string name { get => _name; set => _name = value ?? ""; }
    public int GetInstanceID() => id; public override string ToString() => $"{name} ({GetType().Name})"; public override int GetHashCode() => id; public override bool Equals(object o) => o is Object b ? this == b : o is null && this == null;
    public static bool operator ==(Object a, Object b) { bool an = a is null || a.destroyed, bn = b is null || b.destroyed; return an || bn ? an && bn : ReferenceEquals(a, b); } public static bool operator !=(Object a, Object b) => !(a == b); public static implicit operator bool(Object o) => o != null;
    public static void Destroy(Object o, float t = 0) { if (o == null) return; if (o is Transform) { Debug.LogError("Can't destroy Transform component of '" + o.name + "'. Destroy the game object instead."); return; } Runtime.pendingDestroy.Add((o, Time.time + t)); }
    public static void DestroyImmediate(Object o, bool allowAssets = false) { if (o is null || o.destroyed) return; if (o is GameObject g) g.Kill(); else if (o is Component c) c.gameObject.RemoveComponent(c); else { o.destroyed = true; (o as IDisposable)?.Dispose(); } }
    public static void DontDestroyOnLoad(Object o) { var g = o as GameObject ?? (o as Component)?.gameObject; if (g != null) g.transform.root.gameObject.persistent = true; }
    public static T Instantiate<T>(T original) where T : Object => (T)Cloner.Clone(original, null, null, null); public static T Instantiate<T>(T original, Transform parent) where T : Object => (T)Cloner.Clone(original, null, null, parent); public static T Instantiate<T>(T original, Vector3 p, Quaternion r) where T : Object => (T)Cloner.Clone(original, p, r, null); public static T Instantiate<T>(T original, Vector3 p, Quaternion r, Transform parent) where T : Object => (T)Cloner.Clone(original, p, r, parent);
    public static T[] FindObjectsOfType<T>(bool includeInactive = false) where T : class { var l = new List<T>(); foreach (var g in SceneManager.All()) { if (!includeInactive && !g.activeInHierarchy) continue; if (g is T t) l.Add(t); foreach (var c in g.parts) if (c is T x) l.Add(x); } return l.ToArray(); } public static T FindObjectOfType<T>(bool includeInactive = false) where T : class => FindObjectsOfType<T>(includeInactive).FirstOrDefault(); public static T FindFirstObjectByType<T>() where T : class => FindObjectOfType<T>(); public static T FindAnyObjectByType<T>() where T : class => FindObjectOfType<T>(); public static T[] FindObjectsByType<T>(FindObjectsSortMode m = default) where T : class => FindObjectsOfType<T>();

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
    public static T CreateInstance<T>() where T : ScriptableObject, new() => new(); public static ScriptableObject CreateInstance(Type t) => (ScriptableObject)Activator.CreateInstance(t); }
public partial class Component : Object {
    public GameObject gameObject { get; internal set; } public Transform transform => gameObject?.transform; public override string name { get => gameObject?.name ?? ""; set { if (gameObject is not null) gameObject.name = value; } } public string tag { get => gameObject.tag; set => gameObject.tag = value; } public bool CompareTag(string t) => gameObject.tag == t;
    public T GetComponent<T>() => gameObject.GetComponent<T>(); public Component GetComponent(Type t) => gameObject.GetComponent(t); public bool TryGetComponent<T>(out T c) => gameObject.TryGetComponent(out c); public T[] GetComponents<T>() => gameObject.GetComponents<T>(); public T GetComponentInChildren<T>(bool inactive = false) => gameObject.GetComponentInChildren<T>(inactive); public T[] GetComponentsInChildren<T>(bool inactive = false) => gameObject.GetComponentsInChildren<T>(inactive); public T GetComponentInParent<T>() => GetComponentInParent<T>(false); /// Looks upward through switched off objects too.
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)] public T Above<T>() => gameObject.Above<T>(); public void SendMessage(string m, object v = null, SendMessageOptions o = default) => gameObject.SendMessage(m, v, o); public void BroadcastMessage(string m, object v = null, SendMessageOptions o = default) => gameObject.BroadcastMessage(m, v, o);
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

    public void SendMessageUpwards(string m, object v = null, SendMessageOptions o = SendMessageOptions.RequireReceiver)
    {
        gameObject.SendMessageUpwards(m, v, o);
    }

    public void GetComponents<T>(List<T> l)
    {
        gameObject.GetComponents(l);
    }

    public void GetComponentsInChildren<T>(List<T> l)
    {
        gameObject.GetComponentsInChildren(l);
    }

    public void GetComponentsInChildren<T>(bool inactive, List<T> l)
    {
        gameObject.GetComponentsInChildren(inactive, l);
    }

    public bool TryGetComponent(Type t, out Component c)
    {
        return gameObject.TryGetComponent(t, out c);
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
    public Transform transform { get; private set; } public Scene scene => owner;
    public GameObject() : this("GameObject") { } public GameObject(string name) : this(name, SceneManager.current) { } public GameObject(string name, params Type[] c) : this(name) { foreach (var t in c) AddComponent(t); }
    internal GameObject(string n, Scene s, Type transformType = null) { name = n; transform = transformType == null ? new Transform() : (Transform)Activator.CreateInstance(transformType); transform.gameObject = this; parts.Add(transform); if (s != null) { owner = s; s.roots.Add(this); } }
    [Obsolete("Use SetActive, activeSelf or activeInHierarchy")] public bool active_ { get => active; set => SetActive(value); } public bool activeSelf => active; public bool activeInHierarchy { get { for (var t = transform; t is not null; t = t.parentRaw) if (!t.gameObject.active) return false; return !destroyed && owner != null; } } public void SetActive(bool v) { if (active == v) return; active = v; RefreshTree(); UI.LayoutRebuilder.KidsChanged(transform.parentRaw); } internal bool ActiveRaw { set => active = value; }
    /// Swaps the plain transform for one with a size, as everything on a canvas has.
    internal RectTransform ToRect() { if (transform is RectTransform r) return r; var o = transform; r = new RectTransform { gameObject = this, parentRaw = o.parentRaw, fileId = o.fileId, prefabId = o.prefabId }; if (o.parentRaw is { } p) p.kids[p.kids.IndexOf(o)] = r; foreach (var k in o.kids) { r.kids.Add(k); k.parentRaw = r; } parts[0] = r; r.localPosition = o.localPosition; r.localEulerAngles = o.localEulerAngles; r.localScale = o.localScale; o.kids.Clear(); o.parentRaw = null; o.destroyed = true; transform = r; r.Loaded(); return r; }
    public Component AddComponent(Type t) { if (typeof(Transform).IsAssignableFrom(t)) return t == typeof(RectTransform) ? ToRect() : transform; if (!typeof(Component).IsAssignableFrom(t) || t.IsAbstract) { Debug.LogError("Can't add " + t?.Name + ": it is not a component"); return null; } if (t.IsDefined(typeof(DisallowMultipleComponent), true) && parts.Any(p => p.GetType() == t)) { Debug.LogWarning($"Can't add '{t.Name}' to {name} twice"); return null; } foreach (RequireComponent r in t.GetCustomAttributes(typeof(RequireComponent), true)) foreach (var q in r.types) if (!parts.Any(q.IsInstanceOfType)) AddComponent(q); var c = (Component)Activator.CreateInstance(t); c.gameObject = this; parts.Add(c); c.Added(); Runtime.CallReset(c); Refresh(); return c; } public T AddComponent<T>() where T : Component => (T)AddComponent(typeof(T));
    internal void Attach(Component c) { c.gameObject = this; parts.Add(c); }
    public T GetComponent<T>() { foreach (var c in parts) if (c is T t) return t; return default; } public Component GetComponent(Type t) => parts.Find(t.IsInstanceOfType); public Component GetComponent(string t) => parts.Find(c => c.GetType().Name == t); public bool TryGetComponent<T>(out T r) { foreach (var c in parts) if (c is T t) { r = t; return true; } r = default; return false; } public T[] GetComponents<T>() => parts.OfType<T>().ToArray();
    /// Switched on with everything above it. True for the parts of a prefab file too, which are never active in a scene.
    internal bool Switched { get { for (var t = transform; t is not null; t = t.parentRaw) if (!t.gameObject.active) return false; return !destroyed; } }
    public T GetComponentInChildren<T>(bool inactive = false) => !inactive && !Switched ? default : Below<T>(inactive); T Below<T>(bool inactive) { if (!inactive && !active) return default; foreach (var c in parts) if (c is T t) return t; foreach (var k in transform.kids) { var r = k.gameObject.Below<T>(inactive); if (r != null) return r; } return default; } public T[] GetComponentsInChildren<T>(bool inactive = false) { var l = new List<T>(); void Go(GameObject g) { if (!inactive && !g.active) return; foreach (var c in g.parts) if (c is T t) l.Add(t); foreach (var k in g.transform.kids) Go(k.gameObject); } if (inactive || Switched) Go(this); return l.ToArray(); } public T GetComponentInParent<T>() => GetComponentInParent<T>(false); [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)] public T Above<T>() { for (var t = transform; t is not null; t = t.parentRaw) foreach (var c in t.gameObject.parts) if (c is T r) return r; return default; }
    public bool CompareTag(string t) => tag == t; public void SendMessage(string m, object v = null, SendMessageOptions o = default) { foreach (var c in parts.ToArray()) if (c is MonoBehaviour b) Runtime.Send(b, m, v); } public void BroadcastMessage(string m, object v = null, SendMessageOptions o = default) { SendMessage(m, v, o); foreach (var k in transform.kids.ToArray()) k.gameObject.BroadcastMessage(m, v, o); }
    public static GameObject Find(string n) { if (n.Contains('/')) { var p = n.Trim('/').Split('/'); foreach (var g in SceneManager.All()) if (g.transform.parentRaw is null && g.name == p[0] && g.activeInHierarchy) { var t = p.Length == 1 ? g.transform : g.transform.Find(string.Join('/', p.Skip(1))); if (t != null) return t.gameObject; } return null; } return SceneManager.All().FirstOrDefault(g => g.name == n && g.activeInHierarchy); } public static GameObject FindWithTag(string t) => SceneManager.All().FirstOrDefault(g => g.tag == t && g.activeInHierarchy); public static GameObject FindGameObjectWithTag(string t) => FindWithTag(t); public static GameObject[] FindGameObjectsWithTag(string t) => SceneManager.All().Where(g => g.tag == t && g.activeInHierarchy).ToArray();
    public static GameObject CreatePrimitive(PrimitiveType t) { var g = new GameObject(t.ToString()); Primitive(g, t); return g; } /// Makes an object one of the basic shapes, with the collider that fits it.
    public static void Primitive(GameObject g, PrimitiveType t) { g.AddComponent<MeshFilter>().sharedMesh = Mesh.Builtin(t); g.AddComponent<MeshRenderer>().sharedMaterial = Material.Default; switch (t) { case PrimitiveType.Cube: g.AddComponent<BoxCollider>(); break; case PrimitiveType.Sphere: g.AddComponent<SphereCollider>(); break; case PrimitiveType.Capsule or PrimitiveType.Cylinder: g.AddComponent<CapsuleCollider>(); break; default: g.AddComponent<MeshCollider>().sharedMesh = Mesh.Builtin(t); break; } }
    public void MoveComponent(Component c, int by) { int i = parts.IndexOf(c), j = Mathf.Clamp(i + by, 1, parts.Count - 1); if (i < 1 || i == j) return; parts.RemoveAt(i); parts.Insert(j, c); } public Component[] GetComponents(Type t) => parts.Where(t.IsInstanceOfType).ToArray();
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

    public void GetComponents<T>(List<T> l)
    {
        l.Clear();
        foreach (Component part in parts)
        {
            if (part is T item)
            {
                l.Add(item);
            }
        }
    }

    public void GetComponentsInChildren<T>(List<T> l)
    {
        l.Clear();
        l.AddRange(GetComponentsInChildren<T>());
    }

    public void GetComponentsInChildren<T>(bool inactive, List<T> l)
    {
        l.Clear();
        l.AddRange(GetComponentsInChildren<T>(inactive));
    }

    public void SendMessageUpwards(string m, object v = null, SendMessageOptions o = SendMessageOptions.RequireReceiver)
    {
        Transform parentRaw = transform;
        while ((object)parentRaw != null)
        {
            parentRaw.gameObject.SendMessage(m, v, o);
            parentRaw = parentRaw.parentRaw;
        }
    }

    public void SendMessage(string m, SendMessageOptions o)
    {
        SendMessage(m, null, o);
    }

    public bool TryGetComponent(Type t, out Component c)
    {
        return (object)(c = GetComponent(t)) != null;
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
    public Transform parent { get => parentRaw; set => SetParent(value); } public Transform root { get { var t = this; while (t.parentRaw is not null) t = t.parentRaw; return t; } } public int childCount => kids.Count; public Transform GetChild(int i) => kids[i]; public IEnumerator GetEnumerator() => kids.ToArray().GetEnumerator();
    public void SetParent(Transform p, bool keepWorld = true) { if (p is not null && p.destroyed) p = null; if (ReferenceEquals(p, parentRaw)) return; if (p is not null && (ReferenceEquals(p, this) || p.IsChildOf(this))) { Debug.LogError("An object can't become a child of itself"); return; } Vector3 wp = default, ws = default; Quaternion wr = default; var box = Box; if (keepWorld) { wp = position; wr = rotation; ws = lossyScale; } var was0 = parentRaw; var sc = gameObject.owner; bool was = gameObject.activeInHierarchy; if (parentRaw is not null) parentRaw.kids.Remove(this); else sc?.roots.Remove(gameObject); parentRaw = p; if (p is not null) { p.kids.Add(this); SetScene(p.gameObject.owner); } else sc?.roots.Add(gameObject); dirty = false; Dirty(); if (keepWorld) { position = wp; rotation = wr; if (p is null) localScale = ws; else { var s = p.lossyScale; localScale = new(Div(ws.x, s.x), Div(ws.y, s.y), Div(ws.z, s.z)); } } if (was != gameObject.activeInHierarchy) gameObject.RefreshTree(); Reparented(keepWorld, box); Runtime.ParentChanged(gameObject); UI.LayoutRebuilder.KidsChanged(was0); UI.LayoutRebuilder.KidsChanged(p); } static float Div(float a, float b) => b == 0 ? 0 : a / b;
    internal void SetScene(Scene s) { gameObject.owner = s; foreach (var k in kids) k.SetScene(s); }
    public bool IsChildOf(Transform p) { for (var t = this; t is not null; t = t.parentRaw) if (ReferenceEquals(t, p)) return true; return false; } public void DetachChildren() { foreach (var k in kids.ToArray()) k.SetParent(null); }
    public Transform Find(string path) { var t = this; foreach (var n in path.Split('/')) { t = n == ".." ? t.parentRaw : t.kids.Find(k => k.name == n); if (t is null) return null; } return t; }
    public int GetSiblingIndex() => parentRaw is not null ? parentRaw.kids.IndexOf(this) : gameObject.owner?.roots.IndexOf(gameObject) ?? 0; public void SetSiblingIndex(int i) { if (parentRaw is not null) { parentRaw.kids.Remove(this); parentRaw.kids.Insert(Mathf.Clamp(i, 0, parentRaw.kids.Count), this); UI.LayoutRebuilder.KidsChanged(parentRaw); } else if (gameObject.owner is { } s) { s.roots.Remove(gameObject); s.roots.Insert(Mathf.Clamp(i, 0, s.roots.Count), gameObject); } } public void SetAsFirstSibling() => SetSiblingIndex(0); public void SetAsLastSibling() => SetSiblingIndex(int.MaxValue);
    public void Translate(Vector3 v, Space s = Space.Self) => position += s == Space.World ? v : rotation * v; public void Translate(float x, float y, float z, Space s = Space.Self) => Translate(new Vector3(x, y, z), s); public void Translate(Vector3 v, Transform rel) => position += rel == null ? v : rel.rotation * v; public void Rotate(Vector3 e, Space s = Space.Self) { var q = Quaternion.Euler(e); if (s == Space.Self) localRotation *= q; else rotation = q * rotation; } public void Rotate(float x, float y, float z, Space s = Space.Self) => Rotate(new Vector3(x, y, z), s); public void Rotate(Vector3 axis, float a, Space s = Space.Self) { var q = Quaternion.AngleAxis(a, axis); if (s == Space.Self) localRotation *= q; else rotation = q * rotation; } public void RotateAround(Vector3 p, Vector3 axis, float a) { var q = Quaternion.AngleAxis(a, axis); position = p + q * (position - p); rotation = q * rotation; } public void LookAt(Vector3 p) => LookAt(p, Vector3.up); public void LookAt(Vector3 p, Vector3 up) { var d = p - position; if (d.sqrMagnitude > 1E-12f) rotation = Quaternion.LookRotation(d, up); } public void LookAt(Transform t) => LookAt(t.position);
    public Vector3 TransformPoint(Vector3 p) => localToWorldMatrix.MultiplyPoint3x4(p); public Vector3 InverseTransformPoint(Vector3 p) => worldToLocalMatrix.MultiplyPoint3x4(p); public Vector3 TransformDirection(Vector3 d) => rotation * d; public Vector3 InverseTransformDirection(Vector3 d) => Quaternion.Inverse(rotation) * d; public Vector3 TransformVector(Vector3 v) => localToWorldMatrix.MultiplyVector(v); public Vector3 InverseTransformVector(Vector3 v) => worldToLocalMatrix.MultiplyVector(v);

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
public sealed class WaitForSeconds(float s) : YieldInstruction { internal readonly float s = s; } public sealed partial class WaitForSecondsRealtime : CustomYieldInstruction { readonly float s; float end = -1; public WaitForSecondsRealtime(float s) => this.s = s; public override bool keepWaiting { get { if (end < 0) end = Time.unscaledTime + s; return Time.unscaledTime < end; } } } public sealed class WaitForEndOfFrame : YieldInstruction { } public sealed class WaitForFixedUpdate : YieldInstruction { } public sealed class WaitUntil(Func<bool> f) : CustomYieldInstruction { public override bool keepWaiting => !f(); } public sealed class WaitWhile(Func<bool> f) : CustomYieldInstruction { public override bool keepWaiting => f(); }
public sealed class Coroutine : YieldInstruction { internal IEnumerator e; internal MonoBehaviour owner; internal string method; internal bool done; internal object wait; internal float until; internal Stack<IEnumerator> stack = new(); }
public partial class MonoBehaviour : Behaviour {
    internal bool awake, started; internal Action update, fixedUpdate, lateUpdate; internal ScriptInfo info; internal List<Coroutine> routines; internal List<(string m, float at, float every)> invokes;
    public Coroutine StartCoroutine(IEnumerator e) => Runtime.StartRoutine(this, e, null); public Coroutine StartCoroutine(string m, object v = null) { var mi = ScriptInfo.Find(GetType(), m); if (mi == null) { Debug.LogError($"Coroutine '{m}' couldn't be started"); return null; } return Runtime.StartRoutine(this, (IEnumerator)mi.Invoke(this, mi.GetParameters().Length == 0 ? null : [v]), m); } public void StopCoroutine(Coroutine c) { if (c != null) c.done = true; } public void StopCoroutine(string m) { if (routines != null) foreach (var c in routines) if (c.method == m) c.done = true; } public void StopCoroutine(IEnumerator e) { if (routines != null) foreach (var c in routines) if (ReferenceEquals(c.e, e)) c.done = true; } public void StopAllCoroutines() { if (routines != null) foreach (var c in routines) c.done = true; }
    public void Invoke(string m, float t) => (invokes ??= new()).Add((m, Time.time + t, 0)); public void InvokeRepeating(string m, float t, float every) => (invokes ??= new()).Add((m, Time.time + t, Mathf.Max(every, 0.00001f))); public void CancelInvoke() => invokes?.Clear(); public void CancelInvoke(string m) => invokes?.RemoveAll(i => i.m == m); public bool IsInvoking(string m) => invokes?.Any(i => i.m == m) ?? false; public static void print(object o) => Debug.Log(o);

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
