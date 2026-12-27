namespace Star3D;
[AttributeUsage(AttributeTargets.Field)] public sealed class SerializeField : Attribute { }
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)] public sealed class HideInInspector : Attribute { }
/// Marks a property of a built-in component as saved and shown in the Inspector.
[AttributeUsage(AttributeTargets.Property)] public sealed class ShowAttribute : Attribute { }
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)] public sealed class RangeAttribute(float min, float max) : PropertyAttribute { public readonly float min = min, max = max; }
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)] public sealed class MinAttribute(float min) : PropertyAttribute { public readonly float min = min; }
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = true)] public sealed class HeaderAttribute(string header) : PropertyAttribute { public readonly string header = header; }
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)] public sealed class TooltipAttribute(string tooltip) : PropertyAttribute { public readonly string tooltip = tooltip; }
[AttributeUsage(AttributeTargets.Field)] public sealed class SpaceAttribute(float height = 8) : PropertyAttribute { public readonly float height = height; }
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)] public sealed class TextAreaAttribute(int minLines = 3, int maxLines = 3) : PropertyAttribute { public readonly int minLines = minLines, maxLines = maxLines; }
/// Shows an option only while another one asks for it: one of the values, or with no values on, set or above zero. Several all have to hold.
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = true)] public sealed class ShowIfAttribute(string member, params object[] values) : PropertyAttribute { public readonly string member = member; public readonly object[] values = values;
    static readonly Dictionary<(Type, string), Func<object, object>> ways = new();
    internal object Read(object o) { var k = (o.GetType(), member); if (!ways.TryGetValue(k, out var w)) { const System.Reflection.BindingFlags B = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; for (var t = k.Item1; t != null && w == null; t = t.BaseType) if (t.GetProperty(member, B | System.Reflection.BindingFlags.DeclaredOnly) is { } p) w = p.GetValue; else if (t.GetField(member, B | System.Reflection.BindingFlags.DeclaredOnly) is { } f) w = f.GetValue; ways[k] = w; } return w?.Invoke(o); }
    public bool Holds(object o) { if (!ways.TryGetValue((o.GetType(), member), out var w)) Read(o); if (ways[(o.GetType(), member)] == null) return true; var v = Read(o); if (values.Length == 0) return v switch { null => false, bool b => b, Object x => x != null, string t => t != "", Enum e => Convert.ToInt64(e) != 0, IConvertible n => Convert.ToDouble(n) > 0, System.Collections.ICollection c => c.Count > 0, _ => true }; foreach (var x in values) if (Equals(x, v) || v is Enum && x is IConvertible and not string && Convert.ToInt64(v) == Convert.ToInt64(x)) return true; return false; } }
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)] public sealed class FormerlySerializedAsAttribute(string oldName) : Attribute { public readonly string oldName = oldName; }
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public sealed class RequireComponent(Type a, Type b = null, Type c = null) : Attribute { public readonly Type[] types = new[] { a, b, c }.Where(t => t != null).ToArray(); }
[AttributeUsage(AttributeTargets.Class)] public sealed class DisallowMultipleComponent : Attribute { }
[AttributeUsage(AttributeTargets.Class)] public sealed class DefaultExecutionOrder(int order) : Attribute { public readonly int order = order; }
[AttributeUsage(AttributeTargets.Class)] public sealed class AddComponentMenu(string menu) : Attribute { public readonly string menu = menu; }
[AttributeUsage(AttributeTargets.Method)] public sealed class ContextMenu(string name) : Attribute { public readonly string name = name; }
[AttributeUsage(AttributeTargets.Class)] public sealed class ExecuteAlways : Attribute { }
[AttributeUsage(AttributeTargets.Class)] public sealed class CreateAssetMenuAttribute : Attribute { public string fileName, menuName; public int order; }
