using System.Runtime.InteropServices; using System; using System.Collections.Generic; using System.Linq;
namespace Star3D;
[Serializable] public struct GradientColorKey { public Color color; public float time; public GradientColorKey(Color col, float t) { color = col; time = t; } } [Serializable] public struct GradientAlphaKey { public float alpha, time; public GradientAlphaKey(float a, float t) { alpha = a; time = t; } } public enum GradientMode { Blend, Fixed }
/// Colours along a line from 0 to 1.
[Serializable] public class Gradient { public List<GradientColorKey> colors = new() { new(Color.white, 0), new(Color.white, 1) }; public List<GradientAlphaKey> alphas = new() { new(1, 0), new(1, 1) }; public GradientMode mode; public GradientColorKey[] colorKeys { get => colors.ToArray(); set => colors = value.OrderBy(k => k.time).ToList(); } public GradientAlphaKey[] alphaKeys { get => alphas.ToArray(); set => alphas = value.OrderBy(k => k.time).ToList(); } public void SetKeys(GradientColorKey[] c, GradientAlphaKey[] a) { colorKeys = c; alphaKeys = a; }
    public Color Evaluate(float t) { t = Mathf.Clamp01(t); var r = Color.white; int n = colors.Count; if (n > 0) { r = colors[n - 1].color; for (int i = 0; i < n; i++) if (t <= colors[i].time) { var b = colors[i]; if (i == 0 || mode == GradientMode.Fixed) r = b.color; else { var a = colors[i - 1]; r = Color.Lerp(a.color, b.color, (t - a.time) / Mathf.Max(1e-6f, b.time - a.time)); } break; } } n = alphas.Count; float al = n > 0 ? alphas[n - 1].alpha : 1; for (int i = 0; i < n; i++) if (t <= alphas[i].time) { var b = alphas[i]; if (i == 0 || mode == GradientMode.Fixed) al = b.alpha; else { var a = alphas[i - 1]; al = Mathf.Lerp(a.alpha, b.alpha, (t - a.time) / Mathf.Max(1e-6f, b.time - a.time)); } break; } r.a = al; return r; } }
/// Settings that can be switched off as a whole.
public interface ISwitch { bool On { get; set; } }
public enum ParticleSystemCurveMode { Constant, Curve, TwoCurves, TwoConstants } public enum ParticleSystemGradientMode { Color, Gradient, TwoColors, TwoGradients, RandomColor } public enum ParticleSystemSimulationSpace { Local, World, Custom } public enum ParticleSystemStopBehavior { StopEmittingAndClear, StopEmitting } public enum ParticleSystemStopAction { None, Disable, Destroy, Callback } public enum ParticleSystemShapeType { Cone, ConeVolume, Sphere, SphereShell, Hemisphere, Box, BoxShell, Circle, SingleSidedEdge, Rectangle, Mesh, HemisphereShell, ConeShell, ConeVolumeShell, CircleEdge, BoxEdge, Donut, MeshRenderer, SkinnedMeshRenderer, Sprite, SpriteRenderer, [Obsolete("Use SingleSidedEdge")] Edge = SingleSidedEdge } public enum ParticleSystemRenderMode { Billboard, Stretch, HorizontalBillboard, VerticalBillboard, Mesh, None } public enum ParticleSystemSortMode { None, Distance, OldestInFront, YoungestInFront, Depth = 4 } public enum ParticleSystemSubEmitterType { Birth, Collision, Death, Trigger, Manual } public enum ParticleSystemInheritVelocityMode { Initial, Current } public enum ParticleSystemCollisionType { Planes, World } public enum ParticleSystemAnimationType { WholeSheet, SingleRow } public enum ParticleSystemScalingMode { Hierarchy, Local, Shape }
public sealed partial class ParticleSystem : Component {
    [Serializable] public struct MinMaxCurve { public ParticleSystemCurveMode mode; public float constantMin, constantMax, curveMultiplier; public AnimationCurve curveMin, curveMax; public float constant { readonly get => constantMax; set => constantMax = value; } public AnimationCurve curve { readonly get => curveMax; set => curveMax = value; } public MinMaxCurve(float constant) : this() { constantMin = constantMax = constant; curveMultiplier = 1; } public MinMaxCurve(float min, float max) : this(max) { constantMin = min; mode = ParticleSystemCurveMode.TwoConstants; } public MinMaxCurve(float multiplier, AnimationCurve curve) : this(multiplier) { curveMultiplier = multiplier; curveMax = curve; mode = ParticleSystemCurveMode.Curve; } public MinMaxCurve(float multiplier, AnimationCurve min, AnimationCurve max) : this(multiplier, max) { curveMin = min; mode = ParticleSystemCurveMode.TwoCurves; } public static implicit operator MinMaxCurve(float c) => new(c);
        public readonly float Evaluate(float time, float lerpFactor = 1) => mode switch { ParticleSystemCurveMode.TwoConstants => constantMin + (constantMax - constantMin) * lerpFactor, ParticleSystemCurveMode.Curve => (curveMax?.Evaluate(time) ?? 1) * curveMultiplier, ParticleSystemCurveMode.TwoCurves => Mathf.Lerp(curveMin?.Evaluate(time) ?? 0, curveMax?.Evaluate(time) ?? 1, lerpFactor) * curveMultiplier, _ => constantMax }; internal readonly bool Zero => mode == ParticleSystemCurveMode.Constant && constantMax == 0; }
    [Serializable] public struct MinMaxGradient { public ParticleSystemGradientMode mode; public Color colorMin, colorMax; public Gradient gradientMin, gradientMax; public Color color { readonly get => colorMax; set => colorMax = value; } public Gradient gradient { readonly get => gradientMax; set => gradientMax = value; } public MinMaxGradient(Color color) : this() => colorMin = colorMax = color; public MinMaxGradient(Color min, Color max) : this(max) { colorMin = min; mode = ParticleSystemGradientMode.TwoColors; } public MinMaxGradient(Gradient gradient) : this(Color.white) { gradientMax = gradient; mode = ParticleSystemGradientMode.Gradient; } public MinMaxGradient(Gradient min, Gradient max) : this(max) { gradientMin = min; mode = ParticleSystemGradientMode.TwoGradients; } public static implicit operator MinMaxGradient(Color c) => new(c); public static implicit operator MinMaxGradient(Gradient g) => new(g);
        public readonly Color Evaluate(float time, float lerpFactor = 1) => mode switch { ParticleSystemGradientMode.TwoColors => Color.Lerp(colorMin, colorMax, lerpFactor), ParticleSystemGradientMode.Gradient => gradientMax?.Evaluate(time) ?? Color.white, ParticleSystemGradientMode.TwoGradients => Color.Lerp(gradientMin?.Evaluate(time) ?? Color.white, gradientMax?.Evaluate(time) ?? Color.white, lerpFactor), ParticleSystemGradientMode.RandomColor => gradientMax?.Evaluate(lerpFactor) ?? Color.white, _ => colorMax }; }
    [Show] public MainModule main { get; set; } = new(); [Show] public EmissionModule emission { get; set; } = new(); [Show] public ShapeModule shape { get; set; } = new(); [Show] public VelocityOverLifetimeModule velocityOverLifetime { get; set; } = new(); [Show] public LimitVelocityOverLifetimeModule limitVelocityOverLifetime { get; set; } = new(); [Show] public InheritVelocityModule inheritVelocity { get; set; } = new(); [Show] public ForceOverLifetimeModule forceOverLifetime { get; set; } = new(); [Show] public ColorOverLifetimeModule colorOverLifetime { get; set; } = new(); [Show] public ColorBySpeedModule colorBySpeed { get; set; } = new(); [Show] public SizeOverLifetimeModule sizeOverLifetime { get; set; } = new(); [Show] public SizeBySpeedModule sizeBySpeed { get; set; } = new(); [Show] public RotationOverLifetimeModule rotationOverLifetime { get; set; } = new(); [Show] public RotationBySpeedModule rotationBySpeed { get; set; } = new(); [Show] public NoiseModule noise { get; set; } = new(); [Show] public CollisionModule collision { get; set; } = new(); [Show] public SubEmittersModule subEmitters { get; set; } = new(); [Show] public TextureSheetAnimationModule textureSheetAnimation { get; set; } = new(); [Show] public LightsModule lights { get; set; } = new(); [Show] public TrailModule trails { get; set; } = new(); [Show] public bool useAutoRandomSeed { get; set; } = true; [Show] public int randomSeed { get; set; } = 1;
    internal sealed class Track { public readonly List<(Vector3 p, float t)> pts = new(); public bool alive = true, used; public Color color; public float size, life; }
    internal Particle[] ps = new Particle[64]; internal int count; internal readonly List<Track> tracks = new(); internal static readonly List<ParticleSystem> all = new(); uint seq = 1; float t, acc, dacc, delay, cycle; int burstsAt; bool on, halted, primed; Vector3 last, move; bool haveLast; readonly List<Light> lamps = new(); internal readonly Dictionary<int, (int done, float next)> fired = new(); bool woke;
    public int particleCount => count; public bool isPlaying => on && !halted; public bool isEmitting => on && !halted && !stopping; public bool isPaused => halted; public bool isStopped => !on; bool stopping; public float time { get => t; set => t = value; } public float totalTime { get; private set; }
    internal override void Enter() { all.Add(this); woke = false; haveLast = false; Wake(); } internal override void Leave() { all.Remove(this); Lamps(0); } internal void Wake() { if (woke || !Runtime.isPlaying) return; woke = true; if (main.playOnAwake && !Sub) Begin(); } internal static void Awaken() { foreach (var p in all.ToArray()) p.Wake(); } internal static void Quiet() { foreach (var p in all) { p.woke = false; p.on = false; p.Clear(false); } }
    IEnumerable<ParticleSystem> Tree(bool children) => children ? gameObject.GetComponentsInChildren<ParticleSystem>() : [this]; bool Sub => transform.parent != null && transform.parent.Above<ParticleSystem>() is { } p && p.subEmitters.enabled && p.subEmitters.list.Any(s => ReferenceEquals(s.system, this));
    public void Play(bool withChildren = true) { foreach (var p in Tree(withChildren)) if (!p.Sub || ReferenceEquals(p, this)) p.Begin(); } void Begin() { if (halted) { halted = false; return; } if (on && !stopping) return; bool had = on; on = true; stopping = false; t = acc = dacc = totalTime = 0; fired.Clear(); if (useAutoRandomSeed) { if (!had) seq = (uint)Random.Range(1, int.MaxValue); } else seq = (uint)Math.Max(1, randomSeed); delay = main.startDelay.Evaluate(0, R(seq, 90)); haveLast = false; if (main.prewarm && main.loop) { delay = 0; float len = Mathf.Min(main.duration, 30); for (float x = 0; x < len; x += .05f) Step(.05f); totalTime = 0; } }
    public void Stop(bool withChildren = true, ParticleSystemStopBehavior stopBehavior = ParticleSystemStopBehavior.StopEmitting) { foreach (var p in Tree(withChildren)) { p.stopping = true; p.halted = false; if (stopBehavior == ParticleSystemStopBehavior.StopEmittingAndClear) { p.Clear(false); p.on = false; } } } public void Pause(bool withChildren = true) { foreach (var p in Tree(withChildren)) if (p.on) p.halted = true; } public void Clear(bool withChildren = true) { foreach (var p in Tree(withChildren)) { p.count = 0; p.tracks.Clear(); p.Lamps(0); } } public bool IsAlive(bool withChildren = true) => Tree(withChildren).Any(p => p.count > 0 || p.isEmitting);
    public void Simulate(float t, bool withChildren = true, bool restart = true, bool fixedTimeStep = true) { foreach (var p in Tree(withChildren)) { if (p.Sub && !ReferenceEquals(p, this)) { if (restart) { p.Clear(false); p.on = true; p.stopping = true; } continue; } if (restart) { p.Clear(false); p.on = p.stopping = p.halted = false; p.Begin(); } } for (float x = 0; x < t - 1e-5f; x += .02f) foreach (var p in Tree(withChildren)) if (p.on) p.Step(Mathf.Min(.02f, t - x) * p.main.simulationSpeed); }
    public void Emit(int count) { if (!on) { on = true; stopping = true; } burstOf = count; for (int i = 0; i < count; i++) { burstAt = i; Birth(default, 0); } burstOf = 0; } public void Emit(EmitParams emitParams, int count) { if (!on) { on = true; stopping = true; } burstOf = count; for (int i = 0; i < count; i++) { burstAt = i; Birth(emitParams, 0); } burstOf = 0; } public int GetParticles(Particle[] particles) { int n = Math.Min(particles.Length, count); Array.Copy(ps, particles, n); return n; } public void SetParticles(Particle[] particles, int size) { while (ps.Length < size) Array.Resize(ref ps, ps.Length * 2); Array.Copy(particles, ps, size); count = size; if (size > 0) on = true; } public void SetParticles(Particle[] particles) => SetParticles(particles, particles.Length); public void TriggerSubEmitter(int subEmitterIndex) { for (int k = 0; k < count; k++) Child(subEmitters.list[subEmitterIndex], ps[k], ps[k].velocity); }
    internal static float R(uint seed, uint k) { uint h = seed * 747796405u + k * 2891336453u; h = (h >> (int)((h >> 28) + 4) ^ h) * 277803737u; h = h >> 22 ^ h; return (h >> 8) * (1f / 16777216f); } bool World_ => main.simulationSpace == ParticleSystemSimulationSpace.World; float Scale => main.scalingMode == ParticleSystemScalingMode.Shape ? 1 : Mathf.Max(1e-5f, main.scalingMode == ParticleSystemScalingMode.Local ? Big(transform.localScale) : Big(transform.lossyScale)); static float Big(Vector3 s) => (MathF.Abs(s.x) + MathF.Abs(s.y) + MathF.Abs(s.z)) / 3;
    internal void Preview(float dt) { if (on && !halted) Step(dt * main.simulationSpeed); } internal static void TickAll(float dt, float real) { foreach (var p in all.ToArray()) if (p.on && !p.halted && !p.destroyed && p.gameObject.activeInHierarchy) { float d = (p.main.useUnscaledTime ? real : dt) * p.main.simulationSpeed; if (!p.Rests(d)) p.Step(d); } }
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
    move = main.emitterVelocityMode switch { ParticleSystemEmitterVelocityMode.Custom => main.emitterVelocity, ParticleSystemEmitterVelocityMode.Rigidbody when Above<Rigidbody>() is { } rb => rb.velocity, _ => haveLast ? (position - last) / dt : Vector3.zero };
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
                if (Full)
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
                    if (Full)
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
                gameObject.SetActive(value: false);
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
    void Bursts(float a, float b) { for (int i = 0; i < emission.bursts.Count; i++) { var u = emission.bursts[i]; fired.TryGetValue(i, out var f); while (true) { float when = u.time + f.done * Mathf.Max(.01f, u.repeatInterval); if (u.cycleCount > 0 && f.done >= u.cycleCount || when > b || when > main.duration) break; f.done++; if (u.probability <= 0 && u.probability == 0 && false || R(seq + (uint)f.done, 92 + (uint)i) <= (u.probability == 0 ? 1 : u.probability)) { int n = Mathf.RoundToInt(u.count.Evaluate(t / main.duration, R(seq + (uint)f.done, 120 + (uint)i))); burstOf = n; for (int k = 0; k < n; k++) { burstAt = k; Birth(default, 0); } burstOf = 0; } if (f.done > 10000) break; } fired[i] = f; } }
    
    internal Color Tint(in Particle q, float k) { var c = q.startColor; if (colorOverLifetime.enabled) c *= colorOverLifetime.color.Evaluate(k, R(q.randomSeed, 58)); if (colorBySpeed.enabled) c *= colorBySpeed.color.Evaluate(Mathf.InverseLerp(colorBySpeed.range.x, colorBySpeed.range.y, (q.velocity + q.extra).magnitude), R(q.randomSeed, 59)); return c; }
    /// The part of the picture a particle shows.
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

    public void SetTrails(Trails trailData)
    {
        tracks.Clear();
        foreach (var item in trailData.l)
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
            Vector3 vector = Out(q.position);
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
            if (flag && !flag2 && subEmitters.enabled) foreach (var u in subEmitters.list) if (u.type == ParticleSystemSubEmitterType.Trigger) Child(u, in q, q.velocity);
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
            to.Add(customData.At(stream, 1f - reference.remainingLifetime / reference.startLifetime, reference.randomSeed));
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
            Vector3 vector = trails.worldSpace ? Out(reference.position) : reference.position;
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
            track.size = (trails.sizeAffectsWidth ? (Size(in reference, k) * (Home is { } hq ? HomeScale(hq) : 1f)) : 1f);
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

        public Collider GetCollider(int index)
        {
            if (index >= colliders.Count)
            {
                return null;
            }
            return colliders[index];
        }

        public void RemoveCollider(int index)
        {
            colliders.RemoveAt(index);
        }

        public void RemoveCollider(Collider c)
        {
            colliders.Remove(c);
        }
    }

    [Serializable]
    public class ExternalForcesModule : Module
    {
        [FormerlySerializedAs("multiplier"), InspectorName("Multiplier")] public MinMaxCurve multiplierCurve = 1f; public float multiplier { get => Top(multiplierCurve); set => multiplierCurve = Topped(multiplierCurve, value); }

        public ParticleSystemGameObjectFilter influenceFilter;

        public LayerMask influenceMask = -1;

        [Tooltip("Fields that count when chosen by hand")]
        public List<ParticleSystemForceField> fields = new List<ParticleSystemForceField>();

        public int influenceCount => fields.Count;

        public void AddInfluence(ParticleSystemForceField field)
        {
            fields.Add(field);
        }

        public void RemoveInfluence(ParticleSystemForceField field)
        {
            fields.Remove(field);
        }

        public void RemoveAllInfluences()
        {
            fields.Clear();
        }
    }

}
/// Pieces that are made again for every camera, such as particles and ribbons.
[StructLayout(LayoutKind.Sequential, Pack = 4)] struct FlowV { public Vector3 p, n; public Vector2 uv; public Color c; }
sealed class FlowMesh { public FlowV[] v = new FlowV[1024]; public int[] i = new int[1536]; public int nv, ni; public void Clear() { nv = ni = 0; extra = false; } internal Vector4[] x0 = [], x1 = [], x2 = [], x3 = []; internal bool extra; internal void Extra(int from, int n, ReadOnlySpan<float> f) { extra = true; if (x0.Length < v.Length) { Array.Resize(ref x0, v.Length); Array.Resize(ref x1, v.Length); Array.Resize(ref x2, v.Length); Array.Resize(ref x3, v.Length); } Vector4 A(ReadOnlySpan<float> f, int k) => new(k < f.Length ? f[k] : 0, k + 1 < f.Length ? f[k + 1] : 0, k + 2 < f.Length ? f[k + 2] : 0, k + 3 < f.Length ? f[k + 3] : 0); for (int i = from; i < from + n; i++) { x0[i] = new(0, 0, f.Length > 0 ? f[0] : 0, f.Length > 1 ? f[1] : 0); x1[i] = A(f, 2); x2[i] = A(f, 6); x3[i] = A(f, 10); } } public int Room(int a, int b) { if (nv + a > v.Length) Array.Resize(ref v, Math.Max(nv + a, v.Length * 2)); if (ni + b > i.Length) Array.Resize(ref i, Math.Max(ni + b, i.Length * 2)); return nv; }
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
        m.rawVertices = (from q in v.AsSpan(0, nv).ToArray()
            select to.MultiplyPoint3x4(q.p)).ToArray();
        m.rawNormals = (from q in v.AsSpan(0, nv).ToArray()
            select to.MultiplyVector(q.n).normalized).ToArray();
        m.rawUv = (from q in v.AsSpan(0, nv).ToArray()
            select q.uv).ToArray();
        m.rawColors = (from q in v.AsSpan(0, nv).ToArray()
            select q.c).ToArray();
        if (extra) { m.SetUVs(0, v.AsSpan(0, nv).ToArray().Select((q, k) => new Vector4(q.uv.x, q.uv.y, x0[k].z, x0[k].w)).ToList()); m.SetUVs(1, x1.AsSpan(0, nv).ToArray()); m.SetUVs(2, x2.AsSpan(0, nv).ToArray()); m.SetUVs(3, x3.AsSpan(0, nv).ToArray()); }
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
public abstract partial class FlowRenderer : Renderer { internal int asked = -9, drawnAt = -9; internal virtual float Fudge => 0; internal virtual SpriteMaskInteraction Mask => SpriteMaskInteraction.None; internal override Mesh DrawMesh => null; internal virtual int Parts => 1; internal virtual Material PartMaterial(int i) => sharedMaterial == null ? RenderPipeline.DotMat : sharedMaterial; internal abstract void Fill(int part, in RenderPipeline.View v, FlowMesh m); internal virtual bool Any => true; 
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

    internal void Bake(Mesh m, Camera c, bool local, int part = 0)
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
        Fill(part, in v, flowMesh);
        flowMesh.Give(m, local ? Matrix4x4.identity : transform.worldToLocalMatrix);
    }
}
/// A line through points.
public sealed partial class LineRenderer : FlowRenderer { [Show] public bool loop { get; set; } [Show] public List<Vector3> positions { get; set; } = new() { Vector3.zero, new(0, 0, 1) }; [Show] public bool useWorldSpace { get; set; } = true; [Show, Min(0)] public float widthMultiplier { get; set; } = .1f; [Show] public AnimationCurve widthCurve { get; set; } = new(new Keyframe(0, 1)); [Show] public Gradient colorGradient { get; set; } = new(); [Show] public LineAlignment alignment { get; set; } [Show] public LineTextureMode textureMode { get; set; }
    public int positionCount { get => positions.Count; set { while (positions.Count < value) positions.Add(default); while (positions.Count > Math.Max(0, value)) positions.RemoveAt(positions.Count - 1); } } public void SetPosition(int index, Vector3 position) => positions[index] = position; public Vector3 GetPosition(int index) => positions[index]; public void SetPositions(Vector3[] p) { for (int i = 0; i < Math.Min(p.Length, positions.Count); i++) positions[i] = p[i]; } public int GetPositions(Vector3[] p) { int n = Math.Min(p.Length, positions.Count); for (int i = 0; i < n; i++) p[i] = positions[i]; return n; } public float startWidth { get => widthMultiplier * widthCurve.Evaluate(0); set => Ends(value, endWidth); } public float endWidth { get => widthMultiplier * widthCurve.Evaluate(1); set => Ends(startWidth, value); } void Ends(float a, float b) { widthMultiplier = 1; widthCurve = AnimationCurve.Linear(0, a, 1, b); } public Color startColor { get => colorGradient.Evaluate(0); set => Tips(value, endColor); } public Color endColor { get => colorGradient.Evaluate(1); set => Tips(startColor, value); } void Tips(Color a, Color b) => colorGradient = new() { colors = { [0] = new(a, 0), [1] = new(b, 1) }, alphas = { [0] = new(a.a, 0), [1] = new(b.a, 1) } };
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

    public void BakeMesh(Mesh mesh, Camera camera = null, bool useTransform = false)
    {
        Bake(mesh, camera, useTransform);
    }
}
/// A band left behind a moving object.
public sealed partial class TrailRenderer : FlowRenderer { [Show, Min(0)] public float time { get; set; } = 5; [Show, Min(.0001f)] public float minVertexDistance { get; set; } = .1f; [Show] public bool emitting { get; set; } = true; [Show] public bool autodestruct { get; set; } [Show, Min(0)] public float widthMultiplier { get; set; } = 1; [Show] public AnimationCurve widthCurve { get; set; } = new(new Keyframe(0, 1)); [Show] public Gradient colorGradient { get; set; } = new(); [Show] public LineAlignment alignment { get; set; } [Show] public LineTextureMode textureMode { get; set; } readonly List<(Vector3 p, float t)> way = new(); internal static readonly List<TrailRenderer> trails = new(); float now; bool moved; internal override void Enter() { base.Enter(); trails.Add(this); way.Clear(); } internal override void Leave() { base.Leave(); trails.Remove(this); } public void Clear() => way.Clear(); public int positionCount => way.Count; public Vector3 GetPosition(int index) => way[index].p; public float startWidth { get => widthMultiplier * widthCurve.Evaluate(0); set { float e = endWidth; widthMultiplier = 1; widthCurve = AnimationCurve.Linear(0, value, 1, e); } } public float endWidth { get => widthMultiplier * widthCurve.Evaluate(1); set { float s = startWidth; widthMultiplier = 1; widthCurve = AnimationCurve.Linear(0, s, 1, value); } } public Color startColor { get => colorGradient.Evaluate(0); set { colorGradient.colors[0] = new(value, 0); colorGradient.alphas[0] = new(value.a, 0); } } public Color endColor { get => colorGradient.Evaluate(1); set { colorGradient.colors[^1] = new(value, 1); colorGradient.alphas[^1] = new(value.a, 1); } }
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

    public void AddPosition(Vector3 position)
    {
        way.Add((position, now));
    }

    public void AddPositions(Vector3[] positions)
    {
        foreach (Vector3 p2 in positions)
        {
            AddPosition(p2);
        }
    }

    public void SetPosition(int index, Vector3 position)
    {
        way[index] = (position, way[index].t);
    }

    public void SetPositions(Vector3[] positions)
    {
        for (int i = 0; i < Math.Min(positions.Length, way.Count); i++)
        {
            way[i] = (positions[i], way[i].t);
        }
    }

    public int GetPositions(Vector3[] positions)
    {
        int num = Math.Min(positions.Length, way.Count);
        for (int i = 0; i < num; i++)
        {
            positions[i] = way[i].p;
        }
        return num;
    }

    public int GetVisiblePositions(Vector3[] positions)
    {
        return GetPositions(positions);
    }

    public void BakeMesh(Mesh mesh, Camera camera = null, bool useTransform = false)
    {
        Bake(mesh, camera, useTransform);
    }
}
public static partial class RenderPipeline {
    static Material dotMat, glowMat; static Texture2D dotTex; /// The soft round dot particles use when they have no material.
    public static Texture2D DotTexture { get { if (dotTex is null) { const int N = 64; var px = new Color[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float r = new Vector2((x + .5f) / N * 2 - 1, (y + .5f) / N * 2 - 1).magnitude, a = Mathf.Clamp01(1 - r); px[y * N + x] = new(1, 1, 1, a * a * (3 - 2 * a)); } dotTex = new Texture2D(N, N) { name = "Default-Particle", guid = "builtin/Default-Particle-Texture" }; dotTex.SetPixels(px); dotTex.Apply(); } return dotTex; } }
    public static Material DotMat => dotMat ??= new() { name = "Default-Particle", guid = "builtin/Default-Particle", shading = MaterialShader.Unlit, surface = SurfaceType.Transparent, doubleSided = true, mainTexture = DotTexture }; public static Material GlowMat => glowMat ??= new() { name = "Default-Line", guid = "builtin/Default-Line", shading = MaterialShader.Unlit, surface = SurfaceType.Transparent, doubleSided = true };
    static readonly FlowMesh flow = new(); static int fVao, fVbo, fEbo, fEpoch;
    static void DrawFlow(in Item it, in View v, in Matrix4x4 vp, SceneRender rs) { var mask = it.flow.Mask; if (mask != SpriteMaskInteraction.None) { ulong set = MaskSet(it.key); if (set != maskNow || !maskDrawn) { flat = sprite; sprite.Use(); SpriteState(in vp, in v, rs); DrawMasks(set); } cur = null; GL.Enable(GL.STENCIL); GL.StencilFunc(mask == SpriteMaskInteraction.VisibleInsideMask ? 514 : 517, 1, 255u); GL.StencilOp(7680); } DrawFlow2(it, v); if (mask != SpriteMaskInteraction.None) GL.Enable(GL.STENCIL, false); }
    static readonly int[] fx = new int[4]; static int fxEpoch;
    static void DrawFlow2(in Item it, in View v) { flow.Clear(); it.flow.Fill(it.sub, v, flow); if (flow.ni == 0) return; if (fEpoch != GL.epoch) { fEpoch = GL.epoch; fVao = GL.NewVao(); fVbo = GL.NewBuffer(); fEbo = GL.NewBuffer(); } bool byLab = it.mat.customShader is { lab: not null } && it.mat.customShader != null; if (!byLab && !Choose(it.mat)) return; GL.BindVao(fVao); GL.BindBuffer(GL.ARRAY, fVbo); GL.Data<FlowV>(GL.ARRAY, flow.v.AsSpan(0, flow.nv), GL.STREAM); GL.Attrib(0, 3, GL.FLOAT, false, 48, 0); GL.Attrib(1, 3, GL.FLOAT, false, 48, 12); GL.Attrib(3, 2, GL.FLOAT, false, 48, 24); GL.Attrib(4, 4, GL.FLOAT, false, 48, 32); for (int i = 0; i < 4; i++) { if (!flow.extra) { GL.AttribOff(12 + i); continue; } if (fxEpoch != GL.epoch) { fxEpoch = GL.epoch; for (int k = 0; k < 4; k++) fx[k] = GL.NewBuffer(); } GL.BindBuffer(GL.ARRAY, fx[i]); GL.Data<Vector4>(GL.ARRAY, (i switch { 0 => flow.x0, 1 => flow.x1, 2 => flow.x2, _ => flow.x3 }).AsSpan(0, flow.nv), GL.STREAM); GL.Attrib(12 + i, 4, GL.FLOAT, false, 16, 0); } GL.BindBuffer(GL.ELEMENT, fEbo); GL.Data<int>(GL.ELEMENT, flow.i.AsSpan(0, flow.ni), GL.STREAM); batch.Clear(); batch.Add(Matrix4x4.identity); if (byLab) { if (DrawLab(in it, it.mat.customShader, batch, true, -1, () => { Instances(batch); GL.DrawInstanced(flow.ni, 0, 1); })) { stats.batches++; stats.triangles += flow.ni / 3; return; } if (!Choose(it.mat)) return; GL.BindVao(fVao); } Setup(it); GL.Set(cur["uBone"], -1); Instances(batch); GL.DrawInstanced(flow.ni, 0, 1); stats.batches++; stats.triangles += flow.ni / 3; }
}
