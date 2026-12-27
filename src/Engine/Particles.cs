using System.Runtime.InteropServices; using System; using System.Collections.Generic; using System.Linq;
namespace Star3D;
[Serializable] public struct GradientColorKey { public Color color; public float time; public GradientColorKey(Color c, float t) { color = c; time = t; } } [Serializable] public struct GradientAlphaKey { public float alpha, time; public GradientAlphaKey(float a, float t) { alpha = a; time = t; } } public enum GradientMode { Blend, Fixed }
/// Colours along a line from 0 to 1.
[Serializable] public class Gradient { public List<GradientColorKey> colors = new() { new(Color.white, 0), new(Color.white, 1) }; public List<GradientAlphaKey> alphas = new() { new(1, 0), new(1, 1) }; public GradientMode mode; public GradientColorKey[] colorKeys { get => colors.ToArray(); set => colors = value.OrderBy(k => k.time).ToList(); } public GradientAlphaKey[] alphaKeys { get => alphas.ToArray(); set => alphas = value.OrderBy(k => k.time).ToList(); } public void SetKeys(GradientColorKey[] c, GradientAlphaKey[] a) { colorKeys = c; alphaKeys = a; }
    public Color Evaluate(float t) { t = Mathf.Clamp01(t); var r = Color.white; int n = colors.Count; if (n > 0) { r = colors[n - 1].color; for (int i = 0; i < n; i++) if (t <= colors[i].time) { var b = colors[i]; if (i == 0 || mode == GradientMode.Fixed) r = b.color; else { var a = colors[i - 1]; r = Color.Lerp(a.color, b.color, (t - a.time) / Mathf.Max(1e-6f, b.time - a.time)); } break; } } n = alphas.Count; float al = n > 0 ? alphas[n - 1].alpha : 1; for (int i = 0; i < n; i++) if (t <= alphas[i].time) { var b = alphas[i]; if (i == 0 || mode == GradientMode.Fixed) al = b.alpha; else { var a = alphas[i - 1]; al = Mathf.Lerp(a.alpha, b.alpha, (t - a.time) / Mathf.Max(1e-6f, b.time - a.time)); } break; } r.a = al; return r; } }
/// Settings that can be switched off as a whole.
public interface ISwitch { bool On { get; set; } }
public enum ParticleSystemCurveMode { Constant, Curve, TwoCurves, TwoConstants } public enum ParticleSystemGradientMode { Color, Gradient, TwoColors, TwoGradients, RandomColor } public enum ParticleSystemSimulationSpace { Local, World } public enum ParticleSystemStopBehavior { StopEmittingAndClear, StopEmitting } public enum ParticleSystemStopAction { None, Disable, Destroy, Callback } public enum ParticleSystemShapeType { Cone, ConeVolume, Sphere, SphereShell, Hemisphere, Box, BoxShell, Circle, Edge, Rectangle, Mesh } public enum ParticleSystemRenderMode { Billboard, Stretch, HorizontalBillboard, VerticalBillboard, Mesh, None } public enum ParticleSystemSortMode { None, Distance, OldestInFront, YoungestInFront } public enum ParticleSystemSubEmitterType { Birth, Collision, Death } public enum ParticleSystemInheritVelocityMode { Initial, Current } public enum ParticleSystemCollisionType { Planes, World } public enum ParticleSystemAnimationType { WholeSheet, SingleRow } public enum ParticleSystemScalingMode { Hierarchy, Local, Shape }
public sealed class ParticleSystem : Component {
    [Serializable] public struct MinMaxCurve { public ParticleSystemCurveMode mode; public float constantMin, constantMax, curveMultiplier; public AnimationCurve curveMin, curveMax; public float constant { readonly get => constantMax; set => constantMax = value; } public AnimationCurve curve { readonly get => curveMax; set => curveMax = value; } public MinMaxCurve(float c) : this() { constantMin = constantMax = c; curveMultiplier = 1; } public MinMaxCurve(float a, float b) : this(b) { constantMin = a; mode = ParticleSystemCurveMode.TwoConstants; } public MinMaxCurve(float k, AnimationCurve c) : this(k) { curveMultiplier = k; curveMax = c; mode = ParticleSystemCurveMode.Curve; } public MinMaxCurve(float k, AnimationCurve a, AnimationCurve b) : this(k, b) { curveMin = a; mode = ParticleSystemCurveMode.TwoCurves; } public static implicit operator MinMaxCurve(float c) => new(c);
        public readonly float Evaluate(float t, float r = 1) => mode switch { ParticleSystemCurveMode.TwoConstants => constantMin + (constantMax - constantMin) * r, ParticleSystemCurveMode.Curve => (curveMax?.Evaluate(t) ?? 1) * curveMultiplier, ParticleSystemCurveMode.TwoCurves => Mathf.Lerp(curveMin?.Evaluate(t) ?? 0, curveMax?.Evaluate(t) ?? 1, r) * curveMultiplier, _ => constantMax }; internal readonly bool Zero => mode == ParticleSystemCurveMode.Constant && constantMax == 0; }
    [Serializable] public struct MinMaxGradient { public ParticleSystemGradientMode mode; public Color colorMin, colorMax; public Gradient gradientMin, gradientMax; public Color color { readonly get => colorMax; set => colorMax = value; } public Gradient gradient { readonly get => gradientMax; set => gradientMax = value; } public MinMaxGradient(Color c) : this() => colorMin = colorMax = c; public MinMaxGradient(Color a, Color b) : this(b) { colorMin = a; mode = ParticleSystemGradientMode.TwoColors; } public MinMaxGradient(Gradient g) : this(Color.white) { gradientMax = g; mode = ParticleSystemGradientMode.Gradient; } public MinMaxGradient(Gradient a, Gradient b) : this(b) { gradientMin = a; mode = ParticleSystemGradientMode.TwoGradients; } public static implicit operator MinMaxGradient(Color c) => new(c); public static implicit operator MinMaxGradient(Gradient g) => new(g);
        public readonly Color Evaluate(float t, float r = 1) => mode switch { ParticleSystemGradientMode.TwoColors => Color.Lerp(colorMin, colorMax, r), ParticleSystemGradientMode.Gradient => gradientMax?.Evaluate(t) ?? Color.white, ParticleSystemGradientMode.TwoGradients => Color.Lerp(gradientMin?.Evaluate(t) ?? Color.white, gradientMax?.Evaluate(t) ?? Color.white, r), ParticleSystemGradientMode.RandomColor => gradientMax?.Evaluate(r) ?? Color.white, _ => colorMax }; }
    [Serializable] public class MainModule { [Min(.05f)] public float duration = 5; public bool loop = true; [Tooltip("Starts as if it had already played once")] public bool prewarm; public MinMaxCurve startDelay = 0, startLifetime = 5, startSpeed = 5, startSize = 1; [Tooltip("Degrees")] public MinMaxCurve startRotation = 0; [Range(0, 1)] public float flipRotation; public MinMaxGradient startColor = Color.white; public MinMaxCurve gravityModifier = 0; public ParticleSystemSimulationSpace simulationSpace; [Min(0)] public float simulationSpeed = 1; public bool useUnscaledTime; public ParticleSystemScalingMode scalingMode = ParticleSystemScalingMode.Local; public bool playOnAwake = true; [Range(1, 20000)] public int maxParticles = 1000; public ParticleSystemStopAction stopAction; }
    [Serializable] public class Module : ISwitch { [HideInInspector] public bool enabled; bool ISwitch.On { get => enabled; set => enabled = value; } }
    [Serializable] public struct Burst { public float time; public MinMaxCurve count; [Tooltip("0 repeats for ever")] public int cycleCount; public float repeatInterval; [Range(0, 1)] public float probability; public Burst(float t, MinMaxCurve c, int cycles = 1, float every = .01f) { time = t; count = c; cycleCount = cycles; repeatInterval = every; probability = 1; } }
    [Serializable] public class EmissionModule : Module { public MinMaxCurve rateOverTime = 10, rateOverDistance = 0; public List<Burst> bursts = new(); public EmissionModule() => enabled = true; public int burstCount => bursts.Count; public void SetBursts(Burst[] b) => bursts = b.ToList(); public void SetBurst(int i, Burst b) { while (bursts.Count <= i) bursts.Add(default); bursts[i] = b; } public Burst GetBurst(int i) => bursts[i]; }
    [Serializable] public class ShapeModule : Module { public ParticleSystemShapeType shapeType; [Range(0, 90)] public float angle = 25; [Min(0)] public float radius = 1; [Range(0, 1), Tooltip("0 starts only at the edge")] public float radiusThickness = 1; [Range(0, 360)] public float arc = 360; [Min(0)] public float length = 5; public Mesh mesh; public Vector3 position, rotation, scale = Vector3.one; [Range(0, 1)] public float randomDirectionAmount, sphericalDirectionAmount; [Min(0)] public float randomPositionAmount; public ShapeModule() => enabled = true; }
    [Serializable] public class VelocityOverLifetimeModule : Module { public MinMaxCurve x = 0, y = 0, z = 0; public ParticleSystemSimulationSpace space; public MinMaxCurve orbitalX = 0, orbitalY = 0, orbitalZ = 0, radial = 0, speedModifier = 1; } [Serializable] public class LimitVelocityOverLifetimeModule : Module { public MinMaxCurve limit = 1; [Range(0, 1)] public float dampen = 1; public MinMaxCurve drag = 0; } [Serializable] public class InheritVelocityModule : Module { public ParticleSystemInheritVelocityMode mode; public MinMaxCurve curve = 1; } [Serializable] public class ForceOverLifetimeModule : Module { public MinMaxCurve x = 0, y = 0, z = 0; public ParticleSystemSimulationSpace space; public bool randomized; }
    [Serializable] public class ColorOverLifetimeModule : Module { public MinMaxGradient color = new(new Gradient()); } [Serializable] public class ColorBySpeedModule : Module { public MinMaxGradient color = new(new Gradient()); public Vector2 range = new(0, 1); } [Serializable] public class SizeOverLifetimeModule : Module { public MinMaxCurve size = new(1, AnimationCurve.Linear(0, 0, 1, 1)); } [Serializable] public class SizeBySpeedModule : Module { public MinMaxCurve size = new(1, AnimationCurve.Linear(0, 0, 1, 1)); public Vector2 range = new(0, 1); } [Serializable] public class RotationOverLifetimeModule : Module { [Tooltip("Degrees in a second")] public MinMaxCurve z = 45; } [Serializable] public class RotationBySpeedModule : Module { public MinMaxCurve z = 45; public Vector2 range = new(0, 1); }
    [Serializable] public class NoiseModule : Module { public MinMaxCurve strength = 1; [Min(.0001f)] public float frequency = .5f; public MinMaxCurve scrollSpeed = 0; public bool damping = true; [Range(1, 4)] public int octaveCount = 1; [Range(0, 1)] public float octaveMultiplier = .5f; [Range(1, 4)] public float octaveScale = 2; public MinMaxCurve positionAmount = 1, rotationAmount = 0, sizeAmount = 0; }
    [Serializable] public class CollisionModule : Module { public ParticleSystemCollisionType type = ParticleSystemCollisionType.World; public List<Transform> planes = new(); public MinMaxCurve dampen = 0, bounce = 1, lifetimeLoss = 0; [Min(0)] public float minKillSpeed, radiusScale = 1; public LayerMask collidesWith = -1; public bool sendCollisionMessages; } [Serializable] public class SubEmitter { public ParticleSystem system; public ParticleSystemSubEmitterType type; public bool inheritColor, inheritSize; [Range(0, 1)] public float probability = 1; } [Serializable] public class SubEmittersModule : Module { public List<SubEmitter> list = new(); }
    [Serializable] public class TextureSheetAnimationModule : Module { [Min(1)] public int numTilesX = 1, numTilesY = 1; public ParticleSystemAnimationType animation; [Tooltip("-1 picks a random row")] public int rowIndex = -1; public MinMaxCurve frameOverTime = new(1, AnimationCurve.Linear(0, 0, 1, 1)), startFrame = 0; [Min(.001f)] public float cycleCount = 1; } [Serializable] public class TrailModule : Module { [Range(0, 1)] public float ratio = 1; public MinMaxCurve lifetime = 1; [Min(.001f)] public float minVertexDistance = .2f; public bool dieWithParticles = true, sizeAffectsWidth = true, inheritParticleColor = true; public MinMaxGradient colorOverLifetime = Color.white; public MinMaxCurve widthOverTrail = 1; public MinMaxGradient colorOverTrail = Color.white; } [Serializable] public class LightsModule : Module { public Light light; [Range(0, 1)] public float ratio = .1f; public bool useParticleColor = true; [Min(0)] public float rangeMultiplier = 1, intensityMultiplier = 1; [Range(1, 32)] public int maxLights = 8; }
    [Show] public MainModule main { get; set; } = new(); [Show] public EmissionModule emission { get; set; } = new(); [Show] public ShapeModule shape { get; set; } = new(); [Show] public VelocityOverLifetimeModule velocityOverLifetime { get; set; } = new(); [Show] public LimitVelocityOverLifetimeModule limitVelocityOverLifetime { get; set; } = new(); [Show] public InheritVelocityModule inheritVelocity { get; set; } = new(); [Show] public ForceOverLifetimeModule forceOverLifetime { get; set; } = new(); [Show] public ColorOverLifetimeModule colorOverLifetime { get; set; } = new(); [Show] public ColorBySpeedModule colorBySpeed { get; set; } = new(); [Show] public SizeOverLifetimeModule sizeOverLifetime { get; set; } = new(); [Show] public SizeBySpeedModule sizeBySpeed { get; set; } = new(); [Show] public RotationOverLifetimeModule rotationOverLifetime { get; set; } = new(); [Show] public RotationBySpeedModule rotationBySpeed { get; set; } = new(); [Show] public NoiseModule noise { get; set; } = new(); [Show] public CollisionModule collision { get; set; } = new(); [Show] public SubEmittersModule subEmitters { get; set; } = new(); [Show] public TextureSheetAnimationModule textureSheetAnimation { get; set; } = new(); [Show] public LightsModule lights { get; set; } = new(); [Show] public TrailModule trails { get; set; } = new(); [Show] public bool useAutoRandomSeed { get; set; } = true; [Show] public int randomSeed { get; set; } = 1;
    /// One particle, as scripts read and change it.
    public struct Particle { public Vector3 position, velocity; public float remainingLifetime, startLifetime, startSize, rotation, angularVelocity; public Color startColor; public uint randomSeed; internal Vector3 extra; internal int trail; internal float spin, wobble; internal int row; }
    public struct EmitParams { internal Vector3? pos, vel; internal float? size, life, rot; internal Color? col; public Vector3 position { set => pos = value; get => pos ?? default; } public Vector3 velocity { set => vel = value; get => vel ?? default; } public float startSize { set => size = value; get => size ?? 1; } public float startLifetime { set => life = value; get => life ?? 1; } public float rotation { set => rot = value; get => rot ?? 0; } public Color startColor { set => col = value; get => col ?? Color.white; } public bool applyShapeToPosition; }
    internal sealed class Track { public readonly List<(Vector3 p, float t)> pts = new(); public bool alive = true, used; public Color color; public float size, life; }
    internal Particle[] ps = new Particle[64]; internal int count; internal readonly List<Track> tracks = new(); internal static readonly List<ParticleSystem> all = new(); uint seq = 1; float t, acc, dacc, delay, cycle; int burstsAt; bool on, halted, primed; Vector3 last, move; bool haveLast; readonly List<Light> lamps = new(); internal readonly Dictionary<int, (int done, float next)> fired = new(); bool woke;
    public int particleCount => count; public bool isPlaying => on && !halted; public bool isEmitting => on && !halted && !stopping; public bool isPaused => halted; public bool isStopped => !on; bool stopping; public float time { get => t; set => t = value; } public float totalTime { get; private set; }
    internal override void Enter() { all.Add(this); woke = false; haveLast = false; Wake(); } internal override void Leave() { all.Remove(this); Lamps(0); } internal void Wake() { if (woke || !Runtime.isPlaying) return; woke = true; if (main.playOnAwake && !Sub) Begin(); } internal static void Awaken() { foreach (var p in all.ToArray()) p.Wake(); } internal static void Quiet() { foreach (var p in all) { p.woke = false; p.on = false; p.Clear(false); } }
    IEnumerable<ParticleSystem> Tree(bool children) => children ? gameObject.GetComponentsInChildren<ParticleSystem>() : [this]; bool Sub => transform.parent != null && transform.parent.GetComponentInParent<ParticleSystem>() is { } p && p.subEmitters.enabled && p.subEmitters.list.Any(s => ReferenceEquals(s.system, this));
    public void Play(bool withChildren = true) { foreach (var p in Tree(withChildren)) if (!p.Sub || ReferenceEquals(p, this)) p.Begin(); } void Begin() { if (halted) { halted = false; return; } if (on && !stopping) return; bool had = on; on = true; stopping = false; t = acc = dacc = totalTime = 0; fired.Clear(); if (useAutoRandomSeed) { if (!had) seq = (uint)Random.Range(1, int.MaxValue); } else seq = (uint)Math.Max(1, randomSeed); delay = main.startDelay.Evaluate(0, R(seq, 90)); haveLast = false; if (main.prewarm && main.loop) { delay = 0; float len = Mathf.Min(main.duration, 30); for (float x = 0; x < len; x += .05f) Step(.05f); totalTime = 0; } }
    public void Stop(bool withChildren = true, ParticleSystemStopBehavior b = ParticleSystemStopBehavior.StopEmitting) { foreach (var p in Tree(withChildren)) { p.stopping = true; p.halted = false; if (b == ParticleSystemStopBehavior.StopEmittingAndClear) { p.Clear(false); p.on = false; } } } public void Pause(bool withChildren = true) { foreach (var p in Tree(withChildren)) if (p.on) p.halted = true; } public void Clear(bool withChildren = true) { foreach (var p in Tree(withChildren)) { p.count = 0; p.tracks.Clear(); p.Lamps(0); } } public bool IsAlive(bool withChildren = true) => Tree(withChildren).Any(p => p.count > 0 || p.isEmitting);
    public void Simulate(float time, bool withChildren = true, bool restart = true, bool fixedTimeStep = true) { foreach (var p in Tree(withChildren)) { if (p.Sub && !ReferenceEquals(p, this)) { if (restart) { p.Clear(false); p.on = true; p.stopping = true; } continue; } if (restart) { p.Clear(false); p.on = p.stopping = p.halted = false; p.Begin(); } } for (float x = 0; x < time - 1e-5f; x += .02f) foreach (var p in Tree(withChildren)) if (p.on) p.Step(Mathf.Min(.02f, time - x) * p.main.simulationSpeed); }
    public void Emit(int n) { if (!on) { on = true; stopping = true; } for (int i = 0; i < n; i++) Birth(default, 0); } public void Emit(EmitParams e, int n) { if (!on) { on = true; stopping = true; } for (int i = 0; i < n; i++) Birth(e, 0); } public int GetParticles(Particle[] a) { int n = Math.Min(a.Length, count); Array.Copy(ps, a, n); return n; } public void SetParticles(Particle[] a, int n) { while (ps.Length < n) Array.Resize(ref ps, ps.Length * 2); Array.Copy(a, ps, n); count = n; if (n > 0) on = true; } public void SetParticles(Particle[] a) => SetParticles(a, a.Length); public void TriggerSubEmitter(int i) { for (int k = 0; k < count; k++) Child(subEmitters.list[i], ps[k], ps[k].velocity); }
    internal static float R(uint seed, uint k) { uint h = seed * 747796405u + k * 2891336453u; h = (h >> (int)((h >> 28) + 4) ^ h) * 277803737u; h = h >> 22 ^ h; return (h >> 8) * (1f / 16777216f); } bool World_ => main.simulationSpace == ParticleSystemSimulationSpace.World; float Scale => main.scalingMode == ParticleSystemScalingMode.Shape ? 1 : Mathf.Max(1e-5f, main.scalingMode == ParticleSystemScalingMode.Local ? Big(transform.localScale) : Big(transform.lossyScale)); static float Big(Vector3 s) => (MathF.Abs(s.x) + MathF.Abs(s.y) + MathF.Abs(s.z)) / 3;
    internal void Preview(float dt) { if (on && !halted) Step(dt * main.simulationSpeed); } internal static void TickAll(float dt, float real) { foreach (var p in all.ToArray()) if (p.on && !p.halted && !p.destroyed && p.gameObject.activeInHierarchy) p.Step((p.main.useUnscaledTime ? real : dt) * p.main.simulationSpeed); }
    internal void Step(float dt)
{
    if (dt <= 0f)
    {
        return;
    }
    if (dt > 0.1f)
    {
        int num = (int)MathF.Ceiling(dt / 0.05f);
        for (int i = 0; i < Math.Min(num, 40); i++)
        {
            Step(dt / (float)num);
        }
        return;
    }
    Vector3 position = transform.position;
    move = (haveLast ? ((position - last) / dt) : Vector3.zero);
    float num2 = (haveLast ? (position - last).magnitude : 0f);
    last = position;
    haveLast = true;
    Age(dt);
    if (trigger.enabled)
    {
        Touch();
    }
    totalTime += dt;
    if (delay > 0f)
    {
        delay -= dt;
        if (delay > 0f)
        {
            return;
        }
        dt = 0f - delay;
        delay = 0f;
        if (dt <= 0f)
        {
            return;
        }
    }
    if (!stopping)
    {
        float a = t;
        t += dt;
        if (emission.enabled)
        {
            float num3 = Mathf.Clamp01(t / Mathf.Max(0.05f, main.duration));
            acc += Mathf.Max(0f, emission.rateOverTime.Evaluate(num3, R(seq, 91u))) * dt;
            while (acc >= 1f)
            {
                acc--;
                Birth(default, dt * Mathf.Clamp01(acc / Mathf.Max(0.0001f, emission.rateOverTime.Evaluate(num3) * dt)));
                if (count >= main.maxParticles)
                {
                    acc = 0f;
                    break;
                }
            }
            if (!emission.rateOverDistance.Zero && num2 > 0f)
            {
                dacc += num2 * emission.rateOverDistance.Evaluate(num3);
                int num4 = (int)dacc;
                dacc -= num4;
                for (int j = 0; j < num4; j++)
                {
                    if (count >= main.maxParticles)
                    {
                        break;
                    }
                    float num5 = ((float)j + 0.5f) / (float)num4;
                    Birth(default, dt * num5, -move * dt * num5);
                }
            }
            Bursts(a, t);
        }
        if (t >= main.duration)
        {
            if (main.loop)
            {
                t -= main.duration;
                fired.Clear();
                if (emission.enabled)
                {
                    Bursts(-1f, t);
                }
            }
            else
            {
                stopping = true;
                t = main.duration;
            }
        }
    }
    if (stopping && count == 0 && tracks.Count == 0)
    {
        on = false;
        Lamps(0);
        if (Runtime.isPlaying)
        {
            switch (main.stopAction)
            {
            case ParticleSystemStopAction.Destroy:
                Object.Destroy(gameObject);
                break;
            case ParticleSystemStopAction.Disable:
                gameObject.SetActive(v: false);
                break;
            case ParticleSystemStopAction.Callback:
                Runtime.Notify(gameObject, "OnParticleSystemStopped", null);
                break;
            }
        }
    }
    else if (lights.enabled)
    {
        Lamps(lights.maxLights);
    }
}
    void Bursts(float a, float b) { for (int i = 0; i < emission.bursts.Count; i++) { var u = emission.bursts[i]; fired.TryGetValue(i, out var f); while (true) { float when = u.time + f.done * Mathf.Max(.01f, u.repeatInterval); if (u.cycleCount > 0 && f.done >= u.cycleCount || when > b || when > main.duration) break; f.done++; if (u.probability <= 0 && u.probability == 0 && false || R(seq + (uint)f.done, 92 + (uint)i) <= (u.probability == 0 ? 1 : u.probability)) { int n = Mathf.RoundToInt(u.count.Evaluate(t / main.duration, R(seq + (uint)f.done, 120 + (uint)i))); for (int k = 0; k < n; k++) Birth(default, 0); } if (f.done > 10000) break; } fired[i] = f; } }
    private void Birth(EmitParams e, float older, Vector3 shift = default(Vector3))
{
    if (count >= Mathf.Clamp(main.maxParticles, 1, 100000))
    {
        return;
    }
    if (count == ps.Length)
    {
        Array.Resize(ref ps, count * 2);
    }
    uint num = (seq = seq * 1664525 + 1013904223);
    if (num == 0)
    {
        num = (seq = 1u);
    }
    float k = Mathf.Clamp01(t / Mathf.Max(0.05f, main.duration));
    Vector3 p = default;
    Vector3 d = Vector3.forward;
    if (shape.enabled && (!e.pos.HasValue || e.applyShapeToPosition))
    {
        Shape(num, k, out p, out d);
    }
    Vector3? pos = e.pos;
    if (pos.HasValue)
    {
        Vector3 valueOrDefault = pos.GetValueOrDefault();
        p = (e.applyShapeToPosition ? (p + valueOrDefault) : valueOrDefault);
    }
    Particle q = new Particle
    {
        randomSeed = num,
        startLifetime = Mathf.Max(0.0001f, (e.life ?? main.startLifetime.Evaluate(k, R(num, 1u))) * (lifetimeByEmitterSpeed.enabled ? lifetimeByEmitterSpeed.curve.Evaluate(Mathf.InverseLerp(lifetimeByEmitterSpeed.range.x, lifetimeByEmitterSpeed.range.y, move.magnitude), R(num, 69u)) : 1f)),
        startSize = (e.size ?? main.startSize.Evaluate(k, R(num, 3u))),
        rotation = (e.rot ?? main.startRotation.Evaluate(k, R(num, 4u))),
        startColor = (e.col ?? main.startColor.Evaluate(k, R(num, 5u))),
        spin = ((!(R(num, 6u) < main.flipRotation)) ? 1 : (-1)),
        trail = -1,
        row = -1
    };
    q.rotation *= q.spin;
    q.remainingLifetime = q.startLifetime;
    float num2 = main.startSpeed.Evaluate(k, R(num, 2u));
    float scale = Scale;
    Transform transform = base.transform;
    if (World_)
    {
        q.position = ((e.pos.HasValue && !e.applyShapeToPosition) ? p : (transform.position + transform.rotation * (p * scale) + shift));
        q.velocity = e.vel ?? (transform.rotation * (d * num2 * scale));
        if (inheritVelocity.enabled)
        {
            q.velocity += move * inheritVelocity.curve.Evaluate(0f, R(num, 7u)) * ((inheritVelocity.mode == ParticleSystemInheritVelocityMode.Initial) ? 1 : 0);
        }
    }
    else
    {
        q.position = p;
        q.velocity = e.vel ?? (d * num2);
    }
    if (trails.enabled && R(num, 8u) < trails.ratio)
    {
        q.trail = tracks.Count;
        tracks.Add(new Track
        {
            used = true,
            life = q.startLifetime * trails.lifetime.Evaluate(0f, R(num, 9u))
        });
    }
    ps[count++] = q;
    if (older > 0f)
    {
        One(ref ps[count - 1], older);
    }
    if (!subEmitters.enabled)
    {
        return;
    }
    foreach (SubEmitter item in subEmitters.list)
    {
        if (item.type == ParticleSystemSubEmitterType.Birth)
        {
            Child(item, in q, q.velocity);
        }
    }
}
    void Child(SubEmitter u, in Particle q, Vector3 v) { var c = u.system; if (c == null || ReferenceEquals(c, this) || Random.value > u.probability) return; var w = World_ ? q.position : transform.position + transform.rotation * (q.position * Scale); if (!c.on) { c.on = true; c.stopping = true; c.t = 0; } int n = 0; foreach (var b in c.emission.bursts) n += Mathf.RoundToInt(b.count.Evaluate(0, Random.value)); if (n == 0) n = Mathf.Max(1, Mathf.RoundToInt(c.emission.rateOverTime.Evaluate(0) * .1f)); bool cw = c.World_; for (int i = 0; i < n; i++) { int was = c.count; c.Birth(new EmitParams { pos = Vector3.zero, applyShapeToPosition = true }, 0); if (c.count == was) break; ref var k = ref c.ps[c.count - 1]; k.position += w - (cw ? c.transform.position : Vector3.zero) - (cw ? Vector3.zero : c.transform.position); if (u.inheritColor) k.startColor *= q.startColor; if (u.inheritSize) k.startSize *= q.startSize; } }
    void Shape(uint s, float k, out Vector3 p, out Vector3 d) { var h = shape; float a = R(s, 20) * h.arc * Mathf.Deg2Rad, r1 = R(s, 21), th = Mathf.Clamp01(h.radiusThickness), r2 = MathF.Sqrt(Mathf.Lerp((1 - th) * (1 - th), 1, r1)); float ca = MathF.Cos(a), sa = MathF.Sin(a); p = default; d = Vector3.forward; switch (h.shapeType) { case ParticleSystemShapeType.Cone or ParticleSystemShapeType.ConeVolume: { float an = Mathf.Min(h.angle, 89.9f) * Mathf.Deg2Rad * r2; p = new(ca * r2 * h.radius, sa * r2 * h.radius, 0); d = new(ca * MathF.Sin(an), sa * MathF.Sin(an), MathF.Cos(an)); if (h.shapeType == ParticleSystemShapeType.ConeVolume) p += d * (R(s, 22) * h.length / Mathf.Max(.01f, d.z)); break; } case ParticleSystemShapeType.Sphere or ParticleSystemShapeType.SphereShell or ParticleSystemShapeType.Hemisphere: { float z = h.shapeType == ParticleSystemShapeType.Hemisphere ? R(s, 23) : R(s, 23) * 2 - 1, q = MathF.Sqrt(1 - z * z); d = new(ca * q, sa * q, z); float t0 = h.shapeType == ParticleSystemShapeType.SphereShell ? 1 : MathF.Cbrt(Mathf.Lerp(MathF.Pow(1 - th, 3), 1, r1)); p = d * (h.radius * t0); break; } case ParticleSystemShapeType.Box: p = new(R(s, 24) - .5f, R(s, 25) - .5f, R(s, 26) - .5f); break; case ParticleSystemShapeType.BoxShell: { p = new(R(s, 24) - .5f, R(s, 25) - .5f, R(s, 26) - .5f); int f = (int)(R(s, 27) * 6) % 6; p[f / 2] = (f & 1) - .5f; break; } case ParticleSystemShapeType.Circle: d = new(ca, sa, 0); p = d * (r2 * h.radius); break; case ParticleSystemShapeType.Edge: p = new((R(s, 24) * 2 - 1) * h.radius, 0, 0); d = Vector3.up; break; case ParticleSystemShapeType.Rectangle: p = new(R(s, 24) - .5f, R(s, 25) - .5f, 0); break; case ParticleSystemShapeType.Mesh: { var m = h.mesh; if (m == null || m.vertexCount == 0) break; var v = m.vertices; var tri = m.triangles; if (tri.Length < 3) { p = v[(int)(R(s, 24) * v.Length) % v.Length]; d = p.normalized; break; } int i = (int)(R(s, 24) * (tri.Length / 3)) % (tri.Length / 3) * 3; float u = R(s, 25), w = R(s, 26); if (u + w > 1) { u = 1 - u; w = 1 - w; } var A = v[tri[i]]; var B = v[tri[i + 1]] - A; var C = v[tri[i + 2]] - A; p = A + B * u + C * w; d = Vector3.Cross(B, C).normalized; break; } }
        if (h.randomDirectionAmount > 0) d = Vector3.Slerp(d, Sph(s, 30), h.randomDirectionAmount); if (h.sphericalDirectionAmount > 0 && p != Vector3.zero) d = Vector3.Slerp(d, p.normalized, h.sphericalDirectionAmount); if (h.randomPositionAmount > 0) p += Sph(s, 33) * (R(s, 35) * h.randomPositionAmount); p = Vector3.Scale(p, h.scale); var rot = Quaternion.Euler(h.rotation); p = rot * p + h.position; d = (rot * d).normalized; } static Vector3 Sph(uint s, uint k) { float z = R(s, k) * 2 - 1, a = R(s, k + 1) * MathF.Tau, q = MathF.Sqrt(1 - z * z); return new(q * MathF.Cos(a), q * MathF.Sin(a), z); }
    private void Age(float dt)
{
    for (int num = count - 1; num >= 0; num--)
    {
        if (!One(ref ps[num], dt))
        {
            Particle q = ps[num];
            if (q.trail >= 0 && q.trail < tracks.Count)
            {
                if (trails.dieWithParticles)
                {
                    tracks[q.trail].pts.Clear();
                }
                tracks[q.trail].alive = false;
            }
            ps[num] = ps[--count];
            if (subEmitters.enabled)
            {
                foreach (SubEmitter item in subEmitters.list)
                {
                    if (item.type == ParticleSystemSubEmitterType.Death)
                    {
                        Child(item, in q, q.velocity);
                    }
                }
            }
        }
    }
    if (tracks.Count > 0)
    {
        TrailStep(dt);
    }
}
    private bool One(ref Particle q, float dt)
{
    q.remainingLifetime -= dt;
    if (q.remainingLifetime <= 0f)
    {
        return false;
    }
    uint num = q.randomSeed;
    float k = 1f - q.remainingLifetime / q.startLifetime;
    bool world_ = World_;
    Transform transform = base.transform;
    Quaternion quaternion = (world_ ? Quaternion.identity : Quaternion.Inverse(transform.rotation));
    float num2 = main.gravityModifier.Evaluate(k, R(num, 40u));
    if (num2 != 0f)
    {
        q.velocity += (world_ ? Physics.gravity : (quaternion * Physics.gravity / Scale)) * (num2 * dt);
    }
    if (forceOverLifetime.enabled)
    {
        ForceOverLifetimeModule forceOverLifetimeModule = forceOverLifetime;
        uint seed = (forceOverLifetimeModule.randomized ? (num + (uint)(totalTime * 60f)) : num);
        q.velocity += To(new Vector3(forceOverLifetimeModule.x.Evaluate(k, R(seed, 41u)), forceOverLifetimeModule.y.Evaluate(k, R(seed, 42u)), forceOverLifetimeModule.z.Evaluate(k, R(seed, 43u))), forceOverLifetimeModule.space, world_, transform, quaternion) * dt;
    }
    if (externalForces.enabled)
    {
        ExternalForcesModule externalForcesModule = externalForces;
        Vector3 p = (world_ ? q.position : transform.TransformPoint(q.position));
        Vector3 v = (world_ ? q.velocity : (transform.rotation * q.velocity));
        Vector3 vector = v;
        if (WindZone.all.Count > 0)
        {
            v += WindZone.At(p) * dt;
        }
        if (externalForcesModule.fields.Count > 0)
        {
            foreach (ParticleSystemForceField field in externalForcesModule.fields)
            {
                if (field != null && field.isActiveAndEnabled)
                {
                    field.Push(p, ref v, q.startSize, num, dt);
                }
            }
        }
        else
        {
            foreach (ParticleSystemForceField item in ParticleSystemForceField.all)
            {
                if (item.enabled && ((int)externalForcesModule.influenceMask & (1 << item.gameObject.layer)) != 0)
                {
                    item.Push(p, ref v, q.startSize, num, dt);
                }
            }
        }
        v = vector + (v - vector) * externalForcesModule.multiplier;
        q.velocity = (world_ ? v : (quaternion * v));
    }
    Vector3 vector2 = Vector3.zero;
    float num3 = 1f;
    if (velocityOverLifetime.enabled)
    {
        VelocityOverLifetimeModule velocityOverLifetimeModule = velocityOverLifetime;
        vector2 = To(new Vector3(velocityOverLifetimeModule.x.Evaluate(k, R(num, 44u)), velocityOverLifetimeModule.y.Evaluate(k, R(num, 45u)), velocityOverLifetimeModule.z.Evaluate(k, R(num, 46u))), velocityOverLifetimeModule.space, world_, transform, quaternion);
        num3 = velocityOverLifetimeModule.speedModifier.Evaluate(k, R(num, 47u));
        if (!velocityOverLifetimeModule.orbitalX.Zero || !velocityOverLifetimeModule.orbitalY.Zero || !velocityOverLifetimeModule.orbitalZ.Zero || !velocityOverLifetimeModule.radial.Zero)
        {
            Vector3 vector3 = (world_ ? transform.position : Vector3.zero);
            Quaternion quaternion2 = (world_ ? transform.rotation : Quaternion.identity);
            Vector3 vector4 = q.position - vector3;
            Vector3 vector5 = quaternion2 * new Vector3(velocityOverLifetimeModule.orbitalX.Evaluate(k, R(num, 48u)), velocityOverLifetimeModule.orbitalY.Evaluate(k, R(num, 49u)), velocityOverLifetimeModule.orbitalZ.Evaluate(k, R(num, 50u)));
            float magnitude = vector5.magnitude;
            if (magnitude > 1E-05f)
            {
                q.position = vector3 + Quaternion.AngleAxis(magnitude * dt * (180f / (float)Math.PI), vector5 / magnitude) * vector4;
            }
            if (vector4 != Vector3.zero)
            {
                vector2 += vector4.normalized * velocityOverLifetimeModule.radial.Evaluate(k, R(num, 51u));
            }
        }
    }
    if ((inheritVelocity.enabled && inheritVelocity.mode == ParticleSystemInheritVelocityMode.Current) & world_)
    {
        vector2 += move * inheritVelocity.curve.Evaluate(k, R(num, 7u));
    }
    if (noise.enabled)
    {
        NoiseModule noiseModule = noise;
        float num4 = noiseModule.strength.Evaluate(k, R(num, 52u));
        float frequency = noiseModule.frequency;
        if (noiseModule.damping)
        {
            num4 /= Mathf.Max(0.01f, frequency);
        }
        float num5 = noiseModule.scrollSpeed.Evaluate(k) * totalTime;
        Vector3 zero = Vector3.zero;
        float num6 = 1f;
        float num7 = frequency;
        for (int i = 0; i < noiseModule.octaveCount; i++)
        {
            Vector3 vector6 = q.position * num7 + new Vector3(num5, num5 * 0.7f, 0f - num5);
            zero += new Vector3(Noise(vector6), Noise(vector6 + new Vector3(31.4f, 17.7f, 5.1f)), Noise(vector6 + new Vector3(-11.3f, 47.9f, 23.5f))) * num6;
            num6 *= noiseModule.octaveMultiplier;
            num7 *= noiseModule.octaveScale;
        }
        zero *= num4;
        vector2 += zero * noiseModule.positionAmount.Evaluate(k);
        q.wobble = zero.x * noiseModule.sizeAmount.Evaluate(k);
        q.rotation += zero.y * noiseModule.rotationAmount.Evaluate(k) * dt;
    }
    if (limitVelocityOverLifetime.enabled)
    {
        LimitVelocityOverLifetimeModule limitVelocityOverLifetimeModule = limitVelocityOverLifetime;
        float magnitude2 = q.velocity.magnitude;
        float num8 = limitVelocityOverLifetimeModule.limit.Evaluate(k, R(num, 53u));
        if (magnitude2 > num8 && magnitude2 > 0f)
        {
            q.velocity *= Mathf.Lerp(magnitude2, num8, 1f - MathF.Pow(1f - Mathf.Clamp(limitVelocityOverLifetimeModule.dampen, 0f, 0.9999f), dt * 30f)) / magnitude2;
        }
        float num9 = limitVelocityOverLifetimeModule.drag.Evaluate(k);
        if (num9 > 0f)
        {
            q.velocity *= MathF.Exp((0f - num9) * dt);
        }
    }
    q.extra = vector2;
    Vector3 vector7 = (q.velocity + vector2) * (num3 * dt);
    if (rotationOverLifetime.enabled)
    {
        q.rotation += rotationOverLifetime.z.Evaluate(k, R(num, 54u)) * q.spin * dt;
    }
    if (rotationBySpeed.enabled)
    {
        RotationBySpeedModule rotationBySpeedModule = rotationBySpeed;
        q.rotation += rotationBySpeedModule.z.Evaluate(Mathf.InverseLerp(rotationBySpeedModule.range.x, rotationBySpeedModule.range.y, q.velocity.magnitude), R(num, 55u)) * q.spin * dt;
    }
    q.rotation += q.angularVelocity * dt;
    if (collision.enabled && vector7.sqrMagnitude > 0f)
    {
        return Hit(ref q, vector7, k, world_);
    }
    q.position += vector7;
    return true;
}
    static Vector3 To(Vector3 v, ParticleSystemSimulationSpace sp, bool world, Transform t, Quaternion inv) => sp == ParticleSystemSimulationSpace.Local ? world ? t.rotation * v : v : world ? v : inv * v;
    bool Hit(ref Particle q, Vector3 step, float k, bool w) { var c = collision; var tr = transform; float sc = Scale, rad = Size(q, k) * .5f * c.radiusScale * (w ? 1 : sc) * .5f; var a = w ? q.position : tr.position + tr.rotation * (q.position * sc); var d = w ? step : tr.rotation * (step * sc); float len = d.magnitude; Vector3 nr = default; Vector3 pt = default; GameObject what = null; float best = float.MaxValue; if (c.type == ParticleSystemCollisionType.Planes) { foreach (var p in c.planes) if (p != null) { var n = p.up; float h0 = Vector3.Dot(a - p.position, n) - rad, h1 = h0 + Vector3.Dot(d, n); if (h1 < 0 && Vector3.Dot(d, n) < 0) { float f = h0 <= 0 ? 0 : h0 / (h0 - h1); if (f < best) { best = f; nr = n; pt = a + d * f; if (h0 < 0) pt -= n * h0; } } } } else if (Runtime.isPlaying && Physics.Raycast(a, d / len, out var hit, len + rad, c.collidesWith, QueryTriggerInteraction.Ignore)) { best = Mathf.Clamp01((hit.distance - rad) / len); nr = hit.normal; pt = a + d * best; what = hit.collider.gameObject; } if (best == float.MaxValue) { q.position += step; return true; }
        var v = w ? q.velocity : tr.rotation * q.velocity; float vn = Vector3.Dot(v, nr); var flat = v - nr * vn; v = flat * (1 - Mathf.Clamp01(c.dampen.Evaluate(k, R(q.randomSeed, 60)))) - nr * (vn * c.bounce.Evaluate(k, R(q.randomSeed, 61))); q.velocity = w ? v : Quaternion.Inverse(tr.rotation) * v; pt += nr * .001f; q.position = w ? pt : Quaternion.Inverse(tr.rotation) * (pt - tr.position) / sc; q.remainingLifetime -= c.lifetimeLoss.Evaluate(k, R(q.randomSeed, 62)) * q.startLifetime; if (subEmitters.enabled) foreach (var u in subEmitters.list) if (u.type == ParticleSystemSubEmitterType.Collision) Child(u, q, v); if (c.sendCollisionMessages && what != null) { Runtime.Notify(what, "OnParticleCollision", gameObject); Runtime.Notify(gameObject, "OnParticleCollision", what); } return q.remainingLifetime > 0 && v.magnitude >= c.minKillSpeed; }
    
    internal float Size(in Particle q, float k) { float s = q.startSize * (1 + q.wobble); if (sizeOverLifetime.enabled) s *= sizeOverLifetime.size.Evaluate(k, R(q.randomSeed, 56)); if (sizeBySpeed.enabled) s *= sizeBySpeed.size.Evaluate(Mathf.InverseLerp(sizeBySpeed.range.x, sizeBySpeed.range.y, (q.velocity + q.extra).magnitude), R(q.randomSeed, 57)); return s; } internal Color Tint(in Particle q, float k) { var c = q.startColor; if (colorOverLifetime.enabled) c *= colorOverLifetime.color.Evaluate(k, R(q.randomSeed, 58)); if (colorBySpeed.enabled) c *= colorBySpeed.color.Evaluate(Mathf.InverseLerp(colorBySpeed.range.x, colorBySpeed.range.y, (q.velocity + q.extra).magnitude), R(q.randomSeed, 59)); return c; }
    /// The part of the picture a particle shows.
    internal Vector4 Tile(ref Particle q, float k) { var m = textureSheetAnimation; if (!m.enabled) return new(0, 0, 1, 1); int nx = Math.Max(1, m.numTilesX), ny = Math.Max(1, m.numTilesY); bool one = m.animation == ParticleSystemAnimationType.SingleRow; int n = one ? nx : nx * ny; float f = m.frameOverTime.Evaluate(Mathf.Repeat(k * m.cycleCount, 1.00001f), R(q.randomSeed, 64)) * n + m.startFrame.Evaluate(0, R(q.randomSeed, 65)); int i = Mathf.Clamp((int)f, 0, int.MaxValue - 1) % n; if (f >= n && f < n + 1 && m.startFrame.Zero) i = n - 1; if (one) { int row = m.rowIndex >= 0 ? m.rowIndex % ny : (int)(R(q.randomSeed, 66) * ny) % ny; i += row * nx; } return new((float)(i % nx) / nx, 1 - (float)(i / nx + 1) / ny, 1f / nx, 1f / ny); }
    void Lamps(int most) { int need = 0; if (most > 0 && lights.light != null) for (int i = 0; i < count && need < most; i++) { ref var q = ref ps[i]; if (R(q.randomSeed, 67) >= lights.ratio) continue; if (need == lamps.Count) { var g = new GameObject("particle light", (Scene)null); g.editorHidden = true; var n = new Light(); g.Attach(n); lamps.Add(n); Light.all.Add(n); } var l = lamps[need++]; float k = 1 - q.remainingLifetime / q.startLifetime; l.type = lights.light.type; l.shadows = LightShadows.None; l.color = lights.useParticleColor ? Tint(q, k) : lights.light.color; l.intensity = lights.light.intensity * lights.intensityMultiplier * l.color.a; l.range = lights.light.range * lights.rangeMultiplier; l.transform.position = World_ ? q.position : transform.position + transform.rotation * (q.position * Scale); } while (lamps.Count > need) { Light.all.Remove(lamps[^1]); lamps.RemoveAt(lamps.Count - 1); } }
    static readonly byte[] perm = MakePerm(); static byte[] MakePerm() { var r = new System.Random(7); var p = Enumerable.Range(0, 256).Select(i => (byte)i).OrderBy(_ => r.Next()).ToArray(); return p.Concat(p).ToArray(); } static float Grad(int h, float x, float y, float z) { h &= 15; float u = h < 8 ? x : y, v = h < 4 ? y : h is 12 or 14 ? x : z; return ((h & 1) == 0 ? u : -u) + ((h & 2) == 0 ? v : -v); }
    /// Smooth noise around zero.
    public static float Noise(Vector3 c) { int X = (int)MathF.Floor(c.x), Y = (int)MathF.Floor(c.y), Z = (int)MathF.Floor(c.z); float x = c.x - X, y = c.y - Y, z = c.z - Z; X &= 255; Y &= 255; Z &= 255; static float F(float t) => t * t * t * (t * (t * 6 - 15) + 10); float u = F(x), v = F(y), w = F(z); int A = perm[X] + Y, AA = perm[A & 255] + Z, AB = perm[A + 1 & 255] + Z, B = perm[X + 1 & 255] + Y, BA = perm[B & 255] + Z, BB = perm[B + 1 & 255] + Z; float L(float a, float b, float t) => a + (b - a) * t; return L(L(L(Grad(perm[AA & 255], x, y, z), Grad(perm[BA & 255], x - 1, y, z), u), L(Grad(perm[AB & 255], x, y - 1, z), Grad(perm[BB & 255], x - 1, y - 1, z), u), v), L(L(Grad(perm[AA + 1 & 255], x, y, z - 1), Grad(perm[BA + 1 & 255], x - 1, y, z - 1), u), L(Grad(perm[AB + 1 & 255], x, y - 1, z - 1), Grad(perm[BB + 1 & 255], x - 1, y - 1, z - 1), u), v), w); }
    internal override void Added() { if (gameObject.GetComponent<ParticleSystemRenderer>() == null) gameObject.AddComponent<ParticleSystemRenderer>(); }

    private readonly HashSet<uint> within = new HashSet<uint>();

    private readonly List<uint>[] met = new List<uint>[4]
    {
        new List<uint>(),
        new List<uint>(),
        new List<uint>(),
        new List<uint>()
    };

    private Dictionary<uint, Vector4>[] own;

    public bool has3DParticleRotations => false;

    public bool hasNonUniformParticleSizes => false;

    public bool proceduralSimulationSupported => false;

    [Show]
    public LifetimeByEmitterSpeedModule lifetimeByEmitterSpeed { get; set; } = new LifetimeByEmitterSpeedModule();

    [Show]
    public ExternalForcesModule externalForces { get; set; } = new ExternalForcesModule();

    [Show]
    public CustomDataModule customData { get; set; } = new CustomDataModule();

    [Show]
    public TriggerModule trigger { get; set; } = new TriggerModule();

    public Trails GetTrails()
    {
        Trails trails = new Trails();
        foreach (Track track in tracks)
        {
            trails.l.Add((new List<(Vector3, float)>(track.pts), track.color, track.size, track.life));
        }
        return trails;
    }

    public void SetTrails(Trails t)
    {
        tracks.Clear();
        foreach (var item in t.l)
        {
            Track track = new Track
            {
                color = item.c,
                size = item.size,
                life = item.life
            };
            track.pts.AddRange(item.p);
            tracks.Add(track);
        }
    }

    private void Touch()
    {
        List<uint>[] array = met;
        for (int i = 0; i < array.Length; i++)
        {
            array[i].Clear();
        }
        bool call = false;
        int num = count - 1;
        while (num >= 0)
        {
            Particle q = ps[num];
            Vector3 vector = (World_ ? q.position : (transform.position + transform.rotation * (q.position * Scale)));
            float num2 = q.startSize * 0.5f * trigger.radiusScale;
            bool flag = false;
            foreach (Collider collider in trigger.colliders)
            {
                if ((object)collider != null && !collider.destroyed && collider.isActiveAndEnabled && (collider.ClosestPoint(vector) - vector).sqrMagnitude <= num2 * num2)
                {
                    flag = true;
                    break;
                }
            }
            bool flag2 = within.Contains(q.randomSeed);
            if (flag)
            {
                within.Add(q.randomSeed);
            }
            else
            {
                within.Remove(q.randomSeed);
            }
            (ParticleSystemTriggerEventType?, ParticleSystemTriggerEventType) tuple = (flag ? (flag2 ? ((ParticleSystemTriggerEventType?)null) : new ParticleSystemTriggerEventType?(ParticleSystemTriggerEventType.Enter), ParticleSystemTriggerEventType.Inside) : (flag2 ? new ParticleSystemTriggerEventType?(ParticleSystemTriggerEventType.Exit) : ((ParticleSystemTriggerEventType?)null), ParticleSystemTriggerEventType.Outside));
            bool kill = false;
            var (particleSystemTriggerEventType, _) = tuple;
            if (particleSystemTriggerEventType.HasValue)
            {
                ParticleSystemTriggerEventType valueOrDefault = particleSystemTriggerEventType.GetValueOrDefault();
                Do(valueOrDefault);
            }
            Do(tuple.Item2);
            if (kill)
            {
                ps[num].remainingLifetime = -1f;
            }
            num--;
            void Do(ParticleSystemTriggerEventType e)
            {
                switch (e switch
                {
                    ParticleSystemTriggerEventType.Inside => trigger.inside, 
                    ParticleSystemTriggerEventType.Outside => trigger.outside, 
                    ParticleSystemTriggerEventType.Enter => trigger.enter, 
                    _ => trigger.exit, 
                })
                {
                case ParticleSystemOverlapAction.Kill:
                    kill = true;
                    break;
                case ParticleSystemOverlapAction.Callback:
                    met[(int)e].Add(q.randomSeed);
                    call = true;
                    break;
                }
            }
        }
        if (call && Runtime.isPlaying)
        {
            Runtime.Notify(gameObject, "OnParticleTrigger", null);
        }
    }

    public int GetTriggerParticles(ParticleSystemTriggerEventType e, List<Particle> to)
    {
        to.Clear();
        HashSet<uint> hashSet = met[(int)e].ToHashSet();
        for (int i = 0; i < count; i++)
        {
            if (hashSet.Contains(ps[i].randomSeed))
            {
                to.Add(ps[i]);
            }
        }
        return to.Count;
    }

    public void SetTriggerParticles(ParticleSystemTriggerEventType e, List<Particle> from)
    {
        Dictionary<uint, Particle> dictionary = from.ToDictionary((Particle p) => p.randomSeed);
        for (int num = 0; num < count; num++)
        {
            if (dictionary.TryGetValue(ps[num].randomSeed, out var value))
            {
                ps[num] = value;
            }
        }
    }

    public int GetCustomParticleData(List<Vector4> to, int stream = 0)
    {
        to.Clear();
        for (int i = 0; i < count; i++)
        {
            ref Particle reference = ref ps[i];
            Dictionary<uint, Vector4>[] array = own;
            Dictionary<uint, Vector4> dictionary = ((array != null) ? array[stream] : null);
            if (dictionary != null && dictionary.TryGetValue(reference.randomSeed, out var value))
            {
                to.Add(value);
                continue;
            }
            float num = 1f - reference.remainingLifetime / reference.startLifetime;
            uint seed = reference.randomSeed;
            CustomDataModule customDataModule = customData;
            if (!customDataModule.enabled)
            {
                to.Add(default);
            }
            else if (stream == 0)
            {
                to.Add(new Vector4(customDataModule.x1.Evaluate(num, R(seed, 70u)), customDataModule.y1.Evaluate(num, R(seed, 71u)), customDataModule.z1.Evaluate(num, R(seed, 72u)), customDataModule.w1.Evaluate(num, R(seed, 73u))));
            }
            else
            {
                to.Add(customDataModule.color2.Evaluate(num, R(seed, 74u)));
            }
        }
        return count;
    }

    public void SetCustomParticleData(List<Vector4> from, int stream = 0)
    {
        if (own == null)
        {
            own = new Dictionary<uint, Vector4>[2];
        }
        Dictionary<uint, Vector4> dictionary = (own[stream] = new Dictionary<uint, Vector4>());
        for (int i = 0; i < count && i < from.Count; i++)
        {
            dictionary[ps[i].randomSeed] = from[i];
        }
    }

    private void TrailStep(float dt)
    {
        foreach (Track track2 in tracks)
        {
            track2.used = false;
        }
        for (int i = 0; i < count; i++)
        {
            ref Particle reference = ref ps[i];
            if (reference.trail < 0 || reference.trail >= tracks.Count)
            {
                continue;
            }
            Track track = tracks[reference.trail];
            track.used = true;
            Vector3 vector = (World_ ? reference.position : (transform.position + transform.rotation * (reference.position * Scale)));
            if (track.pts.Count != 0)
            {
                List<(Vector3 p, float t)> pts = track.pts;
                if (!((pts[pts.Count - 1].p - vector).magnitude >= trails.minVertexDistance))
                {
                    List<(Vector3 p, float t)> pts2 = track.pts;
                    int index = pts2.Count - 1;
                    (Vector3 p, float t) value;
                    if (track.pts.Count != 1)
                    {
                        List<(Vector3 p, float t)> pts3 = track.pts;
                        value = pts3[pts3.Count - 1];
                    }
                    else
                    {
                        value = (p: vector, t: track.pts[0].t);
                    }
                    pts2[index] = value;
                    goto IL_0181;
                }
            }
            track.pts.Add((vector, totalTime));
            goto IL_0181;
            IL_0181:
            float k = 1f - reference.remainingLifetime / reference.startLifetime;
            track.color = (trails.inheritParticleColor ? Tint(in reference, k) : Color.white);
            track.color *= trails.colorOverLifetime.Evaluate(k, R(reference.randomSeed, 63u));
            track.size = (trails.sizeAffectsWidth ? (Size(in reference, k) * (World_ ? 1f : Scale)) : 1f);
        }
        bool flag = false;
        foreach (Track track3 in tracks)
        {
            int j;
            for (j = 0; j < track3.pts.Count && totalTime - track3.pts[j].t > track3.life; j++)
            {
            }
            if (j > 0)
            {
                track3.pts.RemoveRange(0, j);
            }
            if (!track3.used && track3.pts.Count == 0)
            {
                flag = true;
            }
        }
        if (!flag)
        {
            return;
        }
        int[] array = new int[tracks.Count];
        int num = 0;
        for (int l = 0; l < tracks.Count; l++)
        {
            if (!tracks[l].used && tracks[l].pts.Count == 0)
            {
                array[l] = -1;
                continue;
            }
            array[l] = num;
            tracks[num++] = tracks[l];
        }
        tracks.RemoveRange(num, tracks.Count - num);
        for (int m = 0; m < count; m++)
        {
            if (ps[m].trail >= 0)
            {
                ps[m].trail = ((ps[m].trail < array.Length) ? array[ps[m].trail] : (-1));
            }
        }
    }

    public sealed class Trails
    {
        internal List<(List<(Vector3, float)> p, Color c, float size, float life)> l = new List<(List<(Vector3, float)>, Color, float, float)>();

        public int capacity { get; set; }
    }

    [Serializable]
    public class TriggerModule : Module
    {
        public List<Collider> colliders = new List<Collider>();

        public ParticleSystemOverlapAction inside = ParticleSystemOverlapAction.Kill;

        public ParticleSystemOverlapAction outside;

        public ParticleSystemOverlapAction enter;

        public ParticleSystemOverlapAction exit;

        [Min(0f)]
        public float radiusScale = 1f;

        public int colliderCount => colliders.Count;

        public void AddCollider(Collider c)
        {
            colliders.Add(c);
        }

        public void SetCollider(int i, Collider c)
        {
            while (colliders.Count <= i)
            {
                colliders.Add(null);
            }
            colliders[i] = c;
        }

        public Collider GetCollider(int i)
        {
            if (i >= colliders.Count)
            {
                return null;
            }
            return colliders[i];
        }

        public void RemoveCollider(int i)
        {
            colliders.RemoveAt(i);
        }

        public void RemoveCollider(Collider c)
        {
            colliders.Remove(c);
        }
    }

    [Serializable]
    public class ExternalForcesModule : Module
    {
        public float multiplier = 1f;

        public LayerMask influenceMask = -1;

        [Tooltip("Empty means every field on the chosen layers")]
        public List<ParticleSystemForceField> fields = new List<ParticleSystemForceField>();

        public int influenceCount => fields.Count;

        public void AddInfluence(ParticleSystemForceField f)
        {
            fields.Add(f);
        }

        public void RemoveInfluence(ParticleSystemForceField f)
        {
            fields.Remove(f);
        }

        public void RemoveAllInfluences()
        {
            fields.Clear();
        }
    }

    [Serializable]
    public class LifetimeByEmitterSpeedModule : Module
    {
        [Tooltip("The life is multiplied by this")]
        public MinMaxCurve curve = new MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.5f));

        public Vector2 range = new Vector2(0f, 10f);
    }

    [Serializable]
    public class CustomDataModule : Module
    {
        public MinMaxCurve x1 = 0f;

        public MinMaxCurve y1 = 0f;

        public MinMaxCurve z1 = 0f;

        public MinMaxCurve w1 = 0f;

        public MinMaxGradient color2 = new MinMaxGradient(Color.white);
    }
}
/// Pieces that are made again for every camera, such as particles and ribbons.
[StructLayout(LayoutKind.Sequential, Pack = 4)] struct FlowV { public Vector3 p, n; public Vector2 uv; public Color c; }
sealed class FlowMesh { public FlowV[] v = new FlowV[1024]; public int[] i = new int[1536]; public int nv, ni; public void Clear() => nv = ni = 0; public int Room(int a, int b) { if (nv + a > v.Length) Array.Resize(ref v, Math.Max(nv + a, v.Length * 2)); if (ni + b > i.Length) Array.Resize(ref i, Math.Max(ni + b, i.Length * 2)); return nv; }
    public void Quad(Vector3 c, Vector3 x, Vector3 y, Vector3 n, in Vector4 t, Color k) { int s = Room(4, 6); v[s] = new() { p = c - x - y, n = n, uv = new(t.x, t.y), c = k }; v[s + 1] = new() { p = c - x + y, n = n, uv = new(t.x, t.y + t.w), c = k }; v[s + 2] = new() { p = c + x + y, n = n, uv = new(t.x + t.z, t.y + t.w), c = k }; v[s + 3] = new() { p = c + x - y, n = n, uv = new(t.x + t.z, t.y), c = k }; nv += 4; i[ni] = s; i[ni + 1] = s + 1; i[ni + 2] = s + 2; i[ni + 3] = s; i[ni + 4] = s + 2; i[ni + 5] = s + 3; ni += 6; }
    /// A band through the points that turns to the camera, or lies flat along an axis.
     
    public void Ribbon(List<Vector3> pts, Func<float, float> width, Func<float, Color> color, in RenderPipeline.View w, Vector3? face, LineTextureMode tex, bool loop, int caps = 0, Vector2? ts = null)
    {
        Vector2 vector = ts ?? Vector2.one;
        int count = pts.Count;
        if (count < 2)
        {
            return;
        }
        float num = 0f;
        for (int i = 1; i < count; i++)
        {
            num += (pts[i] - pts[i - 1]).magnitude;
        }
        if (loop)
        {
            num += (pts[0] - pts[count - 1]).magnitude;
        }
        if (num < 1E-06f)
        {
            return;
        }
        int num2 = (loop ? (count + 1) : count);
        int num3 = Room(num2 * 2, (num2 - 1) * 6);
        float num4 = 0f;
        for (int j = 0; j < num2; j++)
        {
            Vector3 vector2 = pts[j % count];
            Vector3 vector3;
            if (j > 0)
            {
                vector3 = pts[(j - 1) % count];
            }
            else
            {
                vector3 = (loop ? pts[count - 1] : vector2);
            }
            Vector3 vector4;
            if (j < num2 - 1)
            {
                vector4 = pts[(j + 1) % count];
            }
            else
            {
                vector4 = (loop ? pts[1 % count] : vector2);
            }
            if (j > 0)
            {
                num4 += (vector2 - vector3).magnitude;
            }
            Vector3 normalized = (vector2 - vector3).normalized;
            Vector3 normalized2 = (vector4 - vector2).normalized;
            Vector3 vector5 = normalized + normalized2;
            if (vector5.sqrMagnitude < 1E-08f)
            {
                vector5 = ((normalized2 != Vector3.zero) ? normalized2 : normalized);
            }
            vector5 = vector5.normalized;
            Vector3 vector6 = face ?? (w.ortho ? w.forward : (vector2 - w.eye).normalized);
            Vector3 normalized3 = Vector3.Cross(vector5, vector6).normalized;
            if (normalized3 == Vector3.zero)
            {
                normalized3 = Vector3.Cross(vector5, Vector3.up).normalized;
            }
            float num5 = num4 / num;
            float num6 = width(num5) * 0.5f;
            if (normalized != Vector3.zero && normalized2 != Vector3.zero)
            {
                float b = Vector3.Dot(vector5, normalized2);
                num6 /= Mathf.Max(0.35f, b);
            }
            float x = vector.x;
            float num7;
            switch (tex)
            {
            case LineTextureMode.Tile:
            case LineTextureMode.Static:
                num7 = num4;
                break;
            case LineTextureMode.DistributePerSegment:
                num7 = (float)j / ((float)num2 - 1f);
                break;
            case LineTextureMode.RepeatPerSegment:
                num7 = j;
                break;
            default:
                num7 = num5;
                break;
            }
            float x2 = x * num7;
            Color c = color(num5);
            v[num3 + j * 2] = new FlowV
            {
                p = vector2 + normalized3 * num6,
                n = -vector6,
                uv = new Vector2(x2, vector.y),
                c = c
            };
            v[num3 + j * 2 + 1] = new FlowV
            {
                p = vector2 - normalized3 * num6,
                n = -vector6,
                uv = new Vector2(x2, 0f),
                c = c
            };
            if (j > 0)
            {
                int num8 = num3 + j * 2;
                this.i[ni++] = num8 - 2;
                this.i[ni++] = num8;
                this.i[ni++] = num8 - 1;
                this.i[ni++] = num8 - 1;
                this.i[ni++] = num8;
                this.i[ni++] = num8 + 1;
            }
        }
        nv += num2 * 2;
        if (caps > 0 && !loop)
        {
            Cap(pts[0], pts[0] - pts[1], v[num3], v[num3 + 1], caps);
            Cap(pts[pts.Count - 1], pts[pts.Count - 1] - pts[pts.Count - 2], v[num3 + num2 * 2 - 2], v[num3 + num2 * 2 - 1], caps);
        }
    }

    private void Cap(Vector3 c, Vector3 d, FlowV a, FlowV b, int n)
    {
        d = d.normalized;
        Vector3 vector = (a.p - b.p) * 0.5f;
        float magnitude = vector.magnitude;
        int num = Room(n + 3, (n + 1) * 3);
        FlowV[] array = v;
        FlowV flowV = a;
        flowV.p = c;
        flowV.uv = new Vector2(a.uv.x, 0.5f);
        array[num] = flowV;
        for (int i = 0; i <= n + 1; i++)
        {
            float x = (float)Math.PI * (float)i / (float)(n + 1);
            float num2 = MathF.Cos(x);
            FlowV[] array2 = v;
            int num3 = num + 1 + i;
            flowV = a;
            flowV.p = c + vector * num2 + d * (magnitude * MathF.Sin(x));
            flowV.uv = new Vector2(a.uv.x, 0.5f + 0.5f * num2);
            array2[num3] = flowV;
            if (i > 0)
            {
                this.i[ni++] = num;
                this.i[ni++] = num + i;
                this.i[ni++] = num + i + 1;
            }
        }
        nv += n + 3;
    }

    public void Give(Mesh m, Matrix4x4 to)
    {
        m.Clear();
        m.vertices = (from q in v.AsSpan(0, nv).ToArray()
            select to.MultiplyPoint3x4(q.p)).ToArray();
        m.normals = (from q in v.AsSpan(0, nv).ToArray()
            select to.MultiplyVector(q.n).normalized).ToArray();
        m.uv = (from q in v.AsSpan(0, nv).ToArray()
            select q.uv).ToArray();
        m.colors = (from q in v.AsSpan(0, nv).ToArray()
            select q.c).ToArray();
        m.triangles = i.AsSpan(0, ni).ToArray();
    }
}
public enum LineTextureMode
{
    Stretch,
    Tile,
    DistributePerSegment,
    RepeatPerSegment,
    Static
} public enum LineAlignment { View, TransformZ }
public abstract class FlowRenderer : Renderer { internal override Mesh DrawMesh => null; internal virtual int Parts => 1; internal virtual Material PartMaterial(int i) => sharedMaterial == null ? RenderPipeline.DotMat : sharedMaterial; internal abstract void Fill(int part, in RenderPipeline.View v, FlowMesh m); internal virtual bool Any => true; 
    internal static List<Vector3> Round(List<Vector3> p, int n, Func<float, float> width, bool loop)
    {
        if (n <= 0 || p.Count < 3)
        {
            return p;
        }
        List<Vector3> list = new List<Vector3>(p.Count * (n + 1));
        int count = p.Count;
        for (int i = 0; i < count; i++)
        {
            if (!loop && (i == 0 || i == count - 1))
            {
                list.Add(p[i]);
                continue;
            }
            Vector3 vector = p[(i + count - 1) % count] - p[i];
            Vector3 vector2 = p[(i + 1) % count] - p[i];
            float magnitude = vector.magnitude;
            float magnitude2 = vector2.magnitude;
            if (magnitude < 1E-05f || magnitude2 < 1E-05f || Vector3.Dot(vector, vector2) < -0.9995f * magnitude * magnitude2)
            {
                list.Add(p[i]);
                continue;
            }
            float num = Mathf.Min(width((float)i / (float)(count - 1)) * 0.5f, Mathf.Min(magnitude, magnitude2) * 0.5f);
            Vector3 a = p[i] + vector / magnitude * num;
            Vector3 b = p[i] + vector2 / magnitude2 * num;
            for (int j = 0; j <= n + 1; j++)
            {
                float t = (float)j / ((float)n + 1f);
                list.Add(Vector3.Lerp(Vector3.Lerp(a, p[i], t), Vector3.Lerp(p[i], b, t), t));
            }
        }
        return list;
    }

    internal void Bake(Mesh m, Camera c, bool local)
    {
        if ((object)c == null)
        {
            c = Camera.main;
        }
        RenderPipeline.View v = ((c != null) ? RenderPipeline.From(c) : new RenderPipeline.View
        {
            eye = new Vector3(0f, 0f, -10f),
            forward = Vector3.forward
        });
        FlowMesh flowMesh = new FlowMesh();
        Fill(0, in v, flowMesh);
        flowMesh.Give(m, local ? Matrix4x4.identity : transform.worldToLocalMatrix);
    }
}
[DisallowMultipleComponent, RequireComponent(typeof(ParticleSystem))] public sealed class ParticleSystemRenderer : FlowRenderer {
    [Show] public ParticleSystemRenderMode renderMode { get; set; } [Show] public Mesh mesh { get; set; } [Show] public ParticleSystemSortMode sortMode { get; set; } [Show] public float lengthScale { get; set; } = 2; [Show] public float velocityScale { get; set; } [Show] public Vector3 pivot { get; set; } [Show, Range(0, 1), Tooltip("The largest part of the screen's height one particle may cover")] public float maxParticleSize { get; set; } = .5f; [Show] public Material trailMaterial { get; set; } ParticleSystem s; ParticleSystem S => s ??= GetComponent<ParticleSystem>(); internal override bool Any => S is { } x && x != null && (x.count > 0 || x.tracks.Count > 0); internal override int Parts => S is { trails.enabled: true } ? 2 : 1; internal override Material PartMaterial(int i) => i == 1 && trailMaterial != null ? trailMaterial : i == 1 ? RenderPipeline.GlowMat : base.PartMaterial(i);
    public override Bounds bounds { get { var x = S; if (x == null || x.count == 0 && x.tracks.Count == 0) return new(transform.position, Vector3.zero); bool w = x.main.simulationSpace == ParticleSystemSimulationSpace.World; Vector3 a = Vector3.one * float.MaxValue, b = -a; float big = 0; for (int i = 0; i < x.count; i++) { var p = x.ps[i].position; a = Vector3.Min(a, p); b = Vector3.Max(b, p); big = Mathf.Max(big, x.ps[i].startSize); } var r = new Bounds(); if (x.count > 0) { r.SetMinMax(a, b); r.Expand(big * 3); if (!w) r = r.Transformed(Space(x)); } else r = new(transform.position, Vector3.zero); foreach (var t in x.tracks) foreach (var (p, _) in t.pts) r.Encapsulate(p); if (renderMode == ParticleSystemRenderMode.Stretch) r.Expand(10); return r; } } static Matrix4x4 Space(ParticleSystem x) { var t = x.transform; float k = x.main.scalingMode == ParticleSystemScalingMode.Shape ? 1 : (x.main.scalingMode == ParticleSystemScalingMode.Local ? t.localScale : t.lossyScale) is var q ? (MathF.Abs(q.x) + MathF.Abs(q.y) + MathF.Abs(q.z)) / 3 : 1; return Matrix4x4.TRS(t.position, t.rotation, Vector3.one * k); }
    static (float d, int i)[] order = new (float, int)[256]; static readonly List<Vector3> line = new(); internal override void Fill(int part, in RenderPipeline.View v, FlowMesh m) { var x = S; if (part == 1) { var tr = x.trails; foreach (var t in x.tracks) { if (t.pts.Count < 2) continue; line.Clear(); for (int i = t.pts.Count - 1; i >= 0; i--) line.Add(t.pts[i].p); m.Ribbon(line, f => tr.widthOverTrail.Evaluate(f) * t.size, f => (t.color * tr.colorOverTrail.Evaluate(f)).linear, v, null, LineTextureMode.Stretch, false); } return; } if (renderMode == ParticleSystemRenderMode.None) return; int n = x.count; if (order.Length < n) order = new (float, int)[Math.Max(n, order.Length * 2)]; bool w = x.main.simulationSpace == ParticleSystemSimulationSpace.World; var sp = w ? Matrix4x4.identity : Space(x); float sc = w ? 1 : sp.MultiplyVector(Vector3.right).magnitude; for (int i = 0; i < n; i++) { ref var q = ref x.ps[i]; order[i] = (sortMode switch { ParticleSystemSortMode.OldestInFront => q.startLifetime - q.remainingLifetime, ParticleSystemSortMode.YoungestInFront => q.remainingLifetime - q.startLifetime, ParticleSystemSortMode.Distance => -Vector3.Dot(sp.MultiplyPoint3x4(q.position) - v.eye, v.forward), _ => 0 }, i); } if (sortMode != ParticleSystemSortMode.None) Array.Sort(order, 0, n, Comparer<(float d, int i)>.Create(static (a, b) => a.d.CompareTo(b.d)));
        var iv = v.view.inverse; Vector3 rt = iv.GetColumn(0), up = iv.GetColumn(1); rt = rt.normalized; up = up.normalized; float half = v.ortho ? 0 : 1 / v.proj.m11; bool stretch = renderMode == ParticleSystemRenderMode.Stretch; for (int o = 0; o < n; o++) { ref var q = ref x.ps[order[o].i]; float k = 1 - q.remainingLifetime / q.startLifetime, size = x.Size(q, k) * sc; var c = x.Tint(q, k).linear; if (size <= 0 || c.a <= 0) continue; var p = sp.MultiplyPoint3x4(q.position); var tile = x.Tile(ref q, k); if (renderMode == ParticleSystemRenderMode.Mesh) { Solid(m, p, (w ? Quaternion.identity : transform.rotation) * Quaternion.AngleAxis(q.rotation, new Vector3(ParticleSystem.R(q.randomSeed, 70) - .5f, ParticleSystem.R(q.randomSeed, 71) - .5f, ParticleSystem.R(q.randomSeed, 72) - .5f).normalized), size, tile, c); continue; } if (half > 0) { float far = Vector3.Dot(p - v.eye, v.forward) * half * 2 * maxParticleSize; if (far > 0 && size > far) size = far; } Vector3 a = rt, b = up; if (renderMode == ParticleSystemRenderMode.HorizontalBillboard) { a = Vector3.right; b = Vector3.forward; } else if (renderMode == ParticleSystemRenderMode.VerticalBillboard) { b = Vector3.up; a = Vector3.Cross(b, v.forward).normalized; if (a == Vector3.zero) a = Vector3.right; } var nr = -v.forward; if (stretch) { var vel = sp.MultiplyVector(q.velocity + q.extra); var look = v.ortho ? v.forward : (p - v.eye).normalized; var d = vel - look * Vector3.Dot(vel, look); float sv = vel.magnitude; if (d.sqrMagnitude > 1e-8f) { d = d.normalized; float l = size * lengthScale + sv * velocityScale; var side = Vector3.Cross(d, look).normalized; m.Quad(p - d * ((l - size) * .5f), side * (size * .5f), d * (l * .5f), nr, tile, c); continue; } } if (q.rotation != 0) { float an = -q.rotation * Mathf.Deg2Rad, cs = MathF.Cos(an), sn = MathF.Sin(an); (a, b) = (a * cs + b * sn, b * cs - a * sn); } if (pivot != Vector3.zero) p += (a * pivot.x + b * pivot.y) * size; m.Quad(p, a * (size * .5f), b * (size * .5f), nr, tile, c); } }
    void Solid(FlowMesh m, Vector3 p, Quaternion r, float s, in Vector4 t, Color c) { var e = mesh == null ? Mesh.Builtin(PrimitiveType.Cube) : mesh; var v = e.vertices; var n = e.normals; var u = e.uv; var tr = e.triangles; int at = m.Room(v.Length, tr.Length); for (int i = 0; i < v.Length; i++) m.v[at + i] = new() { p = p + r * (v[i] * s), n = i < n.Length ? r * n[i] : Vector3.up, uv = i < u.Length ? new(t.x + u[i].x * t.z, t.y + u[i].y * t.w) : default, c = c }; for (int i = 0; i < tr.Length; i++) m.i[m.ni + i] = at + tr[i]; m.nv += v.Length; m.ni += tr.Length; }
}
/// A line through points.
public sealed class LineRenderer : FlowRenderer { [Show] public bool loop { get; set; } [Show] public List<Vector3> positions { get; set; } = new() { Vector3.zero, new(0, 0, 1) }; [Show] public bool useWorldSpace { get; set; } = true; [Show, Min(0)] public float widthMultiplier { get; set; } = .1f; [Show] public AnimationCurve widthCurve { get; set; } = new(new Keyframe(0, 1)); [Show] public Gradient colorGradient { get; set; } = new(); [Show] public LineAlignment alignment { get; set; } [Show] public LineTextureMode textureMode { get; set; }
    public int positionCount { get => positions.Count; set { while (positions.Count < value) positions.Add(default); while (positions.Count > Math.Max(0, value)) positions.RemoveAt(positions.Count - 1); } } public void SetPosition(int i, Vector3 p) => positions[i] = p; public Vector3 GetPosition(int i) => positions[i]; public void SetPositions(Vector3[] p) { for (int i = 0; i < Math.Min(p.Length, positions.Count); i++) positions[i] = p[i]; } public int GetPositions(Vector3[] p) { int n = Math.Min(p.Length, positions.Count); for (int i = 0; i < n; i++) p[i] = positions[i]; return n; } public float startWidth { get => widthMultiplier * widthCurve.Evaluate(0); set => Ends(value, endWidth); } public float endWidth { get => widthMultiplier * widthCurve.Evaluate(1); set => Ends(startWidth, value); } void Ends(float a, float b) { widthMultiplier = 1; widthCurve = AnimationCurve.Linear(0, a, 1, b); } public Color startColor { get => colorGradient.Evaluate(0); set => Tips(value, endColor); } public Color endColor { get => colorGradient.Evaluate(1); set => Tips(startColor, value); } void Tips(Color a, Color b) => colorGradient = new() { colors = { [0] = new(a, 0), [1] = new(b, 1) }, alphas = { [0] = new(a.a, 0), [1] = new(b.a, 1) } };
    static readonly List<Vector3> pts = new(); internal override Material PartMaterial(int i) => sharedMaterial == null ? RenderPipeline.GlowMat : sharedMaterial; internal override bool Any => positions.Count > 1; public override Bounds bounds { get { if (positions.Count == 0) return new(transform.position, Vector3.zero); Vector3 a = positions[0], b = a; foreach (var p in positions) { a = Vector3.Min(a, p); b = Vector3.Max(b, p); } var r = new Bounds(); r.SetMinMax(a, b); if (!useWorldSpace) r = r.Transformed(transform.localToWorldMatrix); r.Expand(widthMultiplier * 2); return r; } } internal override void Fill(int part, in RenderPipeline.View v, FlowMesh m)
{
    pts.Clear();
    foreach (Vector3 position in positions)
    {
        pts.Add(useWorldSpace ? position : transform.TransformPoint(position));
    }
    m.Ribbon(FlowRenderer.Round(pts, numCornerVertices, (float f) => widthCurve.Evaluate(f) * widthMultiplier, loop), (float f) => widthCurve.Evaluate(f) * widthMultiplier, (float f) => colorGradient.Evaluate(f).linear, in v, (alignment == LineAlignment.TransformZ) ? new Vector3?(transform.forward) : ((Vector3?)null), textureMode, loop, numCapVertices, textureScale);
} 
    [Show]
    [Range(0f, 16f)]
    [Tooltip("More makes bends rounder")]
    public int numCornerVertices { get; set; }

    [Show]
    [Range(0f, 16f)]
    [Tooltip("More makes the ends rounder")]
    public int numCapVertices { get; set; }

    [Show]
    public Vector2 textureScale { get; set; } = Vector2.one;

    public void SetPositions(List<Vector3> p)
    {
        SetPositions(p.ToArray());
    }

    public void Simplify(float tolerance)
    {
        List<Vector3> o = new List<Vector3>();
        LineUtility.Simplify(positions, tolerance, o);
        positions = o;
    }

    public void BakeMesh(Mesh m, Camera c = null, bool useTransform = false)
    {
        Bake(m, c, useTransform);
    }
}
/// A band left behind a moving object.
public sealed class TrailRenderer : FlowRenderer { [Show, Min(0)] public float time { get; set; } = 5; [Show, Min(.0001f)] public float minVertexDistance { get; set; } = .1f; [Show] public bool emitting { get; set; } = true; [Show] public bool autodestruct { get; set; } [Show, Min(0)] public float widthMultiplier { get; set; } = 1; [Show] public AnimationCurve widthCurve { get; set; } = new(new Keyframe(0, 1)); [Show] public Gradient colorGradient { get; set; } = new(); [Show] public LineAlignment alignment { get; set; } [Show] public LineTextureMode textureMode { get; set; } readonly List<(Vector3 p, float t)> way = new(); internal static readonly List<TrailRenderer> trails = new(); float now; bool moved; internal override void Enter() { base.Enter(); trails.Add(this); way.Clear(); } internal override void Leave() { base.Leave(); trails.Remove(this); } public void Clear() => way.Clear(); public int positionCount => way.Count; public Vector3 GetPosition(int i) => way[i].p; public float startWidth { get => widthMultiplier * widthCurve.Evaluate(0); set { float e = endWidth; widthMultiplier = 1; widthCurve = AnimationCurve.Linear(0, value, 1, e); } } public float endWidth { get => widthMultiplier * widthCurve.Evaluate(1); set { float s = startWidth; widthMultiplier = 1; widthCurve = AnimationCurve.Linear(0, s, 1, value); } } public Color startColor { get => colorGradient.Evaluate(0); set { colorGradient.colors[0] = new(value, 0); colorGradient.alphas[0] = new(value.a, 0); } } public Color endColor { get => colorGradient.Evaluate(1); set { colorGradient.colors[^1] = new(value, 1); colorGradient.alphas[^1] = new(value.a, 1); } }
    internal static void TickAll(float dt) { foreach (var t in trails.ToArray()) t.Tick(dt); } void Tick(float dt) { now += dt; var p = transform.position; int n = 0; while (n < way.Count && now - way[n].t > time) n++; if (n > 0) way.RemoveRange(0, n); if (emitting && enabled && (way.Count == 0 || (way[^1].p - p).magnitude >= minVertexDistance)) { way.Add((p, now)); moved |= way.Count > 1; } if (autodestruct && moved && way.Count <= 1) Object.Destroy(gameObject); }
    static readonly List<Vector3> pts = new(); internal override Material PartMaterial(int i) => sharedMaterial == null ? RenderPipeline.GlowMat : sharedMaterial; internal override bool Any => way.Count > 0; public override Bounds bounds { get { var r = new Bounds(transform.position, Vector3.zero); foreach (var (p, _) in way) r.Encapsulate(p); r.Expand(widthMultiplier * 2); return r; } } internal override void Fill(int part, in RenderPipeline.View v, FlowMesh m)
{
    pts.Clear();
    if (emitting)
    {
        pts.Add(transform.position);
    }
    for (int num = way.Count - 1; num >= 0; num--)
    {
        if (pts.Count != 0)
        {
            List<Vector3> list = pts;
            if (!((list[list.Count - 1] - way[num].p).sqrMagnitude > 1E-08f))
            {
                continue;
            }
        }
        pts.Add(way[num].p);
    }
    m.Ribbon(FlowRenderer.Round(pts, numCornerVertices, (float f) => widthCurve.Evaluate(f) * widthMultiplier, loop: false), (float f) => widthCurve.Evaluate(f) * widthMultiplier, (float f) => colorGradient.Evaluate(f).linear, in v, (alignment == LineAlignment.TransformZ) ? new Vector3?(transform.forward) : ((Vector3?)null), textureMode, loop: false, numCapVertices, textureScale);
} 
    [Show]
    [Range(0f, 16f)]
    [Tooltip("More makes bends rounder")]
    public int numCornerVertices { get; set; }

    [Show]
    [Range(0f, 16f)]
    [Tooltip("More makes the ends rounder")]
    public int numCapVertices { get; set; }

    [Show]
    public Vector2 textureScale { get; set; } = Vector2.one;

    public void AddPosition(Vector3 p)
    {
        way.Add((p, now));
    }

    public void AddPositions(Vector3[] p)
    {
        foreach (Vector3 p2 in p)
        {
            AddPosition(p2);
        }
    }

    public void SetPosition(int i, Vector3 p)
    {
        way[i] = (p, way[i].t);
    }

    public void SetPositions(Vector3[] p)
    {
        for (int i = 0; i < Math.Min(p.Length, way.Count); i++)
        {
            way[i] = (p[i], way[i].t);
        }
    }

    public int GetPositions(Vector3[] p)
    {
        int num = Math.Min(p.Length, way.Count);
        for (int i = 0; i < num; i++)
        {
            p[i] = way[i].p;
        }
        return num;
    }

    public int GetVisiblePositions(Vector3[] p)
    {
        return GetPositions(p);
    }

    public void BakeMesh(Mesh m, Camera c = null, bool useTransform = false)
    {
        Bake(m, c, useTransform);
    }
}
public static partial class RenderPipeline {
    static Material dotMat, glowMat; static Texture2D dotTex; /// The soft round dot particles use when they have no material.
    public static Texture2D DotTexture { get { if (dotTex is null) { const int N = 64; var px = new Color[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float r = new Vector2((x + .5f) / N * 2 - 1, (y + .5f) / N * 2 - 1).magnitude, a = Mathf.Clamp01(1 - r); px[y * N + x] = new(1, 1, 1, a * a * (3 - 2 * a)); } dotTex = new Texture2D(N, N) { name = "Default-Particle", guid = "builtin/Default-Particle-Texture" }; dotTex.SetPixels(px); dotTex.Apply(); } return dotTex; } }
    public static Material DotMat => dotMat ??= new() { name = "Default-Particle", guid = "builtin/Default-Particle", shader = MaterialShader.Unlit, surface = SurfaceType.Transparent, doubleSided = true, mainTexture = DotTexture }; public static Material GlowMat => glowMat ??= new() { name = "Default-Line", guid = "builtin/Default-Line", shader = MaterialShader.Unlit, surface = SurfaceType.Transparent, doubleSided = true };
    static readonly FlowMesh flow = new(); static int fVao, fVbo, fEbo, fEpoch;
    static void DrawFlow(in Item it, in View v) { flow.Clear(); it.flow.Fill(it.sub, v, flow); if (flow.ni == 0) return; if (fEpoch != GL.epoch) { fEpoch = GL.epoch; fVao = GL.NewVao(); fVbo = GL.NewBuffer(); fEbo = GL.NewBuffer(); } if (!Choose(it.mat)) return; GL.BindVao(fVao); GL.BindBuffer(GL.ARRAY, fVbo); GL.Data<FlowV>(GL.ARRAY, flow.v.AsSpan(0, flow.nv), GL.STREAM); GL.Attrib(0, 3, GL.FLOAT, false, 48, 0); GL.Attrib(1, 3, GL.FLOAT, false, 48, 12); GL.Attrib(3, 2, GL.FLOAT, false, 48, 24); GL.Attrib(4, 4, GL.FLOAT, false, 48, 32); GL.BindBuffer(GL.ELEMENT, fEbo); GL.Data<int>(GL.ELEMENT, flow.i.AsSpan(0, flow.ni), GL.STREAM); batch.Clear(); batch.Add(Matrix4x4.identity); Setup(it); GL.Set(cur["uBone"], -1); Instances(batch); GL.DrawInstanced(flow.ni, 0, 1); stats.batches++; stats.triangles += flow.ni / 3; }
}
