using System;
using System.Collections.Generic;
using System.Linq;

namespace Star3D.U2D;

public enum ShapeTangentMode
{
    Linear,
    Continuous,
    Broken
}

[DisallowMultipleComponent]
public sealed class SpriteShapeController : Behaviour
{
    internal struct Part
    {
        public Texture2D tex;

        public Vector2[] v;

        public Vector2[] u;

        public int[] t;
    }

    private int hash;

    private readonly List<Part> parts = new List<Part>();

    private Bounds box;

    [Show]
    public SpriteShape spriteShape { get; set; }

    [Show]
    public Spline spline { get; set; } = new Spline();

    [Show]
    [Range(2f, 32f)]
    public int splineDetail { get; set; } = 12;

    [Show]
    [Min(0.01f)]
    [Tooltip("Size of the filling picture")]
    public float fillScale { get; set; } = 1f;

    [Show]
    public bool worldSpaceUVs { get; set; }

    [Show]
    [Min(0.05f)]
    public float edgeHeight { get; set; } = 0.5f;

    [Show]
    public bool autoUpdateCollider { get; set; } = true;

    [Show]
    public float colliderOffset { get; set; }

    internal Bounds Box
    {
        get
        {
            Make();
            return box;
        }
    }

    public void RefreshSpriteShape()
    {
        hash = 0;
    }

    internal override void Changed()
    {
        hash = 0;
    }

    public void BakeCollider()
    {
        Vector2[] p = (from x in spline.Sample(splineDetail)
            select x.p).ToArray();
        if (p.Length < 2)
        {
            return;
        }
        if (colliderOffset != 0f)
        {
            float s = ((!(Polygon.Area(p) < 0f)) ? 1 : (-1));
            p = p.Select((Vector2 q, int i) =>
            {
                Vector2 vector = p[Math.Max(0, i - 1)];
                Vector2 normalized = (p[Math.Min(p.Length - 1, i + 1)] - vector).normalized;
                return q + new Vector2(normalized.y, 0f - normalized.x) * (colliderOffset * s);
            }).ToArray();
        }
        PolygonCollider2D component = GetComponent<PolygonCollider2D>();
        if ((object)component != null)
        {
            component.points = p;
        }
        EdgeCollider2D component2 = GetComponent<EdgeCollider2D>();
        if ((object)component2 != null)
        {
            Vector2[] points;
            if (!spline.isOpenEnded)
            {
                Vector2[] array = p;
                int num = 0;
                Vector2[] array2 = new Vector2[1 + array.Length];
                ReadOnlySpan<Vector2> readOnlySpan = new ReadOnlySpan<Vector2>(array);
                readOnlySpan.CopyTo(new Span<Vector2>(array2).Slice(num, readOnlySpan.Length));
                num += readOnlySpan.Length;
                array2[num] = p[0];
                points = array2;
            }
            else
            {
                points = p;
            }
            component2.points = points;
        }
    }

    private int Key()
    {
        HashCode hashCode = default;
        hashCode.Add(splineDetail);
        hashCode.Add(fillScale);
        hashCode.Add(worldSpaceUVs);
        hashCode.Add(edgeHeight);
        hashCode.Add(spline.isOpenEnded);
        if (worldSpaceUVs)
        {
            hashCode.Add(transform.position);
        }
        foreach (SplineControlPoint point in spline.points)
        {
            hashCode.Add(point.position);
            hashCode.Add(point.leftTangent);
            hashCode.Add(point.rightTangent);
            hashCode.Add(point.mode);
            hashCode.Add(point.height);
        }
        if (spriteShape != null)
        {
            hashCode.Add(spriteShape.fillTexture);
            hashCode.Add(spriteShape.fillOffset);
            foreach (AngleRange angleRange in spriteShape.angleRanges)
            {
                hashCode.Add(angleRange.start);
                hashCode.Add(angleRange.end);
                foreach (Sprite sprite in angleRange.sprites)
                {
                    hashCode.Add(sprite);
                }
            }
        }
        return hashCode.ToHashCode() | 1;
    }

    internal List<Part> Make()
    {
        int num = Key();
        if (num == hash)
        {
            return parts;
        }
        hash = num;
        parts.Clear();
        List<(Vector2, float)> list = spline.Sample(splineDetail);
        Vector2[] p = list.Select(((Vector2 p, float h) tuple) => tuple.p).ToArray();
        if (p.Length < 2)
        {
            box = default;
            return parts;
        }
        bool cw = Polygon.Area(p) < 0f;
        if (!spline.isOpenEnded && p.Length > 2)
        {
            Texture2D texture2D = ((spriteShape != null) ? spriteShape.fillTexture : null);
            float s = ((texture2D != null) ? (100f / (float)Math.Max(1, texture2D.width) / fillScale) : (1f / fillScale));
            Vector2 o = (worldSpaceUVs ? ((Vector2)transform.position) : default(Vector2));
            if (texture2D != null || spriteShape == null)
            {
                parts.Add(new Part
                {
                    tex = ((texture2D != null) ? texture2D : Texture2D.whiteTexture),
                    v = p,
                    u = p.Select((Vector2 q) => (q + o) * s).ToArray(),
                    t = Polygon.Triangulate(p)
                });
            }
        }
        int n = p.Length;
        int num2 = (spline.isOpenEnded ? (n - 1) : n);
        if (spriteShape != null)
        {
            float num3 = 0f;
            Sprite sprite = null;
            for (int num4 = 0; num4 < num2; num4++)
            {
                Vector2 vector = p[num4];
                Vector2 vector2 = p[(num4 + 1) % n];
                float magnitude = (vector2 - vector).magnitude;
                if (magnitude < 1E-05f)
                {
                    continue;
                }
                Vector2 vector3 = Out((vector2 - vector) / magnitude);
                float num5 = 0f - Mathf.DeltaAngle(0f, MathF.Atan2(vector3.y, vector3.x) * (180f / (float)Math.PI) - 90f);
                AngleRange angleRange = null;
                foreach (AngleRange angleRange2 in spriteShape.angleRanges)
                {
                    if (angleRange2.sprites.Count > 0 && num5 >= angleRange2.start && num5 <= angleRange2.end && (angleRange == null || angleRange2.order > angleRange.order))
                    {
                        angleRange = angleRange2;
                    }
                }
                Sprite sprite2 = angleRange?.sprites.FirstOrDefault((Sprite sprite3) => sprite3 != null);
                if (sprite2 == null || sprite2.texture == null)
                {
                    sprite = null;
                    continue;
                }
                if ((object)sprite2 != sprite)
                {
                    num3 = 0f;
                    sprite = sprite2;
                }
                float num6 = edgeHeight * list[num4].Item2;
                float num7 = edgeHeight * list[(num4 + 1) % n].Item2;
                float num8 = Mathf.Max(0.05f, sprite2.rect.width / sprite2.rect.height * edgeHeight);
                Vector2 vector4 = At(num4, out var grow);
                Vector2 vector5 = At((num4 + 1) % n, out var grow2);
                float num9 = 0f;
                while (num9 < magnitude - 0.0001f)
                {
                    float num10 = num3 % num8;
                    float num11 = Mathf.Min(magnitude - num9, num8 - num10);
                    if (num11 < 0.0001f)
                    {
                        num3 += 0.0001f;
                        continue;
                    }
                    float t = num9 / magnitude;
                    float t2 = (num9 + num11) / magnitude;
                    Vector2 vector6 = Vector2.Lerp(vector, vector2, t);
                    Vector2 vector7 = Vector2.Lerp(vector, vector2, t2);
                    Vector2 vector8 = Vector2.Lerp(vector4 * (grow * num6), vector5 * (grow2 * num7), t) * 0.5f;
                    Vector2 vector9 = Vector2.Lerp(vector4 * (grow * num6), vector5 * (grow2 * num7), t2) * 0.5f;
                    float num12 = sprite2.texture.width;
                    float num13 = sprite2.texture.height;
                    float x = (sprite2.rect.x + sprite2.rect.width * (num10 / num8)) / num12;
                    float x2 = (sprite2.rect.x + sprite2.rect.width * ((num10 + num11) / num8)) / num12;
                    float y = sprite2.rect.y / num13;
                    float y2 = (sprite2.rect.y + sprite2.rect.height) / num13;
                    parts.Add(new Part
                    {
                        tex = sprite2.texture,
                        v = new Vector2[4]
                        {
                            vector6 - vector8,
                            vector7 - vector9,
                            vector7 + vector9,
                            vector6 + vector8
                        },
                        u = new Vector2[4]
                        {
                            new Vector2(x, y),
                            new Vector2(x2, y),
                            new Vector2(x2, y2),
                            new Vector2(x, y2)
                        },
                        t = new int[6] { 0, 2, 1, 0, 3, 2 }
                    });
                    num9 += num11;
                    num3 += num11;
                }
            }
        }
        Vector2 vector10 = Vector2.one * 1E+09f;
        Vector2 vector11 = -vector10;
        foreach (Part part in parts)
        {
            Vector2[] v = part.v;
            foreach (Vector2 b in v)
            {
                vector10 = Vector2.Min(vector10, b);
                vector11 = Vector2.Max(vector11, b);
            }
        }
        box = ((parts.Count == 0) ? default(Bounds) : new Bounds((vector10 + vector11) / 2f, (Vector3)(vector11 - vector10) + Vector3.forward * 0.02f));
        if (autoUpdateCollider)
        {
            BakeCollider();
        }
        return parts;
        Vector2 At(int i, out float reference)
        {
            Vector2 vector12 = ((i == 0 && spline.isOpenEnded) ? Dir(0) : Dir((i + n - 1) % n));
            Vector2 d = ((i == n - 1 && spline.isOpenEnded) ? vector12 : Dir(i % n));
            Vector2 vector13 = Out(vector12) + Out(d);
            if (vector13.sqrMagnitude < 0.05f)
            {
                reference = 1f;
                return Out(d);
            }
            vector13 = vector13.normalized;
            reference = Mathf.Min(2f, 1f / Mathf.Max(0.3f, Vector2.Dot(vector13, Out(d))));
            return vector13;
        }
        Vector2 Dir(int i)
        {
            return (p[(i + 1) % n] - p[i % n]).normalized;
        }
        Vector2 Out(Vector2 d)
        {
            if (!cw && !spline.isOpenEnded)
            {
                return new Vector2(d.y, 0f - d.x);
            }
            return new Vector2(0f - d.y, d.x);
        }
    }
}

[Serializable]
public sealed class AngleRange
{
    [Range(-180f, 180f)]
    [Tooltip("Directions the edge faces for this picture, 0 is up")]
    public float start = -180f;

    [Range(-180f, 180f)]
    [Tooltip("Directions the edge faces for this picture, 0 is up")]
    public float end = 180f;

    public int order;

    public List<Sprite> sprites = new List<Sprite>();
}

[Serializable]
public sealed class Spline
{
    public List<SplineControlPoint> points = new List<SplineControlPoint>
    {
        new SplineControlPoint
        {
            position = new Vector2(-2f, -1f),
            mode = ShapeTangentMode.Linear
        },
        new SplineControlPoint
        {
            position = new Vector2(-2f, 1f),
            mode = ShapeTangentMode.Linear
        },
        new SplineControlPoint
        {
            position = new Vector2(2f, 1f),
            mode = ShapeTangentMode.Linear
        },
        new SplineControlPoint
        {
            position = new Vector2(2f, -1f),
            mode = ShapeTangentMode.Linear
        }
    };

    public bool isOpenEnded;

    public int GetPointCount()
    {
        return points.Count;
    }

    public Vector3 GetPosition(int i)
    {
        return points[i].position;
    }

    public void SetPosition(int i, Vector3 p)
    {
        points[i].position = p;
    }

    public void InsertPointAt(int i, Vector3 p)
    {
        points.Insert(i, new SplineControlPoint
        {
            position = p
        });
    }

    public void RemovePointAt(int i)
    {
        points.RemoveAt(i);
    }

    public void Clear()
    {
        points.Clear();
    }

    public void SetTangentMode(int i, ShapeTangentMode m)
    {
        points[i].mode = m;
    }

    public void SetLeftTangent(int i, Vector3 t)
    {
        points[i].leftTangent = t;
    }

    public void SetRightTangent(int i, Vector3 t)
    {
        points[i].rightTangent = t;
    }

    public Vector3 GetLeftTangent(int i)
    {
        return points[i].leftTangent;
    }

    public Vector3 GetRightTangent(int i)
    {
        return points[i].rightTangent;
    }

    public void SetHeight(int i, float h)
    {
        points[i].height = h;
    }

    public float GetHeight(int i)
    {
        return points[i].height;
    }

    internal List<(Vector2 p, float h)> Sample(int detail)
    {
        List<(Vector2, float)> list = new List<(Vector2, float)>();
        int count = points.Count;
        int num = (isOpenEnded ? (count - 1) : count);
        for (int i = 0; i < num; i++)
        {
            SplineControlPoint splineControlPoint = points[i];
            SplineControlPoint splineControlPoint2 = points[(i + 1) % count];
            Vector2 vector = ((splineControlPoint.mode == ShapeTangentMode.Linear) ? default(Vector2) : splineControlPoint.rightTangent);
            Vector2 vector2 = ((splineControlPoint2.mode == ShapeTangentMode.Linear) ? default(Vector2) : splineControlPoint2.leftTangent);
            int num2 = ((vector == default(Vector2) && vector2 == default(Vector2)) ? 1 : detail);
            for (int j = 0; j < num2; j++)
            {
                float num3 = (float)j / (float)num2;
                float num4 = 1f - num3;
                list.Add((splineControlPoint.position * (num4 * num4 * num4) + (splineControlPoint.position + vector) * (3f * num4 * num4 * num3) + (splineControlPoint2.position + vector2) * (3f * num4 * num3 * num3) + splineControlPoint2.position * (num3 * num3 * num3), Mathf.Lerp(splineControlPoint.height, splineControlPoint2.height, num3)));
            }
        }
        if (isOpenEnded && count > 0)
        {
            List<SplineControlPoint> list2 = points;
            Vector2 position = list2[list2.Count - 1].position;
            List<SplineControlPoint> list3 = points;
            list.Add((position, list3[list3.Count - 1].height));
        }
        return list;
    }
}

[RequireComponent(typeof(SpriteShapeController), null, null)]
[DisallowMultipleComponent]
public sealed class SpriteShapeRenderer : Renderer
{
    [Show]
    public Color color { get; set; } = Color.white;

    [Show]
    public SpriteMaskInteraction maskInteraction { get; set; }

    internal override Mesh DrawMesh => null;

    internal SpriteShapeController Of => GetComponent<SpriteShapeController>();

    public override Bounds bounds => Of?.Box.Transformed(transform.localToWorldMatrix) ?? new Bounds(transform.position, Vector3.zero);
}

[CreateAssetMenu(fileName = "Sprite Shape", menuName = "Sprite Shape")]
public sealed class SpriteShape : ScriptableObject
{
    public Texture2D fillTexture;

    [Min(0f)]
    public float fillOffset;

    public List<AngleRange> angleRanges = new List<AngleRange>
    {
        new AngleRange()
    };

    public bool useSpriteBorders = true;
}

[Serializable]
public sealed class SplineControlPoint
{
    public Vector2 position;

    public Vector2 leftTangent = new Vector2(-0.5f, 0f);

    public Vector2 rightTangent = new Vector2(0.5f, 0f);

    public ShapeTangentMode mode = ShapeTangentMode.Continuous;

    [Min(0f)]
    public float height = 1f;
}
