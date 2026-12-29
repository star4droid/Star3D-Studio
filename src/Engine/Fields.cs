using System.Collections; using System.Reflection; using System.Runtime.CompilerServices; using System; using System.Collections.Generic; using System.Linq;
namespace Star3D;
/// One saved value of a component: a script field, or a [Show] property of a built-in component.
public sealed class Field {
    readonly FieldInfo f; readonly PropertyInfo p; public string Name { get; } public string OldName { get; } public Type Type { get; } public Attribute[] Attributes { get; } public bool Hidden { get; }
    private Field(MemberInfo m)
{
    f = m as FieldInfo;
    p = m as PropertyInfo;
    Name = m.Name;
    Type = f?.FieldType ?? p.PropertyType;
    Attributes = m.GetCustomAttributes().ToArray();
    Hidden = Get<HideInInspector>() != null;
    ByRef = Get<SerializeReference>() != null;
    OldName = Get<FormerlySerializedAsAttribute>()?.oldName;
}
    public T Get<T>() where T : Attribute => Attributes.OfType<T>().FirstOrDefault(); public object Read(object o) => f != null ? f.GetValue(o) : p.GetValue(o); public void Write(object o, object v) { if (f != null) f.SetValue(o, v); else p.SetValue(o, v); }
    static readonly ConditionalWeakTable<Type, Field[]> needs = new();
    /// Saved fields of scripts are never null, as in Unity: a text is empty, a list has nothing in it, and a class of the script is a new one.
    public static void Settle(object o, int deep = 0) { if (o == null || deep > 6) return; var t = o.GetType(); if (t.Assembly == typeof(Field).Assembly) return; foreach (var x in needs.GetValue(t, k => Of(k).Where(x => x.f != null && !x.ByRef && !x.Type.IsValueType && (x.Type == typeof(string) || Element(x.Type) != null || IsBlock(x.Type))).ToArray())) { var v = x.f.GetValue(o); if (v == null) { try { v = New(x.Type); } catch { continue; } x.f.SetValue(o, v); } if (IsBlock(x.Type)) Settle(v, deep + 1); } }
    static readonly ConditionalWeakTable<Type, Field[]> cache = new(); public static Field[] Of(Type t) => cache.GetValue(t, Build);
    private static Field[] Build(Type t)
{
    List<Type> list = new List<Type>();
    Type type = t;
    while (type != null && type != typeof(object) && type != typeof(Object) && type != typeof(Component) && type != typeof(Behaviour) && type != typeof(MonoBehaviour) && type != typeof(Asset) && type != typeof(ScriptableObject))
    {
        list.Insert(0, type);
        type = type.BaseType;
    }
    List<Field> list2 = new List<Field>();
    foreach (Type item in list)
    {
        foreach (MemberInfo item2 in from m in item.GetMembers(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            orderby m.MetadataToken
            select m)
        {
            if (item2 is FieldInfo fieldInfo)
            {
                if (!fieldInfo.IsInitOnly && !fieldInfo.IsLiteral && !fieldInfo.IsNotSerialized && (fieldInfo.IsPublic || fieldInfo.IsDefined(typeof(SerializeField)) || fieldInfo.IsDefined(typeof(SerializeReference))) && (!fieldInfo.IsDefined(typeof(CompilerGeneratedAttribute)) || fieldInfo.IsDefined(typeof(SerializeField)) || fieldInfo.IsDefined(typeof(SerializeReference))) && (Saves(fieldInfo.FieldType) || fieldInfo.IsDefined(typeof(SerializeReference))))
                {
                    list2.Add(new Field(fieldInfo));
                }
            }
            else if (item2 is PropertyInfo propertyInfo && propertyInfo.IsDefined(typeof(ShowAttribute)) && propertyInfo.CanWrite && (!(t == typeof(RectTransform)) || !(propertyInfo.Name == "localPosition")))
            {
                list2.Add(new Field(propertyInfo));
            }
        }
    }
    return list2.ToArray();
}
    public static Type Element(Type t) => t.IsArray && t.GetArrayRank() == 1 ? t.GetElementType() : t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>) ? t.GetGenericArguments()[0] : null;
    static bool IsSimple(Type t) => t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(Vector2) || t == typeof(Vector3) || t == typeof(Vector4) || t == typeof(Quaternion) || t == typeof(Color) || t == typeof(Rect) || t == typeof(Bounds) || t == typeof(Vector2Int) || t == typeof(Vector3Int) || t == typeof(LayerMask) || t == typeof(PropertyName) || t == typeof(Matrix4x4); public static bool Saves(Type t) => IsSimple(t) || typeof(Object).IsAssignableFrom(t) || (Element(t) is { } e ? (Element(e) == null || e == typeof(Vector2[])) && Saves(e) : IsBlock(t)); public static bool IsBlock(Type t) => !IsSimple(t) && !t.IsAbstract && !t.IsGenericTypeDefinition && !typeof(Object).IsAssignableFrom(t) && Element(t) == null && !typeof(Delegate).IsAssignableFrom(t) && t.IsDefined(typeof(SerializableAttribute), false) && t.Namespace?.StartsWith("System") != true;
    public static object New(Type t) => t == typeof(string) ? "" : t.IsArray ? Array.CreateInstance(t.GetElementType(), 0) : t.IsValueType || t.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, Type.EmptyTypes) != null ? Activator.CreateInstance(t, true) : RuntimeHelpers.GetUninitializedObject(t);

    public bool ByRef { get; }

    public FieldInfo Info => f;
}
[Serializable] public struct LayerMask { public int value; public static implicit operator int(LayerMask m) => m.value; public static implicit operator LayerMask(int v) => new() { value = v }; public static string[] names = Enumerable.Range(0, 32).Select(i => i switch { 0 => "Default", 1 => "TransparentFX", 2 => "Ignore Raycast", 4 => "Water", 5 => "UI", _ => "" }).ToArray(); public static int NameToLayer(string layerName) => Array.IndexOf(names, layerName); public static string LayerToName(int layer) => names[layer]; public static int GetMask(params string[] layerNames) => layerNames.Select(NameToLayer).Where(i => i >= 0).Aggregate(0, (m, i) => m | 1 << i); }
public enum WrapMode { Default = 0, Once = 1, Clamp = 1, Loop = 2, PingPong = 4, ClampForever = 8 }
[Serializable] public partial struct Keyframe { public float time, value, inTangent, outTangent; public Keyframe(float t, float v, float i = 0, float o = 0) { time = t; value = v; inTangent = i; outTangent = o; } }
[Serializable] public partial class AnimationCurve { public List<Keyframe> list = new(); public WrapMode preWrapMode = WrapMode.ClampForever, postWrapMode = WrapMode.ClampForever; public AnimationCurve() { } public AnimationCurve(params Keyframe[] keys) => list.AddRange(keys); public Keyframe[] keys { get => list.ToArray(); set { list = value.OrderBy(k => k.time).ToList(); } } public int length => list.Count; public Keyframe this[int i] => list[i]; public int AddKey(float time, float value) => AddKey(new Keyframe(time, value)); public int AddKey(Keyframe key) { int i = list.FindIndex(x => x.time >= key.time); if (i < 0) { list.Add(key); return list.Count - 1; } list.Insert(i, key); return i; } public void RemoveKey(int index) => list.RemoveAt(index); public static AnimationCurve Linear(float timeStart, float valueStart, float timeEnd, float valueEnd) { float s = timeEnd == timeStart ? 0 : (valueEnd - valueStart) / (timeEnd - timeStart); return new(new(timeStart, valueStart, s, s), new(timeEnd, valueEnd, s, s)); } public static AnimationCurve EaseInOut(float timeStart, float valueStart, float timeEnd, float valueEnd) => new(new(timeStart, valueStart), new Keyframe(timeEnd, valueEnd)); public static AnimationCurve Constant(float timeStart, float timeEnd, float value) => Linear(timeStart, value, timeEnd, value);
    public float Evaluate(float t) { int n = list.Count; if (n == 0) return 0; if (n == 1) return list[0].value; float a = list[0].time, b = list[n - 1].time; if (t < a || t > b) { var w = t < a ? preWrapMode : postWrapMode; t = w switch { WrapMode.Loop => a + Mathf.Repeat(t - a, b - a), WrapMode.PingPong => a + Mathf.PingPong(t - a, b - a), _ => Mathf.Clamp(t, a, b) }; } int lo = 0, hi = n - 1; while (hi - lo > 1) { int m = (lo + hi) / 2; if (list[m].time <= t) lo = m; else hi = m; } var p = list[lo]; var q = list[hi]; float d = q.time - p.time; if (d <= 0) return q.value; if (float.IsInfinity(p.outTangent) || float.IsInfinity(q.inTangent)) return p.value; if ((p.weightedMode & WeightedMode.Out) != 0 || (q.weightedMode & WeightedMode.In) != 0) return Weighted(p, q, d, (t - p.time) / d); float u = (t - p.time) / d, u2 = u * u, u3 = u2 * u; return (2 * u3 - 3 * u2 + 1) * p.value + (u3 - 2 * u2 + u) * d * p.outTangent + (-2 * u3 + 3 * u2) * q.value + (u3 - u2) * d * q.inTangent; } 
    public int MoveKey(int index, Keyframe key)
    {
        list.RemoveAt(index);
        return AddKey(key);
    }

    public void ClearKeys()
    {
        list.Clear();
    }

    public void CopyFrom(AnimationCurve o)
    {
        list = new List<Keyframe>(o.list);
        preWrapMode = o.preWrapMode;
        postWrapMode = o.postWrapMode;
    }

    public void SmoothTangents(int index, float weight)
    {
        if (index >= 0 && index < list.Count && list.Count >= 2)
        {
            Keyframe value = list[index];
            float outTangent;
            if (index != 0)
            {
                outTangent = ((index == list.Count - 1) ? S(index - 1, index) : Mathf.Lerp(S(index - 1, index), S(index, index + 1), 0.5f + 0.5f * Mathf.Clamp(weight, -1f, 1f)));
            }
            else
            {
                outTangent = S(0, 1);
            }
            value.inTangent = (value.outTangent = outTangent);
            list[index] = value;
        }
        float S(int a, int b)
        {
            float num = list[b].time - list[a].time;
            if (!(MathF.Abs(num) < 1E-06f))
            {
                return (list[b].value - list[a].value) / num;
            }
            return 0f;
        }
    }
}
