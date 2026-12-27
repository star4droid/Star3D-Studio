using Star3D.Events;
using Star3D.Rendering;
using Star3D.Splines;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Star3D.Cinema;

[DisallowMultipleComponent]
public sealed class CinemachineSplineDollyLookAtTargets : CinemachineStage
{
    [Serializable]
    public class Item
    {
        [Range(0f, 1f)]
        public float Position;

        public Transform LookAt;

        public Vector3 Offset;

        [Min(0.01f)]
        public float Easing = 1f;

        internal Vector3 At
        {
            get
            {
                if (!(LookAt != null))
                {
                    return Offset;
                }
                return LookAt.TransformPoint(Offset);
            }
        }
    }

    [Show]
    public List<Item> Targets { get; set; } = new List<Item>();

    internal override int Order => 1;

    internal override void Run(CinemachineCamera c, ref CameraState s, float dt)
    {
        if (Targets.Count == 0)
        {
            return;
        }
        CinemachineSplineDolly component = c.GetComponent<CinemachineSplineDolly>();
        if ((object)component == null)
        {
            return;
        }
        SplineContainer spline = component.Spline;
        if ((object)spline != null)
        {
            Item[] array = Targets.OrderBy((Item t) => t.Position).ToArray();
            float at = component.Now;
            int num = Array.FindLastIndex(array, (Item x) => x.Position <= at);
            bool closed = spline.Spline.Closed;
            Vector3 vector;
            if (num < 0 && !closed)
            {
                vector = array[0].At;
            }
            else if (num == array.Length - 1 && !closed)
            {
                vector = array[^1].At;
            }
            else
            {
                Item item = array[(num < 0) ? (array.Length - 1) : num];
                Item item2 = array[(num + 1) % array.Length];
                float num2 = Mathf.Repeat(item2.Position - item.Position, 1f);
                float num3 = ((num2 < 1E-05f) ? 0f : (Mathf.Repeat(at - item.Position, 1f) / num2));
                vector = Vector3.Lerp(item.At, item2.At, num3 * num3 * (3f - 2f * num3));
            }
            Vector3 f = vector - (s.RawPosition + s.PositionCorrection);
            if (!(f.sqrMagnitude < 1E-06f))
            {
                s.HasLookAt = true;
                s.ReferenceLookAt = vector;
                s.RawOrientation = Quaternion.LookRotation(f);
            }
        }
    }
}

[DisallowMultipleComponent]
public sealed class CinemachineRecomposer : CinemachineStage
{
    [Show]
    public float Tilt { get; set; }

    [Show]
    public float Pan { get; set; }

    [Show]
    public float Dutch { get; set; }

    [Show]
    [Min(0.01f)]
    public float ZoomScale { get; set; } = 1f;

    internal override int Order => 3;

    internal override void Run(CinemachineCamera c, ref CameraState s, float dt)
    {
        s.OrientationCorrection *= Quaternion.Euler(0f - Tilt, Pan, 0f);
        s.Lens.Dutch += Dutch;
        s.Lens.FieldOfView = Mathf.Clamp(s.Lens.FieldOfView * ZoomScale, 1f, 179f);
        s.Lens.OrthographicSize *= ZoomScale;
    }
}

[DisallowMultipleComponent]
public sealed class CinemachineMixingCamera : CinemachineCameraManagerBase
{
    public const int MaxCameras = 8;

    [Show]
    [Min(0f)]
    [Tooltip("One weight for each camera under this one, in their order")]
    public List<float> Weights { get; set; } = new List<float> { 0.5f, 0.5f };

    public float GetWeight(int i)
    {
        if (i >= Weights.Count)
        {
            return 0f;
        }
        return Weights[i];
    }

    public void SetWeight(int i, float w)
    {
        while (Weights.Count <= i)
        {
            Weights.Add(0f);
        }
        Weights[i] = Mathf.Max(0f, w);
    }

    public float GetWeight(CinemachineCamera c)
    {
        return GetWeight(ChildCameras.IndexOf(c));
    }

    public void SetWeight(CinemachineCamera c, float w)
    {
        int num = ChildCameras.IndexOf(c);
        if (num >= 0)
        {
            SetWeight(num, w);
        }
    }

    private protected override CinemachineCamera Choose(List<CinemachineCamera> l, float dt, out CinemachineBlendDefinition? b)
    {
        b = null;
        return l[0];
    }

    private protected override CameraState Mixed(List<CinemachineCamera> l, float dt)
    {
        List<CinemachineCamera> childCameras = ChildCameras;
        float num = 0f;
        CameraState a = default;
        foreach (CinemachineCamera item in l)
        {
            float weight = GetWeight(childCameras.IndexOf(item));
            if (!(weight <= 0f))
            {
                num += weight;
                CameraState b = item.Work(dt);
                a = ((num == weight) ? b : CameraState.Mix(in a, in b, weight / num));
            }
        }
        if (!(num > 0f))
        {
            return l[0].Work(dt);
        }
        return a;
    }
}

[DisallowMultipleComponent]
public sealed class CinemachineDecollider : CinemachineStage
{
    private Vector3 now;

    [Show]
    [Min(0.01f)]
    public float CameraRadius { get; set; } = 0.4f;

    [Show]
    public LayerMask CollideAgainst { get; set; } = 1;

    [Show]
    public bool KeepAboveTerrain { get; set; } = true;

    [Show]
    [Min(0f)]
    public float Damping { get; set; } = 0.5f;

    internal override int Order => 2;

    internal override void Begin(CinemachineCamera c)
    {
        now = default;
    }

    internal override void Run(CinemachineCamera c, ref CameraState s, float dt)
    {
        if (!Runtime.isPlaying)
        {
            return;
        }
        Vector3 vector = s.RawPosition + s.PositionCorrection;
        Vector3 vector2 = vector;
        if (KeepAboveTerrain)
        {
            Terrain[] activeTerrains = Terrain.activeTerrains;
            if (activeTerrains != null)
            {
                Terrain[] array = activeTerrains;
                foreach (Terrain terrain in array)
                {
                    Vector3 vector3 = vector - terrain.transform.position;
                    Vector3 size = terrain.terrainData.size;
                    if (!(vector3.x < 0f) && !(vector3.z < 0f) && !(vector3.x > size.x) && !(vector3.z > size.z))
                    {
                        float num = terrain.SampleHeight(vector) + terrain.transform.position.y + CameraRadius;
                        if (vector.y < num)
                        {
                            vector.y = num;
                        }
                    }
                }
            }
        }
        Transform lookAtOrFollow = c.LookAtOrFollow;
        for (int j = 0; j < 3; j++)
        {
            bool flag = false;
            Collider[] array2 = Physics.OverlapSphere(vector, CameraRadius, CollideAgainst, QueryTriggerInteraction.Ignore);
            foreach (Collider collider in array2)
            {
                if (!(lookAtOrFollow != null) || !collider.transform.IsChildOf(lookAtOrFollow.root))
                {
                    Vector3 vector4 = collider.ClosestPoint(vector);
                    Vector3 vector5 = vector - vector4;
                    float magnitude = vector5.magnitude;
                    if (magnitude < 0.0001f)
                    {
                        Bounds bounds = collider.bounds;
                        vector5 = vector - bounds.center;
                        vector5 = ((vector5.sqrMagnitude > 1E-06f) ? vector5.normalized : Vector3.up);
                        vector = bounds.center + vector5 * (bounds.extents.magnitude + CameraRadius);
                        flag = true;
                    }
                    else if (magnitude < CameraRadius)
                    {
                        vector = vector4 + vector5 / magnitude * CameraRadius;
                        flag = true;
                    }
                }
            }
            if (!flag)
            {
                break;
            }
        }
        Vector3 vector6 = vector - vector2;
        if (dt < 0f || vector6.sqrMagnitude > now.sqrMagnitude)
        {
            now = vector6;
        }
        else
        {
            now += Damper.Damp(vector6 - now, Vector3.one * Damping, dt);
        }
        s.PositionCorrection += now;
    }
}

[DisallowMultipleComponent]
public sealed class CinemachineCameraOffset : CinemachineStage
{
    [Show]
    [Tooltip("Metres to the right, up and ahead of the camera")]
    public Vector3 Offset { get; set; }

    [Show]
    [Tooltip("Turns the camera so that the target stays where it was in the picture")]
    public bool PreserveComposition { get; set; }

    internal override int Order => 3;

    internal override void Run(CinemachineCamera c, ref CameraState s, float dt)
    {
        Quaternion rawOrientation = s.RawOrientation;
        Vector3 vector = s.RawPosition + s.PositionCorrection;
        Vector3 vector2 = rawOrientation * Offset;
        if (PreserveComposition && s.HasLookAt)
        {
            Vector3 vector3 = s.ReferenceLookAt - vector;
            Vector3 b = vector3 - vector2;
            if (vector3.sqrMagnitude > 1E-06f && b.sqrMagnitude > 1E-06f)
            {
                s.OrientationCorrection = Quaternion.Inverse(rawOrientation) * Quaternion.FromToRotation(vector3, b) * rawOrientation * s.OrientationCorrection;
            }
        }
        s.PositionCorrection += vector2;
    }
}

[DisallowMultipleComponent]
public sealed class CinemachineShotQualityEvaluator : Behaviour
{
    [Show]
    public LayerMask OcclusionLayers { get; set; } = 1;

    [Show]
    public string IgnoreTag { get; set; } = "";

    [Show]
    [Min(0f)]
    public float MinimumDistanceFromTarget { get; set; } = 0.2f;

    [Show]
    [Min(0f)]
    [Tooltip("0 for any distance")]
    public float OptimalDistance { get; set; }

    internal float Judge(in CameraState s, Transform look)
    {
        if (look == null)
        {
            return 1f;
        }
        Vector3 finalPosition = s.GetFinalPosition();
        Vector3 vector = s.ReferenceLookAt - finalPosition;
        float magnitude = vector.magnitude;
        float num = 1f;
        if (magnitude > MinimumDistanceFromTarget && Physics.Raycast(finalPosition, vector, out var hit, magnitude - MinimumDistanceFromTarget, OcclusionLayers, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(look.root) && (!(IgnoreTag != "") || !hit.collider.CompareTag(IgnoreTag)))
        {
            num *= 0.2f;
        }
        if (Vector3.Dot(s.GetFinalOrientation() * Vector3.forward, vector) <= 0f)
        {
            num *= 0.2f;
        }
        if (OptimalDistance > 0f)
        {
            num *= 1f + 0.2f / (1f + MathF.Abs(magnitude - OptimalDistance) / OptimalDistance);
        }
        return num;
    }
}

[DisallowMultipleComponent]
public sealed class CinemachineFollowZoom : CinemachineStage
{
    private float now;

    [Show]
    [Min(0f)]
    [Tooltip("How many metres the view should be wide at the target")]
    public float Width { get; set; } = 2f;

    [Show]
    [Range(0f, 20f)]
    public float Damping { get; set; } = 1f;

    [Show]
    public Vector2 FovRange { get; set; } = new Vector2(3f, 60f);

    internal override int Order => 1;

    internal override void Run(CinemachineCamera c, ref CameraState s, float dt)
    {
        if (!s.HasLookAt)
        {
            return;
        }
        float magnitude = (s.RawPosition - s.ReferenceLookAt).magnitude;
        if (!(magnitude < 0.0001f))
        {
            float num = Mathf.Clamp(2f * MathF.Atan(Width / (2f * magnitude)) * (180f / (float)Math.PI), FovRange.x, FovRange.y);
            if (dt < 0f)
            {
                now = num;
            }
            now += Damper.Damp(num - now, Damping, dt);
            s.Lens.FieldOfView = now;
        }
    }
}

[DisallowMultipleComponent]
public sealed class CinemachineVolumeSettings : CinemachineStage
{
    public enum FocusTrackingMode
    {
        None,
        LookAtTarget,
        FollowTarget,
        CustomTarget,
        Camera
    }

    private Volume v;

    private VolumeProfile own;

    private VolumeProfile from;

    [Show]
    public VolumeProfile Profile { get; set; }

    [Show]
    [Range(0f, 1f)]
    public float Weight { get; set; } = 1f;

    [Show]
    [Tooltip("Keeps something sharp when the profile blurs what is near or far")]
    public FocusTrackingMode FocusTracking { get; set; }

    [Show]
    public Transform FocusTarget { get; set; }

    [Show]
    public float FocusOffset { get; set; }

    internal override int Order => 3;

    internal override void Leave()
    {
        base.Leave();
        if ((object)v != null && !v.destroyed)
        {
            Object.Destroy(v.gameObject);
        }
        v = null;
    }

    internal override void Run(CinemachineCamera c, ref CameraState s, float dt)
    {
        if (!Runtime.isPlaying || Profile == null)
        {
            return;
        }
        if ((object)v == null || v.destroyed)
        {
            GameObject gameObject = new GameObject("Effects of " + name)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            v = gameObject.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = 1000f;
        }
        if ((object)from != Profile)
        {
            from = Profile;
            own = Object.Instantiate(Profile);
            v.sharedProfile = own;
        }
        Transform transform = FocusTracking switch
        {
            FocusTrackingMode.LookAtTarget => c.LookAtOrFollow, 
            FocusTrackingMode.FollowTarget => c.Follow, 
            FocusTrackingMode.CustomTarget => FocusTarget, 
            _ => null, 
        };
        if (FocusTracking != FocusTrackingMode.None)
        {
            float num = ((transform != null) ? (CinemachineCamera.Middle(transform) - s.GetFinalPosition()).magnitude : 0f);
            own.depthOfField.focusDistance = Mathf.Max(0.1f, num + FocusOffset);
        }
        float num2 = 0f;
        foreach (CinemachineBrain item in CinemachineBrain.all)
        {
            num2 = Mathf.Max(num2, item.WeightOf(c));
        }
        v.weight = num2 * Weight;
    }

    internal static void Fade()
    {
        foreach (CinemachineCamera item in CinemachineCamera.all)
        {
            CinemachineVolumeSettings component = item.GetComponent<CinemachineVolumeSettings>();
            if ((object)component == null)
            {
                continue;
            }
            Volume volume = component.v;
            if ((object)volume == null || volume.destroyed)
            {
                continue;
            }
            float num = 0f;
            foreach (CinemachineBrain item2 in CinemachineBrain.all)
            {
                num = Mathf.Max(num, item2.WeightOf(item));
            }
            component.v.weight = num * component.Weight;
        }
    }
}

public abstract class CinemachineCameraManagerBase : CinemachineCamera
{
    private CinemachineCamera now;

    private CinemachineCamera was;

    private CameraState left;

    private CameraState shown;

    private float t;

    private CinemachineBlendDefinition by;

    private int at = -1;

    [Show]
    public CinemachineBlendDefinition DefaultBlend { get; set; } = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.5f);

    [Show]
    public List<CinemachineBrain.CustomBlend> CustomBlends { get; set; } = new List<CinemachineBrain.CustomBlend>();

    public CinemachineCamera LiveChild => now;

    public bool IsBlending => t < by.Time;

    public List<CinemachineCamera> ChildCameras
    {
        get
        {
            List<CinemachineCamera> l = new List<CinemachineCamera>();
            Go(transform);
            return l;
            void Go(Transform p)
            {
                foreach (Transform kid in p.kids)
                {
                    CinemachineCamera component = kid.gameObject.GetComponent<CinemachineCamera>();
                    if ((object)component != null)
                    {
                        l.Add(component);
                    }
                    else
                    {
                        Go(kid);
                    }
                }
            }
        }
    }

    internal CinemachineBlendDefinition Between(CinemachineCamera a, CinemachineCamera b)
    {
        CinemachineBrain.CustomBlend customBlend = null;
        int num = -1;
        foreach (CinemachineBrain.CustomBlend customBlend2 in CustomBlends)
        {
            bool flag = customBlend2.From == a?.name;
            bool flag2 = customBlend2.To == b.name;
            if (!flag)
            {
                string text = customBlend2.From;
                if (!(text == "**ANY CAMERA**") && !(text == ""))
                {
                    continue;
                }
            }
            if (!flag2)
            {
                string text = customBlend2.To;
                if (!(text == "**ANY CAMERA**") && !(text == ""))
                {
                    continue;
                }
            }
            int num2 = (flag ? 2 : 0) + (flag2 ? 1 : 0);
            if (num2 > num)
            {
                num = num2;
                customBlend = customBlend2;
            }
        }
        return customBlend?.Blend ?? DefaultBlend;
    }

    private protected abstract CinemachineCamera Choose(List<CinemachineCamera> l, float dt, out CinemachineBlendDefinition? blend);

    private protected virtual CameraState Mixed(List<CinemachineCamera> l, float dt)
    {
        CinemachineCamera cinemachineCamera = Choose(l, dt, out var blend);
        if (cinemachineCamera == null)
        {
            return base.Work(dt);
        }
        if ((object)cinemachineCamera != now)
        {
            by = ((now == null || dt < 0f) ? default(CinemachineBlendDefinition) : (blend ?? Between(now, cinemachineCamera)));
            if (by.Style == CinemachineBlendDefinition.Styles.Cut)
            {
                by.Time = 0f;
            }
            left = shown;
            was = ((t >= by.Time) ? now : null);
            now = cinemachineCamera;
            t = 0f;
            if (by.Time <= 0f)
            {
                cinemachineCamera.PreviousStateIsValid = false;
            }
        }
        CameraState b = cinemachineCamera.Work(dt);
        if (t < by.Time && dt >= 0f)
        {
            t += dt;
            shown = CameraState.Mix((was != null) ? was.Work(dt) : left, in b, by.At(t / by.Time));
        }
        else
        {
            was = null;
            shown = b;
        }
        return shown;
    }

    internal override CameraState Work(float dt)
    {
        if (at == Time.frameCount && Runtime.isPlaying)
        {
            return shown;
        }
        at = Time.frameCount;
        List<CinemachineCamera> list = ChildCameras.Where((CinemachineCamera c) => c.isActiveAndEnabled).ToList();
        if (list.Count == 0)
        {
            return base.Work(dt);
        }
        foreach (CinemachineCamera item in list)
        {
            if (item.Follow == null)
            {
                item.borrowedFollow = Follow;
            }
            if (item.LookAt == null)
            {
                item.borrowedLook = LookAt;
            }
        }
        shown = Mixed(list, dt);
        Keep(in shown);
        return shown;
    }

    internal override void Added()
    {
        base.Added();
    }
}

[RequireComponent(typeof(CinemachineBrain), null, null)]
public sealed class CinemachineBrainEvents : MonoBehaviour
{
    private CinemachineBrain b;

    [Show]
    public CinemachineCameraEvents.CameraEvent CameraActivatedEvent { get; set; } = new CinemachineCameraEvents.CameraEvent();

    [Show]
    public CinemachineCameraEvents.CameraEvent CameraDeactivatedEvent { get; set; } = new CinemachineCameraEvents.CameraEvent();

    private void OnEnable()
    {
        b = GetComponent<CinemachineBrain>();
        if (b != null)
        {
            b.CameraActivated += Turn;
        }
    }

    private void OnDisable()
    {
        if (b != null)
        {
            b.CameraActivated -= Turn;
        }
    }

    private void Turn(CinemachineCamera was, CinemachineCamera now)
    {
        if ((object)was != null && !was.destroyed)
        {
            CameraDeactivatedEvent.Invoke(was);
        }
        CameraActivatedEvent.Invoke(now);
    }
}

[RequireComponent(typeof(CinemachineImpulseSource), null, null)]
public sealed class CinemachineCollisionImpulseSource : MonoBehaviour
{
    [Show]
    public LayerMask LayerMask { get; set; } = -1;

    [Show]
    public string IgnoreTag { get; set; } = "";

    [Show]
    public bool UseImpactDirection { get; set; }

    [Show]
    public bool ScaleImpactWithMass { get; set; }

    [Show]
    public bool ScaleImpactWithSpeed { get; set; } = true;

    private void Hit(Collider c, Vector3 v)
    {
        if (((int)LayerMask & (1 << c.gameObject.layer)) == 0 || (IgnoreTag != "" && c.CompareTag(IgnoreTag)))
        {
            return;
        }
        CinemachineImpulseSource component = GetComponent<CinemachineImpulseSource>();
        if (!(component == null))
        {
            float num = 1f;
            if (ScaleImpactWithMass)
            {
                num *= GetComponent<Rigidbody>()?.mass ?? 1f;
            }
            if (ScaleImpactWithSpeed)
            {
                num *= MathF.Sqrt(v.magnitude);
            }
            Vector3 vector = ((UseImpactDirection && v.sqrMagnitude > 1E-06f) ? (v.normalized * component.DefaultVelocity.magnitude) : component.DefaultVelocity);
            component.GenerateImpulseAtPositionWithVelocity(transform.position, vector * num);
        }
    }

    private void OnCollisionEnter(Collision c)
    {
        Hit(c.collider, c.relativeVelocity);
    }

    private void OnTriggerEnter(Collider c)
    {
        Hit(c, GetComponent<Rigidbody>()?.linearVelocity ?? Vector3.zero);
    }
}

[DisallowMultipleComponent]
public sealed class CinemachineSplineCart : MonoBehaviour
{
    [Show]
    public SplineContainer Spline { get; set; }

    [Show]
    [Range(0f, 1f)]
    public float SplinePosition { get; set; }

    [Show]
    [Tooltip("Metres a second, 0 to stand")]
    public float Speed { get; set; }

    [Show]
    public bool FollowRotation { get; set; } = true;

    private void Update()
    {
        if (Speed != 0f && Spline != null)
        {
            float num = Spline.CalculateLength();
            if (num > 0.0001f)
            {
                SplinePosition += Speed * Time.deltaTime / num;
                SplinePosition = (Spline.Spline.Closed ? Mathf.Repeat(SplinePosition, 1f) : Mathf.Clamp01(SplinePosition));
            }
        }
        Put();
    }

    public void Put()
    {
        if (!(Spline == null) && Spline.Spline.Count != 0)
        {
            Spline.Evaluate(SplinePosition, out var p, out var way, out var up);
            transform.position = p;
            if (FollowRotation && way.sqrMagnitude > 1E-09f)
            {
                transform.rotation = Quaternion.LookRotation(way, up);
            }
        }
    }
}

[DisallowMultipleComponent]
public sealed class CinemachineClearShot : CinemachineCameraManagerBase
{
    private CinemachineCamera want;

    private new float since;

    private float lived;

    private static CinemachineShotQualityEvaluator plain;

    [Show]
    [Min(0f)]
    public float ActivateAfter { get; set; }

    [Show]
    [Min(0f)]
    public float MinDuration { get; set; }

    [Show]
    public bool RandomizeChoice { get; set; }

    private protected override CinemachineCamera Choose(List<CinemachineCamera> l, float dt, out CinemachineBlendDefinition? blend)
    {
        blend = null;
        lived += Mathf.Max(0f, dt);
        CinemachineCamera cinemachineCamera = null;
        float num = -1f;
        foreach (CinemachineCamera item in RandomizeChoice ? l.OrderBy((CinemachineCamera c) => (c.GetInstanceID() * 7919 + (int)(Time.time / 5f) * 104729) & 0x3FF).ToList() : l)
        {
            CameraState s = item.Work(dt);
            float num2 = (item.GetComponent<CinemachineShotQualityEvaluator>() ?? GetComponent<CinemachineShotQualityEvaluator>() ?? plain ?? (plain = new CinemachineShotQualityEvaluator())).Judge(in s, item.LookAtOrFollow);
            if (num2 > num + 0.001f || (MathF.Abs(num2 - num) <= 0.001f && cinemachineCamera != null && item.Priority > cinemachineCamera.Priority))
            {
                num = num2;
                cinemachineCamera = item;
            }
        }
        CinemachineCamera liveChild = LiveChild;
        if (liveChild == null || dt < 0f || !l.Contains(liveChild))
        {
            lived = 0f;
            want = null;
            return cinemachineCamera;
        }
        if ((object)cinemachineCamera == liveChild || lived < MinDuration)
        {
            want = null;
            return liveChild;
        }
        float num3 = (liveChild.GetComponent<CinemachineShotQualityEvaluator>() ?? GetComponent<CinemachineShotQualityEvaluator>() ?? plain).Judge(liveChild.State, liveChild.LookAtOrFollow);
        if (num <= num3 + 0.05f)
        {
            want = null;
            return liveChild;
        }
        if ((object)want != cinemachineCamera)
        {
            want = cinemachineCamera;
            since = 0f;
        }
        since += dt;
        if (since < ActivateAfter)
        {
            return liveChild;
        }
        want = null;
        lived = 0f;
        return cinemachineCamera;
    }
}

[DisallowMultipleComponent]
public sealed class CinemachineSequencerCamera : CinemachineCameraManagerBase
{
    [Serializable]
    public class Instruction
    {
        public CinemachineCamera Camera;

        public CinemachineBlendDefinition Blend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1f);

        [Min(0f)]
        public float Hold = 1f;
    }

    private int at;

    private float t;

    private bool begun;

    [Show]
    public bool Loop { get; set; }

    [Show]
    public List<Instruction> Instructions { get; set; } = new List<Instruction>();

    public void Restart()
    {
        at = 0;
        t = 0f;
        begun = false;
    }

    internal override void Enter()
    {
        base.Enter();
        Restart();
    }

    private protected override CinemachineCamera Choose(List<CinemachineCamera> l, float dt, out CinemachineBlendDefinition? blend)
    {
        blend = null;
        List<Instruction> list = Instructions.Where((Instruction i) => i.Camera != null && l.Contains(i.Camera)).ToList();
        if (list.Count == 0)
        {
            return l[0];
        }
        if (at >= list.Count)
        {
            at = list.Count - 1;
        }
        if (begun && dt > 0f)
        {
            t += dt;
        }
        begun = true;
        if (t >= list[at].Hold + ((at > 0 || (Loop && t > 0f)) ? list[at].Blend.Time : 0f) && (at + 1 < list.Count || Loop))
        {
            at = (at + 1) % list.Count;
            t = 0f;
        }
        blend = list[at].Blend;
        return list[at].Camera;
    }
}

[DisallowMultipleComponent]
public sealed class CinemachineStateDrivenCamera : CinemachineCameraManagerBase
{
    [Serializable]
    public class Instruction
    {
        [Tooltip("The name of a state, or Layer.State")]
        public string State = "";

        public CinemachineCamera Camera;

        [Min(0f)]
        public float ActivateAfter;

        [Min(0f)]
        public float MinDuration;
    }

    private Instruction on;

    private Instruction next;

    private float wait;

    private float lived;

    [Show]
    public Animator AnimatedTarget { get; set; }

    [Show]
    [Min(0f)]
    public int LayerIndex { get; set; }

    [Show]
    public List<Instruction> Instructions { get; set; } = new List<Instruction>();

    private protected override CinemachineCamera Choose(List<CinemachineCamera> l, float dt, out CinemachineBlendDefinition? blend)
    {
        blend = null;
        lived += Mathf.Max(0f, dt);
        Instruction instruction = null;
        if (AnimatedTarget != null && AnimatedTarget.isActiveAndEnabled)
        {
            AnimatorStateInfo animatorStateInfo = (AnimatedTarget.IsInTransition(LayerIndex) ? AnimatedTarget.GetNextAnimatorStateInfo(LayerIndex) : AnimatedTarget.GetCurrentAnimatorStateInfo(LayerIndex));
            foreach (Instruction instruction2 in Instructions)
            {
                if (instruction2.Camera != null && l.Contains(instruction2.Camera) && animatorStateInfo.IsName(instruction2.State))
                {
                    instruction = instruction2;
                    break;
                }
            }
        }
        if (instruction != null && instruction != on)
        {
            if (next != instruction)
            {
                next = instruction;
                wait = 0f;
            }
            wait += Mathf.Max(0f, dt);
            if (on == null || dt < 0f || (wait >= instruction.ActivateAfter && lived >= on.MinDuration))
            {
                on = instruction;
                next = null;
                lived = 0f;
            }
        }
        else
        {
            next = null;
        }
        if (!(on?.Camera != null) || !l.Contains(on.Camera))
        {
            if (!(LiveChild != null) || !l.Contains(LiveChild))
            {
                return l[0];
            }
            return LiveChild;
        }
        return on.Camera;
    }
}

public sealed class CinemachineCameraEvents : MonoBehaviour
{
    [Serializable]
    public class CameraEvent : UnityEvent<CinemachineCamera>
    {
    }

    private bool on;

    private bool mixing;

    [Show]
    [Tooltip("None for the camera on this object")]
    public CinemachineCamera EventTarget { get; set; }

    [Show]
    public CameraEvent CameraActivatedEvent { get; set; } = new CameraEvent();

    [Show]
    public CameraEvent CameraDeactivatedEvent { get; set; } = new CameraEvent();

    [Show]
    public CameraEvent BlendFinishedEvent { get; set; } = new CameraEvent();

    private void LateUpdate()
    {
        CinemachineCamera c = ((EventTarget != null) ? EventTarget : GetComponent<CinemachineCamera>());
        if (c == null)
        {
            return;
        }
        CinemachineBrain cinemachineBrain = CinemachineBrain.all.FirstOrDefault((CinemachineBrain x) => (object)x.Live == c);
        bool flag = (object)cinemachineBrain != null;
        if (flag != on)
        {
            on = flag;
            mixing = flag && cinemachineBrain.IsBlending;
            if (flag)
            {
                CameraActivatedEvent.Invoke(c);
                if (!mixing)
                {
                    BlendFinishedEvent.Invoke(c);
                }
            }
            else
            {
                CameraDeactivatedEvent.Invoke(c);
            }
        }
        else if (flag && mixing && !cinemachineBrain.IsBlending)
        {
            mixing = false;
            BlendFinishedEvent.Invoke(c);
        }
    }
}
