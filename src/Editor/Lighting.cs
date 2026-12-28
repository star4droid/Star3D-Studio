using Avalonia; using Avalonia.Controls; using Avalonia.Layout; using Avalonia.Media; using Avalonia.Threading; using System; using System.Collections.Generic; using System.IO; using System.Linq; using Star3D.AI; using Star3D.UI;
namespace Star3D.Editor;
using Grid = Avalonia.Controls.Grid; using Rect = Avalonia.Rect; using Color = Star3D.Color; using Path = System.IO.Path;
/// The lighting window: what is baked, how finely, and the baking itself, which goes on while the window is closed.
static class Lighting {
    static Baker now; static string sceneOf; static DispatcherTimer watch; static Action fill; public static bool Busy => now != null; public static void Halt() => now?.Cancel(); public static float Progress => now?.progress ?? 0;
    static IEnumerable<Renderer> Still => EditorState.All().Where(g => g.activeInHierarchy && g.isStatic).SelectMany(g => g.GetComponents<MeshRenderer>());
    static bool Moves(GameObject g) { for (var t = g.transform; t != null; t = t.parent) foreach (var c in t.gameObject.GetComponents<Component>()) if (c is Rigidbody or Animator or CharacterController or MonoBehaviour and not Star3D.UI.Graphic || c is Star3D.AI.NavMeshAgent) return true; return false; }
    public static void Start(Main m) { if (now != null) return; if (EditorState.Playing) { Ui.Toast(L.T("Stop the game first")); return; } var s = EditorState.Scene; if (EditorState.ScenePath == null) { Ui.Toast(L.T("Save the scene first")); return; } Baker b; try { b = new Baker(s); } catch (Exception e) { Ui.Toast(e.Message); Debug.LogException(e); return; } if (b.objects == 0 && LightProbeGroup.Count == 0) { Ui.Toast(L.T("Nothing is marked static yet")); return; } now = b; sceneOf = EditorState.ScenePath; UnityEditor.Lightmapping.Told(false); b.Start(); watch ??= new(TimeSpan.FromMilliseconds(200), DispatcherPriority.Background, (_, _) => Tick(m)); watch.Start(); fill?.Invoke(); m.Refresh(); }
    static void Tick(Main m) { if (now == null) { watch.Stop(); return; } if (!now.work.IsCompleted) { progress?.Invoke(); return; } watch.Stop(); var b = now; now = null; if (b.error != null) Ui.Toast(b.error); else if (b.result is { } d && !b.cancelled) { if (EditorState.ScenePath != sceneOf || Project.Current == null) { Ui.Toast(L.T("The scene changed, so the baked light was left out")); } else try { var pj = Project.Current; string rel = Path.ChangeExtension(sceneOf, null) + " Lighting.lighting"; Project.WriteBytes(pj.Full(rel), d.Save()); pj.Scan(); var g = pj.GuidOf(rel); Assets.Forget(g); EditorState.Do(L.T("Bake light"), () => { EditorState.Scene.render.lightingData = Assets.Get(g) as LightingData; }, false); RenderPipeline.ForgetBaked(); UnityEditor.Lightmapping.Told(true); Ui.Toast(L.T("The light is baked")); } catch (Exception e) { Ui.Toast(e.Message); Debug.LogException(e); } } fill?.Invoke(); m.View.Redraw(); m.Refresh(); }
    static Action progress;
    public static void Open(Main m)
{
    StackPanel p = new StackPanel
    {
        Margin = new Thickness(8.0, 4.0, 8.0, 16.0)
    };
    fill = Fill;
    Fill();
    Ui.Sheet(L.T("Lighting"), Ui.Scroll(p), null, tall: false, () =>
    {
        fill = null;
        progress = null;
        m.Insp.Build();
    });
    void Facts(params string[] l)
    {
        WrapPanel wrapPanel = new WrapPanel
        {
            Margin = new Thickness(10.0, 4.0)
        };
        for (int i = 0; i < l.Length; i++)
        {
            TextBlock textBlock = Ui.Text(l[i], 13.5, C.Dim, wrap: false);
            textBlock.Margin = new Thickness(0.0, 0.0, 18.0, 2.0);
            wrapPanel.Children.Add(textBlock);
        }
        p.Children.Add(wrapPanel);
    }
    void Fill()
    {
        p.Children.Clear();
        SceneRender rs = EditorState.Scene.render;
        int num = Still.Count();
        int num2 = (from g in EditorState.All()
            where g.activeInHierarchy
            select g).SelectMany((GameObject g) => g.GetComponents<MeshRenderer>()).Count();
        int value = Enumerable.Count(Light.Lamps, (Light l) => l.lightmapBakeType != LightmapBakeType.Realtime);
        int points = LightProbeGroup.Points;
        Baker b = now;
        WrapPanel row;
        if (b != null)
        {
            TextBlock t = Ui.Text("");
            t.Margin = new Thickness(10.0, 6.0);
            Border back = new Border
            {
                Height = 10.0,
                CornerRadius = new CornerRadius(5.0),
                Background = C.Field,
                Margin = new Thickness(10.0, 2.0),
                ClipToBounds = true
            };
            Border f = new Border
            {
                Background = C.Accent,
                HorizontalAlignment = HorizontalAlignment.Left,
                CornerRadius = new CornerRadius(5.0)
            };
            back.Child = f;
            progress = () =>
            {
                t.Text = L.T(b.step) + "   " + Ui.Ltr($"{(int)(b.progress * 100f)}%");
                f.Width = back.Bounds.Width * (double)b.progress;
            };
            progress();
            p.Children.Add(t);
            p.Children.Add(back);
            Txt(L.T("You can close this window. Baking goes on while you work."));
            p.Children.Add(new Btn("x", L.T("Stop baking"), () =>
            {
                b.Cancel();
            }, primary: false, danger: false, null, C.Raised)
            {
                Margin = new Thickness(8.0, 6.0),
                HorizontalAlignment = HorizontalAlignment.Left
            });
        }
        else
        {
            progress = null;
            Facts(new string[3]
            {
                L.T("Static objects") + ": " + Ui.Ltr($"{num} / {num2}"),
                $"{L.T("Lamps to bake")}: {value}",
                $"{L.T("Light probes")}: {points}"
            });
            if (num == 0)
            {
                Txt(L.T("Only objects marked static keep baked light. Moving ones are lit by light probes."), C.Warn);
            }
            row = new WrapPanel();
            p.Children.Add(row);
            A("lightbulb", "Bake light", () =>
            {
                Start(m);
            }, main: true).Off = num == 0 && points == 0;
            if (num < num2)
            {
                A("check", "Mark still objects static", () =>
                {
                    EditorState.Do(L.T("Static"), () =>
                    {
                        foreach (MeshRenderer item in (from g in EditorState.All()
                            where g.activeInHierarchy
                            select g).SelectMany((GameObject g) => g.GetComponents<MeshRenderer>()))
                        {
                            if (!Moves(item.gameObject))
                            {
                                item.gameObject.isStatic = true;
                            }
                        }
                    });
                    Fill();
                });
            }
            if (rs.lightingData != null)
            {
                A("trash-2", "Take the baked light off", () =>
                {
                    EditorState.Do(L.T("Take the baked light off"), () =>
                    {
                        rs.lightingData = null;
                    });
                    RenderPipeline.ForgetBaked(); UnityEditor.Lightmapping.ToldCleared();
                    m.View.Redraw();
                    Fill();
                });
            }
            if (points == 0)
            {
                A("plus", "Add light probes", () =>
                {
                    Ops.New("Light Probes", null, m, (GameObject g) =>
                    {
                        g.AddComponent<LightProbeGroup>();
                    });
                    Fill();
                });
            }
        }
        LightingData lightingData = rs.lightingData;
        if ((object)lightingData != null && lightingData != null)
        {
            H("Baked now");
            Facts(new string[5]
            {
                $"{L.T("Pictures")}: {lightingData.pictureCount}   {Ui.Ltr(lightingData.Dimensions)}",
                L.T("Memory") + ": " + Ui.Ltr($"{(float)lightingData.bytes / 1048576f:0.0} MB"),
                $"{L.T("Objects")}: {lightingData.renderers}",
                $"{L.T("Light probes")}: {lightingData.probeCount}",
                L.T("Baked at") + ": " + Ui.Ltr(lightingData.bakedAt)
            });
            if (lightingData.probeCount != points || lightingData.renderers != num)
            {
                Txt(L.T("The scene changed since. Bake again to include the changes."), C.Warn);
            }
        }
        H("Settings");
        if (rs.lightingSettings is { } shared && shared != null) shared.To(rs.bake); p.Children.Add(m.Insp.Value(L.T("Shared settings"), typeof(LightingSettings), () => rs.lightingSettings, o => { rs.lightingSettings = o as LightingSettings; EditorState.Touch(); Dispatcher.UIThread.Post(Fill); })); if (rs.lightingSettings is null) { var nb = new Btn("file-plus", L.T("Keep these in a file"), () => { var np = Project.Current; var rel = np.CreateFile("Assets", "Lighting Settings", ".asset", new System.Text.Json.Nodes.JsonObject { ["type"] = "LightingSettings", ["data"] = Json.Block(LightingSettings.From(rs.bake), SceneFile.AssetRef) }.ToJsonString(Json.Pretty)); rs.lightingSettings = Assets.Get(np.GuidOf(rel)) as LightingSettings; EditorState.Touch(); Fill(); }, back: C.Raised) { Margin = new Thickness(10, 4), HorizontalAlignment = HorizontalAlignment.Left }; p.Children.Add(nb); }
        p.Children.Add(m.Insp.Rows(rs.bake, () =>
        {
            if (rs.lightingSettings is { } sh && sh != null) { sh.Take(rs.bake); Project.Current.SaveAsset(sh); }
            Dispatcher.UIThread.Post(Fill);
        }, (string n) => n != "occlusionDistance" || rs.bake.ambientOcclusion));
        Btn A(string ic, string n, Action a, bool main = false)
        {
            Btn btn = new Btn(ic, L.T(n), a, main, danger: false, null, main ? null : C.Raised)
            {
                Margin = new Thickness(4.0)
            };
            row.Children.Add(btn);
            return btn;
        }
    }
    void H(string s)
    {
        TextBlock textBlock = Ui.Text(L.T(s), 15.0, null, wrap: true, FontWeight.DemiBold);
        textBlock.Margin = new Thickness(10.0, 12.0, 10.0, 2.0);
        p.Children.Add(textBlock);
    }
    void Txt(string s, IBrush b = null)
    {
        TextBlock textBlock = Ui.Text(s, 13.5, b ?? C.Dim);
        textBlock.Margin = new Thickness(10.0, 4.0);
        p.Children.Add(textBlock);
    }
}
    /// Balls where the light is measured, coloured by what was baked there.
    public static void Mark(LightProbeGroup g, bool on, Color pick, SceneView v) { if (!on) { Gizmos.color = new(1, .95f, .6f, .8f); Gizmos.onTop = true; Gizmos.DrawWireCube(g.transform.position, Vector3.one * v.Unit(g.transform.position) * 14); Gizmos.onTop = false; return; } var ps = g.positions; int step = Math.Max(1, ps.Count / 600); var d = EditorState.Scene.render.lightingData; for (int i = 0; i < ps.Count; i += step) { var w = g.transform.TransformPoint(ps[i]); Gizmos.color = d != null && d.probeCount > 0 ? d.Colour(w) : new(1, .92f, .5f); Gizmos.DrawMesh(Mesh.Builtin(PrimitiveType.Sphere), w, Quaternion.identity, Vector3.one * (v.Unit(w) * 11)); } }
}
/// Moves the points of a light probe group with the scene's own handles.
sealed class ProbeTool(Main main, LightProbeGroup g) : IShaper {
    readonly long id = g.gameObject.fileId; LightProbeGroup Now => EditorState.All().FirstOrDefault(x => x.fileId == id)?.GetComponent<LightProbeGroup>(); public readonly HashSet<int> Sel = new(); Vector3[] was; Vector3 mid; public bool For(Component c) => ReferenceEquals(Now, c); public bool Boxing { get; set; } = true;
    Vector3 W(int i) => Now.transform.TransformPoint(Now.positions[i]); void Trim() { var n = Now; if (n != null) Sel.RemoveWhere(i => i >= n.positions.Count); }
    bool IShaper.Pose(out Vector3 p, out Quaternion q) { Trim(); q = Quaternion.identity; p = default; if (Now == null || Sel.Count == 0) return false; foreach (int i in Sel) p += W(i); p /= Sel.Count; return true; }
    void IShaper.Begin() { was = Now.positions.ToArray(); mid = default; foreach (int i in Sel) mid += W(i); mid /= Math.Max(1, Sel.Count); }
    void IShaper.Apply(Vector3 move, Quaternion turn, Vector3 size) { var n = Now; if (n == null || was == null) return; foreach (int i in Sel) { var w = n.transform.TransformPoint(was[i]) - mid; n.positions[i] = n.transform.InverseTransformPoint(mid + turn * Vector3.Scale(w, size) + move); } EditorState.Touch(); main.View.Redraw(); } void IShaper.Finish() { was = null; main.Insp.Build(); }
    void IShaper.Box(Rect r, bool add) { if (Now == null) return; if (!add) Sel.Clear(); for (int i = 0; i < Now.positions.Count; i++) if (main.View.Screen(W(i)) is { } p && r.Contains(p)) Sel.Add(i); main.Insp.Build(); }
    bool IShaper.Tap(Avalonia.Point at, bool touch, bool add) { if (Now == null) return false; int b = -1; double bd = touch ? 28 : 12; for (int i = 0; i < Now.positions.Count; i++) if (main.View.Screen(W(i)) is { } p && SceneView.Len(p, at) is var d && d < bd) { bd = d; b = i; } if (b < 0) { if (Sel.Count == 0) return false; Sel.Clear(); } else if (add || !Boxing) { if (!Sel.Remove(b)) Sel.Add(b); } else { Sel.Clear(); Sel.Add(b); } main.Insp.Build(); main.View.Redraw(); return true; }
    bool ISceneTool.Down(Ray r, float reach) => false; void ISceneTool.Move(Ray r) { } void ISceneTool.Up(bool lost) { }
    void ISceneTool.Draw() { var n = Now; if (n == null || EditorState.Active != n.gameObject) { main.View.Tool2 = null; return; } Trim(); Gizmos.onTop = true; Gizmos.color = new(1, .6f, .1f); foreach (int i in Sel) Gizmos.DrawMesh(Mesh.Builtin(PrimitiveType.Sphere), W(i), Quaternion.identity, Vector3.one * (main.View.Unit(W(i)) * 15)); Gizmos.onTop = false; }
    public void Copy() { var n = Now; if (n == null || Sel.Count == 0) return; EditorState.Do(L.T("Duplicate"), () => { int k = n.positions.Count; foreach (int i in Sel.Order().ToArray()) n.positions.Add(n.positions[i] + Vector3.up * .5f); Sel.Clear(); for (int i = k; i < n.positions.Count; i++) Sel.Add(i); }, false); main.Insp.Build(); main.View.Redraw(); } public void Drop() { var n = Now; if (n == null || Sel.Count == 0) return; EditorState.Do(L.T("Delete"), () => { foreach (int i in Sel.OrderDescending().ToArray()) n.positions.RemoveAt(i); Sel.Clear(); }, false); main.Insp.Build(); main.View.Redraw(); }
}
sealed partial class InspectorPanel {
    void LightCard(Panel into, Component c, Component[] all) { if (all.Length != 1) return; void Tip(string s, IBrush b = null) { var t = Ui.Text(L.T(s), 13, b ?? C.Dim); t.Margin = new(12, 2); into.Children.Add(t); } if (c is Light l) { if (l.lightmapBakeType == LightmapBakeType.Baked && EditorState.Scene?.render.lightingData == null) Tip("This lamp stays live until the light is baked.", C.Warn); into.Children.Add(new Btn("lightbulb", L.T("Lighting"), () => Lighting.Open(main), back: C.Raised) { Margin = new(12, 4), HorizontalAlignment = HorizontalAlignment.Left }); return; } if (c is not LightProbeGroup g) return; var tool = main.View.Tool2 as ProbeTool; bool on = tool?.For(g) == true; Tip($"{L.T("Points")}: {g.positions.Count}"); var row = new WrapPanel { Margin = new(8, 2) }; into.Children.Add(row); Btn B(string ic, string n, Action a, bool sel = false, bool off = false) { var b = new Btn(ic, L.T(n), a, back: C.Raised) { Margin = new(4), Selected = sel, Off = off }; row.Children.Add(b); return b; }
        B("pencil", "Edit the points", () => { main.View.Look(null); main.View.Tool2 = on ? null : new ProbeTool(main, g); Build(); }, on); if (on) { B("square", tool.Boxing ? "Pick by a box" : "Pick one by one", () => { tool.Boxing = !tool.Boxing; Build(); }, tool.Boxing); B("copy", "Duplicate", tool.Copy, off: tool.Sel.Count == 0); B("trash-2", "Delete", tool.Drop, off: tool.Sel.Count == 0); } B("grid-3x3", "Fill with a grid", () => { var size = new Vector3(8, 3, 8); var mid = Vector3.up * 1.5f; float step = 3; var p = new StackPanel { Margin = new(8) }; bool any = false; Bounds b = default; foreach (var r in EditorState.All().Where(x => x.activeInHierarchy && x.isStatic).SelectMany(x => x.GetComponents<MeshRenderer>())) { if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; } } if (any) { size = b.size + new Vector3(0, 1, 0); mid = g.transform.InverseTransformPoint(b.center + Vector3.up * .6f); step = Mathf.Max(1, Mathf.Round(Mathf.Max(size.x, size.z) / 8)); } p.Children.Add(Value(L.T("Size"), typeof(Vector3), () => size, o => size = (Vector3)o)); p.Children.Add(Value(L.T("Center"), typeof(Vector3), () => mid, o => mid = (Vector3)o)); p.Children.Add(Value(L.T("Distance between points"), typeof(float), () => step, o => step = Mathf.Max(.1f, (float)o))); Ui.Sheet(L.T("Fill with a grid"), Ui.Scroll(p), [new Btn("check", L.T("Fill"), () => { Ui.Back(); EditorState.Do(L.T("Fill with a grid"), () => g.Fill(new(mid, size), step)); Build(); main.View.Redraw(); }, true)]); }); Tip("Points inside walls are left out when baking."); }
}
