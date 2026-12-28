using Star3D.Splines; using System; using System.Collections.Generic; using System.Linq;
namespace Star3D.Cinema;
[Serializable] public struct LensSettings { [Range(1, 179)] public float FieldOfView; [Min(.01f)] public float OrthographicSize, NearClipPlane, FarClipPlane; [Range(-180, 180)] public float Dutch; public static LensSettings Default => new() { FieldOfView = 60, OrthographicSize = 5, NearClipPlane = .3f, FarClipPlane = 1000 }; internal static LensSettings Lerp(LensSettings a, LensSettings b, float t) => new() { FieldOfView = Mathf.Lerp(a.FieldOfView, b.FieldOfView, t), OrthographicSize = Mathf.Lerp(a.OrthographicSize, b.OrthographicSize, t), NearClipPlane = Mathf.Lerp(a.NearClipPlane, b.NearClipPlane, t), FarClipPlane = Mathf.Lerp(a.FarClipPlane, b.FarClipPlane, t), Dutch = Mathf.LerpAngle(a.Dutch, b.Dutch, t) }; }
public struct CameraState { public Vector3 RawPosition, PositionCorrection, ReferenceLookAt; public Quaternion RawOrientation, OrientationCorrection; public LensSettings Lens; public bool HasLookAt; public Vector3 GetFinalPosition() => RawPosition + PositionCorrection; public Quaternion GetFinalOrientation() => RawOrientation * OrientationCorrection * Quaternion.Euler(0, 0, Lens.Dutch); internal static CameraState Mix(in CameraState a, in CameraState b, float t) { var r = new CameraState { Lens = LensSettings.Lerp(a.Lens, b.Lens, t), PositionCorrection = Vector3.Lerp(a.PositionCorrection, b.PositionCorrection, t), OrientationCorrection = Quaternion.Slerp(a.OrientationCorrection, b.OrientationCorrection, t), RawPosition = Vector3.Lerp(a.RawPosition, b.RawPosition, t), RawOrientation = Quaternion.Slerp(a.RawOrientation, b.RawOrientation, t), HasLookAt = a.HasLookAt && b.HasLookAt }; if (r.HasLookAt) { r.ReferenceLookAt = Vector3.Lerp(a.ReferenceLookAt, b.ReferenceLookAt, t); Quaternion Q(in CameraState s) { var d = s.ReferenceLookAt - s.RawPosition; return d.sqrMagnitude < 1e-6f ? Quaternion.identity : Quaternion.Inverse(Quaternion.LookRotation(d)) * s.RawOrientation; } var w = r.ReferenceLookAt - r.RawPosition; if (w.sqrMagnitude > 1e-6f && MathF.Abs(w.normalized.y) < .999f) r.RawOrientation = Quaternion.LookRotation(w) * Quaternion.Slerp(Q(a), Q(b), t); } return r; } }
public static class Damper { public static float Damp(float x, float time, float dt) => time < 1e-4f || dt < 0 ? x : dt <= 0 ? 0 : x * (1 - MathF.Exp(-4.60517f / time * dt)); public static Vector3 Damp(Vector3 x, Vector3 time, float dt) => new(Damp(x.x, time.x, dt), Damp(x.y, time.y, dt), Damp(x.z, time.z, dt)); public static Vector3 Damp(Vector3 x, float time, float dt) => new(Damp(x.x, time, dt), Damp(x.y, time, dt), Damp(x.z, time, dt)); /// Lets something follow a goal that moves on. The way of the goal between two pictures counts as well, so the distance stays the same when one picture takes longer than the others; without that the camera would twitch.
    public struct Trail { public Vector3 left; public Vector3 Follow(Vector3 want, Quaternion basis, Vector3 time, float dt) { if (dt < 0) { left = default; return want; } if (dt == 0) return default; var back = Quaternion.Inverse(basis); Vector3 a = back * left, b = back * want; float One(float was, float now, float time) { if (time < 1e-4f) return 0; float k = 4.60517f / time, v = (now - was) / dt; return v / k + (was - v / k) * MathF.Exp(-k * dt); } left = basis * new Vector3(One(a.x, b.x, time.x), One(a.y, b.y, time.y), One(a.z, b.z, time.z)); return want - left; }
        Vector3 leftTurn; public Quaternion Turn(Quaternion a, Quaternion b, float time, float dt) { if (dt < 0 || time < 1e-4f) { leftTurn = default; return b; } if (dt == 0) return a; (Quaternion.Inverse(a) * b).ToAngleAxis(out float deg, out var axis); if (deg > 180) deg -= 360; if (float.IsNaN(axis.x) || float.IsInfinity(axis.x) || deg == 0) axis = Vector3.up; var want = a * (axis * deg); if ((want - leftTurn).sqrMagnitude > 45 * 45) leftTurn = want; /* a sudden turn is caught up with as usual */ float k = 4.60517f / time; var v = (want - leftTurn) / dt; leftTurn = v / k + (leftTurn - v / k) * MathF.Exp(-k * dt); var go = Quaternion.Inverse(a) * (want - leftTurn); float l = go.magnitude; return l < 1e-6f ? a : a * Quaternion.AngleAxis(l, go / l); } }
    internal static Quaternion Turn(Quaternion a, Quaternion b, float time, float dt) => Quaternion.Slerp(a, b, Damp(1, time, dt)); }
[Serializable] public struct CinemachineBlendDefinition { public enum Styles { Cut, EaseInOut, EaseIn, EaseOut, HardIn, HardOut, Linear, Custom } public Styles Style; [Min(0)] public float Time; public AnimationCurve CustomCurve; public CinemachineBlendDefinition(Styles s, float t) { Style = s; Time = t; CustomCurve = null; } internal readonly float At(float t) { t = Mathf.Clamp01(t); return Style switch { Styles.Cut => 1, Styles.EaseInOut => t * t * (3 - 2 * t), Styles.EaseIn => 1 - MathF.Cos(t * MathF.PI / 2), Styles.EaseOut => MathF.Sin(t * MathF.PI / 2), Styles.HardIn => t * t * t, Styles.HardOut => 1 - (1 - t) * (1 - t) * (1 - t), Styles.Custom when CustomCurve is { length: > 0 } => CustomCurve.Evaluate(t), _ => t }; } }
/// A camera that isn't one yet: where to stand and look. The brain on the real camera follows the most important of these.
[DisallowMultipleComponent] public class CinemachineCamera : Behaviour {
    internal static readonly List<CinemachineCamera> all = new(); static int clock; internal int since, frame = -1; bool fresh = true; CameraState st; Vector3 lastTarget; [Show] public int Priority { get; set; } [Show]
public Transform Follow
{
    get
    {
        if (!(fol != null))
        {
            if (!Runtime.isPlaying || !(borrowedFollow != null))
            {
                return fol;
            }
            return borrowedFollow;
        }
        return fol;
    }
    set
    {
        fol = value;
    }
} [Show]
public Transform LookAt
{
    get
    {
        if (!(loo != null))
        {
            if (!Runtime.isPlaying || !(borrowedLook != null))
            {
                return loo;
            }
            return borrowedLook;
        }
        return loo;
    }
    set
    {
        loo = value;
    }
} public LensSettings Lens = LensSettings.Default; public CameraState State => st; public bool PreviousStateIsValid { get => !fresh; set => fresh = !value; } public bool IsLive => CinemachineBrain.all.Any(b => ReferenceEquals(b.Live, this) || ReferenceEquals(b.from, this) && b.IsBlending); public void Prioritize() => since = ++clock; internal override void Enter() { all.Add(this); since = ++clock; fresh = true; } internal override void Leave() => all.Remove(this); internal override void Added() { var m = Camera.main; if (m != null) { Lens = Lens with { FieldOfView = m.fieldOfView, OrthographicSize = m.orthographicSize, NearClipPlane = m.nearClipPlane, FarClipPlane = m.farClipPlane }; if (transform.position == Vector3.zero) { transform.position = m.transform.position; transform.rotation = m.transform.rotation; } } }
    internal static Vector3 Middle(Transform t) => t.GetComponent<CinemachineTargetGroup>() is { } g ? g.Sphere.position : t.position; public Transform LookAtOrFollow => LookAt != null ? LookAt : Follow;
    /// The target jumped, so the camera jumps with it instead of flying after it.
    public void OnTargetObjectWarped(Transform t, Vector3 d) { if (t != Follow && t != LookAt) return; st.RawPosition += d; transform.position += d; foreach (var s in GetComponents<CinemachineStage>()) s.Shift(d); } public void ForceCameraPosition(Vector3 p, Quaternion r) { transform.position = p; transform.rotation = r; st.RawPosition = p; st.RawOrientation = r; foreach (var s in GetComponents<CinemachineStage>()) s.Force(p, r); }
    internal virtual CameraState Work(float dt)
{
    if (frame == Time.frameCount && Runtime.isPlaying)
    {
        return st;
    }
    frame = Time.frameCount;
    bool flag = fresh || dt < 0f;
    fresh = false;
    if (flag)
    {
        dt = -1f;
    }
    st = new CameraState
    {
        RawPosition = transform.position,
        RawOrientation = transform.rotation,
        OrientationCorrection = Quaternion.identity,
        Lens = Lens
    };
    Transform lookAtOrFollow = LookAtOrFollow;
    if (lookAtOrFollow != null)
    {
        st.HasLookAt = true;
        st.ReferenceLookAt = Middle(lookAtOrFollow);
    }
    CinemachineStage[] components = GetComponents<CinemachineStage>();
    for (int i = 0; i < 4; i++)
    {
        CinemachineStage[] array = components;
        foreach (CinemachineStage cinemachineStage in array)
        {
            if (cinemachineStage.Order == i && cinemachineStage.enabled)
            {
                if (flag)
                {
                    cinemachineStage.Begin(this);
                }
                cinemachineStage.Run(this, ref st, dt);
            }
        }
    }
    transform.position = st.RawPosition;
    transform.rotation = st.RawOrientation;
    return st;
} 
    private Transform fol;

    private Transform loo;

    internal Transform borrowedFollow;

    internal Transform borrowedLook;

    internal CinemachineCameraManagerBase Boss
    {
        get
        {
            Transform parentRaw = transform.parentRaw;
            while ((object)parentRaw != null)
            {
                CinemachineCameraManagerBase component = parentRaw.gameObject.GetComponent<CinemachineCameraManagerBase>();
                if ((object)component != null && component.isActiveAndEnabled)
                {
                    return component;
                }
                parentRaw = parentRaw.parentRaw;
            }
            return null;
        }
    }

    internal void Keep(in CameraState s)
    {
        st = s;
    }
}
/// One step of a camera: 0 where to stand, 1 where to look, 2 limits, 3 shaking.
public abstract class CinemachineStage : Behaviour { internal abstract int Order { get; } internal virtual void Begin(CinemachineCamera c) { } internal abstract void Run(CinemachineCamera c, ref CameraState s, float dt); internal virtual void Shift(Vector3 d) { } internal virtual void Force(Vector3 p, Quaternion r) { } internal static Quaternion Frame(BindingMode m, Transform t, Vector3 eye) => m switch { BindingMode.LockToTarget => t.rotation, BindingMode.LockToTargetWithWorldUp => Quaternion.Euler(0, t.eulerAngles.y, 0), BindingMode.LockToTargetNoRoll => Quaternion.LookRotation(t.forward, MathF.Abs(t.forward.y) > .999f ? t.up : Vector3.up), BindingMode.LazyFollow => (t.position - eye) with { y = 0 } is var d && d.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(d) : Quaternion.identity, _ => Quaternion.identity }; }

/// Keeps an offset from the target.
[DisallowMultipleComponent] public sealed class CinemachineFollow : CinemachineStage { Damper.Trail lag; [Show] public Vector3 FollowOffset { get; set; } = new(0, 2, -6); TargetTracking.TrackerSettings tracker = TargetTracking.TrackerSettings.Default; /// How the camera is tied to what it follows. These are the values shown below.
    public ref TargetTracking.TrackerSettings TrackerSettings => ref tracker; [Show] public BindingMode Binding { get => tracker.BindingMode; set => tracker.BindingMode = value; } [Show] public Vector3 PositionDamping { get => tracker.PositionDamping; set => tracker.PositionDamping = value; } [Show, Min(0)] public float RotationDamping { get => Mathf.Max(tracker.RotationDamping.x, Mathf.Max(tracker.RotationDamping.y, tracker.RotationDamping.z)); set => tracker.RotationDamping = Vector3.one * value; } Quaternion q; Vector3 at; internal override int Order => 0; internal override void Shift(Vector3 d) => at += d; internal override void Run(CinemachineCamera c, ref CameraState s, float dt) { if (c.Follow == null) return; var t = CinemachineCamera.Middle(c.Follow); var w = Frame(Binding, c.Follow, s.RawPosition); if (dt < 0) { q = w; at = t; } q = lag.Turn(q, w, RotationDamping, dt); at += lag.Follow(t - at, q, PositionDamping, dt); s.RawPosition = at + q * FollowOffset; } }
[DisallowMultipleComponent] public sealed class CinemachineHardLockToTarget : CinemachineStage { [Show, Min(0)] public float Damping { get; set; } internal override int Order => 0; Vector3 at; internal override void Shift(Vector3 d) => at += d; internal override void Run(CinemachineCamera c, ref CameraState s, float dt) { if (c.Follow == null) return; var t = CinemachineCamera.Middle(c.Follow); if (dt < 0) at = t; at += Damper.Damp(t - at, Damping, dt); s.RawPosition = at; } }
/// Over the shoulder: the camera turns with its target, which the player's look input turns.
[DisallowMultipleComponent] public sealed class CinemachineThirdPersonFollow : CinemachineStage { Damper.Trail lag; [Show] public Vector3 Damping { get; set; } = new(.1f, .5f, .3f); [Show] public Vector3 ShoulderOffset { get; set; } = new(.5f, -.4f, 0); [Show] public float VerticalArmLength { get; set; } = .4f; [Show, Range(0, 1)] public float CameraSide { get; set; } = 1; [Show, Min(0)] public float CameraDistance { get; set; } = 2; [Show] public bool AvoidObstacles { get; set; } = true; [Show] public LayerMask CollisionFilter { get; set; } = 1; [Show, Range(.001f, 1)] public float CameraRadius { get; set; } = .2f; [Show, Min(0)] public float DampingFromCollision { get; set; } = 2; Vector3 at; float pull; internal override int Order => 0; internal override void Shift(Vector3 d) => at += d; internal override void Run(CinemachineCamera c, ref CameraState s, float dt) { if (c.Follow == null) return; var t = c.Follow.position; var q = c.Follow.rotation; if (dt < 0) { at = t; pull = 0; } var h = Quaternion.LookRotation((q * Vector3.forward) with { y = 0 } is var f && f.sqrMagnitude > 1e-6f ? f : Vector3.forward); at += lag.Follow(t - at, h, Damping, dt); var side = ShoulderOffset; side.x = Mathf.Lerp(-side.x, side.x, CameraSide); var sh = at + h * side; var hand = sh + q * new Vector3(0, VerticalArmLength, 0); var eye = hand - q * Vector3.forward * CameraDistance; if (AvoidObstacles && Runtime.isPlaying) { var d = eye - hand; float want = 0, l = d.magnitude; if (l > 1e-4f && Physics.SphereCast(hand, CameraRadius, d / l, out var hit, l, CollisionFilter, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(c.Follow.root)) want = l - hit.distance; pull = want > pull ? want : pull + Damper.Damp(want - pull, DampingFromCollision, dt); if (l > 1e-4f) eye -= d / l * Mathf.Min(pull, l); } s.RawPosition = eye; s.RawOrientation = q; } }
[Serializable] public struct InputAxis { public float Value, Center; public Vector2 Range; public bool Wrap, Recenter; [Min(0)] public float RecenterWait, RecenterTime; [NonSerialized] internal float idle; public float ClampValue(float v) { float span = Range.y - Range.x; if (!Wrap || span <= 0) return Mathf.Clamp(v, Range.x, Range.y); return Range.x + Mathf.Repeat(v - Range.x, span); } internal void Add(float d, float dt) { if (d != 0) { Value = ClampValue(Value + d); idle = 0; return; } if (!Recenter || dt <= 0) return; idle += dt; if (idle < RecenterWait) return; float to = Center - Value; if (Wrap && Range.y - Range.x is > 0 and var s) to = Mathf.Repeat(to + s / 2, s) - s / 2; Value = ClampValue(Value + Damper.Damp(to, RecenterTime, dt)); } }
public interface IInputAxisOwner { void Turn(float x, float y, float zoom, float dt); }
/// Circles round the target, turned by the player.
[DisallowMultipleComponent] public sealed class CinemachineOrbitalFollow : CinemachineStage, IInputAxisOwner { Damper.Trail lag; public enum OrbitStyles { Sphere, ThreeRing } [Serializable] public struct Ring { [Min(0)] public float Radius; public float Height; } [Show] public Vector3 TargetOffset { get; set; } = new(0, 1, 0); [Show] public OrbitStyles OrbitStyle { get; set; } [Show, Min(.01f)] public float Radius { get; set; } = 6; [Show] public Ring Top { get; set; } = new() { Radius = 2, Height = 5 }; [Show] public Ring Middle { get; set; } = new() { Radius = 6, Height = 2.25f }; [Show] public Ring Bottom { get; set; } = new() { Radius = 2.5f, Height = .1f }; InputAxis h = new() { Range = new(-180, 180), Wrap = true, RecenterWait = 1, RecenterTime = 2 }, v = new() { Value = 17.5f, Center = 17.5f, Range = new(-10, 45), RecenterWait = 1, RecenterTime = 2 }, z = new() { Value = 1, Center = 1, Range = new(.5f, 2), RecenterWait = 1, RecenterTime = 2 }; [Show] public InputAxis HorizontalAxis { get => h; set => h = value; } [Show] public InputAxis VerticalAxis { get => v; set => v = value; } [Show] public InputAxis RadialAxis { get => z; set => z = value; } [Show] public Vector3 PositionDamping { get; set; } = Vector3.one; Vector3 at; internal override int Order => 0; internal override void Shift(Vector3 d) => at += d; public void Turn(float x, float y, float zoom, float dt) { h.Add(x, dt); v.Add(y, dt); z.Add(zoom, dt); }
    static float Cub(float a, float b, float c, float d, float t) => b + .5f * t * (c - a + t * (2 * a - 5 * b + 4 * c - d + t * (3 * (b - c) + d - a))); internal override void Force(Vector3 p, Quaternion r) { var e = r.eulerAngles; h.Value = h.ClampValue(e.y); v.Value = v.ClampValue(Mathf.DeltaAngle(0, e.x)); }
    internal override void Run(CinemachineCamera c, ref CameraState s, float dt) { if (c.Follow == null) return; var t = CinemachineCamera.Middle(c.Follow) + TargetOffset; if (dt < 0) at = t; var q = Quaternion.Euler(0, h.Value, 0); at += lag.Follow(t - at, q, PositionDamping, dt); if (OrbitStyle == OrbitStyles.Sphere) s.RawPosition = at + Quaternion.Euler(v.Value, h.Value, 0) * Vector3.back * (Radius * z.Value); else { float k = Mathf.InverseLerp(v.Range.x, v.Range.y, v.Value) * 2; float r, y; if (k < 1) { r = Cub(Bottom.Radius, Bottom.Radius, Middle.Radius, Top.Radius, k); y = Cub(Bottom.Height, Bottom.Height, Middle.Height, Top.Height, k); } else { r = Cub(Bottom.Radius, Middle.Radius, Top.Radius, Top.Radius, k - 1); y = Cub(Bottom.Height, Middle.Height, Top.Height, Top.Height, k - 1); } s.RawPosition = at - TargetOffset + (Vector3.up * y + q * Vector3.back * r) * z.Value; } } }
/// Moves the camera so the target stays in its part of the screen. The camera's turning is left alone, which suits 2D games.
[DisallowMultipleComponent] public sealed class CinemachinePositionComposer : CinemachineStage { Damper.Trail lag; [Show] public Vector3 TargetOffset { get; set; } [Show, Min(.01f)] public float CameraDistance { get; set; } = 10; [Show] public Vector3 Damping { get; set; } = Vector3.one; [Show] public Vector2 ScreenPosition { get; set; } [Show] public Vector2 DeadZone { get; set; } [Show] public Vector2 HardLimits { get; set; } = new(.8f, .8f); [Show, Range(0, 1)] public float LookaheadTime { get; set; } [Show, Range(0, 30)] public float LookaheadSmoothing { get; set; } = 10; Vector3 last, speed; internal override int Order => 0; internal override void Shift(Vector3 d) => last += d;
    internal override void Run(CinemachineCamera c, ref CameraState s, float dt) { if (c.Follow == null) return; var t = CinemachineCamera.Middle(c.Follow) + c.Follow.rotation * TargetOffset; if (dt < 0) { last = t; speed = default; } else if (dt > 0) { speed = Vector3.Lerp(speed, (t - last) / dt, 1 - MathF.Exp(-dt * 30 / (1 + LookaheadSmoothing))); last = t; t += speed * LookaheadTime; } var q = s.RawOrientation; float a = Lead.Aspect, h = Lead.Ortho ? s.Lens.OrthographicSize * 2 : 2 * CameraDistance * MathF.Tan(s.Lens.FieldOfView * .5f * Mathf.Deg2Rad), w = h * a; var p = Quaternion.Inverse(q) * (t - s.RawPosition); var want = new Vector3(p.x + ScreenPosition.x * w, p.y + ScreenPosition.y * h, p.z - CameraDistance); if (dt < 0) { s.RawPosition += q * want; return; } float Dead(float v, float z) => MathF.Abs(v) <= z ? 0 : v - MathF.Sign(v) * z; var m = new Vector3(Dead(want.x, DeadZone.x * w / 2), Dead(want.y, DeadZone.y * h / 2), want.z); var asked = m; m = lag.Follow(m, Quaternion.identity, Damping, dt); float Hard(float v, float moved, float z) => HardLimits.x <= 0 ? 0 : Dead(v - moved, z); m.x += Hard(want.x, m.x, HardLimits.x * w / 2); m.y += Hard(want.y, m.y, HardLimits.y * h / 2); lag.left = asked - m; s.RawPosition += q * m; } }
/// The size of the picture the brain draws.
static class Lead { internal static float Aspect => CinemachineBrain.all.Count > 0 && CinemachineBrain.all[0].Cam is { } c ? c.aspect : Screen.width / (float)Mathf.Max(1, Screen.height); internal static bool Ortho => (CinemachineBrain.all.Count > 0 ? CinemachineBrain.all[0].Cam : Camera.main)?.orthographic ?? false; }
/// Rides along a spline.
[DisallowMultipleComponent] public sealed class CinemachineSplineDolly : CinemachineStage { [Show] public SplineContainer Spline { get; set; } [Show, Range(0, 1)] public float CameraPosition { get; set; } [Show] public Vector3 SplineOffset { get; set; } [Show] public bool FollowSplineRotation { get; set; } [Show] public bool AutomaticDolly { get; set; } [Show, Min(0)] public float Damping { get; set; } = 1; [Show, Range(-1, 1)] public float AutomaticOffset { get; set; } float now; internal override int Order => 0; internal override void Run(CinemachineCamera c, ref CameraState s, float dt) { if (Spline == null || Spline.Spline.Count == 0) return; if (AutomaticDolly && c.Follow != null) { SplineUtility.GetNearestPoint(Spline.Spline, Spline.transform.InverseTransformPoint(CinemachineCamera.Middle(c.Follow)), out _, out float t); float want = t + AutomaticOffset; CameraPosition = Spline.Spline.Closed ? Mathf.Repeat(want, 1) : Mathf.Clamp01(want); } if (dt < 0) now = CameraPosition; float d = CameraPosition - now; if (Spline.Spline.Closed) d = Mathf.Repeat(d + .5f, 1) - .5f; now += Damper.Damp(d, Damping, dt); if (Spline.Spline.Closed) now = Mathf.Repeat(now, 1); Spline.See(now, out var p, out var w, out var u); var q = w.sqrMagnitude > 1e-9f ? Quaternion.LookRotation(w, u) : Quaternion.identity; s.RawPosition = p + q * SplineOffset; if (FollowSplineRotation) s.RawOrientation = q; } 
    internal float Now => now;
}
/// Turns towards the target, keeping it in its part of the screen.
[DisallowMultipleComponent] public sealed class CinemachineRotationComposer : CinemachineStage { Damper.Trail lag; [Show] public Vector3 TargetOffset { get; set; } [Show] public Vector2 Damping { get; set; } = new(.5f, .5f); [Show] public Vector2 ScreenPosition { get; set; } [Show] public Vector2 DeadZone { get; set; } [Show] public Vector2 HardLimits { get; set; } = new(.8f, .8f); [Show, Range(0, 1)] public float LookaheadTime { get; set; } Vector3 last, speed; Quaternion q; internal override int Order => 1; internal override void Shift(Vector3 d) => last += d; internal override void Force(Vector3 p, Quaternion r) => q = r;
    internal override void Run(CinemachineCamera c, ref CameraState s, float dt) { var l = c.LookAtOrFollow; if (l == null) return; var t = CinemachineCamera.Middle(l) + l.rotation * TargetOffset; if (dt < 0) { last = t; speed = default; } else if (dt > 0) { speed = Vector3.Lerp(speed, (t - last) / dt, 1 - MathF.Exp(-dt * 6)); last = t; t += speed * LookaheadTime; } s.ReferenceLookAt = t; var d = t - s.RawPosition; if (d.sqrMagnitude < 1e-6f) { s.RawOrientation = q; return; } float fv = s.Lens.FieldOfView, fh = 2 * MathF.Atan(MathF.Tan(fv * .5f * Mathf.Deg2Rad) * Lead.Aspect) * Mathf.Rad2Deg; var full = Quaternion.LookRotation(d, MathF.Abs(d.normalized.y) > .9995f ? q * Vector3.up : Vector3.up); var want = full * Quaternion.Euler(ScreenPosition.y * fv, -ScreenPosition.x * fh, 0); if (dt < 0) { q = want; s.RawOrientation = q; return; } Vector3 a = q.eulerAngles, b = want.eulerAngles; float x = Mathf.DeltaAngle(a.x, b.x), y = Mathf.DeltaAngle(a.y, b.y); static float Dead(float v, float z) => MathF.Abs(v) <= z ? 0 : v - MathF.Sign(v) * z; var asked = new Vector3(Dead(x, DeadZone.y * fv / 2), Dead(y, DeadZone.x * fh / 2), 0); var go = lag.Follow(asked, Quaternion.identity, new(Damping.y, Damping.x, 0), dt); float mx = go.x, my = go.y; if (HardLimits.x > 0) { mx += Dead(x - mx, HardLimits.y * fv / 2); my += Dead(y - my, HardLimits.x * fh / 2); lag.left = asked - new Vector3(mx, my, 0); } q = Quaternion.Euler(a.x + mx, a.y + my, 0); s.RawOrientation = q; } }
[DisallowMultipleComponent] public sealed class CinemachineHardLookAt : CinemachineStage { [Show] public Vector3 LookAtOffset { get; set; } internal override int Order => 1; internal override void Run(CinemachineCamera c, ref CameraState s, float dt) { var l = c.LookAtOrFollow; if (l == null) return; var d = CinemachineCamera.Middle(l) + l.rotation * LookAtOffset - s.RawPosition; if (d.sqrMagnitude > 1e-6f) s.RawOrientation = Quaternion.LookRotation(d, MathF.Abs(d.normalized.y) > .9995f ? s.RawOrientation * Vector3.up : Vector3.up); } }
[DisallowMultipleComponent] public sealed class CinemachineRotateWithFollowTarget : CinemachineStage { Damper.Trail lag; [Show, Min(0)] public float Damping { get; set; } Quaternion q; internal override int Order => 1; internal override void Run(CinemachineCamera c, ref CameraState s, float dt) { if (c.Follow == null) return; if (dt < 0) q = c.Follow.rotation; q = lag.Turn(q, c.Follow.rotation, Damping, dt); s.RawOrientation = q; } }
/// Looks around by the player's hand, for first person and free cameras.
[DisallowMultipleComponent] public sealed class CinemachinePanTilt : CinemachineStage, IInputAxisOwner { InputAxis p = new() { Range = new(-180, 180), Wrap = true, RecenterWait = 1, RecenterTime = 2 }, t = new() { Range = new(-70, 70), RecenterWait = 1, RecenterTime = 2 }; [Show] public InputAxis PanAxis { get => p; set => p = value; } [Show] public InputAxis TiltAxis { get => t; set => t = value; } [Show] public bool RelativeToParent { get; set; } internal override int Order => 1; public void Turn(float x, float y, float z, float dt) { p.Add(x, dt); t.Add(y, dt); } internal override void Force(Vector3 a, Quaternion r) { var e = r.eulerAngles; p.Value = p.ClampValue(Mathf.DeltaAngle(0, e.y)); t.Value = t.ClampValue(Mathf.DeltaAngle(0, e.x)); } internal override void Run(CinemachineCamera c, ref CameraState s, float dt) { var q = Quaternion.Euler(t.Value, p.Value, 0); s.RawOrientation = RelativeToParent && transform.parent is { } u ? u.rotation * q : q; } }
/// Moves the camera nearer when something stands between it and the target.
[DisallowMultipleComponent] public sealed class CinemachineDeoccluder : CinemachineStage { [Show] public LayerMask CollideAgainst { get; set; } = 1; [Show] public string IgnoreTag { get; set; } = ""; [Show, Min(0)] public float MinimumDistanceFromTarget { get; set; } = .3f; [Show, Min(.001f)] public float CameraRadius { get; set; } = .2f; [Show, Min(0)] public float Damping { get; set; } = .4f; float pull; internal override int Order => 2; internal override void Begin(CinemachineCamera c) => pull = 0; internal override void Run(CinemachineCamera c, ref CameraState s, float dt) { var l = c.LookAtOrFollow; if (l == null || !Runtime.isPlaying) return; var from = s.ReferenceLookAt; var d = s.RawPosition - from; float len = d.magnitude, want = 0; if (len < MinimumDistanceFromTarget) return; d /= len; float at = MinimumDistanceFromTarget; for (int i = 0; i < 8 && at < len; i++) { if (!Physics.SphereCast(from + d * at, CameraRadius, d, out var h, len - at, CollideAgainst, QueryTriggerInteraction.Ignore)) break; if (h.transform.IsChildOf(l.root) || IgnoreTag != "" && h.collider.CompareTag(IgnoreTag)) { at += h.distance + CameraRadius * 2 + .01f; continue; } want = len - (at + h.distance); break; } pull = want > pull || dt < 0 ? want : pull + Damper.Damp(want - pull, Damping, dt); s.PositionCorrection -= d * pull; } }
/// Keeps what the camera sees inside a 2D shape.
[DisallowMultipleComponent] public sealed class CinemachineConfiner2D : CinemachineStage { [Show] public Collider2D BoundingShape2D { get; set; } [Show, Min(0)] public float Damping { get; set; } Vector3 move; internal override int Order => 2; internal override void Begin(CinemachineCamera c) => move = default; public void InvalidateBoundingShapeCache() { }
    internal override void Run(CinemachineCamera c, ref CameraState s, float dt) { if (BoundingShape2D == null) return; var p = s.RawPosition + s.PositionCorrection; float h = Lead.Ortho ? s.Lens.OrthographicSize : MathF.Abs(p.z - BoundingShape2D.transform.position.z) * MathF.Tan(s.Lens.FieldOfView * .5f * Mathf.Deg2Rad), w = h * Lead.Aspect; var poly = Shape(); Vector2 q = new(p.x, p.y); if (poly == null) { var b = BoundingShape2D.bounds; q.x = b.size.x < w * 2 ? b.center.x : Mathf.Clamp(q.x, b.min.x + w, b.max.x - w); q.y = b.size.y < h * 2 ? b.center.y : Mathf.Clamp(q.y, b.min.y + h, b.max.y - h); } else for (int i = 0; i < 12; i++) { Vector2 push = default; float worst = 1e-3f; for (int k = 0; k < 8; k++) { var o = k switch { 0 => new Vector2(-w, -h), 1 => new(w, -h), 2 => new(w, h), 3 => new(-w, h), 4 => new(-w, 0), 5 => new(w, 0), 6 => new(0, -h), _ => new(0, h) }; var x = q + o; if (Inside(poly, x)) continue; var n = Near(poly, x); if ((n - x).magnitude > worst) { worst = (n - x).magnitude; push = n - x; } } if (push == default) break; q += push; } var want = new Vector3(q.x - p.x, q.y - p.y, 0); move = dt < 0 || Damping <= 0 ? want : move + Damper.Damp(want - move, Damping, dt); s.PositionCorrection += move; }
    Vector2[] Shape() { if (BoundingShape2D is not PolygonCollider2D g) return null; var t = g.transform; return g.GetPath(0).Select(x => { var w = t.TransformPoint(x + g.offset); return new Vector2(w.x, w.y); }).ToArray(); } static bool Inside(Vector2[] g, Vector2 p) { bool r = false; for (int i = 0, j = g.Length - 1; i < g.Length; j = i++) if (g[i].y > p.y != g[j].y > p.y && p.x < (g[j].x - g[i].x) * (p.y - g[i].y) / (g[j].y - g[i].y) + g[i].x) r = !r; return r; } static Vector2 Near(Vector2[] g, Vector2 p) { Vector2 b = p; float d = float.MaxValue; for (int i = 0; i < g.Length; i++) { var a = g[i]; var e = g[(i + 1) % g.Length] - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, e) / Mathf.Max(1e-9f, e.sqrMagnitude)); var q = a + e * t; if ((q - p).sqrMagnitude < d) { d = (q - p).sqrMagnitude; b = q; } } return b; } }
/// Keeps the camera inside a box, sphere or other 3D collider.
[DisallowMultipleComponent] public sealed class CinemachineConfiner3D : CinemachineStage { [Show] public Collider BoundingVolume { get; set; } internal override int Order => 2; internal override void Run(CinemachineCamera c, ref CameraState s, float dt) { if (BoundingVolume == null) return; var p = s.RawPosition + s.PositionCorrection; var t = BoundingVolume.transform; Vector3 q; if (BoundingVolume is BoxCollider b) { var l = t.InverseTransformPoint(p) - b.center; q = t.TransformPoint(b.center + new Vector3(Mathf.Clamp(l.x, -b.size.x / 2, b.size.x / 2), Mathf.Clamp(l.y, -b.size.y / 2, b.size.y / 2), Mathf.Clamp(l.z, -b.size.z / 2, b.size.z / 2))); } else if (BoundingVolume is SphereCollider r) { var o = t.TransformPoint(r.center); float k = r.radius * Mathf.Max(Mathf.Abs(t.lossyScale.x), Mathf.Max(Mathf.Abs(t.lossyScale.y), Mathf.Abs(t.lossyScale.z))); q = (p - o).magnitude <= k ? p : o + (p - o).normalized * k; } else { var x = BoundingVolume.bounds; q = new(Mathf.Clamp(p.x, x.min.x, x.max.x), Mathf.Clamp(p.y, x.min.y, x.max.y), Mathf.Clamp(p.z, x.min.z, x.max.z)); } s.PositionCorrection += q - p; } }
public enum NoiseKind { Handheld, Shake6D, Wobble, Breathing }
/// Small movements, like a camera held by hand.
[DisallowMultipleComponent] public sealed class CinemachineBasicMultiChannelPerlin : CinemachineStage { [Show] public NoiseKind NoiseProfile { get; set; } [Show, Min(0)] public float AmplitudeGain { get; set; } = 1; [Show, Min(0)] public float FrequencyGain { get; set; } = 1; float t; internal override int Order => 3; internal override void Begin(CinemachineCamera c) => t = Mathf.Abs(c.GetInstanceID() * 7.31f % 1000); internal static float Wave(float x, float seed) => (Mathf.PerlinNoise(x, seed) - .5f) * 2; internal override void Run(CinemachineCamera c, ref CameraState s, float dt) { if (dt > 0) t += dt * FrequencyGain; var (p, r, f) = NoiseProfile switch { NoiseKind.Shake6D => (.12f, 2.2f, 6f), NoiseKind.Wobble => (.25f, 1.5f, .8f), NoiseKind.Breathing => (.03f, .35f, .35f), _ => (.04f, .9f, 1.1f) }; float N(int i, float k) => Wave(t * f * k, i * 17.7f + 3.1f) * .75f + Wave(t * f * k * 2.7f, i * 17.7f + 9.4f) * .25f; s.PositionCorrection += s.RawOrientation * new Vector3(N(0, 1), N(1, 1.1f), N(2, .9f)) * p * AmplitudeGain; s.OrientationCorrection *= Quaternion.Euler(N(3, 1) * r * AmplitudeGain, N(4, 1.05f) * r * AmplitudeGain, N(5, .8f) * r * .5f * AmplitudeGain); } }
/// Sends a shock, such as an explosion, that listening cameras feel.
public sealed class CinemachineImpulseSource : Behaviour { public enum Shapes { Recoil, Bump, Explosion, Rumble } [Show] public int ImpulseChannel { get; set; } = 1; [Show] public Shapes ImpulseShape { get; set; } = Shapes.Bump; [Show, Min(.01f)] public float ImpulseDuration { get; set; } = .3f; [Show] public Vector3 DefaultVelocity { get; set; } = Vector3.down; [Show, Min(0)] public float DissipationDistance { get; set; } = 100; internal struct Hit { public Vector3 at, v; public float t0, len, far; public Shapes s; public int ch; } internal static readonly List<Hit> live = new(); public void GenerateImpulse() => GenerateImpulseAtPositionWithVelocity(transform.position, DefaultVelocity); public void GenerateImpulse(float force) => GenerateImpulseAtPositionWithVelocity(transform.position, DefaultVelocity * force); public void GenerateImpulse(Vector3 v) => GenerateImpulseAtPositionWithVelocity(transform.position, v); public void GenerateImpulseWithForce(float f) => GenerateImpulse(f); public void GenerateImpulseWithVelocity(Vector3 v) => GenerateImpulse(v); public void GenerateImpulseAtPositionWithVelocity(Vector3 p, Vector3 v) => live.Add(new() { at = p, v = v, t0 = Time.time, len = ImpulseDuration, far = DissipationDistance, s = ImpulseShape, ch = ImpulseChannel });
    internal static Vector3 At(Vector3 p, int mask) { live.RemoveAll(h => Time.time - h.t0 > h.len); Vector3 r = default; foreach (var h in live) { if ((h.ch & mask) == 0) continue; float x = (Time.time - h.t0) / h.len, d = h.far <= 0 ? 1 : 1 - Mathf.Clamp01((p - h.at).magnitude / h.far), e = h.s switch { Shapes.Recoil => MathF.Exp(-x * 5) * MathF.Sin(MathF.Min(1, x * 8) * MathF.PI / 2), Shapes.Explosion => MathF.Exp(-x * 4) * MathF.Cos(x * 38), Shapes.Rumble => MathF.Sin(x * MathF.PI) * CinemachineBasicMultiChannelPerlin.Wave(x * h.len * 18, 5.3f) * 1.6f, _ => MathF.Exp(-x * 5) * MathF.Sin(x * MathF.PI * 4) }; r += h.v * (e * d * d); } return r; } }
[DisallowMultipleComponent] public sealed class CinemachineImpulseListener : CinemachineStage { [Show] public int ChannelMask { get; set; } = 1; [Show, Min(0)] public float Gain { get; set; } = 1; [Show] public bool UseCameraSpace { get; set; } = true; [Show, Min(0)] public float RotationGain { get; set; } = 3; internal override int Order => 3; internal override void Run(CinemachineCamera c, ref CameraState s, float dt) { if (!Runtime.isPlaying) return; var d = CinemachineImpulseSource.At(s.RawPosition, ChannelMask) * (Gain * .3f); if (d == Vector3.zero) return; s.PositionCorrection += UseCameraSpace ? s.RawOrientation * d : d; s.OrientationCorrection *= Quaternion.Euler(-d.y * RotationGain, d.x * RotationGain, d.x * RotationGain * .5f); } }
/// Several targets treated as one.
[DisallowMultipleComponent] public sealed class CinemachineTargetGroup : MonoBehaviour { [Serializable] public sealed class Target { public Transform Object; [Min(0)] public float Weight = 1, Radius = .5f; } [Show] public List<Target> Targets { get; set; } = new(); public void AddMember(Transform t, float w, float r) => Targets.Add(new() { Object = t, Weight = w, Radius = r }); public void RemoveMember(Transform t) => Targets.RemoveAll(x => x.Object == t); public int FindMember(Transform t) => Targets.FindIndex(x => x.Object == t); public BoundingSphere Sphere { get { Vector3 c = default; float w = 0; foreach (var t in Targets) if (t?.Object != null && t.Weight > 0) { c += t.Object.position * t.Weight; w += t.Weight; } if (w <= 0) return new(transform.position, 0); c /= w; float r = 0; foreach (var t in Targets) if (t?.Object != null && t.Weight > 0) r = Mathf.Max(r, (t.Object.position - c).magnitude + t.Radius); return new(c, r); } } void LateUpdate() => transform.position = Sphere.position; }

/// Moves back or zooms out until the whole group is in the picture.
[DisallowMultipleComponent] public sealed class CinemachineGroupFraming : CinemachineStage { [Show, Range(.1f, 2)] public float FramingSize { get; set; } = .8f; [Show] public bool ZoomInsteadOfMoving { get; set; } [Show, Min(0)] public float Damping { get; set; } = 2; [Show] public Vector2 DistanceRange { get; set; } = new(1, 100); [Show] public Vector2 FovRange { get; set; } = new(10, 100); [Show] public Vector2 OrthoSizeRange { get; set; } = new(1, 100); float now; internal override int Order => 2; internal override void Run(CinemachineCamera c, ref CameraState s, float dt) { if (c.LookAtOrFollow?.GetComponent<CinemachineTargetGroup>() is not { } g) return; var b = g.Sphere; if (b.radius <= 0) return; float a = Mathf.Min(1, Lead.Aspect), r = b.radius / FramingSize; float want; var d = s.RawPosition - b.position; if (Lead.Ortho) want = Mathf.Clamp(r / a, OrthoSizeRange.x, OrthoSizeRange.y); else if (ZoomInsteadOfMoving) want = Mathf.Clamp(2 * MathF.Atan(r / a / Mathf.Max(.1f, d.magnitude)) * Mathf.Rad2Deg, FovRange.x, FovRange.y); else want = Mathf.Clamp(r / a / MathF.Tan(s.Lens.FieldOfView * .5f * Mathf.Deg2Rad), DistanceRange.x, DistanceRange.y); if (dt < 0) now = want; now += Damper.Damp(want - now, Damping, dt); if (Lead.Ortho) s.Lens.OrthographicSize = now; else if (ZoomInsteadOfMoving) s.Lens.FieldOfView = now; else if (d.sqrMagnitude > 1e-6f) s.PositionCorrection += b.position + d.normalized * now - s.RawPosition; } }
/// Turns a camera with the player's finger, mouse or right stick.
[DisallowMultipleComponent] public sealed class CinemachineInputAxisController : MonoBehaviour { [Show] public InputSystem.InputActionReference LookAction { get; set; } [Show] public InputSystem.InputActionReference ZoomAction { get; set; } [Show] public float HorizontalGain { get; set; } = 1; [Show] public float VerticalGain { get; set; } = 1; [Show] public float ZoomGain { get; set; } = 1; [Show] public bool InvertY { get; set; } [Show] public bool DragWithTouch { get; set; } = true; [Show, Range(0, 1), Tooltip("Touches that begin left of this part of the screen are for walking")] public float TouchAreaStart { get; set; } = .35f; int finger = -1; float gap; internal static readonly List<int> uiFingers = new();
    void OnEnable() { LookAction?.action?.Enable(); ZoomAction?.action?.Enable(); } void Update() { float dt = Time.unscaledDeltaTime; Vector2 look = default; float zoom = 0; if (LookAction?.action is { } a) look = a.ReadValue<Vector2>() is var q && a.activeControl?.device is InputSystem.Gamepad ? q * (120 * dt) : q; else { if (InputSystem.Gamepad.current is { } g) look += g.rightStick.value * (160 * dt); if (DragWithTouch) { var t = Input.touches; if (finger >= 0 && !t.Any(x => x.fingerId == finger && x.phase is not (TouchPhase.Ended or TouchPhase.Canceled))) finger = -1; foreach (var x in t) if (finger < 0 && x.phase == TouchPhase.Began && x.position.x >= Screen.width * TouchAreaStart && !(EventSystems.EventSystem.current?.IsPointerOverGameObject(x.fingerId) ?? false)) finger = x.fingerId; foreach (var x in t) if (x.fingerId == finger) look += x.deltaPosition * (180f / Mathf.Max(1, Screen.height)); if (t.Length == 2 && t.All(x => x.position.x >= Screen.width * TouchAreaStart)) { float d = (t[0].position - t[1].position).magnitude; if (gap > 0) zoom -= (d - gap) / Mathf.Max(1, Screen.height) * 2; gap = d; look = default; } else gap = 0; if (t.Length == 0 && Input.GetMouseButton(0) && !Input.GetMouseButtonDown(0) && !(EventSystems.EventSystem.current?.IsPointerOverGameObject() ?? false)) look += Input.MouseDelta * (180f / Mathf.Max(1, Screen.height)); } zoom -= Input.mouseScrollDelta.y * .1f; } if (ZoomAction?.action is { } z) zoom += z.ReadValue<float>(); foreach (var o in GetComponents<Behaviour>()) if (o is IInputAxisOwner w && o.enabled) w.Turn(look.x * HorizontalGain, (InvertY ? look.y : -look.y) * VerticalGain, zoom * ZoomGain, dt); } }
/// Sits on the real camera and gives it the picture of the most important virtual camera, with blends between them.
/// What all virtual cameras share. The event tells that a camera stands at its new place, for things that move along with it.
public static class CinemachineCore { public sealed class BrainEvent : Star3D.Events.UnityEvent<CinemachineBrain> { } public static BrainEvent CameraUpdatedEvent = new(); public static int VirtualCameraCount => CinemachineCamera.all.Count; public static CinemachineCamera GetVirtualCamera(int index) => CinemachineCamera.all[index]; public static bool IsLive(CinemachineCamera cam) => CinemachineBrain.all.Any(b => ReferenceEquals(b.Live, cam)); }
[DisallowMultipleComponent, RequireComponent(typeof(Camera))] public sealed class CinemachineBrain : Behaviour { [Serializable] public sealed class CustomBlend { public string From = "**ANY CAMERA**", To = "**ANY CAMERA**"; public CinemachineBlendDefinition Blend = new(CinemachineBlendDefinition.Styles.EaseInOut, 1); } public enum UpdateMethods { FixedUpdate, LateUpdate, ManualUpdate } internal static readonly List<CinemachineBrain> all = new(); Camera cam; internal Camera Cam => cam = cam != null ? cam : GetComponent<Camera>(); [Show] public CinemachineBlendDefinition DefaultBlend { get; set; } = new(CinemachineBlendDefinition.Styles.EaseInOut, 2); [Show] public List<CustomBlend> CustomBlends { get; set; } = new(); [Show] public bool IgnoreTimeScale { get; set; } [Show] public UpdateMethods UpdateMethod { get; set; } = UpdateMethods.LateUpdate; internal CinemachineCamera Live, from; CameraState left, shown; float t; CinemachineBlendDefinition by; bool begun; public CinemachineCamera ActiveVirtualCamera => Live; public bool IsBlending => from is not null || t < by.Time && begun && by.Style != 0; public CameraState CurrentCameraState => shown; public event Action<CinemachineCamera, CinemachineCamera> CameraActivated; internal override void Enter() { all.Add(this); begun = false; Live = from = null; } internal override void Leave() => all.Remove(this);
    internal (CinemachineCamera a, CinemachineCamera b, float w)? force;
    internal static void TickAll(float dt)
{
    CinemachineBrain[] array = all.ToArray();
    foreach (CinemachineBrain cinemachineBrain in array)
    {
        if (cinemachineBrain.isActiveAndEnabled && cinemachineBrain.UpdateMethod != UpdateMethods.ManualUpdate)
        {
            cinemachineBrain.ManualUpdate(cinemachineBrain.IgnoreTimeScale ? Time.unscaledDeltaTime : dt);
            if (Runtime.isPlaying) CinemachineCore.CameraUpdatedEvent.Invoke(cinemachineBrain);
        }
    }
    if (Runtime.isPlaying)
    {
        CinemachineVolumeSettings.Fade();
    }
} public void ManualUpdate() => ManualUpdate(Time.deltaTime); private void ManualUpdate(float dt)
{
    (CinemachineCamera, CinemachineCamera, float)? tuple = force;
    if (tuple.HasValue)
    {
        (CinemachineCamera, CinemachineCamera, float) valueOrDefault = tuple.GetValueOrDefault();
        if (valueOrDefault.Item2 != null)
        {
            CameraState b = valueOrDefault.Item2.Work(dt);
            shown = ((valueOrDefault.Item1 != null && valueOrDefault.Item3 < 1f) ? CameraState.Mix(valueOrDefault.Item1.Work(dt), in b, valueOrDefault.Item3) : b);
            Live = valueOrDefault.Item2;
            from = null;
            t = by.Time;
            Push();
            return;
        }
    }
    CinemachineCamera cinemachineCamera = null;
    foreach (CinemachineCamera item in CinemachineCamera.all)
    {
        if (item.isActiveAndEnabled && (object)item.Boss == null && ((int)Cam.cullingMask & (1 << item.gameObject.layer)) != 0 && ((object)cinemachineCamera == null || item.Priority > cinemachineCamera.Priority || (item.Priority == cinemachineCamera.Priority && item.since > cinemachineCamera.since)))
        {
            cinemachineCamera = item;
        }
    }
    if ((object)cinemachineCamera == null)
    {
        Live = null;
        begun = false;
        return;
    }
    if ((object)cinemachineCamera != Live)
    {
        CinemachineCamera live = Live;
        bool flag = live?.destroyed ?? true;
        if (begun && (object)live != null)
        {
            by = Between(live, cinemachineCamera);
            left = shown;
            from = ((!flag && live.isActiveAndEnabled && t >= by.Time) ? live : null);
            t = 0f;
            if (by.Style == CinemachineBlendDefinition.Styles.Cut)
            {
                t = (by.Time = 0f);
            }
        }
        else
        {
            by = default;
            t = 0f;
        }
        Live = cinemachineCamera;
        if ((object)from == null && by.Time <= 0f)
        {
            cinemachineCamera.PreviousStateIsValid = false;
        }
        try
        {
            CameraActivated?.Invoke(live, cinemachineCamera);
        }
        catch (Exception e)
        {
            Debug.LogException(e, this);
        }
    }
    begun = true;
    CameraState b2 = Live.Work(dt);
    if (t < by.Time)
    {
        t += dt;
        float num = by.At(t / by.Time);
        if ((object)from != null && (from.destroyed || !from.isActiveAndEnabled))
        {
            from = null;
        }
        shown = CameraState.Mix(((object)from != null) ? from.Work(dt) : left, in b2, num);
        if (t >= by.Time)
        {
            from = null;
        }
    }
    else
    {
        from = null;
        shown = b2;
    }
    Push();
}
    CinemachineBlendDefinition Between(CinemachineCamera a, CinemachineCamera b) { const string Any = "**ANY CAMERA**"; CustomBlend best = null; int k = -1; foreach (var c in CustomBlends) { bool x = c.From == a.name, y = c.To == b.name; if (!(x || c.From is Any or "") || !(y || c.To is Any or "")) continue; int r = (x ? 2 : 0) + (y ? 1 : 0); if (r > k) { k = r; best = c; } } return best?.Blend ?? DefaultBlend; } void Push() { var tr = transform; tr.position = shown.GetFinalPosition(); tr.rotation = shown.GetFinalOrientation(); var c = Cam; if (c == null) return; c.fieldOfView = shown.Lens.FieldOfView; c.orthographicSize = shown.Lens.OrthographicSize; c.nearClipPlane = shown.Lens.NearClipPlane; c.farClipPlane = shown.Lens.FarClipPlane; }
    /// Shows in the editor where the camera would be, without touching how anything is saved.
    internal static CameraState? Peek(Camera cam)
{
    CinemachineBrain component = cam.GetComponent<CinemachineBrain>();
    if ((object)component == null || !component.enabled)
    {
        return null;
    }
    CinemachineCamera cinemachineCamera = null;
    foreach (CinemachineCamera item in CinemachineCamera.all)
    {
        if (item.isActiveAndEnabled && (object)item.Boss == null && ((object)cinemachineCamera == null || item.Priority > cinemachineCamera.Priority || (item.Priority == cinemachineCamera.Priority && item.since > cinemachineCamera.since)))
        {
            cinemachineCamera = item;
        }
    }
    return cinemachineCamera?.Work(-1f);
} 
    internal float WeightOf(CinemachineCamera c)
    {
        float num = ((!IsBlending) ? 1f : by.At(t / Mathf.Max(1E-05f, by.Time)));
        CinemachineCameraManagerBase boss = c.Boss;
        while ((object)boss != null)
        {
            c = boss;
            boss = boss.Boss;
        }
        if ((object)Live != c)
        {
            if ((object)from != c || !IsBlending)
            {
                return 0f;
            }
            return 1f - num;
        }
        return num;
    }
}
