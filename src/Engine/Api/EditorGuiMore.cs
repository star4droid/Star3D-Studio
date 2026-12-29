// The many forms of the fields of editor code: with a label or a GUIContent, with a style, for a property, in a place of their own.
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using Star3D; using Star3D.Rendering; using Object = Star3D.Object;
namespace UnityEditor {
public static partial class EditorGUILayout {
    /// The words of a label. Its tooltip goes to the next field.
    static string L(GUIContent c) { if (c == null) return N; if (Form.Now is { } f) f.tip = c.tooltip; return c.text ?? N; }
    static string[] T(GUIContent[] c) => c?.Select(x => x?.text ?? "").ToArray() ?? [];
    public static bool Toggle(bool value, GUIStyle style, params GUILayoutOption[] options) { return Toggle(N, value, options); }
    public static bool Toggle(string label, bool value, GUIStyle style, params GUILayoutOption[] options) { return Toggle(label, value, options); }
    public static bool Toggle(GUIContent label, bool value, GUIStyle style, params GUILayoutOption[] options) { return Toggle(L(label), value, options); }
    public static bool ToggleLeft(string label, bool value, GUIStyle labelStyle, params GUILayoutOption[] options) { return ToggleLeft(label, value, options); }
    public static bool ToggleLeft(GUIContent label, bool value, GUIStyle labelStyle, params GUILayoutOption[] options) { return ToggleLeft(L(label), value, options); }
    public static string TextField(string text, GUIStyle style, params GUILayoutOption[] options) { return TextField(N, text, options); }
    public static string TextField(string label, string text, GUIStyle style, params GUILayoutOption[] options) { return TextField(label, text, options); }
    public static string TextField(GUIContent label, string text, GUIStyle style, params GUILayoutOption[] options) { return TextField(L(label), text, options); }
    public static string DelayedTextField(string text, params GUILayoutOption[] options) { return DelayedTextField(N, text, options); }
    public static string DelayedTextField(string text, GUIStyle style, params GUILayoutOption[] options) { return DelayedTextField(N, text, options); }
    public static string DelayedTextField(string label, string text, GUIStyle style, params GUILayoutOption[] options) { return DelayedTextField(label, text, options); }
    public static string DelayedTextField(GUIContent label, string text, params GUILayoutOption[] options) { return DelayedTextField(L(label), text, options); }
    public static string DelayedTextField(GUIContent label, string text, GUIStyle style, params GUILayoutOption[] options) { return DelayedTextField(L(label), text, options); }
    public static void DelayedTextField(SerializedProperty property, params GUILayoutOption[] options) { PropertyField(property, new GUIContent(property.displayName, property.tooltip), true, options); }
    public static void DelayedTextField(SerializedProperty property, GUIContent label, params GUILayoutOption[] options) { PropertyField(property, label, true, options); }
    public static string PasswordField(string password, params GUILayoutOption[] options) { return PasswordField(N, password, options); }
    public static string PasswordField(string password, GUIStyle style, params GUILayoutOption[] options) { return PasswordField(N, password, options); }
    public static string PasswordField(string label, string password, GUIStyle style, params GUILayoutOption[] options) { return PasswordField(label, password, options); }
    public static string PasswordField(GUIContent label, string password, params GUILayoutOption[] options) { return PasswordField(L(label), password, options); }
    public static string PasswordField(GUIContent label, string password, GUIStyle style, params GUILayoutOption[] options) { return PasswordField(L(label), password, options); }
    public static float FloatField(float value, GUIStyle style, params GUILayoutOption[] options) { return FloatField(N, value, options); }
    public static float FloatField(string label, float value, GUIStyle style, params GUILayoutOption[] options) { return FloatField(label, value, options); }
    public static float FloatField(GUIContent label, float value, GUIStyle style, params GUILayoutOption[] options) { return FloatField(L(label), value, options); }
    public static float DelayedFloatField(float value, params GUILayoutOption[] options) { return DelayedFloatField(N, value, options); }
    public static float DelayedFloatField(float value, GUIStyle style, params GUILayoutOption[] options) { return DelayedFloatField(N, value, options); }
    public static float DelayedFloatField(string label, float value, GUIStyle style, params GUILayoutOption[] options) { return DelayedFloatField(label, value, options); }
    public static float DelayedFloatField(GUIContent label, float value, params GUILayoutOption[] options) { return DelayedFloatField(L(label), value, options); }
    public static float DelayedFloatField(GUIContent label, float value, GUIStyle style, params GUILayoutOption[] options) { return DelayedFloatField(L(label), value, options); }
    public static void DelayedFloatField(SerializedProperty property, params GUILayoutOption[] options) { PropertyField(property, new GUIContent(property.displayName, property.tooltip), true, options); }
    public static void DelayedFloatField(SerializedProperty property, GUIContent label, params GUILayoutOption[] options) { PropertyField(property, label, true, options); }
    public static double DoubleField(double value, params GUILayoutOption[] options) { return DoubleField(N, value, options); }
    public static double DoubleField(double value, GUIStyle style, params GUILayoutOption[] options) { return DoubleField(N, value, options); }
    public static double DoubleField(string label, double value, GUIStyle style, params GUILayoutOption[] options) { return DoubleField(label, value, options); }
    public static double DoubleField(GUIContent label, double value, params GUILayoutOption[] options) { return DoubleField(L(label), value, options); }
    public static double DoubleField(GUIContent label, double value, GUIStyle style, params GUILayoutOption[] options) { return DoubleField(L(label), value, options); }
    public static double DelayedDoubleField(double value, params GUILayoutOption[] options) { return DoubleField(N, value, options); }
    public static double DelayedDoubleField(double value, GUIStyle style, params GUILayoutOption[] options) { return DoubleField(N, value, options); }
    public static double DelayedDoubleField(string label, double value, params GUILayoutOption[] options) { return DoubleField(label, value, options); }
    public static double DelayedDoubleField(string label, double value, GUIStyle style, params GUILayoutOption[] options) { return DoubleField(label, value, options); }
    public static double DelayedDoubleField(GUIContent label, double value, params GUILayoutOption[] options) { return DoubleField(L(label), value, options); }
    public static double DelayedDoubleField(GUIContent label, double value, GUIStyle style, params GUILayoutOption[] options) { return DoubleField(L(label), value, options); }
    public static int IntField(int value, GUIStyle style, params GUILayoutOption[] options) { return IntField(N, value, options); }
    public static int IntField(string label, int value, GUIStyle style, params GUILayoutOption[] options) { return IntField(label, value, options); }
    public static int IntField(GUIContent label, int value, GUIStyle style, params GUILayoutOption[] options) { return IntField(L(label), value, options); }
    public static int DelayedIntField(int value, params GUILayoutOption[] options) { return DelayedIntField(N, value, options); }
    public static int DelayedIntField(int value, GUIStyle style, params GUILayoutOption[] options) { return DelayedIntField(N, value, options); }
    public static int DelayedIntField(string label, int value, GUIStyle style, params GUILayoutOption[] options) { return DelayedIntField(label, value, options); }
    public static int DelayedIntField(GUIContent label, int value, params GUILayoutOption[] options) { return DelayedIntField(L(label), value, options); }
    public static int DelayedIntField(GUIContent label, int value, GUIStyle style, params GUILayoutOption[] options) { return DelayedIntField(L(label), value, options); }
    public static void DelayedIntField(SerializedProperty property, params GUILayoutOption[] options) { PropertyField(property, new GUIContent(property.displayName, property.tooltip), true, options); }
    public static void DelayedIntField(SerializedProperty property, GUIContent label, params GUILayoutOption[] options) { PropertyField(property, label, true, options); }
    public static long LongField(long value, params GUILayoutOption[] options) { return LongField(N, value, options); }
    public static long LongField(long value, GUIStyle style, params GUILayoutOption[] options) { return LongField(N, value, options); }
    public static long LongField(string label, long value, GUIStyle style, params GUILayoutOption[] options) { return LongField(label, value, options); }
    public static long LongField(GUIContent label, long value, params GUILayoutOption[] options) { return LongField(L(label), value, options); }
    public static long LongField(GUIContent label, long value, GUIStyle style, params GUILayoutOption[] options) { return LongField(L(label), value, options); }
    public static void Slider(SerializedProperty property, float leftValue, float rightValue, string label, params GUILayoutOption[] options) { property.floatValue = Slider(L(new GUIContent(label)), property.floatValue, leftValue, rightValue, options); }
    public static void Slider(SerializedProperty property, float leftValue, float rightValue, GUIContent label, params GUILayoutOption[] options) { property.floatValue = Slider(L(label), property.floatValue, leftValue, rightValue, options); }
    public static void IntSlider(SerializedProperty property, int leftValue, int rightValue, string label, params GUILayoutOption[] options) { property.intValue = IntSlider(L(new GUIContent(label)), property.intValue, leftValue, rightValue, options); }
    public static void IntSlider(SerializedProperty property, int leftValue, int rightValue, GUIContent label, params GUILayoutOption[] options) { property.intValue = IntSlider(L(label), property.intValue, leftValue, rightValue, options); }
    public static int Popup(int selectedIndex, string[] displayedOptions, GUIStyle style, params GUILayoutOption[] options) { return Popup(N, selectedIndex, displayedOptions, options); }
    public static int Popup(int selectedIndex, GUIContent[] displayedOptions, params GUILayoutOption[] options) { return Popup(N, selectedIndex, T(displayedOptions), options); }
    public static int Popup(int selectedIndex, GUIContent[] displayedOptions, GUIStyle style, params GUILayoutOption[] options) { return Popup(N, selectedIndex, T(displayedOptions), options); }
    public static int Popup(GUIContent label, int selectedIndex, string[] displayedOptions, params GUILayoutOption[] options) { return Popup(L(label), selectedIndex, displayedOptions, options); }
    public static int Popup(string label, int selectedIndex, string[] displayedOptions, GUIStyle style, params GUILayoutOption[] options) { return Popup(label, selectedIndex, displayedOptions, options); }
    public static int Popup(GUIContent label, int selectedIndex, GUIContent[] displayedOptions, GUIStyle style, params GUILayoutOption[] options) { return Popup(L(label), selectedIndex, T(displayedOptions), options); }
    public static Enum EnumPopup(Enum selected, GUIStyle style, params GUILayoutOption[] options) { return EnumPopup(N, selected, options); }
    public static Enum EnumPopup(string label, Enum selected, GUIStyle style, params GUILayoutOption[] options) { return EnumPopup(label, selected, options); }
    public static Enum EnumPopup(GUIContent label, Enum selected, GUIStyle style, params GUILayoutOption[] options) { return EnumPopup(L(label), selected, options); }
    public static Enum EnumPopup(GUIContent label, Enum selected, Func<Enum, bool> checkEnabled, bool includeObsolete, params GUILayoutOption[] options) { return EnumPopup(L(label), selected, checkEnabled, options); }
    public static Enum EnumPopup(GUIContent label, Enum selected, Func<Enum, bool> checkEnabled, bool includeObsolete, GUIStyle style, params GUILayoutOption[] options) { return EnumPopup(L(label), selected, checkEnabled, options); }
    public static int IntPopup(int selectedValue, string[] displayedOptions, int[] optionValues, GUIStyle style, params GUILayoutOption[] options) { return IntPopup(N, selectedValue, displayedOptions, optionValues, options); }
    public static int IntPopup(int selectedValue, GUIContent[] displayedOptions, int[] optionValues, params GUILayoutOption[] options) { return IntPopup(N, selectedValue, T(displayedOptions), optionValues, options); }
    public static int IntPopup(int selectedValue, GUIContent[] displayedOptions, int[] optionValues, GUIStyle style, params GUILayoutOption[] options) { return IntPopup(N, selectedValue, T(displayedOptions), optionValues, options); }
    public static int IntPopup(string label, int selectedValue, string[] displayedOptions, int[] optionValues, GUIStyle style, params GUILayoutOption[] options) { return IntPopup(label, selectedValue, displayedOptions, optionValues, options); }
    public static int IntPopup(GUIContent label, int selectedValue, GUIContent[] displayedOptions, int[] optionValues, params GUILayoutOption[] options) { return IntPopup(L(label), selectedValue, T(displayedOptions), optionValues, options); }
    public static int IntPopup(GUIContent label, int selectedValue, GUIContent[] displayedOptions, int[] optionValues, GUIStyle style, params GUILayoutOption[] options) { return IntPopup(L(label), selectedValue, T(displayedOptions), optionValues, options); }
    public static void IntPopup(SerializedProperty property, GUIContent[] displayedOptions, int[] optionValues, params GUILayoutOption[] options) { property.intValue = IntPopup(L(new GUIContent(property.displayName, property.tooltip)), property.intValue, T(displayedOptions), optionValues, options); }
    public static void IntPopup(SerializedProperty property, GUIContent[] displayedOptions, int[] optionValues, GUIContent label, params GUILayoutOption[] options) { property.intValue = IntPopup(L(label), property.intValue, T(displayedOptions), optionValues, options); }
    public static string TagField(string tag, GUIStyle style, params GUILayoutOption[] options) { return TagField(N, tag, options); }
    public static string TagField(string label, string tag, GUIStyle style, params GUILayoutOption[] options) { return TagField(label, tag, options); }
    public static string TagField(GUIContent label, string tag, params GUILayoutOption[] options) { return TagField(L(label), tag, options); }
    public static string TagField(GUIContent label, string tag, GUIStyle style, params GUILayoutOption[] options) { return TagField(L(label), tag, options); }
    public static int LayerField(int layer, GUIStyle style, params GUILayoutOption[] options) { return LayerField(N, layer, options); }
    public static int LayerField(string label, int layer, GUIStyle style, params GUILayoutOption[] options) { return LayerField(label, layer, options); }
    public static int LayerField(GUIContent label, int layer, params GUILayoutOption[] options) { return LayerField(L(label), layer, options); }
    public static int LayerField(GUIContent label, int layer, GUIStyle style, params GUILayoutOption[] options) { return LayerField(L(label), layer, options); }
    public static int MaskField(GUIContent label, int mask, string[] displayedOptions, GUIStyle style, params GUILayoutOption[] options) { return MaskField(L(label), mask, displayedOptions, options); }
    public static int MaskField(string label, int mask, string[] displayedOptions, GUIStyle style, params GUILayoutOption[] options) { return MaskField(label, mask, displayedOptions, options); }
    public static int MaskField(GUIContent label, int mask, string[] displayedOptions, params GUILayoutOption[] options) { return MaskField(L(label), mask, displayedOptions, options); }
    public static int MaskField(int mask, string[] displayedOptions, GUIStyle style, params GUILayoutOption[] options) { return MaskField(N, mask, displayedOptions, options); }
    public static Enum EnumFlagsField(Enum enumValue, params GUILayoutOption[] options) { return EnumFlagsField(N, enumValue, options); }
    public static Enum EnumFlagsField(Enum enumValue, GUIStyle style, params GUILayoutOption[] options) { return EnumFlagsField(N, enumValue, options); }
    public static Enum EnumFlagsField(string label, Enum enumValue, GUIStyle style, params GUILayoutOption[] options) { return EnumFlagsField(label, enumValue, options); }
    public static Enum EnumFlagsField(GUIContent label, Enum enumValue, params GUILayoutOption[] options) { return EnumFlagsField(L(label), enumValue, options); }
    public static Enum EnumFlagsField(GUIContent label, Enum enumValue, GUIStyle style, params GUILayoutOption[] options) { return EnumFlagsField(L(label), enumValue, options); }
    public static Enum EnumFlagsField(GUIContent label, Enum enumValue, bool includeObsolete, params GUILayoutOption[] options) { return EnumFlagsField(L(label), enumValue, options); }
    public static Enum EnumFlagsField(GUIContent label, Enum enumValue, bool includeObsolete, GUIStyle style, params GUILayoutOption[] options) { return EnumFlagsField(L(label), enumValue, options); }
    public static Star3D.Object ObjectField(Star3D.Object obj, Type objType, Star3D.Object targetBeingEdited, params GUILayoutOption[] options) { return ObjectField(N, obj, objType, true, options); }
    public static Star3D.Object ObjectField(string label, Star3D.Object obj, Type objType, Star3D.Object targetBeingEdited, params GUILayoutOption[] options) { return ObjectField(label, obj, objType, true, options); }
    public static Star3D.Object ObjectField(GUIContent label, Star3D.Object obj, Type objType, Star3D.Object targetBeingEdited, params GUILayoutOption[] options) { return ObjectField(L(label), obj, objType, true, options); }
    public static void ObjectField(SerializedProperty property, GUIContent label, params GUILayoutOption[] options) { PropertyField(property, label, true, options); }
    public static void ObjectField(SerializedProperty property, Type objType, params GUILayoutOption[] options) { PropertyField(property, new GUIContent(property.displayName, property.tooltip), true, options); }
    public static void ObjectField(SerializedProperty property, Type objType, GUIContent label, params GUILayoutOption[] options) { PropertyField(property, label, true, options); }
    public static Vector2 Vector2Field(GUIContent label, Vector2 value, params GUILayoutOption[] options) { return Vector2Field(L(label), value, options); }
    public static Vector3 Vector3Field(GUIContent label, Vector3 value, params GUILayoutOption[] options) { return Vector3Field(L(label), value, options); }
    public static Vector4 Vector4Field(GUIContent label, Vector4 value, params GUILayoutOption[] options) { return Vector4Field(L(label), value, options); }
    public static Vector2Int Vector2IntField(GUIContent label, Vector2Int value, params GUILayoutOption[] options) { return Vector2IntField(L(label), value, options); }
    public static Vector3Int Vector3IntField(GUIContent label, Vector3Int value, params GUILayoutOption[] options) { return Vector3IntField(L(label), value, options); }
    public static Rect RectField(Rect value, params GUILayoutOption[] options) { return RectField(N, value, options); }
    public static Rect RectField(GUIContent label, Rect value, params GUILayoutOption[] options) { return RectField(L(label), value, options); }
    public static RectInt RectIntField(RectInt value, params GUILayoutOption[] options) { return RectIntField(N, value, options); }
    public static RectInt RectIntField(GUIContent label, RectInt value, params GUILayoutOption[] options) { return RectIntField(L(label), value, options); }
    public static Bounds BoundsField(Bounds value, params GUILayoutOption[] options) { return BoundsField(N, value, options); }
    public static Bounds BoundsField(GUIContent label, Bounds value, params GUILayoutOption[] options) { return BoundsField(L(label), value, options); }
    public static BoundsInt BoundsIntField(BoundsInt value, params GUILayoutOption[] options) { return BoundsIntField(N, value, options); }
    public static BoundsInt BoundsIntField(GUIContent label, BoundsInt value, params GUILayoutOption[] options) { return BoundsIntField(L(label), value, options); }
    public static Color ColorField(GUIContent label, Color value, bool showEyedropper, bool showAlpha, bool hdr, params GUILayoutOption[] options) { return ColorField(L(label), value, options); }
    public static AnimationCurve CurveField(GUIContent label, AnimationCurve value, params GUILayoutOption[] options) { return CurveField(L(label), value, options); }
    public static AnimationCurve CurveField(AnimationCurve value, Color color, Rect ranges, params GUILayoutOption[] options) { return CurveField(N, value, options); }
    public static AnimationCurve CurveField(string label, AnimationCurve value, Color color, Rect ranges, params GUILayoutOption[] options) { return CurveField(label, value, options); }
    public static AnimationCurve CurveField(GUIContent label, AnimationCurve value, Color color, Rect ranges, params GUILayoutOption[] options) { return CurveField(L(label), value, options); }
    public static void CurveField(SerializedProperty property, Color color, Rect ranges, params GUILayoutOption[] options) { PropertyField(property, new GUIContent(property.displayName, property.tooltip), true, options); }
    public static void CurveField(SerializedProperty property, Color color, Rect ranges, GUIContent label, params GUILayoutOption[] options) { PropertyField(property, label, true, options); }
    public static Gradient GradientField(Gradient value, params GUILayoutOption[] options) { return GradientField(N, value, options); }
    public static Gradient GradientField(GUIContent label, Gradient value, params GUILayoutOption[] options) { return GradientField(L(label), value, options); }
    public static Gradient GradientField(GUIContent label, Gradient value, bool hdr, params GUILayoutOption[] options) { return GradientField(L(label), value, options); }
    public static RectInt RectIntField(string label, RectInt value, params GUILayoutOption[] options) => V(label, value, options);
    public static BoundsInt BoundsIntField(string label, BoundsInt value, params GUILayoutOption[] options) => V(label, value, options);
    /// A list of an enum's values, where some can't be chosen now.
    static Enum EnumPopup(string label, Enum value, Func<Enum, bool> able, GUILayoutOption[] o) { var all = Enum.GetValues(value.GetType()).Cast<Enum>().Where(x => able == null || able(x) || x.Equals(value)).ToArray(); int i = Popup(label, Array.IndexOf(all, value), all.Select(x => ObjectNames.NicifyVariableName(x.ToString())).ToArray(), o); return i >= 0 && i < all.Length ? all[i] : value; }
    public static bool Foldout(bool foldout, string content, GUIStyle style) => Foldout(foldout, content);
    public static bool Foldout(bool foldout, GUIContent content, GUIStyle style) => Foldout(foldout, L(content));
    public static bool Foldout(bool foldout, GUIContent content, bool toggleOnLabelClick, GUIStyle style) => Foldout(foldout, L(content));
    public static bool BeginFoldoutHeaderGroup(bool foldout, string content, GUIStyle style = null, Action<Rect> menuAction = null, GUIStyle menuIcon = null) { if (menuAction == null) return Foldout(foldout, content); BeginHorizontal(); foldout = Foldout(foldout, content); if (GUILayout.Button("\u22ee", GUILayout.Width(32))) menuAction(full); EndHorizontal(); return foldout; }
    public static bool BeginFoldoutHeaderGroup(bool foldout, GUIContent content, GUIStyle style = null, Action<Rect> menuAction = null, GUIStyle menuIcon = null) => BeginFoldoutHeaderGroup(foldout, L(content), style, menuAction, menuIcon);
    public static void PrefixLabel(string label, GUIStyle followingStyle) => PrefixLabel(label); public static void PrefixLabel(string label, GUIStyle followingStyle, GUIStyle labelStyle) => LabelField(label, labelStyle);
    public static void PrefixLabel(GUIContent label) => PrefixLabel(L(label)); public static void PrefixLabel(GUIContent label, GUIStyle followingStyle) => PrefixLabel(L(label)); public static void PrefixLabel(GUIContent label, GUIStyle followingStyle, GUIStyle labelStyle) => LabelField(label, labelStyle);
    public static void LabelField(string label, string label2, GUIStyle style, params GUILayoutOption[] options) { BeginHorizontal(options); PrefixLabel(label); LabelField(label2, style); EndHorizontal(); }
    public static void LabelField(GUIContent label, GUIContent label2, GUIStyle style, params GUILayoutOption[] options) => LabelField(L(label), label2?.text ?? "", style, options);
    public static bool LinkButton(GUIContent label, params GUILayoutOption[] options) => LinkButton(L(label), options);
    public static bool DropdownButton(GUIContent content, FocusType focusType, GUIStyle style, params GUILayoutOption[] options) => DropdownButton(content, focusType, options);
    public static void SelectableLabel(string text, GUIStyle style, params GUILayoutOption[] options) => LabelField(text, style, options);
    public static void HelpBox(GUIContent content, bool wide = true) => HelpBox(L(content), MessageType.None, wide);
    public static bool BeginToggleGroup(GUIContent label, bool toggle) => BeginToggleGroup(L(label), toggle);
    public static bool InspectorTitlebar(bool foldout, Object targetObj, bool expandable) => expandable ? InspectorTitlebar(foldout, targetObj) : Head(targetObj); public static bool InspectorTitlebar(bool foldout, Object[] targetObjs, bool expandable) => InspectorTitlebar(foldout, targetObjs[0], expandable); public static bool InspectorTitlebar(bool foldout, Object[] targetObjs) => InspectorTitlebar(foldout, targetObjs[0]); public static void InspectorTitlebar(Object[] targetObjs) => Head(targetObjs[0]); public static bool InspectorTitlebar(bool foldout, Editor editor) => InspectorTitlebar(foldout, editor.target);
    static bool Head(Object o) { LabelField(ObjectNames.NicifyVariableName(o.GetType().Name), EditorStyles.boldLabel); return true; }
    public static Vector2 BeginScrollView(Vector2 scrollPosition, bool alwaysShowHorizontal, bool alwaysShowVertical, params GUILayoutOption[] options) => BeginScrollView(scrollPosition, options);
    public static Vector2 BeginScrollView(Vector2 scrollPosition, GUIStyle horizontalScrollbar, GUIStyle verticalScrollbar, params GUILayoutOption[] options) => BeginScrollView(scrollPosition, options);
    public static Vector2 BeginScrollView(Vector2 scrollPosition, GUIStyle style, params GUILayoutOption[] options) => BeginScrollView(scrollPosition, options);
    public static Vector2 BeginScrollView(Vector2 scrollPosition, bool alwaysShowHorizontal, bool alwaysShowVertical, GUIStyle horizontalScrollbar, GUIStyle verticalScrollbar, GUIStyle background, params GUILayoutOption[] options) => BeginScrollView(scrollPosition, options);
    public static Rect GetControlRect(bool hasLabel, params GUILayoutOption[] options) => GetControlRect(hasLabel, 18f, options); public static Rect GetControlRect(bool hasLabel, float height, GUIStyle style, params GUILayoutOption[] options) => GetControlRect(hasLabel, height, options);
    /// A round knob that is turned by dragging up and down.
    public static float Knob(Vector2 knobSize, float value, float minValue, float maxValue, string unit, Color backgroundColor, Color activeColor, bool showValue, params GUILayoutOption[] options) { var r = GUILayoutUtility.GetRect(knobSize.x, knobSize.y, options); int id = GUIUtility.GetControlID(FocusType.Passive, r); var e = Event.current; var c = r.center; float rad = Mathf.Min(r.width, r.height) * .5f - 4; Vector3[] Arc(float k) => [.. Enumerable.Range(0, 25).Select(i => { float a = (135 + 270 * k * i / 24) * Mathf.Deg2Rad; return new Vector3(c.x + Mathf.Cos(a) * rad, c.y + Mathf.Sin(a) * rad); })]; float at = Mathf.InverseLerp(minValue, maxValue, value); switch (e.GetTypeForControl(id)) { case EventType.MouseDown when r.Contains(e.mousePosition): GUIUtility.hotControl = id; e.Use(); break; case EventType.MouseDrag when GUIUtility.hotControl == id: value = Mathf.Clamp(value - e.delta.y / 150f * (maxValue - minValue), Mathf.Min(minValue, maxValue), Mathf.Max(minValue, maxValue)); GUI.changed = true; e.Use(); break; case EventType.MouseUp when GUIUtility.hotControl == id: GUIUtility.hotControl = 0; e.Use(); break; case EventType.Repaint: var was = Handles.color; Handles.color = backgroundColor; Handles.DrawAAPolyLine(6, Arc(1)); Handles.color = activeColor; if (at > .001f) Handles.DrawAAPolyLine(6, Arc(at)); Handles.color = was; break; } if (showValue) GUI.Label(r, value.ToString("0.##") + unit, new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleCenter }); return value; }
    public static BuildTargetGroup BeginBuildTargetSelectionGrouping() { BeginVertical("box"); LabelField("Android", EditorStyles.boldLabel); return BuildTargetGroup.Android; } public static void EndBuildTargetSelectionGrouping() => EndVertical();
    public class FadeGroupScope : GUI.Scope { public bool visible { get; } public FadeGroupScope(float value) : base(EndFadeGroup) => visible = BeginFadeGroup(value); } public class ToggleGroupScope : GUI.Scope { public bool enabled { get; } public ToggleGroupScope(string label, bool toggle) : base(EndToggleGroup) => enabled = BeginToggleGroup(label, toggle); public ToggleGroupScope(GUIContent label, bool toggle) : base(EndToggleGroup) => enabled = BeginToggleGroup(label, toggle); }
}
public static partial class EditorGUI {
    static void Do(Rect r, Action a) => A(r, () => { a(); return 0; });
    public static bool Toggle(Rect position, bool value, GUIStyle style) { return A(position, () => EditorGUILayout.Toggle(value, style)); }
    public static bool Toggle(Rect position, string label, bool value, GUIStyle style) { return A(position, () => EditorGUILayout.Toggle(label, value, style)); }
    public static bool Toggle(Rect position, GUIContent label, bool value) { return A(position, () => EditorGUILayout.Toggle(label, value)); }
    public static bool Toggle(Rect position, GUIContent label, bool value, GUIStyle style) { return A(position, () => EditorGUILayout.Toggle(label, value, style)); }
    public static void Slider(Rect position, SerializedProperty property, float leftValue, float rightValue, string label) { A(position, () => { EditorGUILayout.Slider(property, leftValue, rightValue, label); return 0; }); }
    public static int IntSlider(Rect position, int value, int leftValue, int rightValue) { return A(position, () => EditorGUILayout.IntSlider(value, leftValue, rightValue)); }
    public static void IntSlider(Rect position, SerializedProperty property, int leftValue, int rightValue) { A(position, () => { EditorGUILayout.IntSlider(property, leftValue, rightValue); return 0; }); }
    public static void IntSlider(Rect position, SerializedProperty property, int leftValue, int rightValue, string label) { A(position, () => { EditorGUILayout.IntSlider(property, leftValue, rightValue, label); return 0; }); }
    public static Enum EnumFlagsField(Rect position, Enum enumValue) { return A(position, () => EditorGUILayout.EnumFlagsField(enumValue)); }
    public static Enum EnumFlagsField(Rect position, Enum enumValue, GUIStyle style) { return A(position, () => EditorGUILayout.EnumFlagsField(enumValue, style)); }
    public static Enum EnumFlagsField(Rect position, string label, Enum enumValue) { return A(position, () => EditorGUILayout.EnumFlagsField(label, enumValue)); }
    public static Enum EnumFlagsField(Rect position, string label, Enum enumValue, GUIStyle style) { return A(position, () => EditorGUILayout.EnumFlagsField(label, enumValue, style)); }
    public static Enum EnumFlagsField(Rect position, GUIContent label, Enum enumValue) { return A(position, () => EditorGUILayout.EnumFlagsField(label, enumValue)); }
    public static Enum EnumFlagsField(Rect position, GUIContent label, Enum enumValue, GUIStyle style) { return A(position, () => EditorGUILayout.EnumFlagsField(label, enumValue, style)); }
    public static Enum EnumFlagsField(Rect position, GUIContent label, Enum enumValue, bool includeObsolete, GUIStyle style = default) { return A(position, () => EditorGUILayout.EnumFlagsField(label, enumValue, includeObsolete, style)); }
    public static void ObjectField(Rect position, SerializedProperty property) { A(position, () => { EditorGUILayout.ObjectField(property); return 0; }); }
    public static void ObjectField(Rect position, SerializedProperty property, Type objType) { A(position, () => { EditorGUILayout.ObjectField(property, objType); return 0; }); }
    public static void ObjectField(Rect position, SerializedProperty property, Type objType, GUIContent label) { A(position, () => { EditorGUILayout.ObjectField(property, objType, label); return 0; }); }
    public static Star3D.Object ObjectField(Rect position, Star3D.Object obj, Type objType, Star3D.Object targetBeingEdited) { return A(position, () => EditorGUILayout.ObjectField(obj, objType, targetBeingEdited)); }
    public static Star3D.Object ObjectField(Rect position, string label, Star3D.Object obj, Type objType, Star3D.Object targetBeingEdited) { return A(position, () => EditorGUILayout.ObjectField(label, obj, objType, targetBeingEdited)); }
    public static Star3D.Object ObjectField(Rect position, GUIContent label, Star3D.Object obj, Type objType, Star3D.Object targetBeingEdited) { return A(position, () => EditorGUILayout.ObjectField(label, obj, objType, targetBeingEdited)); }
    public static Star3D.Object ObjectField(Rect position, GUIContent label, Star3D.Object obj, Type objType, bool allowSceneObjects) { return A(position, () => EditorGUILayout.ObjectField(label, obj, objType, allowSceneObjects)); }
    public static Vector2 Vector2Field(Rect position, GUIContent label, Vector2 value) { return A(position, () => EditorGUILayout.Vector2Field(label, value)); }
    public static Vector3 Vector3Field(Rect position, GUIContent label, Vector3 value) { return A(position, () => EditorGUILayout.Vector3Field(label, value)); }
    public static Vector4 Vector4Field(Rect position, string label, Vector4 value) { return A(position, () => EditorGUILayout.Vector4Field(label, value)); }
    public static Vector4 Vector4Field(Rect position, GUIContent label, Vector4 value) { return A(position, () => EditorGUILayout.Vector4Field(label, value)); }
    public static Vector2Int Vector2IntField(Rect position, string label, Vector2Int value) { return A(position, () => EditorGUILayout.Vector2IntField(label, value)); }
    public static Vector2Int Vector2IntField(Rect position, GUIContent label, Vector2Int value) { return A(position, () => EditorGUILayout.Vector2IntField(label, value)); }
    public static Vector3Int Vector3IntField(Rect position, string label, Vector3Int value) { return A(position, () => EditorGUILayout.Vector3IntField(label, value)); }
    public static Vector3Int Vector3IntField(Rect position, GUIContent label, Vector3Int value) { return A(position, () => EditorGUILayout.Vector3IntField(label, value)); }
    public static Rect RectField(Rect position, Rect value) { return A(position, () => EditorGUILayout.RectField(value)); }
    public static Rect RectField(Rect position, string label, Rect value) { return A(position, () => EditorGUILayout.RectField(label, value)); }
    public static Rect RectField(Rect position, GUIContent label, Rect value) { return A(position, () => EditorGUILayout.RectField(label, value)); }
    public static RectInt RectIntField(Rect position, RectInt value) { return A(position, () => EditorGUILayout.RectIntField(value)); }
    public static RectInt RectIntField(Rect position, string label, RectInt value) { return A(position, () => EditorGUILayout.RectIntField(label, value)); }
    public static RectInt RectIntField(Rect position, GUIContent label, RectInt value) { return A(position, () => EditorGUILayout.RectIntField(label, value)); }
    public static Bounds BoundsField(Rect position, Bounds value) { return A(position, () => EditorGUILayout.BoundsField(value)); }
    public static Bounds BoundsField(Rect position, string label, Bounds value) { return A(position, () => EditorGUILayout.BoundsField(label, value)); }
    public static Bounds BoundsField(Rect position, GUIContent label, Bounds value) { return A(position, () => EditorGUILayout.BoundsField(label, value)); }
    public static BoundsInt BoundsIntField(Rect position, BoundsInt value) { return A(position, () => EditorGUILayout.BoundsIntField(value)); }
    public static BoundsInt BoundsIntField(Rect position, string label, BoundsInt value) { return A(position, () => EditorGUILayout.BoundsIntField(label, value)); }
    public static BoundsInt BoundsIntField(Rect position, GUIContent label, BoundsInt value) { return A(position, () => EditorGUILayout.BoundsIntField(label, value)); }
    public static Color ColorField(Rect position, GUIContent label, Color value) { return A(position, () => EditorGUILayout.ColorField(label, value)); }
    public static Color ColorField(Rect position, GUIContent label, Color value, bool showEyedropper, bool showAlpha, bool hdr) { return A(position, () => EditorGUILayout.ColorField(label, value, showEyedropper, showAlpha, hdr)); }
    public static AnimationCurve CurveField(Rect position, AnimationCurve value) { return A(position, () => EditorGUILayout.CurveField(value)); }
    public static AnimationCurve CurveField(Rect position, GUIContent label, AnimationCurve value) { return A(position, () => EditorGUILayout.CurveField(label, value)); }
    public static AnimationCurve CurveField(Rect position, AnimationCurve value, Color color, Rect ranges) { return A(position, () => EditorGUILayout.CurveField(value, color, ranges)); }
    public static AnimationCurve CurveField(Rect position, string label, AnimationCurve value, Color color, Rect ranges) { return A(position, () => EditorGUILayout.CurveField(label, value, color, ranges)); }
    public static AnimationCurve CurveField(Rect position, GUIContent label, AnimationCurve value, Color color, Rect ranges) { return A(position, () => EditorGUILayout.CurveField(label, value, color, ranges)); }
    public static void CurveField(Rect position, SerializedProperty property, Color color, Rect ranges) { A(position, () => { EditorGUILayout.CurveField(property, color, ranges); return 0; }); }
    public static void CurveField(Rect position, SerializedProperty property, Color color, Rect ranges, GUIContent label) { A(position, () => { EditorGUILayout.CurveField(property, color, ranges, label); return 0; }); }
    public static bool ToggleLeft(Rect position, string label, bool value, GUIStyle labelStyle) { return A(position, () => EditorGUILayout.ToggleLeft(label, value, labelStyle)); }
    public static bool ToggleLeft(Rect position, GUIContent label, bool value) { return A(position, () => EditorGUILayout.ToggleLeft(label, value)); }
    public static bool ToggleLeft(Rect position, GUIContent label, bool value, GUIStyle labelStyle) { return A(position, () => EditorGUILayout.ToggleLeft(label, value, labelStyle)); }
    public static string TextField(Rect position, string text, GUIStyle style) { return A(position, () => EditorGUILayout.TextField(text, style)); }
    public static string TextField(Rect position, string label, string text, GUIStyle style) { return A(position, () => EditorGUILayout.TextField(label, text, style)); }
    public static string TextField(Rect position, GUIContent label, string text) { return A(position, () => EditorGUILayout.TextField(label, text)); }
    public static string TextField(Rect position, GUIContent label, string text, GUIStyle style) { return A(position, () => EditorGUILayout.TextField(label, text, style)); }
    public static string DelayedTextField(Rect position, string text) { return A(position, () => EditorGUILayout.DelayedTextField(text)); }
    public static string DelayedTextField(Rect position, string text, GUIStyle style) { return A(position, () => EditorGUILayout.DelayedTextField(text, style)); }
    public static string DelayedTextField(Rect position, string label, string text) { return A(position, () => EditorGUILayout.DelayedTextField(label, text)); }
    public static string DelayedTextField(Rect position, string label, string text, GUIStyle style) { return A(position, () => EditorGUILayout.DelayedTextField(label, text, style)); }
    public static string DelayedTextField(Rect position, GUIContent label, string text) { return A(position, () => EditorGUILayout.DelayedTextField(label, text)); }
    public static string DelayedTextField(Rect position, GUIContent label, string text, GUIStyle style) { return A(position, () => EditorGUILayout.DelayedTextField(label, text, style)); }
    public static void DelayedTextField(Rect position, SerializedProperty property) { A(position, () => { EditorGUILayout.DelayedTextField(property); return 0; }); }
    public static void DelayedTextField(Rect position, SerializedProperty property, GUIContent label) { A(position, () => { EditorGUILayout.DelayedTextField(property, label); return 0; }); }
    public static string DelayedTextField(Rect position, GUIContent label, int controlId, string text) { return A(position, () => EditorGUILayout.DelayedTextField(label, text)); }
    public static string DelayedTextField(Rect position, GUIContent label, int controlId, string text, GUIStyle style) { return A(position, () => EditorGUILayout.DelayedTextField(label, text, style)); }
    public static string TextArea(Rect position, string text, GUIStyle style) { return A(position, () => EditorGUILayout.TextArea(text, style)); }
    public static string PasswordField(Rect position, string password) { return A(position, () => EditorGUILayout.PasswordField(password)); }
    public static string PasswordField(Rect position, string password, GUIStyle style) { return A(position, () => EditorGUILayout.PasswordField(password, style)); }
    public static string PasswordField(Rect position, string label, string password) { return A(position, () => EditorGUILayout.PasswordField(label, password)); }
    public static string PasswordField(Rect position, string label, string password, GUIStyle style) { return A(position, () => EditorGUILayout.PasswordField(label, password, style)); }
    public static string PasswordField(Rect position, GUIContent label, string password) { return A(position, () => EditorGUILayout.PasswordField(label, password)); }
    public static string PasswordField(Rect position, GUIContent label, string password, GUIStyle style) { return A(position, () => EditorGUILayout.PasswordField(label, password, style)); }
    public static float FloatField(Rect position, float value, GUIStyle style) { return A(position, () => EditorGUILayout.FloatField(value, style)); }
    public static float FloatField(Rect position, string label, float value, GUIStyle style) { return A(position, () => EditorGUILayout.FloatField(label, value, style)); }
    public static float FloatField(Rect position, GUIContent label, float value, GUIStyle style) { return A(position, () => EditorGUILayout.FloatField(label, value, style)); }
    public static float DelayedFloatField(Rect position, float value) { return A(position, () => EditorGUILayout.DelayedFloatField(value)); }
    public static float DelayedFloatField(Rect position, float value, GUIStyle style) { return A(position, () => EditorGUILayout.DelayedFloatField(value, style)); }
    public static float DelayedFloatField(Rect position, string label, float value) { return A(position, () => EditorGUILayout.DelayedFloatField(label, value)); }
    public static float DelayedFloatField(Rect position, string label, float value, GUIStyle style) { return A(position, () => EditorGUILayout.DelayedFloatField(label, value, style)); }
    public static float DelayedFloatField(Rect position, GUIContent label, float value) { return A(position, () => EditorGUILayout.DelayedFloatField(label, value)); }
    public static float DelayedFloatField(Rect position, GUIContent label, float value, GUIStyle style) { return A(position, () => EditorGUILayout.DelayedFloatField(label, value, style)); }
    public static void DelayedFloatField(Rect position, SerializedProperty property) { A(position, () => { EditorGUILayout.DelayedFloatField(property); return 0; }); }
    public static void DelayedFloatField(Rect position, SerializedProperty property, GUIContent label) { A(position, () => { EditorGUILayout.DelayedFloatField(property, label); return 0; }); }
    public static double DoubleField(Rect position, double value) { return A(position, () => EditorGUILayout.DoubleField(value)); }
    public static double DoubleField(Rect position, double value, GUIStyle style) { return A(position, () => EditorGUILayout.DoubleField(value, style)); }
    public static double DoubleField(Rect position, string label, double value) { return A(position, () => EditorGUILayout.DoubleField(label, value)); }
    public static double DoubleField(Rect position, string label, double value, GUIStyle style) { return A(position, () => EditorGUILayout.DoubleField(label, value, style)); }
    public static double DoubleField(Rect position, GUIContent label, double value) { return A(position, () => EditorGUILayout.DoubleField(label, value)); }
    public static double DoubleField(Rect position, GUIContent label, double value, GUIStyle style) { return A(position, () => EditorGUILayout.DoubleField(label, value, style)); }
    public static double DelayedDoubleField(Rect position, double value) { return A(position, () => EditorGUILayout.DelayedDoubleField(value)); }
    public static double DelayedDoubleField(Rect position, double value, GUIStyle style) { return A(position, () => EditorGUILayout.DelayedDoubleField(value, style)); }
    public static double DelayedDoubleField(Rect position, string label, double value) { return A(position, () => EditorGUILayout.DelayedDoubleField(label, value)); }
    public static double DelayedDoubleField(Rect position, string label, double value, GUIStyle style) { return A(position, () => EditorGUILayout.DelayedDoubleField(label, value, style)); }
    public static double DelayedDoubleField(Rect position, GUIContent label, double value) { return A(position, () => EditorGUILayout.DelayedDoubleField(label, value)); }
    public static double DelayedDoubleField(Rect position, GUIContent label, double value, GUIStyle style) { return A(position, () => EditorGUILayout.DelayedDoubleField(label, value, style)); }
    public static int IntField(Rect position, int value, GUIStyle style) { return A(position, () => EditorGUILayout.IntField(value, style)); }
    public static int IntField(Rect position, string label, int value, GUIStyle style) { return A(position, () => EditorGUILayout.IntField(label, value, style)); }
    public static int IntField(Rect position, GUIContent label, int value) { return A(position, () => EditorGUILayout.IntField(label, value)); }
    public static int IntField(Rect position, GUIContent label, int value, GUIStyle style) { return A(position, () => EditorGUILayout.IntField(label, value, style)); }
    public static int DelayedIntField(Rect position, int value) { return A(position, () => EditorGUILayout.DelayedIntField(value)); }
    public static int DelayedIntField(Rect position, int value, GUIStyle style) { return A(position, () => EditorGUILayout.DelayedIntField(value, style)); }
    public static int DelayedIntField(Rect position, string label, int value) { return A(position, () => EditorGUILayout.DelayedIntField(label, value)); }
    public static int DelayedIntField(Rect position, string label, int value, GUIStyle style) { return A(position, () => EditorGUILayout.DelayedIntField(label, value, style)); }
    public static int DelayedIntField(Rect position, GUIContent label, int value) { return A(position, () => EditorGUILayout.DelayedIntField(label, value)); }
    public static int DelayedIntField(Rect position, GUIContent label, int value, GUIStyle style) { return A(position, () => EditorGUILayout.DelayedIntField(label, value, style)); }
    public static void DelayedIntField(Rect position, SerializedProperty property) { A(position, () => { EditorGUILayout.DelayedIntField(property); return 0; }); }
    public static void DelayedIntField(Rect position, SerializedProperty property, GUIContent label) { A(position, () => { EditorGUILayout.DelayedIntField(property, label); return 0; }); }
    public static long LongField(Rect position, long value) { return A(position, () => EditorGUILayout.LongField(value)); }
    public static long LongField(Rect position, long value, GUIStyle style) { return A(position, () => EditorGUILayout.LongField(value, style)); }
    public static long LongField(Rect position, string label, long value) { return A(position, () => EditorGUILayout.LongField(label, value)); }
    public static long LongField(Rect position, string label, long value, GUIStyle style) { return A(position, () => EditorGUILayout.LongField(label, value, style)); }
    public static long LongField(Rect position, GUIContent label, long value) { return A(position, () => EditorGUILayout.LongField(label, value)); }
    public static long LongField(Rect position, GUIContent label, long value, GUIStyle style) { return A(position, () => EditorGUILayout.LongField(label, value, style)); }
    public static int Popup(Rect position, int selectedIndex, string[] displayedOptions, GUIStyle style) { return A(position, () => EditorGUILayout.Popup(selectedIndex, displayedOptions, style)); }
    public static int Popup(Rect position, int selectedIndex, GUIContent[] displayedOptions) { return A(position, () => EditorGUILayout.Popup(selectedIndex, displayedOptions)); }
    public static int Popup(Rect position, int selectedIndex, GUIContent[] displayedOptions, GUIStyle style) { return A(position, () => EditorGUILayout.Popup(selectedIndex, displayedOptions, style)); }
    public static int Popup(Rect position, string label, int selectedIndex, string[] displayedOptions, GUIStyle style) { return A(position, () => EditorGUILayout.Popup(label, selectedIndex, displayedOptions, style)); }
    public static int Popup(Rect position, GUIContent label, int selectedIndex, GUIContent[] displayedOptions) { return A(position, () => EditorGUILayout.Popup(label, selectedIndex, displayedOptions)); }
    public static int Popup(Rect position, GUIContent label, int selectedIndex, GUIContent[] displayedOptions, GUIStyle style) { return A(position, () => EditorGUILayout.Popup(label, selectedIndex, displayedOptions, style)); }
    public static Enum EnumPopup(Rect position, Enum selected, GUIStyle style) { return A(position, () => EditorGUILayout.EnumPopup(selected, style)); }
    public static Enum EnumPopup(Rect position, string label, Enum selected, GUIStyle style) { return A(position, () => EditorGUILayout.EnumPopup(label, selected, style)); }
    public static Enum EnumPopup(Rect position, GUIContent label, Enum selected) { return A(position, () => EditorGUILayout.EnumPopup(label, selected)); }
    public static Enum EnumPopup(Rect position, GUIContent label, Enum selected, GUIStyle style) { return A(position, () => EditorGUILayout.EnumPopup(label, selected, style)); }
    public static Enum EnumPopup(Rect position, GUIContent label, Enum selected, Func<Enum, bool> checkEnabled, bool includeObsolete = default, GUIStyle style = default) { return A(position, () => EditorGUILayout.EnumPopup(label, selected, checkEnabled, includeObsolete, style)); }
    public static int IntPopup(Rect position, int selectedValue, string[] displayedOptions, int[] optionValues) { return A(position, () => EditorGUILayout.IntPopup(selectedValue, displayedOptions, optionValues)); }
    public static int IntPopup(Rect position, int selectedValue, string[] displayedOptions, int[] optionValues, GUIStyle style) { return A(position, () => EditorGUILayout.IntPopup(selectedValue, displayedOptions, optionValues, style)); }
    public static int IntPopup(Rect position, int selectedValue, GUIContent[] displayedOptions, int[] optionValues) { return A(position, () => EditorGUILayout.IntPopup(selectedValue, displayedOptions, optionValues)); }
    public static int IntPopup(Rect position, int selectedValue, GUIContent[] displayedOptions, int[] optionValues, GUIStyle style) { return A(position, () => EditorGUILayout.IntPopup(selectedValue, displayedOptions, optionValues, style)); }
    public static int IntPopup(Rect position, GUIContent label, int selectedValue, GUIContent[] displayedOptions, int[] optionValues) { return A(position, () => EditorGUILayout.IntPopup(label, selectedValue, displayedOptions, optionValues)); }
    public static int IntPopup(Rect position, GUIContent label, int selectedValue, GUIContent[] displayedOptions, int[] optionValues, GUIStyle style) { return A(position, () => EditorGUILayout.IntPopup(label, selectedValue, displayedOptions, optionValues, style)); }
    public static void IntPopup(Rect position, SerializedProperty property, GUIContent[] displayedOptions, int[] optionValues) { A(position, () => { EditorGUILayout.IntPopup(property, displayedOptions, optionValues); return 0; }); }
    public static void IntPopup(Rect position, SerializedProperty property, GUIContent[] displayedOptions, int[] optionValues, GUIContent label) { A(position, () => { EditorGUILayout.IntPopup(property, displayedOptions, optionValues, label); return 0; }); }
    public static int IntPopup(Rect position, string label, int selectedValue, string[] displayedOptions, int[] optionValues) { return A(position, () => EditorGUILayout.IntPopup(label, selectedValue, displayedOptions, optionValues)); }
    public static int IntPopup(Rect position, string label, int selectedValue, string[] displayedOptions, int[] optionValues, GUIStyle style) { return A(position, () => EditorGUILayout.IntPopup(label, selectedValue, displayedOptions, optionValues, style)); }
    public static string TagField(Rect position, string tag, GUIStyle style) { return A(position, () => EditorGUILayout.TagField(tag, style)); }
    public static string TagField(Rect position, string label, string tag) { return A(position, () => EditorGUILayout.TagField(label, tag)); }
    public static string TagField(Rect position, string label, string tag, GUIStyle style) { return A(position, () => EditorGUILayout.TagField(label, tag, style)); }
    public static string TagField(Rect position, GUIContent label, string tag, GUIStyle style) { return A(position, () => EditorGUILayout.TagField(label, tag, style)); }
    public static int LayerField(Rect position, int layer) { return A(position, () => EditorGUILayout.LayerField(layer)); }
    public static int LayerField(Rect position, int layer, GUIStyle style) { return A(position, () => EditorGUILayout.LayerField(layer, style)); }
    public static int LayerField(Rect position, string label, int layer, GUIStyle style) { return A(position, () => EditorGUILayout.LayerField(label, layer, style)); }
    public static int LayerField(Rect position, GUIContent label, int layer) { return A(position, () => EditorGUILayout.LayerField(label, layer)); }
    public static int LayerField(Rect position, GUIContent label, int layer, GUIStyle style) { return A(position, () => EditorGUILayout.LayerField(label, layer, style)); }
    public static int MaskField(Rect position, GUIContent label, int mask, string[] displayedOptions) { return A(position, () => EditorGUILayout.MaskField(label, mask, displayedOptions)); }
    public static int MaskField(Rect position, GUIContent label, int mask, string[] displayedOptions, GUIStyle style) { return A(position, () => EditorGUILayout.MaskField(label, mask, displayedOptions, style)); }
    public static int MaskField(Rect position, string label, int mask, string[] displayedOptions) { return A(position, () => EditorGUILayout.MaskField(label, mask, displayedOptions)); }
    public static int MaskField(Rect position, string label, int mask, string[] displayedOptions, GUIStyle style) { return A(position, () => EditorGUILayout.MaskField(label, mask, displayedOptions, style)); }
    public static int MaskField(Rect position, int mask, string[] displayedOptions) { return A(position, () => EditorGUILayout.MaskField(mask, displayedOptions)); }
    public static int MaskField(Rect position, int mask, string[] displayedOptions, GUIStyle style) { return A(position, () => EditorGUILayout.MaskField(mask, displayedOptions, style)); }
    public static Gradient GradientField(Rect position, Gradient gradient) { return A(position, () => EditorGUILayout.GradientField(gradient)); }
    public static Gradient GradientField(Rect position, string label, Gradient gradient) { return A(position, () => EditorGUILayout.GradientField(label, gradient)); }
    public static Gradient GradientField(Rect position, GUIContent label, Gradient gradient) { return A(position, () => EditorGUILayout.GradientField(label, gradient)); }
    public static Gradient GradientField(Rect position, GUIContent label, Gradient gradient, bool hdr) { return A(position, () => EditorGUILayout.GradientField(label, gradient, hdr)); }
    public static Gradient GradientField(Rect position, GUIContent label, Gradient gradient, bool hdr, ColorSpace colorSpace) { return A(position, () => EditorGUILayout.GradientField(label, gradient, hdr)); }
    public static void FocusTextInControl(string name) => GUI.FocusControl(name);
    public static bool actionKey => Event.current?.control == true;
    public static void DropShadowLabel(Rect position, GUIContent content) => DropShadowLabel(position, content.text); public static void DropShadowLabel(Rect position, string text, GUIStyle style) => LabelField(position, text, style); public static void DropShadowLabel(Rect position, GUIContent content, GUIStyle style) => LabelField(position, content.text, style);
    public static void LabelField(Rect position, GUIContent label, GUIStyle style) => LabelField(position, label.text, style); public static void LabelField(Rect position, string label, string label2, GUIStyle style) => LabelField(PrefixLabel(position, new GUIContent(label)), label2, style); public static void LabelField(Rect position, GUIContent label, GUIContent label2) => LabelField(position, label.text, label2.text); public static void LabelField(Rect position, GUIContent label, GUIContent label2, GUIStyle style) => LabelField(position, label.text, label2.text, style);
    public static bool LinkButton(Rect position, string label) => A(position, () => EditorGUILayout.LinkButton(label)); public static bool LinkButton(Rect position, GUIContent label) => LinkButton(position, label.text);
    public static bool DropdownButton(Rect position, GUIContent content, FocusType focusType) => A(position, () => EditorGUILayout.DropdownButton(content, focusType)); public static bool DropdownButton(Rect position, GUIContent content, FocusType focusType, GUIStyle style) => DropdownButton(position, content, focusType);
    public static void SelectableLabel(Rect position, string text) => LabelField(position, text); public static void SelectableLabel(Rect position, string text, GUIStyle style) => LabelField(position, text, style);
    public static bool Foldout(Rect position, bool foldout, string content, GUIStyle style) => Foldout(position, foldout, content); public static bool Foldout(Rect position, bool foldout, string content, bool toggleOnLabelClick, GUIStyle style) => Foldout(position, foldout, content); public static bool Foldout(Rect position, bool foldout, GUIContent content, GUIStyle style) => Foldout(position, foldout, content); public static bool Foldout(Rect position, bool foldout, GUIContent content, bool toggleOnLabelClick, GUIStyle style) => Foldout(position, foldout, content);
    public static bool BeginFoldoutHeaderGroup(Rect position, bool foldout, string content, GUIStyle style = null, Action<Rect> menuAction = null, GUIStyle menuIcon = null) { var r = position; if (menuAction != null) { r.width -= 34; if (GUI.Button(new Rect(r.xMax + 2, r.y, 32, r.height), "\u22ee")) menuAction(position); } return Foldout(r, foldout, content); } public static bool BeginFoldoutHeaderGroup(Rect position, bool foldout, GUIContent content, GUIStyle style = null, Action<Rect> menuAction = null, GUIStyle menuIcon = null) => BeginFoldoutHeaderGroup(position, foldout, content.text, style, menuAction, menuIcon); public static void EndFoldoutHeaderGroup() { }
    public static Rect PrefixLabel(Rect totalPosition, GUIContent label, GUIStyle style) { LabelField(new Rect(totalPosition.x, totalPosition.y, EditorGUIUtility.labelWidth, totalPosition.height), label, style); totalPosition.xMin += EditorGUIUtility.labelWidth; return totalPosition; } public static Rect PrefixLabel(Rect totalPosition, int id, GUIContent label, GUIStyle style) => PrefixLabel(totalPosition, label, style);
    public static void HandlePrefixLabel(Rect totalPosition, Rect labelPosition, GUIContent label, int id = 0) => LabelField(labelPosition, label); public static void HandlePrefixLabel(Rect totalPosition, Rect labelPosition, GUIContent label, int id, GUIStyle style) => LabelField(labelPosition, label, style);
    public static bool InspectorTitlebar(Rect position, bool foldout, Object targetObj, bool expandable) => A(position, () => EditorGUILayout.InspectorTitlebar(foldout, targetObj, expandable)); public static bool InspectorTitlebar(Rect position, bool foldout, Object[] targetObjs, bool expandable) => InspectorTitlebar(position, foldout, targetObjs[0], expandable); public static void InspectorTitlebar(Rect position, Object[] targetObjs) => InspectorTitlebar(position, true, targetObjs[0], false); public static bool InspectorTitlebar(Rect position, bool foldout, Editor editor) => InspectorTitlebar(position, foldout, editor.target, true);
    public static float GetPropertyHeight(SerializedPropertyType type, GUIContent label) => type switch { SerializedPropertyType.Rect or SerializedPropertyType.Bounds or SerializedPropertyType.RectInt or SerializedPropertyType.BoundsInt => 58, _ => 18 }; public static bool CanCacheInspectorGUI(SerializedProperty property) => false;
    /// Several numbers side by side, each with its own short name.
    static void Many(Rect r, GUIContent[] names, int n, Action<Rect, int> field) { float w = (r.width - (n - 1) * 4) / n; for (int i = 0; i < n; i++) { var c = new Rect(r.x + i * (w + 4), r.y, w, r.height); float t = names != null && i < names.Length ? Mathf.Min(w * .4f, 8 + names[i].text.Length * 8) : 0; if (t > 0) LabelField(new Rect(c.x, c.y, t, c.height), names[i]); field(new Rect(c.x + t, c.y, w - t, c.height), i); } }
    public static void MultiFloatField(Rect position, GUIContent label, GUIContent[] subLabels, float[] values) => MultiFloatField(PrefixLabel(position, label), subLabels, values); public static void MultiFloatField(Rect position, GUIContent[] subLabels, float[] values) => Many(position, subLabels, values.Length, (r, i) => values[i] = FloatField(r, values[i])); public static void MultiIntField(Rect position, GUIContent[] subLabels, int[] values) => Many(position, subLabels, values.Length, (r, i) => values[i] = IntField(r, values[i]));
    public static void MultiPropertyField(Rect position, GUIContent[] subLabels, SerializedProperty valuesIterator, GUIContent label) => MultiPropertyField(PrefixLabel(position, label), subLabels, valuesIterator); public static void MultiPropertyField(Rect position, GUIContent[] subLabels, SerializedProperty valuesIterator) { var p = valuesIterator.Copy(); Many(position, subLabels, subLabels.Length, (r, i) => { if (i > 0 && !p.NextVisible(false)) return; PropertyField(r, p.Copy(), GUIContent.none); }); }
    /// Shows only how opaque a picture is.
    public static void DrawTextureAlpha(Rect position, Texture image, ScaleMode scaleMode = ScaleMode.StretchToFill, float imageAspect = 0, float mipLevel = -1) => DrawPreviewTexture(position, Part(image, true)); static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Texture, Texture2D> parts = new(); static Texture Part(Texture t, bool alpha) { if (t is not Texture2D p || !p.isReadable) return t; return parts.GetValue(t, _ => { var c = p.GetPixels32(); for (int i = 0; i < c.Length; i++) c[i] = new Color32(c[i].a, c[i].a, c[i].a, 255); var o = new Texture2D(p.width, p.height); o.SetPixels32(c); o.Apply(); return o; }); }
    public static void DrawTextureTransparent(Rect position, Texture image, ScaleMode scaleMode, float imageAspect = 0, float mipLevel = -1, ColorWriteMask colorWriteMask = ColorWriteMask.All, float exposure = 0) { if (GuiPaint.pen != null) { for (int y = 0; y * 8 < position.height; y++) for (int x = 0; x * 8 < position.width; x++) DrawRect(new Rect(position.x + x * 8, position.y + y * 8, Mathf.Min(8, position.width - x * 8), Mathf.Min(8, position.height - y * 8)), (x + y) % 2 == 0 ? new Color(.35f, .35f, .35f) : new Color(.5f, .5f, .5f)); GUI.DrawTexture(position, image, scaleMode, true, imageAspect); } else DrawPreviewTexture(position, image); }
    public static void DrawPreviewTexture(Rect position, Texture image, Material mat, ScaleMode scaleMode = ScaleMode.StretchToFill, float imageAspect = 0, float mipLevel = -1, ColorWriteMask colorWriteMask = ColorWriteMask.All, float exposure = 0) { if (mat == null) { if (GuiPaint.pen != null) GUI.DrawTexture(position, image, scaleMode, false, imageAspect); else DrawPreviewTexture(position, image); return; } var t = RenderTexture.GetTemporary(Mathf.Max(1, (int)position.width), Mathf.Max(1, (int)position.height)); Graphics.Blit(image, t, mat); if (GuiPaint.pen != null) GUI.DrawTexture(position, t, scaleMode, false, imageAspect); else DrawPreviewTexture(position, t); RenderTexture.ReleaseTemporary(t); }
    public class PropertyScope : GUI.Scope { public GUIContent content { get; } public PropertyScope(Rect totalPosition, GUIContent label, SerializedProperty property) : base(EndProperty) => content = BeginProperty(totalPosition, label, property); }
}
public static partial class EditorStyles {
    /// A style by the name that Unity's own windows use for it.
    internal static GUIStyle Named(string n) => (n ?? "").Replace(" ", "").ToLowerInvariant() switch {
        "toolbar" or "apptoolbar" or "pretoolbar" or "pretoolbar2" or "contenttoolbar" or "toolbarbottom" => toolbar, "toolbarbutton" or "toolbarbuttonleft" or "toolbarbuttonright" or "toolbarbuttonflat" or "tetoolbarbutton" or "prebutton" or "prebutton2" or "apptoolbarbuttonleft" or "apptoolbarbuttonmid" or "apptoolbarbuttonright" or "apptab" => toolbarButton, "toolbardropdown" or "toolbarpopup" or "toolbardropdownleft" or "toolbardropdownright" or "toolbardropdowntoggle" or "predropdown" or "toolbarcreateaddnewdropdown" => toolbarDropDown,
        "toolbartextfield" or "toolbarseachtextfield" or "toolbarsearchtextfield" or "toolbarseachtextfieldpopup" or "toolbarsearchtextfieldpopup" or "searchtextfield" => toolbarSearchField, "toolbarseachcancelbutton" or "toolbarsearchcancelbutton" or "searchcancelbutton" or "toolbarseachcancelbuttonempty" or "toolbarsearchcancelbuttonempty" or "searchcancelbuttonempty" or "winbtnclose" => bare_ ??= Bare(),
        "iconbutton" or "invisiblebutton" or "rlfooterbutton" or "olplus" or "olminus" or "optionsbuttonstyle" or "paneoptions" => bare_ ??= Bare(), "helpbox" or "cnbox" or "groupbox" or "wizardbox" or "olbox" or "framebox" or "progressbarback" or "rlbackground" or "rlheader" or "tooltip" or "notificationbackground" or "prebackground" or "gameviewbackground" or "contentbackground" or "inbigtitle" or "inbigtitleinner" or "shurikenmodulebg" or "shurikeneffectbg" or "scrollviewalt" or "elevationbackground" => helpBox,
        "boldlabel" or "prelabel" or "intitle" or "intitletext" or "oltitle" or "acboldheader" or "shurikenmoduletitle" or "dockarea" or "dragtab" or "dragtabdropwindow" or "headerlabel" or "wordwrappedboldlabel" or "ltitle" => boldLabel, "largelabel" or "inbigtitlepost" or "amheaderstyle" or "largeboldlabel" => largeLabel, "minilabel" or "minilabelbutton" or "cncountbadge" or "badge" or "progressbartext" or "assetlabel" => miniLabel, "miniboldlabel" or "shurikenlabel" => miniBoldLabel, "centeredgreyminilabel" => centeredGreyMiniLabel, "wordwrappedlabel" => wordWrappedLabel, "wordwrappedminilabel" => wordWrappedMiniLabel, "controllabel" or "ollabel" or "prlabel" or "tvline" or "inlabel" or "cnentrybackeven" or "cnentrybackodd" or "cnentryinfo" or "rlelement" => label,
        "minibutton" or "largebutton" or "acbutton" or "dropdownbutton" or "command" or "largebuttonmid" or "minitoolbarbutton" => miniButton, "minibuttonleft" or "buttonleft" or "largebuttonleft" or "commandleft" => miniButtonLeft, "minibuttonmid" or "buttonmid" or "commandmid" => miniButtonMid, "minibuttonright" or "buttonright" or "largebuttonright" or "commandright" => miniButtonRight, "minipopup" or "popup" or "dropdown" or "minipulldown" or "shurikenpopup" or "layermaskfield" => popup, "foldout" or "infoldout" or "infoldouttitle" or "foldoutpredrop" => foldout, "foldoutheader" => foldoutHeader, "objectfield" or "objectfieldthumb" or "objectfieldminithumb" or "objectfieldthumbnail" or "colorfield" or "numberfield" or "minitextfield" or "shurikenvalue" => textField, "linklabel" => linkLabel, "toggle" or "oltoggle" or "radio" or "shurikentoggle" or "shurikencheckmark" => toggle, "inspectordefaultmargins" => inspectorDefaultMargins,
        _ => null };
    static GUIStyle bare_; static GUIStyle Bare() { var s = new GUIStyle(label) { name = "iconButton", alignment = TextAnchor.MiddleCenter }; s.hover.back = new Color(1, 1, 1, .08f); s.active.back = new Color(1, 1, 1, .16f); return s; }
    static GUIStyle White(GUIStyle s) => new(s) { normal = { textColor = Color.white } };
    static GUIStyle whiteLabel_; public static GUIStyle whiteLabel => whiteLabel_ ??= White(label); static GUIStyle whiteMiniLabel_; public static GUIStyle whiteMiniLabel => whiteMiniLabel_ ??= White(miniLabel); static GUIStyle whiteLargeLabel_; public static GUIStyle whiteLargeLabel => whiteLargeLabel_ ??= White(largeLabel); static GUIStyle whiteBoldLabel_; public static GUIStyle whiteBoldLabel => whiteBoldLabel_ ??= White(boldLabel);
    public static GUIStyle radioButton => toggle; static GUIStyle toggle_; public static GUIStyle toggle => toggle_ ??= S("toggle"); public static GUIStyle miniPullDown => popup; public static GUIStyle miniTextField => textField; public static GUIStyle numberField => textField; public static GUIStyle objectField => textField; public static GUIStyle objectFieldThumb => textField; public static GUIStyle objectFieldMiniThumb => textField; public static GUIStyle colorField => textField; public static GUIStyle layerMaskField => popup; public static GUIStyle foldoutPreDrop => foldout; public static GUIStyle foldoutHeaderIcon => miniButton; public static GUIStyle toggleGroup => boldLabel; public static GUIStyle toolbarPopup => toolbarDropDown; public static GUIStyle toolbarTextField => textField; public static GUIStyle toolbarSearchField => textField; public static GUIStyle inspectorFullWidthMargins => inspectorDefaultMargins; public static GUIStyle selectionRect => helpBox; public static GUIStyle iconButton => miniButton;
    public static Font standardFont => label.font; public static Font boldFont => boldLabel.font; public static Font miniFont => miniLabel.font; public static Font miniBoldFont => miniBoldLabel.font;
}
}
