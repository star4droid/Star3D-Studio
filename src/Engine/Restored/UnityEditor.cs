using Star3D;
using Star3D.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Object = Star3D.Object; using GUIUtility = Star3D.GUIUtility;

namespace UnityEditor;

public static partial class HandleUtility
{
    public static float GetHandleSize(Vector3 position)
    {
        Func<Vector3, float> unit = EditorHost.unit;
        if (unit == null)
        {
            return 1f;
        }
        return unit(Gizmos.matrix.MultiplyPoint3x4(position)) * 80f;
    }

    /// Set when a tool of a script takes the taps on empty places, so that they select nothing.
    internal static bool taken;

    static int nearest; static float near = float.MaxValue;

    public static void AddDefaultControl(int controlId)
    {
        taken = true;
        if (Event.current.type == EventType.Layout && near > 5f) { near = 5f; nearest = controlId; }
    }

    /// The control under the finger.
    public static int nearestControl { get => near <= 5f ? nearest : 0; set { nearest = value; near = 0; } }

    public static void AddControl(int controlId, float distance) { if (Event.current.type == EventType.Layout && distance < near) { near = distance; nearest = controlId; } }

    internal static void Fresh() { taken = false; near = float.MaxValue; nearest = 0; }

    public static Ray GUIPointToWorldRay(Vector2 position) => EditorHost.rayAt?.Invoke(position) ?? default;

    public static Vector2 WorldToGUIPoint(Vector3 world) => WorldToGUIPointWithDepth(world);

    public static Vector3 WorldToGUIPointWithDepth(Vector3 world) => EditorHost.guiAt?.Invoke(Gizmos.matrix.MultiplyPoint3x4(world)) ?? default;

    public static Vector2 GUIPointToScreenPixelCoordinate(Vector2 guiPoint) => guiPoint;

    /// The object seen at a place of the scene view.
    public static GameObject PickGameObject(Vector2 position, bool selectPrefabRoot) { var g = EditorHost.pick?.Invoke(position); return selectPrefabRoot && g != null ? PrefabUtility.GetOutermostPrefabInstanceRoot(g) ?? g : g; }

    public static GameObject PickGameObject(Vector2 position, bool selectPrefabRoot, GameObject[] ignore) => PickGameObject(position, selectPrefabRoot) is { } g && !(ignore?.Contains(g) ?? false) ? g : null;

    /// Finds the place and the direction of the surface under a place of the scene view.
    public static bool PlaceObject(Vector2 guiPosition, out Vector3 position, out Vector3 normal) { var y = GUIPointToWorldRay(guiPosition); if (Physics.Raycast(y, out var h)) { position = h.point; normal = h.normal; return true; } if (EditorHost.surface?.Invoke(guiPosition) is { } q) { position = q.at; normal = q.up; return true; } position = default; normal = Vector3.up; return false; }

    /// What a ray meets among the meshes of the scene, colliders or not.
    public static object RaySnap(Ray ray) => Physics.Raycast(ray, out var h) ? h : null;

    public static float DistanceToLine(Vector3 p1, Vector3 p2) => DistancePointLine(Event.current.mousePosition, WorldToGUIPoint(p1), WorldToGUIPoint(p2));

    public static float DistanceToCircle(Vector3 position, float radius) { var a = WorldToGUIPoint(position); var b = WorldToGUIPoint(position + (EditorHost.right?.Invoke() ?? Vector3.right) * radius); return Mathf.Max(0f, (a - Event.current.mousePosition).magnitude - (a - b).magnitude); }

    public static float DistanceToPolyLine(params Vector3[] points) { float d = float.MaxValue; for (int i = 0; i + 1 < points.Length; i++) d = Mathf.Min(d, DistanceToLine(points[i], points[i + 1])); return d; }

    public static float DistanceToDisc(Vector3 center, Vector3 normal, float radius) { var t = Vector3.Cross(normal, MathF.Abs(normal.y) < .9f ? Vector3.up : Vector3.right).normalized; return DistanceToPolyLine(Enumerable.Range(0, 41).Select(i => center + Quaternion.AngleAxis(i * 9, normal) * t * radius).ToArray()); }

    public static Vector3 ClosestPointToPolyLine(params Vector3[] vertices) { Vector2 m = Event.current.mousePosition; float d = float.MaxValue; Vector3 o = vertices[0]; for (int i = 0; i + 1 < vertices.Length; i++) { Vector2 a = WorldToGUIPoint(vertices[i]), b = WorldToGUIPoint(vertices[i + 1]); float k = Mathf.Clamp01(Vector2.Dot(m - a, b - a) / Mathf.Max(1e-6f, (b - a).sqrMagnitude)); float e = (Vector2.Lerp(a, b, k) - m).magnitude; if (e < d) { d = e; o = Vector3.Lerp(vertices[i], vertices[i + 1], k); } } return o; }

    public static Vector3 ProjectPointLine(Vector3 point, Vector3 lineStart, Vector3 lineEnd) { var v = lineEnd - lineStart; return lineStart + v * Mathf.Clamp01(Vector3.Dot(point - lineStart, v) / Mathf.Max(1e-12f, v.sqrMagnitude)); }

    public static float niceMouseDelta => Event.current.delta.x + -Event.current.delta.y;

    public static void Repaint()
    {
        EditorHost.repaint?.Invoke();
    }

    public static float DistancePointLine(Vector3 point, Vector3 lineStart, Vector3 lineEnd)
    {
        Vector3 vector = lineEnd - lineStart;
        float sqrMagnitude = vector.sqrMagnitude;
        float num = ((sqrMagnitude < 1E-12f) ? 0f : Mathf.Clamp01(Vector3.Dot(point - lineStart, vector) / sqrMagnitude));
        return (point - lineStart - vector * num).magnitude;
    }
}

public enum MessageType
{
    None,
    Info,
    Warning,
    Error
}

[AttributeUsage(AttributeTargets.Class)]
public sealed class CustomEditor(Type inspectedType, bool editorForChildClasses = false) : Attribute
{
    public readonly Type type = inspectedType;

    public readonly bool kids = editorForChildClasses;

    public bool isFallback { get; set; }
}

public enum PlayModeStateChange
{
    EnteredEditMode,
    ExitingEditMode,
    EnteredPlayMode,
    ExitingPlayMode
}



[AttributeUsage(AttributeTargets.Class)]
public sealed class CanEditMultipleObjects : Attribute
{
}

public sealed class GenericMenu
{
    public delegate void MenuFunction();

    public delegate void MenuFunction2(object o);

    private readonly List<(string path, bool on, bool off, Action run)> l = new List<(string, bool, bool, Action)>();

    public static Action<List<(string path, bool on, bool off, Action run)>> show; public List<(string path, bool on, bool off, Action run)> Items => l;

    public void AddItem(GUIContent content, bool on, MenuFunction func)
    {
        l.Add((content.text, on, false, () =>
        {
            func();
        }));
    }

    public void AddItem(GUIContent content, bool on, MenuFunction2 func, object userData)
    {
        l.Add((content.text, on, false, () =>
        {
            func(userData);
        }));
    }

    public void AddDisabledItem(GUIContent content, bool on = false)
    {
        l.Add((content.text, on, true, null));
    }

    public void AddSeparator(string path)
    {
        l.Add((null, false, false, null));
    }

    public int GetItemCount()
    {
        return l.Count;
    }

    public void ShowAsContext()
    {
        show?.Invoke(l);
    }

    public void DropDown(Rect position)
    {
        ShowAsContext();
    }
}

public partial class ScriptableWizard : EditorWindow
{
    [HideInInspector] public string helpString = "";

    [HideInInspector] public string errorString = "";

    [HideInInspector] public string createButton = "Create";

    [HideInInspector] public string otherButton = "";

    [HideInInspector] public bool isValid = true;

    public static T DisplayWizard<T>(string title, string createButtonName = "Create", string otherButtonName = "") where T : ScriptableWizard
    {
        T val = (T)ScriptableObject.CreateInstance(typeof(T));
        val.titleContent = new GUIContent(title);
        val.createButton = createButtonName;
        val.otherButton = otherButtonName;
        Editor.Call(val, "OnWizardUpdate");
        val.ShowUtility();
        return val;
    }

    private void OnGUI()
    {
        if (helpString != "")
        {
            EditorGUILayout.HelpBox(helpString, MessageType.Info);
        }
        EditorGUI.BeginChangeCheck();
        bool drawn = DrawWizardGUI();
        if (EditorGUI.EndChangeCheck() || drawn) Editor.Call(this, "OnWizardUpdate");
        if (errorString != "")
        {
            EditorGUILayout.HelpBox(errorString, MessageType.Error);
        }
        GUILayout.BeginHorizontal();
        if (otherButton != "" && GUILayout.Button(otherButton))
        {
            Editor.Call(this, "OnWizardOtherButton");
        }
        GUI.enabled = isValid;
        if (GUILayout.Button(createButton))
        {
            Editor.Call(this, "OnWizardCreate");
            Close();
        }
        GUI.enabled = true;
        GUILayout.EndHorizontal();
    }
}

public static partial class Handles
{
    public delegate void CapFunction(int id, Vector3 p, Quaternion r, float size, EventType e);

    public sealed class Grip
    {
        public int id;

        public Vector3 at;

        public Vector3? along;

        public Vector3? flat;

        public float size;

        public bool button;
    }

    public sealed class DrawingScope : IDisposable
    {
        private readonly Color c = Gizmos.color;

        private readonly Matrix4x4 m = Gizmos.matrix;

        public DrawingScope(Color c)
        {
            Gizmos.color = c;
        }

        public DrawingScope(Matrix4x4 m)
        {
            Gizmos.matrix = m;
        }

        public DrawingScope(Color c, Matrix4x4 m)
        {
            Gizmos.color = c;
            Gizmos.matrix = m;
        }

        public void Dispose()
        {
            Gizmos.color = c;
            Gizmos.matrix = m;
        }
    }

    private static readonly List<Mesh> fans = new List<Mesh>();

    private static int fanAt;

    public static readonly List<(Vector3 p, string t, Color c)> labels = new List<(Vector3, string, Color)>();

    public static readonly List<Grip> grips = new List<Grip>();

    private static int next;

    public static int held = -1;

    public static Vector3 to;

    public static float turn;

    public static int pressed = -1;

    public static Color color
    {
        get
        {
            return Gizmos.color;
        }
        set
        {
            Gizmos.color = value;
        }
    }

    public static Matrix4x4 matrix
    {
        get
        {
            return Gizmos.matrix;
        }
        set
        {
            Gizmos.matrix = value;
        }
    }

    public static Color xAxisColor => new Color(0.93f, 0.36f, 0.36f);

    public static Color yAxisColor => new Color(0.55f, 0.85f, 0.35f);

    public static Color zAxisColor => new Color(0.35f, 0.6f, 0.95f);

    static void Line_(Vector3 a, Vector3 b, float w = 0f) { if (Out) return; if (Form.On) { Form.Now.Ask(); return; } if (GuiPaint.pen != null) GuiPaint.Lines([a, b], Gizmos.color, w, false); else Gizmos.DrawLine(a, b); }

    public static void DrawLine(Vector3 p1, Vector3 p2, float thickness = 0f)
    {
        Line_(p1, p2, thickness);
    }

    public static void DrawDottedLine(Vector3 p1, Vector3 p2, float screenSpaceSize)
    {
        if (GuiPaint.pen != null) { float len = (p2 - p1).magnitude, step = Mathf.Max(2f, screenSpaceSize); Vector3 d = len > 0 ? (p2 - p1) / len : default; for (float x = 0; x < len; x += step * 2) Line_(p1 + d * x, p1 + d * Mathf.Min(len, x + step)); return; }
        float magnitude = (p2 - p1).magnitude;
        float num = HandleUtility.GetHandleSize(p1) * 0.06f;
        int num2 = Mathf.Clamp((int)(magnitude / Mathf.Max(0.0001f, num * 2f)), 1, 400);
        for (int i = 0; i < num2; i++)
        {
            Line_(Vector3.Lerp(p1, p2, (float)i / (float)num2), Vector3.Lerp(p1, p2, ((float)i + 0.5f) / (float)num2));
        }
    }

    public static void DrawPolyLine(params Vector3[] points)
    {
        if (Out) return;
        if (GuiPaint.pen != null) { GuiPaint.Lines(points, Gizmos.color, 0, false); return; }
        for (int i = 0; i + 1 < points.Length; i++)
        {
            Line_(points[i], points[i + 1]);
        }
    }

    public static void DrawAAPolyLine(params Vector3[] points)
    {
        DrawPolyLine(points);
    }

    public static void DrawAAPolyLine(Texture2D lineTex, params Vector3[] points) => DrawAAPolyLine(2f, points);

    public static void DrawAAPolyLine(Texture2D lineTex, float width, params Vector3[] points) => DrawAAPolyLine(width, points);

    public static void DrawAAPolyLine(float width, params Vector3[] points)
    {
        if (Out) return;
        if (GuiPaint.pen != null) { GuiPaint.Lines(points, Gizmos.color, width, false); return; }
        DrawPolyLine(points);
    }

    public static void DrawWireCube(Vector3 center, Vector3 size)
    {
        if (GuiPaint.pen != null || Form.On) { Vector3 e = size / 2f; Vector3 q(int x, int y) => center + new Vector3(e.x * x, e.y * y, 0); DrawPolyLine(q(-1, -1), q(1, -1), q(1, 1), q(-1, 1), q(-1, -1)); return; }
        Gizmos.DrawWireCube(center, size);
    }

    public static void DrawWireDisc(Vector3 center, Vector3 normal, float radius)
    {
        if (GuiPaint.pen != null || Form.On) { DrawWireArc(center, normal, Vector3.Cross(normal, (MathF.Abs(normal.y) < 0.9f) ? Vector3.up : Vector3.right), 360f, radius); return; }
        Gizmos.DrawCircle(center, normal, radius);
    }

    public static void DrawWireArc(Vector3 center, Vector3 normal, Vector3 from, float angle, float radius)
    {
        Vector3 a = center + from.normalized * radius;
        int num = Math.Max(4, (int)(MathF.Abs(angle) / 6f));
        for (int i = 1; i <= num; i++)
        {
            Vector3 vector = center + Quaternion.AngleAxis(angle * (float)i / (float)num, normal) * from.normalized * radius;
            Line_(a, vector);
            a = vector;
        }
    }

    private static void Fan(Vector3 c, IList<Vector3> p)
    {
        if (Out) return;
        if (Form.On) { Form.Now.Ask(); return; }
        if (GuiPaint.pen != null) { GuiPaint.Lines(p.ToArray(), Gizmos.color, 0, true); return; }
        while (fans.Count <= fanAt)
        {
            fans.Add(new Mesh());
        }
        Mesh mesh = fans[fanAt++ % 64];
        mesh.Clear();
        Mesh mesh2 = mesh;
        int num = 0;
        Vector3[] array = new Vector3[1 + p.Count];
        array[num] = c;
        num++;
        foreach (Vector3 item in p)
        {
            array[num] = item;
            num++;
        }
        mesh2.rawVertices = array;
        List<int> list = new List<int>();
        for (int i = 1; i < p.Count; i++)
        {
            list.AddRange(new int[6]
            {
                0,
                i,
                i + 1,
                0,
                i + 1,
                i
            });
        }
        mesh.triangles = list.ToArray();
        Gizmos.DrawSheet(mesh, Gizmos.color);
    }

    public static void Begin()
    {
        fanAt = 0;
    }

    public static void DrawSolidArc(Vector3 center, Vector3 normal, Vector3 from, float angle, float radius)
    {
        Fan(center, (from i in Enumerable.Range(0, 33)
            select center + Quaternion.AngleAxis(angle * (float)i / 32f, normal) * @from.normalized * radius).ToArray());
    }

    public static void DrawSolidDisc(Vector3 center, Vector3 normal, float radius)
    {
        DrawSolidArc(center, normal, Vector3.Cross(normal, (MathF.Abs(normal.y) < 0.9f) ? Vector3.up : Vector3.right), 360f, radius);
    }

    public static void DrawAAConvexPolygon(params Vector3[] points)
    {
        Fan(points[0], points);
    }

    public static void DrawSolidRectangleWithOutline(Vector3[] verts, Color faceColor, Color outlineColor)
    {
        Color color = Gizmos.color;
        Gizmos.color = faceColor;
        Fan(verts[0], verts);
        Gizmos.color = outlineColor;
        for (int i = 0; i < 4; i++)
        {
            Line_(verts[i], verts[(i + 1) % 4]);
        }
        Gizmos.color = color;
    }

    public static void DrawBezier(Vector3 startPosition, Vector3 endPosition, Vector3 startTangent, Vector3 endTangent, Color c, Texture2D texture, float width)
    {
        Color color = Gizmos.color;
        Gizmos.color = c;
        if (Out) { Gizmos.color = color; return; }
        if (GuiPaint.pen != null) { GuiPaint.Lines(Enumerable.Range(0, 33).Select(i => { float k = i / 32f, u = 1f - k; return startPosition * (u * u * u) + startTangent * (3f * u * u * k) + endTangent * (3f * u * k * k) + endPosition * (k * k * k); }).ToArray(), c, width, false); Gizmos.color = color; return; }
        Vector3 a2 = startPosition;
        for (int i = 1; i <= 24; i++)
        {
            float num = (float)i / 24f;
            float num2 = 1f - num;
            Vector3 vector = startPosition * (num2 * num2 * num2) + startTangent * (3f * num2 * num2 * num) + endTangent * (3f * num2 * num * num) + endPosition * (num * num * num);
            Line_(a2, vector);
            a2 = vector;
        }
        Gizmos.color = color;
    }

    public static void Label(Vector3 position, string text)
    {
        if (Out) return;
        if (GuiPaint.pen != null) { GUI.Label(new Rect(position.x, position.y, 400, 20), text); return; }
        labels.Add((matrix.MultiplyPoint3x4(position), text, color));
    }

    public static void Label(Vector3 position, string text, GUIStyle style)
    {
        Label(position, text);
    }

    public static void Label(Vector3 position, GUIContent content)
    {
        Label(position, content.text);
    }

    /// Set while only what lies flat over the scene is drawn, between BeginGUI and EndGUI.
    internal static bool flatOnly;

    internal static bool inGui;

    /// Set when a script drew something flat over the scene.
    internal static bool wanted;

    private static readonly IGuiPen nothing = new NoPen();

    private sealed class NoPen : IGuiPen { public void Fill(Rect r, Color c, float round, Matrix4x4 m, Rect see) { } public void Image(Texture t, Rect r, Rect uv, RectOffset border, Color c, Matrix4x4 m, Rect see) { } public void Text(string s, Rect r, GUIStyle st, Color c, Matrix4x4 m, Rect see) { } public void Line(IList<Vector2> p, Color c, float width, bool fill, Rect see) { } public (float w, float h) Measure(string s, GUIStyle st, float width) => (s.Length * st.Size * .55f, st.Size * 1.2f); }

    private static Matrix4x4 kept;

    private static bool Out => flatOnly && !inGui;

    public static void BeginGUI()
    {
        if (inGui) return;
        if (!flatOnly) { if (GuiPaint.pen != null) return; /* a window is flat already */ if (Form.On) Form.Now.Ask(); }
        inGui = wanted = true;
        kept = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.identity;
        if (!flatOnly) { GuiPaint.pen = nothing; GUILayoutUtility.layout = true; GUILayoutUtility.Begin(nothing, new Rect(0, 0, 1000, 1000)); GuiPaint.Start(new Vector2(1000, 1000)); }
    }

    public static void EndGUI()
    {
        if (!inGui) return;
        inGui = false;
        Gizmos.matrix = kept;
        if (!flatOnly) { GuiPaint.pen = null; GUILayoutUtility.layout = false; }
    }

    /// Runs what scripts draw in the scene, with everything they put flat over it left out.
    internal static void Solid(Form f, Action a, Vector2 mouse)
    {
        Event was = Event.current;
        Event.current = new Event { type = EventType.Repaint, mousePosition = mouse };
        f.Free = true;
        try { f.Run(a); }
        finally { f.Free = false; if (inGui) EndGUI(); Event.current = was; }
    }

    /// Runs the same code for what lies flat over the scene, and for the finger.
    internal static void OnlyFlat(Action a)
    {
        var n = Gizmos.Mark(); int k = next; bool was = flatOnly; flatOnly = true;
        HandleUtility.Fresh();
        try { a(); }
        finally { if (inGui) EndGUI(); flatOnly = was; next = k; Gizmos.Back(n); }
    }

    public static void Start()
    {
        grips.Clear();
        labels.Clear();
        next = 0;
        fanAt = 0;
    }

    private static Vector3 W(Vector3 p)
    {
        return matrix.MultiplyPoint3x4(p);
    }

    private static Vector3 L(Vector3 p)
    {
        return matrix.inverse.MultiplyPoint3x4(p);
    }

    private static Vector3 G(Vector3 p, float size, Vector3? along = null, Vector3? flat = null)
    {
        int num = next++;
        if (flatOnly) return p;
        grips.Add(new Grip
        {
            id = num,
            at = W(p),
            along = along,
            flat = flat,
            size = size
        });
        if (held == num)
        {
            GUI.changed = true;
            return L(to);
        }
        return p;
    }

    private static void Tip(Vector3 p, Vector3 d, float s, Color c)
    {
        Color color = Gizmos.color;
        Gizmos.color = c;
        bool onTop = Gizmos.onTop;
        Gizmos.onTop = true;
        Gizmos.DrawLine(p, p + d * s);
        Vector3 vector = p + d * s;
        Vector3 normalized = Vector3.Cross(d, (MathF.Abs(d.y) < 0.9f) ? Vector3.up : Vector3.right).normalized;
        for (int i = 0; i < 6; i++)
        {
            Vector3 vector2 = Quaternion.AngleAxis(i * 60, d) * normalized * s * 0.07f;
            Gizmos.DrawLine(vector, vector - d * s * 0.2f + vector2);
        }
        Gizmos.onTop = onTop;
        Gizmos.color = color;
    }

    public static Vector3 PositionHandle(Vector3 position, Quaternion rotation)
    {
        float handleSize = HandleUtility.GetHandleSize(position);
        Vector3 vector = position;
        (Vector3, Color)[] array = new (Vector3, Color)[3]
        {
            (rotation * Vector3.right, xAxisColor),
            (rotation * Vector3.up, yAxisColor),
            (rotation * Vector3.forward, zAxisColor)
        };
        for (int i = 0; i < array.Length; i++)
        {
            var (vector2, c) = array[i];
            Tip(vector, vector2, handleSize, c);
            Vector3 vector3 = G(vector + vector2 * handleSize, handleSize * 0.15f, vector2);
            position += vector3 - (vector + vector2 * handleSize);
        }
        DotHandleCap(0, vector, rotation, handleSize * 0.05f, EventType.Repaint);
        position += G(vector, handleSize * 0.1f) - vector;
        return position;
    }

    public static Vector3 DoPositionHandle(Vector3 position, Quaternion rotation)
    {
        return PositionHandle(position, rotation);
    }

    public static Vector3 FreeMoveHandle(Vector3 p, float size, Vector3 snap, CapFunction cap)
    {
        cap?.Invoke(0, p, Quaternion.identity, size, EventType.Repaint);
        Vector3 vector = G(p, size);
        if (!(snap == Vector3.zero) && !(vector == p))
        {
            return new Vector3(Snapping(vector.x, snap.x), Snapping(vector.y, snap.y), Snapping(vector.z, snap.z));
        }
        return vector;
    }

    private static float Snapping(float v, float s)
    {
        if (!(s > 0f))
        {
            return v;
        }
        return MathF.Round(v / s) * s;
    }

    public static Vector3 FreeMoveHandle(Vector3 position, Quaternion rotation, float size, Vector3 snap, CapFunction capFunction)
    {
        return FreeMoveHandle(position, size, snap, capFunction);
    }

    public static Vector3 Slider(Vector3 position, Vector3 direction)
    {
        float handleSize = HandleUtility.GetHandleSize(position);
        Tip(position, direction.normalized, handleSize, color);
        return position + G(position + direction.normalized * handleSize, handleSize * 0.15f, direction.normalized) - (position + direction.normalized * handleSize);
    }

    public static Vector3 Slider(Vector3 position, Vector3 direction, float size, CapFunction capFunction, float snap)
    {
        capFunction?.Invoke(0, position, Quaternion.LookRotation(direction), size, EventType.Repaint);
        return G(position, size, direction.normalized);
    }

    public static Vector3 Slider2D(Vector3 handlePos, Vector3 handleDir, Vector3 slideDir1, Vector3 slideDir2, float handleSize, CapFunction capFunction, float snap)
    {
        capFunction?.Invoke(0, handlePos, Quaternion.identity, handleSize, EventType.Repaint);
        return G(handlePos, handleSize, null, handleDir.normalized);
    }

    public static float RadiusHandle(Quaternion rotation, Vector3 position, float radius)
    {
        Gizmos.DrawWireSphere(position, radius);
        Vector3[] array = new Vector3[6]
        {
            Vector3.right,
            Vector3.left,
            Vector3.up,
            Vector3.down,
            Vector3.forward,
            Vector3.back
        };
        foreach (Vector3 vector in array)
        {
            Vector3 vector2 = rotation * vector;
            Vector3 vector3 = position + vector2 * radius;
            float num = HandleUtility.GetHandleSize(vector3) * 0.05f;
            DotHandleCap(0, vector3, rotation, num, EventType.Repaint);
            Vector3 vector4 = G(vector3, num, vector2);
            if (vector4 != vector3)
            {
                radius = Mathf.Max(0f, Vector3.Dot(vector4 - position, vector2));
            }
        }
        return radius;
    }

    public static float ScaleValueHandle(float value, Vector3 position, Quaternion rotation, float size, CapFunction capFunction, float snap)
    {
        Vector3 vector = rotation * Vector3.forward;
        capFunction?.Invoke(0, position, rotation, size, EventType.Repaint);
        Vector3 vector2 = G(position, size, vector);
        return value + Vector3.Dot(vector2 - position, vector) / Mathf.Max(0.0001f, HandleUtility.GetHandleSize(position)) * Mathf.Max(1f, MathF.Abs(value));
    }

    public static Quaternion RotationHandle(Quaternion rotation, Vector3 position)
    {
        float handleSize = HandleUtility.GetHandleSize(position);
        (Vector3, Vector3, Color)[] array = new (Vector3, Vector3, Color)[3]
        {
            (Vector3.right, Vector3.up, xAxisColor),
            (Vector3.up, Vector3.forward, yAxisColor),
            (Vector3.forward, Vector3.right, zAxisColor)
        };
        for (int i = 0; i < array.Length; i++)
        {
            (Vector3, Vector3, Color) tuple = array[i];
            Vector3 item = tuple.Item1;
            Vector3 item2 = tuple.Item2;
            Color item3 = tuple.Item3;
            Color color = Gizmos.color;
            Gizmos.color = item3;
            Gizmos.DrawCircle(position, rotation * item, handleSize);
            Vector3 vector = position + rotation * item2 * handleSize;
            DotHandleCap(0, vector, rotation, handleSize * 0.05f, EventType.Repaint);
            Gizmos.color = color;
            Vector3 vector2 = G(vector, handleSize * 0.1f, null, rotation * item);
            if (vector2 != vector && (vector2 - position).sqrMagnitude > 1E-08f)
            {
                rotation = Quaternion.AngleAxis(Vector3.SignedAngle(rotation * item2, Vector3.ProjectOnPlane(vector2 - position, rotation * item), rotation * item), rotation * item) * rotation;
            }
        }
        return rotation;
    }

    public static Quaternion Disc(Quaternion rotation, Vector3 position, Vector3 axis, float size, bool cutoffPlane, float snap)
    {
        Gizmos.DrawCircle(position, axis, size);
        Vector3 v = rotation * Vector3.Cross(axis, (MathF.Abs(axis.y) < 0.9f) ? Vector3.up : Vector3.right).normalized;
        Vector3 vector = position + Vector3.ProjectOnPlane(v, axis).normalized * size;
        DotHandleCap(0, vector, rotation, size * 0.05f, EventType.Repaint);
        Vector3 vector2 = G(vector, size * 0.1f, null, axis);
        if (!(vector2 == vector))
        {
            return Quaternion.AngleAxis(Vector3.SignedAngle(vector - position, Vector3.ProjectOnPlane(vector2 - position, axis), axis), axis) * rotation;
        }
        return rotation;
    }

    public static Vector3 ScaleHandle(Vector3 scale, Vector3 position, Quaternion rotation, float size)
    {
        for (int i = 0; i < 3; i++)
        {
            Vector3 vector = rotation * i switch
            {
                1 => Vector3.up, 
                0 => Vector3.right, 
                _ => Vector3.forward, 
            };
            Vector3 vector2 = position + vector * size;
            Tip(position, vector, size, i switch
            {
                1 => yAxisColor, 
                0 => xAxisColor, 
                _ => zAxisColor, 
            });
            Vector3 vector3 = G(vector2, size * 0.15f, vector);
            if (vector3 != vector2)
            {
                scale[i] *= Mathf.Max(0.01f, 1f + Vector3.Dot(vector3 - vector2, vector) / size);
            }
        }
        return scale;
    }

    public static bool Button(Vector3 position, Quaternion direction, float size, float pickSize, CapFunction capFunction)
    {
        capFunction?.Invoke(0, position, direction, size, EventType.Repaint);
        int num = next++;
        if (flatOnly) return false;
        grips.Add(new Grip
        {
            id = num,
            at = W(position),
            size = pickSize,
            button = true
        });
        if (pressed != num)
        {
            return false;
        }
        pressed = -1;
        GUI.changed = true;
        return true;
    }

    public static void DotHandleCap(int controlID, Vector3 position, Quaternion rotation, float size, EventType eventType)
    {
        bool onTop = Gizmos.onTop;
        Gizmos.onTop = true;
        Gizmos.DrawWireCube(position, Vector3.one * size * 2f);
        Gizmos.onTop = onTop;
    }

    public static void CubeHandleCap(int controlID, Vector3 position, Quaternion rotation, float size, EventType eventType)
    {
        Gizmos.DrawMesh(Mesh.Builtin(PrimitiveType.Cube), position, rotation, Vector3.one * size);
    }

    public static void SphereHandleCap(int controlID, Vector3 position, Quaternion rotation, float size, EventType eventType)
    {
        Gizmos.DrawSphere(position, size * 0.5f);
    }

    public static void CylinderHandleCap(int controlID, Vector3 position, Quaternion rotation, float size, EventType eventType)
    {
        Gizmos.DrawMesh(Mesh.Builtin(PrimitiveType.Cylinder), position, rotation * Quaternion.Euler(90f, 0f, 0f), new Vector3(size, size * 0.5f, size));
    }

    public static void CircleHandleCap(int controlID, Vector3 position, Quaternion rotation, float size, EventType eventType)
    {
        Gizmos.DrawCircle(position, rotation * Vector3.forward, size);
    }

    public static void RectangleHandleCap(int controlID, Vector3 position, Quaternion rotation, float size, EventType eventType)
    {
        Vector3 vector = rotation * Vector3.right * size;
        Vector3 vector2 = rotation * Vector3.up * size;
        Gizmos.DrawLine(position - vector - vector2, position + vector - vector2);
        Gizmos.DrawLine(position + vector - vector2, position + vector + vector2);
        Gizmos.DrawLine(position + vector + vector2, position - vector + vector2);
        Gizmos.DrawLine(position - vector + vector2, position - vector - vector2);
    }

    public static void ConeHandleCap(int controlID, Vector3 position, Quaternion rotation, float size, EventType eventType)
    {
        Tip(position - rotation * Vector3.forward * size * 0.5f, rotation * Vector3.forward, size, color);
    }

    public static void ArrowHandleCap(int controlID, Vector3 position, Quaternion rotation, float size, EventType eventType)
    {
        Tip(position, rotation * Vector3.forward, size, color);
    }
}

public static partial class SessionState
{
    private static readonly Dictionary<string, object> d = new Dictionary<string, object>();

    public static bool GetBool(string key, bool defaultValue)
    {
        if (!d.TryGetValue(key, out var value))
        {
            return defaultValue;
        }
        return (bool)value;
    }

    public static void SetBool(string key, bool value)
    {
        d[key] = value;
    }

    public static int GetInt(string key, int defaultValue)
    {
        if (!d.TryGetValue(key, out var value))
        {
            return defaultValue;
        }
        return (int)value;
    }

    public static void SetInt(string key, int value)
    {
        d[key] = value;
    }

    public static string GetString(string key, string defaultValue)
    {
        if (!d.TryGetValue(key, out var value))
        {
            return defaultValue;
        }
        return (string)value;
    }

    public static void SetString(string key, string value)
    {
        d[key] = value;
    }
}

public sealed class MenuCommand(Object inContext, int inUserData = 0)
{
    public Object context = inContext;

    public int userData = inUserData;
}

public partial class Editor : ScriptableObject
{
    private SerializedObject so;

    public Star3D.Object target { get; internal set; }

    public Star3D.Object[] targets { get; internal set; } = Array.Empty<Star3D.Object>();

    public SerializedObject serializedObject => so ?? (so = new SerializedObject(targets));

    public static Editor CreateEditor(Star3D.Object targetObject, Type editorType = null)
    {
        if ((object)editorType == null)
        {
            editorType = Of(targetObject.GetType()) ?? typeof(Editor);
        }
        Editor editor = (Editor)ScriptableObject.CreateInstance(editorType);
        editor.target = targetObject;
        editor.targets = new Star3D.Object[1] { targetObject };
        Call(editor, "OnEnable");
        return editor;
    }

    public static Editor CreateEditor(Star3D.Object[] targetObjects, Type editorType = null)
    {
        editorType ??= Of(targetObjects[0].GetType()) ?? typeof(Editor);
        Editor editor = (Editor)ScriptableObject.CreateInstance(editorType);
        editor.target = targetObjects[0];
        editor.targets = targetObjects;
        Call(editor, "OnEnable");
        return editor;
    }

    public virtual void OnInspectorGUI()
    {
        DrawDefaultInspector();
    }

    public bool DrawDefaultInspector()
    {
        Form now = Form.Now;
        if (now != null)
        {
            now.Add("default", "").target = targets;
        }
        return false;
    }

    public void Repaint()
    {
        EditorHost.repaint?.Invoke();
    }

    public virtual bool RequiresConstantRepaint()
    {
        return false;
    }

    public virtual bool HasPreviewGUI()
    {
        return false;
    }

    public virtual GUIContent GetPreviewTitle()
    {
        return new GUIContent("Preview");
    }

    public static void DrawPropertiesExcluding(SerializedObject o, params string[] skip)
    {
        foreach (SerializedProperty item in o.All())
        {
            if (!skip.Contains(item.name))
            {
                EditorGUILayout.PropertyField(item, true);
            }
        }
    }

    public static Type Of(Type t)
    {
        Type result = null;
        Type[] every = Types.Every;
        foreach (Type type in every)
        {
            if (!typeof(Editor).IsAssignableFrom(type))
            {
                continue;
            }
            CustomEditor customAttribute = type.GetCustomAttribute<CustomEditor>();
            if (customAttribute != null)
            {
                if (customAttribute.type == t)
                {
                    return type;
                }
                if (customAttribute.kids && customAttribute.type.IsAssignableFrom(t))
                {
                    result = type;
                }
            }
        }
        return result;
    }

    internal static void Call(object o, string n)
    {
        MethodInfo method = o.GetType().GetMethod(n, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, Type.EmptyTypes);
        if (method != null)
        {
            try
            {
                method.Invoke(o, null);
            }
            catch (TargetInvocationException ex)
            {
                Debug.LogException(ex.InnerException ?? ex);
            }
        }
    }

    public static void Tell(object o, string n)
    {
        Call(o, n);
    }

    public static bool Has(object o, string n)
    {
        return o.GetType().GetMethod(n, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, Type.EmptyTypes) != null;
    }
}

public static partial class PrefabUtility
{
    public static Object InstantiatePrefab(Object assetComponentOrGameObject, Transform parent = null)
    {
        object obj;
        if (!(assetComponentOrGameObject is PrefabAsset prefab))
        {
            if (assetComponentOrGameObject is GameObject o)
            {
                string assetPath = AssetDatabase.GetAssetPath(o);
                if (assetPath != null && assetPath.Length > 0)
                {
                    obj = Assets.Get(EditorHost.guidOf(assetPath)) as PrefabAsset;
                    goto IL_0043;
                }
            }
            obj = null;
        }
        else
        {
            obj = prefab;
        }
        goto IL_0043;
        IL_0043:
        PrefabAsset prefab2 = (PrefabAsset)obj;
        GameObject gameObject = ((prefab2 != null) ? Object.Instantiate(prefab2.Root, parent) : Object.Instantiate((GameObject)assetComponentOrGameObject, parent));
        gameObject.name = assetComponentOrGameObject.name;
        return gameObject;
    }

    public static Object InstantiatePrefab(Object assetComponentOrGameObject, Scene destinationScene)
    {
        return InstantiatePrefab(assetComponentOrGameObject);
    }

    public static GameObject SaveAsPrefabAsset(GameObject instanceRoot, string assetPath)
    {
        EditorHost.prefab?.Invoke(instanceRoot, assetPath);
        EditorHost.refresh?.Invoke();
        return AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
    }

    public static GameObject SaveAsPrefabAssetAndConnect(GameObject instanceRoot, string assetPath, InteractionMode action)
    {
        var saved = SaveAsPrefabAsset(instanceRoot, assetPath);
        EditorHost.connect?.Invoke(instanceRoot, assetPath);
        return saved;
    }

    public static string GetPrefabAssetPathOfNearestInstanceRoot(Object instanceComponentOrGameObject)
    {
        return AssetDatabase.GetAssetPath(instanceComponentOrGameObject);
    }

    static GameObject G(Object o) => o as GameObject ?? (o as Component)?.gameObject;
    static GameObject Up(GameObject g) { for (var t = g?.transform; t != null; t = t.parent) if (t.gameObject.prefabGuid != null) return t.gameObject; return null; }
    static PrefabAsset File_(GameObject g) => g?.prefabGuid is { } id ? Assets.Get(id) as PrefabAsset : g?.transform.root.gameObject.assetGuid is { } a ? Assets.Get(a.Split('#')[0]) as PrefabAsset : null;

    /// The object at the top of the instance that this object belongs to.
    public static GameObject GetNearestPrefabInstanceRoot(Object componentOrGameObject) => Up(G(componentOrGameObject));
    public static GameObject GetOutermostPrefabInstanceRoot(Object componentOrGameObject) { GameObject best = null; for (var t = G(componentOrGameObject)?.transform; t != null; t = t.parent) if (t.gameObject.prefabGuid != null) best = t.gameObject; return best; }
    public static bool IsAnyPrefabInstanceRoot(GameObject gameObject) => gameObject != null && gameObject.prefabGuid != null;
    public static bool IsOutermostPrefabInstanceRoot(GameObject gameObject) => gameObject != null && GetOutermostPrefabInstanceRoot(gameObject) == gameObject;
    public static bool IsPartOfPrefabAsset(Object componentOrGameObject) => G(componentOrGameObject)?.transform.root.gameObject.assetGuid != null;
    public static bool IsPartOfModelPrefab(Object componentOrGameObject) => File_(Up(G(componentOrGameObject)) ?? G(componentOrGameObject)) is ModelAsset;
    public static bool IsPartOfRegularPrefab(Object componentOrGameObject) => File_(Up(G(componentOrGameObject)) ?? G(componentOrGameObject)) is { } p and not ModelAsset;
    public static bool IsPartOfVariantPrefab(Object componentOrGameObject) => GetPrefabAssetType(componentOrGameObject) == PrefabAssetType.Variant;
    public static bool IsAddedGameObjectOverride(GameObject gameObject) => gameObject != null && Up(gameObject) != null && gameObject.prefabId == 0;
    public static bool IsAddedComponentOverride(Object component) => component is Component c && Up(c.gameObject) != null && c.prefabId == 0;
    public static PrefabAssetType GetPrefabAssetType(Object componentOrGameObject)
    {
        var own = G(componentOrGameObject); if (own?.transform.root.gameObject is { assetGuid: { } id } && (own.transform.parent == null || Up(own) == null)) return Kind(Assets.Get(id.Split('#')[0]) as PrefabAsset);
        static PrefabAssetType Kind(PrefabAsset f) => f switch { null => PrefabAssetType.MissingAsset, ModelAsset => PrefabAssetType.Model, { } p => p.json is { } j && System.Text.Json.Nodes.JsonNode.Parse(j)?["objects"]?[0]?["prefab"] != null ? PrefabAssetType.Variant : PrefabAssetType.Regular };
        var g = Up(own) ?? own; if (g == null || g.prefabGuid == null && g.transform.root.gameObject.assetGuid == null) return PrefabAssetType.NotAPrefab;
        return Kind(File_(g));
    }
    public static PrefabInstanceStatus GetPrefabInstanceStatus(Object componentOrGameObject) => Up(G(componentOrGameObject)) is not { } g ? PrefabInstanceStatus.NotAPrefab : File_(g) == null ? PrefabInstanceStatus.MissingAsset : PrefabInstanceStatus.Connected;

    /// The same object inside the prefab's file.
    public static T GetCorrespondingObjectFromSource<T>(T componentOrGameObject) where T : Object
    {
        var root = Up(G(componentOrGameObject)); if (root == null || File_(root)?.Root is not { } top) return null; long id = componentOrGameObject switch { GameObject g => g.prefabId, Component c => c.prefabId, _ => 0 };
        foreach (var t in top.GetComponentsInChildren<Transform>(true)) { if (componentOrGameObject is GameObject && t.gameObject.fileId == id) return t.gameObject as T; if (componentOrGameObject is Component) foreach (var c in t.GetComponents<Component>()) if (c.fileId == id) return c as T; } return null;
    }
    public static T GetCorrespondingObjectFromOriginalSource<T>(T componentOrGameObject) where T : Object => GetCorrespondingObjectFromSource(componentOrGameObject);
    public static void ApplyPrefabInstance(GameObject instanceRoot, InteractionMode action) { if (GetOutermostPrefabInstanceRoot(instanceRoot) is { } r) EditorHost.applyPrefab?.Invoke(r); }
    public static void RevertPrefabInstance(GameObject instanceRoot, InteractionMode action) { if (GetOutermostPrefabInstanceRoot(instanceRoot) is { } r) EditorHost.revertPrefab?.Invoke(r); }
    public static void UnpackPrefabInstance(GameObject instanceRoot, PrefabUnpackMode unpackMode, InteractionMode action) => EditorHost.unpackPrefab?.Invoke(instanceRoot);

    /// A copy of a prefab's objects to change outside any scene that is shown. Save it with SaveAsPrefabAsset and then unload it.
    public static GameObject LoadPrefabContents(string assetPath) { var p = AssetDatabase.LoadAssetAtPath<PrefabAsset>(assetPath) ?? throw new ArgumentException("There is no prefab at " + assetPath); var s = new Scene(); SceneFile.Fill(s, System.Text.Json.Nodes.JsonNode.Parse(p.json).AsObject(), p); return s.GetRootGameObjects()[0]; }
    public static void UnloadPrefabContents(GameObject contentsRoot) { if (contentsRoot != null) Object.DestroyImmediate(contentsRoot); }
    public static GameObject SavePrefabAsset(GameObject asset) { var p = AssetDatabase.GetAssetPath(asset); return p == "" ? throw new ArgumentException("This object is not the top of a prefab's file") : SaveAsPrefabAsset(asset, p); }

    public static bool IsPartOfAnyPrefab(Object componentOrGameObject)
    {
        return AssetDatabase.GetAssetPath(componentOrGameObject) != "";
    }

    public static bool IsPartOfPrefabInstance(Object componentOrGameObject)
    {
        return IsPartOfAnyPrefab(componentOrGameObject);
    }

    public static void RecordPrefabInstancePropertyModifications(Object targetObject)
    {
    }
}

[AttributeUsage(AttributeTargets.Method)]
public sealed class InitializeOnLoadMethodAttribute : Attribute
{
}

public static partial class ObjectNames
{
    public static string NicifyVariableName(string name)
    {
        name = name.TrimStart('_');
        if (name.StartsWith("m_"))
        {
            name = name.Substring(2);
        }
        else if (name.Length > 1 && name[0] == 'k' && char.IsUpper(name[1]))
        {
            name = name.Substring(1);
        }
        StringBuilder stringBuilder = new StringBuilder();
        for (int i = 0; i < name.Length; i++)
        {
            if (i == 0)
            {
                stringBuilder.Append(char.ToUpper(name[0]));
                continue;
            }
            if (char.IsUpper(name[i]) && (!char.IsUpper(name[i - 1]) || (i + 1 < name.Length && char.IsLower(name[i + 1]))))
            {
                stringBuilder.Append(' ');
            }
            stringBuilder.Append(name[i]);
        }
        return stringBuilder.ToString();
    }

    public static string GetUniqueName(string[] existingNames, string name)
    {
        if (!existingNames.Contains(name))
        {
            return name;
        }
        int num = 1;
        while (existingNames.Contains($"{name} ({num})"))
        {
            num++;
        }
        return $"{name} ({num})";
    }
}

public abstract class PropertyDrawer : GUIDrawer
{
    public PropertyAttribute attribute { get; internal set; }

    public FieldInfo fieldInfo { get; internal set; }

    public string preferredLabel { get; internal set; }

    /// Makes elements for the value. Null: OnGUI draws it.
    public virtual Star3D.UIElements.VisualElement CreatePropertyGUI(SerializedProperty property) => null;

    public virtual void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.PropertyField(position, property, label, includeChildren: true);
    }

    public virtual float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        return EditorGUIUtility.singleLineHeight;
    }

    public static PropertyDrawer For(FieldInfo f, Type t)
    {
        Type[] every = Types.Every;
        foreach (Type type in every)
        {
            if (!typeof(PropertyDrawer).IsAssignableFrom(type))
            {
                continue;
            }
            foreach (CustomPropertyDrawer a in type.GetCustomAttributes<CustomPropertyDrawer>())
            {
                Attribute attribute = null;
                if (typeof(PropertyAttribute).IsAssignableFrom(a.type))
                {
                    attribute = f?.GetCustomAttributes().FirstOrDefault((Attribute x) => a.type == x.GetType() || (a.kids && a.type.IsInstanceOfType(x)));
                    if (attribute == null)
                    {
                        continue;
                    }
                }
                else if (!(a.type == t) && (!a.kids || !a.type.IsAssignableFrom(t)))
                {
                    continue;
                }
                PropertyDrawer propertyDrawer = (PropertyDrawer)Activator.CreateInstance(type);
                propertyDrawer.attribute = attribute as PropertyAttribute;
                propertyDrawer.fieldInfo = f;
                return propertyDrawer;
            }
        }
        return null;
    }

    public void Draw(SerializedProperty p, GUIContent label)
    {
        float propertyHeight = GetPropertyHeight(p, label);
        OnGUI(new Rect(0f, 0f, 320f, propertyHeight), p, label);
    }
}

public partial class SerializedProperty : IDisposable
{
    private readonly SerializedObject so;

    private Type ty;

    private Func<object> get;

    private Action<object> set;

    internal Func<bool> Mixed = () => false;

    internal List<SerializedProperty> walk;

    internal int at;

    public Field top;

    private Field info;

    private static readonly HashSet<string> opened = new HashSet<string>();

    public string name { get; private set; }

    public string propertyPath { get; private set; }

    public string displayName => ObjectNames.NicifyVariableName(name);

    public string tooltip => top?.Get<TooltipAttribute>()?.tooltip ?? "";

    public int depth => propertyPath.Replace(".Array.data[", "[").Count((char c) => c == '.') + propertyPath.Split(".Array.data[").Length - 1;

    public SerializedObject serializedObject => so;

    public Type Type => ty;

    public string type => ty.Name;

    public bool hasMultipleDifferentValues => Mixed();

    public bool editable => true;

    private string Key => so.targetObject.GetInstanceID() + propertyPath;

    public bool isExpanded
    {
        get
        {
            return opened.Contains(Key);
        }
        set
        {
            if (value)
            {
                opened.Add(Key);
            }
            else
            {
                opened.Remove(Key);
            }
        }
    }

    public object boxedValue
    {
        get
        {
            return get();
        }
        set
        {
            if (!object.Equals(get(), value))
            {
                set(value);
                so.dirty = true;
            }
        }
    }

    public object managedReferenceValue
    {
        get
        {
            return get();
        }
        set
        {
            boxedValue = value;
        }
    }

    public int intValue
    {
        get
        {
            return Convert.ToInt32((get() is LayerMask layerMask) ? ((object)layerMask.value) : get());
        }
        set
        {
            object? obj;
            if (ty == typeof(LayerMask))
            {
                obj = (LayerMask)value;
            }
            else
            {
                obj = (ty.IsEnum ? Enum.ToObject(ty, value) : Convert.ChangeType(value, ty));
            }
            boxedValue = obj;
        }
    }

    public long longValue
    {
        get
        {
            return Convert.ToInt64(get());
        }
        set
        {
            boxedValue = Convert.ChangeType(value, ty);
        }
    }

    public float floatValue
    {
        get
        {
            return Convert.ToSingle(get());
        }
        set
        {
            boxedValue = Convert.ChangeType(value, ty);
        }
    }

    public double doubleValue
    {
        get
        {
            return Convert.ToDouble(get());
        }
        set
        {
            boxedValue = Convert.ChangeType(value, ty);
        }
    }

    public bool boolValue
    {
        get
        {
            return (bool)get();
        }
        set
        {
            boxedValue = value;
        }
    }

    public string stringValue
    {
        get
        {
            return get()?.ToString() ?? "";
        }
        set
        {
            boxedValue = value;
        }
    }

    public Color colorValue
    {
        get
        {
            return (Color)get();
        }
        set
        {
            boxedValue = value;
        }
    }

    public Vector2 vector2Value
    {
        get
        {
            return (Vector2)get();
        }
        set
        {
            boxedValue = value;
        }
    }

    public Vector3 vector3Value
    {
        get
        {
            return (Vector3)get();
        }
        set
        {
            boxedValue = value;
        }
    }

    public Vector4 vector4Value
    {
        get
        {
            return (Vector4)get();
        }
        set
        {
            boxedValue = value;
        }
    }

    public Vector2Int vector2IntValue
    {
        get
        {
            return (Vector2Int)get();
        }
        set
        {
            boxedValue = value;
        }
    }

    public Vector3Int vector3IntValue
    {
        get
        {
            return (Vector3Int)get();
        }
        set
        {
            boxedValue = value;
        }
    }

    public Quaternion quaternionValue
    {
        get
        {
            return (Quaternion)get();
        }
        set
        {
            boxedValue = value;
        }
    }

    public Rect rectValue
    {
        get
        {
            return (Rect)get();
        }
        set
        {
            boxedValue = value;
        }
    }

    public Bounds boundsValue
    {
        get
        {
            return (Bounds)get();
        }
        set
        {
            boxedValue = value;
        }
    }

    public AnimationCurve animationCurveValue
    {
        get
        {
            return (AnimationCurve)get();
        }
        set
        {
            boxedValue = value;
        }
    }

    public Gradient gradientValue
    {
        get
        {
            return (Gradient)get();
        }
        set
        {
            boxedValue = value;
        }
    }

    public Star3D.Object objectReferenceValue
    {
        get
        {
            return get() as Star3D.Object;
        }
        set
        {
            boxedValue = value;
        }
    }

    public int objectReferenceInstanceIDValue => objectReferenceValue?.GetInstanceID() ?? 0;

    public string[] enumNames
    {
        get
        {
            if (!ty.IsEnum)
            {
                return Array.Empty<string>();
            }
            return Enum.GetNames(ty);
        }
    }

    public string[] enumDisplayNames => enumNames.Select(ObjectNames.NicifyVariableName).ToArray();

    public int enumValueFlag
    {
        get
        {
            return intValue;
        }
        set
        {
            intValue = value;
        }
    }

    public int enumValueIndex
    {
        get
        {
            if (!ty.IsEnum)
            {
                return -1;
            }
            return Array.IndexOf(Enum.GetValues(ty).Cast<object>().ToArray(), get());
        }
        set
        {
            boxedValue = Enum.GetValues(ty).GetValue(value);
        }
    }

    public SerializedPropertyType propertyType
    {
        get
        {
            if (!(ty == typeof(bool)))
            {
                if (!(ty == typeof(string)))
                {
                    if (!(ty == typeof(Color)))
                    {
                        if (!typeof(Star3D.Object).IsAssignableFrom(ty))
                        {
                            if (!(ty == typeof(LayerMask)))
                            {
                                if (!ty.IsEnum)
                                {
                                    if (!(ty == typeof(float)) && !(ty == typeof(double)))
                                    {
                                        if (!(ty == typeof(char)))
                                        {
                                            if (!ty.IsPrimitive)
                                            {
                                                if (!(ty == typeof(Vector2)))
                                                {
                                                    if (!(ty == typeof(Vector3)))
                                                    {
                                                        if (!(ty == typeof(Vector4)))
                                                        {
                                                            if (!(ty == typeof(Rect)))
                                                            {
                                                                if (!(ty == typeof(AnimationCurve)))
                                                                {
                                                                    if (!(ty == typeof(Bounds)))
                                                                    {
                                                                        if (!(ty == typeof(Gradient)))
                                                                        {
                                                                            if (!(ty == typeof(Quaternion)))
                                                                            {
                                                                                if (!(ty == typeof(Vector2Int)))
                                                                                {
                                                                                    if (!(ty == typeof(Vector3Int)))
                                                                                    {
                                                                                        return SerializedPropertyType.Generic;
                                                                                    }
                                                                                    return SerializedPropertyType.Vector3Int;
                                                                                }
                                                                                return SerializedPropertyType.Vector2Int;
                                                                            }
                                                                            return SerializedPropertyType.Quaternion;
                                                                        }
                                                                        return SerializedPropertyType.Gradient;
                                                                    }
                                                                    return SerializedPropertyType.Bounds;
                                                                }
                                                                return SerializedPropertyType.AnimationCurve;
                                                            }
                                                            return SerializedPropertyType.Rect;
                                                        }
                                                        return SerializedPropertyType.Vector4;
                                                    }
                                                    return SerializedPropertyType.Vector3;
                                                }
                                                return SerializedPropertyType.Vector2;
                                            }
                                            return SerializedPropertyType.Integer;
                                        }
                                        return SerializedPropertyType.Character;
                                    }
                                    return SerializedPropertyType.Float;
                                }
                                return SerializedPropertyType.Enum;
                            }
                            return SerializedPropertyType.LayerMask;
                        }
                        return SerializedPropertyType.ObjectReference;
                    }
                    return SerializedPropertyType.Color;
                }
                return SerializedPropertyType.String;
            }
            return SerializedPropertyType.Boolean;
        }
    }

    private Type Item
    {
        get
        {
            if (!ty.IsArray)
            {
                if (!ty.IsGenericType || !(ty.GetGenericTypeDefinition() == typeof(List<>)))
                {
                    return null;
                }
                return ty.GetGenericArguments()[0];
            }
            return ty.GetElementType();
        }
    }

    public bool isArray
    {
        get
        {
            if (!(Item != null))
            {
                return ty == typeof(string);
            }
            return true;
        }
    }

    public string arrayElementType => Item?.Name ?? "";

    public int arraySize
    {
        get
        {
            return (get() as IList)?.Count ?? 0;
        }
        set
        {
            List<object> list = Items();
            while (list.Count > Math.Max(0, value))
            {
                list.RemoveAt(list.Count - 1);
            }
            while (list.Count < value)
            {
                object item;
                if (list.Count <= 0)
                {
                    item = New();
                }
                else
                {
                    item = Twin(list[list.Count - 1]);
                }
                list.Add(item);
            }
            Put(list);
        }
    }

    public bool hasChildren => Kids().Any();

    public bool hasVisibleChildren => hasChildren;

    internal SerializedProperty(SerializedObject s, string name, string path, Type t, Func<object> g, Action<object> w)
    {
        so = s;
        this.name = name;
        propertyPath = path;
        ty = t;
        get = g;
        set = w;
    }

    public static SerializedProperty For(Star3D.Object o, string name, Type t, Func<object> get, Action<object> set, Field f)
    {
        return new SerializedProperty(new SerializedObject(o), name, name, t, get, set)
        {
            top = null,
            info = f
        };
    }

    private object New()
    {
        Type item = Item;
        if (!(item == typeof(string)))
        {
            if (!item.IsValueType)
            {
                if (!typeof(Star3D.Object).IsAssignableFrom(item) && !(item.GetConstructor(Type.EmptyTypes) == null))
                {
                    return Activator.CreateInstance(item);
                }
                return null;
            }
            return Activator.CreateInstance(item);
        }
        return "";
    }

    private static object Twin(object o)
    {
        if (o != null && !(o is Star3D.Object) && !(o is string) && !o.GetType().IsValueType)
        {
            return JsonUtility.FromJson(JsonUtility.ToJson(o), o.GetType());
        }
        return o;
    }

    private List<object> Items()
    {
        IList obj = get() as IList;
        return ((obj != null) ? obj.Cast<object>().ToList() : null) ?? new List<object>();
    }

    private void Put(List<object> l)
    {
        object obj;
        if (ty.IsArray)
        {
            Array array = Array.CreateInstance(Item, l.Count);
            for (int i = 0; i < l.Count; i++)
            {
                array.SetValue(l[i], i);
            }
            obj = array;
        }
        else
        {
            IList list = (IList)Activator.CreateInstance(ty);
            foreach (object item in l)
            {
                list.Add(item);
            }
            obj = list;
        }
        set(obj);
        so.dirty = true;
    }

    public SerializedProperty GetArrayElementAtIndex(int index)
    {
        return new SerializedProperty(so, "Element " + index, propertyPath + ".Array.data[" + index + "]", Item, () => ((IList)get())[index], (object v) =>
        {
            IList list = (IList)get();
            list[index] = v;
            set(list);
        });
    }

    public void InsertArrayElementAtIndex(int index)
    {
        List<object> list = Items();
        list.Insert(Math.Clamp(index, 0, list.Count), (list.Count > 0) ? Twin(list[Math.Clamp(index, 0, list.Count - 1)]) : New());
        Put(list);
    }

    public void DeleteArrayElementAtIndex(int index)
    {
        List<object> list = Items();
        list.RemoveAt(index);
        Put(list);
    }

    public bool MoveArrayElement(int srcIndex, int dstIndex)
    {
        List<object> list = Items();
        if (srcIndex < 0 || dstIndex < 0 || srcIndex >= list.Count || dstIndex >= list.Count)
        {
            return false;
        }
        object item = list[srcIndex];
        list.RemoveAt(srcIndex);
        list.Insert(dstIndex, item);
        Put(list);
        return true;
    }

    public void ClearArray()
    {
        Put(new List<object>());
    }

    /// Takes this row out of its list.
    public bool DeleteCommand()
    {
        if (Row() is not { } r) return false; r.list.DeleteArrayElementAtIndex(r.i); return true;
    }

    public SerializedProperty FindPropertyRelative(string relativePropertyPath)
    {
        SerializedProperty serializedProperty = this;
        string[] array = relativePropertyPath.Split('.');
        foreach (string n2 in array)
        {
            serializedProperty = serializedProperty.Kid(n2);
            if (serializedProperty == null)
            {
                return null;
            }
        }
        return serializedProperty;
    }

    private SerializedProperty Kid(string n)
    {
        if ((n == "Array.size" || n == "size") && Item != null)
        {
            return new SerializedProperty(so, "size", propertyPath + ".Array.size", typeof(int), () => arraySize, (object v) =>
            {
                arraySize = (int)v;
            });
        }
        Field field = Field.Of(ty).FirstOrDefault((Field x) => x.Name == n || x.Name.Equals(SerializedObject.Clean(n), StringComparison.OrdinalIgnoreCase));
        if (field != null)
        {
            return Of(field);
        }
        return null;
    }

    private SerializedProperty Of(Field f)
    {
        return new SerializedProperty(so, f.Name, propertyPath + "." + f.Name, f.Type, () =>
        {
            object obj = get();
            return (obj == null) ? null : f.Read(obj);
        }, (object v) =>
        {
            object obj = get();
            if (obj != null)
            {
                f.Write(obj, v);
                if (ty.IsValueType)
                {
                    set(obj);
                }
            }
        })
        {
            top = f
        };
    }

    internal IEnumerable<SerializedProperty> Kids()
    {
        if (propertyType == SerializedPropertyType.Generic && get() != null)
        {
            if (!(Item != null))
            {
                return (from f in Field.Of(ty)
                    where !f.Hidden
                    select f).Select(Of);
            }
            return Enumerable.Range(0, arraySize).Select(GetArrayElementAtIndex);
        }
        return Array.Empty<SerializedProperty>();
    }

    public bool NextVisible(bool enterChildren)
    {
        return Next(enterChildren);
    }

    public bool Next(bool enterChildren)
    {
        if (walk == null)
        {
            int num = 1;
            List<SerializedProperty> list = new List<SerializedProperty>(num);
            CollectionsMarshal.SetCount(list, num);
            CollectionsMarshal.AsSpan(list)[0] = this;
            walk = list;
            at = 0;
        }
        if (enterChildren && at >= 0 && at < walk.Count)
        {
            walk.InsertRange(at + 1, walk[at].Kids());
        }
        if (++at >= walk.Count)
        {
            return false;
        }
        SerializedProperty serializedProperty = walk[at];
        name = serializedProperty.name;
        propertyPath = serializedProperty.propertyPath;
        ty = serializedProperty.ty;
        get = serializedProperty.get;
        set = serializedProperty.set;
        Mixed = serializedProperty.Mixed;
        top = serializedProperty.top;
        return true;
    }

    public SerializedProperty Copy()
    {
        var c = (SerializedProperty)MemberwiseClone(); if (walk != null) c.walk = [.. walk]; return c;
    }

    public void Reset()
    {
        at = -1;
    }

    public IEnumerator GetEnumerator()
    {
        return Kids().GetEnumerator();
    }
}

public enum SerializedPropertyType
{
    Generic = -1,
    Integer = 0,
    Boolean = 1,
    Float = 2,
    String = 3,
    Color = 4,
    ObjectReference = 5,
    LayerMask = 6,
    Enum = 7,
    Vector2 = 8,
    Vector3 = 9,
    Vector4 = 10,
    Rect = 11,
    ArraySize = 12,
    Character = 13,
    AnimationCurve = 14,
    Bounds = 15,
    Gradient = 16,
    Quaternion = 17,
    Vector2Int = 20,
    Vector3Int = 21,
    RectInt = 22,
    BoundsInt = 23,
    ExposedReference = 18,
    FixedBufferSize = 19,
    ManagedReference = 24,
    Hash128 = 22 + 3
}

[Flags]
public enum SelectionMode
{
    Unfiltered = 0,
    TopLevel = 1,
    Deep = 2,
    ExcludePrefab = 4,
    Editable = 8,
    Assets = 0x10,
    DeepAssets = 0x20
}

public enum BuildTarget { NoTarget = -2, StandaloneOSX = 2, StandaloneWindows = 5, iOS = 9, Android = 13, StandaloneWindows64 = 19, WebGL = 20, WSAPlayer = 21, StandaloneLinux64 = 24, PS4 = 31, XboxOne = 33, tvOS = 37, Switch = 38, Stadia = 41, GameCoreXboxSeries = 42, GameCoreXboxOne = 43, PS5 = 44, EmbeddedLinux = 45, QNX = 46, VisionOS = 47 }

public static partial class AssetDatabase
{
    private static readonly Dictionary<string, string[]> kinds = new Dictionary<string, string[]>
    {
        ["texture"] = new string[12]
        {
            ".png", ".jpg", ".jpeg", ".webp", ".bmp", ".hdr", ".tga", ".psd", ".tif", ".tiff",
            ".exr", ".gif"
        },
        ["texture2d"] = new string[12]
        {
            ".png", ".jpg", ".jpeg", ".webp", ".bmp", ".hdr", ".tga", ".psd", ".tif", ".tiff",
            ".exr", ".gif"
        },
        ["sprite"] = new string[6] { ".png", ".jpg", ".jpeg", ".webp", ".tga", ".psd" },
        ["material"] = new string[1] { ".mat" },
        ["prefab"] = new string[1] { ".prefab" },
        ["gameobject"] = new string[5] { ".prefab", ".glb", ".gltf", ".fbx", ".obj" },
        ["model"] = new string[4] { ".glb", ".gltf", ".fbx", ".obj" },
        ["scene"] = new string[1] { ".scene" },
        ["script"] = new string[1] { ".cs" },
        ["monoscript"] = new string[1] { ".cs" },
        ["audioclip"] = new string[4] { ".wav", ".mp3", ".ogg", ".flac" },
        ["animationclip"] = new string[1] { ".anim" },
        ["animatorcontroller"] = new string[1] { ".controller" },
        ["shader"] = new string[2] { ".shader", ".shadergraph" },
        ["visualeffectasset"] = new string[1] { ".vfx" }, ["font"] = new string[3] { ".ttf", ".otf", ".ttc" },
        ["textasset"] = new string[8] { ".txt", ".json", ".csv", ".xml", ".md", ".yaml", ".bytes", ".html" },
        ["visualtreeasset"] = new string[1] { ".uxml" },
        ["stylesheet"] = new string[2] { ".uss", ".tss" },
        ["videoclip"] = new string[4] { ".mp4", ".webm", ".mkv", ".mov" }
    };

    private static string[] Files => EditorHost.files?.Invoke() ?? Array.Empty<string>();

    /// The pictures and materials that come with the engine, by the names Unity gives them.
    public static T GetBuiltinExtraResource<T>(string path) where T : Star3D.Object => GetBuiltinExtraResource(typeof(T), path) as T;
    public static Star3D.Object GetBuiltinExtraResource(Type type, string path)
    {
        var n = System.IO.Path.GetFileNameWithoutExtension(path); if (n == "Sprites-Default") n = "Default-Particle"; if (n is "Default-Diffuse" or "Default-Material" or "Lit") n = "Default-Material";
        return typeof(Star3D.Sprite).IsAssignableFrom(type) ? Star3D.UI.Skin.Names.Contains(n) ? Star3D.Assets.Get("builtin/UI/" + n) : null : Star3D.Assets.Get("builtin/" + n);
    }

    public static T LoadAssetAtPath<T>(string assetPath) where T : Star3D.Object
    {
        return LoadAssetAtPath(assetPath, typeof(T)) as T;
    }

    public static Star3D.Object LoadAssetAtPath(string assetPath, Type type)
    {
        if (assetPath != null && assetPath.StartsWith("ProjectSettings/")) return SettingsFile.At(assetPath);
        string text = EditorHost.guidOf?.Invoke(assetPath);
        if (text == null)
        {
            return null;
        }
        Asset asset = Assets.Get(text, type); if (asset is null) return null;
        if (type == typeof(GameObject) && asset is PrefabAsset prefab)
        {
            return prefab.Root;
        }
        if (type == typeof(Sprite) && asset is Texture2D texture2D)
        {
            return texture2D.sprites.FirstOrDefault();
        }
        if (!type.IsInstanceOfType(asset))
        {
            return LoadAllAssetRepresentationsAtPath(assetPath).FirstOrDefault(type.IsInstanceOfType);
        }
        return asset;
    }

    public static Star3D.Object LoadMainAssetAtPath(string assetPath)
    {
        return LoadAssetAtPath(assetPath, typeof(Star3D.Object));
    }

    /// Everything inside a file apart from the file itself: a model's clips, meshes, materials and avatar, a picture's sprites.
    public static Star3D.Object[] LoadAllAssetRepresentationsAtPath(string assetPath) => LoadAllAssetsAtPath(assetPath).Skip(1).ToArray();
    public static Star3D.Object[] LoadAllAssetsAtPath(string assetPath)
    {
        if (EditorHost.guidOf?.Invoke(assetPath) is { } mg && Assets.Get(mg) is ModelAsset model) return [model.Root, .. model.Parts.Values];
        Star3D.Object obj = LoadMainAssetAtPath(assetPath);
        if (obj is ScriptableObject { subs.Count: > 0 } wholeFile) return [wholeFile, .. wholeFile.subs.Where(s => s != null)];
        if (obj is Texture2D { sheet: not null } texture2D)
        {
            Star3D.Object obj2 = texture2D;
            IReadOnlyList<Sprite> sprites = texture2D.sprites;
            int num = 0;
            Star3D.Object[] array = new Star3D.Object[1 + sprites.Count];
            array[num] = obj2;
            num++;
            foreach (Sprite item in sprites)
            {
                array[num] = item;
                num++;
            }
            return array;
        }
        return (obj == null) ? Array.Empty<Star3D.Object>() : new Star3D.Object[1] { obj };
    }

    /// The file an object of a prefab or model belongs to. An object of a scene has none.
    static string Source(Star3D.Object o) { var g = o as GameObject ?? (o as Component)?.gameObject; return g is null || g == null ? null : g.transform.root.gameObject.assetGuid; }
    public static string GetAssetPath(Star3D.Object assetObject)
    {
        object obj;
        if (assetObject is Asset { guid: { } guid })
        {
            obj = EditorHost.pathOf?.Invoke(guid.Split('#')[0]) ?? "";
        }
        else
        {
            if (assetObject == null)
            {
                return "";
            }
            obj = Source(assetObject) is { } own ? EditorHost.pathOf?.Invoke(own.Split('#')[0]) : null;
            if (obj == null)
            {
                return "";
            }
        }
        return (string)obj;
    }

    public static string GUIDToAssetPath(string guid)
    {
        return EditorHost.pathOf?.Invoke(guid) ?? "";
    }

    public static string AssetPathToGUID(string path)
    {
        return EditorHost.guidOf?.Invoke(path) ?? "";
    }

    public static bool Contains(Star3D.Object obj)
    {
        return GetAssetPath(obj) != "";
    }

    public static string[] GetAllAssetPaths()
    {
        return Files;
    }

    public static bool IsValidFolder(string path)
    {
        return Directory.Exists(EditorHost.full(path));
    }

    public static string CreateFolder(string parentFolder, string newFolderName)
    {
        Directory.CreateDirectory(Path.Combine(EditorHost.full(parentFolder), newFolderName));
        Refresh();
        return parentFolder + "/" + newFolderName;
    }

    public static string[] GetSubFolders(string path)
    {
        if (!Directory.Exists(EditorHost.full(path)))
        {
            return Array.Empty<string>();
        }
        return (from d in Directory.GetDirectories(EditorHost.full(path))
            select path + "/" + Path.GetFileName(d)).ToArray();
    }

    public static string[] FindAssets(string filter, string[] searchInFolders = null)
    {
        string[] array = filter.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        IEnumerable<string> source = Files.Where((string f) => f.StartsWith("Assets/"));
        if (searchInFolders != null)
        {
            source = source.Where((string f) => searchInFolders.Any((string d) => f.StartsWith(d.TrimEnd('/') + "/")));
        }
        string[] array2 = array;
        foreach (string w in array2)
        {
            if (w.StartsWith("t:"))
            {
                string k = w.Substring(2).ToLowerInvariant();
                k = k.Substring(k.LastIndexOf('.') + 1);
                source = (kinds.TryGetValue(k, out var e) ? source.Where((string f) => e.Contains(Path.GetExtension(f).ToLowerInvariant())) : source.Where((string f) =>
                {
                    if (GameFiles.IsAsset(f))
                    {
                        Star3D.Object obj = LoadMainAssetAtPath(f);
                        if ((object)obj != null)
                        {
                            return Is(obj.GetType(), k);
                        }
                    }
                    return false;
                }));
            }
            else if (w.StartsWith("l:")) source = source.Where(f => GetLabels(new GUID(AssetPathToGUID(f))).Contains(w[2..], StringComparer.OrdinalIgnoreCase));
            else
            {
                source = source.Where((string f) => Path.GetFileNameWithoutExtension(f).Contains(w, StringComparison.OrdinalIgnoreCase));
            }
        }
        return (from g in source.Select(AssetPathToGUID)
            where g != ""
            select g).ToArray();
        static bool Is(Type t, string n)
        {
            while (t != null)
            {
                if (t.Name.Equals(n, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                t = t.BaseType;
            }
            return false;
        }
    }

    public static void CreateAsset(Star3D.Object asset, string path)
    {
        asset.name = System.IO.Path.GetFileNameWithoutExtension(path); AssetModificationProcessor.Making(path);
        EditorHost.store?.Invoke(asset, path);
        Refresh();
    }

    /// Keeps an object inside the file of another asset.
    public static void AddObjectToAsset(Star3D.Object objectToAdd, Star3D.Object assetObject) { if (assetObject is not ScriptableObject { guid: not null } main || main.guid.Contains('#')) throw new UnityException("Only the file of a ScriptableObject can hold other objects"); if (objectToAdd is not Asset a || a is PrefabAsset or Texture2D) throw new UnityException($"A {objectToAdd?.GetType().Name} can't be kept inside another file"); if (a.guid != null) return; main.AddSub(a); EditorHost.store?.Invoke(main, null); } public static void AddObjectToAsset(Star3D.Object objectToAdd, string path) => AddObjectToAsset(objectToAdd, LoadMainAssetAtPath(path) ?? throw new UnityException("There is no asset at " + path));
    public static void RemoveObjectFromAsset(Star3D.Object objectToRemove) { if (objectToRemove is not Asset { guid: { } g } a || g.IndexOf("#Sub/") is not (> 0 and var cut) || Assets.Get(g[..cut]) is not ScriptableObject main) return; main.subs.Remove(a); a.guid = null; EditorHost.store?.Invoke(main, null); }
    public static void SaveAssets()
    {
        EditorUtility.Clean();
    }

    public static void SaveAssetIfDirty(Star3D.Object o)
    {
        EditorHost.store?.Invoke(o, null);
    }

    public static void Refresh(ImportAssetOptions options = ImportAssetOptions.Default)
    {
        EditorHost.refresh?.Invoke(); AssetImporters.ScriptedImporter.Refresh();
    }

    public static void ImportAsset(string path, ImportAssetOptions options = ImportAssetOptions.Default)
    {
        string text = AssetPathToGUID(path);
        if (text != null && text.Length > 0)
        {
            Assets.Forget(text);
        }
        Refresh(); AssetImporters.ScriptedImporter.Refresh(path); PostImport.Again(path);
    }

    public static void WriteImportSettingsIfDirty(string path)
    {
        AssetImporter.GetAtPath(path)?.Save();
    }

    private static void Move_(string a, string b, bool copy)
    {
        string text = EditorHost.full(a);
        string text2 = EditorHost.full(b); if (!copy && !AssetModificationProcessor.Moving(a, b)) throw new IOException("A script of the project does not let this file move");
        Directory.CreateDirectory(Path.GetDirectoryName(text2));
        if (copy)
        {
            File.Copy(text, text2);
        }
        else
        {
            if (Directory.Exists(text))
            {
                Directory.Move(text, text2);
            }
            else
            {
                File.Move(text, text2);
            }
            if (File.Exists(text + ".meta"))
            {
                File.Move(text + ".meta", text2 + ".meta");
            }
        }
        Refresh();
    }

    public static string MoveAsset(string oldPath, string newPath)
    {
        try
        {
            Move_(oldPath, newPath, copy: false);
            return "";
        }
        catch (IOException ex)
        {
            return ex.Message;
        }
    }

    public static string RenameAsset(string pathName, string newName)
    {
        string extension = Path.GetExtension(pathName);
        return MoveAsset(pathName, pathName.Substring(0, pathName.LastIndexOf('/') + 1) + newName + (newName.EndsWith(extension) ? "" : extension));
    }

    public static bool CopyAsset(string path, string newPath)
    {
        try
        {
            Move_(path, newPath, copy: true);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    public static bool DeleteAsset(string path)
    {
        string text = EditorHost.full(path); if ((File.Exists(text) || Directory.Exists(text)) && !AssetModificationProcessor.Deleting(path)) { Refresh(); return !File.Exists(text) && !Directory.Exists(text); }
        if (Directory.Exists(text))
        {
            Directory.Delete(text, recursive: true);
        }
        else
        {
            if (!File.Exists(text))
            {
                return false;
            }
            File.Delete(text);
        }
        if (File.Exists(text + ".meta"))
        {
            File.Delete(text + ".meta");
        }
        Refresh();
        return true;
    }

    public static bool MoveAssetToTrash(string path)
    {
        if (EditorHost.trash == null) return DeleteAsset(path); var f = EditorHost.full(path); if (!File.Exists(f) && !Directory.Exists(f)) return false; EditorHost.trash(path); return !File.Exists(f) && !Directory.Exists(f);
    }

    public static string GenerateUniqueAssetPath(string path)
    {
        string extension = Path.GetExtension(path);
        int length = extension.Length;
        string value = path.Substring(0, path.Length - length);
        string text = path;
        int num = 1;
        while (File.Exists(EditorHost.full(text)))
        {
            text = $"{value} {num}{extension}";
            num++;
        }
        return text;
    }

    public static void StartAssetEditing()
    {
    }

    public static void StopAssetEditing()
    {
    }

    public static string[] GetDependencies(string pathName, bool recursive = true)
    {
        string t = (File.Exists(EditorHost.full(pathName)) ? File.ReadAllText(EditorHost.full(pathName)) : "");
        return Files.Where((string f) =>
        {
            if (!(f == pathName))
            {
                string text = AssetPathToGUID(f);
                if (text != null && text.Length > 0)
                {
                    return t.Contains(text);
                }
                return false;
            }
            return true;
        }).ToArray();
    }

    public static bool OpenAsset(Star3D.Object target)
    {
        EditorHost.open?.Invoke(target);
        return true;
    }
}

public partial class EditorWindow : ScriptableObject
{
    internal static readonly List<EditorWindow> open = new List<EditorWindow>();

    public static IReadOnlyList<EditorWindow> Opened => open;

    public GUIContent titleContent { get; set; } = new GUIContent("");

    public Vector2 minSize { get; set; }

    public Vector2 maxSize { get; set; }

    public Rect position { get; set; } = new Rect(0f, 0f, 400f, 600f);

    public bool maximized { get; set; }

    /// The windows that OnGUI opens with GUI.Window stand between these two. They are drawn above all the rest.
    protected void BeginWindows() { }

    protected void EndWindows() { }

    public bool wantsMouseMove { get; set; }

    /// Set by the editor: the window that was touched last and can still be seen.
    internal static Func<EditorWindow> front; public static EditorWindow focusedWindow => front != null ? front() : open.LastOrDefault();

    /// Stands over the editor for a moment instead of beside the other panels.
    internal bool floats;

    public static T GetWindow<T>(bool utility = false, string title = null, bool focus = true) where T : EditorWindow
    {
        return (T)GetWindow(typeof(T), utility, title);
    }

    public static T GetWindow<T>(string title) where T : EditorWindow
    {
        return (T)GetWindow(typeof(T), utility: false, title);
    }

    public static EditorWindow GetWindow(Type t, bool utility = false, string title = null)
    {
        EditorWindow editorWindow = open.FirstOrDefault((EditorWindow x) => x.GetType() == t) ?? ((EditorWindow)ScriptableObject.CreateInstance(t));
        if (title != null)
        {
            editorWindow.titleContent = new GUIContent(title);
        }
        else if (editorWindow.titleContent.text == "")
        {
            editorWindow.titleContent = new GUIContent((Attribute.GetCustomAttribute(t, typeof(EditorWindowTitleAttribute)) as EditorWindowTitleAttribute)?.title ?? ObjectNames.NicifyVariableName(t.Name));
        }
        if (utility) editorWindow.floats = true; editorWindow.Show();
        return editorWindow;
    }

    public static T CreateWindow<T>(string title = null) where T : EditorWindow
    {
        T val = (T)ScriptableObject.CreateInstance(typeof(T));
        val.titleContent = new GUIContent(title ?? ObjectNames.NicifyVariableName(typeof(T).Name));
        val.Show();
        return val;
    }

    public static bool HasOpenInstances<T>()
    {
        return open.OfType<T>().Any();
    }

    public void Show()
    {
        if (!open.Contains(this))
        {
            open.Add(this);
            Editor.Call(this, "OnEnable");
        }
        EditorHost.show?.Invoke(this);
    }

    public void ShowUtility()
    {
        floats = true; Show();
    }

    public void ShowPopup()
    {
        floats = true; Show();
    }

    public void ShowModal()
    {
        floats = true; Show();
    }

    public void Focus()
    {
        Show();
    }

    /// Comes back with a project that is opened again.
    internal void Restore_() { if (open.Contains(this)) return; open.Add(this); Editor.Call(this, "OnEnable"); }

    /// The window goes on as an object of the newly built scripts, with the values it had.
    internal static EditorWindow Renewed(EditorWindow old) { int at = open.IndexOf(old); if (at < 0) return null; string json = null; try { json = EditorJsonUtility.ToJson(old); } catch (Exception e) { Debug.LogException(e); } old.ClosePage(); Editor.Call(old, "OnDisable"); var t = Types.Every.FirstOrDefault(x => x.FullName == old.GetType().FullName) ?? (old.GetType().Assembly == typeof(EditorWindow).Assembly ? old.GetType() : null); if (t == null || !typeof(EditorWindow).IsAssignableFrom(t)) { open.RemoveAt(at); return null; }
        var w = (EditorWindow)CreateInstance(t); if (json != null) try { EditorJsonUtility.FromJsonOverwrite(json, w); } catch (Exception e) { Debug.LogException(e); } w.titleContent = old.titleContent; w.minSize = old.minSize; w.maxSize = old.maxSize; w.position = old.position; w.floats = old.floats; open[at] = w; Editor.Call(w, "OnEnable"); return w; }

    public void Close()
    {
        ClosePage(); if (open.Remove(this))
        {
            EditorHost.close?.Invoke(this);
            Editor.Call(this, "OnDisable");
            Editor.Call(this, "OnDestroy");
        }
    }

    public void Repaint()
    {
        EditorHost.repaint?.Invoke();
    }

    public void ShowNotification(GUIContent notification)
    {
        EditorHost.toast?.Invoke(notification.text);
    }

    public void RemoveNotification()
    {
    }
}



public static partial class EditorUtility
{
    public static void SetDirty(Star3D.Object target)
    {
        Dirt(target);
        EditorHost.store?.Invoke(target, null);
        EditorHost.dirty?.Invoke();
    }

    public static bool IsPersistent(Star3D.Object target)
    {
        return AssetDatabase.Contains(target);
    }

    public static bool DisplayDialog(string title, string message, string ok, string cancel = "")
    {
        return EditorHost.ask?.Invoke(title, message, ok, cancel) ?? throw new Waiting();
    }

    public static int DisplayDialogComplex(string title, string message, string ok, string cancel, string alt)
    {
        return (!DisplayDialog(title, message, ok, cancel)) ? 1 : 0;
    }

    public static string SaveFilePanelInProject(string title, string defaultName, string extension, string message)
    {
        string text2 = EditorHost.askName?.Invoke(title, defaultName, message) ?? throw new Waiting();
        if (!(text2 == ""))
        {
            return "Assets/" + text2.Replace("Assets/", "") + (text2.EndsWith("." + extension) ? "" : ("." + extension));
        }
        return "";
    }

    public static void DisplayProgressBar(string title, string info, float progress)
    {
        EditorHost.wait?.Invoke(title, info, progress, false);
    }

    public static bool DisplayCancelableProgressBar(string title, string info, float progress)
    {
        return EditorHost.wait?.Invoke(title, info, progress, true) ?? false;
    }

    public static void ClearProgressBar()
    {
        EditorHost.wait?.Invoke(null, null, 0, false);
    }

    public static void CopySerialized(Star3D.Object source, Star3D.Object dest)
    {
        Field[] array = Field.Of(source.GetType());
        foreach (Field field in array)
        {
            field.Write(dest, field.Read(source));
        }
    }

    public static void FocusProjectWindow()
    {
    }

    public static void RequestScriptReload()
    {
        EditorHost.refresh?.Invoke();
    }

    public static void OpenWithDefaultApp(string fileName)
    {
        EditorHost.open?.Invoke(AssetDatabase.LoadMainAssetAtPath(fileName));
    }

    public static string FormatBytes(long bytes)
    {
        if (bytes > 1048576)
        {
            return $"{(double)bytes / 1048576.0:0.0} MB";
        }
        return $"{(double)bytes / 1024.0:0.0} KB";
    }

    public static GameObject CreateGameObjectWithHideFlags(string name, HideFlags flags, params Type[] components)
    {
        GameObject gameObject = new GameObject(name);
        foreach (Type t2 in components)
        {
            gameObject.AddComponent(t2);
        }
        return gameObject;
    }
}

public enum ImportAssetOptions
{ Default = 0, ForceUpdate = 1, ForceSynchronousImport = 8, ImportRecursive = 256, DontDownloadFromCacheServer = 8192, ForceUncompressedImport = 16384
}

public enum InteractionMode
{
    AutomatedAction,
    UserAction
}

public sealed class Waiting : Exception
{
}

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class MenuItem : Attribute
{
    public string menuItem;

    public bool validate;

    public int priority;

    public MenuItem(string itemName) : this(itemName, false, 1000) { }

    public MenuItem(string itemName, bool isValidateFunction) : this(itemName, isValidateFunction, 1000) { }

    public MenuItem(string itemName, bool isValidateFunction, int priority) { menuItem = itemName; validate = isValidateFunction; this.priority = priority; }
}

public static partial class EditorGUI
{
    public sealed class DisabledScope : GUI.Scope
    {
        public DisabledScope(bool disabled)
            : base(EndDisabledGroup)
        {
            BeginDisabledGroup(disabled);
        }
    }

    public sealed class DisabledGroupScope : GUI.Scope
    {
        public DisabledGroupScope(bool disabled)
            : base(EndDisabledGroup)
        {
            BeginDisabledGroup(disabled);
        }
    }

    public sealed class IndentLevelScope : GUI.Scope
    {
        public IndentLevelScope(int increment = 1)
            : base(() =>
            {
                indentLevel -= increment;
            })
        {
            indentLevel += increment;
        }
    }

    public sealed class ChangeCheckScope : GUI.Scope
    {
        private bool? r;

        public bool changed
        {
            get
            {
                bool valueOrDefault = r == true;
                if (!r.HasValue)
                {
                    valueOrDefault = EndChangeCheck();
                    r = valueOrDefault;
                    return valueOrDefault;
                }
                return valueOrDefault;
            }
        }

        public ChangeCheckScope()
            : base(() =>
            {
            })
        {
            BeginChangeCheck();
        }
    }

    private static readonly Stack<bool> checks = new Stack<bool>();

    private static readonly Stack<bool> offs = new Stack<bool>();

    public static int indentLevel { get; set; }

    public static bool showMixedValue { get; set; }

    public static void BeginChangeCheck()
    {
        checks.Push(GUI.changed);
        GUI.changed = false;
    }

    public static bool EndChangeCheck()
    {
        bool changed = GUI.changed;
        GUI.changed |= checks.Count > 0 && checks.Pop();
        return changed;
    }

    public static void BeginDisabledGroup(bool disabled)
    {
        offs.Push(GUI.enabled);
        GUI.enabled &= !disabled;
    }

    public static void EndDisabledGroup()
    {
        if (offs.Count > 0)
        {
            GUI.enabled = offs.Pop();
        }
    }

    private static T A<T>(Rect r, Func<T> f)
    {
        Form now = Form.Now;
        if (now == null)
        {
            return f();
        }
        return now.At(r, f);
    }

    public static GUIContent BeginProperty(Rect totalPosition, GUIContent label, SerializedProperty property)
    {
        return label ?? new GUIContent(property.displayName);
    }

    public static void EndProperty()
    {
    }

    static GUIStyle prefix;

    public static Rect PrefixLabel(Rect totalPosition, GUIContent l)
    {
        A(new Rect(totalPosition.x, totalPosition.y, EditorGUIUtility.labelWidth, totalPosition.height), () =>
        {
            Form.Now?.Label(l, prefix ??= new GUIStyle(EditorStyles.label) { normal = { textColor = new Color(.67f, .7f, .73f) } });
            return 0;
        });
        return new Rect(totalPosition.x + EditorGUIUtility.labelWidth, totalPosition.y, totalPosition.width - EditorGUIUtility.labelWidth, totalPosition.height);
    }

    public static Rect PrefixLabel(Rect totalPosition, int id, GUIContent label)
    {
        return PrefixLabel(totalPosition, label);
    }

    public static Rect IndentedRect(Rect source)
    {
        return new Rect(source.x + (float)(indentLevel * 15), source.y, source.width - (float)(indentLevel * 15), source.height);
    }

    public static float GetPropertyHeight(SerializedProperty property, bool includeChildren = true)
    {
        var p = property;
        return 20 * (1 + ((p.isExpanded & includeChildren) ? p.Kids().Count() : 0));
    }

    public static float GetPropertyHeight(SerializedProperty property, GUIContent label, bool includeChildren = true)
    {
        return GetPropertyHeight(property, includeChildren);
    }

    public static bool PropertyField(Rect position, SerializedProperty property, bool includeChildren = false)
    {
        return A(position, () => EditorGUILayout.PropertyField(property, includeChildren));
    }

    public static bool PropertyField(Rect position, SerializedProperty property, GUIContent label, bool includeChildren = false)
    {
        return A(position, () => EditorGUILayout.PropertyField(property, label, includeChildren));
    }

    public static void LabelField(Rect position, string label)
    {
        A(position, () =>
        {
            EditorGUILayout.LabelField(label);
            return 0;
        });
    }

    public static void LabelField(Rect position, GUIContent label)
    {
        LabelField(position, label.text);
    }

    public static void LabelField(Rect position, string label, string label2)
    {
        A(position, () =>
        {
            EditorGUILayout.LabelField(label, label2);
            return 0;
        });
    }

    public static void LabelField(Rect position, string label, GUIStyle style)
    {
        A(position, () =>
        {
            EditorGUILayout.LabelField(label, style);
            return 0;
        });
    }

    public static int IntField(Rect position, int value)
    {
        return A(position, () => EditorGUILayout.IntField(value));
    }

    public static int IntField(Rect position, string label, int value)
    {
        return A(position, () => EditorGUILayout.IntField(label, value));
    }

    public static float FloatField(Rect position, float value)
    {
        return A(position, () => EditorGUILayout.FloatField(value));
    }

    public static float FloatField(Rect position, string label, float value)
    {
        return A(position, () => EditorGUILayout.FloatField(label, value));
    }

    public static float FloatField(Rect position, GUIContent label, float value)
    {
        return FloatField(position, label.text, value);
    }

    public static string TextField(Rect position, string text)
    {
        return A(position, () => EditorGUILayout.TextField(text));
    }

    public static string TextField(Rect position, string label, string text)
    {
        return A(position, () => EditorGUILayout.TextField(label, text));
    }

    public static string TextArea(Rect position, string text)
    {
        return A(position, () => EditorGUILayout.TextArea(text));
    }

    public static bool Toggle(Rect position, bool value)
    {
        return A(position, () => EditorGUILayout.Toggle(value));
    }

    public static bool Toggle(Rect position, string label, bool value)
    {
        return A(position, () => EditorGUILayout.Toggle(label, value));
    }

    public static bool ToggleLeft(Rect position, string label, bool value)
    {
        return A(position, () => EditorGUILayout.ToggleLeft(label, value));
    }

    public static float Slider(Rect position, float value, float leftValue, float rightValue)
    {
        return A(position, () => EditorGUILayout.Slider(value, leftValue, rightValue));
    }

    public static float Slider(Rect position, string label, float value, float leftValue, float rightValue)
    {
        return A(position, () => EditorGUILayout.Slider(label, value, leftValue, rightValue));
    }

    public static float Slider(Rect position, GUIContent label, float value, float leftValue, float rightValue)
    {
        return Slider(position, label.text, value, leftValue, rightValue);
    }

    public static void Slider(Rect position, SerializedProperty property, float leftValue, float rightValue, GUIContent label)
    {
        property.floatValue = Slider(position, label.text, property.floatValue, leftValue, rightValue);
    }

    public static void Slider(Rect position, SerializedProperty property, float leftValue, float rightValue)
    {
        Slider(position, property, leftValue, rightValue, new GUIContent(property.displayName));
    }

    public static int IntSlider(Rect position, string label, int value, int leftValue, int rightValue)
    {
        return A(position, () => EditorGUILayout.IntSlider(label, value, leftValue, rightValue));
    }

    public static int IntSlider(Rect position, GUIContent label, int value, int leftValue, int rightValue)
    {
        return IntSlider(position, label.text, value, leftValue, rightValue);
    }

    public static void IntSlider(Rect position, SerializedProperty property, int leftValue, int rightValue, GUIContent label)
    {
        property.intValue = IntSlider(position, label.text, property.intValue, leftValue, rightValue);
    }

    public static void MinMaxSlider(Rect position, string label, ref float minValue, ref float maxValue, float minLimit, float maxLimit)
    {
        float x = minValue;
        float y = maxValue;
        A(position, () =>
        {
            EditorGUILayout.MinMaxSlider(label, ref x, ref y, minLimit, maxLimit);
            return 0;
        });
        minValue = x;
        maxValue = y;
    }

    public static void MinMaxSlider(Rect position, ref float minValue, ref float maxValue, float minLimit, float maxLimit)
    {
        MinMaxSlider(position, "", ref minValue, ref maxValue, minLimit, maxLimit);
    }

    public static void MinMaxSlider(Rect position, GUIContent label, ref float minValue, ref float maxValue, float minLimit, float maxLimit)
    {
        MinMaxSlider(position, label.text, ref minValue, ref maxValue, minLimit, maxLimit);
    }

    public static int Popup(Rect position, int selectedIndex, string[] displayedOptions)
    {
        return A(position, () => EditorGUILayout.Popup(selectedIndex, displayedOptions));
    }

    public static int Popup(Rect position, string label, int selectedIndex, string[] displayedOptions)
    {
        return A(position, () => EditorGUILayout.Popup(label, selectedIndex, displayedOptions));
    }

    public static Enum EnumPopup(Rect position, Enum selected)
    {
        return A(position, () => EditorGUILayout.EnumPopup(selected));
    }

    public static Enum EnumPopup(Rect position, string label, Enum selected)
    {
        return A(position, () => EditorGUILayout.EnumPopup(label, selected));
    }

    public static Color ColorField(Rect position, Color value)
    {
        return A(position, () => EditorGUILayout.ColorField(value));
    }

    public static Color ColorField(Rect position, string label, Color value)
    {
        return A(position, () => EditorGUILayout.ColorField(label, value));
    }

    public static Vector2 Vector2Field(Rect position, string label, Vector2 value)
    {
        return A(position, () => EditorGUILayout.Vector2Field(label, value));
    }

    public static Vector3 Vector3Field(Rect position, string label, Vector3 value)
    {
        return A(position, () => EditorGUILayout.Vector3Field(label, value));
    }

    public static AnimationCurve CurveField(Rect position, string label, AnimationCurve value)
    {
        return A(position, () => EditorGUILayout.CurveField(label, value));
    }

    public static Star3D.Object ObjectField(Rect position, Star3D.Object obj, Type objType, bool allowSceneObjects)
    {
        return A(position, () => EditorGUILayout.ObjectField(obj, objType, allowSceneObjects));
    }

    public static Star3D.Object ObjectField(Rect position, string label, Star3D.Object obj, Type objType, bool allowSceneObjects)
    {
        return A(position, () => EditorGUILayout.ObjectField(label, obj, objType, allowSceneObjects));
    }

    public static void ObjectField(Rect position, SerializedProperty property, GUIContent label)
    {
        PropertyField(position, property, label);
    }

    public static bool Foldout(Rect position, bool foldout, string content, bool toggleOnLabelClick = true)
    {
        return A(position, () => EditorGUILayout.Foldout(foldout, content));
    }

    public static bool Foldout(Rect position, bool foldout, GUIContent content, bool toggleOnLabelClick = true)
    {
        return Foldout(position, foldout, content.text);
    }

    public static string TagField(Rect position, string tag)
    {
        return A(position, () => EditorGUILayout.TagField(tag));
    }

    public static string TagField(Rect position, GUIContent label, string tag)
    {
        return A(position, () => EditorGUILayout.TagField(label.text, tag));
    }

    public static int LayerField(Rect position, string label, int layer)
    {
        return A(position, () => EditorGUILayout.LayerField(label, layer));
    }

    public static void HelpBox(Rect position, string message, MessageType type)
    {
        A(position, () =>
        {
            EditorGUILayout.HelpBox(message, type);
            return 0;
        });
    }

    public static void ProgressBar(Rect position, float value, string text)
    {
        if (GuiPaint.pen != null) { GuiPaint.Fill(position, new Color(.1f, .11f, .13f), 4); GuiPaint.Fill(new Rect(position.x, position.y, position.width * Mathf.Clamp01(value), position.height), new Color(.13f, .52f, .45f), 4); GUI.Label(position, text, new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter }); return; }
        A(position, () =>
        {
            Form.Now?.Add("progress", text, value);
            return 0;
        });
    }

    public static void DrawRect(Rect rect, Color color)
    {
        if (GuiPaint.pen != null) { GuiPaint.Fill(rect, color); return; }
        if (Form.On && (rect.height > 3f && rect.width > 3f)) Form.Now.Ask();
        A(rect, () =>
        {
            Form.Cell cell = Form.Now?.Add("line", "");
            if (cell != null)
            {
                cell.tint = color;
            }
            return 0;
        });
    }

    public static void DrawTextureTransparent(Rect position, Texture image)
    {
        DrawPreviewTexture(position, image);
    }

    public static void DrawPreviewTexture(Rect position, Texture t)
    {
        if (GuiPaint.pen != null) { GUI.DrawTexture(position, t); return; }
        A(position, () =>
        {
            Form.Cell cell = Form.Now?.Add("image", "");
            if (cell != null)
            {
                cell.image = t;
                cell.max = position.height;
            }
            return 0;
        });
    }

    public static void DropShadowLabel(Rect position, string text)
    {
        LabelField(position, text);
    }
}

public static partial class EditorStyles
{
    public static GUIStyle label { get; } = S("label");

    public static GUIStyle boldLabel { get; } = S("boldLabel", FontStyle.Bold);

    public static GUIStyle largeLabel { get; } = S("largeLabel", FontStyle.Normal, 18);

    public static GUIStyle miniLabel { get; } = S("miniLabel", FontStyle.Normal, 10);

    public static GUIStyle miniBoldLabel { get; } = S("miniBoldLabel", FontStyle.Bold, 10);

    public static GUIStyle centeredGreyMiniLabel { get; } = new GUIStyle
    {
        name = "greyMini",
        fontSize = 10,
        alignment = TextAnchor.MiddleCenter
    };

    public static GUIStyle wordWrappedLabel { get; } = S("label");

    public static GUIStyle wordWrappedMiniLabel { get; } = S("miniLabel", FontStyle.Normal, 10);

    public static GUIStyle helpBox { get; } = S("helpBox");

    public static GUIStyle foldout { get; } = S("foldout");

    public static GUIStyle foldoutHeader { get; } = S("foldout", FontStyle.Bold);

    public static GUIStyle toolbar { get; } = S("toolbar");

    public static GUIStyle toolbarButton { get; } = S("toolbarButton");

    public static GUIStyle toolbarDropDown { get; } = S("toolbarButton");

    public static GUIStyle miniButton { get; } = S("miniButton");

    public static GUIStyle miniButtonLeft { get; } = S("miniButton");

    public static GUIStyle miniButtonMid { get; } = S("miniButton");

    public static GUIStyle miniButtonRight { get; } = S("miniButton");

    public static GUIStyle textField { get; } = S("textField");

    public static GUIStyle textArea { get; } = S("textArea");

    public static GUIStyle popup { get; } = S("popup");

    public static GUIStyle linkLabel { get; } = S("link");

    public static GUIStyle inspectorDefaultMargins { get; } = S("none");

    static EditorStyles()
    {
        static void B(GUIStyle s, float back, int x, int y, TextAnchor a = TextAnchor.MiddleCenter) { s.normal.back = s.focused.back = new Color(back, back + .02f, back + .05f); s.hover.back = new Color(back + .04f, back + .06f, back + .09f); s.active.back = new Color(back + .08f, back + .1f, back + .13f); s.onNormal.back = s.onActive.back = new Color(.14f, .42f, .4f); s.padding = new RectOffset(x, x, y, y); s.alignment = a; }
        helpBox.normal.back = new Color(.1f, .11f, .13f, .7f); helpBox.padding = new RectOffset(6, 6, 6, 6); helpBox.margin = new RectOffset(4, 4, 3, 3); helpBox.wordWrap = true;
        wordWrappedLabel.wordWrap = wordWrappedMiniLabel.wordWrap = true; toolbar.normal.back = new Color(.14f, .16f, .18f); toolbar.fixedHeight = 34f; toolbar.stretchWidth = true;
        foreach (GUIStyle b in new[] { toolbarButton, toolbarDropDown, miniButton, miniButtonLeft, miniButtonMid, miniButtonRight }) B(b, .18f, 9, 7);
        B(textField, .08f, 6, 6, TextAnchor.MiddleLeft); B(textArea, .08f, 6, 6, TextAnchor.UpperLeft); textArea.wordWrap = true; B(popup, .18f, 8, 7, TextAnchor.MiddleLeft);
        linkLabel.normal.textColor = new Color(.42f, .66f, .96f);
    }

    private static GUIStyle S(string n, FontStyle f = FontStyle.Normal, int size = 0)
    {
        return new GUIStyle
        {
            name = n,
            fontStyle = f,
            fontSize = size
        };
    }
}

[AttributeUsage(AttributeTargets.Class)]
public sealed class InitializeOnLoadAttribute : Attribute
{
}

public static partial class EditorGUILayout
{
    public sealed class HorizontalScope : GUI.Scope
    {
        public Rect rect => full;

        public HorizontalScope(params GUILayoutOption[] options)
            : base(EndHorizontal)
        {
            BeginHorizontal(options);
        }

        public HorizontalScope(GUIStyle style, params GUILayoutOption[] options)
            : base(EndHorizontal)
        {
            BeginHorizontal(style, options);
        }
    }

    public sealed class VerticalScope : GUI.Scope
    {
        public Rect rect => full;

        public VerticalScope(params GUILayoutOption[] options)
            : base(EndVertical)
        {
            BeginVertical(options);
        }

        public VerticalScope(GUIStyle style, params GUILayoutOption[] options)
            : base(EndVertical)
        {
            BeginVertical(style, options);
        }

        public VerticalScope(string s, params GUILayoutOption[] o)
            : base(EndVertical)
        {
            BeginVertical(s, o);
        }
    }

    public sealed class ScrollViewScope : GUI.Scope
    {
        public Vector2 scrollPosition;

        public ScrollViewScope(Vector2 p, params GUILayoutOption[] options)
            : base(EndScrollView)
        {
            scrollPosition = p;
            BeginScrollView(p, options);
        }
    }

    private static readonly string N = "";

    private static readonly Dictionary<string, bool> folds = new Dictionary<string, bool>();

    private static readonly Rect full = new Rect(0f, 0f, 320f, 18f);

    private static int rects;

    private static Form F => Form.Now ?? throw new InvalidOperationException("EditorGUILayout works only while the editor draws an inspector or a window");

    private static T V<T>(string l, T v, GUILayoutOption[] o = null)
    {
        return F.Take("value", l, v, typeof(T), o);
    }

    public static bool PropertyField(SerializedProperty property, bool includeChildren = true, params GUILayoutOption[] options)
    {
        var p = property; bool kids = includeChildren; var o = options;
        return PropertyField(p, new GUIContent(p.displayName, p.tooltip), kids, o);
    }

    public static bool PropertyField(SerializedProperty property, params GUILayoutOption[] options)
    {
        return PropertyField(property, includeChildren: true, options);
    }

    public static bool PropertyField(SerializedProperty property, GUIContent label, params GUILayoutOption[] options)
    {
        return PropertyField(property, label, includeChildren: true, options);
    }

    public static bool PropertyField(SerializedProperty property, GUIContent label, bool includeChildren, params GUILayoutOption[] options)
    {
        var p = property; var l = label; bool kids = includeChildren; var o = options;
        if (l == null)
        {
            l = new GUIContent(p.displayName);
        }
        Field top = p.top;
        if (top != null && p.depth == 0 && l.text == p.displayName)
        {
            Form.Cell cell = F.Add("field", p.name, null, null, o);
            cell.target = p.serializedObject.targetObjects;
            cell.field = top.Name;
            return p.isExpanded;
        }
        object boxedValue = p.boxedValue;
        if ((p.propertyType == SerializedPropertyType.Generic && !p.isArray && p.hasChildren) & kids)
        {
            p.isExpanded = Foldout(p.isExpanded, l.text);
            if (p.isExpanded)
            {
                EditorGUI.indentLevel++;
                foreach (SerializedProperty item in p.Kids())
                {
                    PropertyField(item, true);
                }
                EditorGUI.indentLevel--;
            }
            return p.isExpanded;
        }
        Form.Cell cell2 = F.Add("value", l.text, boxedValue, p.Type, o);
        cell2.tip = l.tooltip;
        RangeAttribute rangeAttribute = p.top?.Get<RangeAttribute>();
        if (rangeAttribute != null)
        {
            cell2.min = rangeAttribute.min;
            cell2.max = rangeAttribute.max;
            cell2.kind = "slider";
        }
        if (!object.Equals(cell2.value, boxedValue))
        {
            p.boxedValue = cell2.value;
        }
        return p.isExpanded;
    }

    public static void LabelField(string t, params GUILayoutOption[] options)
    {
        F.Label(new GUIContent(t), EditorStyles.label, options);
    }

    public static void LabelField(GUIContent t, params GUILayoutOption[] options)
    {
        F.Label(t, EditorStyles.label, options);
    }

    public static void LabelField(string label, GUIStyle style, params GUILayoutOption[] options)
    {
        F.Label(new GUIContent(label), style, options);
    }

    public static void LabelField(GUIContent label, GUIStyle style, params GUILayoutOption[] options)
    {
        F.Label(label, style, options);
    }

    public static void LabelField(string label, string label2, params GUILayoutOption[] options)
    {
        F.Add("pair", label, null, null, options).text = label2 ?? "";
    }

    public static void LabelField(GUIContent label, GUIContent label2, params GUILayoutOption[] options)
    {
        LabelField(label.text, label2.text, options);
    }

    public static void PrefixLabel(string label)
    {
        LabelField(label);
    }

    public static void SelectableLabel(string text, params GUILayoutOption[] options)
    {
        LabelField(text, options);
    }

    public static int IntField(string label, int value, params GUILayoutOption[] options)
    {
        return V(label, value, options);
    }

    public static int IntField(GUIContent label, int value, params GUILayoutOption[] options)
    {
        return V(L(label), value, options);
    }

    public static int IntField(int value, params GUILayoutOption[] options)
    {
        return V(N, value, options);
    }

    public static int DelayedIntField(string label, int value, params GUILayoutOption[] options)
    {
        return V(label, value, options);
    }

    public static long LongField(string label, long value, params GUILayoutOption[] options)
    {
        return V(label, value, options);
    }

    public static float FloatField(string label, float value, params GUILayoutOption[] options)
    {
        return V(label, value, options);
    }

    public static float FloatField(GUIContent label, float value, params GUILayoutOption[] options)
    {
        return V(L(label), value, options);
    }

    public static float FloatField(float value, params GUILayoutOption[] options)
    {
        return V(N, value, options);
    }

    public static float DelayedFloatField(string label, float value, params GUILayoutOption[] options)
    {
        return V(label, value, options);
    }

    public static double DoubleField(string label, double value, params GUILayoutOption[] options)
    {
        return V(label, value, options);
    }

    public static string TextField(string label, string text, params GUILayoutOption[] options)
    {
        return V(label, text ?? "", options) ?? "";
    }

    public static string TextField(GUIContent label, string text, params GUILayoutOption[] options)
    {
        return TextField(L(label), text, options);
    }

    public static string TextField(string text, params GUILayoutOption[] options)
    {
        return V(N, text ?? "", options) ?? "";
    }

    public static string DelayedTextField(string label, string text, params GUILayoutOption[] options)
    {
        return TextField(label, text, options);
    }

    public static string PasswordField(string label, string password, params GUILayoutOption[] options)
    {
        return F.Take("password", label, password ?? "", typeof(string), options);
    }

    public static string TextArea(string text, params GUILayoutOption[] options)
    {
        return F.Take("area", N, text ?? "", typeof(string), options) ?? "";
    }

    public static string TextArea(string text, GUIStyle style, params GUILayoutOption[] options)
    {
        return TextArea(text, options);
    }

    public static bool Toggle(string label, bool value, params GUILayoutOption[] options)
    {
        return V(label, value, options);
    }

    public static bool Toggle(GUIContent label, bool value, params GUILayoutOption[] options)
    {
        return V(L(label), value, options);
    }

    public static bool Toggle(bool value, params GUILayoutOption[] options)
    {
        return V(N, value, options);
    }

    public static bool ToggleLeft(string label, bool value, params GUILayoutOption[] options)
    {
        return F.Take("toggle", label, value, typeof(bool), options);
    }

    public static bool ToggleLeft(GUIContent label, bool value, params GUILayoutOption[] options)
    {
        return ToggleLeft(L(label), value, options);
    }

    public static float Slider(string label, float value, float leftValue, float rightValue, params GUILayoutOption[] options)
    {
        return F.Take("slider", label, value, typeof(float), options, (Form.Cell c) =>
        {
            c.min = leftValue;
            c.max = rightValue;
        });
    }

    public static float Slider(GUIContent label, float value, float leftValue, float rightValue, params GUILayoutOption[] options)
    {
        return Slider(L(label), value, leftValue, rightValue, options);
    }

    public static float Slider(float value, float leftValue, float rightValue, params GUILayoutOption[] options)
    {
        return Slider(N, value, leftValue, rightValue, options);
    }

    public static void Slider(SerializedProperty property, float leftValue, float rightValue, params GUILayoutOption[] options)
    {
        property.floatValue = Slider(property.displayName, property.floatValue, leftValue, rightValue, options);
    }

    public static int IntSlider(string label, int value, int leftValue, int rightValue, params GUILayoutOption[] options)
    {
        return F.Take("slider", label, value, typeof(int), options, (Form.Cell c) =>
        {
            c.min = leftValue;
            c.max = rightValue;
        });
    }

    public static int IntSlider(GUIContent label, int value, int leftValue, int rightValue, params GUILayoutOption[] options)
    {
        return IntSlider(L(label), value, leftValue, rightValue, options);
    }

    public static int IntSlider(int value, int leftValue, int rightValue, params GUILayoutOption[] options)
    {
        return IntSlider(N, value, leftValue, rightValue, options);
    }

    public static void IntSlider(SerializedProperty property, int leftValue, int rightValue, params GUILayoutOption[] options)
    {
        property.intValue = IntSlider(property.displayName, property.intValue, leftValue, rightValue, options);
    }

    public static void MinMaxSlider(string label, ref float minValue, ref float maxValue, float minLimit, float maxLimit, params GUILayoutOption[] options)
    {
        var both = F.Take("minmax", label, new Vector2(minValue, maxValue), typeof(Vector2), options, (Form.Cell c) =>
        {
            c.min = minLimit;
            c.max = maxLimit;
        });
        minValue = both.x;
        maxValue = both.y;
    }

    public static void MinMaxSlider(GUIContent label, ref float minValue, ref float maxValue, float minLimit, float maxLimit, params GUILayoutOption[] options)
    {
        MinMaxSlider(label.text, ref minValue, ref maxValue, minLimit, maxLimit);
    }

    public static void MinMaxSlider(ref float minValue, ref float maxValue, float minLimit, float maxLimit, params GUILayoutOption[] options)
    {
        MinMaxSlider("", ref minValue, ref maxValue, minLimit, maxLimit);
    }

    public static int Popup(string label, int selectedIndex, string[] displayedOptions, params GUILayoutOption[] o)
    {
        return F.Take("popup", label, selectedIndex, typeof(int), o, (Form.Cell c) =>
        {
            c.options = displayedOptions;
        });
    }

    public static int Popup(int selectedIndex, string[] displayedOptions, params GUILayoutOption[] options)
    {
        return Popup(N, selectedIndex, displayedOptions, options);
    }

    public static int Popup(GUIContent label, int selectedIndex, GUIContent[] displayedOptions, params GUILayoutOption[] options)
    {
        return Popup(L(label), selectedIndex, displayedOptions.Select((GUIContent x) => x.text).ToArray(), options);
    }

    public static int IntPopup(string label, int selectedValue, string[] displayedOptions, int[] optionValues, params GUILayoutOption[] options)
    {
        int num = Popup(label, Array.IndexOf(optionValues, selectedValue), displayedOptions, options);
        if (num < 0 || num >= optionValues.Length)
        {
            return selectedValue;
        }
        return optionValues[num];
    }

    public static int IntPopup(int selectedValue, string[] displayedOptions, int[] optionValues, params GUILayoutOption[] options)
    {
        return IntPopup(N, selectedValue, displayedOptions, optionValues, options);
    }

    public static int MaskField(string label, int mask, string[] displayedOptions, params GUILayoutOption[] o)
    {
        return F.Take("mask", label, mask, typeof(int), o, (Form.Cell c) =>
        {
            c.options = displayedOptions;
        });
    }

    public static int MaskField(int mask, string[] displayedOptions, params GUILayoutOption[] options)
    {
        return MaskField(N, mask, displayedOptions, options);
    }

    public static Enum EnumPopup(string label, Enum selected, params GUILayoutOption[] options)
    {
        return (Enum)F.Take("value", label, (object)selected, selected.GetType(), options, (Action<Form.Cell>)null);
    }

    public static Enum EnumPopup(GUIContent label, Enum selected, params GUILayoutOption[] options)
    {
        return EnumPopup(L(label), selected, options);
    }

    public static Enum EnumPopup(Enum selected, params GUILayoutOption[] options)
    {
        return EnumPopup(N, selected, options);
    }

    public static Enum EnumFlagsField(string label, Enum enumValue, params GUILayoutOption[] options)
    {
        object[] array = Enum.GetValues(enumValue.GetType()).Cast<object>().Where((object x) =>
        {
            long num5 = Convert.ToInt64(x);
            return num5 > 0 && (num5 & (num5 - 1)) == 0;
        })
            .ToArray();
        int num = 0;
        for (int num2 = 0; num2 < array.Length; num2++)
        {
            if (enumValue.HasFlag((Enum)array[num2]))
            {
                num |= 1 << num2;
            }
        }
        num = MaskField(label, num, array.Select((object x) => x.ToString()).ToArray(), options);
        long num3 = 0L;
        for (int num4 = 0; num4 < array.Length; num4++)
        {
            if ((num & (1 << num4)) != 0)
            {
                num3 |= Convert.ToInt64(array[num4]);
            }
        }
        return (Enum)Enum.ToObject(enumValue.GetType(), num3);
    }

    public static Color ColorField(string label, Color value, params GUILayoutOption[] options)
    {
        return V(label, value, options);
    }

    public static Color ColorField(GUIContent label, Color value, params GUILayoutOption[] options)
    {
        return V(L(label), value, options);
    }

    public static Color ColorField(Color value, params GUILayoutOption[] options)
    {
        return V(N, value, options);
    }

    public static Vector2 Vector2Field(string label, Vector2 value, params GUILayoutOption[] options)
    {
        return V(label, value, options);
    }

    public static Vector3 Vector3Field(string label, Vector3 value, params GUILayoutOption[] options)
    {
        return V(label, value, options);
    }

    public static Vector4 Vector4Field(string label, Vector4 value, params GUILayoutOption[] options)
    {
        return V(label, value, options);
    }

    public static Vector2Int Vector2IntField(string label, Vector2Int value, params GUILayoutOption[] options)
    {
        return V(label, value, options);
    }

    public static Vector3Int Vector3IntField(string label, Vector3Int value, params GUILayoutOption[] options)
    {
        return V(label, value, options);
    }

    public static Rect RectField(string label, Rect value, params GUILayoutOption[] options)
    {
        return V(label, value, options);
    }

    public static Bounds BoundsField(string label, Bounds value, params GUILayoutOption[] options)
    {
        return V(label, value, options);
    }

    public static AnimationCurve CurveField(string label, AnimationCurve value, params GUILayoutOption[] options)
    {
        return V(label, value ?? new AnimationCurve(), options);
    }

    public static AnimationCurve CurveField(AnimationCurve value, params GUILayoutOption[] options)
    {
        return V(N, value ?? new AnimationCurve(), options);
    }

    public static Gradient GradientField(string label, Gradient value, params GUILayoutOption[] options)
    {
        return V(label, value ?? new Gradient(), options);
    }

    public static Star3D.Object ObjectField(string label, Star3D.Object obj, Type objType, bool allowSceneObjects = true, params GUILayoutOption[] options)
    {
        return F.Take("value", label, obj, objType, options);
    }

    public static Star3D.Object ObjectField(GUIContent label, Star3D.Object obj, Type objType, bool allowSceneObjects = true, params GUILayoutOption[] options)
    {
        return ObjectField(L(label), obj, objType, allowSceneObjects, options);
    }

    public static Star3D.Object ObjectField(Star3D.Object obj, Type objType, bool allowSceneObjects = true, params GUILayoutOption[] options)
    {
        return ObjectField(N, obj, objType, allowSceneObjects, options);
    }

    public static void ObjectField(SerializedProperty property, params GUILayoutOption[] options)
    {
        PropertyField(property);
    }

    public static string TagField(string label, string tag, params GUILayoutOption[] options)
    {
        string[] array = (from x in TagList.All.Append(tag)
            where !string.IsNullOrEmpty(x)
            select x).Distinct().ToArray();
        int num = Popup(label, Array.IndexOf(array, tag), array, options);
        if (num < 0)
        {
            return tag;
        }
        return array[num];
    }

    public static string TagField(string tag, params GUILayoutOption[] options)
    {
        return TagField(N, tag, options);
    }

    public static int LayerField(string label, int layer, params GUILayoutOption[] options)
    {
        int[] array = (from i in Enumerable.Range(0, 32)
            where LayerMask.LayerToName(i) != ""
            select i).ToArray();
        return IntPopup(label, layer, array.Select(LayerMask.LayerToName).ToArray(), array, options);
    }

    public static int LayerField(int layer, params GUILayoutOption[] options)
    {
        return LayerField(N, layer, options);
    }

    public static bool Foldout(bool foldout, string content, bool toggleOnLabelClick = true, GUIStyle style = null)
    {
        return F.Take("foldout", content, foldout, typeof(bool));
    }

    public static bool Foldout(bool foldout, GUIContent content, bool toggleOnLabelClick = true)
    {
        return Foldout(foldout, content.text);
    }

    public static bool BeginFoldoutHeaderGroup(bool v, string l)
    {
        return Foldout(v, l);
    }

    public static void EndFoldoutHeaderGroup()
    {
    }

    public static bool InspectorTitlebar(bool foldout, Star3D.Object targetObj)
    {
        return Foldout(foldout, ObjectNames.NicifyVariableName(targetObj.GetType().Name));
    }

    public static void HelpBox(string message, MessageType type, bool wide = true)
    {
        F.Add("help", message).text = type.ToString();
    }

    public static void Space(float width = 6f, bool expand = true)
    {
        F.Add("space", "", width);
    }

    public static void Separator()
    {
        F.Add("space", "", 8f);
    }

    public static bool DropdownButton(GUIContent content, FocusType focusType, params GUILayoutOption[] options)
    {
        return F.Hit(content.text, options);
    }

    public static bool LinkButton(string label, params GUILayoutOption[] options)
    {
        return F.Hit(label, options, (Form.Cell c) =>
        {
            c.text = "link";
        });
    }

    public static Rect BeginHorizontal(params GUILayoutOption[] options)
    {
        F.Open("h", "", options);
        return GuiPaint.pen != null ? GUILayoutUtility.Group : full;
    }

    public static Rect BeginHorizontal(GUIStyle style, params GUILayoutOption[] options)
    {
        Form f = F;
        string text = style?.name;
        f.Open((text == "helpBox" || text == "box") ? "hbox" : "h", "", options);
        return GuiPaint.pen != null ? GUILayoutUtility.Group : full;
    }

    public static void EndHorizontal()
    {
        F.Shut();
    }

    public static Rect BeginVertical(params GUILayoutOption[] options)
    {
        F.Open("v", "", options);
        return GuiPaint.pen != null ? GUILayoutUtility.Group : full;
    }

    public static Rect BeginVertical(GUIStyle style, params GUILayoutOption[] options)
    {
        Form f = F;
        string text = style?.name;
        f.Open((text == "helpBox" || text == "box") ? "box" : "v", "", options);
        return GuiPaint.pen != null ? GUILayoutUtility.Group : full;
    }

    public static Rect BeginVertical(string s, params GUILayoutOption[] o)
    {
        F.Open((s == "box" || s == "helpBox") ? "box" : "v", "", o);
        return GuiPaint.pen != null ? GUILayoutUtility.Group : full;
    }

    public static void EndVertical()
    {
        F.Shut();
    }

    public static Vector2 BeginScrollView(Vector2 scrollPosition, params GUILayoutOption[] options)
    {
        if (GuiPaint.pen != null) return GUILayout.BeginScrollView(scrollPosition, options);
        F.Open("v", "", options);
        return scrollPosition;
    }

    public static void EndScrollView()
    {
        if (GuiPaint.pen != null) { GUILayout.EndScrollView(); return; }
        F.Shut();
    }

    public static bool BeginToggleGroup(string label, bool toggle)
    {
        toggle = ToggleLeft(label, toggle);
        EditorGUI.BeginDisabledGroup(!toggle);
        return toggle;
    }

    public static void EndToggleGroup()
    {
        EditorGUI.EndDisabledGroup();
    }

    public static bool BeginFadeGroup(float value)
    {
        return value > 0.001f;
    }

    public static void EndFadeGroup()
    {
    }

    public static Rect GetControlRect(params GUILayoutOption[] options)
    {
        return GetControlRect(true, 18f, options);
    }

    public static Rect GetControlRect(bool hasLabel, float height, params GUILayoutOption[] options)
    {
        return GuiPaint.pen != null ? GUILayoutUtility.GetRect(60f, height <= 20f ? 34f : height, [GUILayout.ExpandWidth(true), .. options.Select(o => o.kind is 0 or 3 && o.v < 28f ? new GUILayoutOption { kind = o.kind, v = 28f } : o)]) : new Rect(0f, rects++ * 20, 320f, height);
    }
}

public sealed class SceneView : EditorWindow
{
    public static SceneView lastActiveSceneView { get; } = new SceneView();

    public static SceneView currentDrawingSceneView => lastActiveSceneView;

    public static System.Collections.ArrayList sceneViews => new System.Collections.ArrayList { lastActiveSceneView };

    public static bool Wanted => duringSceneGui != null || onSceneGUIDelegate != null || beforeSceneGui != null || EditorTools.ToolManager.Active != null;

    /// What the scene view looks at.
    public Vector3 pivot { get => EditorHost.eye?.Invoke().pivot ?? default; set => Put(value, rotation, size); }

    public Quaternion rotation { get => EditorHost.eye?.Invoke().turn ?? Quaternion.identity; set => Put(pivot, value, size); }

    /// How much of the scene is seen, as the radius of a ball that just fits.
    public float size { get => EditorHost.eye?.Invoke().size ?? 10f; set => Put(pivot, rotation, value); }

    public float cameraDistance => camera != null ? (camera.transform.position - pivot).magnitude : size * 2f;

    public Camera camera { get; set; }

    public bool in2DMode { get => EditorHost.flat?.Invoke() ?? false; set => EditorHost.setFlat?.Invoke(value); }

    public bool orthographic { get => in2DMode; set => in2DMode = value; }

    public bool showGrid { get => EditorHost.grid?.Invoke() ?? true; set => EditorHost.setGrid?.Invoke(value); }

    private static void Put(Vector3 p, Quaternion q, float s) => EditorHost.look?.Invoke(p, q, s);

    public void LookAt(Vector3 point) => Put(point, rotation, size);

    public void LookAt(Vector3 point, Quaternion direction) => Put(point, direction, size);

    public void LookAt(Vector3 point, Quaternion direction, float newSize) => Put(point, direction, newSize);

    public void LookAt(Vector3 point, Quaternion direction, float newSize, bool ortho) => Put(point, direction, newSize);

    public void LookAt(Vector3 point, Quaternion direction, float newSize, bool ortho, bool instant) => Put(point, direction, newSize);

    public void LookAtDirect(Vector3 point, Quaternion direction) => Put(point, direction, size);

    public void LookAtDirect(Vector3 point, Quaternion direction, float newSize) => Put(point, direction, newSize);

    public bool Frame(Bounds bounds, bool instant = true) { Put(bounds.center, rotation, Mathf.Max(.05f, bounds.extents.magnitude)); return true; }

    public static bool FrameLastActiveSceneView() => lastActiveSceneView.FrameSelected();

    public bool FrameSelected() { if (Selection.activeGameObject == null) return false; EditorHost.frame?.Invoke(); return true; }

    public bool FrameSelected(bool lockView) => FrameSelected();

    /// Turns and moves the view so that it sees what the object sees.
    public void AlignViewToObject(Transform t) => Put(t.position + t.forward * size * 2f, t.rotation, size);

    /// Moves the chosen object to where the view stands.
    public void AlignWithView() { if (camera == null) return; foreach (var t in Selection.transforms) { Undo.RecordObject(t, "Align with view"); t.SetPositionAndRotation(camera.transform.position, camera.transform.rotation); } }

    public void MoveToView() { if (Selection.activeTransform is { } t) MoveToView(t); }

    public void MoveToView(Transform target) { Undo.RecordObject(target, "Move to view"); target.position = pivot; }

    public void ResetCameraSettings() => Put(new Vector3(0, .5f, 0), Quaternion.Euler(25, -35, 0), 6f);

    public static event Action<SceneView> beforeSceneGui;

    public static event Action<SceneView> duringSceneGui; /// The old name of duringSceneGui.
    public delegate void OnSceneFunc(SceneView sceneView); public static OnSceneFunc onSceneGUIDelegate;

    public static void RepaintAll()
    {
        EditorHost.repaint?.Invoke();
    }

    public static void Draw()
    {
        try
        {
            beforeSceneGui?.Invoke(lastActiveSceneView);
            duringSceneGui?.Invoke(lastActiveSceneView); onSceneGUIDelegate?.Invoke(lastActiveSceneView);
            EditorTools.ToolManager.Draw();
        }
        catch (Exception e) when (e is Waiting or ExitGUIException)
        {
            throw;
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            duringSceneGui = null;
            beforeSceneGui = null; onSceneGUIDelegate = null;
        }
    }

    public static void Forget()
    {
        EditorTools.ToolManager.Forget(); DecoratorDrawer.Forget(); SettingsFile.Forget(); MaterialPropertyDrawer.Forget(); ShortcutManagement.ShortcutManager.Forget(); SceneVisibilityManager.Forget();
        beforeSceneGui = null;
        duringSceneGui = null;
    }
}

public static partial class EditorApplication
{
    public delegate void CallbackFunction();

    public static CallbackFunction update;

    public static CallbackFunction delayCall;

    private static double t0 = (double)Environment.TickCount64 / 1000.0;

    public static double timeSinceStartup => (double)Environment.TickCount64 / 1000.0 - t0;

    public static bool isPlaying
    {
        get
        {
            return Runtime.isPlaying;
        }
        set
        {
            EditorHost.play?.Invoke("play", value);
        }
    }

    public static bool isPaused { get; set; }

    public static bool isCompiling => false;

    public static bool isUpdating => false;

    public static bool isPlayingOrWillChangePlaymode => isPlaying;

    public static string applicationPath => "";

    public static string applicationContentsPath => "";

    public static bool Busy
    {
        get
        {
            if (update == null)
            {
                return delayCall != null;
            }
            return true;
        }
    }

    public static event Action<PlayModeStateChange> playModeStateChanged;

    public static event Action hierarchyChanged;

    public static event Action projectChanged;

    public static event Action quitting;

    public static void EnterPlaymode()
    {
        isPlaying = true;
    }

    public static void ExitPlaymode()
    {
        isPlaying = false;
    }

    public static void Step()
    {
        EditorHost.play?.Invoke("step", arg2: true);
    }

    public static void RepaintHierarchyWindow()
    {
        EditorHost.rows?.Invoke(false);
    }

    public static void RepaintProjectWindow()
    {
        EditorHost.rows?.Invoke(true);
    }

    public static void QueuePlayerLoopUpdate()
    {
        EditorHost.repaint?.Invoke();
    }

    public static bool ExecuteMenuItem(string menuItemPath)
    {
        foreach (var (methodInfo, menuItem) in Menus())
        {
            if (menuItem.menuItem == menuItemPath && !menuItem.validate)
            {
                methodInfo.Invoke(null, (methodInfo.GetParameters().Length == 0) ? null : new object[1]
                {
                    new MenuCommand(Selection.activeObject)
                });
                return true;
            }
        }
        if (EditorHost.menu?.Invoke(menuItemPath) == true) return true;
        Debug.LogError("ExecuteMenuItem failed because there is no menu named '" + menuItemPath + "'");
        return false;
    }

    private static void T(Action a)
    {
        try
        {
            a();
        }
        catch (Exception e)
        {
            for (var w = e; w != null; w = w.InnerException) if (w is Waiting) { EditorHost.later?.Invoke(a); return; }
            Debug.LogException(e);
        }
    }

    public static void Tick()
    {
        CallbackFunction d = delayCall;
        if (d != null)
        {
            delayCall = null;
            foreach (CallbackFunction one in d.GetInvocationList()) T(() => one());
        }
        CallbackFunction u = update;
        if (u != null)
        {
            T(() =>
            {
                u();
            });
        }
    }

    public static void Tell(PlayModeStateChange s)
    {
        T(() =>
        {
            playModeStateChanged?.Invoke(s);
        });
    }

    public static void Changed(bool project)
    {
        T(() =>
        {
            (project ? projectChanged : hierarchyChanged)?.Invoke();
        });
    }

    public static IEnumerable<(MethodInfo m, MenuItem a)> Menus()
    {
        Type[] every = Types.Every;
        foreach (Type type in every)
        {
            MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            foreach (MethodInfo m in methods)
            {
                foreach (MenuItem customAttribute in m.GetCustomAttributes<MenuItem>())
                {
                    yield return (m: m, a: customAttribute);
                }
            }
        }
    }

    public static void Loaded()
    {
        update = null;
        delayCall = null;
        playModeStateChanged = null;
        hierarchyChanged = (projectChanged = (quitting = null)); ForgetMore(); SceneManagement.EditorSceneManager.Forget(); Search.SearchService.Forget(); Overlays.Overlays.Forget(); Compilation.CompilationPipeline.Forget(); Tools.Forget();
        Selection.Forget();
        Undo.Forget();
        SceneView.Forget();
        Type[] every = Types.Every;
        foreach (Type t in every)
        {
            if (t.GetCustomAttribute<InitializeOnLoadAttribute>() != null)
            {
                T(() =>
                {
                    RuntimeHelpers.RunClassConstructor(t.TypeHandle);
                });
            }
            MethodInfo[] methods = t.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            foreach (MethodInfo m in methods)
            {
                if (m.GetCustomAttribute<InitializeOnLoadMethodAttribute>() != null)
                {
                    T(() =>
                    {
                        m.Invoke(null, null);
                    });
                }
            }
        }
    }
}



public static partial class EditorGUIUtility
{
    /// As high as a finger needs.
    public static float singleLineHeight => 30f;

    public static float standardVerticalSpacing => 2f;

    public static float labelWidth { get; set; } = 120f;

    public static float fieldWidth { get; set; } = 50f;

    public static float currentViewWidth => 400f;

    public static bool isProSkin => true;

    public static bool wideMode { get; set; } = true;

    public static float pixelsPerPoint => 1f;

    public static string systemCopyBuffer
    {
        get
        {
            return GUIUtility.systemCopyBuffer;
        }
        set
        {
            GUIUtility.systemCopyBuffer = value;
        }
    }

    public static Texture2D whiteTexture => Texture2D.whiteTexture;

    public static GUIContent IconContent(string name, string text = "")
    {
        var i = EditorHost.icon?.Invoke(name) ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor Default Resources/Icons/" + name + ".png"); return i != null ? new GUIContent(i) { tooltip = text ?? "" } : new GUIContent("", text);
    }

    public static GUIContent TrTextContent(string t, string tip = null)
    {
        return new GUIContent(t, tip);
    }

    public static void PingObject(Object obj)
    {
        string assetPath = AssetDatabase.GetAssetPath(obj);
        if (assetPath != null && assetPath.Length > 0)
        {
            EditorHost.ping?.Invoke(assetPath);
            return;
        }
        EditorHost.select?.Invoke(new Object[1] { obj });
    }

    public static void LookLikeControls(float _labelWidth = 0f, float _fieldWidth = 0f)
    {
    }
}

public abstract class AssetPostprocessor
{
    public string assetPath { get; internal set; } = "";

    public virtual int GetPostprocessOrder()
    {
        return 0;
    }

    /// The settings of the file that is being read. Changes made to them in OnPreprocess... are kept.
    public AssetImporter assetImporter { get; internal set; }
    public object context => null;
    public virtual uint GetVersion() => 0;
    public void LogWarning(string warning, Star3D.Object context = null) => Debug.LogWarning(warning, context);
    public void LogError(string warning, Star3D.Object context = null) => Debug.LogError(warning, context);

    const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    internal static IEnumerable<Type> All => Mine; static IEnumerable<Type> Mine => Types.Every.Where(t => typeof(AssetPostprocessor).IsAssignableFrom(t) && !t.IsAbstract);

    /// True when a script of the project wants to hear about files.
    public static bool Wanted => Mine.Any();

    static void Call(MethodInfo m, object on, params object[] a)
    {
        try { m.Invoke(on, a); } catch (TargetInvocationException ex) { Debug.LogException(ex.InnerException ?? ex); } catch (Exception ex) { Debug.LogException(ex); }
    }

    /// Asks the scripts for the settings of new files, then tells them which files came, went and moved.
    public static void Tell(string[] came, string[] went, string[] to, string[] from)
    {
        foreach (var p in came) Before(p);
        foreach (var t in Mine)
        {
            var m = t.GetMethod("OnPostprocessAllAssets", Any); if (m == null) continue;
            Call(m, null, m.GetParameters().Length == 5 ? new object[] { came, went, to, from, false } : new object[] { came, went, to, from });
        }
    }

    /// Asks the scripts how a file should be read.
    internal static void Before(string p)
    {
        {
            AssetImporter im = null;
            foreach (var x in Mine.Select(t => (AssetPostprocessor)Activator.CreateInstance(t, true)).OrderBy(x => x.GetPostprocessOrder()))
            {
                im ??= AssetImporter.GetAtPath(p); if (im == null) break;
                x.assetPath = p; x.assetImporter = im;
                void Try(string n) { if (x.GetType().GetMethod(n, Any, Type.EmptyTypes) is { } m) { Call(m, x); im.Save(); if (EditorHost.guidOf?.Invoke(p) is { } g) Assets.Forget(g); } }
                Try("OnPreprocessAsset"); Try(im switch { TextureImporter => "OnPreprocessTexture", ModelImporter => "OnPreprocessModel", AudioImporter => "OnPreprocessAudio", _ => "-" }); if (im is ModelImporter) Try("OnPreprocessAnimation");
            }
        }
    }
}

public abstract class DecoratorDrawer : GUIDrawer
{
    public PropertyAttribute attribute { get; internal set; }

    public virtual void OnGUI(Rect position)
    {
    }

    public virtual float GetHeight()
    {
        return EditorGUIUtility.singleLineHeight;
    }

    /// The decorations of the scripts that belong over a field.
    public static List<DecoratorDrawer> For(FieldInfo f)
    {
        var l = new List<DecoratorDrawer>(); if (f == null || Types.Every.Length == 0) return l;
        known ??= Types.Every.Where(t => typeof(DecoratorDrawer).IsAssignableFrom(t) && !t.IsAbstract).ToArray();
        if (known.Length > 0) foreach (var a in f.GetCustomAttributes().OfType<PropertyAttribute>().OrderBy(a => a.order)) foreach (var t in known) if (t.GetCustomAttributes<CustomPropertyDrawer>().Any(c => c.type == a.GetType() || c.kids && c.type.IsInstanceOfType(a))) { var d = (DecoratorDrawer)Activator.CreateInstance(t); d.attribute = a; l.Add(d); break; }
        return l;
    }
    static Type[] known; internal static void Forget() => known = null;

    public void Draw() { float h = GetHeight(); OnGUI(GuiPaint.pen != null ? GUILayoutUtility.GetRect(60f, h, [GUILayout.ExpandWidth(true)]) : new Rect(0f, 0f, 320f, h)); }
}

[Flags]
public enum GizmoType
{
    Pickable = 1,
    NotInSelectionHierarchy = 2,
    NonSelected = 0x20,
    Selected = 4,
    Active = 8,
    InSelectionHierarchy = 0x10
}

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class DrawGizmo(GizmoType t) : Attribute
{
    public readonly GizmoType gizmo = t;
}

public static partial class Selection
{
    internal static Action Changed => selectionChanged;

    private static Star3D.Object[] S => EditorHost.selected?.Invoke() ?? Array.Empty<Star3D.Object>();

    public static Star3D.Object[] objects
    {
        get
        {
            return S;
        }
        set
        {
            EditorHost.select?.Invoke(value);
        }
    }

    public static Star3D.Object activeObject
    {
        get
        {
            return S.LastOrDefault();
        }
        set
        {
            EditorHost.select?.Invoke((value == null) ? Array.Empty<Star3D.Object>() : new Star3D.Object[1] { value });
        }
    }

    public static GameObject activeGameObject
    {
        get
        {
            return S.OfType<GameObject>().LastOrDefault();
        }
        set
        {
            activeObject = value;
        }
    }

    public static Transform activeTransform
    {
        get
        {
            return activeGameObject?.transform;
        }
        set
        {
            activeObject = value?.gameObject;
        }
    }

    public static GameObject[] gameObjects => S.OfType<GameObject>().ToArray();

    public static Transform[] transforms => gameObjects.Select((GameObject g) => g.transform).ToArray();

    public static int count => S.Length;

    public static int activeInstanceID => activeObject?.GetInstanceID() ?? 0;

    public static string[] assetGUIDs => (from o in S
        select AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(o)) into g
        where g != ""
        select g).ToArray();

    public static event Action selectionChanged;

    public static void Tell()
    {
        try
        {
            selectionChanged?.Invoke();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    public static void Forget()
    {
        selectionChanged = null;
    }

    public static bool Contains(Star3D.Object obj)
    {
        return S.Contains(obj, null);
    }

    public static T[] GetFiltered<T>(SelectionMode mode)
    {
        return S.SelectMany((Star3D.Object o) =>
        {
            if (o is T val)
            {
                return new T[1] { val };
            }
            if (!(o is GameObject gameObject))
            {
                return Array.Empty<T>();
            }
            return (!mode.HasFlag(SelectionMode.Deep)) ? gameObject.GetComponents<T>() : gameObject.GetComponentsInChildren<T>(includeInactive: true);
        }).ToArray();
    }
}

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class CustomPropertyDrawer(Type t, bool useForChildren = false) : Attribute
{
    public readonly Type type = t;

    public readonly bool kids = useForChildren;
}

public static partial class EditorHost
{
    public static Func<string, string, string, string, bool?> ask;

    public static Func<string, string, string, string> askName;

    public static Action<string> toast;

    public static Action<string> openScene;

    public static Func<bool> save;

    public static Action<string, bool> play;

    public static Action undo;

    public static Action<Star3D.Object> watch;

    public static Func<string, string> words;

    /// Runs something where drawing is allowed.
    public static Action<Action> drawing;

    public static Action redo;

    public static Action refresh;

    public static Action repaint;

    /// Runs something where cameras can draw. False when nothing is drawn now.
    public static Func<Action, bool> withPicture;

    public static Action dirty;

    public static Action<EditorWindow> show;

    public static Action<EditorWindow> close;

    public static Func<string[]> files;

    public static Func<string, string> guidOf;

    public static Func<string, string> pathOf;

    public static Func<string, string> full;

    public static Action<Star3D.Object[]> select;

    public static Func<Star3D.Object[]> selected;

    public static Action<string, Action> change;

    public static Action<Star3D.Object, string> store; public static Action<string> trash; public static Action<bool> rows;

    public static Action<GameObject, string> prefab;

    public static Action<GameObject, string> connect;

    public static Action<GameObject> applyPrefab, revertPrefab, unpackPrefab;

    public static Action keepSettings, bake, clearBake, stopBake;

    public static Func<int> tool;

    public static Action<int> setTool;

    public static Func<bool> global, baking;

    public static Func<float> bakeProgress;

    public static Action<bool> setGlobal, setFlat, setGrid;

    public static Func<Vector2, Ray> rayAt;

    public static Func<Vector3, Vector3> guiAt;

    public static Func<Vector2, GameObject> pick;

    public static Func<Vector2, (Vector3 at, Vector3 up)?> surface;

    public static Func<Vector3> right;

    public static Func<(Vector3 pivot, Quaternion turn, float size)> eye;

    public static Action<Vector3, Quaternion, float> look;

    public static Func<bool> flat, grid;

    public static Action frame;

    public static Func<Star3D.Object, string> prefabOf;

    public static Func<Vector3, float> unit;

    public static Func<Ray> mouse;

    public static Action<string> ping;

    public static Action<Star3D.Object> open;

    public static Func<string> scenePath; public static Func<string, bool, bool> saveScene;
}

public abstract class GUIDrawer
{
}

public partial class SerializedObject : IDisposable
{
    private readonly Star3D.Object[] t;

    internal bool dirty;

    public Star3D.Object targetObject => t[0];

    public Star3D.Object[] targetObjects => t;

    public bool isEditingMultipleObjects => t.Length > 1;

    public bool hasModifiedProperties => dirty;

    public SerializedObject(Star3D.Object obj)
    {
        t = new Star3D.Object[1] { obj };
    }

    public SerializedObject(Star3D.Object[] objs)
    {
        t = objs;
    }

    public void Update()
    {
        dirty = false;
    }

    public void UpdateIfRequiredOrScript()
    {
        dirty = false;
    }

    public bool ApplyModifiedProperties()
    {
        if (!dirty)
        {
            return false;
        }
        dirty = false;
        Star3D.Object[] array = t;
        foreach (Star3D.Object obj in array)
        {
            if (obj is Component c)
            {
                Runtime.Validate(c);
            }
            if (obj is SettingsFile file) { file.Write(); continue; }
            EditorHost.store?.Invoke(obj, null);
        }
        EditorHost.dirty?.Invoke();
        return true;
    }

    public bool ApplyModifiedPropertiesWithoutUndo()
    {
        return ApplyModifiedProperties();
    }

    public void Dispose()
    {
    }

    internal static string Clean(string n)
    {
        if (!n.StartsWith("m_") || n.Length <= 2)
        {
            return n;
        }
        return char.ToLowerInvariant(n[2]) + n.Substring(3);
    }

    public SerializedProperty FindProperty(string propertyPath)
    {
        SerializedProperty serializedProperty = null;
        string[] array = propertyPath.Replace(".Array.data[", "[").Split('.');
        foreach (string text in array)
        {
            string n = text;
            string text2 = null;
            int num = n.IndexOf('[');
            if (num >= 0)
            {
                string text3 = n;
                int num2 = num + 1;
                text2 = text3.Substring(num2, text3.Length - 1 - num2);
                n = n.Substring(0, num);
            }
            if (serializedProperty == null)
            {
                if (n == "m_Script" && Script is { } ms)
                {
                    return ms;
                }
                Field field = Field.Of(t[0].GetType()).FirstOrDefault((Field x) => x.Name == n) ?? Field.Of(t[0].GetType()).FirstOrDefault((Field x) => x.Name.Equals(Clean(n), StringComparison.OrdinalIgnoreCase));
                if (field == null)
                {
                    return null;
                }
                serializedProperty = Prop(field);
            }
            else
            {
                serializedProperty = serializedProperty.FindPropertyRelative(n);
            }
            if (serializedProperty != null && text2 != null)
            {
                serializedProperty = serializedProperty.GetArrayElementAtIndex(int.Parse(text2));
            }
            if (serializedProperty == null)
            {
                return null;
            }
        }
        return serializedProperty;
    }

    private SerializedProperty Prop(Field f)
    {
        return new SerializedProperty(this, f.Name, f.Name, f.Type, () => f.Read(t[0]), (object v) =>
        {
            Star3D.Object[] array = t;
            foreach (Star3D.Object o in array)
            {
                f.Write(o, v);
            }
        })
        {
            Mixed = () => t.Length > 1 && t.Skip(1).Any((Star3D.Object o) => !object.Equals(f.Read(o), f.Read(t[0]))),
            top = f
        };
    }

    internal IEnumerable<SerializedProperty> All()
    {
        return (from f in Field.Of(t[0].GetType())
            where !f.Hidden
            select f).Select(Prop);
    }

    public SerializedProperty GetIterator()
    {
        return new SerializedProperty(this, "", "", typeof(object), () => t[0], (object _) =>
        {
        })
        {
            walk = (Script is { } sc ? All().Prepend(sc) : All()).ToList(),
            at = -1
        };
    }
}

public static partial class Undo
{
    public static string name = "";

    public static event Action undoRedoPerformed;

    public static void Told()
    {
        undoRedoPerformed?.Invoke();
    }

    public static void Forget()
    {
        undoRedoPerformed = null;
    }

    public static void RecordObject(Star3D.Object objectToUndo, string n)
    {
        name = n; EditorHost.watch?.Invoke(objectToUndo);
    }

    public static void RecordObjects(Star3D.Object[] objectsToUndo, string n)
    {
        name = n; foreach (var x in objectsToUndo) EditorHost.watch?.Invoke(x);
    }

    public static void RegisterCompleteObjectUndo(Star3D.Object objectToUndo, string n)
    {
        name = n; EditorHost.watch?.Invoke(objectToUndo);
    }

    public static void RegisterCreatedObjectUndo(Star3D.Object objectToUndo, string n)
    {
        name = n;
    }

    public static void RegisterFullObjectHierarchyUndo(Star3D.Object objectToUndo, string n)
    {
        name = n;
    }

    public static void DestroyObjectImmediate(Star3D.Object objectToUndo)
    {
        Star3D.Object.DestroyImmediate(objectToUndo);
    }

    public static T AddComponent<T>(GameObject gameObject) where T : Component
    {
        return gameObject.AddComponent<T>();
    }

    public static Component AddComponent(GameObject gameObject, Type type)
    {
        return gameObject.AddComponent(type);
    }

    public static void SetTransformParent(Transform transform, Transform newParent, string n)
    {
        name = n;
        transform.SetParent(newParent);
    }

    public static void SetCurrentGroupName(string n)
    {
        name = n;
    }

    public static int GetCurrentGroup()
    {
        return 0;
    }

    public static void CollapseUndoOperations(int groupIndex)
    {
    }

    public static void IncrementCurrentGroup()
    {
    }

    public static void PerformUndo()
    {
        EditorHost.undo?.Invoke();
    }

    public static void PerformRedo()
    {
        EditorHost.redo?.Invoke();
    }
}
