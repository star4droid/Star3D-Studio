using System.Diagnostics; using System.Runtime.CompilerServices;
namespace Star3D;
/// One place in a script where the game can be stopped.
public sealed class BreakPoint { public string file; public int line; public bool on = true; public string condition = "", log = ""; public int hits; }
public enum StepMode { Run, Into, Over, Out }
/// Stops the game inside a script. While someone is watching, the game runs on a thread of its own, so the editor stays alive when it stands still.
public static class Dbg {
    public sealed class Point { public string file; public int line; public string[] names; } public sealed class Halt { public Point at; public object self; public object[] values; public string[] stack; public Exception error; } sealed class Quit : Exception { }
    public static bool[] B = new bool[1]; public static bool S; public static List<Point> points = new(); public static readonly List<BreakPoint> all = new(); static bool loaded; /// Set while a visual script has a box to stop at.
    public static bool visual; public static bool Ready => loaded || visual; public static bool Loaded => loaded; /// Stop where a script throws an error.
    public static bool onErrors; public static Halt now { get; private set; } public static event Action Changed; /// Works out a condition, or the text of a message. Given by the editor.
    public static Func<string, Halt, object> eval; static readonly ManualResetEventSlim go = new(), halted = new(), done = new(true); static readonly SemaphoreSlim start = new(0); static Thread thread; static Action job; static StepMode mode; static int depth; static volatile bool leaving; static bool busy; public static bool Wanted => onErrors || all.Exists(b => b.on);
    public static void Load(List<Point> l) { points = l ?? new(); loaded = l != null; B = new bool[Math.Max(1, points.Count)]; Arm(); }
    /// Puts each stop on the first line at or after it that does something.
    public static void Arm() { Array.Clear(B); foreach (var b in all) { if (!b.on) continue; int best = int.MaxValue; foreach (var p in points) if (p.file == b.file && p.line >= b.line && p.line < best) best = p.line; for (int i = 0; i < points.Count; i++) if (points[i].file == b.file && points[i].line == best) { B[i] = true; break; } } }
    static BreakPoint Of(Point p) => all.Where(b => b.on && b.file == p.file && b.line <= p.line).MaxBy(b => b.line);
    [MethodImpl(MethodImplOptions.NoInlining)] public static void Stop(int id, object self, object[] v) { if (leaving && Thread.CurrentThread == thread) throw new Quit(); if (Thread.CurrentThread != thread || (uint)id >= (uint)points.Count) return; bool here = B[id]; if (S && !here) { int d = new StackTrace(1, false).FrameCount; if (mode == StepMode.Over && d > depth || mode == StepMode.Out && d >= depth) return; } var h = new Halt { at = points[id], self = self, values = v };
        if (here && Of(points[id]) is { } b) { try { if (b.condition != "" && eval != null && eval(b.condition, h) is not true) { if (!S) return; } } catch (Exception e) { UnityLog($"{b.condition}: {e.Message}"); } b.hits++; if (b.log != "") { object t; try { t = eval?.Invoke("$\"" + b.log.Replace("\"", "\\\"") + "\"", h) ?? b.log; } catch (Exception e) { t = b.log + "  (" + e.Message + ")"; } Debug.Log(t); if (!S) return; } } Hold(h); }
    /// A stop in a visual script. The line is the number of the box.
    public static void Here(string file, int box, object self) { if (leaving && Thread.CurrentThread == thread) throw new Quit(); if (Thread.CurrentThread == thread) Hold(new Halt { at = new Point { file = file, line = box, names = [] }, self = self, values = [] }); }
    static void UnityLog(string s) => Debug.LogWarning(s);
    static void Hold(Halt h) { var st = new StackTrace(2, true); depth = st.FrameCount; h.stack = st.GetFrames().Select(f => (f, m: f.GetMethod())).Where(x => x.m?.DeclaringType is { } t && t.Assembly.GetName().Name?.StartsWith("Game") == true).Select(x => $"{Nice(x.m.DeclaringType)}.{x.m.Name}" + (x.f.GetFileName() is { } fn ? $"   {Path.GetFileName(fn)}:{x.f.GetFileLineNumber()}" : "")).ToArray(); S = false; now = h; go.Reset(); halted.Set(); Changed?.Invoke(); go.Wait(); now = null; Changed?.Invoke(); if (leaving) throw new Quit(); } static string Nice(Type t) { while (t.Name.StartsWith("<") && t.DeclaringType != null) t = t.DeclaringType; return t.Name; }
    /// An error in a script, seen before it is written to the console.
    internal static bool Caught(Exception e, object who) { if (e is Quit || e.InnerException is Quit) return true; if (!onErrors || Thread.CurrentThread != thread || leaving) return false; var x = e is System.Reflection.TargetInvocationException { InnerException: { } i } ? i : e; var f = new StackTrace(x, true).GetFrames().FirstOrDefault(q => q.GetFileName()?.StartsWith("Assets/") == true); Hold(new Halt { at = new Point { file = f?.GetFileName(), line = f?.GetFileLineNumber() ?? 0, names = [] }, self = who, values = [], error = x }); return false; }
    public static void Go(StepMode m) { if (now == null) return; mode = m; S = m != StepMode.Run; halted.Reset(); go.Set(); }
    /// Asks for a stop at the next line any script runs.
    public static void Break() { if (now == null && Ready) { mode = StepMode.Into; S = true; } }
    // --- the game's own thread
    static void Loop() { while (true) { start.Wait(); try { job(); } catch (Quit) { } catch (Exception e) { for (var x = e; x != null; x = x.InnerException) if (x is Quit) goto over; Debug.LogException(e); over:; } done.Set(); } }
    /// Runs a part of the game. False when it was stopped on the way and has not finished.
    public static bool Run(Action a) { if (!Ready && !busy) { a(); return true; } if (!busy) { if (thread == null) { thread = new Thread(Loop, 4 << 20) { IsBackground = true, Name = "Game" }; thread.Start(); } job = a; done.Reset(); busy = true; start.Release(); } else if (now != null) return false; int k = WaitHandle.WaitAny([done.WaitHandle, halted.WaitHandle]); if (k == 0 || done.IsSet) { busy = false; return true; } return false; }
    public static bool Busy => busy;
    /// Leaves whatever the game is standing in, so that it can be ended.
    public static void Leave() { if (!busy) { S = false; return; } leaving = true; S = true; halted.Reset(); go.Set(); done.Wait(3000); busy = !done.IsSet; leaving = false; S = false; now = null; halted.Reset(); Changed?.Invoke(); }
}


/// Which boxes of a visual script ran lately, for lighting them up.
public static class VisualTrace { public static bool on; static readonly Dictionary<long, long> last = new(); static readonly Dictionary<long, object> values = new(); public static void Hit(int graph, int node) { if (!on) return; lock (last) last[(long)graph << 32 | (uint)node] = Stopwatch.GetTimestamp(); } public static T Show<T>(int graph, int node, T v) { if (on) lock (last) values[(long)graph << 32 | (uint)node] = v; return v; } public static double Ago(int graph, int node) { lock (last) return last.TryGetValue((long)graph << 32 | (uint)node, out var t) ? (Stopwatch.GetTimestamp() - t) / (double)Stopwatch.Frequency : 1e9; } public static bool Value(int graph, int node, out object v) { lock (last) return values.TryGetValue((long)graph << 32 | (uint)node, out v); } public static void Clear() { lock (last) { last.Clear(); values.Clear(); } } }
