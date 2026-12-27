using Star3D;
using Star3D.Cinema;
using System;
using System.Collections.Generic;

namespace Cinemachine;

[DisallowMultipleComponent]
public abstract class CinemachineVirtualCameraBase : CinemachineCamera
{
}

public class CinemachineComposer(CinemachineRotationComposer c)
{
    public Vector3 m_TrackedObjectOffset
    {
        get
        {
            return c.TargetOffset;
        }
        set
        {
            c.TargetOffset = value;
        }
    }

    public float m_HorizontalDamping
    {
        get
        {
            return c.Damping.x;
        }
        set
        {
            CinemachineRotationComposer cinemachineRotationComposer = c;
            Vector2 damping = c.Damping;
            damping.x = value;
            cinemachineRotationComposer.Damping = damping;
        }
    }

    public float m_VerticalDamping
    {
        get
        {
            return c.Damping.y;
        }
        set
        {
            CinemachineRotationComposer cinemachineRotationComposer = c;
            Vector2 damping = c.Damping;
            damping.y = value;
            cinemachineRotationComposer.Damping = damping;
        }
    }
}

[DisallowMultipleComponent]
public class CinemachineVirtualCamera : CinemachineVirtualCameraBase
{
    private readonly Dictionary<Type, object> old = new Dictionary<Type, object>();

    public Transform m_Follow
    {
        get
        {
            return Follow;
        }
        set
        {
            Follow = value;
        }
    }

    public Transform m_LookAt
    {
        get
        {
            return LookAt;
        }
        set
        {
            LookAt = value;
        }
    }

    public LensSettings m_Lens
    {
        get
        {
            return Lens;
        }
        set
        {
            Lens = value;
        }
    }

    public int m_Priority
    {
        get
        {
            return Priority;
        }
        set
        {
            Priority = value;
        }
    }

    public T GetCinemachineComponent<T>() where T : class
    {
        if (typeof(Component).IsAssignableFrom(typeof(T)))
        {
            return GetComponent(typeof(T)) as T;
        }
        if (old.TryGetValue(typeof(T), out var value))
        {
            return (T)value;
        }
        object obj;
        if (!(typeof(T) == typeof(CinemachineTransposer)))
        {
            if (!(typeof(T) == typeof(CinemachineFramingTransposer)))
            {
                if (!(typeof(T) == typeof(CinemachineComposer)))
                {
                    if (!(typeof(T) == typeof(Cinemachine3rdPersonFollow)))
                    {
                        obj = null;
                    }
                    else
                    {
                        CinemachineThirdPersonFollow component = GetComponent<CinemachineThirdPersonFollow>();
                        obj = (((object)component != null) ? new Cinemachine3rdPersonFollow(component) : null);
                    }
                }
                else
                {
                    CinemachineRotationComposer component2 = GetComponent<CinemachineRotationComposer>();
                    obj = (((object)component2 != null) ? new CinemachineComposer(component2) : null);
                }
            }
            else
            {
                CinemachinePositionComposer component3 = GetComponent<CinemachinePositionComposer>();
                obj = (((object)component3 != null) ? new CinemachineFramingTransposer(component3) : null);
            }
        }
        else
        {
            CinemachineFollow component4 = GetComponent<CinemachineFollow>();
            obj = (((object)component4 != null) ? new CinemachineTransposer(component4) : null);
        }
        object obj2 = obj;
        if (obj2 != null)
        {
            old[typeof(T)] = obj2;
        }
        return (T)obj2;
    }

    public T AddCinemachineComponent<T>() where T : class
    {
        T cinemachineComponent = GetCinemachineComponent<T>();
        if (cinemachineComponent != null)
        {
            return cinemachineComponent;
        }
        if (typeof(T) == typeof(CinemachineTransposer))
        {
            gameObject.AddComponent<CinemachineFollow>();
        }
        else if (typeof(T) == typeof(CinemachineFramingTransposer))
        {
            gameObject.AddComponent<CinemachinePositionComposer>();
        }
        else if (typeof(T) == typeof(CinemachineComposer))
        {
            gameObject.AddComponent<CinemachineRotationComposer>();
        }
        else if (typeof(T) == typeof(Cinemachine3rdPersonFollow))
        {
            gameObject.AddComponent<CinemachineThirdPersonFollow>();
        }
        else if (typeof(Component).IsAssignableFrom(typeof(T)))
        {
            gameObject.AddComponent(typeof(T));
        }
        return GetCinemachineComponent<T>();
    }

    internal override void Added()
    {
        base.Added();
        if (GetComponent<CinemachineStage>() == null)
        {
            gameObject.AddComponent<CinemachineFollow>();
            gameObject.AddComponent<CinemachineRotationComposer>();
        }
    }
}

public class CinemachineTransposer(CinemachineFollow f)
{
    public Vector3 m_FollowOffset
    {
        get
        {
            return f.FollowOffset;
        }
        set
        {
            f.FollowOffset = value;
        }
    }

    public float m_XDamping
    {
        get
        {
            return f.PositionDamping.x;
        }
        set
        {
            CinemachineFollow cinemachineFollow = f;
            Vector3 positionDamping = f.PositionDamping;
            positionDamping.x = value;
            cinemachineFollow.PositionDamping = positionDamping;
        }
    }

    public float m_YDamping
    {
        get
        {
            return f.PositionDamping.y;
        }
        set
        {
            CinemachineFollow cinemachineFollow = f;
            Vector3 positionDamping = f.PositionDamping;
            positionDamping.y = value;
            cinemachineFollow.PositionDamping = positionDamping;
        }
    }

    public float m_ZDamping
    {
        get
        {
            return f.PositionDamping.z;
        }
        set
        {
            CinemachineFollow cinemachineFollow = f;
            Vector3 positionDamping = f.PositionDamping;
            positionDamping.z = value;
            cinemachineFollow.PositionDamping = positionDamping;
        }
    }

    public float m_YawDamping
    {
        get
        {
            return f.RotationDamping;
        }
        set
        {
            f.RotationDamping = value;
        }
    }

    public BindingMode m_BindingMode
    {
        get
        {
            return f.Binding;
        }
        set
        {
            f.Binding = value;
        }
    }
}

[DisallowMultipleComponent]
public class CinemachineFreeLook : CinemachineVirtualCameraBase
{
    public sealed class Axis(Func<InputAxis> get, Action<InputAxis> set)
    {
        public float Value
        {
            get
            {
                return get().Value;
            }
            set
            {
                InputAxis obj = get();
                obj.Value = value;
                set(obj);
            }
        }

        public float m_MaxSpeed { get; set; } = 300f;

        public bool m_InvertInput { get; set; }

        public string m_InputAxisName { get; set; } = "";
    }

    private Axis x;

    private Axis y;

    private CinemachineOrbitalFollow O => GetComponent<CinemachineOrbitalFollow>();

    public Transform m_Follow
    {
        get
        {
            return Follow;
        }
        set
        {
            Follow = value;
        }
    }

    public Transform m_LookAt
    {
        get
        {
            return LookAt;
        }
        set
        {
            LookAt = value;
        }
    }

    public LensSettings m_Lens
    {
        get
        {
            return Lens;
        }
        set
        {
            Lens = value;
        }
    }

    public Axis m_XAxis => x ?? (x = new Axis(() => O.HorizontalAxis, (InputAxis v) =>
    {
        O.HorizontalAxis = v;
    }));

    public Axis m_YAxis => y ?? (y = new Axis(() => O.VerticalAxis, (InputAxis v) =>
    {
        O.VerticalAxis = v;
    }));

    internal override void Added()
    {
        base.Added();
        if (O == null)
        {
            gameObject.AddComponent<CinemachineOrbitalFollow>().OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.ThreeRing;
            gameObject.AddComponent<CinemachineRotationComposer>();
            gameObject.AddComponent<CinemachineInputAxisController>();
        }
    }
}

public class CinemachineFramingTransposer(CinemachinePositionComposer c)
{
    public float m_CameraDistance
    {
        get
        {
            return c.CameraDistance;
        }
        set
        {
            c.CameraDistance = value;
        }
    }

    public Vector3 m_TrackedObjectOffset
    {
        get
        {
            return c.TargetOffset;
        }
        set
        {
            c.TargetOffset = value;
        }
    }

    public float m_XDamping
    {
        get
        {
            return c.Damping.x;
        }
        set
        {
            CinemachinePositionComposer cinemachinePositionComposer = c;
            Vector3 damping = c.Damping;
            damping.x = value;
            cinemachinePositionComposer.Damping = damping;
        }
    }

    public float m_YDamping
    {
        get
        {
            return c.Damping.y;
        }
        set
        {
            CinemachinePositionComposer cinemachinePositionComposer = c;
            Vector3 damping = c.Damping;
            damping.y = value;
            cinemachinePositionComposer.Damping = damping;
        }
    }

    public float m_ZDamping
    {
        get
        {
            return c.Damping.z;
        }
        set
        {
            CinemachinePositionComposer cinemachinePositionComposer = c;
            Vector3 damping = c.Damping;
            damping.z = value;
            cinemachinePositionComposer.Damping = damping;
        }
    }
}

public class Cinemachine3rdPersonFollow(CinemachineThirdPersonFollow c)
{
    public Vector3 ShoulderOffset
    {
        get
        {
            return c.ShoulderOffset;
        }
        set
        {
            c.ShoulderOffset = value;
        }
    }

    public float VerticalArmLength
    {
        get
        {
            return c.VerticalArmLength;
        }
        set
        {
            c.VerticalArmLength = value;
        }
    }

    public float CameraSide
    {
        get
        {
            return c.CameraSide;
        }
        set
        {
            c.CameraSide = value;
        }
    }

    public float CameraDistance
    {
        get
        {
            return c.CameraDistance;
        }
        set
        {
            c.CameraDistance = value;
        }
    }

    public Vector3 Damping
    {
        get
        {
            return c.Damping;
        }
        set
        {
            c.Damping = value;
        }
    }
}
