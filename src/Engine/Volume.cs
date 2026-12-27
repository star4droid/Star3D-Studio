using System.Collections.Generic; using System.Linq;
namespace Star3D.Rendering;
/// One effect inside a volume profile. It counts only while active.
[Serializable] public abstract class VolumeComponent : ISwitch { public bool active; bool ISwitch.On { get => active; set => active = value; } internal virtual void Neutral() { } internal bool Any => active; }

 













/// Soft dark contact areas in corners.
[Serializable] public sealed class AmbientOcclusion : VolumeComponent { [Range(0, 4)] public float intensity = 1; [Range(.02f, 3)] public float radius = .4f; internal override void Neutral() => intensity = 0; }

[CreateAssetMenu(fileName = "Volume Profile", menuName = "Volume Profile")] public sealed class VolumeProfile : ScriptableObject {
    public Bloom bloom = new(); public Tonemapping tonemapping = new(); public ColorAdjustments colorAdjustments = new(); public WhiteBalance whiteBalance = new(); public LiftGammaGain liftGammaGain = new(); public ShadowsMidtonesHighlights shadowsMidtonesHighlights = new(); public SplitToning splitToning = new(); public ChannelMixer channelMixer = new(); public ColorCurves colorCurves = new(); public Vignette vignette = new(); public ChromaticAberration chromaticAberration = new(); public LensDistortion lensDistortion = new(); public FilmGrain filmGrain = new(); public DepthOfField depthOfField = new(); public MotionBlur motionBlur = new(); public AmbientOcclusion ambientOcclusion = new();
    internal static readonly Field[] parts = Field.Of(typeof(VolumeProfile)).Where(f => typeof(VolumeComponent).IsAssignableFrom(f.Type)).ToArray();
    public IEnumerable<VolumeComponent> components => parts.Select(f => (VolumeComponent)f.Read(this)); public bool TryGet<T>(out T c) where T : VolumeComponent { c = components.OfType<T>().FirstOrDefault(); return c != null && c.active; } public bool Has<T>() where T : VolumeComponent => TryGet<T>(out _);
    public T Add<T>(bool overrides = false) where T : VolumeComponent { var c = components.OfType<T>().First(); c.active = true; return c; } public void Remove<T>() where T : VolumeComponent { foreach (var c in components.OfType<T>()) c.active = false; }

    public ScreenSpaceReflection screenSpaceReflection = new ScreenSpaceReflection();

    public ColorLookup colorLookup = new ColorLookup();

    public PaniniProjection paniniProjection = new PaniniProjection();
}
/// Puts a profile on the picture: everywhere, or near this object's colliders.
public sealed class Volume : Behaviour {
    [Show] public bool isGlobal { get; set; } = true; [Show, Range(0, 1)] public float weight { get; set; } = 1; [Show, Min(0)] public float blendDistance { get; set; } [Show] public float priority { get; set; } [Show] public VolumeProfile sharedProfile { get; set; } VolumeProfile own; public VolumeProfile profile { get { if (own == null && sharedProfile != null && Runtime.isPlaying) own = Copy(sharedProfile); return own ?? sharedProfile; } set => own = value; }
    internal static readonly List<Volume> all = new(); internal override void Enter() => all.Add(this); internal override void Leave() => all.Remove(this);
    static VolumeProfile Copy(VolumeProfile p) { var n = new VolumeProfile { name = p.name }; foreach (var f in VolumeProfile.parts) foreach (var g in Field.Of(f.Type)) g.Write(f.Read(n), g.Read(f.Read(p))); return n; }
    float Reach(Vector3 at) { if (isGlobal) return weight; float best = float.MaxValue; foreach (var c in GetComponents<Collider>()) if (c.enabled) best = Mathf.Min(best, (c.ClosestPoint(at) - at).magnitude); return best > blendDistance ? 0 : blendDistance > 0 ? weight * (1 - best / blendDistance) : weight; }
    static readonly VolumeProfile stack = new();
    /// What the volumes add up to for a camera at this point, or null when nothing is set.
    internal static VolumeProfile At(Vector3 eye, int mask) {
        if (all.Count == 0) return null; Volume only = null; int n = 0; float ow = 0; foreach (var v in all) if (v.enabled && v.weight > 0 && (mask & 1 << v.gameObject.layer) != 0 && v.profile != null && v.Reach(eye) is > 0 and var w) { n++; only = v; ow = w; }
        if (n == 0) return null; if (n == 1 && ow >= 1) return only.profile;
        foreach (var f in VolumeProfile.parts) { var c = (VolumeComponent)Activator.CreateInstance(f.Type); c.Neutral(); f.Write(stack, c); }
        foreach (var v in all.Where(v => v.enabled && v.weight > 0 && (mask & 1 << v.gameObject.layer) != 0 && v.profile != null).OrderBy(v => v.priority)) { float w = v.Reach(eye); if (w <= 0) continue; foreach (var f in VolumeProfile.parts) { var from = (VolumeComponent)f.Read(v.profile); if (!from.active) continue; var to = (VolumeComponent)f.Read(stack); foreach (var g in Field.Of(f.Type)) g.Write(to, Mix(g.Read(to), g.Read(from), w)); to.active = true; } }
        return stack; }
    static object Mix(object a, object b, float t) => (a, b) switch { (float x, float y) => Mathf.Lerp(x, y, t), (Color x, Color y) => Color.Lerp(x, y, t), (Vector2 x, Vector2 y) => Vector2.Lerp(x, y, t), (Vector3 x, Vector3 y) => Vector3.Lerp(x, y, t), (Vector4 x, Vector4 y) => Vector4.Lerp(x, y, t), _ => t >= .5f ? b : a };
}
/// Lets code written for Unity's volume parameters (bloom.intensity.value = 2) work on plain fields.
public static class VolumeParameters {
    extension(ref float f) { public float value { get => f; set => f = value; } public void Override(float v) => f = v; } extension(ref bool f) { public bool value { get => f; set => f = value; } public void Override(bool v) => f = v; } extension(ref Color f) { public Color value { get => f; set => f = value; } public void Override(Color v) => f = v; } extension(ref Vector2 f) { public Vector2 value { get => f; set => f = value; } public void Override(Vector2 v) => f = v; } extension(ref Vector3 f) { public Vector3 value { get => f; set => f = value; } public void Override(Vector3 v) => f = v; } extension(ref Vector4 f) { public Vector4 value { get => f; set => f = value; } public void Override(Vector4 v) => f = v; } extension(ref TonemappingMode f) { public TonemappingMode value { get => f; set => f = value; } public void Override(TonemappingMode v) => f = v; }
}
