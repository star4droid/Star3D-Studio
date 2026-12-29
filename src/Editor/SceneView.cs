using Avalonia; using Avalonia.Controls; using Avalonia.Input; using Avalonia.OpenGL; using Avalonia.OpenGL.Controls; using Avalonia.Threading; using System; using System.Collections.Concurrent; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using Avalonia.Media; using Avalonia.Rendering; using Star3D.AI; using Star3D.Animations; using Star3D.Animations.Rigging; using Star3D.Cinema; using Star3D.Rendering.Universal; using Star3D.Splines; using Star3D.Tilemaps; using Star3D.U2D.Animation; using Star3D.UI; using Star3D.Video; using UnityEditor;
namespace Star3D.Editor; using Grid = Avalonia.Controls.Grid;
using Rect = Avalonia.Rect; using Canvas = Star3D.Canvas; using GL = Star3D.GL; using PA = Avalonia.Point;
enum Tool { Hand, Move, Rotate, Scale, Rect }
/// The picture of the scene or the running game, with camera and object handles for touch and mouse.
sealed partial class SceneView : OpenGlControlBase, Avalonia.Rendering.ICustomHitTest {
    public bool HitTest(PA p) => new Rect(Bounds.Size).Contains(p);
    public Tool Tool = Tool.Move; public bool Local = true, Snap, ShowGrid = true, Game; public string Error { get; private set; } public event Action Frame, Tapped; Vector3 pivot = new(0, .5f, 0); float yaw = -35, pitch = 25, dist = 12; readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew(); double last; int msFbo, msColor, msDepth, msW, msH, msS, msEpoch; /// How many pictures were finished.
    public int Drawn { get; private set; } /// While this is on, the game takes only its first two steps and then waits, so that its pictures can be prepared.
    public bool Hold; bool Hold_; int held; public float Fps { get; private set; } int frames; double fpsAt; public bool NoCamera { get; private set; } bool ready;
    public SceneView() { Focusable = true; ClipToBounds = true; FlowDirection = Avalonia.Media.FlowDirection.LeftToRight; EditorState.SceneReplaced += Redraw; EditorState.UndoChanged += Later;  EditorState.HierarchyChanged += Redraw; EditorState.SelectionChanged += Redraw; EditorState.PlayChanged += () => { Game = EditorState.Playing; Redraw(); }; }
    Avalonia.Threading.DispatcherTimer later; void Later() { if (ReflectionProbe.any) { later ??= new(TimeSpan.FromMilliseconds(400), Avalonia.Threading.DispatcherPriority.Background, (_, _) => { later.Stop(); ReflectionProbe.Refresh(); Redraw(); }); later.Stop(); later.Start(); } }
    Avalonia.Threading.DispatcherTimer settle; bool settling; public void Redraw() => RequestNextFrameRendering(); protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e) { base.OnAttachedToVisualTree(e); Again(); } protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs c) { base.OnPropertyChanged(c); if (c.Property == BoundsProperty || c.Property == IsVisibleProperty) Again(); } public int Starts; public ParticleBar Particles; bool alive; void Again() { Avalonia.Threading.Dispatcher.UIThread.Post(Redraw, Avalonia.Threading.DispatcherPriority.Background); } float Px => (float)(TopLevel.GetTopLevel(this)?.RenderScaling ?? 1) * QualitySettings.SurfaceScale;
    protected override void OnOpenGlInit(GlInterface gl) { try { GL.Load(n => gl.GetProcAddress(n)); Error = null; ready = true; Starts++; mine = GL.epoch; } catch (Exception e) { Error = e.Message; } } protected override void OnOpenGlLost() { ready = false; } protected override void OnOpenGlDeinit(GlInterface gl) { ready = false; try { GL.Free(mine); } catch (Exception e) { Star3D.Animations.Rigging.RigBuilder.HideAll(); Debug.LogException(e); } } int mine;
    /// Something shown instead of the scene: a model, a clip on its model, a material.
    public sealed class Show_ { public GameObject root; public AnimationClip clip; public float time; public bool playing = true, loop = true; public string name; internal Renderer[] parts; internal Pose_ pose; public Action<float> tick; 
    public bool edit; /// Moves by itself and is seen on a dark ground.
    public bool moves;
} internal sealed class Pose_ { } public Show_ Preview { get; private set; } (Vector3, float, float, float) camKeep; public event Action PreviewChanged;
    public void Look(Show_ p) { bool first = Preview == null; if (first && p != null) camKeep = Cam; if (p != null) { bool same = Preview != null && Preview.name == p.name; if (p.root != null) { p.parts = p.root.GetComponentsInChildren<Renderer>(true); if (!same) { var b = new Bounds(Vector3.zero, Vector3.one); bool any = false; foreach (var r in p.parts) { var q = r.bounds; if (!any) { b = q; any = true; } else b.Encapsulate(q); } pivot = b.center; dist = Mathf.Max(.05f, b.extents.magnitude * 2.6f); yaw = 205; pitch = 12; } } } else if (!first) Cam = camKeep; Preview = p; PreviewChanged?.Invoke(); Redraw(); }
    internal Quaternion CamRot => Quaternion.Euler(pitch, yaw, 0); internal Vector3 CamPos => pivot - CamRot * Vector3.forward * dist;
    bool flat; (Vector3, float, float, float) round; /// Looks straight at the XY plane, for 2D games.
    public bool Flat { get => flat; set { if (flat == value) return; if (value) { round = Cam; yaw = pitch = 0; pivot.z = 0; } flat = value; if (!value) Cam = (pivot, round.Item2, round.Item3, dist); Redraw(); } } bool Ax(int i) => !flat || (Tool == Tool.Rotate ? i == 2 : i != 2);
    void FlatGrid() { float h = dist * MathF.Tan(30 * Mathf.Deg2Rad), w = h * (float)(Bounds.Width / Math.Max(1, Bounds.Height)), st = MathF.Pow(10, MathF.Floor(MathF.Log10(h / 2))); if (h / st > 25) st *= 5; for (int k = 0; k < 2; k++) { float c = k == 0 ? pivot.x : pivot.y, r = k == 0 ? w : h; for (float v = MathF.Ceiling((c - r) / st) * st; v <= c + r; v += st) { bool big = MathF.Abs(v / st % 10) < .01f || MathF.Abs(MathF.Abs(v / st % 10) - 10) < .01f; Gizmos.color = MathF.Abs(v) < st * .01f ? k == 0 ? cy : cx : new(1, 1, 1, big ? .28f : .1f); if (k == 0) Gizmos.DrawLine(new(v, pivot.y - h, 0), new(v, pivot.y + h, 0)); else Gizmos.DrawLine(new(pivot.x - w, v, 0), new(pivot.x + w, v, 0)); } } }
    /// The layers the scene view shows and the ones a finger cannot choose, like the Layers menu of Unity.
    public int SeenLayers { get => seenL ??= Prefs.Get("layers.seen") is { Length: > 0 } v ? int.Parse(v) : -1; set { seenL = value; Prefs.Set("layers.seen", value.ToString()); Redraw(); } } public int HeldLayers { get => heldL ??= Prefs.Get("layers.held") is { Length: > 0 } v ? int.Parse(v) : 0; set { heldL = value; Prefs.Set("layers.held", value.ToString()); } } static int? seenL, heldL;
    bool Out(GameObject g) => g.editorLocked || g.editorHidden || (HeldLayers & 1 << g.layer) != 0 || (SeenLayers & 1 << g.layer) == 0;
    /// The arrows stand in the middle of all chosen objects instead of at the last one's own point.
    public bool Center { get => center ??= Prefs.Get("center") == "1"; set { center = value; Prefs.Set("center", value ? "1" : "0"); Redraw(); } } static bool? center;
    Vector3 Middle(GameObject a) { bool any = false; var b = default(Bounds); foreach (var g in EditorState.TopSelection) foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (!r.enabled || r is ParticleSystemRenderer) continue; if (!any) b = r.bounds; else b.Encapsulate(r.bounds); any = true; } if (any) return b.center; var t = EditorState.TopSelection; if (t.Length < 2) return a.transform.position; var m = Vector3.zero; foreach (var g in t) m += g.transform.position; return m / t.Length; }
    RenderPipeline.View View() { var v = Seen_(); if (Preview == null) v.mask &= SeenLayers; return v; } RenderPipeline.View Seen_() { if (flat && Preview == null) { float oh = dist * MathF.Tan(30 * Mathf.Deg2Rad), ow = oh * (float)(Bounds.Width / Math.Max(1, Bounds.Height)); var e = new Vector3(pivot.x, pivot.y, -500); return new() { view = Matrix4x4.Scale(new(1, 1, -1)) * Matrix4x4.TRS(e, Quaternion.identity, Vector3.one).inverse, proj = Matrix4x4.Ortho(-ow, ow, -oh, oh, .1f, 1500), eye = e, forward = Vector3.forward, near = .1f, far = 1500, ortho = true, mask = -1, clear = CameraClearFlags.SolidColor, back = new(.19f, .21f, .25f) }; } float a = (float)(Bounds.Width / Math.Max(1, Bounds.Height)); if (iso && Preview == null) { float ih = dist * MathF.Tan(30 * Mathf.Deg2Rad), iw = ih * a, back0 = Mathf.Max(500, dist * 20); var ie = pivot - CamRot * Vector3.forward * back0; return new() { view = Matrix4x4.Scale(new(1, 1, -1)) * Matrix4x4.TRS(ie, CamRot, Vector3.one).inverse, proj = Matrix4x4.Ortho(-iw, iw, -ih, ih, .1f, back0 * 3), eye = ie, forward = CamRot * Vector3.forward, near = .1f, far = back0 * 3, ortho = true, mask = -1, clear = CameraClearFlags.Skybox }; } var near = Mathf.Max(.02f, dist * .01f); return new() { view = Matrix4x4.Scale(new(1, 1, -1)) * Matrix4x4.TRS(CamPos, CamRot, Vector3.one).inverse, proj = Matrix4x4.Perspective(Preview == null ? Fov : 60, a, near, Mathf.Max(500, dist * 60)), eye = CamPos, forward = CamRot * Vector3.forward, near = near, far = Mathf.Max(500, dist * 60), mask = -1, clear = CameraClearFlags.Skybox }; }
    protected override void OnOpenGlRender(GlInterface gl, int fb)
{
    if (!ready)
    {
        return;
    }
    PictureWork.Frame(); double totalSeconds = clock.Elapsed.TotalSeconds;
    float num = EditorState.Playing ? beat.Next(totalSeconds, 1 / Math.Max(30.0, Host.refresh), Work / 1000.0) : (float)Math.Min(totalSeconds - last, 0.25); if (!EditorState.Playing || EditorState.Paused) beat.Reset();
    last = totalSeconds;
    float num2 = (float)(TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0);
    int num3 = Math.Max(1, (int)(Bounds.Width * (double)num2));
    int num4 = Math.Max(1, (int)(Bounds.Height * (double)num2));
    Action result;
    while (jobs.TryDequeue(out result))
    {
        try
        {
            result();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }
    while (true)
    {
        if (!tries.TryDequeue(out var tr))
        {
            break;
        }
        string te;
        try
        {
            te = tr.s.Check();
        }
        catch (Exception ex)
        {
            te = ex.Message;
        }
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            tr.done(te);
        });
    }
    try
    {
        Profiler.Open();
        bool ahead = Game && EditorState.Playing && !EditorState.Paused && GL.Fences; if (!ahead) next.Forget();
        if (ahead) { var (fx, fy, _, _) = Frame_(num3, num4); Profiler.Begin("Waiting for graphics"); shown = next.Show(fb, num3, num4, fx, fy); if (shown) { double f0 = clock.Elapsed.TotalSeconds; Profiler.Begin("Putting it on the screen"); GL.Finish(); Profiler.End(); putOn = (float)(clock.Elapsed.TotalSeconds - f0) * 1000; } else putOn = 0; Profiler.End(); }
        if (Hold && held++ < 2) Hold_ = false; else Hold_ = Hold; if (!Hold) held = 0;
        if (EditorState.Playing && !EditorState.Paused && !Hold_ && !Runtime.Beginning)
        {
            Profiler.Begin("Game");
            double gameFrom = clock.Elapsed.TotalSeconds;
            bool flag = Dbg.Ready;
            float gdt = num;
            if (!flag && !Dbg.Busy)
            {
                Runtime.Tick(num);
            }
            else if (Dbg.Run(() =>
            {
                Profiler.Join(yes: true);
                Runtime.Tick(gdt);
                Profiler.Join(yes: false);
            }))
            {
                VideoPlayer.TickAll();
            }
            Profiler.End(); gameMs = (clock.Elapsed.TotalSeconds - gameFrom) * 1000;
        }
        var quality = ViewQuality.Of(EditorState.Playing); limits = quality.Limits(); if (settling && !EditorState.Playing) limits = quality.Still(limits, Cost, gpuCost); limits?.Hold(); Says = quality.Says(RenderPipeline.Shrinks(Game && (EditorState.Playing || Preview?.parts == null)) ? limits : null);
        int s = RenderPipeline.Shrinks(Game && (EditorState.Playing || Preview?.parts == null)) ? 1 : Math.Min(QualitySettings.antiAliasing, GL.maxSamples);
        int num5 = ahead ? 0 : Target(num3, num4, s); if (!ahead) GpuClock.Start();
        bool flag2 = false;
        Show_ preview = Preview;
        if (preview != null && preview.parts != null && !EditorState.Playing)
        {
            RenderPipeline.stats = default;
            Gizmos.Reset();
            if (preview.clip != null)
            {
                if (preview.playing)
                {
                    preview.time += num;
                    if (preview.time > preview.clip.length)
                    {
                        ref float time = ref preview.time;
                        float num6;
                        if (preview.loop)
                        {
                            num6 = ((preview.clip.length > 0f) ? (preview.time % preview.clip.length) : 0f);
                        }
                        else
                        {
                            num6 = preview.clip.length;
                        }
                        time = num6;
                    }
                }
                preview.clip.SampleOn(preview.root, preview.time);
                preview.tick?.Invoke(preview.time);
            }
            if (preview.edit)
            {
                tool2?.Draw();
                Handles();
            }
            RenderPipeline.View v = View();
            v.only = preview.parts;
            if (preview.moves)
            {
                v.clear = CameraClearFlags.SolidColor;
                v.back = new Color(0.1f, 0.11f, 0.13f);
                RenderPipeline.NextFrame();
            }
            v.lightFrom = CamRot * new Vector3(-0.45f, -0.6f, 1f);
            RenderPipeline.RenderScene(in v, new SceneRender(), num5, num3, num4, true);
            Gizmos.Reset();
            alive |= RenderPipeline.moves;
            RenderPipeline.moves = false;
        }
        else if (Game)
        {
            var (x, y, num7, num8) = Frame_(num3, num4);
            if (ahead)
            {
                NoCamera = !next.Draw(num7, num8, RenderPipeline.effectsUsed ? 1 : s, RenderPipeline.RenderGame); flag2 = true;
                if (!shown) { next.Show(fb, num3, num4, x, y); GL.Finish(); }
            }
            else if (num7 == num3 && num8 == num4)
            {
                NoCamera = !RenderPipeline.RenderGame(num5, num7, num8);
            }
            else
            {
                (int big, int flat) tuple2 = GameTarget(num7, num8, s);
                int item = tuple2.big;
                int item2 = tuple2.flat;
                NoCamera = !RenderPipeline.RenderGame(item, num7, num8);
                if (item != item2)
                {
                    GL.BindFbo(item, 36008);
                    GL.BindFbo(item2, 36009);
                    GL.Blit(num7, num8);
                }
                GL.BindFbo(fb);
                GL.Enable(3089, on: false);
                GL.Clear(new Color(0.05f, 0.055f, 0.065f));
                if (!NoCamera)
                {
                    GL.BindFbo(item2, 36008);
                    GL.BindFbo(fb, 36009);
                    GL.BlitTo(num7, num8, x, y);
                    flag2 = true;
                }
            }
        }
        else
        {
            RenderPipeline.stats = default;
            Gizmos.Reset();
            (int, int) gameSize = GameSize;
            Star3D.Screen.SetSize(gameSize.Item1, gameSize.Item2);
            SplineExtrude.TickAll();
            SplineInstantiate.TickAll();
            SourceConstraint.TickAll();
            bool flag3 = RigBuilder.ShowAll(EditorState.All());
            CinemachineBrain.TickAll(-1f);
            Canvas.UpdateAll();
            alive = (Particles?.Step(num) ?? false) | RenderPipeline.moves | Turn(num);
            RenderPipeline.moves = false;
            if (flat && ShowGrid)
            {
                FlatGrid();
            }
            if (ShowMarks)
            {
                Marks();
                IconMarks();
                nav.Draw();
            }
            if (!Scripted.Hands.Held)
            {
                Scripted.Scene();
            }
            RectMarks();
            tool2?.Draw();
            BoxMark();
            RenderPipeline.NextFrame();
            if (GameSettings.now.renderer != null) Tell(UnityEditor.SceneView.lastActiveSceneView);
            RenderPipeline.View v2 = View();
            v2.show = Look3;
            v2.noPost |= !ShowEffects;
            v2.noFog = !ShowFog;
            if (!ShowSky && !flat)
            {
                v2.clear = CameraClearFlags.SolidColor;
                v2.back = new Color(0.19f, 0.21f, 0.25f);
            }
            RenderPipeline.RenderScene(in v2, EditorState.Scene?.render ?? new SceneRender(), num5, num3, num4, ShowGrid && !flat);
            Gizmos.Reset();
            SeeCamera(num5, num3, num4, num2);
            if (flag3)
            {
                RigBuilder.HideAll();
            }
        }
        if (Game && NoCamera)
        {
            GL.BindFbo(ahead ? fb : num5);
            GL.Clear(new Color(0.09f, 0.1f, 0.12f));
        }
        if (!flag2)
        {
            GL.BindFbo(num5, 36008);
            GL.BindFbo(fb, 36009);
            GL.Blit(num3, num4);
            GL.BindFbo(num5); GL.Done(false);
        }
        GL.BindFbo(fb);
        Profiler.Begin("Waiting for graphics");
        GpuClock.Stop(); double fromGpu = clock.Elapsed.TotalSeconds; if (!ahead) { GL.Finish(); gpuNow = (float)(clock.Elapsed.TotalSeconds - fromGpu) * 1000; } else gpuNow = next.Gpu; waited = ahead ? next.Waited + putOn : 0; ahead_ = ahead;
        Profiler.End();
        Profiler.Close(RenderPipeline.stats);
    }
    catch (Exception e2)
    {
        Debug.LogException(e2);
    }
    finally { limits?.Release(); }
    if (!EditorState.Playing && !settling && !alive)
    {
        if (settle == null)
        {
            settle = new DispatcherTimer(TimeSpan.FromMilliseconds(180L), DispatcherPriority.Background, (object? _, EventArgs _) =>
            {
                settle.Stop();
                settling = true;
                Redraw();
            });
        }
        settle.Stop();
        settle.Start();
    }
    if (EditorState.Playing && !EditorState.Paused) { double gap = (totalSeconds - lastEnd2) * 1000; double took = (clock.Elapsed.TotalSeconds - totalSeconds) * 1000; if (lastEnd2 > 0 && Math.Max(gap, took) > 90 && hitches.Count < 40) hitches.Add($"at {Star3D.Time.time:0.0} s: {Math.Max(gap, took):0} ms, here {took:0}, game {gameMs:0}, shaders {ShaderProgram.madeCount - madeWas} in {ShaderProgram.madeMs - madeMsWas:0}, memory rounds {GC.CollectionCount(0) - gcWas}"); lastEnd2 = clock.Elapsed.TotalSeconds; } else { lastEnd2 = 0; if (!EditorState.Playing) hitches.Clear(); } (madeWas, madeMsWas, gcWas) = (ShaderProgram.madeCount, ShaderProgram.madeMs, GC.CollectionCount(0));
    bool still = settling; settling = false; Drawn++; if (PictureWork.Waits || PictureWork.Left > 0 && !EditorState.Playing) Dispatcher.UIThread.Post(Redraw, DispatcherPriority.Background);
    float cost = (float)(clock.Elapsed.TotalSeconds - totalSeconds) * 1000f;
    Cost = Cost <= 0f || cost > Cost * 4f || cost < Cost / 4f ? cost : Mathf.Lerp(Cost, cost, 0.15f);
    if (ahead_) Host.worked?.Invoke(cost - waited, gpuNow, 1000 / Math.Max(30.0, Host.refresh) * beat.Pace); gpuCost = gpuNow; Work = ahead_ ? Math.Max(cost - waited, gpuNow) : cost; if (!still) ViewQuality.Of(EditorState.Playing).Took(ahead_ ? cost - waited : Math.Max(0, cost - gpuNow), gpuNow, ahead_, beat.Late, beat.Pace);
    if (totalSeconds - lastEnd > 0.25)
    {
        frames = 0;
        fpsAt = totalSeconds;
        Fps = 0f;
    }
    lastEnd = clock.Elapsed.TotalSeconds;
    frames++;
    if (totalSeconds - fpsAt > 0.5)
    {
        Fps = (float)((double)frames / (totalSeconds - fpsAt));
        frames = 0;
        fpsAt = totalSeconds;
    }
    Frame?.Invoke();
    if (!alive && (!EditorState.Playing || EditorState.Paused))
    {
        Show_ preview2 = Preview;
        if (preview2 == null || (object)preview2.clip == null || !preview2.playing)
        {
            return;
        }
    }
    if (ViewQuality.Of(EditorState.Playing).Frames is > 0 and var cap && 1.0 / cap - (clock.Elapsed.TotalSeconds - totalSeconds) is > .004 and var rest && !EditorState.Playing) { pace ??= new(); pace.Stop(); pace.Interval = TimeSpan.FromSeconds(rest - .002); if (!paced) { paced = true; pace.Tick += (_, _) => { pace.Stop(); RequestNextFrameRendering(); }; } pace.Start(); return; }
    if (EditorState.Playing && !EditorState.Paused) { double turn = 1 / Math.Max(30.0, Host.refresh); var q = ViewQuality.Play; int n = ViewQuality.measuring ? 1 : beat.Pace; if (q.Frames > 0) n = Math.Max(n, (int)Math.Round(1 / turn / q.Frames)); if (n > 1 && TopLevel.GetTopLevel(this) is { } top) { int left = n - 1 - Math.Min(n - 1, (int)((clock.Elapsed.TotalSeconds - totalSeconds) / turn)); void Turn(TimeSpan _) { if (left-- <= 0) RequestNextFrameRendering(); else top.RequestAnimationFrame(Turn); } if (left > 0) { left--; top.RequestAnimationFrame(Turn); return; } } }
    RequestNextFrameRendering();
}
    /// What the slower of the processor and the graphics chip needed for a picture.
    double lastEnd2, gameMs, madeMsWas; int madeWas, gcWas; /// Moments when a running game stood still, and what went on then.
    internal readonly List<string> hitches = new();
    public float Work { get; private set; } readonly Ahead next = new(); readonly Beat beat = new(); bool shown, ahead_; float waited, putOn; /// How long the graphics chip worked on the last picture.
    public float ChipMs => gpuNow;
    DispatcherTimer pace; bool paced; RenderLimits limits; float gpuNow, gpuCost; /// How much of the resolution is drawn, for the line of numbers.
    public string Says { get; private set; } = "";
    double lastEnd; /// How long the last pictures took, in thousandths of a second.
    public float Cost { get; private set; } /// Pictures follow each other now, so their rate can be measured. A still scene is drawn only when it changes.
    public bool Running => Fps > 0f && EditorState.Playing && !EditorState.Paused;
    int Target(int w, int h, int s) { if (msEpoch == GL.epoch && msW == w && msH == h && msS == s) return msFbo; if (msEpoch == GL.epoch) { GL.DelFbo(msFbo); GL.DelRbo(msColor); GL.DelRbo(msDepth); } msEpoch = GL.epoch; msW = w; msH = h; msS = s; msFbo = GL.NewFbo(); msColor = GL.NewRbo(); msDepth = GL.NewRbo(); GL.BindFbo(msFbo); GL.Rbo(GL.COLOR0, msColor, GL.RGBA8, w, h, s); GL.Rbo(GL.DS_ATT, msDepth, GL.DS, w, h, s); if (!GL.FboOk() && s > 1) { QualitySettings.antiAliasing = 1; return Target(w, h, 1); } return msFbo; }
    // --- marks: selection box, lights, cameras, handles
    static readonly Color cx = new(.95f, .33f, .36f), cy = new(.48f, .82f, .35f), cz = new(.33f, .6f, 1f), hot = new(1, .85f, .25f), pick = new(.18f, .85f, .74f); static Color Axis(int i) => i == 0 ? cx : i == 1 ? cy : cz; int grab = -1; int Free => 3;
    // what the game shows: its edges are drawn all the time, like the sheet in 2D and like the camera's cone in 3D
    /// The shape of the game's picture: of the chosen size, or of this phone held the way the game is played.
    float Aspect { get { if (Sizes[sizeAt].w > 0) { var g = GameSize; return g.w / (float)Math.Max(1, g.h); } var z = Root.Now?.Bounds.Size ?? Bounds.Size; double big = Math.Max(z.Width, z.Height), small = Math.Max(1, Math.Min(z.Width, z.Height)); if (big < 1) return 16 / 9f; bool wide = GameSettings.now.turning switch { GameTurn.LandscapeOnly or GameTurn.Landscape => true, GameTurn.PortraitOnly or GameTurn.Portrait => false, _ => z.Width > z.Height }; return (float)(wide ? big / small : small / big); } }
    void Edge(Vector3[] q, Color c, bool wide) { Gizmos.color = c; var m = (q[0] + q[2]) * .5f; for (int k = 0; k < (wide ? 3 : 2); k++) { float o = Unit(m) * k; Vector3 P(int i) { var d = q[i] - m; var u = (q[1] - q[0]).normalized; var v = (q[3] - q[0]).normalized; return q[i] + u * (Vector3.Dot(d, u) > 0 ? o : -o) + v * (Vector3.Dot(d, v) > 0 ? o : -o); } for (int i = 0; i < 4; i++) Gizmos.DrawLine(P(i), P((i + 1) % 4)); } }
    static float Reach(Camera cam) { float d = Vector3.Dot(-cam.transform.position, cam.transform.forward); return Mathf.Clamp(d > .5f ? d : 10, cam.nearClipPlane, Mathf.Min(cam.farClipPlane, 60)); }
    Vector3[] Shown(Camera cam, float d) { var t = cam.transform; float hh = cam.orthographic ? cam.orthographicSize : MathF.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * d, ww = hh * Aspect; Vector3 P(float x, float y) => t.position + t.rotation * new Vector3(x, y, d); return [P(-ww, -hh), P(ww, -hh), P(ww, hh), P(-ww, hh)]; }
    void Frame2(Camera cam, bool on) { if (Vector3.Dot(cam.transform.forward, Vector3.forward) < .9f) return; var q = Shown(cam, Reach(cam)); for (int i = 0; i < 4; i++) q[i].z = 0; Gizmos.onTop = true; Edge(q, on ? pick : new(.95f, .97f, 1, .9f), on); Gizmos.onTop = false; }
    void Frame3(Camera cam, bool on) { if (flat) return; float d = Reach(cam); var q = Shown(cam, d); var n = Shown(cam, cam.nearClipPlane); var c = on ? pick : new Color(.92f, .95f, 1, .6f); Edge(q, c, on); Gizmos.color = on ? pick : new(.92f, .95f, 1, .28f); for (int i = 0; i < 4; i++) Gizmos.DrawLine(n[i], q[i]); }
    static GameObject Owner(GameObject g) { while (g != null && (g.hideSaved || g.transform.parent is { } u && u.gameObject.hideSaved)) g = g.transform.parent?.gameObject; return g; }
    readonly NavPicture nav = new(); private void Marks()
{
    foreach (GameObject item in EditorState.All())
    {
        if (!item.activeInHierarchy || item.editorHidden)
        {
            continue;
        }
        bool flag = EditorState.IsSelected(item) && (!(tool2 is IShaper) || !(item == EditorState.Active));
        Transform transform = item.transform;
        Component[] components = item.GetComponents<Component>();
        foreach (Component component in components)
        {
            if (component is MonoBehaviour m)
            {
                Runtime.DrawGizmos(m, flag);
            }
            if (component is Light2D l)
            {
                Lamp2(l, flag);
                continue;
            }
            if (component is SpriteSkin { boneTransforms: { } boneTransforms } spriteSkin && boneTransforms.Length > 0)
            {
                Gizmos.onTop = true;
                Gizmos.color = (flag ? pick : new Color(0.8f, 0.85f, 0.95f, 0.6f));
                Transform[] boneTransforms2 = spriteSkin.boneTransforms;
                foreach (Transform transform2 in boneTransforms2)
                {
                    if (transform2 != null)
                    {
                        Vector3 b = ((transform2.childCount > 0) ? transform2.GetChild(0).position : (transform2.position + transform2.right * dist * 0.06f));
                        BonesTool.Bone(transform2.position, b, spriteSkin.transform.forward);
                    }
                }
                Gizmos.onTop = false;
                continue;
            }
            if ((component is NavMeshAgent || component is NavMeshObstacle || component is NavMeshModifierVolume || component is NavMeshSurface || component is NavLink) ? true : false)
            {
                NavPicture.Mark(component, flag, pick, dist);
                continue;
            }
            if (component is RigConstraint || component is BoneRenderer)
            {
                RigOps.Mark(this, component, flag, pick);
                continue;
            }
            if (component is SplineContainer c)
            {
                SplineTool.Mark(c, flag, pick);
                continue;
            }
            if (component is CinemachineCamera c2)
            {
                CameraOps.Mark(c2, flag, pick, dist);
                continue;
            }
            if (component is DecalProjector || component is VisualEffect)
            {
                EffectOps.Mark(this, component, flag, pick);
                continue;
            }
            if (component is LightProbeGroup lightProbeGroup)
            {
                Lighting.Mark(lightProbeGroup, flag || (tool2 is ProbeTool probeTool && probeTool.For(lightProbeGroup)), pick, this);
                continue;
            }
            if (component is Light light)
            {
                float num = dist * 0.012f;
                Gizmos.color = light.color;
                Gizmos.onTop = true;
                Vector3 position = transform.position;
                if (light.type == LightType.Directional)
                {
                    Gizmos.DrawCircle(position, transform.forward, num * 1.6f, 20);
                    for (int k = 0; k < 6; k++)
                    {
                        Vector3 vector = Quaternion.AngleAxis(k * 60, transform.forward) * transform.right * num * 1.6f;
                        Gizmos.DrawRay(position + vector, transform.forward * num * 4f);
                    }
                }
                else
                {
                    Gizmos.DrawCircle(position, CamRot * Vector3.forward, num * 1.4f, 16);
                    Gizmos.DrawCircle(position, CamRot * Vector3.forward, num * 0.7f, 12);
                }
                if (light.type == LightType.Rectangle)
                {
                    Vector3 vector2 = transform.right * light.areaSize.x * 0.5f;
                    Vector3 vector3 = transform.up * light.areaSize.y * 0.5f;
                    Gizmos.DrawLine(position - vector2 - vector3, position + vector2 - vector3);
                    Gizmos.DrawLine(position + vector2 - vector3, position + vector2 + vector3);
                    Gizmos.DrawLine(position + vector2 + vector3, position - vector2 + vector3);
                    Gizmos.DrawLine(position - vector2 + vector3, position - vector2 - vector3);
                    Gizmos.DrawRay(position, transform.forward * num * 5f);
                }
                if (light.type == LightType.Disc)
                {
                    Gizmos.DrawCircle(position, transform.forward, light.areaSize.x);
                    Gizmos.DrawRay(position, transform.forward * num * 5f);
                }
                if (flag && light.type == LightType.Point)
                {
                    Gizmos.DrawWireSphere(position, light.range);
                }
                if (flag && light.type == LightType.Spot)
                {
                    float num2 = MathF.Tan(light.spotAngle * 0.5f * ((float)Math.PI / 180f)) * light.range;
                    Vector3 vector4 = position + transform.forward * light.range;
                    Gizmos.DrawCircle(vector4, transform.forward, num2);
                    for (int n = 0; n < 4; n++)
                    {
                        Gizmos.DrawLine(position, vector4 + Quaternion.AngleAxis(n * 90, transform.forward) * transform.right * num2);
                    }
                }
                Gizmos.onTop = false;
                continue;
            }
            if (component is Camera camera)
            {
                Gizmos.color = (flag ? pick : new Color(0.85f, 0.87f, 0.9f));
                if (flag)
                {
                    if (flat)
                    {
                        Frame2(camera, on: true);
                    }
                    else
                    {
                        Frame3(camera, on: true);
                    }
                    continue;
                }
                Gizmos.color = new Color(0.85f, 0.87f, 0.9f);
                float num3 = dist * 0.05f;
                float num4 = (camera.orthographic ? camera.orthographicSize : (MathF.Tan(camera.fieldOfView * 0.5f * ((float)Math.PI / 180f)) * num3));
                float num5 = num4 * 1.6f;
                Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
                Vector3[] array = new Vector3[4]
                {
                    new Vector3(0f - num5, 0f - num4, num3),
                    new Vector3(num5, 0f - num4, num3),
                    new Vector3(num5, num4, num3),
                    new Vector3(0f - num5, num4, num3)
                };
                for (int num6 = 0; num6 < 4; num6++)
                {
                    Gizmos.DrawLine(array[num6], array[(num6 + 1) % 4]);
                    if (!camera.orthographic)
                    {
                        Gizmos.DrawLine(default, array[num6]);
                    }
                }
                Gizmos.DrawLine(array[3], new Vector3(0f, num4 * 1.35f, num3));
                Gizmos.DrawLine(array[2], new Vector3(0f, num4 * 1.35f, num3));
                Gizmos.matrix = Matrix4x4.identity;
                continue;
            }
            if (flag && component is SpriteRenderer spriteRenderer && spriteRenderer.sprite != null)
            {
                Bounds localBounds = spriteRenderer.localBounds;
                Gizmos.color = pick;
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawWireCube(localBounds.center, new Vector3(localBounds.size.x, localBounds.size.y, 0f));
                Gizmos.matrix = Matrix4x4.identity;
                continue;
            }
            float r;
            Vector3 p;
            Vector3 u;
            Vector3 rt;
            if (component is AudioSource || component is AudioReverbZone)
            {
                r = dist * 0.014f;
                Gizmos.onTop = true;
                Gizmos.color = (flag ? pick : new Color(0.6f, 0.8f, 1f, 0.9f));
                p = transform.position;
                u = CamRot * Vector3.up;
                rt = CamRot * Vector3.right;
                Gizmos.DrawLine(p - rt * r + u * r * 0.5f, p - rt * r - u * r * 0.5f);
                Gizmos.DrawLine(p - rt * r + u * r * 0.5f, p - rt * r * 0.4f + u * r * 0.5f);
                Gizmos.DrawLine(p - rt * r - u * r * 0.5f, p - rt * r * 0.4f - u * r * 0.5f);
                Gizmos.DrawLine(p - rt * r * 0.4f + u * r * 0.5f, p + rt * r * 0.2f + u * r);
                Gizmos.DrawLine(p - rt * r * 0.4f - u * r * 0.5f, p + rt * r * 0.2f - u * r);
                Gizmos.DrawLine(p + rt * r * 0.2f + u * r, p + rt * r * 0.2f - u * r);
                for (int num7 = -2; num7 < 2; num7++)
                {
                    Gizmos.DrawLine(A(num7), A(num7 + 1));
                }
                Gizmos.onTop = false;
                if (flag)
                {
                    float r2 = ((component is AudioSource audioSource) ? audioSource.minDistance : ((AudioReverbZone)component).minDistance);
                    float r3 = ((component is AudioSource audioSource2) ? audioSource2.maxDistance : ((AudioReverbZone)component).maxDistance);
                    if (component is AudioReverbZone || ((AudioSource)component).spatialBlend > 0f)
                    {
                        Gizmos.color = new Color(0.4f, 0.7f, 1f);
                        Gizmos.DrawWireSphere(p, r2);
                        Gizmos.color = new Color(0.4f, 0.7f, 1f, 0.5f);
                        Gizmos.DrawWireSphere(p, r3);
                    }
                }
                continue;
            }
            ParticleSystem.ShapeModule h;
            if (flag && component is ParticleSystem { shape: { enabled: not false } } particleSystem)
            {
                h = particleSystem.shape;
                Gizmos.color = new Color(0.35f, 0.85f, 1f, 0.9f);
                Gizmos.matrix = transform.localToWorldMatrix * Matrix4x4.TRS(h.position, Quaternion.Euler(h.rotation), h.scale);
                switch (h.shapeType)
                {
                case ParticleSystemShapeType.Cone:
                case ParticleSystemShapeType.ConeShell:
                case ParticleSystemShapeType.ConeVolumeShell:
                case ParticleSystemShapeType.ConeVolume:
                {
                    float num8 = ((h.shapeType is ParticleSystemShapeType.ConeVolume or ParticleSystemShapeType.ConeVolumeShell) ? h.length : 1.5f);
                    float num9 = h.radius + MathF.Tan(Mathf.Min(h.angle, 85f) * ((float)Math.PI / 180f)) * num8;
                    Ring(0f, h.radius);
                    Ring(num8, num9);
                    for (int num10 = 0; num10 < 4; num10++)
                    {
                        float x = (float)num10 * h.arc / 4f * ((float)Math.PI / 180f);
                        Gizmos.DrawLine(new Vector3(MathF.Cos(x) * h.radius, MathF.Sin(x) * h.radius, 0f), new Vector3(MathF.Cos(x) * num9, MathF.Sin(x) * num9, num8));
                    }
                    break;
                }
                case ParticleSystemShapeType.Sphere:
                case ParticleSystemShapeType.SphereShell:
                case ParticleSystemShapeType.HemisphereShell:
                case ParticleSystemShapeType.Hemisphere:
                    Gizmos.DrawWireSphere(Vector3.zero, h.radius);
                    break;
                case ParticleSystemShapeType.Box:
                case ParticleSystemShapeType.BoxEdge:
                case ParticleSystemShapeType.BoxShell:
                    Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
                    break;
                case ParticleSystemShapeType.Rectangle:
                    Gizmos.DrawWireCube(Vector3.zero, new Vector3(1f, 1f, 0f));
                    break;
                case ParticleSystemShapeType.Donut:
                    Ring(0f, h.radius + h.donutRadius);
                    Ring(0f, Mathf.Max(0f, h.radius - h.donutRadius));
                    Ring(h.donutRadius, h.radius);
                    Ring(0f - h.donutRadius, h.radius);
                    break;
                case ParticleSystemShapeType.CircleEdge:
                case ParticleSystemShapeType.Circle:
                    Ring(0f, h.radius);
                    break;
                case ParticleSystemShapeType.SingleSidedEdge:
                    Gizmos.DrawLine(new Vector3(0f - h.radius, 0f, 0f), new Vector3(h.radius, 0f, 0f));
                    break;
                }
                Gizmos.matrix = Matrix4x4.identity;
                continue;
            }
            if (flag && component is SpriteMask spriteMask)
            {
                Gizmos.color = new Color(1f, 0.6f, 0.2f);
                Gizmos.DrawWireCube(spriteMask.bounds.center, spriteMask.bounds.size);
                continue;
            }
            if (flag && component is ReflectionProbe reflectionProbe)
            {
                Gizmos.color = new Color(1f, 0.75f, 0.3f);
                Gizmos.DrawWireCube(reflectionProbe.bounds.center, reflectionProbe.bounds.size);
                Gizmos.DrawWireSphere(transform.position, dist * 0.02f);
                continue;
            }
            bool flag2 = flag;
            if (flag2)
            {
                bool flag3 = ((component is Collider || component is Joint || component is Collider2D || component is Joint2D) ? true : false);
                flag2 = flag3;
            }
            if (flag2)
            {
                Gizmos.color = new Color(0.45f, 0.95f, 0.45f);
                PhysicsGizmos.Draw(component);
            }
            else if (flag && component is Renderer)
            {
                MeshFilter component2 = item.GetComponent<MeshFilter>();
                if ((object)component2 != null && component2.sharedMesh != null)
                {
                    Gizmos.color = pick;
                    Gizmos.matrix = transform.localToWorldMatrix;
                    Gizmos.DrawWireCube(component2.sharedMesh.bounds.center, component2.sharedMesh.bounds.size * 1.002f);
                    Gizmos.matrix = Matrix4x4.identity;
                }
            }
            Vector3 A(int num11)
            {
                return p + rt * r * (0.45f + 0.35f * MathF.Cos((float)num11 * 0.5f)) + u * r * 0.8f * MathF.Sin((float)num11 * 0.5f);
            }
            void Ring(float z, float num12)
            {
                for (int num11 = 0; num11 < 32; num11++)
                {
                    float x2 = (float)num11 * h.arc / 32f * ((float)Math.PI / 180f);
                    float x3 = (float)(num11 + 1) * h.arc / 32f * ((float)Math.PI / 180f);
                    Gizmos.DrawLine(new Vector3(MathF.Cos(x2) * num12, MathF.Sin(x2) * num12, z), new Vector3(MathF.Cos(x3) * num12, MathF.Sin(x3) * num12, z));
                }
            }
        }
    }
    Handles();
}
    bool Pose(out Vector3 p, out Quaternion q) { if (tool2 is IShaper sh) { p = default; q = Quaternion.identity; if (Tool is Tool.Hand or Tool.Rect || !sh.Pose(out p, out q)) return false; if (!Local && Tool != Tool.Scale) q = Quaternion.identity; return true; } var a = EditorState.Active; p = default; q = Quaternion.identity; if (a == null || Tool is Tool.Hand or Tool.Rect || Tools.hidden) return false; p = Center ? orig != null && grab >= 0 ? pStart + carried : Middle(a) : a.transform.position; q = Local || Tool == Tool.Scale ? a.transform.rotation : Quaternion.identity; return true; } static Vector3 Dir(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward; float Size(Vector3 p) { float z = flat || iso ? dist : Vector3.Dot(p - CamPos, CamRot * Vector3.forward); return Mathf.Max(.01f, z) * MathF.Tan((flat || iso || Preview != null ? 30 : Fov * .5f) * Mathf.Deg2Rad) * 2 * 92 / (float)Math.Max(120, Math.Min(Bounds.Height, 900)); }
    void Handles() { if (tool2 is not (null or IShaper) || !Pose(out var p, out var q)) return; float s = Size(p); Gizmos.onTop = true; for (int i = 0; i < 3; i++) { if (!Ax(i)) continue; var c = grab == i ? hot : Axis(i); Gizmos.color = c; var d = q * Dir(i); if (Tool == Tool.Rotate) { for (float o = -.012f; o <= .013f; o += .012f) Gizmos.DrawCircle(p, d, s * (1 + o), 64); continue; } var r = Quaternion.FromToRotation(Vector3.up, d); Gizmos.DrawMesh(Mesh.Builtin(PrimitiveType.Cylinder), p + d * s * .5f, r, new(s * .028f, s * .42f, s * .028f)); if (Tool == Tool.Move) Cone(p + d * s * .92f, r, s * .16f, s * .24f, c); else Gizmos.DrawMesh(Mesh.Builtin(PrimitiveType.Cube), p + d * s, q, Vector3.one * s * .13f); } Gizmos.color = grab == Free ? hot : new(.95f, .95f, .95f); if (Tool != Tool.Rotate) Gizmos.DrawMesh(Mesh.Builtin(PrimitiveType.Cube), p, q, Vector3.one * s * .12f); Gizmos.onTop = false; }
    static Mesh cone; static void Cone(Vector3 p, Quaternion r, float w, float h, Color c) { if (cone == null) { var v = new List<Vector3>(); var t = new List<int>(); const int n = 20; for (int i = 0; i < n; i++) { float a = i * 2 * MathF.PI / n, b = (i + 1) * 2 * MathF.PI / n; int k = v.Count; v.AddRange([new(MathF.Cos(a) * .5f, 0, MathF.Sin(a) * .5f), new(0, 1, 0), new(MathF.Cos(b) * .5f, 0, MathF.Sin(b) * .5f), new(MathF.Cos(a) * .5f, 0, MathF.Sin(a) * .5f), new(MathF.Cos(b) * .5f, 0, MathF.Sin(b) * .5f), new(0, 0, 0)]); t.AddRange([k, k + 1, k + 2, k + 3, k + 4, k + 5]); } cone = new() { rawVertices = v.ToArray(), triangles = t.ToArray() }; cone.RecalculateNormals(); } Gizmos.color = c; Gizmos.DrawMesh(cone, p, r, new(w, h, w)); }
    // --- picking
    internal Ray RayAt(PA p) { var v = View(); var i = (v.proj * v.view).inverse; float x = (float)(p.X / Bounds.Width * 2 - 1), y = (float)(1 - p.Y / Bounds.Height * 2); Vector3 a = i.MultiplyPoint(new(x, y, -1)), b = i.MultiplyPoint(new(x, y, 1)); return new(a, b - a); } internal PA? Screen(Vector3 w) { var v = View(); var c = v.proj * v.view * new Vector4(w.x, w.y, w.z, 1); return c.w <= .001f ? null : new((c.x / c.w * .5 + .5) * Bounds.Width, (.5 - c.y / c.w * .5) * Bounds.Height); } internal static double Len(PA a, PA b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y)); internal static double SegDist(PA p, PA a, PA b) { double dx = b.X - a.X, dy = b.Y - a.Y, l = dx * dx + dy * dy, t = l < 1e-6 ? 0 : Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy) / l, 0, 1); return Len(p, new(a.X + dx * t, a.Y + dy * t)); }
    int gEpoch, gW, gH, gS; readonly int[] gf = new int[2], gr = new int[3]; /// A picture of the game's own size, smoothed, and a plain one to copy from.
    (int big, int flat) GameTarget(int w, int h, int s) { if (gEpoch == GL.epoch && gW == w && gH == h && gS == s) return (gf[0], gf[1]); if (gEpoch == GL.epoch) { GL.DelFbo(gf[0]); if (gf[1] != gf[0]) GL.DelFbo(gf[1]); foreach (var r in gr) if (r != 0) GL.DelRbo(r); } gEpoch = GL.epoch; gW = w; gH = h; gS = s; gr[2] = 0; gf[0] = gf[1] = GL.NewFbo(); GL.BindFbo(gf[0]); GL.Rbo(GL.COLOR0, gr[0] = GL.NewRbo(), GL.RGBA8, w, h, s); GL.Rbo(GL.DS_ATT, gr[1] = GL.NewRbo(), GL.DS, w, h, s); if (s > 1) { gf[1] = GL.NewFbo(); GL.BindFbo(gf[1]); GL.Rbo(GL.COLOR0, gr[2] = GL.NewRbo(), GL.RGBA8, w, h, 1); } return (gf[0], gf[1]); }
    public int HandleAt(PA at, bool touch) { if (Rects && tool2 == null) { int ra = RectAt(at, touch); return ra < 0 ? -1 : 100 + ra; } if (!Pose(out var p, out var q) || Screen(p) is not { } o) return -1; double reach = touch ? 26 : 12; float s = Size(p); if (Tool != Tool.Rotate && Len(at, o) < reach * .7) return Free; int best = -1; double bd = reach; for (int i = 0; i < 3; i++) { if (!Ax(i)) continue; var d = q * Dir(i); if (Tool == Tool.Rotate) { var r = Quaternion.FromToRotation(Vector3.up, d); PA? prev = null; for (int k = 0; k <= 48; k++) { float a = k * MathF.PI / 24; var c = Screen(p + r * new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * s); if (c is { } y && prev is { } x) { double e = SegDist(at, x, y); if (e < bd) { bd = e; best = i; } } prev = c; } } else if (Screen(p + d * s * 1.15f) is { } e) { double x = SegDist(at, o, e); if (x < bd) { bd = x; best = i; } } } return best; }
    private GameObject Pick(Point at, bool touch)
{
    GameObject gameObject = Pick_(at, touch);
    Transform transform = gameObject?.transform;
    while (transform != null)
    {
        if (transform.gameObject.GetComponents<Component>().Any((Component c) => c is MonoBehaviour && c.GetType().IsDefined(typeof(SelectionBaseAttribute), inherit: true)))
        {
            if (!(gameObject == EditorState.Active) && !(EditorState.Active == transform.gameObject))
            {
                return transform.gameObject;
            }
            return gameObject;
        }
        transform = transform.parent;
    }
    return gameObject;
}
    GameObject PickRest(PA at, bool touch, out float dist0) { var ray = RayAt(at); dist0 = float.PositiveInfinity; GameObject hit = null; float best = float.PositiveInfinity; { long top = long.MinValue; float near = float.PositiveInfinity; foreach (var sr in EditorState.All().Where(x => x.activeInHierarchy && !Out(x)).SelectMany(x => x.GetComponents<SpriteRenderer>())) { if (!sr.enabled || sr.sprite == null) continue; var t = sr.transform; if (!new Plane(t.forward, t.position).Raycast(ray, out var d) || !sr.localBounds.Contains(t.InverseTransformPoint(ray.GetPoint(d)) with { z = 0 })) continue; long k = sr.Key; if (k > top || k == top && d < near) { top = k; near = d; hit = sr.gameObject; best = d; } } foreach (var tm in EditorState.All().Where(x => x.activeInHierarchy && !Out(x)).Select(x => x.GetComponent<Star3D.Tilemaps.Tilemap>())) { if (tm == null || !new Plane(tm.transform.forward, tm.transform.position).Raycast(ray, out var d) || !tm.HasTile(tm.WorldToCell(ray.GetPoint(d)))) continue; long k = RenderPipeline.SortKey(tm.GetComponent<Star3D.Tilemaps.TilemapRenderer>()?.sortingLayerID ?? 0, tm.GetComponent<Star3D.Tilemaps.TilemapRenderer>()?.sortingOrder ?? 0); if (k > top || k == top && d < near) { top = k; near = d; hit = tm.gameObject; best = d; } } if (hit is not null && flat) { dist0 = best; return hit; } } foreach (var g in EditorState.All()) { if (!g.activeInHierarchy || Out(g)) continue; if (g.GetComponent<Renderer>() is { enabled: true } r && g.GetComponent<MeshFilter>() is { } f && f.sharedMesh != null && r.bounds.IntersectRay(ray, out _)) { var m = g.transform.worldToLocalMatrix; var o = m.MultiplyPoint3x4(ray.origin); var dir = m.MultiplyVector(ray.direction); if (f.sharedMesh.Raycast(new Ray { origin = o, direction = dir }, out var d) && d < best) { best = d; hit = g; } } else if (g.GetComponent<SkinnedMeshRenderer>() is { enabled: true, sharedMesh: not null } sk && sk.bounds.IntersectRay(ray, out _)) { var bk = new Mesh(); sk.BakeMesh(bk); var m = g.transform.worldToLocalMatrix; if (bk.Raycast(new Ray { origin = m.MultiplyPoint3x4(ray.origin), direction = m.MultiplyVector(ray.direction) }, out var d) && d < best) { best = d; hit = g; } } else if ((g.GetComponent<Light>() != null || g.GetComponent<Camera>() != null) && Screen(g.transform.position) is { } sp && Len(sp, at) < (touch ? 26 : 14)) { best = 0; hit = g; } } if (hit == null || best > 0) foreach (var br in EditorState.All().Where(x => x.activeInHierarchy && !x.editorHidden && !x.editorLocked).Select(x => x.GetComponent<Star3D.Animations.Rigging.BoneRenderer>())) if (br is { enabled: true, drawBones: true } && RigOps.At(this, br, at, touch ? 14 : 8) is { } bone) { best = 0; hit = bone; break; } dist0 = best; return hit; }
    // --- pointers
    readonly Dictionary<IPointer, PA> ptr = new(); PA start, lastMid; double lastGap; bool moved; Vector3 g0, gAxis; Quaternion gRot; float g1; Vector3 pStart; Quaternion qBasis; (Transform t, Vector3 p, Quaternion r, Vector3 s)[] orig; PA grabAt; MouseButton button; IPointer main; readonly Dictionary<IPointer, int> ids = new();
    Vector2 GamePos(PA p) { double k = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1; var (fx, fy, _, _) = Frame_(Math.Max(1, (int)(Bounds.Width * k)), Math.Max(1, (int)(Bounds.Height * k))); return new((float)(p.X * k) - fx, (float)((Bounds.Height - p.Y) * k) - fy); }
    /// Takes single-finger touches while it is set.
    readonly System.Collections.Concurrent.ConcurrentQueue<(Shader s, Action<string> done)> tries = new(); /// Compiles a shader in the drawing step and tells what is wrong with it, or null.
    public void Later(Action a) { jobs.Enqueue(a); Redraw(); } readonly System.Collections.Concurrent.ConcurrentQueue<Action> jobs = new(); /// Compiles a shader and reports.
    public void Try(Shader s, Action<string> done) { tries.Enqueue((s, done)); Redraw(); }
    public ISceneTool Tool2 { get => tool2; set { if (ReferenceEquals(tool2, value)) return; tool2 = value; Redraw(); } } ISceneTool tool2; bool tooling; /// The size of one screen pixel at a place.
    public float Unit(Vector3 p) => Size(p) / 92; public void Aim(Vector3 at, float far, float yw, float pt) { pivot = at; dist = far; yaw = yw; pitch = pt; Redraw(); }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
{
    base.OnPointerPressed(e);
    Focus();
    if (!Game && ptr.Count == 0 && Own_ && Flats?.Try(e) == true) return;
    Point position = e.GetPosition(this);
    bool flag = e.Pointer.Type != Avalonia.Input.PointerType.Mouse;
    e.Pointer.Capture(this);
    e.Handled = true;
    if (Game)
    {
        if (EditorState.Playing)
        {
            int i;
            for (i = 0; ids.ContainsValue(i); i++)
            {
            }
            ids[e.Pointer] = i;
            ptr[e.Pointer] = position;
            Input.FeedPointer(i, GamePos(position), TouchPhase.Began, flag, e.GetCurrentPoint(this).Properties.IsRightButtonPressed ? 1 : 0);
        }
        return;
    }
    ptr[e.Pointer] = position;
    if (ptr.Count == 1)
    {
        main = e.Pointer;
        start = position;
        moved = false;
        PointerPointProperties properties = e.GetCurrentPoint(this).Properties;
        button = (properties.IsRightButtonPressed ? MouseButton.Right : ((!properties.IsMiddleButtonPressed) ? MouseButton.Left : MouseButton.Middle));
        grab = -1;
        turnT = 0f;
        if (button == MouseButton.Left && Own_ && !EditorState.Playing && Scripted.Hands.Down(RayAt(position), Unit, flag ? 26 : 12))
        {
            hands = true;
            Redraw();
            return;
        }
        if (tool2 != null && button == MouseButton.Left && Own_ && !EditorState.Playing)
        {
            Ray r = RayAt(position);
            tooling = tool2.Down(r, Unit(pivot) * (float)(flag ? 26 : 10));
            if (tooling)
            {
                moved = true;
                Redraw();
                return;
            }
            if (tool2 is IShaper { Boxing: not false })
            {
                box = position;
                boxTo = position;
            }
        }
        grab = ((button == MouseButton.Left && Own_ && !box.HasValue) ? HandleAt(position, flag) : (-1));
        if (grab >= 0)
        {
            Grab(position);
        }
        Redraw();
    }
    else
    {
        if (hands)
        {
            hands = false;
            Scripted.Hands.Up();
        }
        if (tooling)
        {
            tooling = false;
            tool2?.Up(lost: true);
        }
        if (grab >= 0)
        {
            Release();
        }
        box = null;
        moved = true;
        Mid(out lastMid, out lastGap);
    }
} PA? box; PA boxTo;
    void Mid(out PA m, out double g) { var a = ptr.Values.Take(2).ToArray(); m = new((a[0].X + a[^1].X) / 2, (a[0].Y + a[^1].Y) / 2); g = Len(a[0], a[^1]); }
    protected override void OnPointerMoved(PointerEventArgs e)
{
    base.OnPointerMoved(e);
    if (!ptr.TryGetValue(e.Pointer, out var value))
    {
        return;
    }
    Point position = e.GetPosition(this);
    ptr[e.Pointer] = position;
    e.Handled = true;
    if (Game)
    {
        if (ids.TryGetValue(e.Pointer, out var value2))
        {
            Input.FeedPointer(value2, GamePos(position), TouchPhase.Moved, e.Pointer.Type != Avalonia.Input.PointerType.Mouse);
        }
        return;
    }
    double num = position.X - value.X;
    double num2 = position.Y - value.Y;
    if (ptr.Count >= 2)
    {
        Mid(out var m, out var g);
        Pan(m.X - lastMid.X, m.Y - lastMid.Y);
        if (lastGap > 10.0 && g > 10.0)
        {
            Zoom((float)(lastGap / g));
        }
        lastMid = m;
        lastGap = g;
        Redraw();
    }
    else if (hands)
    {
        Scripted.Hands.Move(RayAt(position));
        Redraw();
    }
    else if (tooling)
    {
        tool2?.Move(RayAt(position));
    }
    else if (box.HasValue)
    {
        boxTo = position;
        if (Len(position, start) > 6.0)
        {
            moved = true;
        }
        Redraw();
    }
    else if (moved || !(Len(position, start) < (double)((e.Pointer.Type == Avalonia.Input.PointerType.Mouse) ? 4 : 10)))
    {
        moved = true;
        if (grab >= 0)
        {
            Drag(position);
        }
        else if (((Tool == Tool.Hand || flat) && button == MouseButton.Left) || button == MouseButton.Middle)
        {
            Pan(num, num2);
        }
        else
        {
            yaw += (float)num * 0.3f;
            pitch = Mathf.Clamp(pitch + (float)num2 * 0.3f, -89f, 89f);
        }
        Redraw();
    }
}
    protected override void OnPointerReleased(PointerReleasedEventArgs e) { base.OnPointerReleased(e); Up(e.Pointer, e.GetPosition(this), false, e.KeyModifiers); e.Handled = true; } protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) { base.OnPointerCaptureLost(e); if (ptr.TryGetValue(e.Pointer, out var p)) Up(e.Pointer, p, true, default); }
    private void Up(IPointer q, Point p, bool lost, KeyModifiers mod)
{
    if (!ptr.Remove(q))
    {
        return;
    }
    if (ids.Remove(q, out var value))
    {
        Input.FeedPointer(value, GamePos(p), lost ? TouchPhase.Canceled : TouchPhase.Ended, q.Type != Avalonia.Input.PointerType.Mouse);
        return;
    }
    if (ptr.Count >= 2)
    {
        Mid(out lastMid, out lastGap);
    }
    if (ptr.Count > 0)
    {
        return;
    }
    if (hands)
    {
        hands = false;
        Scripted.Hands.Up();
        Redraw();
        return;
    }
    if (tooling)
    {
        tooling = false;
        tool2?.Up(lost);
        Redraw();
        return;
    }
    Point? point = box;
    if (point.HasValue)
    {
        Point valueOrDefault = point.GetValueOrDefault();
        box = null;
        if (moved && !lost && tool2 is IShaper shaper)
        {
            shaper.Box(new Avalonia.Rect(valueOrDefault, boxTo).Normalize(), mod.HasFlag(KeyModifiers.Control) || mod.HasFlag(KeyModifiers.Shift));
            Redraw();
            return;
        }
    }
    if (grab >= 0)
    {
        Release();
    }
    else if ((moved || lost || button != MouseButton.Left || !Own_ || !(tool2 is IShaper shaper2) || !shaper2.Tap(p, q.Type != Avalonia.Input.PointerType.Mouse, mod.HasFlag(KeyModifiers.Control) || mod.HasFlag(KeyModifiers.Shift))) && !moved && !lost && button == MouseButton.Left && Preview == null)
    {
        EditorState.Select(Owner(Pick(p, q.Type != Avalonia.Input.PointerType.Mouse)), mod.HasFlag(KeyModifiers.Control));
        Tapped?.Invoke();
    }
    Redraw();
}
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e) { base.OnPointerWheelChanged(e); e.Handled = true; if (Game) { Input.FeedScroll((float)e.Delta.Y); return; } Zoom(MathF.Pow(.88f, (float)e.Delta.Y)); Redraw(); } void Zoom(float f) => dist = Mathf.Clamp(dist * f, .05f, 5000); void Pan(double dx, double dy) { float k = dist * MathF.Tan(30 * Mathf.Deg2Rad) * 2 / (float)Math.Max(1, Bounds.Height); pivot += CamRot * new Vector3((float)-dx * k, (float)dy * k, 0); }
    /// The object under a finger, and the place on it. Empty ground is the floor, or the sheet in 2D.
    public GameObject Under(PA at) => flat ? PickRest(at, true, out _) : Pick(at, true);
    public Vector3 Spot(PA at) { var ray = RayAt(at); if (flat) { new Plane(Vector3.forward, Vector3.zero).Raycast(ray, out var z); var q = ray.GetPoint(z); return new(MathF.Round(q.x * 4) / 4, MathF.Round(q.y * 4) / 4, 0); } PickRest(at, false, out var d); if (float.IsFinite(d) && d > 0) return ray.GetPoint(d); return new Plane(Vector3.up, Vector3.zero).Raycast(ray, out var t) && t < 500 ? ray.GetPoint(t) : ray.GetPoint(Mathf.Max(2, dist)); }
    public void FocusOn() { var a = EditorState.Active; if (a == null) return; if (a.transform is RectTransform fr) { FrameRect(fr, fr.gameObject.GetComponent<Canvas>() != null ? 1.08f : 1.8f); return; } var rs = a.GetComponentsInChildren<Renderer>(); var b = new Bounds(a.transform.position, Vector3.one); if (rs.Length > 0) { b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); } pivot = b.center; dist = Mathf.Max(1, b.extents.magnitude * 3); Redraw(); } public Vector3 DropPoint { get { if (flat) return new(MathF.Round(pivot.x * 2) / 2, MathF.Round(pivot.y * 2) / 2, 0); var r = new Ray(CamPos, CamRot * Vector3.forward); return new Plane(Vector3.up, Vector3.zero).Raycast(r, out var t) && t < dist * 4 ? Round(r.GetPoint(t)) : Round(pivot); } } static Vector3 Round(Vector3 v) => new(MathF.Round(v.x * 2) / 2, MathF.Round(v.y * 2) / 2, MathF.Round(v.z * 2) / 2); public (Vector3 p, float y, float x, float d) Cam { get => (pivot, yaw, pitch, dist); set { (pivot, yaw, pitch, dist) = value; Redraw(); } }
    // --- dragging a handle
    /// The place on a ring, and how it is held: a ring seen from its face follows the finger around, one seen from its edge rolls with it, its near side moving with the finger.
    internal Vector3 OnRing(Vector3 p, Vector3 axis, float a) => p + Quaternion.FromToRotation(Vector3.up, axis) * new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * Size(p); Vector3 ringAt, ringV; bool edgeOn; float turned;
    void TurnGrab(PA at) { turned = 0; var see = Sight(pStart); bool hit = new Plane(gAxis, pStart).Raycast(RayAt(at), out var t); edgeOn = !hit || MathF.Abs(Vector3.Dot(gAxis, see)) < .3f; if (edgeOn) ringAt = pStart - Vector3.ProjectOnPlane(see, gAxis).normalized * Size(pStart); else ringV = RayAt(at).GetPoint(t) - pStart; }
    Vector3 Sight(Vector3 p) => flat || iso ? CamRot * Vector3.forward : (p - CamPos).normalized;
    /// The angle to turn by, in degrees around the axis of the ring.
    float TurnBy(PA at) { if (edgeOn) { float s = Size(pStart); var way = Vector3.Cross(gAxis, ringAt - pStart).normalized; if (Screen(ringAt - way * s * .1f) is not { } a || Screen(ringAt + way * s * .1f) is not { } b) return turned; double x = b.X - a.X, y = b.Y - a.Y, l = x * x + y * y; return turned = l < .01 ? turned : (float)(((at.X - grabAt.X) * x + (at.Y - grabAt.Y) * y) / l * .2 * Mathf.Rad2Deg); }
        var r = RayAt(at); if (!new Plane(gAxis, pStart).Raycast(r, out var t)) return turned; var v = r.GetPoint(t) - pStart; float now = MathF.Atan2(Vector3.Dot(gAxis, Vector3.Cross(ringV, v)), Vector3.Dot(ringV, v)) * Mathf.Rad2Deg; return turned += Mathf.DeltaAngle(turned, now); }
    private void Grab(Point at)
{
    if (grab >= 100)
    {
        RectGrab(at);
        return;
    }
    carried = default; Pose(out pStart, out qBasis);
    orig = ((tool2 is IShaper) ? Array.Empty<(Transform, Vector3, Quaternion, Vector3)>() : EditorState.TopSelection.Select((GameObject g) => (transform: g.transform, position: g.transform.position, rotation: g.transform.rotation, localScale: g.transform.localScale)).ToArray());
    grabAt = at;
    gAxis = ((grab < 3) ? (qBasis * Dir(grab)) : default(Vector3));
    if (!EditorState.Playing && Preview == null)
    {
        EditorState.Begin(L.T(Tool.ToString()));
    }
    Shaper?.Begin();
    if (Tool == Tool.Rotate)
    {
        TurnGrab(at);
    }
    else
    {
        g1 = Along(at);
    }
    if (grab == Free)
    {
        g0 = OnPlane(at);
    }
}
    float Along(PA at) { if (grab == Free) return 0; var r = RayAt(at); var w = r.origin - pStart; float b = Vector3.Dot(gAxis, r.direction), d = Vector3.Dot(gAxis, w), e = Vector3.Dot(r.direction, w), n = 1 - b * b; return n < 1E-4f ? 0 : (d - b * e) / n; } Vector3 OnPlane(PA at) { var r = RayAt(at); return new Plane(CamRot * Vector3.forward, pStart).Raycast(r, out var t) ? r.GetPoint(t) : pStart; } Vector3 carried; static float Step => EditorSnapSettings.move.x; float Sn(float v, float s) => Snap && s > 0 ? MathF.Round(v / s) * s : v;
    void Drag(PA at) { if (grab >= 100) { RectDrag(at); return; } switch (Tool) {
            case Tool.Move: { Vector3 d; if (grab == Free) { d = OnPlane(at) - g0; if (Snap) d = new(Sn(d.x, Step), Sn(d.y, Step), Sn(d.z, Step)); } else d = gAxis * Sn(Along(at) - g1, Step); if (Snap && EditorSnapSettings.gridSnapEnabled && !Local) { var to = pStart + d; var way = grab == Free ? Vector3.one : Dir(grab); for (int i = 0; i < 3; i++) if (way[i] != 0) d[i] += Sn(to[i], Step) - to[i]; } carried = d; foreach (var o in orig) o.t.position = o.p + d; Shaper?.Apply(d, Quaternion.identity, Vector3.one); break; }
            case Tool.Rotate: { var q = Quaternion.AngleAxis(Sn(TurnBy(at), EditorSnapSettings.rotate), gAxis); foreach (var o in orig) { o.t.position = pStart + q * (o.p - pStart); o.t.rotation = q * o.r; } Shaper?.Apply(default, q, Vector3.one); break; }
            case Tool.Scale: { float s = Size(pStart), f = grab == Free ? 1 + (float)((at.X - grabAt.X) - (at.Y - grabAt.Y)) / 150 : 1 + (Along(at) - g1) / s; f = Sn(f, EditorSnapSettings.scale); foreach (var o in orig) { var v = o.s; if (grab == Free) v *= f; else v[grab] *= f; o.t.localScale = v; if (Center) { var w = o.p - pStart; o.t.position = pStart + (grab == Free ? w * f : w + gAxis * (Vector3.Dot(w, gAxis) * (f - 1))); } } var sv = Vector3.one; if (grab == Free) sv *= f; else sv[grab] = f; Shaper?.Apply(default, Quaternion.identity, sv); break; } } EditorState.Touch(); }
    IShaper Shaper => tool2 as IShaper; void BoxMark() { if (box is not { } b || Len(b, boxTo) < 4) return; var c = new[] { b, new PA(boxTo.X, b.Y), boxTo, new PA(b.X, boxTo.Y) }.Select(x => { var r = RayAt(x); return r.origin + r.direction.normalized * (dist * .02f + .02f); }).ToArray(); Gizmos.onTop = true; Gizmos.color = Color.white; for (int i = 0; i < 4; i++) Gizmos.DrawLine(c[i], c[(i + 1) % 4]); Gizmos.onTop = false; }
    private void Release()
{
    grab = -1;
    Shaper?.Finish();
    orig = null;
    rects = null;
    guides.Clear();
    if (Preview == null)
    {
        if (!EditorState.Playing)
        {
            EditorState.End();
        }
        EditorState.RaiseSelection();
    }
}
}
