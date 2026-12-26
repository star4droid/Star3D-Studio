using System.Collections;
namespace Star3D;
public struct Vector3 {
    public float x, y, z;
    public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
    public static Vector3 up => new(0, 1, 0);
    public static Vector3 zero => default;
    public float magnitude => MathF.Sqrt(x * x + y * y + z * z);
    public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
    public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
    public static Vector3 operator *(Vector3 a, float f) => new(a.x * f, a.y * f, a.z * f);
    public override string ToString() => FormattableString.Invariant($"({x:0.##}, {y:0.##}, {z:0.##})");
}
public class Transform { public Vector3 position { get; set; } public Vector3 localScale { get; set; } = new(1, 1, 1); public void Translate(Vector3 v) => position += v; }
public class Rigidbody { public float mass = 1; public Vector3 velocity; public void AddForce(Vector3 f) => velocity += f * (1 / mass); }
public static class Time { public static float deltaTime = 1 / 60f; public static float time; }
public class WaitForSeconds(float s) { public readonly float seconds = s; }
public static class Debug { public static Action<string> sink = _ => { }; public static void Log(object o) => sink(o?.ToString() ?? "null"); }
public class MonoBehaviour {
    public Transform transform = new();
    readonly Dictionary<Type, object> parts = new();
    readonly List<(IEnumerator e, float at)> co = new();
    public T GetComponent<T>() where T : new() { if (!parts.TryGetValue(typeof(T), out var o)) parts[typeof(T)] = o = new T(); return (T)o; }
    public void StartCoroutine(IEnumerator e) { if (e.MoveNext()) co.Add((e, Next(e))); }
    static float Next(IEnumerator e) => Time.time + (e.Current is WaitForSeconds w ? w.seconds : 0);
    public void TickCoroutines() { for (int i = co.Count - 1; i >= 0; i--) if (co[i].at <= Time.time) { var e = co[i].e; if (e.MoveNext()) co[i] = (e, Next(e)); else co.RemoveAt(i); } }
}
