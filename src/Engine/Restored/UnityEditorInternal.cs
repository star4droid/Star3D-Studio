using System.Collections.ObjectModel; using System.Linq; using Object = Star3D.Object;
using Star3D;
using System;
using System.Collections;
using UnityEditor;

namespace UnityEditorInternal;

public class ReorderableList
{
    public delegate void HeaderCallbackDelegate(Rect rect); public delegate void FooterCallbackDelegate(Rect rect); public delegate void ElementCallbackDelegate(Rect rect, int index, bool isActive, bool isFocused); public delegate float ElementHeightCallbackDelegate(int index); public delegate void DrawNoneElementCallback(Rect rect);
    public delegate void ReorderCallbackDelegateWithDetails(ReorderableList list, int oldActiveElement, int newActiveElement); public delegate void ReorderCallbackDelegate(ReorderableList list); public delegate void SelectCallbackDelegate(ReorderableList list); public delegate void AddCallbackDelegate(ReorderableList list); public delegate void AddDropdownCallbackDelegate(Rect buttonRect, ReorderableList list); public delegate void RemoveCallbackDelegate(ReorderableList list); public delegate void ChangedCallbackDelegate(ReorderableList list); public delegate bool CanRemoveCallbackDelegate(ReorderableList list); public delegate bool CanAddCallbackDelegate(ReorderableList list); public delegate void DragCallbackDelegate(ReorderableList list);

    public HeaderCallbackDelegate drawHeaderCallback; public FooterCallbackDelegate drawFooterCallback; public ElementCallbackDelegate drawElementCallback, drawElementBackgroundCallback; public DrawNoneElementCallback drawNoneElementCallback; public ElementHeightCallbackDelegate elementHeightCallback;
    public ReorderCallbackDelegateWithDetails onReorderCallbackWithDetails; public ReorderCallbackDelegate onReorderCallback; public SelectCallbackDelegate onSelectCallback, onMouseUpCallback; public AddCallbackDelegate onAddCallback; public AddDropdownCallbackDelegate onAddDropdownCallback; public RemoveCallbackDelegate onRemoveCallback; public DragCallbackDelegate onMouseDragCallback; public CanRemoveCallbackDelegate onCanRemoveCallback; public CanAddCallbackDelegate onCanAddCallback; public ChangedCallbackDelegate onChangedCallback;

    public float elementHeight = 34f, headerHeight = 28f, footerHeight = 30f; public bool displayAdd, displayRemove, showDefaultBackground = true;
    public bool draggable { get; set; } public bool multiSelect { get; set; } public bool displayHeader { get; }
    Type et; int at = -1; readonly HashSet<int> more = new(); int drag = -1, over; float grab;

    public class Defaults { public const int padding = 6, dragHandleWidth = 20; public GUIStyle headerBackground => EditorStyles.toolbar; public GUIStyle boxBackground => EditorStyles.helpBox; public GUIContent iconToolbarPlus = new("+"), iconToolbarPlusMore = new("+ \u25be"), iconToolbarMinus = new("\u2212"); public GUIStyle preButton => EditorStyles.miniButton; public GUIStyle draggingHandle => EditorStyles.miniLabel; public GUIStyle footerBackground => EditorStyles.toolbar; public GUIStyle elementBackground => EditorStyles.helpBox;
        public void DrawHeader(Rect headerRect, SerializedObject serializedObject, SerializedProperty element, IList elementList) => EditorGUI.LabelField(headerRect, element?.displayName ?? "List", EditorStyles.boldLabel);
        public void DrawHeaderBackground(Rect headerRect) => EditorGUI.DrawRect(headerRect, new Color(.15f, .17f, .2f));
        public void DrawFooter(Rect rect, ReorderableList list) => list.Foot(rect);
        public void DrawElementBackground(Rect rect, int index, bool selected, bool focused, bool draggable) { if (index >= 0 && selected) EditorGUI.DrawRect(rect, new Color(.14f, .36f, .31f, .8f)); }
        public void DrawElementDraggingHandle(Rect rect, int index, bool selected, bool focused, bool draggable) { if (draggable) for (int i = 0; i < 3; i++) EditorGUI.DrawRect(new Rect(rect.x + 5, rect.center.y - 4 + i * 4, 10, 1.5f), new Color(.6f, .63f, .68f)); }
        public void DrawElement(Rect rect, SerializedProperty element, object listItem, bool selected, bool focused, bool draggable) { if (element != null) EditorGUI.PropertyField(rect, element, true); else EditorGUI.LabelField(rect, listItem?.ToString() ?? "Null"); }
        public void DrawNoneElement(Rect rect, bool draggable) => EditorGUI.LabelField(rect, "List is Empty");
        public void DoAddButton(ReorderableList list) => list.Fresh(null); public void DoAddButton(ReorderableList l, Object value) => l.Fresh(value); public void DoRemoveButton(ReorderableList list) => list.Drop(list.index); }
    public static Defaults defaultBehaviours { get; } = new();

    public SerializedProperty serializedProperty { get; set; } public IList list { get; set; }
    public int count => serializedProperty?.arraySize ?? list?.Count ?? 0;
    public int index { get => at; set { at = value; more.Clear(); if (value >= 0) more.Add(value); } }
    public ReadOnlyCollection<int> selectedIndices => more.Order().ToList().AsReadOnly();
    public void Select(int index, bool append = false) { if (!append) more.Clear(); at = index; more.Add(index); } public void SelectRange(int indexFrom, int indexTo) { more.Clear(); for (int i = Math.Min(indexFrom, indexTo); i <= Math.Max(indexFrom, indexTo); i++) more.Add(i); at = indexTo; } public bool IsSelected(int index) => more.Contains(index); public void Deselect(int index) { more.Remove(index); if (at == index) at = more.Count > 0 ? more.Min() : -1; } public void ClearSelection() => index = -1;
    bool focus; public void GrabKeyboardFocus() => focus = true; public void ReleaseKeyboardFocus() => focus = false; public bool HasKeyboardControl() => focus;

    public ReorderableList(SerializedObject serializedObject, SerializedProperty elements) : this(serializedObject, elements, true, true, true, true) { }
    public ReorderableList(SerializedObject serializedObject, SerializedProperty elements, bool draggable, bool displayHeader, bool displayAddButton, bool displayRemoveButton) { serializedProperty = elements; Set(draggable, displayHeader, displayAddButton, displayRemoveButton); this.displayHeader = displayHeader; }
    public ReorderableList(IList elements, Type elementType) : this(elements, elementType, true, true, true, true) { }
    public ReorderableList(IList elements, Type elementType, bool draggable, bool displayHeader, bool displayAddButton, bool displayRemoveButton) { list = elements; et = elementType; Set(draggable, displayHeader, displayAddButton, displayRemoveButton); this.displayHeader = displayHeader; }
    void Set(bool d, bool h, bool a, bool r) { draggable = d; displayAdd = a; displayRemove = r; }

    float H(int i) => elementHeightCallback?.Invoke(i) ?? (serializedProperty != null && drawElementCallback == null ? Mathf.Max(elementHeight, EditorGUI.GetPropertyHeight(serializedProperty.GetArrayElementAtIndex(i), true)) : elementHeight);
    float All() { float h = 0; for (int i = 0; i < count; i++) h += H(i) + 2; return count == 0 ? elementHeight : h; }
    public float GetHeight() => (displayHeader ? headerHeight : 0) + All() + 8 + (displayAdd || displayRemove ? Mathf.Max(footerHeight, 30) : 4);

    public void DoLayoutList() { if (GuiPaint.pen != null) DoList(GUILayoutUtility.GetRect(60, GetHeight(), GUILayout.ExpandWidth(true))); else Rows(); }
    public void DoList(Rect rect, Rect visibleRect) => DoList(rect);

    /// Draws the list in a place of its own, with handles that drag its rows.
    public void DoList(Rect rect)
    {
        if (GuiPaint.pen == null) { Rows(); return; }
        var d = defaultBehaviours; float y = rect.y;
        if (displayHeader) { var h = new Rect(rect.x, y, rect.width, headerHeight); d.DrawHeaderBackground(h); h.xMin += 6; if (drawHeaderCallback != null) drawHeaderCallback(h); else d.DrawHeader(h, serializedProperty?.serializedObject, serializedProperty, list); y += headerHeight; }
        float body = All() + 8; if (showDefaultBackground) EditorGUI.DrawRect(new Rect(rect.x, y, rect.width, body), new Color(.1f, .115f, .135f)); y += 4; var e = Event.current; int id = GUIUtility.GetControlID(FocusType.Passive); var kind = e.GetTypeForControl(id);
        if (count == 0) { var n = new Rect(rect.x + 8, y, rect.width - 16, elementHeight); if (drawNoneElementCallback != null) drawNoneElementCallback(n); else d.DrawNoneElement(n, draggable); }
        var tops = new float[count + 1]; tops[0] = y; for (int i = 0; i < count; i++) tops[i + 1] = tops[i] + H(i) + 2;
        if (drag >= 0 && drag < count) { float mid = e.mousePosition.y - grab + (tops[drag + 1] - tops[drag]) / 2; over = 0; for (int i = 0; i < count; i++) if (i != drag && mid > (tops[i] + tops[i + 1]) / 2) over++; }
        if (kind == EventType.MouseDown && e.button == 0) for (int i = 0; i < count; i++) { var row = new Rect(rect.x, tops[i], rect.width, tops[i + 1] - tops[i]); if (!row.Contains(e.mousePosition)) continue; bool add = multiSelect && (e.control || e.command); if (add && IsSelected(i)) Deselect(i); else Select(i, add); focus = true; onSelectCallback?.Invoke(this); if (draggable && e.mousePosition.x < rect.x + 26) { drag = over = i; grab = e.mousePosition.y - tops[i]; GUIUtility.hotControl = id; e.Use(); } EditorHost.repaint?.Invoke(); break; }
        else if (kind == EventType.MouseDrag && GUIUtility.hotControl == id) { onMouseDragCallback?.Invoke(this); e.Use(); }
        else if (kind == EventType.MouseUp && GUIUtility.hotControl == id) { GUIUtility.hotControl = 0; int a = drag; drag = -1; if (over != a) { Move(a, over); GUI.changed = true; } onMouseUpCallback?.Invoke(this); e.Use(); EditorHost.repaint?.Invoke(); }
        for (int k = 0, seat = 0; k < count; k++) { int i = k; float top = tops[i]; if (drag >= 0) { if (i == drag) top = e.mousePosition.y - grab; else { float t = y; int put = 0; for (int j = 0; j < i; j++) if (j != drag) { t += tops[j + 1] - tops[j]; put++; } if (put >= over) t += tops[drag + 1] - tops[drag]; top = t; } } seat++; float h = tops[i + 1] - tops[i] - 2; var row = new Rect(rect.x + 2, top, rect.width - 4, h); bool sel = IsSelected(i); if (drawElementBackgroundCallback != null) drawElementBackgroundCallback(row, i, sel, focus); else d.DrawElementBackground(row, i, sel, focus, draggable); d.DrawElementDraggingHandle(row, i, sel, focus, draggable); row.xMin += draggable ? 24 : 6; row.xMax -= 6; if (drawElementCallback != null) drawElementCallback(row, i, sel, focus); else d.DrawElement(row, serializedProperty?.GetArrayElementAtIndex(i), list != null ? list[i] : null, sel, focus, draggable); }
        var f = new Rect(rect.x, tops[count == 0 ? 0 : count] + (count == 0 ? elementHeight : 0) + 6, rect.width, Mathf.Max(footerHeight, 28)); if (drawFooterCallback != null) drawFooterCallback(f); else if (displayAdd || displayRemove) Foot(f);
    }

    bool CanAdd => onCanAddCallback?.Invoke(this) != false; bool CanDrop => at >= 0 && at < count && onCanRemoveCallback?.Invoke(this) != false;
    void Foot(Rect f) { bool was = GUI.enabled; float x = f.xMax - 40; if (displayRemove) { GUI.enabled = was && CanDrop; if (GUI.Button(new Rect(x, f.y, 36, f.height), "\u2212")) Drop(at); x -= 40; } if (displayAdd) { GUI.enabled = was && CanAdd; var b = new Rect(x, f.y, 36, f.height); if (GUI.Button(b, "+")) Add(b); } GUI.enabled = was; }
    void Add(Rect b) { if (onAddDropdownCallback != null) onAddDropdownCallback(b, this); else if (onAddCallback != null) onAddCallback(this); else { Fresh(null); return; } Done(); }
    void Fresh(object value) { if (serializedProperty != null) { serializedProperty.arraySize++; index = serializedProperty.arraySize - 1; if (value is Object o) serializedProperty.GetArrayElementAtIndex(index).objectReferenceValue = o; } else { var x = value ?? (et == typeof(string) ? "" : et != null && (et.IsValueType || et.GetConstructor(Type.EmptyTypes) != null) && !typeof(Object).IsAssignableFrom(et) ? Activator.CreateInstance(et) : null); if (list is Array a) { var n = Array.CreateInstance(a.GetType().GetElementType(), a.Length + 1); a.CopyTo(n, 0); n.SetValue(x, a.Length); list = n; } else list.Add(x); index = list.Count - 1; } Done(); }
    void Drop(int k) { if (k < 0 || k >= count) return; index = k; if (onRemoveCallback != null) onRemoveCallback(this); else { if (serializedProperty != null) serializedProperty.DeleteArrayElementAtIndex(k); else if (list is Array a) { var n = Array.CreateInstance(a.GetType().GetElementType(), a.Length - 1); Array.Copy(a, 0, n, 0, k); Array.Copy(a, k + 1, n, k, a.Length - k - 1); list = n; } else list.RemoveAt(k); index = Math.Min(k, count - 1); } Done(); }

    /// The list as rows of the inspector, with a menu on each of them.
    void Rows()
    {
        EditorGUILayout.BeginVertical("box");
        if (displayHeader) { if (drawHeaderCallback != null) drawHeaderCallback(new Rect(0f, -100f, 320f, 18f)); else EditorGUILayout.LabelField(serializedProperty?.displayName ?? "List", EditorStyles.boldLabel); }
        if (count == 0) { if (drawNoneElementCallback != null) drawNoneElementCallback(new Rect(0f, 0f, 320f, 18f)); else EditorGUILayout.LabelField("List is Empty", EditorStyles.miniLabel); }
        for (int i = 0; i < count; i++)
        {
            int k = i;
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical();
            if (drawElementCallback != null) drawElementCallback(new Rect(0f, i * 1000, 320f, H(i)), i, IsSelected(i), false);
            else if (serializedProperty != null) EditorGUILayout.PropertyField(serializedProperty.GetArrayElementAtIndex(i), true);
            else EditorGUILayout.LabelField(list[i]?.ToString() ?? "");
            GUILayout.EndVertical();
            if (GUILayout.Button("\u22ee", GUILayout.Width(32f)))
            {
                index = k;
                GenericMenu m = new GenericMenu();
                if (draggable && k > 0) m.AddItem(new GUIContent("Move up"), false, () => Move(k, k - 1));
                if (draggable && k < count - 1) m.AddItem(new GUIContent("Move down"), false, () => Move(k, k + 1));
                if (displayRemove) { if (CanDrop) m.AddItem(new GUIContent("Remove"), false, () => Drop(k)); else m.AddDisabledItem(new GUIContent("Remove")); }
                onSelectCallback?.Invoke(this);
                if (m.GetItemCount() > 0) m.ShowAsContext();
            }
            GUILayout.EndHorizontal();
        }
        if (drawFooterCallback != null) drawFooterCallback(new Rect(0f, count * 1000 + 500, 320f, 18f));
        else if (displayAdd) { bool was = GUI.enabled; GUI.enabled = was && CanAdd; if (GUILayout.Button("+")) { index = count; Add(new Rect(0f, 0f, 320f, 18f)); } GUI.enabled = was; }
        EditorGUILayout.EndVertical();
    }

    void Move(int a, int b)
    {
        if (serializedProperty != null) serializedProperty.MoveArrayElement(a, b);
        else if (list is Array) { var l = list.Cast<object>().ToList(); var v = l[a]; l.RemoveAt(a); l.Insert(b, v); for (int i = 0; i < l.Count; i++) list[i] = l[i]; }
        else { object value = list[a]; list.RemoveAt(a); list.Insert(b, value); }
        index = b;
        onReorderCallback?.Invoke(this); onReorderCallbackWithDetails?.Invoke(this, a, b);
        Done();
    }

    void Done() { serializedProperty?.serializedObject.ApplyModifiedProperties(); onChangedCallback?.Invoke(this); EditorHost.repaint?.Invoke(); }
}
