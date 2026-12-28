using System; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using System.Text.Json.Nodes;
namespace Star3D;
public enum AnimatorControllerParameterType { Float = 1, Int = 3, Bool = 4, Trigger = 9 } public enum AnimatorUpdateMode { Normal, AnimatePhysics, UnscaledTime } public enum AnimatorCullingMode { AlwaysAnimate, CullUpdateTransforms, CullCompletely } public enum AvatarIKGoal { LeftFoot, RightFoot, LeftHand, RightHand } public enum AvatarIKHint { LeftKnee, RightKnee, LeftElbow, RightElbow }
[Serializable] public sealed class AnimatorControllerParameter { public string name = "New Float"; public AnimatorControllerParameterType type = AnimatorControllerParameterType.Float; public float defaultFloat; public int defaultInt; public bool defaultBool; public int nameHash => Animator.StringToHash(name); }
/// The graph that decides which clips play: layers of states joined by transitions, driven by parameters.
public class RuntimeAnimatorController : Asset { public virtual AnimationClip[] animationClips => []; internal virtual AnimatorController Graph => null; internal virtual AnimationClip Swap(AnimationClip c) => c; }
/// Plays another controller with some clips replaced.
public sealed class AnimatorOverrideController : RuntimeAnimatorController { public RuntimeAnimatorController runtimeAnimatorController; public List<ClipSwap> swaps = new(); internal override AnimatorController Graph => runtimeAnimatorController?.Graph; internal override AnimationClip Swap(AnimationClip c) { foreach (var s in swaps) if (s.from == c && s.to != null) return s.to; return c; } public int overridesCount => Graph?.animationClips.Distinct().Count() ?? 0; public void GetOverrides(List<KeyValuePair<AnimationClip, AnimationClip>> overrides) { ArgumentNullException.ThrowIfNull(overrides); overrides.Clear(); if (Graph != null) foreach (var c in Graph.animationClips.Distinct()) overrides.Add(new(c, swaps.Find(s => s.from == c)?.to)); } public void ApplyOverrides(IList<KeyValuePair<AnimationClip, AnimationClip>> overrides) { ArgumentNullException.ThrowIfNull(overrides); foreach (var k in overrides) { if (k.Key == null) continue; swaps.RemoveAll(s => s.from == k.Key); if (k.Value != null) swaps.Add(new() { from = k.Key, to = k.Value }); } } public AnimationClip this[AnimationClip c] { get => swaps.Find(s => s.from == c)?.to; set => ApplyOverrides([new(c, value)]); } public AnimationClip this[string n] { get => swaps.Find(s => s.from != null && s.from.name == n)?.to; set { var o = Graph?.animationClips.FirstOrDefault(c => c.name == n); if (o == null) return; swaps.RemoveAll(s => s.from == o); swaps.Add(new() { from = o, to = value }); } } public override AnimationClip[] animationClips => Graph?.animationClips.Select(Swap).ToArray() ?? []; } [Serializable] public sealed class ClipSwap { public AnimationClip from, to; }
public partial class StateMachineBehaviour : ScriptableObject { public virtual void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) { } public virtual void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) { } public virtual void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) { } public virtual void OnStateMove(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) { } public virtual void OnStateIK(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) { } public virtual void OnStateMachineEnter(Animator animator, int stateMachinePathHash) { } public virtual void OnStateMachineExit(Animator animator, int stateMachinePathHash) { } }
public struct AnimatorStateInfo { internal string path, name, tg; public float normalizedTime { get; internal set; } public float length { get; internal set; } public float speed { get; internal set; } public float speedMultiplier { get; internal set; } public bool loop { get; internal set; } public readonly int shortNameHash => Animator.StringToHash(name); public readonly int fullPathHash => Animator.StringToHash(path); public readonly int tagHash => Animator.StringToHash(tg); public readonly bool IsName(string n) => n == name || n == path; public readonly bool IsTag(string tag) => tag == tg; } public struct AnimatorTransitionInfo { internal string path, full, user; public readonly int nameHash => Animator.StringToHash(path); public readonly int fullPathHash => Animator.StringToHash(full); public readonly int userNameHash => Animator.StringToHash(user); public readonly bool IsName(string name) => name == path || name == full; public readonly bool IsUserName(string name) => name == (user ?? ""); public DurationUnit durationUnit { get; internal set; } public float normalizedTime { get; internal set; } public float duration { get; internal set; } public bool anyState { get; internal set; } } public struct AnimatorClipInfo { public AnimationClip clip; public float weight; }
/// How a clip carries its character along: a smooth path taken out of the body's movement.
sealed class RootPath { static readonly System.Runtime.CompilerServices.ConditionalWeakTable<AnimationClip, RootPath> all = new(); Vector3[] p; float[] y; float len; public string bone; public static RootPath Of(AnimationClip c, string bone) { if (all.TryGetValue(c, out var r) && r.bone == bone && r.len == c.length) return r; all.Remove(c); r = new() { bone = bone, len = c.length }; var tp = c.tracks.Find(t => t.path == bone && t.kind == TrackKind.Position); var tr = c.tracks.Find(t => t.path == bone && t.kind == TrackKind.Rotation); int n = Math.Max(2, (int)(c.length * 30) + 1); r.p = new Vector3[n]; r.y = new float[n]; Span<float> f = stackalloc float[4]; int h = 0, g = 0; float last = 0; for (int i = 0; i < n; i++) { float t = c.length * i / (n - 1); if (tp != null) { tp.Sample(t, ref h, f); r.p[i] = new(f[0], 0, f[2]); } if (tr != null) { tr.Sample(t, ref g, f); var q = new Quaternion(f[0], f[1], f[2], f[3]) * Vector3.forward; float a = MathF.Atan2(q.x, q.z) * Mathf.Rad2Deg; r.y[i] = i == 0 ? a : last + Mathf.DeltaAngle(last, a); last = r.y[i]; } } if (c.loopTime) for (int i = 1; i < n - 1; i++) { float u = (float)i / (n - 1); r.p[i] = Vector3.Lerp(r.p[0], r.p[^1], u); r.y[i] = Mathf.Lerp(r.y[0], r.y[^1], u); } else { var p = (Vector3[])r.p.Clone(); var y = (float[])r.y.Clone(); for (int i = 1; i < n - 1; i++) { int w = Math.Min(6, Math.Min(i, n - 1 - i)); Vector3 s = default; float sy = 0; for (int k = -w; k <= w; k++) { s += p[i + k]; sy += y[i + k]; } r.p[i] = s / (2 * w + 1); r.y[i] = sy / (2 * w + 1); } } all.Add(c, r); return r; }
    public (Vector3 p, float y) At(float t) { float x = len > 0 ? Mathf.Clamp01(t / len) * (p.Length - 1) : 0; int i = Math.Min((int)x, p.Length - 2); return (Vector3.Lerp(p[i], p[i + 1], x - i), Mathf.Lerp(y[i], y[i + 1], x - i)); } public (Vector3 p, float y) First => (p[0], y[0]); public (Vector3 p, float y) Last => (p[^1], y[^1]); }
/// Plays a controller's graph on the objects below this one.
[DisallowMultipleComponent] public sealed partial class Animator : Behaviour {
    sealed class Play_ { public AnimatorState s; public AnimatorStateMachine m; public float t, prev; public List<StateMachineBehaviour> bh; } sealed class Run { public Play_ now, next; public AnimatorStateTransition by; public float done, dur; public bool any; public PoseShot from; public float weight = 1; public int machine; }
    RuntimeAnimatorController ctl; Avatar av; BonePose pose; Run[] runs = []; readonly Dictionary<string, Val> vals = new(); sealed class Val { public AnimatorControllerParameterType type; public float f; public bool on; } static readonly Dictionary<int, string> names = new(); internal static readonly List<Animator> all = new(); bool begun; AnimatorController G => ctl?.Graph;
    [Show] public RuntimeAnimatorController runtimeAnimatorController { get => ctl; set { ctl = value; begun = false; } } [Show] public Avatar avatar { get => av; set { av = value; pose = null; begun = false; } } [Show] public bool applyRootMotion { get; set; } [Show] public AnimatorUpdateMode updateMode { get; set; } [Show] public AnimatorCullingMode cullingMode { get; set; } public float speed { get; set; } = 1; public bool isHuman => av is { isHuman: true }; public float humanScale => av?.humanScale ?? 1; public bool keepAnimatorStateOnDisable { get; set; } public bool hasRootMotion => applyRootMotion; public Vector3 deltaPosition { get; private set; } public Quaternion deltaRotation { get; private set; } = Quaternion.identity; public Vector3 velocity { get; private set; } public Vector3 angularVelocity { get; private set; } public Vector3 rootPosition { get => transform.position; set => transform.position = value; } public Quaternion rootRotation { get => transform.rotation; set => transform.rotation = value; } public bool isInitialized => begun; public bool fireEvents { get; set; } = true;
    public static int StringToHash(string name) { uint c = 0xffffffff; foreach (var b in System.Text.Encoding.UTF8.GetBytes(name ?? "")) { c ^= b; for (int i = 0; i < 8; i++) c = (c & 1) != 0 ? c >> 1 ^ 0xEDB88320 : c >> 1; } int h = (int)~c; lock (names) names[h] = name; return h; } public bool logWarnings { get; set; } = true; void Warn(string m, Object o) { if (logWarnings) Debug.LogWarning(m, o); } static string N(int h) { lock (names) return names.GetValueOrDefault(h); }
    internal override void Enter() => all.Add(this); internal override void Leave() { all.Remove(this); if (!keepAnimatorStateOnDisable) begun = false; } internal override void Changed() => begun = false; public void Rebind() { pose?.Rest(); pose?.Write(); pose = null; begun = false; Begin(); }
    void Begin() { begun = true; pose ??= new BonePose(transform, av is { isHuman: true } ? av : null); var g = G; var old = vals.ToDictionary(k => k.Key, k => k.Value); vals.Clear(); runs = []; if (g == null) return; foreach (var p in g.values) { StringToHash(p.name); vals[p.name] = old.TryGetValue(p.name, out var o) && o.type == p.type ? o : new() { type = p.type, f = p.type switch { AnimatorControllerParameterType.Float => p.defaultFloat, AnimatorControllerParameterType.Int => p.defaultInt, _ => p.defaultBool ? 1 : 0 } }; } runs = g.floors.Select((l, i) => new Run { weight = i == 0 ? 1 : l.weight }).ToArray(); for (int i = 0; i < runs.Length; i++) { if (g.floors[i].synced >= 0) continue; var m = g.floors[i].machines.FirstOrDefault(); if (m == null) continue; var s = EntryOf(i, m); if (s.s != null) runs[i].now = Open(i, s.s, s.m, 0); } }
    // parameters
    Val V(string n, AnimatorControllerParameterType t) { if (!begun) Begin(); if (n != null && vals.TryGetValue(n, out var v)) { if (v.type != t && !(t == AnimatorControllerParameterType.Bool && v.type == AnimatorControllerParameterType.Trigger)) Warn($"Animator parameter '{n}' is not of type {t}", this); return v; } if (ctl != null) Warn($"Parameter '{n}' does not exist in {ctl.name}", this); return new(); }
    public void SetFloat(string name, float value) => V(name, AnimatorControllerParameterType.Float).f = value; public void SetFloat(string name, float value, float dampTime, float deltaTime) { var x = V(name, AnimatorControllerParameterType.Float); x.f = dampTime <= 0 ? value : Mathf.Lerp(x.f, value, 1 - MathF.Exp(-deltaTime * 4.6f / dampTime)); } public float GetFloat(string name) => V(name, AnimatorControllerParameterType.Float).f; public void SetInteger(string name, int value) => V(name, AnimatorControllerParameterType.Int).f = value; public int GetInteger(string name) => (int)V(name, AnimatorControllerParameterType.Int).f; public void SetBool(string name, bool value) => V(name, AnimatorControllerParameterType.Bool).f = value ? 1 : 0; public bool GetBool(string name) => V(name, AnimatorControllerParameterType.Bool).f != 0; public void SetTrigger(string name) => V(name, AnimatorControllerParameterType.Trigger).f = 1; public void ResetTrigger(string name) => V(name, AnimatorControllerParameterType.Trigger).f = 0;
    public void SetFloat(int id, float value) => SetFloat(N(id), value); public void SetFloat(int id, float value, float dampTime, float deltaTime) => SetFloat(N(id), value, dampTime, deltaTime); public float GetFloat(int id) => GetFloat(N(id)); public void SetInteger(int id, int value) => SetInteger(N(id), value); public int GetInteger(int id) => GetInteger(N(id)); public void SetBool(int id, bool value) => SetBool(N(id), value); public bool GetBool(int id) => GetBool(N(id)); public void SetTrigger(int id) => SetTrigger(N(id)); public void ResetTrigger(int id) => ResetTrigger(N(id)); public AnimatorControllerParameter[] parameters => G?.values.ToArray() ?? []; public int parameterCount => G?.values.Count ?? 0; float F(string n, float d) => !string.IsNullOrEmpty(n) && vals.TryGetValue(n, out var v) ? v.f : d;
    // layers and states
    public int layerCount => G?.floors.Count ?? 0; public string GetLayerName(int layerIndex) => G.floors[layerIndex].name; public int GetLayerIndex(string layerName) => G?.floors.FindIndex(l => l.name == layerName) ?? -1; public float GetLayerWeight(int layerIndex) { if (!begun) Begin(); return layerIndex < runs.Length ? runs[layerIndex].weight : 0; } public void SetLayerWeight(int layerIndex, float w) { if (!begun) Begin(); if (layerIndex > 0 && layerIndex < runs.Length) runs[layerIndex].weight = Mathf.Clamp01(w); }
    string PathOf(int layer, AnimatorStateMachine m, AnimatorState s) { var l = G.floors[layer]; var p = s.name; for (var x = m; x != null && x != l.machines[0]; x = l.machines.Find(y => y.id == x.parent)) p = x.name + "." + p; return l.name + "." + p; } AnimatorStateInfo Info(int layer, Play_ p) { if (p == null) return default; float len = Length(p.s); return new() { name = p.s.name, tg = p.s.tag, path = PathOf(layer, p.m, p.s), normalizedTime = p.t, length = len, speed = p.s.speed, speedMultiplier = F(p.s.speedParameter, 1), loop = Loops(p.s) }; }
    public AnimatorStateInfo GetCurrentAnimatorStateInfo(int layerIndex) { if (!begun) Begin(); return layerIndex < runs.Length ? Info(layerIndex, runs[layerIndex].now) : default; } public AnimatorStateInfo GetNextAnimatorStateInfo(int layerIndex) => layerIndex < runs.Length ? Info(layerIndex, runs[layerIndex].next) : default; public bool IsInTransition(int layerIndex) => layerIndex < runs.Length && runs[layerIndex].next != null; public AnimatorTransitionInfo GetAnimatorTransitionInfo(int layerIndex) => layerIndex < runs.Length && runs[layerIndex].next != null ? Passing(layerIndex) : default; public AnimatorClipInfo[] GetCurrentAnimatorClipInfo(int layerIndex) { if (layerIndex >= runs.Length || runs[layerIndex].now == null) return []; var o = new List<Leaf>(); Leaves(runs[layerIndex].now.s, o); return o.Select(x => new AnimatorClipInfo { clip = x.c, weight = x.w }).ToArray(); }
    (AnimatorState s, AnimatorStateMachine m) FindState(int layer, string n) { var g = G; if (g == null) return default; foreach (var m in g.floors[layer].machines) foreach (var s in m.nodes) if (s.name == n || PathOf(layer, m, s) == n) return (s, m); return default; } public bool HasState(int layerIndex, int stateID) => FindState(layerIndex, N(stateID)).s != null;
    public void Play(string stateName, int layer = -1, float normalizedTime = float.NegativeInfinity) { if (!begun) Begin(); for (int l = layer < 0 ? 0 : layer; l < runs.Length; l++) { var (s, m) = FindState(l, stateName); if (s != null) { var r = runs[l]; if (r.now?.s == s && float.IsNegativeInfinity(normalizedTime)) return; Close(l, r.now); Close(l, r.next); r.next = null; r.from = null; r.now = Open(l, s, m, float.IsNegativeInfinity(normalizedTime) ? 0 : normalizedTime, r.now?.m); return; } if (layer >= 0) break; } Warn($"Animator state '{stateName}' was not found", this); } public void Play(int stateNameHash, int layer = -1, float normalizedTime = float.NegativeInfinity) => Play(N(stateNameHash) ?? "", layer, normalizedTime);
    public void CrossFade(string stateName, float normalizedTransitionDuration, int layer = -1, float normalizedTimeOffset = 0) => Fade(stateName, normalizedTransitionDuration, layer, normalizedTimeOffset, false); public void CrossFade(int stateHashName, float normalizedTransitionDuration, int layer = -1, float normalizedTimeOffset = 0) => Fade(N(stateHashName) ?? "", normalizedTransitionDuration, layer, normalizedTimeOffset, false); public void CrossFadeInFixedTime(string stateName, float fixedTransitionDuration, int layer = -1, float fixedTimeOffset = 0) => Fade(stateName, fixedTransitionDuration, layer, fixedTimeOffset, true); public void CrossFadeInFixedTime(int stateHashName, float fixedTransitionDuration, int layer = -1, float fixedTimeOffset = 0) => Fade(N(stateHashName) ?? "", fixedTransitionDuration, layer, fixedTimeOffset, true); void Fade(string n, float d, int layer, float t, bool secs) { if (!begun) Begin(); for (int l = layer < 0 ? 0 : layer; l < runs.Length; l++) { var (s, m) = FindState(l, n); if (s != null) { Move(l, s, m, new() { duration = d, fixedDuration = secs, offset = t }, false); return; } if (layer >= 0) break; } Warn($"Animator state '{n}' was not found", this); }
    public T GetBehaviour<T>() where T : StateMachineBehaviour => GetBehaviours<T>().FirstOrDefault(); public T[] GetBehaviours<T>() where T : StateMachineBehaviour => made.Values.SelectMany(x => x).OfType<T>().ToArray(); readonly Dictionary<AnimatorState, List<StateMachineBehaviour>> made = new();
    Play_ Open(int l, AnimatorState s, AnimatorStateMachine m, float t, AnimatorStateMachine from = null) { var b = Made(s, m); Groups(l, from, m); var p = new Play_ { s = s, m = m, t = t, prev = t, bh = b }; if (Runtime.isPlaying) foreach (var x in b) Runtime.Try(this, () => x.OnStateEnter(this, Info(l, p), l)); return p; } void Close(int l, Play_ p) { if (p != null && Runtime.isPlaying) foreach (var x in p.bh) Runtime.Try(this, () => x.OnStateExit(this, Info(l, p), l)); }
    // clips under a state
    struct Leaf { public AnimationClip c; public float w, scale, offset; public bool mirror; } void Leaves(AnimatorState s, List<Leaf> o) { if (s.tree != 0) Tree(s.tree, 1, 1, false, o, 0); else if (ctl.Swap(s.clip) is { } c && c != null) o.Add(new() { c = c, w = 1, scale = 1 }); }
    void Tree(int id, float w, float ts, bool mir, List<Leaf> o, int deep) { var t = G.Tree(id); if (t == null || t.kids.Count == 0 || deep > 8) return; Span<float> k = stackalloc float[Math.Min(64, t.kids.Count)]; Weights(t, k); for (int i = 0; i < k.Length; i++) { if (k[i] <= 1e-4f) continue; var c = t.kids[i]; if (c.tree != 0) Tree(c.tree, w * k[i], ts * c.timeScale, mir ^ c.mirror, o, deep + 1); else if (ctl.Swap(c.clip) is { } q && q != null) o.Add(new() { c = q, w = w * k[i], scale = ts * c.timeScale, offset = c.cycleOffset, mirror = mir ^ c.mirror }); } }
    void Weights(BlendData t, Span<float> w) { var ch = t.kids; int n = w.Length; w.Clear(); if (t.type == BlendTreeType.Direct) { for (int i = 0; i < n; i++) w[i] = Mathf.Max(0, F(ch[i].directParameter, 0)); return; } if (n == 1) { w[0] = 1; return; } float x = F(t.parameter, 0), y = F(t.parameterY, 0); if (t.type == BlendTreeType.Simple1D) { int lo = -1, hi = -1; for (int i = 0; i < n; i++) { float h = ch[i].threshold; if (h <= x && (lo < 0 || h > ch[lo].threshold)) lo = i; if (h >= x && (hi < 0 || h < ch[hi].threshold)) hi = i; } if (lo < 0) w[hi] = 1; else if (hi < 0 || lo == hi) w[lo] = 1; else { float u = (x - ch[lo].threshold) / Mathf.Max(1e-6f, ch[hi].threshold - ch[lo].threshold); w[lo] = 1 - u; w[hi] = u; } return; }
        var p = new Vector2(x, y); float sum = 0; if (t.type == BlendTreeType.SimpleDirectional2D) { int c0 = -1; for (int i = 0; i < n; i++) if (ch[i].position.sqrMagnitude < 1e-8f) c0 = i; if (p.sqrMagnitude < 1e-8f) { if (c0 >= 0) w[c0] = 1; else for (int i = 0; i < n; i++) w[i] = 1f / n; return; } int a = -1, b = -1; float da = float.MaxValue, db = float.MaxValue; float pa = MathF.Atan2(p.x, p.y); for (int i = 0; i < n; i++) { if (i == c0) continue; var q = ch[i].position; float d = Mathf.Repeat(MathF.Atan2(q.x, q.y) - pa, 2 * MathF.PI); if (d < da) { da = d; a = i; } float e = Mathf.Repeat(pa - MathF.Atan2(q.x, q.y), 2 * MathF.PI); if (e < db) { db = e; b = i; } } if (a < 0) { w[Math.Max(0, c0)] = 1; return; } if (a == b || da < 1e-5f || db < 1e-5f) { int o = da < db ? a : b; float l = Mathf.Clamp01(p.magnitude / Mathf.Max(1e-6f, ch[o].position.magnitude)); w[o] = l; if (c0 >= 0) w[c0] = 1 - l; else w[o] = 1; return; } Vector2 A = ch[a].position, B = ch[b].position; float det = A.x * B.y - A.y * B.x; if (MathF.Abs(det) < 1e-8f) { float u = db / (da + db); w[a] = u; w[b] = 1 - u; return; } float wa = Mathf.Max(0, (p.x * B.y - p.y * B.x) / det), wb = Mathf.Max(0, (A.x * p.y - A.y * p.x) / det); sum = wa + wb; if (sum > 1 || c0 < 0) { wa /= sum; wb /= sum; } w[a] = wa; w[b] = wb; if (c0 >= 0) w[c0] = 1 - wa - wb; return; }
        // gradient bands: every clip gives way in proportion to how far the point has moved towards the others
        bool polar = t.type == BlendTreeType.FreeformDirectional2D; for (int i = 0; i < n; i++) { var pi = ch[i].position; float v = 1; for (int j = 0; j < n; j++) { if (i == j) continue; var pj = ch[j].position; float h; if (!polar) { var d = pj - pi; h = 1 - Vector2.Dot(p - pi, d) / Mathf.Max(1e-8f, d.sqrMagnitude); } else { float mi = pi.magnitude, mj = pj.magnitude, m = p.magnitude, av2 = Mathf.Max(1e-6f, (mi + mj) * .5f); float An(Vector2 u, Vector2 k) => u.sqrMagnitude < 1e-10f || k.sqrMagnitude < 1e-10f ? 0 : MathF.Atan2(u.x * k.y - u.y * k.x, Vector2.Dot(u, k)); var ij = new Vector2((mj - mi) / av2, An(pi, pj) * 2); var ip = new Vector2((m - mi) / av2, An(pi, p) * 2); h = 1 - Vector2.Dot(ip, ij) / Mathf.Max(1e-8f, ij.sqrMagnitude); } v = Mathf.Min(v, h); } w[i] = Mathf.Max(0, v); sum += w[i]; } if (sum > 0) for (int i = 0; i < n; i++) w[i] /= sum; else w[0] = 1; }
    readonly List<Leaf> buf = new(); float Length(AnimatorState s) { buf.Clear(); Leaves(s, buf); float l = 0, w = 0; foreach (var x in buf) { l += x.c.length / Mathf.Max(1e-3f, MathF.Abs(x.scale)) * x.w; w += x.w; } return w > 0 ? Mathf.Max(1e-3f, l / w) : 1; } bool Loops(AnimatorState s) { buf.Clear(); Leaves(s, buf); return buf.Count > 0 && buf[0].c.loopTime; }
    // graph
    (AnimatorState s, AnimatorStateMachine m) EntryOf(int layer, AnimatorStateMachine m, int deep = 0) { if (deep > 16) return default; foreach (var t in m.entry) if (!t.mute && t.tests.Count > 0 && Met(t)) { Use(t); return Target(layer, m, t.target, deep + 1); } if (m.first != 0) return Target(layer, m, m.first, deep + 1); return m.nodes.Count > 0 ? (m.nodes[0], m) : default; } (AnimatorState s, AnimatorStateMachine m) Target(int layer, AnimatorStateMachine from, int id, int deep = 0) { var l = G.floors[layer]; if (id == 0) { var up = l.machines.Find(x => x.id == from.parent && x != from); return up == null ? EntryOf(layer, l.machines[0], deep + 1) : EntryOf(layer, up, deep + 1); } foreach (var m in l.machines) { if (m.id == id) return EntryOf(layer, m, deep + 1); var s = m.nodes.Find(x => x.id == id); if (s != null) return (s, m); } return default; }
    bool Met(AnimatorStateTransition t) { foreach (var c in t.tests) { if (!vals.TryGetValue(c.parameter, out var v)) return false; bool ok = c.mode switch { AnimatorConditionMode.If => v.f != 0, AnimatorConditionMode.IfNot => v.f == 0, AnimatorConditionMode.Greater => v.f > c.threshold, AnimatorConditionMode.Less => v.f < c.threshold, AnimatorConditionMode.Equals => (int)v.f == (int)c.threshold, _ => (int)v.f != (int)c.threshold }; if (!ok) return false; } return true; } void Use(AnimatorStateTransition t) { foreach (var c in t.tests) if (vals.TryGetValue(c.parameter, out var v) && v.type == AnimatorControllerParameterType.Trigger) v.f = 0; }
    bool Ready(AnimatorStateTransition t, Play_ p, bool solo) { if (t.mute || solo && !t.solo || t.tests.Count == 0 && !t.hasExitTime) return false; if (t.hasExitTime) { float a = p.prev, b = p.t, e = t.exitTime; bool hit = e < 1 && Loops(p.s) ? MathF.Floor(b - e) > MathF.Floor(a - e) || a == 0 && b >= e && MathF.Floor(b - e) >= 0 && a <= e : b >= e; if (!hit) return false; } return Met(t); }
    void Move(int l, AnimatorState s, AnimatorStateMachine m, AnimatorStateTransition t, bool any) { var r = runs[l]; Use(t); float d = t.fixedDuration ? t.duration : t.duration * (r.now != null ? Length(r.now.s) : 1); if (r.next != null) { r.from = shots[l]; Close(l, r.now); r.now = r.next; r.next = null; } else r.from = null; if (d <= 1e-5f || r.now == null) { Close(l, r.now); r.from = null; r.now = Open(l, s, m, t.offset, r.now?.m); return; } r.next = Open(l, s, m, t.offset, r.now.m); r.by = t; r.done = 0; r.dur = d; r.any = any; }
    PoseShot[] shots = []; PoseShot halfway; void Think(int l, float dt) { var r = runs[l]; if (r.now == null) return; var g = G.floors[l]; bool Try(Play_ p, bool mid) { if (p == null) return false; for (var m = p.m; m != null; m = g.machines.Find(x => x.id == m.parent && x != m)) foreach (var t in m.any) { if (t.mute || t.tests.Count == 0 && !t.hasExitTime) continue; var (s, sm) = Peek(l, m, t.target); if (s == null || !t.canTransitionToSelf && (s == p.s || r.next?.s == s) || mid && r.next?.s == s) continue; if (Ready(t, p, false)) { (s, sm) = Target(l, m, t.target); if (s == null) continue; Move(l, s, sm, t, true); return true; } } bool solo = p.s.arrows.Any(t => t.solo && !t.mute); foreach (var t in p.s.arrows) { if (mid && t == r.by) { if (r.by.orderedInterruption && p == r.now) break; continue; } if (!Ready(t, p, solo)) continue; var (s, sm) = Target(l, p.m, t.target); if (s == null) continue; Move(l, s, sm, t, false); return true; } return false; }
        if (r.next == null) Try(r.now, false); else { var i = r.by.interruption; bool src = i is TransitionInterruptionSource.Source or TransitionInterruptionSource.SourceThenDestination or TransitionInterruptionSource.DestinationThenSource, dst = i is TransitionInterruptionSource.Destination or TransitionInterruptionSource.SourceThenDestination or TransitionInterruptionSource.DestinationThenSource; if (i == TransitionInterruptionSource.DestinationThenSource) { if (!(dst && Try(r.next, true)) && src) Try(r.now, true); } else if (!(src && Try(r.now, true)) && dst) Try(r.next, true); } } (AnimatorState, AnimatorStateMachine) Peek(int l, AnimatorStateMachine from, int id) { foreach (var m in G.floors[l].machines) { var s = m.nodes.Find(x => x.id == id); if (s != null) return (s, m); } var x = G.floors[l].machines.Find(m => m.id == id); return x != null ? (x.nodes.Find(s => s.id == x.first) ?? x.nodes.FirstOrDefault(), x) : default; }
    float Rate(AnimatorState s) => s.speed * F(s.speedParameter, 1) * speed; void Step(Play_ p, float dt) { if (p == null) return; p.prev = p.t; if (!string.IsNullOrEmpty(p.s.timeParameter)) p.t = F(p.s.timeParameter, 0); else p.t += dt * Rate(p.s) / Length(p.s); }
    public void Update(float deltaTime)
{
    if (!(gameObject == null) && !Taped(deltaTime))
    {
        if (pose != null && pose.Lost)
        {
            pose = null;
        }
        if (!begun || pose == null)
        {
            Begin();
        }
        if (!(G == null))
        {
            Advance(deltaTime);
        }
    }
}
    Vector3 dPos; float dYaw; internal void Advance(float dt)
{
    if (shots.Length != runs.Length)
    {
        shots = new PoseShot[runs.Length];
    }
    dPos = default;
    dYaw = 0f;
    sums.Clear();
    pose.Rest();
    AnimatorController g = G;
    for (int i = 0; i < runs.Length; i++)
    {
        Run run = runs[i];
        AnimatorControllerLayer animatorControllerLayer = g.floors[i];
        if (animatorControllerLayer.synced >= 0)
        {
            Synced(i, animatorControllerLayer, run);
            continue;
        }
        Step(run.now, dt);
        if (run.next != null)
        {
            Step(run.next, dt);
            run.done += dt / run.dur;
            if (run.done >= 1f)
            {
                Close(i, run.now);
                run.now = run.next;
                run.next = null;
                run.from = null;
            }
        }
        Think(i, dt);
        if (run.now != null)
        {
            Layer(i, animatorControllerLayer, run);
        }
    }
    pose.Body();
    pose.Write();
    if (sums.Count > 0)
    {
        Curves();
    }
    if (Runtime.isPlaying)
    {
        Root(dt);
        Match(dt);
        Callbacks();
        Ik();
        Tape(dt);
    }
}
    Func<int, bool> Allow(AvatarMask m) { if (m == null || m.Free) return null; var set = m.paths.Select(pose.IndexOf).ToHashSet(); return set.Contains; } Func<int, bool> BodyAllow(AvatarMask m) => m == null || pose.rig == null ? null : i => m.Allows(pose.rig.bones[i]);
    void Synced(int l, AnimatorControllerLayer ly, Run r) { var o = runs[ly.synced]; if (o.now == null) return; var st = ly.machines.SelectMany(m => m.nodes).FirstOrDefault(s => s.id == o.now.s.id); if (st == null) return; Mix(new() { s = st, t = o.now.t, prev = o.now.prev, m = o.now.m, bh = [] }, r.weight, ly, l, false); }
    void Layer(int l, AnimatorControllerLayer ly, Run r) { if (l > 0 && r.weight <= 0) return; if (l == 0) { if (r.next == null) Mix(r.now, 1, ly, l, true); else { if (r.from != null) { pose.Rest(); pose.Blend(r.from, 0); } else Mix(r.now, 1, ly, l, true, 1 - r.done); var shot = halfway = pose.Shot(halfway); var keep = (dPos, dYaw); pose.Rest(); Mix(r.next, 1, ly, l, true, Mathf.Clamp01(r.done)); pose.Blend(shot, Mathf.Clamp01(r.done)); } shots[0] = pose.Shot(ReferenceEquals(shots[0], r.from) ? null : shots[0]); return; }
        float a = r.next != null ? Mathf.Clamp01(r.done) : 0; if (ly.blending == AnimatorLayerBlendingMode.Additive) { Mix(r.now, r.weight * (1 - a), ly, l, false); if (r.next != null) Mix(r.next, r.weight * a, ly, l, false); return; } if (r.next == null) { Mix(r.now, r.weight * Has(r.now), ly, l, false); return; } float wn = Has(r.now) * (1 - a), wx = Has(r.next) * a; if (wn > 0) Mix(r.now, r.weight * (wx > 0 ? 1 : wn), ly, l, false); if (wx > 0) Mix(r.next, r.weight * (wn > 0 ? a : wx), ly, l, false); } float Has(Play_ p) { buf.Clear(); Leaves(p.s, buf); return buf.Count > 0 ? 1 : 0; }
    static float Wrap(AnimationClip c, float n) => c.loopTime ? n - MathF.Floor(n) : Mathf.Clamp01(n);
    private void Mix(Play_ p, float w, AnimatorControllerLayer ly, int l, bool root, float share = 1f)
{
    List<Leaf> list = new List<Leaf>();
    Leaves(p.s, list);
    if (list.Count == 0)
    {
        return;
    }
    Func<int, bool> allow = Allow(ly.mask);
    Func<int, bool> bodyAllow = BodyAllow(ly.mask);
    bool flag = ly.blending == AnimatorLayerBlendingMode.Additive && l > 0;
    bool flag2 = p.s.mirror ^ (F(p.s.mirrorParameter, 0f) != 0f);
    float num = 0f;
    float num2 = list.Sum((Leaf x) => x.w);
    float num3 = p.s.cycleOffset + F(p.s.offsetParameter, 0f);
    foreach (Leaf item in list)
    {
        float num4 = p.t * (float)MathF.Sign((item.scale == 0f) ? 1f : item.scale) + num3 + item.offset + item.c.cycleOffset;
        float num5 = Wrap(item.c, num4) * item.c.length;
        num += item.w;
        float num6;
        if (flag)
        {
            num6 = item.w * w;
        }
        else
        {
            num6 = ((w >= 1f) ? (item.w / num) : (item.w / num * ((num == item.w) ? w : 1f)));
        }
        bool flag3 = flag2 ^ item.mirror;
        pose.Apply(item.c, num5, num6, allow, flag, rootMotion: false, bodyAllow, flag3);
        foreach (ClipCurve curf in item.c.curves)
        {
            sums[curf.name] = sums.GetValueOrDefault(curf.name) + curf.curve.Evaluate((item.c.length > 0f) ? (num5 / item.c.length) : 0f) * item.w / num2 * w * (root ? share : 1f);
        }
        if (root)
        {
            Travel(item.c, p.prev + num4 - p.t, num4, item.w / num2 * share, flag3 ^ item.c.mirror, num6);
        }
        evPlay = p; evLayer = l; Events(item.c, p.prev + num4 - p.t, num4, item.w / num2 * w);
    }
}
    // root motion: what the clip's own path covers since last time, taken out of the pose and given to the object
    readonly List<(AnimationClip, float, float)> _ = new(); void Travel(AnimationClip c, float a, float b, float w, bool mir, float k) { string bone = c.human ? "#Hips" : string.IsNullOrEmpty(av?.root) ? null : av.root; if (bone == null || c.lockXZ && c.lockRotation) return; c = c.For(av); c.body?.All(); var rp = RootPath.Of(c, bone); if (c.length <= 0) return; var (p0, y0) = rp.First; var (p1, y1) = rp.Last; (Vector3 p, float y) Total(float n) { (Vector3, float) Off(Vector3 p, float y) => (p - (c.lockRotation ? p0 : Quaternion.Euler(0, y - y0, 0) * p0), y); if (!c.loopTime) { var (q0, qy) = rp.At(Mathf.Clamp01(n) * c.length); return Off(q0, qy); } float f = MathF.Floor(n); var (p, y) = rp.At((n - f) * c.length); Quaternion turn = Quaternion.identity; Vector3 at = default; float ty = 0; int m = (int)Mathf.Clamp(f, -4, 4); if (f != 0) { for (int i = 0; i < Math.Abs(m); i++) { int sg = Math.Sign(m); if (sg > 0) { at += turn * (p1 - p0); ty += y1 - y0; turn = Quaternion.Euler(0, ty, 0); } else { ty -= y1 - y0; turn = Quaternion.Euler(0, ty, 0); at -= turn * (p1 - p0); } } } return Off(p0 + at + turn * (p - p0), y + ty); }
        float shift = MathF.Floor(a); if (c.loopTime) { a -= shift; b -= shift; } var A = Total(a); var B = Total(b); float dy = c.lockRotation ? 0 : B.y - A.y; var dp = c.lockXZ ? default : Quaternion.Euler(0, -(A.y - y0) * (c.lockRotation ? 0 : 1), 0) * (B.p - A.p); float sc = c.human ? av.humanScale : 1; if (mir) { dp.x = -dp.x; dy = -dy; } dPos += dp * sc * w; dYaw += dy * w; var now = rp.At(Wrap(c, b) * c.length); var move = c.lockXZ ? default : now.p - p0; float yaw = c.lockRotation ? 0 : now.y - y0; if (mir) { move.x = -move.x; yaw = -yaw; } pose.TakeRoot(c.human ? -1 : pose.IndexOf(bone), move * k, yaw * k); }
    void Root(float dt) { var q = Quaternion.Euler(0, dYaw, 0); deltaPosition = transform.rotation * Vector3.Scale(dPos, transform.lossyScale); deltaRotation = q; velocity = dt > 0 ? deltaPosition / dt : default; angularVelocity = dt > 0 ? new(0, dYaw * Mathf.Deg2Rad / dt, 0) : default; bool own = false; foreach (var c in gameObject.parts) if (c is MonoBehaviour { awake: true } m && ScriptInfo.Of(m.GetType()).methods.ContainsKey("OnAnimatorMove")) { own = true; Runtime.Send(m, "OnAnimatorMove", null); } if (!applyRootMotion || own) return; if (GetComponent<CharacterController>() is { enabled: true } cc && cc != null) cc.Move(deltaPosition); else if (GetComponent<Rigidbody>() is { } rb && rb != null) { rb.MovePosition(rb.position + deltaPosition); rb.MoveRotation(rb.rotation * q); return; } else transform.position += deltaPosition; transform.rotation *= q; }
    void Callbacks() { for (int l = 0; l < runs.Length; l++) foreach (var p in new[] { runs[l].now, runs[l].next }) if (p is { bh.Count: > 0 }) foreach (var x in p.bh.ToArray()) { int k = l; Runtime.Try(this, () => { x.OnStateUpdate(this, Info(k, p), k); x.OnStateMove(this, Info(k, p), k); }); } }
    void Events(AnimationClip c, float a, float b, float w) { if (!Runtime.isPlaying || !fireEvents || c.events.Length == 0 || w < .01f || a == b || c.length <= 0) return; foreach (var e in c.events) { float t = e.time / c.length; bool hit = c.loopTime ? MathF.Floor(b - t) > MathF.Floor(a - t) || a == 0 && t == 0 : (a < t || a == 0 && t == 0) && b >= t && a < 1; if (hit) Fire(gameObject, e, null, this, evLayer, evPlay, w, c); } } int evLayer; Play_ evPlay;
    internal static void Fire(GameObject g, AnimationEvent e, AnimationState by) => Fire(g, e, by, null); internal static void Fire(GameObject g, AnimationEvent e) => Fire(g, e, null, null); static void Fire(GameObject g, AnimationEvent e, AnimationState by, Animator an, int layer = 0, Play_ at = null, float w = 0, AnimationClip clip = null) { e.animationState = by; e.isFiredByAnimator = an != null; if (an != null) { e.animatorStateInfo = an.Info(layer, at); e.animatorClipInfo = new() { clip = clip, weight = w }; } bool any = false; foreach (var c in g.parts.ToArray()) if (c is MonoBehaviour { awake: true } m && ScriptInfo.Of(m.GetType()).methods.TryGetValue(e.functionName, out var mi)) { any = true; var ps = mi.GetParameters(); object arg = ps.Length == 0 ? null : ps[0].ParameterType switch { var t when t == typeof(float) => e.floatParameter, var t when t == typeof(int) => e.intParameter, var t when t == typeof(string) => e.stringParameter, var t when t == typeof(AnimationEvent) => e, var t when t.IsEnum => Enum.ToObject(t, e.intParameter), var t when typeof(Object).IsAssignableFrom(t) => t.IsInstanceOfType(e.objectReferenceParameter) ? e.objectReferenceParameter : null, _ => null }; Runtime.Send(m, e.functionName, arg); } if (!any && e.messageOptions == SendMessageOptions.RequireReceiver) Debug.LogError($"AnimationEvent '{e.functionName}' has no receiver on '{g.name}'"); }
    // reaching for things
    struct Goal { public Vector3 p, hint; public Quaternion r; public float wp, wr, wh; } readonly Goal[] goals = new Goal[4]; Vector3 look; float lookW, lookBody, lookHead = 1, lookEyes, lookClamp = .5f; public void SetIKPosition(AvatarIKGoal goal, Vector3 goalPosition) => goals[(int)goal].p = goalPosition; public void SetIKRotation(AvatarIKGoal goal, Quaternion goalRotation) => goals[(int)goal].r = goalRotation; public void SetIKPositionWeight(AvatarIKGoal goal, float value) => goals[(int)goal].wp = Mathf.Clamp01(value); public void SetIKRotationWeight(AvatarIKGoal goal, float value) => goals[(int)goal].wr = Mathf.Clamp01(value); public void SetIKHintPosition(AvatarIKHint g, Vector3 hintPosition) => goals[(int)g].hint = hintPosition; public void SetIKHintPositionWeight(AvatarIKHint hint, float value) => goals[(int)hint].wh = Mathf.Clamp01(value); public Vector3 GetIKPosition(AvatarIKGoal goal) => End(goal)?.position ?? default; public Quaternion GetIKRotation(AvatarIKGoal goal) => End(goal)?.rotation ?? Quaternion.identity; public void SetLookAtPosition(Vector3 lookAtPosition) => look = lookAtPosition; public void SetLookAtWeight(float weight, float bodyWeight = 0, float headWeight = 1, float eyesWeight = 0, float clampWeight = .5f) { lookW = weight; lookBody = bodyWeight; lookHead = headWeight; lookEyes = eyesWeight; lookClamp = clampWeight; }
    Transform End(AvatarIKGoal g) => GetBoneTransform(g switch { AvatarIKGoal.LeftFoot => HumanBodyBones.LeftFoot, AvatarIKGoal.RightFoot => HumanBodyBones.RightFoot, AvatarIKGoal.LeftHand => HumanBodyBones.LeftHand, _ => HumanBodyBones.RightHand }); public Transform GetBoneTransform(HumanBodyBones humanBoneId) => av is { isHuman: true } && av.human.TryGetValue(humanBoneId.ToString(), out var p) ? transform.Find(p) : null;
    private void Ik()
{
    foreach (var (transform2, localPosition) in pulled)
    {
        if (transform2 != null)
        {
            transform2.localPosition = localPosition;
        }
    }
    pulled.Clear();
    if (!isHuman)
    {
        return;
    }
    for (int i = 0; i < runs.Length; i++)
    {
        if (!G.floors[i].ikPass)
        {
            continue;
        }
        Array.Clear(goals);
        for (int j = 0; j < 4; j++)
        {
            goals[j].r = Quaternion.identity;
        }
        lookW = 0f;
        Component[] array = gameObject.parts.ToArray();
        for (int k = 0; k < array.Length; k++)
        {
            if (array[k] is MonoBehaviour { awake: not false } monoBehaviour)
            {
                Runtime.Send(monoBehaviour, "OnAnimatorIK", i);
            }
        }
        StatesIK(i);
        if (lookW > 0f)
        {
            float num = Mathf.Lerp(180f, 0f, lookClamp);
            Turn(HumanBodyBones.Spine, lookBody * 0.5f, num * 0.5f);
            Turn(HumanBodyBones.Head, lookHead * (1f - lookBody * 0.5f), num);
            Turn(HumanBodyBones.LeftEye, lookEyes, 30f);
            Turn(HumanBodyBones.RightEye, lookEyes, 30f);
        }
        for (int l = 0; l < 4; l++)
        {
            Goal goal = goals[l];
            if (goal.wp <= 0f && goal.wr <= 0f)
            {
                continue;
            }
            Transform transform3 = End((AvatarIKGoal)l);
            (HumanBodyBones, HumanBodyBones) tuple = l switch
            {
                0 => (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg), 
                1 => (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg), 
                2 => (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm), 
                _ => (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm), 
            };
            HumanBodyBones item = tuple.Item1;
            HumanBodyBones item2 = tuple.Item2;
            Transform boneTransform = GetBoneTransform(item);
            Transform boneTransform2 = GetBoneTransform(item2);
            if (!(boneTransform == null) && !(boneTransform2 == null) && !(transform3 == null))
            {
                if (goal.wp > 0f)
                {
                    Stretch(boneTransform, boneTransform2, transform3, Vector3.Lerp(transform3.position, goal.p, goal.wp), (l < 2) ? av.set.legStretch : av.set.armStretch);
                }
                if (goal.wp > 0f)
                {
                    TwoBone(boneTransform, boneTransform2, transform3, Vector3.Lerp(transform3.position, goal.p, goal.wp), (goal.wh > 0f) ? new Vector3?(Vector3.Lerp(boneTransform2.position, goal.hint, goal.wh)) : ((Vector3?)null));
                }
                if (goal.wr > 0f)
                {
                    transform3.rotation = Quaternion.Slerp(transform3.rotation, goal.r, goal.wr);
                }
            }
        }
    }
    void Turn(HumanBodyBones b, float w, float max)
    {
        Transform boneTransform3 = GetBoneTransform(b);
        if (!(boneTransform3 == null) && !(w <= 0f))
        {
            Vector3 b2 = look - boneTransform3.position;
            if (!(b2.sqrMagnitude < 1E-06f))
            {
                Quaternion.FromToRotation(base.transform.forward, b2).ToAngleAxis(out var angle, out var axis);
                if (angle > 180f)
                {
                    angle -= 360f;
                }
                angle = Mathf.Clamp(angle, 0f - max, max);
                boneTransform3.rotation = Quaternion.AngleAxis(angle * w * lookW, axis) * boneTransform3.rotation;
            }
        }
    }
}
    /// Bends two bones so the third reaches a point.
    public static void TwoBone(Transform a, Transform b, Transform c, Vector3 to, Vector3? hint) { var keep = c.rotation; Vector3 pa = a.position, pb = b.position, pc = c.position; float ab = (pb - pa).magnitude, bc = (pc - pb).magnitude, d = Mathf.Clamp((to - pa).magnitude, MathF.Abs(ab - bc) + 1e-4f, ab + bc - 1e-4f); static float Ang(float x, float y, float z) => MathF.Acos(Mathf.Clamp((x * x + y * y - z * z) / Mathf.Max(1e-8f, 2 * x * y), -1, 1)); var ac = pc - pa; var bend = Vector3.Cross(pb - pa, pc - pb); if (bend.sqrMagnitude < 1e-8f) { bend = hint is { } h0 ? Vector3.Cross(h0 - pa, to - pa) : a.rotation * Vector3.right; } bend = bend.normalized; float now = Ang(ab, ac.magnitude, bc), want = Ang(ab, d, bc); float nowB = Ang(ab, bc, ac.magnitude), wantB = Ang(ab, bc, d); a.rotation = Quaternion.AngleAxis((now - want) * Mathf.Rad2Deg * -1, bend) * a.rotation; b.rotation = Quaternion.AngleAxis((nowB - wantB) * Mathf.Rad2Deg, bend) * b.rotation; var q = Quaternion.FromToRotation(c.position - a.position, to - a.position); a.rotation = q * a.rotation; if (hint is { } h) { var ax = (to - a.position).normalized; var v0 = b.position - a.position; v0 -= ax * Vector3.Dot(v0, ax); var v1 = h - a.position; v1 -= ax * Vector3.Dot(v1, ax); if (v0.sqrMagnitude > 1e-8f && v1.sqrMagnitude > 1e-8f) a.rotation = Quaternion.FromToRotation(v0, v1) * a.rotation; } c.rotation = keep; }
    internal static void Tick(float dt, bool physics) { foreach (var a in all.ToArray()) if (a.entered && a.updateMode == AnimatorUpdateMode.AnimatePhysics == physics) Runtime.Try(a, () => a.Update(a.updateMode == AnimatorUpdateMode.UnscaledTime ? Time.unscaledDeltaTime : dt)); }

    private readonly Dictionary<string, float> sums = new Dictionary<string, float>();

    private (Vector3 p, Quaternion r, AvatarTarget part, MatchTargetWeightMask w, float from, float to)? match;

    private readonly Dictionary<Transform, Vector3> pulled = new Dictionary<Transform, Vector3>(ReferenceEqualityComparer.Instance);

    private readonly Dictionary<Transform, Quaternion> stood = new Dictionary<Transform, Quaternion>(ReferenceEqualityComparer.Instance);

    private AvatarTarget aim;

    private float aimAt;

    private List<(float t, (Transform t, Vector3 p, Quaternion r, Vector3 s)[] pose)> tape;

    private int most;

    private float tapeT;

    public bool isMatchingTarget => match.HasValue;

    public bool layersAffectMassCenter { get; set; }

    public bool stabilizeFeet { get; set; }

    public bool writeDefaultValuesOnDisable { get; set; }

    public bool hasTransformHierarchy => true;

    public bool isOptimizable => false;

    public float gravityWeight => 1f;

    public Vector3 bodyPosition
    {
        get
        {
            Transform hips = Hips;
            if ((object)hips == null)
            {
                return transform.position;
            }
            Transform chest = Chest;
            if ((object)chest == null)
            {
                return hips.position;
            }
            return Vector3.Lerp(hips.position, chest.position, 0.35f);
        }
        set
        {
            Transform hips = Hips;
            if ((object)hips != null)
            {
                hips.position += value - bodyPosition;
            }
        }
    }

    public Quaternion bodyRotation
    {
        get
        {
            Transform hips = Hips;
            if ((object)hips == null)
            {
                return transform.rotation;
            }
            return hips.rotation * Quaternion.Inverse(Rest(hips));
        }
        set
        {
            Transform hips = Hips;
            if ((object)hips != null)
            {
                hips.rotation = value * Quaternion.Inverse(bodyRotation) * hips.rotation;
            }
        }
    }

    private Transform Hips => GetBoneTransform(HumanBodyBones.Hips);

    private Transform Chest => GetBoneTransform(HumanBodyBones.Chest) ?? GetBoneTransform(HumanBodyBones.Spine);

    public Vector3 targetPosition { get; private set; }

    public Quaternion targetRotation { get; private set; } = Quaternion.identity;

    public float leftFeetBottomHeight => Sole(HumanBodyBones.LeftFoot);

    public float rightFeetBottomHeight => Sole(HumanBodyBones.RightFoot);

    public float feetPivotActive { get; set; }

    public float pivotWeight
    {
        get
        {
            Transform boneTransform = GetBoneTransform(HumanBodyBones.LeftFoot);
            if ((object)boneTransform != null)
            {
                Transform boneTransform2 = GetBoneTransform(HumanBodyBones.RightFoot);
                if ((object)boneTransform2 != null)
                {
                    float y = transform.InverseTransformPoint(boneTransform.position).y;
                    float y2 = transform.InverseTransformPoint(boneTransform2.position).y;
                    return Mathf.Clamp01(0.5f + (y - y2) * 5f);
                }
            }
            return 0.5f;
        }
    }

    public Vector3 pivotPosition
    {
        get
        {
            Transform boneTransform = GetBoneTransform(HumanBodyBones.LeftFoot);
            if ((object)boneTransform != null)
            {
                Transform boneTransform2 = GetBoneTransform(HumanBodyBones.RightFoot);
                if ((object)boneTransform2 != null)
                {
                    return Vector3.Lerp(boneTransform.position, boneTransform2.position, pivotWeight);
                }
            }
            return transform.position;
        }
    }

    public AnimatorRecorderMode recorderMode { get; private set; }

    public float recorderStartTime
    {
        get
        {
            List<(float, (Transform, Vector3, Quaternion, Vector3)[])> list = tape;
            if (list == null || list.Count <= 0)
            {
                return -1f;
            }
            return tape[0].t;
        }
        set
        {
        }
    }

    public float recorderStopTime
    {
        get
        {
            List<(float, (Transform, Vector3, Quaternion, Vector3)[])> list = tape;
            if (list == null || list.Count <= 0)
            {
                return -1f;
            }
            List<(float t, (Transform t, Vector3 p, Quaternion r, Vector3 s)[] pose)> list2 = tape;
            return list2[list2.Count - 1].t;
        }
        set
        {
        }
    }

    public float playbackTime { get; set; }

    private void Curves()
    {
        foreach (var (key, f) in sums)
        {
            if (vals.TryGetValue(key, out var value) && value.type == AnimatorControllerParameterType.Float)
            {
                value.f = f;
            }
        }
    }

    public void InterruptMatchTarget(bool completeMatch = true)
    {
        match = null;
    }

    public void MatchTarget(Vector3 matchPosition, Quaternion matchRotation, AvatarTarget targetBodyPart, MatchTargetWeightMask weightMask, float startNormalizedTime, float targetNormalizedTime = 1f, bool completeMatch = true)
    {
        if (!match.HasValue)
        {
            match = (matchPosition, matchRotation, targetBodyPart, weightMask, startNormalizedTime, targetNormalizedTime);
        }
    }

    private void Match(float dt)
    {
        (Vector3, Quaternion, AvatarTarget, MatchTargetWeightMask, float, float)? tuple = match;
        if (!tuple.HasValue)
        {
            return;
        }
        (Vector3, Quaternion, AvatarTarget, MatchTargetWeightMask, float, float) valueOrDefault = tuple.GetValueOrDefault();
        AnimatorStateInfo currentAnimatorStateInfo = GetCurrentAnimatorStateInfo(0);
        float num = currentAnimatorStateInfo.normalizedTime;
        if (num > 1f && valueOrDefault.Item6 <= 1f)
        {
            num -= MathF.Floor(num);
        }
        if (num < valueOrDefault.Item5)
        {
            return;
        }
        float num2 = dt * Rate(runs[0].now.s) / Mathf.Max(1E-05f, currentAnimatorStateInfo.length);
        float num3 = valueOrDefault.Item6 - num;
        Vector3 position;
        Quaternion rotation;
        if (valueOrDefault.Item3 == AvatarTarget.Root)
        {
            position = base.transform.position;
            rotation = base.transform.rotation;
        }
        else
        {
            Transform transform = ((valueOrDefault.Item3 != AvatarTarget.Body) ? End(valueOrDefault.Item3 switch
            {
                AvatarTarget.LeftFoot => AvatarIKGoal.LeftFoot, 
                AvatarTarget.RightFoot => AvatarIKGoal.RightFoot, 
                AvatarTarget.LeftHand => AvatarIKGoal.LeftHand, 
                _ => AvatarIKGoal.RightHand, 
            }) : GetBoneTransform(HumanBodyBones.Hips));
            Transform transform2 = transform;
            if (transform2 == null)
            {
                match = null;
                return;
            }
            position = transform2.position;
            rotation = transform2.rotation;
        }
        float num4 = ((num3 <= num2) ? 1f : (num2 / num3));
        if (valueOrDefault.Item4.rotationWeight > 0f)
        {
            float num5 = Mathf.DeltaAngle(0f, (valueOrDefault.Item2 * Quaternion.Inverse(rotation)).eulerAngles.y);
            base.transform.rotation = Quaternion.Euler(0f, num5 * num4 * valueOrDefault.Item4.rotationWeight, 0f) * base.transform.rotation;
        }
        base.transform.position += Vector3.Scale(valueOrDefault.Item1 - position, valueOrDefault.Item4.positionXYZWeight) * num4;
        if (num3 <= num2)
        {
            match = null;
        }
    }

    private void Stretch(Transform a, Transform b, Transform c, Vector3 to, float most)
    {
        if (most <= 0f)
        {
            return;
        }
        float num = (b.position - a.position).magnitude + (c.position - b.position).magnitude;
        float magnitude = (to - a.position).magnitude;
        if (!(magnitude <= num) && !(num < 1E-06f))
        {
            float num2 = Mathf.Min(magnitude / num + 0.001f, 1f + most);
            Transform[] array = new Transform[2] { b, c };
            foreach (Transform transform in array)
            {
                pulled.TryAdd(transform, transform.localPosition);
                transform.localPosition *= num2;
            }
        }
    }

    public AnimatorControllerParameter GetParameter(int index)
    {
        return G.values[index];
    }

    public Vector3 GetIKHintPosition(AvatarIKHint g)
    {
        return goals[(int)g].hint;
    }

    public float GetIKHintPositionWeight(AvatarIKHint hint)
    {
        return goals[(int)hint].wh;
    }

    public float GetIKPositionWeight(AvatarIKGoal goal)
    {
        return goals[(int)goal].wp;
    }

    public float GetIKRotationWeight(AvatarIKGoal goal)
    {
        return goals[(int)goal].wr;
    }

    public bool IsParameterControlledByCurve(string name)
    {
        if (G != null)
        {
            return runs.Any((Run r) => r.now != null && Any(r.now, name));
        }
        return false;
    }

    private bool Any(Play_ p, string n)
    {
        List<Leaf> list = new List<Leaf>();
        Leaves(p.s, list);
        return list.Any((Leaf l) => l.c.curves.Any((ClipCurve c) => c.name == n));
    }

    public bool IsParameterControlledByCurve(int id)
    {
        return IsParameterControlledByCurve(N(id));
    }

    public AnimatorClipInfo[] GetNextAnimatorClipInfo(int layerIndex)
    {
        if (layerIndex >= runs.Length || runs[layerIndex].next == null)
        {
            return Array.Empty<AnimatorClipInfo>();
        }
        Play_ now = runs[layerIndex].now;
        runs[layerIndex].now = runs[layerIndex].next;
        try
        {
            return GetCurrentAnimatorClipInfo(layerIndex);
        }
        finally
        {
            runs[layerIndex].now = now;
        }
    }

    public void PlayInFixedTime(string stateName, int layer = -1, float fixedTime = float.NegativeInfinity)
    {
        if (float.IsNegativeInfinity(fixedTime))
        {
            Play(stateName, layer);
            return;
        }
        if (!begun)
        {
            Begin();
        }
        for (int i = ((layer >= 0) ? layer : 0); i < runs.Length; i++)
        {
            AnimatorState item = FindState(i, stateName).s;
            if (item != null)
            {
                Play(stateName, i, 0f);
                Play(stateName, i, fixedTime / Mathf.Max(0.0001f, Length(item)));
                return;
            }
            if (layer >= 0)
            {
                break;
            }
        }
        Play(stateName, layer);
    }

    public void PlayInFixedTime(int stateNameHash, int layer = -1, float fixedTime = float.NegativeInfinity)
    {
        PlayInFixedTime(N(stateNameHash) ?? "", layer, fixedTime);
    }

    private Quaternion Rest(Transform h)
    {
        if (!stood.TryGetValue(h, out var value))
        {
            value = (stood[h] = pose?.RestTurn(h) ?? Quaternion.identity);
        }
        return value;
    }

    public void SetBoneLocalRotation(HumanBodyBones humanBoneId, Quaternion rotation)
    {
        Transform boneTransform = GetBoneTransform(humanBoneId);
        if ((object)boneTransform != null)
        {
            boneTransform.localRotation = rotation;
        }
    }

    public void ApplyBuiltinRootMotion()
    {
        transform.position += deltaPosition;
        transform.rotation *= deltaRotation;
    }

    public void SetTarget(AvatarTarget targetIndex, float targetNormalizedTime)
    {
        aim = targetIndex;
        aimAt = targetNormalizedTime;
        HumanBodyBones? humanBodyBones = targetIndex switch
        {
            AvatarTarget.LeftFoot => (HumanBodyBones?)HumanBodyBones.LeftFoot, 
            AvatarTarget.RightFoot => HumanBodyBones.RightFoot, 
            AvatarTarget.LeftHand => HumanBodyBones.LeftHand, 
            AvatarTarget.RightHand => HumanBodyBones.RightHand, 
            AvatarTarget.Body => HumanBodyBones.Hips, 
            _ => null, 
        };
        Transform boneTransform;
        if (humanBodyBones.HasValue)
        {
            HumanBodyBones valueOrDefault = humanBodyBones.GetValueOrDefault();
            boneTransform = GetBoneTransform(valueOrDefault);
        }
        else
        {
            boneTransform = base.transform;
        }
        Transform transform = boneTransform;
        if (!(transform == null))
        {
            targetPosition = transform.position;
            targetRotation = transform.rotation;
        }
    }

    private float Sole(HumanBodyBones b)
    {
        Transform boneTransform = GetBoneTransform(b);
        if ((object)boneTransform == null)
        {
            return 0f;
        }
        return Mathf.Max(0f, (pose?.RestHeight(boneTransform)).GetValueOrDefault());
    }

    public void WriteDefaultValues()
    {
        pose?.Rest();
        pose?.Write();
    }

    public void StartRecording(int frameCount = 0)
    {
        tape = new List<(float, (Transform, Vector3, Quaternion, Vector3)[])>();
        most = frameCount;
        tapeT = 0f;
        recorderMode = AnimatorRecorderMode.Record;
    }

    public void StopRecording()
    {
        if (recorderMode == AnimatorRecorderMode.Record)
        {
            recorderMode = AnimatorRecorderMode.Offline;
        }
    }

    public void StartPlayback()
    {
        List<(float, (Transform, Vector3, Quaternion, Vector3)[])> list = tape;
        if (list == null || list.Count <= 0)
        {
            throw new InvalidOperationException("Nothing was recorded");
        }
        recorderMode = AnimatorRecorderMode.Playback;
        playbackTime = recorderStartTime;
    }

    public void StopPlayback()
    {
        if (recorderMode == AnimatorRecorderMode.Playback)
        {
            recorderMode = AnimatorRecorderMode.Offline;
        }
    }

    private bool Taped(float dt)
    {
        if (recorderMode != AnimatorRecorderMode.Playback)
        {
            return false;
        }
        int num = tape.FindIndex(((float t, (Transform t, Vector3 p, Quaternion r, Vector3 s)[] pose) x) => x.t >= playbackTime);
        if (num < 0)
        {
            num = tape.Count - 1;
        }
        (float, (Transform, Vector3, Quaternion, Vector3)[]) tuple = tape[num];
        (float, (Transform, Vector3, Quaternion, Vector3)[]) tuple2 = tape[Math.Max(0, num - 1)];
        float t = ((tuple.Item1 > tuple2.Item1) ? Mathf.Clamp01((playbackTime - tuple2.Item1) / (tuple.Item1 - tuple2.Item1)) : 1f);
        for (int num2 = 0; num2 < tuple.Item2.Length; num2++)
        {
            var (transform, b, b2, b3) = tuple.Item2[num2];
            if (!transform.destroyed)
            {
                (Transform, Vector3, Quaternion, Vector3) tuple4 = tuple2.Item2[num2];
                transform.localPosition = Vector3.Lerp(tuple4.Item2, b, t);
                transform.localRotation = Quaternion.Slerp(tuple4.Item3, b2, t);
                transform.localScale = Vector3.Lerp(tuple4.Item4, b3, t);
            }
        }
        return true;
    }

    private void Tape(float dt)
    {
        if (recorderMode == AnimatorRecorderMode.Record)
        {
            tapeT += dt;
            tape.Add((tapeT, (from t in GetComponentsInChildren<Transform>()
                select (t: t, localPosition: t.localPosition, localRotation: t.localRotation, localScale: t.localScale)).ToArray()));
            if (most > 0 && tape.Count > most)
            {
                tape.RemoveAt(0);
            }
        }
    }
}
public enum PlayMode { StopSameLayer = 0, StopAll = 4 } public enum QueueMode { CompleteOthers, PlayNow }
public sealed partial class AnimationState { public AnimationClip clip { get; internal set; } public string name { get; internal set; } public float time { get; set; } public float speed { get; set; } = 1; public float weight { get; set; } public bool enabled { get; set; } public WrapMode wrapMode { get; set; } public int layer { get; set; } public float length => clip.length; public float normalizedTime { get => time / Mathf.Max(1e-5f, length); set => time = value * length; } internal float goal, fade; internal float prev; }
/// The simple player: starts clips by name, with cross-fades and no graph.
[DisallowMultipleComponent] public sealed partial class Animation : Behaviour, System.Collections.IEnumerable { [Show] public AnimationClip clip { get; set; } [Show] public List<AnimationClip> clips { get; set; } = new(); [Show] public bool playAutomatically { get; set; } = true; readonly Dictionary<string, AnimationState> st = new(); BonePose pose; bool started; readonly List<(string n, float fade, PlayMode m)> queue = new(); internal static readonly List<Animation> all = new(); internal override void Enter() { all.Add(this); started = false; } internal override void Leave() => all.Remove(this); void Fill() { if (clip != null) AddClip(clip, clip.name); foreach (var c in clips) if (c != null && !st.ContainsKey(c.name)) AddClip(c, c.name); }
    public void AddClip(AnimationClip c, string newName) => st[newName] = new() { clip = c, name = newName, wrapMode = wrapMode != WrapMode.Default ? wrapMode : c.wrapMode }; public void RemoveClip(string clipName) => st.Remove(clipName); public AnimationState this[string n] { get { if (st.Count == 0) Fill(); return st.GetValueOrDefault(n); } } public bool isPlaying => st.Values.Any(s => s.enabled); public bool IsPlaying(string name) => st.TryGetValue(name, out var s) && s.enabled; public System.Collections.IEnumerator GetEnumerator() { if (st.Count == 0) Fill(); return st.Values.GetEnumerator(); } public int GetClipCount() { if (st.Count == 0) Fill(); return st.Count; } public AnimationClip GetClip(string name) => this[name]?.clip;
    public bool Play(PlayMode mode = default) => clip != null && Play(clip.name, mode); public bool Play(string animation, PlayMode mode = default) { var s = this[animation]; if (s == null) { Debug.LogWarning($"The animation state {animation} could not be played because it couldn't be found!", this); return false; } foreach (var o in st.Values) if (o != s && (mode == PlayMode.StopAll || o.layer == s.layer)) { o.enabled = false; o.weight = 0; } if (!s.enabled) s.time = s.prev = 0; s.enabled = true; s.weight = s.goal = 1; s.fade = 0; return true; } public void CrossFade(string animation, float fadeLength = .3f, PlayMode mode = default) { var s = this[animation]; if (s == null) return; foreach (var o in st.Values) if (o != s && o.enabled && (mode == PlayMode.StopAll || o.layer == s.layer)) { o.goal = 0; o.fade = fadeLength; if (fadeLength <= 0) { o.enabled = false; o.weight = 0; } } if (!s.enabled) { s.time = s.prev = 0; s.weight = 0; } s.enabled = true; s.goal = 1; s.fade = fadeLength; if (fadeLength <= 0) s.weight = 1; } public void Blend(string animation, float targetWeight = 1, float fadeLength = .3f) { var s = this[animation]; if (s == null) return; s.enabled = true; s.goal = targetWeight; s.fade = fadeLength; } public AnimationState PlayQueued(string animation, QueueMode queue = default, PlayMode mode = default) => Queue(animation, -1, queue, mode); public AnimationState CrossFadeQueued(string animation, float fadeLength = .3f, QueueMode queue = default, PlayMode mode = default) => Queue(animation, fadeLength, queue, mode); public void Stop() { foreach (var s in st.Values) { s.enabled = false; s.weight = 0; s.time = 0; } queue.Clear(); } public void Stop(string name) { if (st.TryGetValue(name, out var s)) { s.enabled = false; s.weight = 0; s.time = 0; } } public void Rewind() { foreach (var s in st.Values) s.time = 0; } public void Sample() => Show(0);
    void Show(float dt) { pose ??= new BonePose(transform, null); if (pose.Lost) pose = new BonePose(transform, null); bool any = false; pose.Read(); foreach (var g in st.Values.Where(s => s.enabled).GroupBy(s => s.layer).OrderBy(g => g.Key)) { float sum = 0; Sync(g); foreach (var s in g) { s.prev = s.time; s.time += dt * s.speed * (s.sync ? Rate(g, s) : 1); if (s.fade > 0) { s.weight = Mathf.MoveTowards(s.weight, s.goal, dt / s.fade); if (s.weight == 0 && s.goal == 0) { s.enabled = false; continue; } } float L = Mathf.Max(1e-4f, s.length), t = s.wrapMode switch { WrapMode.Loop => Mathf.Repeat(s.time, L), WrapMode.PingPong => Mathf.PingPong(s.time, L), _ => Mathf.Clamp(s.time, 0, L) }; if (s.weight > 0) { if (s.blendMode != AnimationBlendMode.Additive) sum += s.weight; pose.Apply(s.clip, t, s.blendMode == AnimationBlendMode.Additive ? s.weight : Mathf.Clamp01(s.weight / Mathf.Max(sum, 1)) is var w && sum <= 1 && g.Count() == 1 ? s.weight : s.weight / sum, s.Allowed(pose), s.blendMode == AnimationBlendMode.Additive, false); any = true; foreach (var e in s.clip.events) { float a = s.prev / L, b = s.time / L, x = e.time / L; if (s.wrapMode == WrapMode.Loop ? MathF.Floor(b - x) > MathF.Floor(a - x) : a < x && b >= x || a == 0 && x == 0 && b > 0) Animator.Fire(gameObject, e, s); } } if (s.wrapMode is WrapMode.Once && s.time >= L) { s.enabled = false; s.time = 0; } } } if (any) pose.Write(); Next(); }
    internal static void Tick(float dt, bool fixedStep = false) { foreach (var a in all.ToArray()) { if (!a.entered || a.animatePhysics != fixedStep) continue; if (!a.started) { a.started = true; a.Fill(); if (a.playAutomatically && a.clip != null && !a.isPlaying) a.Play(); } if ((a.isPlaying || a.queue.Count > 0) && (a.cullingType == AnimationCullingType.AlwaysAnimate || a.Seen())) Runtime.Try(a, () => a.Show(dt)); } } }
