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
[AttributeUsage(AttributeTargets.Field)] public sealed class FormerlySerializedAsAttribute(string oldName) : Attribute { public readonly string oldName = oldName; }
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public sealed class RequireComponent(Type a, Type b = null, Type c = null) : Attribute { public readonly Type[] types = new[] { a, b, c }.Where(t => t != null).ToArray(); }
[AttributeUsage(AttributeTargets.Class)] public sealed class DisallowMultipleComponent : Attribute { }
[AttributeUsage(AttributeTargets.Class)] public sealed class DefaultExecutionOrder(int order) : Attribute { public readonly int order = order; }
[AttributeUsage(AttributeTargets.Class)] public sealed class AddComponentMenu(string menu) : Attribute { public readonly string menu = menu; }
[AttributeUsage(AttributeTargets.Method)] public sealed class ContextMenu(string name) : Attribute { public readonly string name = name; }
[AttributeUsage(AttributeTargets.Class)] public sealed class ExecuteAlways : Attribute { }
[AttributeUsage(AttributeTargets.Class)] public sealed class CreateAssetMenuAttribute : Attribute { public string fileName, menuName; public int order; }
