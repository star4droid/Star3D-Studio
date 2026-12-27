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

public static class HandleUtility
{
    public static float GetHandleSize(Vector3 p)
    {
        Func<Vector3, float> unit = EditorHost.unit;
        if (unit == null)
        {
            return 1f;
        }
        return unit(Gizmos.matrix.MultiplyPoint3x4(p)) * 80f;
    }

    public static void AddDefaultControl(int id)
    {
    }

    public static Ray GUIPointToWorldRay(Vector2 p)
    {
        return EditorHost.mouse?.Invoke() ?? default(Ray);
    }

    public static void Repaint()
    {
        EditorHost.repaint?.Invoke();
    }

    public static float DistancePointLine(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 vector = b - a;
        float sqrMagnitude = vector.sqrMagnitude;
        float num = ((sqrMagnitude < 1E-12f) ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, vector) / sqrMagnitude));
        return (p - a - vector * num).magnitude;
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
public sealed class CustomEditor(Type t, bool editorForChildClasses = false) : Attribute
{
    public readonly Type type = t;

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

public static class EditorUserBuildSettings
{
    public static BuildTarget activeBuildTarget => BuildTarget.Android;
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

    public static Action<List<(string path, bool on, bool off, Action run)>> show;

    public void AddItem(GUIContent c, bool on, MenuFunction f)
    {
        l.Add((c.text, on, false, () =>
        {
            f();
        }));
    }

    public void AddItem(GUIContent c, bool on, MenuFunction2 f, object o)
    {
        l.Add((c.text, on, false, () =>
        {
            f(o);
        }));
    }

    public void AddDisabledItem(GUIContent c, bool on = false)
    {
        l.Add((c.text, on, true, null));
    }

    public void AddSeparator(string p)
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

    public void DropDown(Rect r)
    {
        ShowAsContext();
    }
}

public class ScriptableWizard : EditorWindow
{
    public string helpString = "";

    public string errorString = "";

    public string createButton = "Create";

    public string otherButton = "";

    public bool isValid = true;

    public static T DisplayWizard<T>(string title, string create = "Create", string other = "") where T : ScriptableWizard
    {
        T val = (T)ScriptableObject.CreateInstance(typeof(T));
        val.titleContent = new GUIContent(title);
        val.createButton = create;
        val.otherButton = other;
        Editor.Call(val, "OnWizardUpdate");
        val.Show();
        return val;
    }

    private void OnGUI()
    {
        if (helpString != "")
        {
            EditorGUILayout.HelpBox(helpString, MessageType.Info);
        }
        EditorGUI.BeginChangeCheck();
        Form.Cell cell = Form.Now?.Add("default", "");
        if (cell != null)
        {
            cell.target = new Object[1] { this };
        }
        Editor.Call(this, "OnWizardUpdate");
        EditorGUI.EndChangeCheck();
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

public static class Handles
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

    public static void DrawLine(Vector3 a, Vector3 b, float thickness = 0f)
    {
        Gizmos.DrawLine(a, b);
    }

    public static void DrawDottedLine(Vector3 a, Vector3 b, float gap)
    {
        float magnitude = (b - a).magnitude;
        float num = HandleUtility.GetHandleSize(a) * 0.06f;
        int num2 = Mathf.Clamp((int)(magnitude / Mathf.Max(0.0001f, num * 2f)), 1, 400);
        for (int i = 0; i < num2; i++)
        {
            Gizmos.DrawLine(Vector3.Lerp(a, b, (float)i / (float)num2), Vector3.Lerp(a, b, ((float)i + 0.5f) / (float)num2));
        }
    }

    public static void DrawPolyLine(params Vector3[] p)
    {
        for (int i = 0; i + 1 < p.Length; i++)
        {
            Gizmos.DrawLine(p[i], p[i + 1]);
        }
    }

    public static void DrawAAPolyLine(params Vector3[] p)
    {
        DrawPolyLine(p);
    }

    public static void DrawAAPolyLine(float w, params Vector3[] p)
    {
        DrawPolyLine(p);
    }

    public static void DrawWireCube(Vector3 c, Vector3 s)
    {
        Gizmos.DrawWireCube(c, s);
    }

    public static void DrawWireDisc(Vector3 c, Vector3 n, float r)
    {
        Gizmos.DrawCircle(c, n, r);
    }

    public static void DrawWireArc(Vector3 c, Vector3 n, Vector3 from, float deg, float r)
    {
        Vector3 a = c + from.normalized * r;
        int num = Math.Max(4, (int)(MathF.Abs(deg) / 6f));
        for (int i = 1; i <= num; i++)
        {
            Vector3 vector = c + Quaternion.AngleAxis(deg * (float)i / (float)num, n) * from.normalized * r;
            Gizmos.DrawLine(a, vector);
            a = vector;
        }
    }

    private static void Fan(Vector3 c, IList<Vector3> p)
    {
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
        mesh2.vertices = array;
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

    public static void DrawSolidArc(Vector3 c, Vector3 n, Vector3 from, float deg, float r)
    {
        Fan(c, (from i in Enumerable.Range(0, 33)
            select c + Quaternion.AngleAxis(deg * (float)i / 32f, n) * @from.normalized * r).ToArray());
    }

    public static void DrawSolidDisc(Vector3 c, Vector3 n, float r)
    {
        DrawSolidArc(c, n, Vector3.Cross(n, (MathF.Abs(n.y) < 0.9f) ? Vector3.up : Vector3.right), 360f, r);
    }

    public static void DrawAAConvexPolygon(params Vector3[] p)
    {
        Fan(p[0], p);
    }

    public static void DrawSolidRectangleWithOutline(Vector3[] v, Color face, Color line)
    {
        Color color = Gizmos.color;
        Gizmos.color = face;
        Fan(v[0], v);
        Gizmos.color = line;
        for (int i = 0; i < 4; i++)
        {
            Gizmos.DrawLine(v[i], v[(i + 1) % 4]);
        }
        Gizmos.color = color;
    }

    public static void DrawBezier(Vector3 a, Vector3 b, Vector3 ta, Vector3 tb, Color c, Texture2D t, float w)
    {
        Color color = Gizmos.color;
        Gizmos.color = c;
        Vector3 a2 = a;
        for (int i = 1; i <= 24; i++)
        {
            float num = (float)i / 24f;
            float num2 = 1f - num;
            Vector3 vector = a * (num2 * num2 * num2) + ta * (3f * num2 * num2 * num) + tb * (3f * num2 * num * num) + b * (num * num * num);
            Gizmos.DrawLine(a2, vector);
            a2 = vector;
        }
        Gizmos.color = color;
    }

    public static void Label(Vector3 p, string t)
    {
        labels.Add((matrix.MultiplyPoint3x4(p), t, color));
    }

    public static void Label(Vector3 p, string t, GUIStyle s)
    {
        Label(p, t);
    }

    public static void Label(Vector3 p, GUIContent t)
    {
        Label(p, t.text);
    }

    public static void BeginGUI()
    {
    }

    public static void EndGUI()
    {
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

    public static Vector3 PositionHandle(Vector3 p, Quaternion r)
    {
        float handleSize = HandleUtility.GetHandleSize(p);
        Vector3 vector = p;
        (Vector3, Color)[] array = new (Vector3, Color)[3]
        {
            (r * Vector3.right, xAxisColor),
            (r * Vector3.up, yAxisColor),
            (r * Vector3.forward, zAxisColor)
        };
        for (int i = 0; i < array.Length; i++)
        {
            var (vector2, c) = array[i];
            Tip(vector, vector2, handleSize, c);
            Vector3 vector3 = G(vector + vector2 * handleSize, handleSize * 0.15f, vector2);
            p += vector3 - (vector + vector2 * handleSize);
        }
        DotHandleCap(0, vector, r, handleSize * 0.05f, EventType.Repaint);
        p += G(vector, handleSize * 0.1f) - vector;
        return p;
    }

    public static Vector3 DoPositionHandle(Vector3 p, Quaternion r)
    {
        return PositionHandle(p, r);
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

    public static Vector3 FreeMoveHandle(Vector3 p, Quaternion r, float size, Vector3 snap, CapFunction cap)
    {
        return FreeMoveHandle(p, size, snap, cap);
    }

    public static Vector3 Slider(Vector3 p, Vector3 d)
    {
        float handleSize = HandleUtility.GetHandleSize(p);
        Tip(p, d.normalized, handleSize, color);
        return p + G(p + d.normalized * handleSize, handleSize * 0.15f, d.normalized) - (p + d.normalized * handleSize);
    }

    public static Vector3 Slider(Vector3 p, Vector3 d, float size, CapFunction cap, float snap)
    {
        cap?.Invoke(0, p, Quaternion.LookRotation(d), size, EventType.Repaint);
        return G(p, size, d.normalized);
    }

    public static Vector3 Slider2D(Vector3 p, Vector3 n, Vector3 a, Vector3 b, float size, CapFunction cap, float snap)
    {
        cap?.Invoke(0, p, Quaternion.identity, size, EventType.Repaint);
        return G(p, size, null, n.normalized);
    }

    public static float RadiusHandle(Quaternion r, Vector3 p, float radius)
    {
        Gizmos.DrawWireSphere(p, radius);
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
            Vector3 vector2 = r * vector;
            Vector3 vector3 = p + vector2 * radius;
            float num = HandleUtility.GetHandleSize(vector3) * 0.05f;
            DotHandleCap(0, vector3, r, num, EventType.Repaint);
            Vector3 vector4 = G(vector3, num, vector2);
            if (vector4 != vector3)
            {
                radius = Mathf.Max(0f, Vector3.Dot(vector4 - p, vector2));
            }
        }
        return radius;
    }

    public static float ScaleValueHandle(float v, Vector3 p, Quaternion r, float size, CapFunction cap, float snap)
    {
        Vector3 vector = r * Vector3.forward;
        cap?.Invoke(0, p, r, size, EventType.Repaint);
        Vector3 vector2 = G(p, size, vector);
        return v + Vector3.Dot(vector2 - p, vector) / Mathf.Max(0.0001f, HandleUtility.GetHandleSize(p)) * Mathf.Max(1f, MathF.Abs(v));
    }

    public static Quaternion RotationHandle(Quaternion r, Vector3 p)
    {
        float handleSize = HandleUtility.GetHandleSize(p);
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
            Gizmos.DrawCircle(p, r * item, handleSize);
            Vector3 vector = p + r * item2 * handleSize;
            DotHandleCap(0, vector, r, handleSize * 0.05f, EventType.Repaint);
            Gizmos.color = color;
            Vector3 vector2 = G(vector, handleSize * 0.1f, null, r * item);
            if (vector2 != vector && (vector2 - p).sqrMagnitude > 1E-08f)
            {
                r = Quaternion.AngleAxis(Vector3.SignedAngle(r * item2, Vector3.ProjectOnPlane(vector2 - p, r * item), r * item), r * item) * r;
            }
        }
        return r;
    }

    public static Quaternion Disc(Quaternion r, Vector3 p, Vector3 axis, float size, bool cut, float snap)
    {
        Gizmos.DrawCircle(p, axis, size);
        Vector3 v = r * Vector3.Cross(axis, (MathF.Abs(axis.y) < 0.9f) ? Vector3.up : Vector3.right).normalized;
        Vector3 vector = p + Vector3.ProjectOnPlane(v, axis).normalized * size;
        DotHandleCap(0, vector, r, size * 0.05f, EventType.Repaint);
        Vector3 vector2 = G(vector, size * 0.1f, null, axis);
        if (!(vector2 == vector))
        {
            return Quaternion.AngleAxis(Vector3.SignedAngle(vector - p, Vector3.ProjectOnPlane(vector2 - p, axis), axis), axis) * r;
        }
        return r;
    }

    public static Vector3 ScaleHandle(Vector3 v, Vector3 p, Quaternion r, float size)
    {
        for (int i = 0; i < 3; i++)
        {
            Vector3 vector = r * i switch
            {
                1 => Vector3.up, 
                0 => Vector3.right, 
                _ => Vector3.forward, 
            };
            Vector3 vector2 = p + vector * size;
            Tip(p, vector, size, i switch
            {
                1 => yAxisColor, 
                0 => xAxisColor, 
                _ => zAxisColor, 
            });
            Vector3 vector3 = G(vector2, size * 0.15f, vector);
            if (vector3 != vector2)
            {
                v[i] *= Mathf.Max(0.01f, 1f + Vector3.Dot(vector3 - vector2, vector) / size);
            }
        }
        return v;
    }

    public static bool Button(Vector3 p, Quaternion r, float size, float pick, CapFunction cap)
    {
        cap?.Invoke(0, p, r, size, EventType.Repaint);
        int num = next++;
        grips.Add(new Grip
        {
            id = num,
            at = W(p),
            size = pick,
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

    public static void DotHandleCap(int id, Vector3 p, Quaternion r, float s, EventType e)
    {
        bool onTop = Gizmos.onTop;
        Gizmos.onTop = true;
        Gizmos.DrawWireCube(p, Vector3.one * s * 2f);
        Gizmos.onTop = onTop;
    }

    public static void CubeHandleCap(int id, Vector3 p, Quaternion r, float s, EventType e)
    {
        Gizmos.DrawMesh(Mesh.Builtin(PrimitiveType.Cube), p, r, Vector3.one * s);
    }

    public static void SphereHandleCap(int id, Vector3 p, Quaternion r, float s, EventType e)
    {
        Gizmos.DrawSphere(p, s * 0.5f);
    }

    public static void CylinderHandleCap(int id, Vector3 p, Quaternion r, float s, EventType e)
    {
        Gizmos.DrawMesh(Mesh.Builtin(PrimitiveType.Cylinder), p, r * Quaternion.Euler(90f, 0f, 0f), new Vector3(s, s * 0.5f, s));
    }

    public static void CircleHandleCap(int id, Vector3 p, Quaternion r, float s, EventType e)
    {
        Gizmos.DrawCircle(p, r * Vector3.forward, s);
    }

    public static void RectangleHandleCap(int id, Vector3 p, Quaternion r, float s, EventType e)
    {
        Vector3 vector = r * Vector3.right * s;
        Vector3 vector2 = r * Vector3.up * s;
        Gizmos.DrawLine(p - vector - vector2, p + vector - vector2);
        Gizmos.DrawLine(p + vector - vector2, p + vector + vector2);
        Gizmos.DrawLine(p + vector + vector2, p - vector + vector2);
        Gizmos.DrawLine(p - vector + vector2, p - vector - vector2);
    }

    public static void ConeHandleCap(int id, Vector3 p, Quaternion r, float s, EventType e)
    {
        Tip(p - r * Vector3.forward * s * 0.5f, r * Vector3.forward, s, color);
    }

    public static void ArrowHandleCap(int id, Vector3 p, Quaternion r, float s, EventType e)
    {
        Tip(p, r * Vector3.forward, s, color);
    }
}

public static class SessionState
{
    private static readonly Dictionary<string, object> d = new Dictionary<string, object>();

    public static bool GetBool(string k, bool v)
    {
        if (!d.TryGetValue(k, out var value))
        {
            return v;
        }
        return (bool)value;
    }

    public static void SetBool(string k, bool v)
    {
        d[k] = v;
    }

    public static int GetInt(string k, int v)
    {
        if (!d.TryGetValue(k, out var value))
        {
            return v;
        }
        return (int)value;
    }

    public static void SetInt(string k, int v)
    {
        d[k] = v;
    }

    public static string GetString(string k, string v)
    {
        if (!d.TryGetValue(k, out var value))
        {
            return v;
        }
        return (string)value;
    }

    public static void SetString(string k, string v)
    {
        d[k] = v;
    }
}

public sealed class MenuCommand(Object c, int userData = 0)
{
    public Object context = c;

    public int userData = userData;
}

public class Editor : ScriptableObject
{
    private SerializedObject so;

    public Star3D.Object target { get; internal set; }

    public Star3D.Object[] targets { get; internal set; } = Array.Empty<Star3D.Object>();

    public SerializedObject serializedObject => so ?? (so = new SerializedObject(targets));

    public static Editor CreateEditor(Star3D.Object o, Type t = null)
    {
        if ((object)t == null)
        {
            t = Of(o.GetType()) ?? typeof(Editor);
        }
        Editor editor = (Editor)ScriptableObject.CreateInstance(t);
        editor.target = o;
        editor.targets = new Star3D.Object[1] { o };
        Call(editor, "OnEnable");
        return editor;
    }

    public static Editor CreateEditor(Star3D.Object[] o, Type t = null)
    {
        Editor editor = CreateEditor(o[0], t);
        editor.targets = o;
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

public static class PrefabUtility
{
    public static Object InstantiatePrefab(Object p, Transform parent = null)
    {
        object obj;
        if (!(p is PrefabAsset prefab))
        {
            if (p is GameObject o)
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
        GameObject gameObject = ((prefab2 != null) ? Object.Instantiate(prefab2.Root, parent) : Object.Instantiate((GameObject)p, parent));
        gameObject.name = p.name;
        return gameObject;
    }

    public static Object InstantiatePrefab(Object p, Scene s)
    {
        return InstantiatePrefab(p);
    }

    public static GameObject SaveAsPrefabAsset(GameObject g, string path)
    {
        EditorHost.prefab?.Invoke(g, path);
        EditorHost.refresh?.Invoke();
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    public static GameObject SaveAsPrefabAssetAndConnect(GameObject g, string path, InteractionMode m)
    {
        var saved = SaveAsPrefabAsset(g, path);
        EditorHost.connect?.Invoke(g, path);
        return saved;
    }

    public static string GetPrefabAssetPathOfNearestInstanceRoot(Object o)
    {
        return AssetDatabase.GetAssetPath(o);
    }

    public static bool IsPartOfAnyPrefab(Object o)
    {
        return AssetDatabase.GetAssetPath(o) != "";
    }

    public static bool IsPartOfPrefabInstance(Object o)
    {
        return IsPartOfAnyPrefab(o);
    }

    public static void RecordPrefabInstancePropertyModifications(Object o)
    {
    }
}

[AttributeUsage(AttributeTargets.Method)]
public sealed class InitializeOnLoadMethodAttribute : Attribute
{
}

public static class ObjectNames
{
    public static string NicifyVariableName(string n)
    {
        n = n.TrimStart('_');
        if (n.StartsWith("m_"))
        {
            n = n.Substring(2);
        }
        else if (n.Length > 1 && n[0] == 'k' && char.IsUpper(n[1]))
        {
            n = n.Substring(1);
        }
        StringBuilder stringBuilder = new StringBuilder();
        for (int i = 0; i < n.Length; i++)
        {
            if (i == 0)
            {
                stringBuilder.Append(char.ToUpper(n[0]));
                continue;
            }
            if (char.IsUpper(n[i]) && (!char.IsUpper(n[i - 1]) || (i + 1 < n.Length && char.IsLower(n[i + 1]))))
            {
                stringBuilder.Append(' ');
            }
            stringBuilder.Append(n[i]);
        }
        return stringBuilder.ToString();
    }

    public static string GetUniqueName(string[] have, string name)
    {
        if (!have.Contains(name))
        {
            return name;
        }
        int num = 1;
        while (have.Contains($"{name} ({num})"))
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

    public virtual void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.PropertyField(position, property, label, kids: true);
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

public class SerializedProperty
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

    public int depth => propertyPath.Count((char c) => c == '.');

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
            List<object> list = Copy();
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

    private List<object> Copy()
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

    public SerializedProperty GetArrayElementAtIndex(int i)
    {
        return new SerializedProperty(so, "Element " + i, propertyPath + ".Array.data[" + i + "]", Item, () => ((IList)get())[i], (object v) =>
        {
            IList list = (IList)get();
            list[i] = v;
            set(list);
        });
    }

    public void InsertArrayElementAtIndex(int i)
    {
        List<object> list = Copy();
        list.Insert(Math.Clamp(i, 0, list.Count), (list.Count > 0) ? Twin(list[Math.Clamp(i, 0, list.Count - 1)]) : New());
        Put(list);
    }

    public void DeleteArrayElementAtIndex(int i)
    {
        List<object> list = Copy();
        list.RemoveAt(i);
        Put(list);
    }

    public bool MoveArrayElement(int a, int b)
    {
        List<object> list = Copy();
        if (a < 0 || b < 0 || a >= list.Count || b >= list.Count)
        {
            return false;
        }
        object item = list[a];
        list.RemoveAt(a);
        list.Insert(b, item);
        Put(list);
        return true;
    }

    public void ClearArray()
    {
        Put(new List<object>());
    }

    public bool DeleteCommand()
    {
        return false;
    }

    public SerializedProperty FindPropertyRelative(string n)
    {
        SerializedProperty serializedProperty = this;
        string[] array = n.Split('.');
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

    public SerializedProperty Copy_()
    {
        return (SerializedProperty)MemberwiseClone();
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
    BoundsInt = 23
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

public enum BuildTarget
{
    Android = 13
}

public static class AssetDatabase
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
        ["font"] = new string[3] { ".ttf", ".otf", ".ttc" },
        ["textasset"] = new string[8] { ".txt", ".json", ".csv", ".xml", ".md", ".yaml", ".bytes", ".html" },
        ["visualtreeasset"] = new string[1] { ".uxml" },
        ["stylesheet"] = new string[2] { ".uss", ".tss" },
        ["videoclip"] = new string[4] { ".mp4", ".webm", ".mkv", ".mov" }
    };

    private static string[] Files => EditorHost.files?.Invoke() ?? Array.Empty<string>();

    /// The pictures and materials that come with the engine, by the names Unity gives them.
    public static T GetBuiltinExtraResource<T>(string p) where T : Star3D.Object => GetBuiltinExtraResource(typeof(T), p) as T;
    public static Star3D.Object GetBuiltinExtraResource(Type t, string p)
    {
        var n = System.IO.Path.GetFileNameWithoutExtension(p); if (n == "Sprites-Default") n = "Default-Particle"; if (n is "Default-Diffuse" or "Default-Material" or "Lit") n = "Default-Material";
        return typeof(Star3D.Sprite).IsAssignableFrom(t) ? Star3D.UI.Skin.Names.Contains(n) ? Star3D.Assets.Get("builtin/UI/" + n) : null : Star3D.Assets.Get("builtin/" + n);
    }

    public static T LoadAssetAtPath<T>(string p) where T : Star3D.Object
    {
        return LoadAssetAtPath(p, typeof(T)) as T;
    }

    public static Star3D.Object LoadAssetAtPath(string p, Type t)
    {
        string text = EditorHost.guidOf?.Invoke(p);
        if (text == null)
        {
            return null;
        }
        Asset asset = Assets.Get(text, t);
        if (t == typeof(GameObject) && asset is PrefabAsset prefab)
        {
            return prefab.Root;
        }
        if (t == typeof(Sprite) && asset is Texture2D texture2D)
        {
            return texture2D.sprites.FirstOrDefault();
        }
        if (!t.IsInstanceOfType(asset))
        {
            return LoadAllAssetRepresentationsAtPath(p).FirstOrDefault(t.IsInstanceOfType);
        }
        return asset;
    }

    public static Star3D.Object LoadMainAssetAtPath(string p)
    {
        return LoadAssetAtPath(p, typeof(Star3D.Object));
    }

    /// Everything inside a file apart from the file itself: a model's clips, meshes, materials and avatar, a picture's sprites.
    public static Star3D.Object[] LoadAllAssetRepresentationsAtPath(string p) => LoadAllAssetsAtPath(p).Skip(1).ToArray();
    public static Star3D.Object[] LoadAllAssetsAtPath(string p)
    {
        if (EditorHost.guidOf?.Invoke(p) is { } mg && Assets.Get(mg) is ModelAsset model) return [model.Root, .. model.Parts.Values];
        Star3D.Object obj = LoadMainAssetAtPath(p);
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
    public static string GetAssetPath(Star3D.Object o)
    {
        object obj;
        if (o is Asset { guid: { } guid })
        {
            obj = EditorHost.pathOf?.Invoke(guid.Split('#')[0]) ?? "";
        }
        else
        {
            if (o == null)
            {
                return "";
            }
            obj = Source(o) is { } own ? EditorHost.pathOf?.Invoke(own.Split('#')[0]) : null;
            if (obj == null)
            {
                return "";
            }
        }
        return (string)obj;
    }

    public static string GUIDToAssetPath(string g)
    {
        return EditorHost.pathOf?.Invoke(g) ?? "";
    }

    public static string AssetPathToGUID(string p)
    {
        return EditorHost.guidOf?.Invoke(p) ?? "";
    }

    public static bool Contains(Star3D.Object o)
    {
        return GetAssetPath(o) != "";
    }

    public static string[] GetAllAssetPaths()
    {
        return Files;
    }

    public static bool IsValidFolder(string p)
    {
        return Directory.Exists(EditorHost.full(p));
    }

    public static string CreateFolder(string parent, string n)
    {
        Directory.CreateDirectory(Path.Combine(EditorHost.full(parent), n));
        Refresh();
        return parent + "/" + n;
    }

    public static string[] GetSubFolders(string p)
    {
        if (!Directory.Exists(EditorHost.full(p)))
        {
            return Array.Empty<string>();
        }
        return (from d in Directory.GetDirectories(EditorHost.full(p))
            select p + "/" + Path.GetFileName(d)).ToArray();
    }

    public static string[] FindAssets(string filter, string[] folders = null)
    {
        string[] array = filter.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        IEnumerable<string> source = Files.Where((string f) => f.StartsWith("Assets/"));
        if (folders != null)
        {
            source = source.Where((string f) => folders.Any((string d) => f.StartsWith(d.TrimEnd('/') + "/")));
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
                    if (f.EndsWith(".asset"))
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
            else if (!w.StartsWith("l:"))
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

    public static void CreateAsset(Star3D.Object o, string p)
    {
        EditorHost.store?.Invoke(o, p);
        Refresh();
    }

    public static void SaveAssets()
    {
    }

    public static void SaveAssetIfDirty(Star3D.Object o)
    {
        EditorHost.store?.Invoke(o, null);
    }

    public static void Refresh(ImportAssetOptions o = ImportAssetOptions.Default)
    {
        EditorHost.refresh?.Invoke();
    }

    public static void ImportAsset(string p, ImportAssetOptions o = ImportAssetOptions.Default)
    {
        string text = AssetPathToGUID(p);
        if (text != null && text.Length > 0)
        {
            Assets.Forget(text);
        }
        Refresh();
    }

    public static void WriteImportSettingsIfDirty(string p)
    {
    }

    private static void Move_(string a, string b, bool copy)
    {
        string text = EditorHost.full(a);
        string text2 = EditorHost.full(b);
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

    public static string MoveAsset(string a, string b)
    {
        try
        {
            Move_(a, b, copy: false);
            return "";
        }
        catch (IOException ex)
        {
            return ex.Message;
        }
    }

    public static string RenameAsset(string a, string n)
    {
        string extension = Path.GetExtension(a);
        return MoveAsset(a, a.Substring(0, a.LastIndexOf('/') + 1) + n + (n.EndsWith(extension) ? "" : extension));
    }

    public static bool CopyAsset(string a, string b)
    {
        try
        {
            Move_(a, b, copy: true);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    public static bool DeleteAsset(string p)
    {
        string text = EditorHost.full(p);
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

    public static bool MoveAssetToTrash(string p)
    {
        return DeleteAsset(p);
    }

    public static string GenerateUniqueAssetPath(string p)
    {
        string extension = Path.GetExtension(p);
        int length = extension.Length;
        string value = p.Substring(0, p.Length - length);
        string text = p;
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

    public static string[] GetDependencies(string p, bool all = true)
    {
        string t = (File.Exists(EditorHost.full(p)) ? File.ReadAllText(EditorHost.full(p)) : "");
        return Files.Where((string f) =>
        {
            if (!(f == p))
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

    public static bool OpenAsset(Star3D.Object o)
    {
        EditorHost.open?.Invoke(o);
        return true;
    }
}

public class EditorWindow : ScriptableObject
{
    internal static readonly List<EditorWindow> open = new List<EditorWindow>();

    public static IReadOnlyList<EditorWindow> Opened => open;

    public GUIContent titleContent { get; set; } = new GUIContent("");

    public Vector2 minSize { get; set; }

    public Vector2 maxSize { get; set; }

    public Rect position { get; set; } = new Rect(0f, 0f, 400f, 600f);

    public bool maximized { get; set; }

    public bool wantsMouseMove { get; set; }

    public static EditorWindow focusedWindow => open.LastOrDefault();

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
            editorWindow.titleContent = new GUIContent(ObjectNames.NicifyVariableName(t.Name));
        }
        editorWindow.Show();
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
        Show();
    }

    public void ShowPopup()
    {
        Show();
    }

    public void ShowModal()
    {
        Show();
    }

    public void Focus()
    {
        Show();
    }

    public void Close()
    {
        if (open.Remove(this))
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

    public void ShowNotification(GUIContent c)
    {
        EditorHost.toast?.Invoke(c.text);
    }

    public void RemoveNotification()
    {
    }
}

public static class BuildPipeline
{
    public static bool isBuildingPlayer => false;
}

public static class EditorUtility
{
    public static void SetDirty(Star3D.Object o)
    {
        EditorHost.store?.Invoke(o, null);
        EditorHost.dirty?.Invoke();
    }

    public static bool IsPersistent(Star3D.Object o)
    {
        return AssetDatabase.Contains(o);
    }

    public static bool DisplayDialog(string title, string text, string ok, string cancel = "")
    {
        return EditorHost.ask?.Invoke(title, text, ok, cancel) ?? throw new Waiting();
    }

    public static int DisplayDialogComplex(string title, string text, string ok, string cancel, string alt)
    {
        return (!DisplayDialog(title, text, ok, cancel)) ? 1 : 0;
    }

    public static string SaveFilePanelInProject(string title, string name, string ext, string text)
    {
        string text2 = EditorHost.askName?.Invoke(title, name, text) ?? throw new Waiting();
        if (!(text2 == ""))
        {
            return "Assets/" + text2.Replace("Assets/", "") + (text2.EndsWith("." + ext) ? "" : ("." + ext));
        }
        return "";
    }

    public static void DisplayProgressBar(string title, string text, float v)
    {
    }

    public static bool DisplayCancelableProgressBar(string title, string text, float v)
    {
        return false;
    }

    public static void ClearProgressBar()
    {
    }

    public static void CopySerialized(Star3D.Object a, Star3D.Object b)
    {
        Field[] array = Field.Of(a.GetType());
        foreach (Field field in array)
        {
            field.Write(b, field.Read(a));
        }
    }

    public static void FocusProjectWindow()
    {
    }

    public static void RequestScriptReload()
    {
        EditorHost.refresh?.Invoke();
    }

    public static void OpenWithDefaultApp(string p)
    {
        EditorHost.open?.Invoke(AssetDatabase.LoadMainAssetAtPath(p));
    }

    public static string FormatBytes(long b)
    {
        if (b > 1048576)
        {
            return $"{(double)b / 1048576.0:0.0} MB";
        }
        return $"{(double)b / 1024.0:0.0} KB";
    }

    public static GameObject CreateGameObjectWithHideFlags(string n, HideFlags f, params Type[] t)
    {
        GameObject gameObject = new GameObject(n);
        foreach (Type t2 in t)
        {
            gameObject.AddComponent(t2);
        }
        return gameObject;
    }
}

public enum ImportAssetOptions
{
    Default,
    ForceUpdate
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
public sealed class MenuItem(string itemName, bool isValidateFunction = false, int priority = 1000) : Attribute
{
    public readonly string menuItem = itemName;

    public readonly bool validate = isValidateFunction;

    public readonly int priority = priority;
}

public static class EditorGUI
{
    public sealed class DisabledScope : GUI.Scope
    {
        public DisabledScope(bool off)
            : base(EndDisabledGroup)
        {
            BeginDisabledGroup(off);
        }
    }

    public sealed class DisabledGroupScope : GUI.Scope
    {
        public DisabledGroupScope(bool off)
            : base(EndDisabledGroup)
        {
            BeginDisabledGroup(off);
        }
    }

    public sealed class IndentLevelScope : GUI.Scope
    {
        public IndentLevelScope(int n = 1)
            : base(() =>
            {
                indentLevel -= n;
            })
        {
            indentLevel += n;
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

    public static void BeginDisabledGroup(bool off)
    {
        offs.Push(GUI.enabled);
        GUI.enabled &= !off;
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

    public static GUIContent BeginProperty(Rect r, GUIContent l, SerializedProperty p)
    {
        return l ?? new GUIContent(p.displayName);
    }

    public static void EndProperty()
    {
    }

    public static Rect PrefixLabel(Rect r, GUIContent l)
    {
        A(new Rect(r.x, r.y, EditorGUIUtility.labelWidth, r.height), () =>
        {
            Form.Now?.Label(l, EditorStyles.label);
            return 0;
        });
        return new Rect(r.x + EditorGUIUtility.labelWidth, r.y, r.width - EditorGUIUtility.labelWidth, r.height);
    }

    public static Rect PrefixLabel(Rect r, int id, GUIContent l)
    {
        return PrefixLabel(r, l);
    }

    public static Rect IndentedRect(Rect r)
    {
        return new Rect(r.x + (float)(indentLevel * 15), r.y, r.width - (float)(indentLevel * 15), r.height);
    }

    public static float GetPropertyHeight(SerializedProperty p, bool kids = true)
    {
        return 20 * (1 + ((p.isExpanded & kids) ? p.Kids().Count() : 0));
    }

    public static float GetPropertyHeight(SerializedProperty p, GUIContent l, bool kids = true)
    {
        return GetPropertyHeight(p, kids);
    }

    public static bool PropertyField(Rect r, SerializedProperty p, bool kids = false)
    {
        return A(r, () => EditorGUILayout.PropertyField(p, kids));
    }

    public static bool PropertyField(Rect r, SerializedProperty p, GUIContent l, bool kids = false)
    {
        return A(r, () => EditorGUILayout.PropertyField(p, l, kids));
    }

    public static void LabelField(Rect r, string t)
    {
        A(r, () =>
        {
            EditorGUILayout.LabelField(t);
            return 0;
        });
    }

    public static void LabelField(Rect r, GUIContent t)
    {
        LabelField(r, t.text);
    }

    public static void LabelField(Rect r, string t, string v)
    {
        A(r, () =>
        {
            EditorGUILayout.LabelField(t, v);
            return 0;
        });
    }

    public static void LabelField(Rect r, string t, GUIStyle s)
    {
        A(r, () =>
        {
            EditorGUILayout.LabelField(t, s);
            return 0;
        });
    }

    public static int IntField(Rect r, int v)
    {
        return A(r, () => EditorGUILayout.IntField(v));
    }

    public static int IntField(Rect r, string l, int v)
    {
        return A(r, () => EditorGUILayout.IntField(l, v));
    }

    public static float FloatField(Rect r, float v)
    {
        return A(r, () => EditorGUILayout.FloatField(v));
    }

    public static float FloatField(Rect r, string l, float v)
    {
        return A(r, () => EditorGUILayout.FloatField(l, v));
    }

    public static float FloatField(Rect r, GUIContent l, float v)
    {
        return FloatField(r, l.text, v);
    }

    public static string TextField(Rect r, string v)
    {
        return A(r, () => EditorGUILayout.TextField(v));
    }

    public static string TextField(Rect r, string l, string v)
    {
        return A(r, () => EditorGUILayout.TextField(l, v));
    }

    public static string TextArea(Rect r, string v)
    {
        return A(r, () => EditorGUILayout.TextArea(v));
    }

    public static bool Toggle(Rect r, bool v)
    {
        return A(r, () => EditorGUILayout.Toggle(v));
    }

    public static bool Toggle(Rect r, string l, bool v)
    {
        return A(r, () => EditorGUILayout.Toggle(l, v));
    }

    public static bool ToggleLeft(Rect r, string l, bool v)
    {
        return A(r, () => EditorGUILayout.ToggleLeft(l, v));
    }

    public static float Slider(Rect r, float v, float a, float b)
    {
        return A(r, () => EditorGUILayout.Slider(v, a, b));
    }

    public static float Slider(Rect r, string l, float v, float a, float b)
    {
        return A(r, () => EditorGUILayout.Slider(l, v, a, b));
    }

    public static float Slider(Rect r, GUIContent l, float v, float a, float b)
    {
        return Slider(r, l.text, v, a, b);
    }

    public static void Slider(Rect r, SerializedProperty p, float a, float b, GUIContent l)
    {
        p.floatValue = Slider(r, l.text, p.floatValue, a, b);
    }

    public static void Slider(Rect r, SerializedProperty p, float a, float b)
    {
        Slider(r, p, a, b, new GUIContent(p.displayName));
    }

    public static int IntSlider(Rect r, string l, int v, int a, int b)
    {
        return A(r, () => EditorGUILayout.IntSlider(l, v, a, b));
    }

    public static int IntSlider(Rect r, GUIContent l, int v, int a, int b)
    {
        return IntSlider(r, l.text, v, a, b);
    }

    public static void IntSlider(Rect r, SerializedProperty p, int a, int b, GUIContent l)
    {
        p.intValue = IntSlider(r, l.text, p.intValue, a, b);
    }

    public static void MinMaxSlider(Rect r, string l, ref float a, ref float b, float lo, float hi)
    {
        float x = a;
        float y = b;
        A(r, () =>
        {
            EditorGUILayout.MinMaxSlider(l, ref x, ref y, lo, hi);
            return 0;
        });
        a = x;
        b = y;
    }

    public static void MinMaxSlider(Rect r, ref float a, ref float b, float lo, float hi)
    {
        MinMaxSlider(r, "", ref a, ref b, lo, hi);
    }

    public static void MinMaxSlider(Rect r, GUIContent l, ref float a, ref float b, float lo, float hi)
    {
        MinMaxSlider(r, l.text, ref a, ref b, lo, hi);
    }

    public static int Popup(Rect r, int i, string[] o)
    {
        return A(r, () => EditorGUILayout.Popup(i, o));
    }

    public static int Popup(Rect r, string l, int i, string[] o)
    {
        return A(r, () => EditorGUILayout.Popup(l, i, o));
    }

    public static Enum EnumPopup(Rect r, Enum v)
    {
        return A(r, () => EditorGUILayout.EnumPopup(v));
    }

    public static Enum EnumPopup(Rect r, string l, Enum v)
    {
        return A(r, () => EditorGUILayout.EnumPopup(l, v));
    }

    public static Color ColorField(Rect r, Color v)
    {
        return A(r, () => EditorGUILayout.ColorField(v));
    }

    public static Color ColorField(Rect r, string l, Color v)
    {
        return A(r, () => EditorGUILayout.ColorField(l, v));
    }

    public static Vector2 Vector2Field(Rect r, string l, Vector2 v)
    {
        return A(r, () => EditorGUILayout.Vector2Field(l, v));
    }

    public static Vector3 Vector3Field(Rect r, string l, Vector3 v)
    {
        return A(r, () => EditorGUILayout.Vector3Field(l, v));
    }

    public static AnimationCurve CurveField(Rect r, string l, AnimationCurve v)
    {
        return A(r, () => EditorGUILayout.CurveField(l, v));
    }

    public static Star3D.Object ObjectField(Rect r, Star3D.Object v, Type t, bool scene)
    {
        return A(r, () => EditorGUILayout.ObjectField(v, t, scene));
    }

    public static Star3D.Object ObjectField(Rect r, string l, Star3D.Object v, Type t, bool scene)
    {
        return A(r, () => EditorGUILayout.ObjectField(l, v, t, scene));
    }

    public static void ObjectField(Rect r, SerializedProperty p, GUIContent l)
    {
        PropertyField(r, p, l);
    }

    public static bool Foldout(Rect r, bool v, string l, bool toggleOnLabelClick = true)
    {
        return A(r, () => EditorGUILayout.Foldout(v, l));
    }

    public static bool Foldout(Rect r, bool v, GUIContent l, bool toggleOnLabelClick = true)
    {
        return Foldout(r, v, l.text);
    }

    public static string TagField(Rect r, string v)
    {
        return A(r, () => EditorGUILayout.TagField(v));
    }

    public static string TagField(Rect r, GUIContent l, string v)
    {
        return A(r, () => EditorGUILayout.TagField(l.text, v));
    }

    public static int LayerField(Rect r, string l, int v)
    {
        return A(r, () => EditorGUILayout.LayerField(l, v));
    }

    public static void HelpBox(Rect r, string t, MessageType k)
    {
        A(r, () =>
        {
            EditorGUILayout.HelpBox(t, k);
            return 0;
        });
    }

    public static void ProgressBar(Rect r, float v, string t)
    {
        A(r, () =>
        {
            Form.Now?.Add("progress", t, v);
            return 0;
        });
    }

    public static void DrawRect(Rect r, Color c)
    {
        A(r, () =>
        {
            Form.Cell cell = Form.Now?.Add("line", "");
            if (cell != null)
            {
                cell.tint = c;
            }
            return 0;
        });
    }

    public static void DrawTextureTransparent(Rect r, Texture t)
    {
        DrawPreviewTexture(r, t);
    }

    public static void DrawPreviewTexture(Rect r, Texture t)
    {
        A(r, () =>
        {
            Form.Cell cell = Form.Now?.Add("image", "");
            if (cell != null)
            {
                cell.image = t;
                cell.max = r.height;
            }
            return 0;
        });
    }

    public static void DropShadowLabel(Rect r, string t)
    {
        LabelField(r, t);
    }
}

public static class EditorStyles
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

public static class EditorGUILayout
{
    public sealed class HorizontalScope : GUI.Scope
    {
        public Rect rect => full;

        public HorizontalScope(params GUILayoutOption[] o)
            : base(EndHorizontal)
        {
            BeginHorizontal(o);
        }

        public HorizontalScope(GUIStyle s, params GUILayoutOption[] o)
            : base(EndHorizontal)
        {
            BeginHorizontal(s, o);
        }
    }

    public sealed class VerticalScope : GUI.Scope
    {
        public Rect rect => full;

        public VerticalScope(params GUILayoutOption[] o)
            : base(EndVertical)
        {
            BeginVertical(o);
        }

        public VerticalScope(GUIStyle s, params GUILayoutOption[] o)
            : base(EndVertical)
        {
            BeginVertical(s, o);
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

        public ScrollViewScope(Vector2 p, params GUILayoutOption[] o)
            : base(EndScrollView)
        {
            scrollPosition = p;
            BeginScrollView(p, o);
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

    public static bool PropertyField(SerializedProperty p, bool kids = true, params GUILayoutOption[] o)
    {
        return PropertyField(p, new GUIContent(p.displayName, p.tooltip), kids, o);
    }

    public static bool PropertyField(SerializedProperty p, params GUILayoutOption[] o)
    {
        return PropertyField(p, kids: true, o);
    }

    public static bool PropertyField(SerializedProperty p, GUIContent l, params GUILayoutOption[] o)
    {
        return PropertyField(p, l, kids: true, o);
    }

    public static bool PropertyField(SerializedProperty p, GUIContent l, bool kids, params GUILayoutOption[] o)
    {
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

    public static void LabelField(string t, params GUILayoutOption[] o)
    {
        F.Label(new GUIContent(t), EditorStyles.label, o);
    }

    public static void LabelField(GUIContent t, params GUILayoutOption[] o)
    {
        F.Label(t, EditorStyles.label, o);
    }

    public static void LabelField(string t, GUIStyle s, params GUILayoutOption[] o)
    {
        F.Label(new GUIContent(t), s, o);
    }

    public static void LabelField(GUIContent t, GUIStyle s, params GUILayoutOption[] o)
    {
        F.Label(t, s, o);
    }

    public static void LabelField(string t, string v, params GUILayoutOption[] o)
    {
        F.Add("pair", t, null, null, o).text = v ?? "";
    }

    public static void LabelField(GUIContent t, GUIContent v, params GUILayoutOption[] o)
    {
        LabelField(t.text, v.text, o);
    }

    public static void PrefixLabel(string t)
    {
        LabelField(t);
    }

    public static void SelectableLabel(string t, params GUILayoutOption[] o)
    {
        LabelField(t, o);
    }

    public static int IntField(string l, int v, params GUILayoutOption[] o)
    {
        return V(l, v, o);
    }

    public static int IntField(GUIContent l, int v, params GUILayoutOption[] o)
    {
        return V(l.text, v, o);
    }

    public static int IntField(int v, params GUILayoutOption[] o)
    {
        return V(N, v, o);
    }

    public static int DelayedIntField(string l, int v, params GUILayoutOption[] o)
    {
        return V(l, v, o);
    }

    public static long LongField(string l, long v, params GUILayoutOption[] o)
    {
        return V(l, v, o);
    }

    public static float FloatField(string l, float v, params GUILayoutOption[] o)
    {
        return V(l, v, o);
    }

    public static float FloatField(GUIContent l, float v, params GUILayoutOption[] o)
    {
        return V(l.text, v, o);
    }

    public static float FloatField(float v, params GUILayoutOption[] o)
    {
        return V(N, v, o);
    }

    public static float DelayedFloatField(string l, float v, params GUILayoutOption[] o)
    {
        return V(l, v, o);
    }

    public static double DoubleField(string l, double v, params GUILayoutOption[] o)
    {
        return V(l, v, o);
    }

    public static string TextField(string l, string v, params GUILayoutOption[] o)
    {
        return V(l, v ?? "", o) ?? "";
    }

    public static string TextField(GUIContent l, string v, params GUILayoutOption[] o)
    {
        return TextField(l.text, v, o);
    }

    public static string TextField(string v, params GUILayoutOption[] o)
    {
        return V(N, v ?? "", o) ?? "";
    }

    public static string DelayedTextField(string l, string v, params GUILayoutOption[] o)
    {
        return TextField(l, v, o);
    }

    public static string PasswordField(string l, string v, params GUILayoutOption[] o)
    {
        return F.Take("password", l, v ?? "", typeof(string), o);
    }

    public static string TextArea(string v, params GUILayoutOption[] o)
    {
        return F.Take("area", N, v ?? "", typeof(string), o) ?? "";
    }

    public static string TextArea(string v, GUIStyle s, params GUILayoutOption[] o)
    {
        return TextArea(v, o);
    }

    public static bool Toggle(string l, bool v, params GUILayoutOption[] o)
    {
        return V(l, v, o);
    }

    public static bool Toggle(GUIContent l, bool v, params GUILayoutOption[] o)
    {
        return V(l.text, v, o);
    }

    public static bool Toggle(bool v, params GUILayoutOption[] o)
    {
        return V(N, v, o);
    }

    public static bool ToggleLeft(string l, bool v, params GUILayoutOption[] o)
    {
        return F.Take("toggle", l, v, typeof(bool), o);
    }

    public static bool ToggleLeft(GUIContent l, bool v, params GUILayoutOption[] o)
    {
        return ToggleLeft(l.text, v, o);
    }

    public static float Slider(string l, float v, float a, float b, params GUILayoutOption[] o)
    {
        return F.Take("slider", l, v, typeof(float), o, (Form.Cell c) =>
        {
            c.min = a;
            c.max = b;
        });
    }

    public static float Slider(GUIContent l, float v, float a, float b, params GUILayoutOption[] o)
    {
        return Slider(l.text, v, a, b, o);
    }

    public static float Slider(float v, float a, float b, params GUILayoutOption[] o)
    {
        return Slider(N, v, a, b, o);
    }

    public static void Slider(SerializedProperty p, float a, float b, params GUILayoutOption[] o)
    {
        p.floatValue = Slider(p.displayName, p.floatValue, a, b, o);
    }

    public static int IntSlider(string l, int v, int a, int b, params GUILayoutOption[] o)
    {
        return F.Take("slider", l, v, typeof(int), o, (Form.Cell c) =>
        {
            c.min = a;
            c.max = b;
        });
    }

    public static int IntSlider(GUIContent l, int v, int a, int b, params GUILayoutOption[] o)
    {
        return IntSlider(l.text, v, a, b, o);
    }

    public static int IntSlider(int v, int a, int b, params GUILayoutOption[] o)
    {
        return IntSlider(N, v, a, b, o);
    }

    public static void IntSlider(SerializedProperty p, int a, int b, params GUILayoutOption[] o)
    {
        p.intValue = IntSlider(p.displayName, p.intValue, a, b, o);
    }

    public static void MinMaxSlider(string l, ref float a, ref float b, float lo, float hi, params GUILayoutOption[] o)
    {
        float v = a;
        float v2 = b;
        v = Slider(l + " min", v, lo, hi);
        v2 = Slider(l + " max", v2, lo, hi);
        if (v != a && v > v2)
        {
            v2 = v;
        }
        if (v2 != b && v2 < v)
        {
            v = v2;
        }
        a = v;
        b = v2;
    }

    public static void MinMaxSlider(GUIContent l, ref float a, ref float b, float lo, float hi, params GUILayoutOption[] o)
    {
        MinMaxSlider(l.text, ref a, ref b, lo, hi);
    }

    public static void MinMaxSlider(ref float a, ref float b, float lo, float hi, params GUILayoutOption[] o)
    {
        MinMaxSlider("Range", ref a, ref b, lo, hi);
    }

    public static int Popup(string l, int i, string[] opts, params GUILayoutOption[] o)
    {
        return F.Take("popup", l, i, typeof(int), o, (Form.Cell c) =>
        {
            c.options = opts;
        });
    }

    public static int Popup(int i, string[] opts, params GUILayoutOption[] o)
    {
        return Popup(N, i, opts, o);
    }

    public static int Popup(GUIContent l, int i, GUIContent[] opts, params GUILayoutOption[] o)
    {
        return Popup(l.text, i, opts.Select((GUIContent x) => x.text).ToArray(), o);
    }

    public static int IntPopup(string l, int v, string[] names, int[] vals, params GUILayoutOption[] o)
    {
        int num = Popup(l, Array.IndexOf(vals, v), names, o);
        if (num < 0 || num >= vals.Length)
        {
            return v;
        }
        return vals[num];
    }

    public static int IntPopup(int v, string[] names, int[] vals, params GUILayoutOption[] o)
    {
        return IntPopup(N, v, names, vals, o);
    }

    public static int MaskField(string l, int m, string[] opts, params GUILayoutOption[] o)
    {
        return F.Take("mask", l, m, typeof(int), o, (Form.Cell c) =>
        {
            c.options = opts;
        });
    }

    public static int MaskField(int m, string[] opts, params GUILayoutOption[] o)
    {
        return MaskField(N, m, opts, o);
    }

    public static Enum EnumPopup(string l, Enum v, params GUILayoutOption[] o)
    {
        return (Enum)F.Take("value", l, (object)v, v.GetType(), o, (Action<Form.Cell>)null);
    }

    public static Enum EnumPopup(GUIContent l, Enum v, params GUILayoutOption[] o)
    {
        return EnumPopup(l.text, v, o);
    }

    public static Enum EnumPopup(Enum v, params GUILayoutOption[] o)
    {
        return EnumPopup(N, v, o);
    }

    public static Enum EnumFlagsField(string l, Enum v, params GUILayoutOption[] o)
    {
        object[] array = Enum.GetValues(v.GetType()).Cast<object>().Where((object x) =>
        {
            long num5 = Convert.ToInt64(x);
            return num5 > 0 && (num5 & (num5 - 1)) == 0;
        })
            .ToArray();
        int num = 0;
        for (int num2 = 0; num2 < array.Length; num2++)
        {
            if (v.HasFlag((Enum)array[num2]))
            {
                num |= 1 << num2;
            }
        }
        num = MaskField(l, num, array.Select((object x) => x.ToString()).ToArray(), o);
        long num3 = 0L;
        for (int num4 = 0; num4 < array.Length; num4++)
        {
            if ((num & (1 << num4)) != 0)
            {
                num3 |= Convert.ToInt64(array[num4]);
            }
        }
        return (Enum)Enum.ToObject(v.GetType(), num3);
    }

    public static Color ColorField(string l, Color v, params GUILayoutOption[] o)
    {
        return V(l, v, o);
    }

    public static Color ColorField(GUIContent l, Color v, params GUILayoutOption[] o)
    {
        return V(l.text, v, o);
    }

    public static Color ColorField(Color v, params GUILayoutOption[] o)
    {
        return V(N, v, o);
    }

    public static Vector2 Vector2Field(string l, Vector2 v, params GUILayoutOption[] o)
    {
        return V(l, v, o);
    }

    public static Vector3 Vector3Field(string l, Vector3 v, params GUILayoutOption[] o)
    {
        return V(l, v, o);
    }

    public static Vector4 Vector4Field(string l, Vector4 v, params GUILayoutOption[] o)
    {
        return V(l, v, o);
    }

    public static Vector2Int Vector2IntField(string l, Vector2Int v, params GUILayoutOption[] o)
    {
        return V(l, v, o);
    }

    public static Vector3Int Vector3IntField(string l, Vector3Int v, params GUILayoutOption[] o)
    {
        return V(l, v, o);
    }

    public static Rect RectField(string l, Rect v, params GUILayoutOption[] o)
    {
        return V(l, v, o);
    }

    public static Bounds BoundsField(string l, Bounds v, params GUILayoutOption[] o)
    {
        return V(l, v, o);
    }

    public static AnimationCurve CurveField(string l, AnimationCurve v, params GUILayoutOption[] o)
    {
        return V(l, v ?? new AnimationCurve(), o);
    }

    public static AnimationCurve CurveField(AnimationCurve v, params GUILayoutOption[] o)
    {
        return V(N, v ?? new AnimationCurve(), o);
    }

    public static Gradient GradientField(string l, Gradient v, params GUILayoutOption[] o)
    {
        return V(l, v ?? new Gradient(), o);
    }

    public static Star3D.Object ObjectField(string l, Star3D.Object v, Type t, bool scene = true, params GUILayoutOption[] o)
    {
        return F.Take("value", l, v, t, o);
    }

    public static Star3D.Object ObjectField(GUIContent l, Star3D.Object v, Type t, bool scene = true, params GUILayoutOption[] o)
    {
        return ObjectField(l.text, v, t, scene, o);
    }

    public static Star3D.Object ObjectField(Star3D.Object v, Type t, bool scene = true, params GUILayoutOption[] o)
    {
        return ObjectField(N, v, t, scene, o);
    }

    public static void ObjectField(SerializedProperty p, params GUILayoutOption[] o)
    {
        PropertyField(p);
    }

    public static string TagField(string l, string v, params GUILayoutOption[] o)
    {
        string[] array = (from x in new string[7] { "Untagged", "MainCamera", "Player", "Finish", "Respawn", "EditorOnly", "GameController" }.Append(v)
            where !string.IsNullOrEmpty(x)
            select x).Distinct().ToArray();
        int num = Popup(l, Array.IndexOf(array, v), array, o);
        if (num < 0)
        {
            return v;
        }
        return array[num];
    }

    public static string TagField(string v, params GUILayoutOption[] o)
    {
        return TagField(N, v, o);
    }

    public static int LayerField(string l, int v, params GUILayoutOption[] o)
    {
        int[] array = (from i in Enumerable.Range(0, 32)
            where LayerMask.LayerToName(i) != ""
            select i).ToArray();
        return IntPopup(l, v, array.Select(LayerMask.LayerToName).ToArray(), array, o);
    }

    public static int LayerField(int v, params GUILayoutOption[] o)
    {
        return LayerField(N, v, o);
    }

    public static bool Foldout(bool v, string l, bool toggleOnLabelClick = true, GUIStyle s = null)
    {
        return F.Take("foldout", l, v, typeof(bool));
    }

    public static bool Foldout(bool v, GUIContent l, bool toggleOnLabelClick = true)
    {
        return Foldout(v, l.text);
    }

    public static bool BeginFoldoutHeaderGroup(bool v, string l)
    {
        return Foldout(v, l);
    }

    public static void EndFoldoutHeaderGroup()
    {
    }

    public static bool InspectorTitlebar(bool v, Star3D.Object o)
    {
        return Foldout(v, ObjectNames.NicifyVariableName(o.GetType().Name));
    }

    public static void HelpBox(string t, MessageType k, bool wide = true)
    {
        F.Add("help", t).text = k.ToString();
    }

    public static void Space(float v = 6f, bool expand = true)
    {
        F.Add("space", "", v);
    }

    public static void Separator()
    {
        F.Add("space", "", 8f);
    }

    public static bool DropdownButton(GUIContent c, FocusType f, params GUILayoutOption[] o)
    {
        return F.Hit(c.text, o);
    }

    public static bool LinkButton(string t, params GUILayoutOption[] o)
    {
        return F.Hit(t, o, (Form.Cell c) =>
        {
            c.text = "link";
        });
    }

    public static Rect BeginHorizontal(params GUILayoutOption[] o)
    {
        F.Open("h", "", o);
        return full;
    }

    public static Rect BeginHorizontal(GUIStyle s, params GUILayoutOption[] o)
    {
        Form f = F;
        string text = s?.name;
        f.Open((text == "helpBox" || text == "box") ? "hbox" : "h", "", o);
        return full;
    }

    public static void EndHorizontal()
    {
        F.Shut();
    }

    public static Rect BeginVertical(params GUILayoutOption[] o)
    {
        F.Open("v", "", o);
        return full;
    }

    public static Rect BeginVertical(GUIStyle s, params GUILayoutOption[] o)
    {
        Form f = F;
        string text = s?.name;
        f.Open((text == "helpBox" || text == "box") ? "box" : "v", "", o);
        return full;
    }

    public static Rect BeginVertical(string s, params GUILayoutOption[] o)
    {
        F.Open((s == "box" || s == "helpBox") ? "box" : "v", "", o);
        return full;
    }

    public static void EndVertical()
    {
        F.Shut();
    }

    public static Vector2 BeginScrollView(Vector2 p, params GUILayoutOption[] o)
    {
        F.Open("v", "", o);
        return p;
    }

    public static void EndScrollView()
    {
        F.Shut();
    }

    public static bool BeginToggleGroup(string l, bool v)
    {
        v = ToggleLeft(l, v);
        EditorGUI.BeginDisabledGroup(!v);
        return v;
    }

    public static void EndToggleGroup()
    {
        EditorGUI.EndDisabledGroup();
    }

    public static bool BeginFadeGroup(float v)
    {
        return v > 0.001f;
    }

    public static void EndFadeGroup()
    {
    }

    public static Rect GetControlRect(params GUILayoutOption[] o)
    {
        return new Rect(0f, rects++ * 20, 320f, 18f);
    }

    public static Rect GetControlRect(bool label, float h, params GUILayoutOption[] o)
    {
        return new Rect(0f, rects++ * 20, 320f, h);
    }
}

public sealed class SceneView
{
    public static SceneView lastActiveSceneView { get; } = new SceneView();

    public static SceneView currentDrawingSceneView => lastActiveSceneView;

    public static bool Wanted => duringSceneGui != null;

    public Vector3 pivot { get; set; }

    public Quaternion rotation { get; set; }

    public float size { get; set; }

    public Camera camera { get; set; }

    public bool in2DMode { get; set; }

    public static event Action<SceneView> duringSceneGui;

    public static void RepaintAll()
    {
        EditorHost.repaint?.Invoke();
    }

    public void Repaint()
    {
        EditorHost.repaint?.Invoke();
    }

    public static void Draw()
    {
        try
        {
            duringSceneGui?.Invoke(lastActiveSceneView);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            duringSceneGui = null;
        }
    }

    public static void Forget()
    {
        duringSceneGui = null;
    }
}

public static class EditorApplication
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
    }

    public static void RepaintProjectWindow()
    {
    }

    public static void QueuePlayerLoopUpdate()
    {
        EditorHost.repaint?.Invoke();
    }

    public static bool ExecuteMenuItem(string path)
    {
        foreach (var (methodInfo, menuItem) in Menus())
        {
            if (menuItem.menuItem == path && !menuItem.validate)
            {
                methodInfo.Invoke(null, (methodInfo.GetParameters().Length == 0) ? null : new object[1]
                {
                    new MenuCommand(Selection.activeObject)
                });
                return true;
            }
        }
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
            Debug.LogException(e);
        }
    }

    public static void Tick()
    {
        CallbackFunction d = delayCall;
        if (d != null)
        {
            delayCall = null;
            T(() =>
            {
                d();
            });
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
        hierarchyChanged = (projectChanged = (quitting = null));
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

public static class EditorPrefs
{
    private static string K(string k)
    {
        return "Editor." + k;
    }

    public static int GetInt(string k, int d = 0)
    {
        return PlayerPrefs.GetInt(K(k), d);
    }

    public static void SetInt(string k, int v)
    {
        PlayerPrefs.SetInt(K(k), v);
    }

    public static float GetFloat(string k, float d = 0f)
    {
        return PlayerPrefs.GetFloat(K(k), d);
    }

    public static void SetFloat(string k, float v)
    {
        PlayerPrefs.SetFloat(K(k), v);
    }

    public static string GetString(string k, string d = "")
    {
        return PlayerPrefs.GetString(K(k), d);
    }

    public static void SetString(string k, string v)
    {
        PlayerPrefs.SetString(K(k), v);
    }

    public static bool GetBool(string k, bool d = false)
    {
        return GetInt(k, d ? 1 : 0) != 0;
    }

    public static void SetBool(string k, bool v)
    {
        SetInt(k, v ? 1 : 0);
    }

    public static bool HasKey(string k)
    {
        return PlayerPrefs.HasKey(K(k));
    }

    public static void DeleteKey(string k)
    {
        PlayerPrefs.DeleteKey(K(k));
    }
}

public static class EditorGUIUtility
{
    public static float singleLineHeight => 18f;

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

    public static GUIContent IconContent(string n, string tip = "")
    {
        return new GUIContent("", tip);
    }

    public static GUIContent TrTextContent(string t, string tip = null)
    {
        return new GUIContent(t, tip);
    }

    public static void PingObject(Object o)
    {
        string assetPath = AssetDatabase.GetAssetPath(o);
        if (assetPath != null && assetPath.Length > 0)
        {
            EditorHost.ping?.Invoke(assetPath);
            return;
        }
        EditorHost.select?.Invoke(new Object[1] { o });
    }

    public static void LookLikeControls(float a = 0f, float b = 0f)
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
    public void LogWarning(string m, Star3D.Object o = null) => Debug.LogWarning(m, o);
    public void LogError(string m, Star3D.Object o = null) => Debug.LogError(m, o);

    const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static IEnumerable<Type> Mine => Types.Every.Where(t => typeof(AssetPostprocessor).IsAssignableFrom(t) && !t.IsAbstract);

    /// True when a script of the project wants to hear about files.
    public static bool Wanted => Mine.Any();

    static void Call(MethodInfo m, object on, params object[] a)
    {
        try { m.Invoke(on, a); } catch (TargetInvocationException ex) { Debug.LogException(ex.InnerException ?? ex); } catch (Exception ex) { Debug.LogException(ex); }
    }

    /// Asks the scripts for the settings of new files, then tells them which files came, went and moved.
    public static void Tell(string[] came, string[] went, string[] to, string[] from)
    {
        foreach (var p in came)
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
        foreach (var t in Mine)
        {
            var m = t.GetMethod("OnPostprocessAllAssets", Any); if (m == null) continue;
            Call(m, null, m.GetParameters().Length == 5 ? new object[] { came, went, to, from, false } : new object[] { came, went, to, from });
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

public static class Selection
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

    public static bool Contains(Star3D.Object o)
    {
        return S.Contains(o, null);
    }

    public static T[] GetFiltered<T>(SelectionMode m)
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
            return (!m.HasFlag(SelectionMode.Deep)) ? gameObject.GetComponents<T>() : gameObject.GetComponentsInChildren<T>(inactive: true);
        }).ToArray();
    }
}

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class CustomPropertyDrawer(Type t, bool useForChildren = false) : Attribute
{
    public readonly Type type = t;

    public readonly bool kids = useForChildren;
}

public static class EditorHost
{
    public static Func<string, string, string, string, bool?> ask;

    public static Func<string, string, string, string> askName;

    public static Action<string> toast;

    public static Action<string> openScene;

    public static Func<bool> save;

    public static Action<string, bool> play;

    public static Action undo;

    public static Action redo;

    public static Action refresh;

    public static Action repaint;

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

    public static Action<Star3D.Object, string> store;

    public static Action<GameObject, string> prefab;

    public static Action<GameObject, string> connect;

    public static Func<Star3D.Object, string> prefabOf;

    public static Func<Vector3, float> unit;

    public static Func<Ray> mouse;

    public static Action<string> ping;

    public static Action<Star3D.Object> open;

    public static Func<string> scenePath;
}

public abstract class GUIDrawer
{
}

public class SerializedObject : IDisposable
{
    private readonly Star3D.Object[] t;

    internal bool dirty;

    public Star3D.Object targetObject => t[0];

    public Star3D.Object[] targetObjects => t;

    public bool isEditingMultipleObjects => t.Length > 1;

    public bool hasModifiedProperties => dirty;

    public SerializedObject(Star3D.Object o)
    {
        t = new Star3D.Object[1] { o };
    }

    public SerializedObject(Star3D.Object[] o)
    {
        t = o;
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

    public SerializedProperty FindProperty(string path)
    {
        SerializedProperty serializedProperty = null;
        string[] array = path.Replace(".Array.data[", "[").Split('.');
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
                if (n == "m_Script")
                {
                    return null;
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
            walk = All().ToList(),
            at = -1
        };
    }
}

public static class Undo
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

    public static void RecordObject(Star3D.Object o, string n)
    {
        name = n;
    }

    public static void RecordObjects(Star3D.Object[] o, string n)
    {
        name = n;
    }

    public static void RegisterCompleteObjectUndo(Star3D.Object o, string n)
    {
        name = n;
    }

    public static void RegisterCreatedObjectUndo(Star3D.Object o, string n)
    {
        name = n;
    }

    public static void RegisterFullObjectHierarchyUndo(Star3D.Object o, string n)
    {
        name = n;
    }

    public static void DestroyObjectImmediate(Star3D.Object o)
    {
        Star3D.Object.DestroyImmediate(o);
    }

    public static T AddComponent<T>(GameObject g) where T : Component
    {
        return g.AddComponent<T>();
    }

    public static Component AddComponent(GameObject g, Type t)
    {
        return g.AddComponent(t);
    }

    public static void SetTransformParent(Transform t, Transform p, string n)
    {
        name = n;
        t.SetParent(p);
    }

    public static void SetCurrentGroupName(string n)
    {
        name = n;
    }

    public static int GetCurrentGroup()
    {
        return 0;
    }

    public static void CollapseUndoOperations(int g)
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
