using System;
using System.Collections.Generic;
using System.Linq;

namespace Star3D.U2D.Animation;

[Serializable]
public sealed class SpriteLibraryCategory
{
    public string name = "Category";

    public List<SpriteLibraryEntry> entries = new List<SpriteLibraryEntry>();
}

[RequireComponent(typeof(SpriteRenderer), null, null)]
[DisallowMultipleComponent]
public sealed class SpriteResolver : Behaviour
{
    private string c = "";

    private string l = "";

    [Show]
    public string category
    {
        get
        {
            return c;
        }
        set
        {
            c = value ?? "";
            ResolveSpriteToSpriteRenderer();
        }
    }

    [Show]
    public string label
    {
        get
        {
            return l;
        }
        set
        {
            l = value ?? "";
            ResolveSpriteToSpriteRenderer();
        }
    }

    public SpriteLibrary spriteLibrary
    {
        get
        {
            if ((object)gameObject != null)
            {
                return Above<SpriteLibrary>();
            }
            return null;
        }
    }

    public string GetCategory()
    {
        return c;
    }

    public string GetLabel()
    {
        return l;
    }

    public bool SetCategoryAndLabel(string cat, string lab)
    {
        c = cat;
        l = lab;
        return ResolveSpriteToSpriteRenderer();
    }

    public bool ResolveSpriteToSpriteRenderer()
    {
        if ((object)gameObject != null)
        {
            Sprite sprite = spriteLibrary?.GetSprite(c, l);
            if ((object)sprite != null && !(sprite == null))
            {
                SpriteRenderer component = GetComponent<SpriteRenderer>();
                if ((object)component != null)
                {
                    component.sprite = sprite;
                }
                return true;
            }
        }
        return false;
    }

    internal override void Enter()
    {
        ResolveSpriteToSpriteRenderer();
    }
}

[CreateAssetMenu(fileName = "Sprite Library", menuName = "Sprite Library")]
public sealed class SpriteLibraryAsset : ScriptableObject
{
    public SpriteLibraryAsset main;

    public List<SpriteLibraryCategory> categories = new List<SpriteLibraryCategory>();

    public Sprite GetSprite(string c, string l)
    {
        Sprite sprite = categories.Find((SpriteLibraryCategory x) => x.name == c)?.entries.Find((SpriteLibraryEntry e) => e.label == l)?.sprite;
        if ((object)sprite == null || !(sprite != null))
        {
            if (!(main != null) || (object)main == this)
            {
                return null;
            }
            return main.GetSprite(c, l);
        }
        return sprite;
    }

    public IEnumerable<string> GetCategoryNames()
    {
        IEnumerable<string> first = categories.Select((SpriteLibraryCategory c) => c.name);
        IEnumerable<string> second;
        if (!(main != null))
        {
            IEnumerable<string> enumerable = Array.Empty<string>();
            second = enumerable;
        }
        else
        {
            second = main.GetCategoryNames();
        }
        return first.Concat(second).Distinct();
    }

    public IEnumerable<string> GetCategoryLabelNames(string c)
    {
        IEnumerable<string> first = categories.Find((SpriteLibraryCategory x) => x.name == c)?.entries.Select((SpriteLibraryEntry e) => e.label) ?? Array.Empty<string>();
        IEnumerable<string> second;
        if (!(main != null))
        {
            IEnumerable<string> enumerable = Array.Empty<string>();
            second = enumerable;
        }
        else
        {
            second = main.GetCategoryLabelNames(c);
        }
        return first.Concat(second).Distinct();
    }

    public void AddCategoryLabel(Sprite s, string c, string l)
    {
        SpriteLibraryCategory spriteLibraryCategory = categories.Find((SpriteLibraryCategory x) => x.name == c);
        if (spriteLibraryCategory == null)
        {
            List<SpriteLibraryCategory> list = categories;
            SpriteLibraryCategory spriteLibraryCategory2 = new SpriteLibraryCategory
            {
                name = c
            };
            spriteLibraryCategory = spriteLibraryCategory2;
            list.Add(spriteLibraryCategory2);
        }
        SpriteLibraryEntry spriteLibraryEntry = spriteLibraryCategory.entries.Find((SpriteLibraryEntry x) => x.label == l);
        if (spriteLibraryEntry == null)
        {
            List<SpriteLibraryEntry> entries = spriteLibraryCategory.entries;
            SpriteLibraryEntry spriteLibraryEntry2 = new SpriteLibraryEntry
            {
                label = l
            };
            spriteLibraryEntry = spriteLibraryEntry2;
            entries.Add(spriteLibraryEntry2);
        }
        spriteLibraryEntry.sprite = s;
    }

    public void RemoveCategoryLabel(string c, string l, bool dropEmpty)
    {
        SpriteLibraryCategory spriteLibraryCategory = categories.Find((SpriteLibraryCategory x) => x.name == c);
        spriteLibraryCategory?.entries.RemoveAll((SpriteLibraryEntry e) => e.label == l);
        if (dropEmpty && spriteLibraryCategory != null && spriteLibraryCategory.entries.Count == 0)
        {
            categories.Remove(spriteLibraryCategory);
        }
    }
}

[RequireComponent(typeof(SpriteRenderer), null, null)]
[DisallowMultipleComponent]
public sealed class SpriteSkin : Behaviour
{
    [Serializable]
    public struct Matrix4x4Row(Matrix4x4 m)
    {
        public Vector4 a = m.GetRow(0);

        public Vector4 b = m.GetRow(1);

        public Vector4 c = m.GetRow(2);

        public Vector4 d = m.GetRow(3);

        public readonly Matrix4x4 M
        {
            get
            {
                Matrix4x4 identity = Matrix4x4.identity;
                identity.SetRow(0, a);
                identity.SetRow(1, b);
                identity.SetRow(2, c);
                identity.SetRow(3, d);
                return identity;
            }
        }
    }

    private (Sprite s, int d, float k, int n)? built;

    private Vector2[] pts = Array.Empty<Vector2>();

    private Vector2[] uvs = Array.Empty<Vector2>();

    private Vector2[] now = Array.Empty<Vector2>();

    private int[] tri = Array.Empty<int>();

    private (int b, float w)[][] pull = Array.Empty<(int, float)[]>();

    [Show]
    public Transform rootBone { get; set; }

    [Show]
    public Transform[] boneTransforms { get; set; } = Array.Empty<Transform>();

    [HideInInspector]
    [Show]
    public Matrix4x4Row[] bindPoses { get; set; } = Array.Empty<Matrix4x4Row>();

    [Show]
    [Range(4f, 40f)]
    [Tooltip("Points along the longer side of the picture. More bend more smoothly")]
    public int density { get; set; } = 14;

    [Show]
    [Range(1f, 8f)]
    [Tooltip("Higher keeps each bone's pull closer to itself")]
    public float stiffness { get; set; } = 3f;

    [Show]
    public bool alwaysUpdate { get; set; } = true;

    public bool isValid
    {
        get
        {
            if (boneTransforms.Length != 0 && bindPoses.Length == boneTransforms.Length)
            {
                return boneTransforms.All((Transform b) => b != null);
            }
            return false;
        }
    }

    internal Bounds Box
    {
        get
        {
            if (now.Length == 0)
            {
                return default;
            }
            Vector2 vector = now[0];
            Vector2 vector2 = vector;
            Vector2[] array = now;
            foreach (Vector2 b in array)
            {
                vector = Vector2.Min(vector, b);
                vector2 = Vector2.Max(vector2, b);
            }
            return new Bounds((vector + vector2) / 2f, (Vector3)(vector2 - vector) + Vector3.forward * 0.02f);
        }
    }

    public void Bind()
    {
        Matrix4x4 me = transform.localToWorldMatrix;
        bindPoses = boneTransforms.Select((Transform b) => new Matrix4x4Row((b == null) ? Matrix4x4.identity : (b.worldToLocalMatrix * me))).ToArray();
        built = null;
    }

    public Transform[] MakeBones(IList<Vector2> at)
    {
        List<Transform> list = new List<Transform>();
        Transform p = transform;
        for (int i = 0; i + 1 < at.Count || i == 0; i++)
        {
            GameObject gameObject = new GameObject("bone_" + (i + 1), base.gameObject.scene);
            gameObject.transform.SetParent(p, worldPositionStays: false);
            Vector3 vector = transform.TransformPoint(at[i]);
            Vector3 vector2 = ((i + 1 < at.Count) ? transform.TransformPoint(at[i + 1]) : (vector + transform.right));
            gameObject.transform.position = vector;
            gameObject.transform.rotation = Quaternion.LookRotation(transform.forward, Vector3.Cross(transform.forward, vector2 - vector));
            list.Add(gameObject.transform);
            p = gameObject.transform;
        }
        rootBone = list[0];
        boneTransforms = boneTransforms.Concat(list).ToArray();
        Bind();
        return list.ToArray();
    }

    private void Build(Sprite s)
    {
        built = (s, density, stiffness, boneTransforms.Length);
        List<Vector2[]> o = s.shapes;
        Bounds b = s.bounds;
        float step = Mathf.Max(b.size.x, b.size.y) / (float)density;
        List<Vector2> v = new List<Vector2>();
        List<int> list = new List<int>();
        Dictionary<(int, int), int> ids = new Dictionary<(int, int), int>();
        int num = Math.Max(1, Mathf.CeilToInt(b.size.x / step));
        int num2 = Math.Max(1, Mathf.CeilToInt(b.size.y / step));
        float sx = b.size.x / (float)num;
        float sy = b.size.y / (float)num2;
        for (int i = 0; i < num2; i++)
        {
            for (int j = 0; j < num; j++)
            {
                if (In(j, i))
                {
                    list.AddRange(new int[6]
                    {
                        Id(j, i),
                        Id(j, i + 1),
                        Id(j + 1, i + 1),
                        Id(j, i),
                        Id(j + 1, i + 1),
                        Id(j + 1, i)
                    });
                }
            }
        }
        pts = v.ToArray();
        tri = list.ToArray();
        now = new Vector2[pts.Length];
        float w = s.texture.width;
        float h = s.texture.height;
        uvs = pts.Select((Vector2 p) => new Vector2((s.rect.x + p.x * s.pixelsPerUnit + s.pivot.x) / w, (s.rect.y + p.y * s.pixelsPerUnit + s.pivot.y) / h)).ToArray();
        Matrix4x4[] array = bindPoses.Select((Matrix4x4Row m) => m.M.inverse).ToArray();
        (Vector2 a, Vector2 b)[] seg = new (Vector2, Vector2)[array.Length];
        int i2;
        for (i2 = 0; i2 < array.Length; i2++)
        {
            Vector2 vector = array[i2].MultiplyPoint3x4(default);
            Vector2 vector2 = vector;
            int num3 = Array.FindIndex(boneTransforms, (Transform c) => c != null && (object)c.parent == boneTransforms[i2]);
            if (num3 >= 0)
            {
                vector2 = array[num3].MultiplyPoint3x4(default);
            }
            else
            {
                Vector2 normalized = ((Vector2)array[i2].MultiplyVector(Vector3.right)).normalized;
                float num4 = 0f;
                foreach (Vector2[] item in o)
                {
                    foreach (Vector2 vector3 in item)
                    {
                        num4 = Mathf.Max(num4, Vector2.Dot(vector3 - vector, normalized));
                    }
                }
                vector2 = vector + normalized * num4;
            }
            seg[i2] = (a: vector, b: vector2);
        }
        pull = pts.Select((Vector2 p) =>
        {
            (int, float)[] source = (from x in seg.Select(((Vector2 a, Vector2 b) g, int item) => (i: item, w: 1f / MathF.Pow(Mathf.Max((Near(p, g.a, g.b) - p).magnitude, step * 0.2f), stiffness * 2f)))
                orderby x.w descending
                select x).Take(4).ToArray();
            float sum = source.Sum(((int i, float w) x) => x.w);
            return (from x in source.Select(((int i, float w) x) => (i: x.i, x.w / sum))
                where x.Item2 > 0.01f
                select x).ToArray();
        }).ToArray();
        int Id(int x, int y)
        {
            if (!ids.TryGetValue((x, y), out var value))
            {
                value = (ids[(x, y)] = v.Count);
                v.Add(P(x, y));
            }
            return value;
        }
        bool In(int x, int y)
        {
            Vector2 vector4 = P(x, y) + new Vector2(sx, sy) * 0.5f;
            foreach (Vector2[] item2 in o)
            {
                if (Polygon.Contains(item2, vector4))
                {
                    return true;
                }
                for (int k = 0; k < item2.Length; k++)
                {
                    Vector2 vector5 = Near(vector4, item2[k], item2[(k + 1) % item2.Length]);
                    if (MathF.Abs(vector5.x - vector4.x) <= sx * 0.5f && MathF.Abs(vector5.y - vector4.y) <= sy * 0.5f)
                    {
                        return true;
                    }
                }
            }
            return false;
        }
        Vector2 P(int x, int y)
        {
            return new Vector2(b.min.x + (float)x * sx, b.min.y + (float)y * sy);
        }
    }

    private static Vector2 Near(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 vector = b - a;
        float sqrMagnitude = vector.sqrMagnitude;
        if (!(sqrMagnitude < 1E-12f))
        {
            return a + vector * Mathf.Clamp01(Vector2.Dot(p - a, vector) / sqrMagnitude);
        }
        return a;
    }

    internal (Vector2[], Vector2[], int[])? Bent(Sprite s)
    {
        if (!enabled || !isValid || s == null || s.texture == null)
        {
            return null;
        }
        (Sprite, int, float, int)? tuple = built;
        if (tuple.HasValue)
        {
            (Sprite, int, float, int) valueOrDefault = tuple.GetValueOrDefault();
            if ((object)valueOrDefault.Item1 == s && valueOrDefault.Item2 == density && valueOrDefault.Item3 == stiffness && valueOrDefault.Item4 == boneTransforms.Length)
            {
                goto IL_0086;
            }
        }
        Build(s);
        goto IL_0086;
        IL_0086:
        Matrix4x4 a = transform.worldToLocalMatrix;
        Matrix4x4[] array = new Matrix4x4[boneTransforms.Length];
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = a * boneTransforms[i].localToWorldMatrix * bindPoses[i].M;
        }
        for (int j = 0; j < pts.Length; j++)
        {
            Vector3 zero = Vector3.zero;
            (int, float)[] array2 = pull[j];
            for (int k = 0; k < array2.Length; k++)
            {
                var (num, num2) = array2[k];
                zero += array[num].MultiplyPoint3x4(pts[j]) * num2;
            }
            now[j] = zero;
        }
        return (now, uvs, tri);
    }
}

public sealed class SpriteLibrary : Behaviour
{
    private SpriteLibraryAsset a;

    private readonly Dictionary<(string, string), Sprite> over = new Dictionary<(string, string), Sprite>();

    [Show]
    public SpriteLibraryAsset spriteLibraryAsset
    {
        get
        {
            return a;
        }
        set
        {
            a = value;
            RefreshSpriteResolvers();
        }
    }

    public Sprite GetSprite(string c, string l)
    {
        if (!over.TryGetValue((c, l), out var value))
        {
            if (!(a != null))
            {
                return null;
            }
            return a.GetSprite(c, l);
        }
        return value;
    }

    public void AddOverride(Sprite s, string c, string l)
    {
        over[(c, l)] = s;
        RefreshSpriteResolvers();
    }

    public void RemoveOverride(string c, string l)
    {
        over.Remove((c, l));
        RefreshSpriteResolvers();
    }

    public bool HasOverride(string c, string l)
    {
        return over.ContainsKey((c, l));
    }

    public void RefreshSpriteResolvers()
    {
        if ((object)gameObject != null)
        {
            SpriteResolver[] componentsInChildren = GetComponentsInChildren<SpriteResolver>(includeInactive: true);
            for (int i = 0; i < componentsInChildren.Length; i++)
            {
                componentsInChildren[i].ResolveSpriteToSpriteRenderer();
            }
        }
    }
}

[Serializable]
public sealed class SpriteLibraryEntry
{
    public string label = "Entry";

    public Sprite sprite;
}
