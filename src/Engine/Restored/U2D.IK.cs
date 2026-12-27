using System;
using System.Collections.Generic;
using System.Linq;

namespace Star3D.U2D.IK;

[DisallowMultipleComponent]
public sealed class IKManager2D : Behaviour
{
    internal static readonly List<IKManager2D> all = new List<IKManager2D>();

    [Show]
    [Range(0f, 1f)]
    public float weight { get; set; } = 1f;

    [Show]
    [Tooltip("In the order they run. None for every solver under this object")]
    public List<Solver2D> solvers { get; set; } = new List<Solver2D>();

    internal override void Enter()
    {
        all.Add(this);
    }

    internal override void Leave()
    {
        all.Remove(this);
    }

    public void AddSolver(Solver2D s)
    {
        if (!solvers.Contains(s))
        {
            solvers.Add(s);
        }
    }

    public void RemoveSolver(Solver2D s)
    {
        solvers.Remove(s);
    }

    public void UpdateManager()
    {
        Solver2D[] array = solvers.Where((Solver2D s) => s != null).ToArray();
        if (array.Length == 0)
        {
            array = GetComponentsInChildren<Solver2D>();
        }
        Solver2D[] array2 = array;
        foreach (Solver2D solver2D in array2)
        {
            if (solver2D.isActiveAndEnabled)
            {
                solver2D.UpdateIK(weight);
            }
        }
    }

    internal static void TickAll()
    {
        IKManager2D[] array = all.ToArray();
        foreach (IKManager2D iKManager2D in array)
        {
            if (iKManager2D.isActiveAndEnabled)
            {
                iKManager2D.UpdateManager();
            }
        }
    }
}

public abstract class Solver2D : MonoBehaviour
{
    private Quaternion[] rest;

    private Transform[] made;

    [Show]
    [Tooltip("The last bone, whose place has to reach the target")]
    public Transform effector { get; set; }

    [Show]
    public Transform target { get; set; }

    [Show]
    [Range(0f, 1f)]
    public float weight { get; set; } = 1f;

    [Show]
    [Tooltip("Turns the last bone as the target is turned")]
    public bool constrainRotation { get; set; } = true;

    [Show]
    [Tooltip("Starts every time from the pose the game began with, instead of from the last one")]
    public bool solveFromDefaultPose { get; set; } = true;

    internal abstract int Links { get; }

    public Transform[] Chain
    {
        get
        {
            if (effector == null)
            {
                return Array.Empty<Transform>();
            }
            List<Transform> list = new List<Transform> { effector };
            Transform parent = effector.parent;
            while (parent != null && list.Count < Links + 1)
            {
                list.Add(parent);
                parent = parent.parent;
            }
            list.Reverse();
            return list.ToArray();
        }
    }

    public bool isValid
    {
        get
        {
            if (effector != null && target != null)
            {
                return Chain.Length >= 2;
            }
            return false;
        }
    }

    private protected abstract void Solve(Vector2[] p, float[] len, Vector2 goal);

    public void UpdateIK(float global)
    {
        float num = weight * global;
        if (num <= 0f || !isValid)
        {
            return;
        }
        Transform[] chain = Chain;
        if (made == null || !made.SequenceEqual(chain, null))
        {
            made = chain;
            rest = chain.Select((Transform x) => x.localRotation).ToArray();
        }
        Quaternion[] array = chain.Select((Transform x) => x.localRotation).ToArray();
        if (solveFromDefaultPose)
        {
            for (int num2 = 0; num2 < chain.Length; num2++)
            {
                chain[num2].localRotation = rest[num2];
            }
        }
        _ = chain[0].position;
        Vector2[] array2 = ((IEnumerable<Transform>)chain).Select((Func<Transform, Vector2>)((Transform x) => x.position)).ToArray();
        float[] array3 = new float[array2.Length - 1];
        for (int num3 = 0; num3 < array3.Length; num3++)
        {
            array3[num3] = (array2[num3 + 1] - array2[num3]).magnitude;
        }
        if (array3.Sum() < 1E-06f)
        {
            return;
        }
        Solve(array2, array3, target.position);
        for (int num4 = 0; num4 < array3.Length; num4++)
        {
            Vector2 a = chain[num4 + 1].position - chain[num4].position;
            Vector2 b = array2[num4 + 1] - array2[num4];
            if (!(a.sqrMagnitude < 1E-12f) && !(b.sqrMagnitude < 1E-12f))
            {
                float deg = Vector2.SignedAngle(a, b);
                chain[num4].rotation = Quaternion.AngleAxis(deg, Vector3.forward) * chain[num4].rotation;
            }
        }
        if (constrainRotation)
        {
            effector.rotation = target.rotation;
        }
        if (num < 1f)
        {
            for (int num5 = 0; num5 < chain.Length; num5++)
            {
                chain[num5].localRotation = Quaternion.Slerp(array[num5], chain[num5].localRotation, num);
            }
        }
    }
}

public sealed class CCDSolver2D : Solver2D
{
    [Show]
    [Min(2f)]
    [Tooltip("Bones counted from the last one")]
    public int chainLength { get; set; } = 3;

    [Show]
    [Range(1f, 50f)]
    public int iterations { get; set; } = 10;

    [Show]
    [Range(0.001f, 0.1f)]
    public float tolerance { get; set; } = 0.01f;

    [Show]
    [Range(0f, 1f)]
    public float velocity { get; set; } = 0.5f;

    internal override int Links => Math.Max(1, chainLength - 1);

    private protected override void Solve(Vector2[] p, float[] l, Vector2 g)
    {
        int num = p.Length - 1;
        for (int i = 0; i < iterations; i++)
        {
            if (!((p[num] - g).magnitude > tolerance))
            {
                break;
            }
            for (int num2 = num - 1; num2 >= 0; num2--)
            {
                float x = Vector2.SignedAngle(p[num] - p[num2], g - p[num2]) * Mathf.Lerp(0.1f, 1f, velocity) * ((float)Math.PI / 180f);
                float num3 = MathF.Cos(x);
                float num4 = MathF.Sin(x);
                for (int j = num2 + 1; j <= num; j++)
                {
                    Vector2 vector = p[j] - p[num2];
                    p[j] = p[num2] + new Vector2(vector.x * num3 - vector.y * num4, vector.x * num4 + vector.y * num3);
                }
            }
        }
    }
}

public sealed class FabrikSolver2D : Solver2D
{
    [Show]
    [Min(2f)]
    [Tooltip("Bones counted from the last one")]
    public int chainLength { get; set; } = 3;

    [Show]
    [Range(1f, 50f)]
    public int iterations { get; set; } = 10;

    [Show]
    [Range(0.001f, 0.1f)]
    public float tolerance { get; set; } = 0.01f;

    internal override int Links => Math.Max(1, chainLength - 1);

    private protected override void Solve(Vector2[] p, float[] l, Vector2 g)
    {
        int num = p.Length - 1;
        Vector2 vector = p[0];
        if ((g - vector).magnitude >= l.Sum())
        {
            Vector2 normalized = (g - vector).normalized;
            for (int i = 0; i < num; i++)
            {
                p[i + 1] = p[i] + normalized * l[i];
            }
            return;
        }
        for (int j = 0; j < iterations; j++)
        {
            if (!((p[num] - g).magnitude > tolerance))
            {
                break;
            }
            p[num] = g;
            for (int num2 = num - 1; num2 >= 0; num2--)
            {
                p[num2] = p[num2 + 1] + Dir(p[num2] - p[num2 + 1]) * l[num2];
            }
            p[0] = vector;
            for (int k = 0; k < num; k++)
            {
                p[k + 1] = p[k] + Dir(p[k + 1] - p[k]) * l[k];
            }
        }
    }

    private static Vector2 Dir(Vector2 v)
    {
        if (!(v.sqrMagnitude > 1E-12f))
        {
            return Vector2.right;
        }
        return v.normalized;
    }
}

public sealed class LimbSolver2D : Solver2D
{
    [Show]
    [Tooltip("Bends the other way")]
    public bool flip { get; set; }

    internal override int Links => 2;

    private protected override void Solve(Vector2[] p, float[] l, Vector2 g)
    {
        if (p.Length < 3)
        {
            p[1] = p[0] + (g - p[0]).normalized * l[0];
            return;
        }
        Vector2 vector = g - p[0];
        float num = Mathf.Clamp(vector.magnitude, MathF.Abs(l[0] - l[1]) + 0.0001f, l[0] + l[1] - 0.0001f);
        if (vector.sqrMagnitude < 1E-09f)
        {
            vector = p[2] - p[0];
        }
        vector = vector.normalized;
        float num2 = Mathf.Clamp((l[0] * l[0] + num * num - l[1] * l[1]) / (2f * l[0] * num), -1f, 1f);
        float num3 = MathF.Sqrt(1f - num2 * num2) * (float)((!flip) ? 1 : (-1));
        p[1] = p[0] + new Vector2(vector.x * num2 - vector.y * num3, vector.x * num3 + vector.y * num2) * l[0];
        p[2] = p[0] + vector * num;
    }
}
