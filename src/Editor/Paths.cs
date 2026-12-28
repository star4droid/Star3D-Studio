using Avalonia; using Avalonia.Controls; using Avalonia.Layout; using Avalonia.Media; using Star3D.Splines; using Star3D.Cinema; using System; using System.Collections; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Reflection; using System.Runtime.InteropServices; using System.Text; using System.Text.Json.Nodes; using System.Text.RegularExpressions; using Avalonia.Input; using Avalonia.Threading; using Avalonia.VisualTree; using Star3D.AI; using Star3D.AddressableAssets; using Star3D.Animations; using Star3D.Animations.Rigging; using Star3D.Audio; using Star3D.EventSystems; using Star3D.Events; using Star3D.InputSystem; using Star3D.InputSystem.OnScreen; using Star3D.Localization; using Star3D.Localization.Tables; using Star3D.Playables; using Star3D.ProBuilder; using Star3D.Rendering; using Star3D.Rendering.Universal; using Star3D.Tilemaps; using Star3D.Timeline; using Star3D.U2D; using Star3D.U2D.Animation; using Star3D.UI; using Star3D.UIElements; using Star3D.Video; using TMPro; using UnityEditor; using Spline = Star3D.Splines.Spline;
namespace Star3D.Editor;
using Color = Star3D.Color; using Grid = Avalonia.Controls.Grid;
/// Shapes splines in the scene: drag knots and their handles, tap the curve for a new knot, tap past the end to go on.
sealed class SplineTool(Main main, SplineContainer c) : ISceneTool {
    readonly long id = c.gameObject.fileId; internal int Line, Knot = c.Spline.Count - 1; internal bool Adding, Upright; int part; bool on, moved; Vector3 hold, normal; SplineContainer Now => EditorState.All().FirstOrDefault(g => g.fileId == id)?.GetComponent<SplineContainer>(); public bool For(Component x) => ReferenceEquals(Now, x); internal Spline S_ => Now is { } n && Line < n.splines.Count ? n.splines[Line] : null; internal void Fix() { var s = S_; if (s == null) { Line = 0; s = S_; } Knot = s == null ? -1 : Math.Clamp(Knot, -1, s.Count - 1); }
    static float Away(Ray r, Vector3 p) { var d = r.direction.normalized; var o = p - r.origin; return (o - d * Vector3.Dot(o, d)).magnitude; } Vector3 Handle(Spline s, int k, bool o) { var q = s[k]; var r = q.Rotation.Equals(default(Quaternion)) ? Quaternion.identity : q.Rotation; return Now.transform.TransformPoint(q.Position + r * (o ? q.TangentOut : q.TangentIn)); } Vector3 At(Spline s, int k) => Now.transform.TransformPoint(s[k].Position);
    static Vector3? Hit(Ray r, Vector3 n, Vector3 p) => new Plane(n, p).Raycast(r, out var t) ? r.origin + r.direction * t : null; Vector3 Face(Ray r) => main.View.Flat ? Vector3.forward : Upright ? (r.direction with { y = 0 } is var h && h.sqrMagnitude > 1e-4f ? h.normalized : Vector3.forward) : Vector3.up;
    bool ISceneTool.Down(Ray r, float reach) { var n = Now; if (n == null) return false; Fix(); r = new(r.origin, r.direction.normalized); float best = reach * 1.3f; int bl = -1, bk = -1; part = 0; bool has = S_ is { } cs && Knot >= 0; if (has && S_.GetTangentMode(Knot) is TangentMode.Mirrored or TangentMode.Continuous or TangentMode.Broken) for (int o = 0; o < 2; o++) { if (!S_.Closed && (o == 0 ? Knot == 0 : Knot == S_.Count - 1)) continue; float d = Away(r, Handle(S_, Knot, o == 1)); if (d < best) { best = d; bl = Line; bk = Knot; part = o + 1; } } for (int l = 0; l < n.splines.Count; l++) for (int k = 0; k < n.splines[l].Count; k++) { float d = Away(r, At(n.splines[l], k)) * (l == Line && k == Knot ? 1 : 1.05f); if (d < best) { best = d; bl = l; bk = k; part = 0; } } moved = false; normal = Face(r); if (bk >= 0) { Line = bl; Knot = bk; var p = part == 0 ? At(S_, bk) : Handle(S_, bk, part == 2); hold = Hit(r, normal, p) is { } h ? p - h : default; on = true; EditorState.Begin(L.T("Edit spline")); main.View.Redraw(); return true; }
        for (int l = 0; l < n.splines.Count; l++) { var s = n.splines[l]; if (s.CurveCount == 0) continue; var m = n.transform.worldToLocalMatrix; var lr = new Ray(m.MultiplyPoint3x4(r.origin), m.MultiplyVector(r.direction)); SplineUtility.GetNearestPoint(s, lr, out var near, out var t); if (Away(r, n.transform.TransformPoint(near)) < reach) { int nk = -1; EditorState.Do(L.T("Add a knot"), () => nk = s.Split(t), false); Line = l; Knot = nk; hold = default; on = true; part = 0; EditorState.Begin(L.T("Edit spline")); main.Insp.Build(); main.View.Redraw(); return true; } }
        if (!Adding || S_ is not { } g || g.Closed) return false; var from = g.Count > 0 ? At(g, Knot == 0 && g.Count > 1 ? 0 : g.Count - 1) : n.transform.position; if (Hit(r, Face(r), from) is not { } w || (w - r.origin).magnitude > 2000) return false; EditorState.Do(L.T("Add a knot"), () => { var q = new BezierKnot(n.transform.InverseTransformPoint(Snap(w))); var md = g.Count > 0 ? g.GetTangentMode(g.Count - 1) : TangentMode.AutoSmooth; if (md != TangentMode.Linear) md = TangentMode.AutoSmooth; if (Knot == 0 && g.Count > 1) { g.Insert(0, q, md); Knot = 0; } else { g.Add(q, md); Knot = g.Count - 1; } }, false); hold = default; on = true; part = 0; EditorState.Begin(L.T("Edit spline")); main.Insp.Build(); main.View.Redraw(); return true; }
    Vector3 Snap(Vector3 p) => main.View.Snap ? new(MathF.Round(p.x * 4) / 4, MathF.Round(p.y * 4) / 4, MathF.Round(p.z * 4) / 4) : p;
    void ISceneTool.Move(Ray r) { if (!on || S_ is not { } s || Knot < 0) return; r = new(r.origin, r.direction.normalized); var p = part == 0 ? At(s, Knot) : Handle(s, Knot, part == 2); if (Hit(r, normal, p) is not { } h) return; var w = Snap(h + hold); if (Upright && !main.View.Flat) { w.x = p.x; w.z = p.z; } moved = true; var k = s[Knot]; var l = Now.transform.InverseTransformPoint(w); if (part == 0) k.Position = l; else { var q = Quaternion.Inverse(k.Rotation.Equals(default(Quaternion)) ? Quaternion.identity : k.Rotation) * (l - k.Position); if (part == 2) k.TangentOut = q; else k.TangentIn = q; } s.SetKnot(Knot, k, part == 1 ? BezierTangent.In : BezierTangent.Out); EditorState.Touch(); main.View.Redraw(); }
    void ISceneTool.Up(bool lost) { if (!on) return; on = false; EditorState.End(); main.Insp.Build(); main.View.Redraw(); }
    void ISceneTool.Draw() { var n = Now; if (n == null || EditorState.Active != n.gameObject) { main.View.Tool2 = null; return; } Fix(); Gizmos.onTop = true; for (int l = 0; l < n.splines.Count; l++) for (int k = 0; k < n.splines[l].Count; k++) { var p = At(n.splines[l], k); bool me = l == Line && k == Knot; Gizmos.color = me ? new(1, .82f, .2f) : l == Line ? Color.white : new(.7f, .7f, .75f); Gizmos.DrawMesh(Mesh.Builtin(PrimitiveType.Sphere), p, Quaternion.identity, Vector3.one * (main.View.Unit(p) * (me ? 20 : 16))); } if (S_ is { } s && Knot >= 0 && s.GetTangentMode(Knot) is TangentMode.Mirrored or TangentMode.Continuous or TangentMode.Broken) for (int o = 0; o < 2; o++) { if (!S_.Closed && (o == 0 ? Knot == 0 : Knot == S_.Count - 1)) continue; var a = At(S_, Knot); var b = Handle(S_, Knot, o == 1); Gizmos.color = new(.35f, .75f, 1); Gizmos.DrawLine(a, b); Gizmos.DrawMesh(Mesh.Builtin(PrimitiveType.Cube), b, Quaternion.identity, Vector3.one * (main.View.Unit(b) * 13)); } Gizmos.onTop = false; }
    /// The curve itself, for every spline in the scene.
    public static void Mark(SplineContainer c, bool on, Color pick) { Gizmos.color = on ? pick : new(.95f, .95f, 1, .7f); Gizmos.onTop = on; var m = c.transform.localToWorldMatrix; foreach (var s in c.splines) for (int i = 0; i < s.CurveCount; i++) { var k = s.GetCurve(i); var a = m.MultiplyPoint3x4(k.P0); for (int j = 1; j <= 20; j++) { var b = m.MultiplyPoint3x4(k.At(j / 20f)); Gizmos.DrawLine(a, b); a = b; } } Gizmos.onTop = false; }
}
/// Drawings of virtual cameras, and what the create menu makes.
static class CameraOps {
    public static void Mark(CinemachineCamera c, bool on, Color pick, float dist) { bool live = c.IsLive; Gizmos.color = on ? pick : live ? new(.35f, .9f, .5f) : new(.55f, .75f, .95f, .8f); var t = c.transform; float d = dist * .045f, h = MathF.Tan(c.Lens.FieldOfView * .5f * Mathf.Deg2Rad) * d, w = h * 1.6f; Gizmos.matrix = Matrix4x4.TRS(t.position, t.rotation, Vector3.one); var q = new[] { new Vector3(-w, -h, d), new(w, -h, d), new(w, h, d), new(-w, h, d) }; for (int i = 0; i < 4; i++) { Gizmos.DrawLine(q[i], q[(i + 1) % 4]); Gizmos.DrawLine(default, q[i]); } Gizmos.matrix = Matrix4x4.identity; if (!on) return; if (c.LookAtOrFollow is { } l) { Gizmos.color = new(1, .85f, .3f, .9f); Gizmos.onTop = true; Gizmos.DrawLine(t.position, l.position); Gizmos.onTop = false; } if (c.GetComponent<CinemachineOrbitalFollow>() is { } o && c.Follow != null) { Gizmos.color = new(.4f, .8f, 1, .7f); var p = c.Follow.position; if (o.OrbitStyle == CinemachineOrbitalFollow.OrbitStyles.Sphere) Gizmos.DrawCircle(p + o.TargetOffset, Vector3.up, o.Radius); else foreach (var r in new[] { o.Top, o.Middle, o.Bottom }) Gizmos.DrawCircle(p + Vector3.up * r.Height, Vector3.up, r.Radius); } }
    static void Brain() { var m = Camera.main ?? Star3D.Object.FindObjectOfType<Camera>(); if (m != null && m.GetComponent<CinemachineBrain>() == null) m.gameObject.AddComponent<CinemachineBrain>(); }
    public static MenuItem2[] Menu(Main m, Transform parent, Action<string, Action<GameObject>> make)
{
    return new MenuItem2[12]
    {
        C_("Virtual camera", "video", Array.Empty<Type>()),
        C_("Follow camera", "video", new Type[2]
        {
            typeof(CinemachineFollow),
            typeof(CinemachineRotationComposer)
        }),
        C_("Orbit camera", "orbit", new Type[4]
        {
            typeof(CinemachineOrbitalFollow),
            typeof(CinemachineRotationComposer),
            typeof(CinemachineInputAxisController),
            typeof(CinemachineDeoccluder)
        }),
        C_("Third person camera", "person-standing", new Type[1] { typeof(CinemachineThirdPersonFollow) }),
        C_("First person camera", "eye", new Type[3]
        {
            typeof(CinemachineHardLockToTarget),
            typeof(CinemachinePanTilt),
            typeof(CinemachineInputAxisController)
        }),
        C_("2D camera", "square", new Type[1] { typeof(CinemachinePositionComposer) }, (CinemachineCamera c) =>
        {
            c.GetComponent<CinemachinePositionComposer>().DeadZone = new Vector2(0.15f, 0.15f);
            c.transform.rotation = Quaternion.identity;
        }),
        C_("Rail camera", "spline", new Type[2]
        {
            typeof(CinemachineSplineDolly),
            typeof(CinemachineRotationComposer)
        }, (CinemachineCamera c) =>
        {
            GameObject gameObject = new GameObject(c.name + " Rail");
            SplineContainer spline = gameObject.AddComponent<SplineContainer>();
            gameObject.transform.position = c.transform.position;
            CinemachineSplineDolly component = c.GetComponent<CinemachineSplineDolly>();
            component.Spline = spline;
            component.AutomaticDolly = c.Follow != null;
        }),
        C_("Group camera", "users", new Type[3]
        {
            typeof(CinemachineFollow),
            typeof(CinemachineRotationComposer),
            typeof(CinemachineGroupFraming)
        }, (CinemachineCamera c) =>
        {
            GameObject gameObject = new GameObject("Target Group");
            CinemachineTargetGroup cinemachineTargetGroup = gameObject.AddComponent<CinemachineTargetGroup>();
            GameObject[] selection = EditorState.Selection;
            foreach (GameObject gameObject2 in selection)
            {
                if (gameObject2 != c.gameObject && gameObject2.GetComponent<Camera>() == null)
                {
                    cinemachineTargetGroup.AddMember(gameObject2.transform, 1f, 1f);
                }
            }
            c.Follow = gameObject.transform;
        }),
        Set<CinemachineClearShot>("Clear shot (picks the best view)", 2),
        Set<CinemachineStateDrivenCamera>("State driven camera (Animator)", 2, (CinemachineStateDrivenCamera c) =>
        {
            c.AnimatedTarget = Who()?.Above<Animator>();
            foreach (CinemachineCamera childCamera in c.ChildCameras)
            {
                c.Instructions.Add(new CinemachineStateDrivenCamera.Instruction
                {
                    Camera = childCamera
                });
            }
        }),
        Set<CinemachineSequencerCamera>("Sequence of cameras", 2, (CinemachineSequencerCamera c) =>
        {
            foreach (CinemachineCamera childCamera2 in c.ChildCameras)
            {
                c.Instructions.Add(new CinemachineSequencerCamera.Instruction
                {
                    Camera = childCamera2
                });
            }
        }),
        Set<CinemachineMixingCamera>("Mixing camera", 2)
    };
    MenuItem2 C_(string n, string icon, Type[] t, Action<CinemachineCamera> set = null)
    {
        return new MenuItem2(L.T(n), () =>
        {
            Transform w = Who();
            make(n, (GameObject g) =>
            {
                Brain();
                g.transform.SetParent(null);
                CinemachineCamera cinemachineCamera = g.AddComponent<CinemachineCamera>();
                Type[] array = t;
                foreach (Type t2 in array)
                {
                    g.AddComponent(t2);
                }
                if (t.Length != 0)
                {
                    cinemachineCamera.Follow = w;
                }
                set?.Invoke(cinemachineCamera);
            });
        }, icon);
    }
    MenuItem2 Set<T>(string n, int kids, Action<T> then = null) where T : CinemachineCameraManagerBase
    {
        return new MenuItem2(L.T(n), () =>
        {
            Transform w = Who();
            make(typeof(T).Name.Replace("Cinemachine", ""), (GameObject g) =>
            {
                Brain();
                g.transform.SetParent(null);
                T val = g.AddComponent<T>();
                Transform follow = (val.LookAt = w);
                val.Follow = follow;
                for (int i = 0; i < kids; i++)
                {
                    GameObject gameObject = new GameObject("Camera " + (i + 1));
                    gameObject.transform.SetParent(g.transform);
                    gameObject.transform.position = g.transform.position + g.transform.right * (i * 3);
                    gameObject.transform.rotation = g.transform.rotation;
                    gameObject.AddComponent<CinemachineCamera>().Lens = val.Lens;
                    if (w != null)
                    {
                        gameObject.AddComponent<CinemachineRotationComposer>();
                    }
                }
                then?.Invoke(val);
            });
        }, "video");
    }
    static Transform Who()
    {
        GameObject active = EditorState.Active;
        if (!(active == null) && !(active.GetComponent<Camera>() != null) && !(active.GetComponent<CinemachineCamera>() != null) && !(active.GetComponent<Light>() != null))
        {
            return active.transform;
        }
        return null;
    }
}
    public static MenuItem2[] Splines(Main m, Transform parent, Action<string, Action<GameObject>> make) { void Go(string n, Action<SplineContainer> set) => make(n, g => { var c = g.AddComponent<SplineContainer>(); set(c); }); return [new(L.T("Draw a spline"), () => { Go("Spline", c => c.Spline = new()); if (EditorState.Active?.GetComponent<SplineContainer>() is { } c) { main_(m, c); } }, "spline"), new(L.T("Circle"), () => Go("Circle", c => c.Spline = Round(2)), "circle"), new(L.T("Square"), () => Go("Square", c => c.Spline = new([new Vector3(-1, 0, -1), new(-1, 0, 1), new(1, 0, 1), new(1, 0, -1)], TangentMode.Linear, true)), "square"), new(L.T("Road"), () => Go("Road", c => { c.Spline = new([new Vector3(0, 0, -8), new(3, 0, 0), new(0, 0, 8)]); var g = c.gameObject; g.AddComponent<MeshFilter>(); g.AddComponent<MeshRenderer>(); var e = g.AddComponent<SplineExtrude>(); e.Container = c; e.Shape = SplineExtrude.ShapeKind.Road; e.SegmentsPerUnit = 2; g.AddComponent<MeshCollider>(); }), "map"), new(L.T("Tube"), () => Go("Tube", c => { var g = c.gameObject; g.AddComponent<MeshFilter>(); g.AddComponent<MeshRenderer>(); g.AddComponent<SplineExtrude>().Container = c; }), "cylinder")]; static void main_(Main m, SplineContainer c) { m.View.Look(null); m.View.Tool2 = new SplineTool(m, c) { Adding = true }; m.Insp.Build(); } static Spline Round(float r) { const float K = .5522847f; var s = new Spline(); foreach (var (p, t) in new[] { (new Vector3(r, 0, 0), new Vector3(0, 0, K * r)), (new Vector3(0, 0, r), new Vector3(-K * r, 0, 0)), (new Vector3(-r, 0, 0), new Vector3(0, 0, -K * r)), (new Vector3(0, 0, -r), new Vector3(K * r, 0, 0)) }) s.Add(new BezierKnot(p, -t, t), TangentMode.Mirrored); s.Closed = true; return s; } }
}
sealed partial class InspectorPanel {
    private void PathCard(Panel into, Component c, Component[] all)
{
    if (all.Length != 1)
    {
        return;
    }
    SplineContainer sc = c as SplineContainer;
    if ((object)sc != null)
    {
        SplineTool tool = ((main.View.Tool2 is SplineTool splineTool && splineTool.For(c)) ? splineTool : null);
        WrapPanel wrapPanel = new WrapPanel
        {
            Margin = new Thickness(10.0, 4.0),
            ItemSpacing = 8.0,
            LineSpacing = 6.0
        };
        wrapPanel.Children.Add(new Btn((tool != null) ? "check" : "pencil", L.T((tool != null) ? "Done" : "Edit spline"), () =>
        {
            main.View.Tool2 = ((tool != null) ? null : new SplineTool(main, sc));
            if (tool == null)
            {
                main.View.Look(null);
                main.View.Game = false;
            }
            Build();
            main.View.Redraw();
        }, tool == null, danger: false, null, (tool != null) ? C.Raised : null));
        if (tool != null)
        {
            tool.Fix();
            wrapPanel.Children.Add(new Btn("plus", L.T("Add knots"), () =>
            {
                tool.Adding = !tool.Adding;
                Build();
            }, primary: false, danger: false, null, C.Raised)
            {
                Selected = tool.Adding
            });
            wrapPanel.Children.Add(new Btn("arrow-up-down", L.T("Height"), () =>
            {
                tool.Upright = !tool.Upright;
                Build();
            }, primary: false, danger: false, null, C.Raised)
            {
                Selected = tool.Upright
            });
        }
        into.Children.Add(wrapPanel);
        Star3D.Splines.Spline s = tool?.S_;
        if (s != null)
        {
            Tip(tool.Adding ? "Tap the ground to add a knot at the end, or tap the curve to add one there" : "Drag the balls to move knots. Tap the curve to add one there.");
            WrapPanel wrapPanel2 = new WrapPanel
            {
                Margin = new Thickness(10.0, 4.0),
                ItemSpacing = 8.0,
                LineSpacing = 6.0
            };
            wrapPanel2.Children.Add(new Btn(s.Closed ? "square-check" : "square", L.T("Closed"), () =>
            {
                Act(L.T("Closed"), () =>
                {
                    s.Closed = !s.Closed;
                });
            }, primary: false, danger: false, null, C.Raised));
            if (tool.Knot >= 0)
            {
                Btn mb = null;
                string[] nm = new string[5] { "Smooth", "Straight", "Mirrored handles", "Aligned handles", "Free handles" };
                mb = new Btn("chevron-down", L.T(nm[(int)s.GetTangentMode(tool.Knot)]), () =>
                {
                    Ui.Menu(mb, nm.Select((string x, int i) => new MenuItem2(L.T(x), () =>
                    {
                        Act(L.T("Edit spline"), () =>
                        {
                            s.SetTangentMode(tool.Knot, (TangentMode)i);
                        });
                    }, null, i == (int)s.GetTangentMode(tool.Knot))).ToArray(), L.T("Knot"));
                }, primary: false, danger: false, null, C.Raised);
                wrapPanel2.Children.Add(mb);
                wrapPanel2.Children.Add(new Btn("trash-2", L.T("Delete knot"), () =>
                {
                    Act(L.T("Delete knot"), () =>
                    {
                        s.RemoveAt(tool.Knot);
                    });
                    tool.Knot = Math.Min(tool.Knot, s.Count - 1);
                    Build();
                }, primary: false, danger: false, null, C.Raised));
            }
            wrapPanel2.Children.Add(new Btn("spline", L.T("New curve"), () =>
            {
                Act(L.T("New curve"), () =>
                {
                    sc.AddSpline();
                });
                tool.Line = sc.splines.Count - 1;
                tool.Knot = -1;
                tool.Adding = true;
                Build();
            }, primary: false, danger: false, null, C.Raised));
            if (sc.splines.Count > 1)
            {
                wrapPanel2.Children.Add(new Btn("trash-2", L.T("Delete curve"), () =>
                {
                    Act(L.T("Delete curve"), () =>
                    {
                        sc.RemoveSplineAt(tool.Line);
                    });
                    tool.Line = 0;
                    Build();
                }, primary: false, danger: false, null, C.Raised));
            }
            into.Children.Add(wrapPanel2);
        }
        Tip(L.F("{0} m long", sc.CalculateLength().ToString("0.##")));
    }
    SplineInstantiate si = c as SplineInstantiate;
    if ((object)si != null)
    {
        into.Children.Add(new Btn("shuffle", L.T("Mix again"), () =>
        {
            Act(L.T("Mix again"), si.Randomize);
        }, primary: false, danger: false, null, C.Raised)
        {
            Margin = new Thickness(10.0, 4.0),
            HorizontalAlignment = HorizontalAlignment.Left
        });
    }
    if (!(c is CinemachineCamera cinemachineCamera))
    {
        return;
    }
    if (!EditorState.All().Any((GameObject g) => g.GetComponent<CinemachineBrain>() != null))
    {
        Tip("No camera in the scene has a Cinemachine Brain, so nothing shows this one.", C.Warn);
        into.Children.Add(new Btn("plus", L.T("Add a brain to the camera"), () =>
        {
            Act(L.T("Add a brain to the camera"), () =>
            {
                (Camera.main ?? (from g in EditorState.All()
                    select g.GetComponent<Camera>()).FirstOrDefault((Camera x) => x != null))?.gameObject.AddComponent<CinemachineBrain>();
            });
        }, primary: true)
        {
            Margin = new Thickness(10.0, 4.0),
            HorizontalAlignment = HorizontalAlignment.Left
        });
    }
    if (cinemachineCamera.Follow == null && c.gameObject.GetComponents<CinemachineStage>().Any((CinemachineStage x) => x.Order == 0))
    {
        Tip("Choose what to follow", C.Warn);
    }
    Btn add = null;
    add = new Btn("plus", L.T("Add a camera behaviour"), () =>
    {
        Ui.Menu(add, (from x in typeof(CinemachineStage).Assembly.GetTypes()
            where typeof(CinemachineStage).IsAssignableFrom(x) && !x.IsAbstract && c.gameObject.GetComponent(x) == null
            orderby ((CinemachineStage)Activator.CreateInstance(x)).Order
            select x).Select((Type x) =>
        {
            string text = Nice(x.Name.Substring(11));
            return new MenuItem2(text + "   " + L.T(((CinemachineStage)Activator.CreateInstance(x)).Order switch
            {
                0 => "position", 
                1 => "aim", 
                2 => "limits", 
                _ => "shake", 
            }), () =>
            {
                Act(L.T("Add component"), () =>
                {
                    c.gameObject.AddComponent(x);
                });
            }, "video");
        }).Append(new MenuItem2("Input Axis Controller   " + L.T("control"), () =>
        {
            Act(L.T("Add component"), () =>
            {
                c.gameObject.AddComponent<CinemachineInputAxisController>();
            });
        }, "gamepad-2")).ToArray(), L.T("Add a camera behaviour"));
    }, primary: false, danger: false, null, C.Raised)
    {
        Margin = new Thickness(10.0, 4.0),
        HorizontalAlignment = HorizontalAlignment.Left
    };
    into.Children.Add(add);
    void Tip(string k, IBrush b = null)
    {
        TextBlock textBlock = Ui.Text(L.T(k), 13.0, b ?? C.Dim);
        textBlock.Margin = new Thickness(12.0, 2.0);
        into.Children.Add(textBlock);
    }
}

    internal AvatarPanel Hold;

    internal string HoldFor;

    private static string EnumName(Type t, object x)
    {
        object[] array = t.GetField(x.ToString())?.GetCustomAttributes(typeof(InspectorNameAttribute), inherit: false);
        if (array == null || array.Length != 1 || !(array[0] is InspectorNameAttribute inspectorNameAttribute))
        {
            return L.T(Nice(x.ToString()));
        }
        return L.T(inspectorNameAttribute.displayName);
    }

    public static int ShapeOf(object o)
    {
        return Shape(o);
    }

    public Control Ranged(string label, Type t, Func<object> get, Action<object> set, float lo, float hi)
    {
        return Make(label, new Slot(() => new object[1] { get() }, (object v, bool _) =>
        {
            set(v);
        }, t, null, "")
        {
            Span = (lo, hi)
        });
    }

    public Control CheckOf(Func<bool?> get, Action<bool> set, string name)
    {
        return Check(get, set, name);
    }

    public void Plain(Panel into, Object[] o, string only = null)
    {
        Fields(into, o, o[0].GetType(), Nice(o[0].GetType().Name), (only == null) ? null : ((Func<string, bool>)((string n) => n == only)));
    }

    private Control WordRow(string label, Slot v)
    {
        Type t = v.Type;
        StackPanel stackPanel = new StackPanel();
        TextBlock textBlock = Ui.Text(label, 14.0, C.Text);
        textBlock.Margin = new Thickness(12.0, 6.0, 12.0, 0.0);
        stackPanel.Children.Add(textBlock);
        FieldInfo ft = t.GetField("table");
        FieldInfo fk = t.GetField("key");
        stackPanel.Children.Add(Make(L.T("Table"), new Slot(() => new object[1] { Table() }, (object x, bool _) =>
        {
            v.Raw(With(x, ""));
        }, ft.FieldType, null, "Edit")
        {
            Saved = () =>
            {
                v.Saved?.Invoke();
                Build();
            }
        }));
        Btn btn = null;
        string text = Key();
        btn = new Btn("chevron-down", (text != null && text.Length > 0) ? text : L.T("None"), () =>
        {
            LocalizationTableCollection tb = Table();
            if ((object)tb == null)
            {
                Ui.Toast(L.T("Choose the table first"));
            }
            else
            {
                Picker.List(L.T("Choose a row"), (from i in Enumerable.Range(0, tb.Count)
                    select ((string, string, string, Action))(tb.KeyAt(i), (tb is StringTableCollection stringTableCollection) ? string.Join("  |  ", stringTableCollection.entries[i].texts.Where((string x) => !string.IsNullOrEmpty(x)).Take(3)) : "", "text-cursor-input", () =>
                    {
                        v.Set(With(Table(), tb.KeyAt(i)));
                        Build();
                    })).ToList());
            }
        }, primary: false, danger: false, null, C.Raised)
        {
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        stackPanel.Children.Add(new Row(Ui.Text(L.T("Key"), 14.0, C.Dim), btn, 170.0));
        return stackPanel;
        string Key()
        {
            if (v.Get != null)
            {
                return (string)fk.GetValue(v.Get);
            }
            return "";
        }
        LocalizationTableCollection Table()
        {
            if (v.Get != null)
            {
                return ft.GetValue(v.Get) as LocalizationTableCollection;
            }
            return null;
        }
        object With(object table, string key)
        {
            object obj = Activator.CreateInstance(t);
            ft.SetValue(obj, table);
            fk.SetValue(obj, key ?? "");
            return obj;
        }
    }

    /// The kinds of thing that a field by reference may hold.
    private static Type[] Kinds(Type of) => Types.Every.Concat(of == typeof(VolumeComponent) ? Type.EmptyTypes : of.Assembly.GetTypes()).Where(t => !t.IsAbstract && !t.IsInterface && of.IsAssignableFrom(t) && !typeof(Object).IsAssignableFrom(t) && t.GetConstructor(Type.EmptyTypes) != null).Distinct().OrderBy(t => t.Name).ToArray();

    private Control RefRow(string label, Slot v)
    {
        StackPanel stackPanel = new StackPanel();
        Type[] k = Kinds(v.Type);
        stackPanel.Children.Add(new Row(Ui.Text(label, 14.0, C.Dim), Pick(() => (v.Get != null) ? L.T(Nice(v.Get.GetType().Name)) : L.T("None"), (Btn b) =>
        {
            Ui.Menu(b, new MenuItem2[1]
            {
                new MenuItem2(L.T("None"), () =>
                {
                    v.Set(null);
                    Build();
                }, null, v.Get == null)
            }.Concat(k.Select((Type t) => new MenuItem2(L.T(Nice(t.Name)), () =>
            {
                v.Set(Activator.CreateInstance(t));
                Build();
            }, null, v.Get?.GetType() == t))).ToArray(), label);
        }), 120.0));
        object o = v.Get;
        if (o != null)
        {
            StackPanel stackPanel2 = new StackPanel
            {
                Margin = new Thickness(10.0, 0.0, 0.0, 0.0)
            };
            Field[] array = Field.Of(o.GetType());
            foreach (Field f in array)
            {
                if (!f.Hidden)
                {
                    Control one = (Make(Label(f, o), new Slot(() => new object[1] { f.Read(o) }, (object x, bool _) =>
                    {
                        f.Write(o, x);
                        v.Set(o);
                    }, f.Type, f, label)));
                    stackPanel2.Children.Add(o is VolumeComponent && f.Name != "active" ? Ticked(v, o.GetType(), f, one) : one);
                }
            }
            stackPanel.Children.Add(stackPanel2);
        }
        return stackPanel;
    }

    private Control Named(string rel)
    {
        string full = Project.Current.Full(rel);
        StackPanel p = new StackPanel();
        TextBlock textBlock = Ui.Text(L.T("Loading by address"), 13.0, C.Dim, wrap: true, FontWeight.DemiBold);
        textBlock.Margin = new Thickness(12.0, 14.0, 12.0, 2.0);
        p.Children.Add(textBlock);
        One("address", L.T("Address"), L.T("None"));
        One("labels", L.T("Labels"), "a, b");
        return p;
        void One(string key, string title, string hint)
        {
            TextBox textBox = Ui.Input(((string?)Project.Meta(full)?[key]) ?? "", (string s) =>
            {
                JsonObject jsonObject = Project.Meta(full) ?? new JsonObject();
                s = s.Trim();
                if (!((((string?)jsonObject[key]) ?? "") == s))
                {
                    if (s == "")
                    {
                        jsonObject.Remove(key);
                    }
                    else
                    {
                        jsonObject[key] = s;
                    }
                    Project.Write(full + ".meta", jsonObject.ToJsonString());
                    Addressables.Refresh();
                }
            }, hint);
            textBox.FlowDirection = FlowDirection.LeftToRight;
            p.Children.Add(new Row(Ui.Text(title, 14.0, C.Dim), textBox, 170.0));
        }
    }
}
