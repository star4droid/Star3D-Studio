using Avalonia; using Avalonia.Controls; using Avalonia.Input; using Avalonia.Interactivity; using Avalonia.Layout; using Avalonia.Media; using Avalonia.Platform.Storage; using Avalonia.Threading; using Avalonia.VisualTree; using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json.Nodes; using System.Text.RegularExpressions; using Avalonia.Media.Imaging; using Star3D.Audio; using Star3D.InputSystem; using Star3D.Rendering; using Star3D.Timeline; using System.Collections.Concurrent; using Avalonia.Input.Platform; using Star3D.Scripting; using Star3D.AI; using Star3D.Cinema; using Star3D.Playables; using Star3D.Rendering.Universal; using Star3D.Splines; using System.IO.Compression; using System.Runtime.InteropServices; using System.Threading.Tasks; using Star3D.U2D; using Star3D.U2D.IK; using Star3D.UIElements; using Star3D.Video; using TMPro;
namespace Star3D.Editor; using Grid = Avalonia.Controls.Grid;
using Rect = Avalonia.Rect;
static class Ops {
    public static GameObject New(string name, Transform parent, Main m, Action<GameObject> setup = null) { GameObject g = null; EditorState.Do(L.T("Create"), () => { g = new GameObject(Unique(name, parent)); if (parent != null) g.transform.SetParent(parent, false); else g.transform.position = m.View.DropPoint; setup?.Invoke(g); EditorState.Select(g); }); return g; } internal static string Unique(string n, Transform p) { var have = (p != null ? p.Cast<Transform>().Select(t => t.name) : EditorState.Scene.GetRootGameObjects().Select(g => g.name)).ToHashSet(); if (!have.Contains(n)) return n; for (int i = 1; ; i++) if (!have.Contains($"{n} ({i})")) return $"{n} ({i})"; }
    public static MenuItem2[] CreateMenu(Main m, Transform parent)
{
    if (EditorState.Scene == null) return []; // the project is still being opened
    List<MenuItem2> list = new List<MenuItem2>();
    list.Add(new MenuItem2(L.T((parent == null) ? "Create empty" : "Create empty child"), () =>
    {
        New("GameObject", parent, m);
    }, "square-dashed"));
    list.Add(new MenuItem2(L.T("3D object"), null, "cuboid", Checked: false, Off: false, Danger: false, new MenuItem2[6]
    {
        P(PrimitiveType.Cube, "cuboid"),
        P(PrimitiveType.Sphere, "circle"),
        P(PrimitiveType.Capsule, "pill"),
        P(PrimitiveType.Cylinder, "cylinder"),
        P(PrimitiveType.Plane, "square"),
        P(PrimitiveType.Quad, "square-dashed")
    }));
    list.Add(new MenuItem2(L.T("Ragdoll"), () =>
    {
        RagdollSheet.Open(m);
    }, "person-standing"));
    list.Add(new MenuItem2(L.T("Editable shape"), null, "cuboid", Checked: false, Off: false, Danger: false, ModelOps.Menu(m, parent)));
    list.Add(new MenuItem2(L.T("Terrain"), () =>
    {
        LandOps.Create(m);
    }, "mountain"));
    list.Add(new MenuItem2(L.T("2D object"), null, "image", Checked: false, Off: false, Danger: false, new MenuItem2[6]
    {
        new MenuItem2(L.T("Sprite"), () =>
        {
            New("Sprite", parent, m, (GameObject g) =>
            {
                g.AddComponent<SpriteRenderer>();
            });
        }, "image"),
        new MenuItem2(L.T("Tilemap"), () =>
        {
            TilePanel.AddMap(m);
            m.Show("Tiles");
        }, "layout-grid"),
        new MenuItem2(L.T("2D IK"), null, "bone", Checked: false, Off: false, Danger: false, new MenuItem2[3]
        {
            Ik<LimbSolver2D>("Arm or leg (two bones)"),
            Ik<CCDSolver2D>("Tail (CCD)"),
            Ik<FabrikSolver2D>("Long chain (FABRIK)")
        }),
        new MenuItem2(L.T("Sprite shape"), () =>
        {
            string f = Project.Current.CreateFile("Assets", "New Sprite Shape", ".asset", new JsonObject
            {
                ["type"] = Types.NameOf(typeof(SpriteShape)),
                ["data"] = Json.Block(ScriptableObject.CreateInstance<SpriteShape>(), SceneFile.AssetRef)
            }.ToJsonString(Json.Pretty));
            New("Sprite Shape", parent, m, (GameObject g) =>
            {
                SpriteShapeController spriteShapeController = g.AddComponent<SpriteShapeController>();
                if (g.GetComponent<SpriteShapeRenderer>() == null)
                {
                    g.AddComponent<SpriteShapeRenderer>();
                }
                spriteShapeController.spriteShape = Assets.Get(Project.Current.GuidOf(f)) as SpriteShape;
            });
        }, "spline"),
        new MenuItem2(L.T("Sprite mask"), () =>
        {
            New("Sprite Mask", parent, m, (GameObject g) =>
            {
                g.AddComponent<SpriteMask>();
            });
        }, "scissors"),
        new MenuItem2(L.T("Sorting group"), () =>
        {
            New("Sorting Group", parent, m, (GameObject g) =>
            {
                g.AddComponent<SortingGroup>();
            });
        }, "layers")
    }));
    list.Add(new MenuItem2(L.T("UI"), null, "frame", Checked: false, Off: false, Danger: false, UiOps.Menu(m, parent)));
    string text = L.T("Effects");
    List<MenuItem2> list2 = new List<MenuItem2>();
    list2.Add(new MenuItem2(L.T("Particles"), () =>
    {
        New("Particle System", parent, m, (GameObject g) =>
        {
            g.transform.eulerAngles = new Vector3(-90f, 0f, 0f);
            g.AddComponent<ParticleSystem>();
        });
    }, "sparkles"));
    list2.Add(new MenuItem2(L.T("Line"), () =>
    {
        New("Line", parent, m, (GameObject g) =>
        {
            LineRenderer lineRenderer = g.AddComponent<LineRenderer>();
            lineRenderer.useWorldSpace = false;
            int num = 2;
            List<Vector3> list3 = new List<Vector3>(num);
            CollectionsMarshal.SetCount(list3, num);
            Span<Vector3> span = CollectionsMarshal.AsSpan(list3);
            span[0] = Vector3.zero;
            span[1] = new Vector3(2f, 0f, 0f);
            lineRenderer.positions = list3;
        });
    }, "spline"));
    list2.Add(new MenuItem2(L.T("Trail"), () =>
    {
        New("Trail", parent, m, (GameObject g) =>
        {
            g.AddComponent<TrailRenderer>();
        });
    }, "spline"));
    list2.AddRange(EffectOps.Menu(m, parent));
    list.Add(new MenuItem2(text, null, "sparkles", Checked: false, Off: false, Danger: false, list2.ToArray()));
    list.Add(new MenuItem2(L.T("Video player"), () =>
    {
        New("Video Player", parent, m, (GameObject g) =>
        {
            Camera main = Camera.main;
            if ((object)main == null || !main.orthographic)
            {
                m.View.Flat = false;
            }
            GameObject.Primitive(g, PrimitiveType.Quad);
            g.transform.localScale = new Vector3(3.2f, 1.8f, 1f);
            if (parent == null)
            {
                g.transform.position += Vector3.up;
            }
            g.GetComponent<MeshRenderer>().sharedMaterial = null;
            g.AddComponent<VideoPlayer>();
        });
    }, "clapperboard"));
    list.Add(new MenuItem2(L.T("Cameras"), null, "video", Checked: false, Off: false, Danger: false, CameraOps.Menu(m, parent, (string n, Action<GameObject> a) =>
    {
        New(n, parent, m, a);
    })));
    list.Add(new MenuItem2(L.T("Splines"), null, "spline", Checked: false, Off: false, Danger: false, CameraOps.Splines(m, parent, (string n, Action<GameObject> a) =>
    {
        New(n, parent, m, a);
    })));
    list.Add(new MenuItem2(L.T("Navigation"), null, "map", Checked: false, Off: false, Danger: false, new MenuItem2[5]
    {
        new MenuItem2(L.T("Walkable surface"), () =>
        {
            New("NavMesh Surface", parent, m, (GameObject g) =>
            {
                g.AddComponent<NavMeshSurface>();
            });
        }, "map"),
        new MenuItem2(L.T("Agent"), () =>
        {
            New("Agent", parent, m, (GameObject g) =>
            {
                GameObject.Primitive(g, PrimitiveType.Capsule);
                g.GetComponent<Collider>();
                if (parent == null)
                {
                    g.transform.position += Vector3.up;
                }
                g.AddComponent<NavMeshAgent>();
            });
        }, "footprints"),
        new MenuItem2(L.T("Obstacle"), () =>
        {
            New("Obstacle", parent, m, (GameObject g) =>
            {
                GameObject.Primitive(g, PrimitiveType.Cube);
                if (parent == null)
                {
                    g.transform.position += Vector3.up * 0.5f;
                }
                g.AddComponent<NavMeshObstacle>().carving = true;
            });
        }, "octagon-minus"),
        new MenuItem2(L.T("Link"), () =>
        {
            New("Link", parent, m, (GameObject g) =>
            {
                g.AddComponent<NavMeshLink>();
            });
        }, "waypoints"),
        new MenuItem2(L.T("Area volume"), () =>
        {
            New("Area Volume", parent, m, (GameObject g) =>
            {
                g.AddComponent<NavMeshModifierVolume>();
            });
        }, "layers")
    }));
    list.Add(new MenuItem2(L.T("2D light"), null, "lightbulb", Checked: false, Off: false, Danger: false, new MenuItem2[5]
    {
        Lamp2(Light2D.LightType.Global, "Light over everything"),
        Lamp2(Light2D.LightType.Point, "Spot light 2D"),
        Lamp2(Light2D.LightType.Freeform, "Freeform light"),
        Lamp2(Light2D.LightType.Parametric, "Many-sided light"),
        Lamp2(Light2D.LightType.Sprite, "Light shaped like a sprite")
    }));
    list.Add(new MenuItem2(L.T("Text in the world"), () =>
    {
        New("Text", parent, m, (GameObject g) =>
        {
            TextMeshPro textMeshPro = g.AddComponent<TextMeshPro>();
            textMeshPro.text = "Text";
            textMeshPro.fontSize = 10f;
            textMeshPro.alignment = TextAlignmentOptions.Center;
        });
    }, "type"));
    list.Add(new MenuItem2(L.T("Interface document"), () =>
    {
        New("UIDocument", parent, m, (GameObject g) =>
        {
            g.AddComponent<UIDocument>();
        });
    }, "app-window"));
    list.Add(new MenuItem2(L.T("Wind zone"), () =>
    {
        New("Wind Zone", parent, m, (GameObject g) =>
        {
            g.AddComponent<WindZone>();
        });
    }, "wind"));
    list.Add(new MenuItem2(L.T("Audio"), null, "volume-2", Checked: false, Off: false, Danger: false, new MenuItem2[2]
    {
        new MenuItem2(L.T("Audio source"), () =>
        {
            New("Audio Source", parent, m, (GameObject g) =>
            {
                g.AddComponent<AudioSource>();
            });
        }, "volume-2"),
        new MenuItem2(L.T("Reverb zone"), () =>
        {
            New("Audio Reverb Zone", parent, m, (GameObject g) =>
            {
                g.AddComponent<AudioReverbZone>();
            });
        }, "audio-lines")
    }));
    list.Add(new MenuItem2(L.T("Light"), null, "lightbulb", Checked: false, Off: false, Danger: false, new MenuItem2[4]
    {
        Lt(LightType.Directional, "Directional light"),
        Lt(LightType.Point, "Point light"),
        Lt(LightType.Spot, "Spot light"),
        Lt(LightType.Rectangle, "Area light")
    }));
    list.Add(new MenuItem2(L.T("Camera"), () =>
    {
        New("Camera", parent, m, (GameObject g) =>
        {
            g.AddComponent<Camera>();
            if (Camera.main == null)
            {
                g.tag = "MainCamera";
            }
        });
    }, "video"));
    list.Add(new MenuItem2(L.T("Effects volume"), () =>
    {
        string f = ProjectPanel.NewProfile(Project.Current, "Assets");
        New("Effects volume", parent, m, (GameObject g) =>
        {
            g.AddComponent<Volume>().sharedProfile = Assets.Get(Project.Current.GuidOf(f)) as VolumeProfile;
        });
    }, "sparkles"));
    list.Add(new MenuItem2(L.T("Light probes"), () =>
    {
        New("Light Probes", parent, m, (GameObject g) =>
        {
            g.AddComponent<LightProbeGroup>();
        });
    }, "lightbulb"));
    list.Add(new MenuItem2(L.T("Reflection probe"), () =>
    {
        New("Reflection probe", parent, m, (GameObject g) =>
        {
            g.AddComponent<ReflectionProbe>();
            if (parent == null)
            {
                g.transform.position += Vector3.up;
            }
        });
    }, "globe"));
    list.AddRange(Scripted.Menus("GameObject/"));
    return list.ToArray();
    static MenuItem2 Ik<T>(string n) where T : Solver2D
    {
        return new MenuItem2(L.T(n), () =>
        {
            Transform bone = EditorState.Active?.transform;
            if (bone == null || bone.parent == null)
            {
                Ui.Toast(L.T("Choose the last bone of the chain first"));
            }
            else
            {
                EditorState.Do(L.T("2D IK"), () =>
                {
                    Transform transform = bone;
                    while (transform.parent != null)
                    {
                        transform = transform.parent;
                    }
                    IKManager2D iKManager2D = transform.GetComponent<IKManager2D>() ?? transform.gameObject.AddComponent<IKManager2D>();
                    GameObject gameObject = new GameObject(bone.name + " IK");
                    gameObject.transform.SetParent(transform, worldPositionStays: false);
                    GameObject gameObject2 = new GameObject(bone.name + " Target");
                    gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
                    gameObject2.transform.position = bone.position;
                    gameObject2.transform.rotation = bone.rotation;
                    T val = gameObject.AddComponent<T>();
                    val.effector = bone;
                    val.target = gameObject2.transform;
                    iKManager2D.AddSolver(val);
                    EditorState.Select(gameObject2);
                });
            }
        }, "bone");
    }
    MenuItem2 Lamp2(Light2D.LightType t, string n)
    {
        return new MenuItem2(L.T(n), () =>
        {
            New((t == Light2D.LightType.Global) ? "Global Light 2D" : "Light 2D", parent, m, (GameObject g) =>
            {
                Light2D light2D = g.AddComponent<Light2D>();
                light2D.lightType = t;
                if (t == Light2D.LightType.Global)
                {
                    light2D.intensity = 0.3f;
                }
            });
        }, "lightbulb");
    }
    MenuItem2 Lt(LightType t, string n)
    {
        return new MenuItem2(L.T(n), () =>
        {
            New(n, parent, m, (GameObject g) =>
            {
                Light light = g.AddComponent<Light>();
                light.type = t;
                light.intensity = ((t == LightType.Directional) ? 1 : 5);
                if (t == LightType.Directional)
                {
                    light.shadows = LightShadows.Soft;
                    g.transform.eulerAngles = new Vector3(50f, -30f, 0f);
                }
                else if (parent == null)
                {
                    g.transform.position += Vector3.up * 2f;
                }
                if (t == LightType.Spot || t == LightType.Rectangle)
                {
                    g.transform.eulerAngles = new Vector3(90f, 0f, 0f);
                }
            });
        }, "lightbulb");
    }
    MenuItem2 P(PrimitiveType t, string icon)
    {
        return new MenuItem2(L.T(t.ToString()), () =>
        {
            New(t.ToString(), parent, m, (GameObject g) =>
            {
                GameObject.Primitive(g, t);
                if (parent == null)
                {
                    Transform transform;
                    Vector3 position = (transform = g.transform).position;
                    float y;
                    switch (t)
                    {
                    case PrimitiveType.Capsule:
                    case PrimitiveType.Cylinder:
                        y = 1f;
                        break;
                    case PrimitiveType.Plane:
                        y = 0f;
                        break;
                    default:
                        y = 0.5f;
                        break;
                    }
                    transform.position = position + new Vector3(0f, y, 0f);
                }
            });
        }, icon);
    }
}
    static string[] clip; public static void Delete() { var s = EditorState.TopSelection; if (s.Length == 0) return; EditorState.Do(L.T("Delete"), () => { foreach (var g in s) Object.DestroyImmediate(g); EditorState.Select(null); }); } public static void Duplicate() { var s = EditorState.TopSelection; if (s.Length == 0) return; EditorState.Do(L.T("Duplicate"), () => { var made = s.Select(g => Clone(g)).ToArray(); EditorState.Select(null); foreach (var g in made) EditorState.Select(g, true); }); } static GameObject Clone(GameObject g) { var c = Object.Instantiate(g); if (g.transform.parent == null && g.owner != null && c.scene != g.scene) SceneManager.MoveGameObjectToScene(c, g.scene); c.name = Unique(System.Text.RegularExpressions.Regex.Replace(g.name, @" \(\d+\)$", ""), g.transform.parent); c.transform.SetParent(g.transform.parent, false); if (c.transform is not RectTransform) c.transform.localPosition = g.transform.localPosition; c.transform.localEulerAngles = g.transform.localEulerAngles; c.transform.localScale = g.transform.localScale; c.transform.SetSiblingIndex(g.transform.GetSiblingIndex() + 1); if (g.prefabGuid != null) c.prefabGuid = g.prefabGuid; return c; }
    public static void Copy() { clip = EditorState.TopSelection.Select(SceneFile.WritePrefab).ToArray(); } public static bool CanPaste => clip is { Length: > 0 }; public static void Paste(Transform parent) { if (!CanPaste) return; EditorState.Do(L.T("Paste"), () => { EditorState.Select(null); foreach (var j in clip) { var p = new PrefabAsset { json = j, guid = "clipboard" }; var g = Object.Instantiate(p.Root); g.name = p.Root.name; g.prefabGuid = null; foreach (var t in g.GetComponentsInChildren<Transform>(true)) { t.gameObject.prefabId = 0; foreach (var c in t.gameObject.GetComponents<Component>()) c.prefabId = 0; } if (parent != null) g.transform.SetParent(parent, false); EditorState.Select(g, true); } }); }
    public static async void Export(Visual v, string dir) { var top = TopLevel.GetTopLevel(v); if (top == null) return; var n = Path.GetFileName(dir); try { var f = await top.StorageProvider.SaveFilePickerAsync(new() { SuggestedFileName = n + ".zip", DefaultExtension = "zip" }); if (f == null) return; await using var o = await f.OpenWriteAsync(); await Task.Run(() => Pack(o, dir)); Ui.Toast(L.T("Saved")); } catch (Exception e) { Ui.Toast(e.Message); } }
    internal static void Pack(Stream o, string dir) { var n = Path.GetFileName(dir); using var z = new System.IO.Compression.ZipArchive(o, System.IO.Compression.ZipArchiveMode.Create, true); foreach (var x in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories)) { var r = Path.GetRelativePath(dir, x).Replace('\\', '/'); if (r.StartsWith("Trash/") || r.StartsWith("Library/") || r.StartsWith("Temp/")) continue; using var e = z.CreateEntry(n + "/" + r).Open(); using var i = File.OpenRead(x); i.CopyTo(e); } }
    /// Puts a shared project among the projects, under a free name, and gives its folder. A file that isn't a project changes nothing.
    internal static string Unpack(Stream zip, string name) {
        System.IO.Compression.ZipArchive z; try { z = new(zip, System.IO.Compression.ZipArchiveMode.Read, true); } catch (InvalidDataException) { throw new InvalidDataException(L.T("This file isn't a Star3D Studio project")); } using var _ = z;
        var mark = z.Entries.Where(e => e.FullName.Replace('\\', '/').Split('/')[^1] == "ProjectSettings.json").OrderBy(e => e.FullName.Length).FirstOrDefault() ?? throw new InvalidDataException(L.T("This file isn't a Star3D Studio project"));
        var top = mark.FullName.Replace('\\', '/')[..^"ProjectSettings.json".Length]; var n = string.Concat((top != "" ? top.TrimEnd('/').Split('/')[^1] : name).Split(Path.GetInvalidFileNameChars())).Trim().TrimStart('.'); if (n == "") n = "Game"; var root = Path.Combine(App.ProjectsDir, n); for (int i = 2; Directory.Exists(root); i++) root = Path.Combine(App.ProjectsDir, n + " " + i);
        var work = Path.Combine(App.ProjectsDir, ".new-" + Guid.NewGuid().ToString("N")); try { var home = Path.GetFullPath(work) + Path.DirectorySeparatorChar;
            foreach (var e in z.Entries) { var f = e.FullName.Replace('\\', '/'); if (!f.StartsWith(top) || f.EndsWith('/')) continue; var to = Path.GetFullPath(Path.Combine(work, f[top.Length..])); if (!to.StartsWith(home)) continue; Directory.CreateDirectory(Path.GetDirectoryName(to)); using var i = e.Open(); using var o = File.Create(to); i.CopyTo(o); }
            var ps = Path.Combine(work, "ProjectSettings.json"); if (System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(ps)) is not System.Text.Json.Nodes.JsonObject j) throw new InvalidDataException(L.T("This file isn't a Star3D Studio project")); if (Path.GetFileName(root) != n) { j["name"] = Path.GetFileName(root); Project.Write(ps, j.ToJsonString(Json.Pretty)); } Directory.Move(work, root); return root; }
        catch { try { if (Directory.Exists(work)) Directory.Delete(work, true); } catch (IOException) { } throw; } }
    public static async void OpenShared(Visual v, Action<string> done, Action<string> unity) { try { var fs = await TopLevel.GetTopLevel(v).StorageProvider.OpenFilePickerAsync(new()); if (fs.Count == 0) return; Ui.Toast(L.T("Opening the project…")); if (UnityBring.Named(fs[0].Name)) { unity(await UnityBring.Keep(fs[0])); return; } var tmp = Path.Combine(App.StateDir, "shared.zip"); try { await using (var s = await fs[0].OpenReadAsync()) await using (var o = File.Create(tmp)) await s.CopyToAsync(o); var nm = Path.GetFileNameWithoutExtension(fs[0].Name); if (await Task.Run(() => UnityFiles.UnityImporter.Zipped(tmp))) { var keep = Path.Combine(UnityBring.Temp, string.Concat(nm.Split(Path.GetInvalidFileNameChars())) + ".zip"); File.Move(tmp, keep, true); unity(keep); return; } done(await Task.Run(() => { using var i = File.OpenRead(tmp); return Unpack(i, nm); })); } finally { File.Delete(tmp); } } catch (Exception e) { Ui.Toast(e.Message); } }
}
sealed class HierarchyPanel : UserControl {
    double step = 16, laid; /// Shows the selected object again after the panel was moved or resized.
    void Seen() { if (Math.Abs(Bounds.Width - laid) > 1) Fill(); if (list.ItemsSource is List<Row> l && EditorState.Active is { } a && l.FindIndex(r => r.G == a) is >= 0 and var at) list.ScrollIntoView(at); }
    sealed record Row(GameObject G, int Depth, bool Kids, bool Open, Scene S = null); readonly HashSet<string> shut = new(); readonly Main main; readonly ListBox list; readonly HashSet<long> closed = new(); readonly TextBox find; readonly Panel body = new(); readonly Border mark = new() { Background = C.Accent, Height = 3, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Top, IsVisible = false }; bool queued;
    public void Expand(GameObject g, bool on) { if (g == null) return; if (on) for (var t = g.transform; t != null; t = t.parent) closed.Remove(t.gameObject.fileId); else { if (g.fileId == 0) return; closed.Add(g.fileId); } Later(); } public bool Expanded(GameObject g) => g != null && !closed.Contains(g.fileId);
    public HierarchyPanel(Main m) { main = m; find = Ui.Input("", hint: L.T("Search")); find.TextChanged += (_, _) => Fill(); Btn add = null; add = new Btn("plus", null, () => Ui.Menu(add, Ops.CreateMenu(main, null).Concat(new MenuItem2[] { null, new(L.T("Paste"), () => Ops.Paste(null), "clipboard-paste", Off: !Ops.CanPaste) }).ToArray(), L.T("Create")), tip: L.T("Create")); var top = new Grid { ColumnDefinitions = new("*,Auto"), Margin = new(8, 6, 4, 4) }; top.Children.Add(find); Grid.SetColumn(add, 1); top.Children.Add(add); list = Picker.Virtual<Row>(Make); body.Children.Add(list); body.Children.Add(mark); var g = new Grid { RowDefinitions = new("Auto,Auto,*") }; g.Children.Add(top); Grid.SetRow(chosen, 1); g.Children.Add(chosen); Grid.SetRow(body, 2); g.Children.Add(body); body.Background = C.Clear; Carry.On(body, Carry.Row(null, m, null)); Content = g; EditorState.SelectionChanged += Count; EditorState.HierarchyChanged += Later; EditorState.SelectionChanged += Later; list.SizeChanged += (_, _) => Dispatcher.UIThread.Post(Seen, DispatcherPriority.Background); AttachedToVisualTree += (_, _) => Dispatcher.UIThread.Post(Seen, DispatcherPriority.Background); Fill(); }
    public void Again() => Later(); void Later() { if (queued) return; queued = true; Dispatcher.UIThread.Post(() => { queued = false; Fill(); }); }
    void Fill() { var rows = new List<Row>(); var q = find.Text ?? ""; void Go(GameObject g, int d) { if (g.hideSaved) return; bool kids = g.transform.Cast<Transform>().Any(k => !k.gameObject.hideSaved), open = kids && !closed.Contains(g.fileId); if (q == "") { rows.Add(new(g, d, kids, open)); if (open) foreach (Transform t in g.transform) Go(t.gameObject, d + 1); } else { if (g.name.Contains(q, StringComparison.OrdinalIgnoreCase)) rows.Add(new(g, 0, false, false)); foreach (Transform t in g.transform) Go(t.gameObject, 0); } } bool heads = EditorState.PrefabPath == null; for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); bool full = s.rootCount > 0, here = !shut.Contains(s.key ?? s.name) || q != ""; if (heads) rows.Add(new(null, 0, full, here, s)); if (here || !heads) foreach (var g in s.GetRootGameObjects()) Go(g, 0); } int deep = rows.Count == 0 ? 0 : rows.Max(r => r.Depth); step = Math.Min(16, Math.Max(120, Bounds.Width) * .3 / Math.Max(1, deep)); laid = Bounds.Width; list.ItemsSource = rows; int at = EditorState.Active is { } a ? rows.FindIndex(r => r.G == a) : -1; if (at >= 0 && list.ContainerFromIndex(at) == null) list.ScrollIntoView(at); bool bare = rows.All(r => r.G == null && !(r.Kids && !r.Open)); if (bare && body.Children.Count == 2) body.Children.Add(Ui.Empty("list-tree", L.T(q == "" ? "The scene is empty" : "Nothing found"))); else if (!bare && body.Children.Count == 3) body.Children.RemoveAt(2); }
    /// The line of a scene: its name, whether it is the active one and whether it has something to save.
    Control Head(Row r) { var s = r.S; bool on = s == SceneManager.GetActiveScene(), alone = SceneManager.sceneCount < 2; var key = s.key ?? s.name; var g = new Grid { ColumnDefinitions = new("Auto,Auto,*,Auto"), MinHeight = 44, Background = C.Raised }; g.Children.Add(r.Kids ? new Btn(r.Open ? "chevron-down" : "chevron-right", null, () => { if (!shut.Remove(key)) shut.Add(key); Fill(); }, tip: L.T(r.Open ? "Close" : "Open")) : new Border { Width = 48 }); var i = new Icon("clapperboard", 18, on ? C.Accent : C.Dim) { Margin = new(2, 0, 8, 0) }; Grid.SetColumn(i, 1); g.Children.Add(i); bool save = s.isDirty && !EditorState.Playing; var t = Ui.Text((s.path == null && !EditorState.Playing ? L.T("Untitled") : s.name) + (save ? " *" : ""), 14.5, on || alone ? C.Text : C.Dim, wrap: false); if (on) t.FontWeight = Avalonia.Media.FontWeight.SemiBold; t.TextTrimming = TextTrimming.CharacterEllipsis; Grid.SetColumn(t, 2); g.Children.Add(t);
        Btn more = null; more = new Btn("ellipsis-vertical", null, () => SceneMenu(s, more), tip: L.T("Options") + ": " + s.name) { MinWidth = 48 }; more.Glyph.Brush = C.Dim; Grid.SetColumn(more, 3); g.Children.Add(more); var b = new Btn(null, null, () => { if (!on) EditorState.Activate(s); }, tip: L.T("Scene") + ": " + s.name) { Child = g, HorizontalAlignment = HorizontalAlignment.Stretch, Quiet = true, CornerRadius = new(0) }; b.Held += () => SceneMenu(s, more); Carry.On(b, new() { Can = (w, p) => w is GameObject[] ? L.T("Move to the scene") + ": " + s.name : null, Drop = (w, p) => { var l = (GameObject[])w; EditorState.Do(L.T("Move to the scene"), () => EditorState.MoveTo(s, l)); } }); return b; }
    void SceneMenu(Scene s, Control from) { bool run = EditorState.Playing, one = SceneManager.sceneCount < 2, on = s == SceneManager.GetActiveScene(); var sel = EditorState.TopSelection; void Close() { EditorState.CloseBeside(s); main.Refresh(); }
        Ui.Menu(from, [new(L.T("Create"), null, "plus", Sub: Ops.CreateMenu(main, null).Select(x => x).ToArray(), Off: !on), new(L.T("Set as the active scene"), () => EditorState.Activate(s), "crosshair", Off: on), new(L.T("Move the chosen objects here"), () => EditorState.Do(L.T("Move to the scene"), () => EditorState.MoveTo(s, sel)), "indent-increase", Off: one || sel.Length == 0 || sel.All(x => x.scene == s && x.transform.parent == null)), null,
            new(L.T("Save the scene"), async () => { if (s.path == null) { EditorState.Activate(s); await main.SaveAs(); } else if (EditorState.Save(s)) Ui.Toast(L.T("Saved")); main.Refresh(); }, "save", Off: run || !s.isDirty), new(L.T("Save as"), async () => { EditorState.Activate(s); await main.SaveAs(); }, "save", Off: run), new(L.T("Discard changes"), () => EditorState.Discard(s), "undo-2", Off: run || s.path == null || !s.isDirty), null,
            new(L.T("Open another scene beside it"), () => Picker.List(L.T("Open another scene beside it"), Project.Current.AllFiles.Where(f => f.EndsWith(".scene") && SceneManager.GetSceneByPath(f) == null).Select(f => (Path.GetFileNameWithoutExtension(f), f, "clapperboard", (Action)(() => EditorState.OpenBeside(f)))).ToList()), "folder-open", Off: run), new(L.T("New scene beside it"), () => EditorState.NewBeside(true), "clapperboard", Off: run), new(L.T("Show the file"), () => { EditorState.SelectFile(s.path); main.Show("Inspector"); }, "file", Off: s.path == null),
            new(L.T("Remove the scene from the open ones"), async () => { if (s.isDirty) { var q = await Main.AskSave(); if (q == null) return; if (q == true) { if (s.path == null) { EditorState.Activate(s); if (!await main.SaveAs()) return; } else if (!EditorState.Save(s)) return; } } Close(); }, "x", Off: run || one)], s.name); }
    private Control Make(Row r)
{
    if (r.S != null) return Head(r);
    GameObject g = r.G;
    Avalonia.Controls.Grid grid = new Avalonia.Controls.Grid
    {
        ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*,Auto,Auto"),
        MinHeight = 48.0
    };
    double num = (double)r.Depth * step;
    if (r.Kids)
    {
        Btn item = new Btn(r.Open ? "chevron-down" : "chevron-right", null, () =>
        {
            if (!closed.Remove(g.fileId))
            {
                if (g.fileId == 0L)
                {
                    g.fileId = System.Random.Shared.NextInt64(1L, 1125899906842624L);
                }
                closed.Add(g.fileId);
            }
            Fill();
        }, primary: false, danger: false, L.T(r.Open ? "Close" : "Open"))
        {
            Margin = new Thickness(num, 0.0, 0.0, 0.0)
        };
        grid.Children.Add(item);
    }
    else
    {
        grid.Children.Add(new Border
        {
            Width = 48.0 + num
        });
    }
    bool flag = g.prefabGuid != null;
    bool activeInHierarchy = g.activeInHierarchy;
    Icon icon = new Icon(flag ? "package" : ((g.GetComponent<Camera>() != null) ? "video" : ((g.GetComponent<Light>() != null || g.GetComponent<Light2D>() != null) ? "lightbulb" : ((g.GetComponent<PlayableDirector>() != null) ? "clapperboard" : ((g.GetComponent<SplineContainer>() != null) ? "spline" : ((g.GetComponent<CinemachineCamera>() != null) ? "video" : ((g.GetComponent<NavMeshSurface>() != null) ? "map" : ((g.GetComponent<NavMeshAgent>() != null) ? "footprints" : ((g.GetComponent<NavMeshObstacle>() != null) ? "octagon-minus" : ((g.GetComponent<NavLink>() != null) ? "waypoints" : ((g.GetComponent<NavMeshModifierVolume>() != null) ? "layers" : ((g.GetComponent<LineRenderer>() != null || g.GetComponent<TrailRenderer>() != null) ? "spline" : ((g.GetComponent<ParticleSystem>() != null) ? "sparkles" : ((g.GetComponent<AudioSource>() != null) ? "volume-2" : ((g.GetComponent<SpriteRenderer>() != null) ? "image" : ((g.GetComponent<Renderer>() != null) ? "cuboid" : UiOps.IconOf(g)))))))))))))))), 18.0, flag ? C.Z : C.Dim)
    {
        Margin = new Thickness(2.0, 0.0, 8.0, 0.0),
        Opacity = (activeInHierarchy ? 1.0 : 0.5)
    };
    Avalonia.Controls.Grid.SetColumn(icon, 1);
    grid.Children.Add(icon);
    TextBlock textBlock = Ui.Text(g.name, 14.5, flag ? C.Z : C.Text, wrap: false);
    textBlock.Opacity = (activeInHierarchy ? 1.0 : 0.5);
    Avalonia.Controls.Grid.SetColumn(textBlock, 2);
    grid.Children.Add(textBlock);
    Btn btn = new Btn(g.editorHidden ? "eye-off" : "eye", null, () =>
    {
        g.editorHidden = !g.editorHidden;
        Fill();
        main.View.Redraw();
    }, primary: false, danger: false, L.T("Scene"));
    if (g.editorHidden)
    {
        btn.Glyph.Brush = C.Dim;
    }
    Avalonia.Controls.Grid.SetColumn(btn, 3);
    grid.Children.Add(btn);
    btn.IsVisible = Bounds.Width >= S.Pt(300.0);
    if (choosing)
    {
        btn.IsVisible = false;
        bool on = EditorState.IsSelected(g);
        Icon tick = new Icon(on ? "square-check" : "square", 20.0, on ? C.Text : C.Dim)
        {
            Margin = new Thickness(10.0, 0.0, 14.0, 0.0)
        };
        Avalonia.Controls.Grid.SetColumn(tick, 4);
        grid.Children.Add(tick);
    }
    else
    {
        Btn more = null;
        more = new Btn("ellipsis-vertical", null, () =>
        {
            if (!EditorState.IsSelected(g))
            {
                EditorState.Select(g);
            }
            Menu(g, more);
        }, primary: false, danger: false, L.T("Options") + ": " + g.name)
        {
            MinWidth = 48.0
        };
        more.Glyph.Brush = C.Dim;
        Avalonia.Controls.Grid.SetColumn(more, 4);
        grid.Children.Add(more);
    }
    Btn b = new Btn(null, null, () =>
    {
        EditorState.Select(g, choosing);
        if (choosing && EditorState.Selection.Length == 0)
        {
            Choosing(false);
        }
    }, primary: false, danger: false, g.name)
    {
        Child = grid,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        Selected = EditorState.IsSelected(g),
        Quiet = true,
        CornerRadius = new CornerRadius(0.0)
    };
    b.PointerPressed += (object? _, PointerPressedEventArgs e) =>
    {
        if (e.GetCurrentPoint(b).Properties.IsRightButtonPressed)
        {
            if (!EditorState.IsSelected(g))
            {
                EditorState.Select(g);
            }
            Menu(g);
            e.Handled = true;
        }
        else if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            EditorState.Select(g, add: true);
            e.Handled = true;
        }
    };
    b.Held += () =>
    {
        if (!choosing)
        {
            if (!EditorState.IsSelected(g))
            {
                EditorState.Select(g);
            }
            Choosing(true);
        }
        else
        {
            EditorState.Select(g, add: true);
        }
    };
    b.Carries = () => (EditorState.IsSelected(g) ? EditorState.TopSelection : new GameObject[1] { g }, EditorState.IsSelected(g) && EditorState.TopSelection.Length > 1 ? $"{g.name} (+{EditorState.TopSelection.Length - 1})" : g.name, "cuboid");
    Carry.On(b, Carry.Row(g, main, () =>
    {
        if (r.Kids && !r.Open)
        {
            closed.Remove(g.fileId);
            Fill();
        }
    }));
    RowGui.Hierarchy(b, grid, main, g);
    return b;
}
    /// Held long on a row: every tap adds an object to the chosen ones or takes it away.
    bool choosing; readonly Border chosen = new() { IsVisible = false, Background = C.AccentSoft }; void Choosing(bool on) { choosing = on; Count(); Fill(); } void Count() { chosen.IsVisible = choosing; if (!choosing) return; int n = EditorState.Selection.Length; var t = Ui.Text(L.T("Chosen") + ": " + n, 14, wrap: false); t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new(6, 0); t.TextTrimming = TextTrimming.CharacterEllipsis; Btn more = null; more = new Btn("ellipsis-vertical", null, () => { if (EditorState.Active is { } a) Menu(a, more); }, tip: L.T("Options")) { Off = n == 0 }; var g = new Grid { ColumnDefinitions = new("Auto,*,Auto,Auto"), Children = { new Btn("x", null, () => Choosing(false), tip: L.T("Done")), t } }; Grid.SetColumn(t, 1); var all = new Btn("list-checks", null, () => { var l = (list.ItemsSource as List<Row>)?.Select(r => r.G).Where(x => x != null).ToArray() ?? []; bool full = l.All(EditorState.IsSelected); EditorState.Select(null); if (!full) foreach (var x in l) EditorState.Select(x, true); else Choosing(false); }, tip: L.T("All")); Grid.SetColumn(all, 2); g.Children.Add(all); Grid.SetColumn(more, 3); g.Children.Add(more); chosen.Child = g; }
    void Menu(GameObject g, Control from = null) { var sel = EditorState.TopSelection; Ui.Menu(from, [new(L.T("Create empty child"), null, "plus", Sub: Ops.CreateMenu(main, g.transform)), new(L.T("Focus"), main.View.FocusOn, "focus"), new(L.T(g.editorHidden ? "Show in the scene view" : "Hide in the scene view"), () => { bool h = !g.editorHidden; foreach (var x in sel) x.editorHidden = h; Fill(); main.View.Redraw(); }, g.editorHidden ? "eye" : "eye-off"), new(L.T("Rename"), async () => { var s = await Ui.Ask(L.T("Rename"), g.name); if (!string.IsNullOrEmpty(s) && g != null) EditorState.Do(L.T("Rename"), () => g.name = s); }, "pencil"), new(L.T("Duplicate"), Ops.Duplicate, "copy-plus"), new(L.T("Copy"), Ops.Copy, "copy"), new(L.T("Paste"), () => Ops.Paste(g.transform), "clipboard-paste", Off: !Ops.CanPaste), null, new(L.T("Make child of..."), () => Picker.Object(typeof(GameObject), null, o => { var p = o as GameObject; EditorState.Do(L.T("Make child of..."), () => { foreach (var x in sel) if (x != null) x.transform.SetParent(p != null && p.owner != null ? p.transform : null); }); }), "indent-increase"), new(L.T("Unparent"), () => EditorState.Do(L.T("Unparent"), () => { foreach (var x in sel) x.transform.SetParent(null); }), "unlink", Off: g.transform.parent == null), new(L.T("Move up"), () => EditorState.Do(L.T("Move up"), () => g.transform.SetSiblingIndex(g.transform.GetSiblingIndex() - 1)), "chevron-up"), new(L.T("Move down"), () => EditorState.Do(L.T("Move down"), () => g.transform.SetSiblingIndex(g.transform.GetSiblingIndex() + 1)), "chevron-down"), null, .. (MenuItem2[])(g.prefabGuid != null && Project.Current.PathOf(g.prefabGuid) is { } pfile && pfile.EndsWith(".prefab") ? [new(L.T("Open prefab"), () => EditorState.OpenPrefab(pfile), "folder-open", Off: EditorState.Playing)] : []), g.prefabGuid == null ? new(L.T("Make prefab"), () => PrefabOps.Make(g), "package", Off: EditorState.Playing) : new(L.T("Unpack prefab"), () => PrefabOps.Unpack(g), "package"), new(L.T("Delete"), Ops.Delete, "trash-2", Danger: true)], sel.Length > 1 ? L.F("{0} items", sel.Length) : g.name); }
}
/// The way to the open folder on one line. The last folders stay in sight; the first ones go when there is no room.
sealed class Crumbs : Panel { public Crumbs() { ClipToBounds = true; } int from; protected override Size MeasureOverride(Size a) { double max = double.IsInfinity(a.Width) || a.Width < S.Hit ? Math.Max(S.Hit, Ui.Area.Width - 20) : a.Width, x = 0, h = S.Hit; from = 0; for (int i = Children.Count - 1; i >= 0; i--) { var c = Children[i]; c.Measure(new(i == Children.Count - 1 ? max : double.PositiveInfinity, double.PositiveInfinity)); h = Math.Max(h, Math.Min(c.DesiredSize.Height, S.Hit * 1.6)); x += c.DesiredSize.Width; if (x > max + .5 && i < Children.Count - 1) { from = Math.Max(from, i + 1); } } return new(Math.Min(x, max), h); } protected override Size ArrangeOverride(Size a) { double x = 0; for (int i = 0; i < Children.Count; i++) { var c = Children[i]; bool on = i >= from; c.IsHitTestVisible = on; c.Opacity = on ? 1 : 0; if (!on) { c.Arrange(new(-10000, 0, 0, 0)); continue; } double w = Math.Min(c.DesiredSize.Width, Math.Max(S.Hit, a.Width - x)); c.Arrange(new(x, 0, w, a.Height)); x += w; } return a; } }
sealed class ProjectPanel : UserControl {
    readonly Main main; string folder = "Assets"; readonly ContentControl body = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch }; readonly TextBox find; readonly Crumbs crumbs = new(); public ProjectPanel(Main m) { main = m; find = Ui.Input("", hint: L.T("Search")); find.TextChanged += (_, _) => Fill(); Btn add = null; add = new Btn("plus", null, () => Ui.Menu(add, CreateMenu(), L.T("Create")), tip: L.T("Create")); var imp = new Btn("import", null, Import, tip: L.T("Import")); var top = new Grid { ColumnDefinitions = new("*,Auto,Auto"), Margin = new(8, 6, 4, 0) }; top.Children.Add(find); Grid.SetColumn(add, 1); top.Children.Add(add); Grid.SetColumn(imp, 2); top.Children.Add(imp); var g = new Grid { RowDefinitions = new("Auto,Auto,*") }; g.Children.Add(top); Grid.SetRow(crumbs, 1); crumbs.Margin = new(8, 4, 8, 0); g.Children.Add(crumbs); Grid.SetRow(body, 2); g.Children.Add(body); Content = g; top.ColumnDefinitions = new("Auto,*,Auto,Auto"); Grid.SetColumn(find, 1); Grid.SetColumn(add, 2); Grid.SetColumn(imp, 3); up = new Btn("arrow-up", null, () => Go(folder.Contains('/') ? folder[..folder.LastIndexOf('/')] : folder), tip: L.T("Parent folder")) { IsVisible = false }; top.Children.Insert(0, up); SizeChanged += (_, _) => Fold(); Project.Current.FilesChanged += () => Dispatcher.UIThread.Post(Fill); Project.Current.AssetSaved += a => { if (a is Material) foreach (var (m, c) in mats) c.Background = Look(m); }; Fill(); }
    /// In a short panel the folder path gives its row to the files and becomes one button.
    Btn up; void Fold() { bool low = Bounds.Height > 0 && Bounds.Height < 230; crumbs.IsVisible = !low; up.IsVisible = low || folder != "Assets"; up.Off = folder == "Assets"; }
    internal void Go(string f) { folder = f; find.Text = ""; Fill(); Fold(); } internal static string IconFor(string p, bool dir)
{
    if (dir)
    {
        return "folder";
    }
    string result;
    switch (Path.GetExtension(p).ToLowerInvariant())
    {
    case ".so":
    case ".dll":
        result = "puzzle";
        break;
    case ".cs":
        result = "file-code";
        break;
    case ".vfx":
        result = "sparkles";
        break;
    case ".vgraph":
        result = "blocks";
        break;
    case ".scene":
        result = "clapperboard";
        break;
    case ".mat":
        result = "palette";
        break;
    case ".ttf":
    case ".otf":
    case ".ttc":
        result = "type";
        break;
    case ".wav":
    case ".mp3":
    case ".ogg":
    case ".flac":
        result = "audio-waveform";
        break;
    case ".mixer":
        result = "sliders-horizontal";
        break;
    case ".prefab":
        result = "package";
        break;
    case ".navmesh":
        result = "map";
        break;
    case ".playable":
        result = "clapperboard";
        break;
    case ".terrain":
        result = "mountain";
        break;
    case ".terrainlayer":
        result = "layers";
        break;
    case ".shader":
    case ".uss":
    case ".tss":
    case ".compute":
        result = "file-code";
        break;
    case ".uxml":
        result = "app-window";
        break;
    case ".shadergraph":
        result = "workflow";
        break;
    case ".mkv":
    case ".mov":
    case ".m4v":
    case ".mp4":
    case ".3gp":
    case ".webm":
        result = "clapperboard";
        break;
    case ".rendertexture":
    case ".customrendertexture":
        result = "image";
        break;
    case ".inputactions":
        result = "gamepad-2";
        break;
    case ".glb":
    case ".fbx":
    case ".obj":
    case ".gltf":
        result = "box";
        break;
    case ".anim":
        result = "film";
        break;
    case ".controller":
    case ".overridecontroller":
        result = "workflow";
        break;
    case ".mask":
        result = "person-standing";
        break;
    case ".physicmaterial":
    case ".physicsmaterial2d":
        result = "circle-dot";
        break;
    case ".spriteatlas":
        result = "blocks";
        break;
    case ".preset":
        result = "sliders-horizontal";
        break;
    case ".asset":
        result = "settings";
        break;
    default:
        result = "file";
        break;
    }
    return result;
}
    public void Again() => Fill(); void Fill() { var p = Project.Current; while (!Directory.Exists(p.Full(folder))) folder = "Assets"; crumbs.Children.Clear(); var parts = folder.Split('/'); for (int i = 0; i < parts.Length; i++) { var to = string.Join('/', parts.Take(i + 1)); crumbs.Children.Add(new Btn(i > 0 ? "chevron-right" : null, parts[i], () => Go(to)) { Selected = i == parts.Length - 1, Padding = new(8, 0), Label = { TextWrapping = TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis } }); } var q = find.Text ?? ""; var items = q == "" ? p.List(folder).ToList() : p.AllFiles.Where(f => Path.GetFileName(f).Contains(q, StringComparison.OrdinalIgnoreCase)).OrderBy(f => f).Take(500).Select(f => (f, false)).ToList(); if (items.Count == 0) { body.Content = Ui.Empty("folder-open", L.T(q == "" ? "This folder is empty" : "Nothing found")); return; } var g = new Tiles(); foreach (var (f, d) in items) g.Children.Add(Tile(f, d)); body.Content = Ui.Scroll(g); }
    readonly Dictionary<Material, Border> mats = new(); static IBrush Look(Material m) => m.mainTexture is Texture2D t && Project.Current.PathOf(t.guid) is { } tp && Thumbs.Get(tp) is { } pic ? new Avalonia.Media.ImageBrush(pic) { Stretch = Stretch.UniformToFill } : Picker.Brush(m.color, false); static Border Round(Material m) => new() { Width = 40, Height = 40, CornerRadius = new(20), Background = Look(m), BorderBrush = C.Line, BorderThickness = new(1), Margin = new(2), HorizontalAlignment = HorizontalAlignment.Center };
    /// A drawn picture of a model, prefab or material; its icon stands there until it is ready.
    Control Drawn(string f) { var h = new Border { Height = 44 }; void Put(Bitmap b) => h.Child = new Avalonia.Controls.Image { Source = b, Height = 44, Stretch = Stretch.Uniform, FlowDirection = FlowDirection.LeftToRight }; if (Previews.Get(f, Put) is { } b) Put(b); else if (f.EndsWith(".mat") && Assets.Get(Project.Current.GuidOf(f)) is Material m) h.Child = mats[m] = Round(m); else h.Child = new Icon(IconFor(f, false), 28, C.Dim); return h; }
    Control Tile(string f, bool dir) { var s = new StackPanel { Margin = new(4, 6) }; Control pic = !dir && Project.IsVideo(f) ? new VideoPicture(f, 44) : !dir && Project.IsImage(f) && Thumbs.Get(f) is { } b ? new Avalonia.Controls.Image { Source = b, Height = 44, Stretch = Stretch.Uniform, FlowDirection = FlowDirection.LeftToRight } : !dir && Previews.Can(f) ? Drawn(f) : new Border { Height = 44, Child = new Icon(IconFor(f, dir), 28, dir ? C.Warn : C.Dim) }; s.Children.Add(pic); var t = Ui.Text(System.Text.RegularExpressions.Regex.Replace(dir ? Path.GetFileName(f) : Path.GetFileNameWithoutExtension(f), "(?<=[a-z0-9])(?=[A-Z])|(?<=[_.-])(?=.)", "\u200B"), 13); t.TextAlignment = Avalonia.Media.TextAlignment.Center; t.MaxLines = 2; t.TextTrimming = TextTrimming.CharacterEllipsis; s.Children.Add(t); Btn btn = null; btn = new Btn(null, null, () => { if (dir) Go(f); else if (EditorState.SelectedFile == f) OpenFile(f); else { Mark(btn); Soon(f, () => EditorState.SelectFile(f)); } }, tip: Path.GetFileName(f)) { Child = s, Quiet = true, Selected = EditorState.SelectedFile == f, VerticalAlignment = VerticalAlignment.Stretch, HorizontalAlignment = HorizontalAlignment.Stretch }; btn.Held += () => Menu(f, dir); if (!dir) btn.Carries = () => (f, Path.GetFileName(f), IconFor(f, false)); if (dir) Carry.On(btn, new Spot { Wait = 700, Rest = () => Go(f), Can = (w, _) => w is string x && Path.GetDirectoryName(x)?.Replace('\\', '/') != f ? L.T("Move to the folder") + ": " + Path.GetFileName(f) : null, Drop = (w, _) => MoveTo((string)w, f) }); btn.PointerPressed += (_, e) => { if (e.GetCurrentPoint(btn).Properties.IsRightButtonPressed) { Menu(f, dir); e.Handled = true; } }; btn.DoubleTapped += (_, _) => { if (!dir) OpenFile(f); }; btn.Child = null; btn.Child = RowGui.File(btn, s, main, f); return btn; } void Mark(Btn b) { foreach (var x in ((b.Parent as Panel)?.Children ?? new()).OfType<Btn>()) x.Selected = x == b; }
    /// A large file is read beside the interface first. When another one was touched meanwhile, that one counts.
    async void Soon(string f, Action then) { wanted = f; if (Picker.Heavy(f)) { var p = Project.Current; await Picker.Ready(p.GuidOf(f)); if (wanted != f || Project.Current != p) return; } then(); } string wanted;
    internal void OpenFile(string f) { if (Picker.Heavy(f)) Soon(f, () => Open_(f)); else { wanted = f; Open_(f); } }
    void Open_(string f)
{
    if (f.EndsWith(".cs") || f.EndsWith(".shader") || f.EndsWith(".compute") || f.EndsWith(".uxml") || f.EndsWith(".uss") || f.EndsWith(".tss"))
    {
        main.OpenCode(f);
    }
    else if (f.EndsWith(".vgraph"))
    {
        main.Visual.Open(f);
    }
    else if (f.EndsWith(".vfx"))
    {
        main.Effect.Open(f);
    }
    else if (f.EndsWith(".shadergraph") || f.EndsWith(".shadersubgraph"))
    {
        main.Graph.Open(f);
    }
    else if (f.EndsWith(".scene"))
    {
        main.OpenScene(f);
    }
    else if (f.EndsWith(".controller"))
    {
        main.OpenAnimator(f);
    }
    else if (f.EndsWith(".mixer"))
    {
        main.OpenMixer(f);
    }
    else if (f.EndsWith(".playable"))
    {
        main.OpenTimeline(Assets.Get(Project.Current.GuidOf(f)) as TimelineAsset);
    }
    else if (f.EndsWith(".inputactions"))
    {
        main.OpenActions(f);
    }
    else if (f.EndsWith(".anim"))
    {
        main.OpenAnimation(Assets.Get(Project.Current.GuidOf(f)) as AnimationClip);
    }
    else if (f.EndsWith(".prefab"))
    {
        main.View.Look(null); EditorState.OpenPrefab(f);
    }
    else if (Assets.Get(Project.Current.GuidOf(f)) is PrefabAsset p)
    {
        main.PlacePrefab(p);
    }
    else
    {
        main.Show("Inspector");
    }
}
    static void MoveTo(string f, string dir) { try { Project.Current.Move(f, dir + "/" + Path.GetFileName(f)); } catch (IOException e) { Ui.Toast(e.Message); } }
    void Menu(string f, bool dir) { var p = Project.Current; void Try(Action a) { try { a(); } catch (IOException e) { Ui.Toast(e.Message); } } var ext = dir ? "" : Path.GetExtension(f); Ui.Menu(null, [new(L.T("Open"), () => { if (dir) Go(f); else { EditorState.SelectFile(f); OpenFile(f); } }, "folder-open"), new(L.T("Inspector"), () => { EditorState.SelectFile(f); main.Show("Inspector"); }, "sliders-horizontal", Off: dir), .. (MenuItem2[])(ext == ".scene" ? [new(L.T("Open beside the open scene"), () => { if (EditorState.OpenBeside(f) != null) main.Show("Hierarchy"); }, "clapperboard", Off: EditorState.Playing || EditorState.PrefabPath != null || SceneManager.GetSceneByPath(f) != null)] : []), new(L.T("Rename"), async () => { var n = await Ui.Ask(L.T("Rename"), Path.GetFileNameWithoutExtension(f)); if (string.IsNullOrEmpty(n) || n.Contains('/')) return; Try(() => { var to = Path.GetDirectoryName(f).Replace('\\', '/') + "/" + n + ext; if (ext == ".cs") RenameClass(f, n); p.Move(f, to); }); if (ext is ".cs" or ".vgraph") _ = main.Compile(); }, "pencil"), new(L.T("Move to..."), () => Picker.List(L.T("Move to..."), Directory.GetDirectories(p.AssetsDir, "*", SearchOption.AllDirectories).Prepend(p.AssetsDir).Select(p.Rel).Where(x => !x.StartsWith(f)).OrderBy(x => x).Select(x => (Path.GetFileName(x), x, "folder", (Action)(() => Try(() => p.Move(f, x + "/" + Path.GetFileName(f)))))).ToList()), "corner-down-left"), new(L.T("Duplicate"), () => Try(() => { var to = p.Copy(f); if (ext == ".cs") { RenameClass(to, Path.GetFileNameWithoutExtension(to)); _ = main.Compile(); } }), "copy-plus"), .. (MenuItem2[])(ext == ".prefab" || !dir && Project.IsModel(f) ? [new(L.T("Add to the scene"), () => { if (Assets.Get(p.GuidOf(f)) is PrefabAsset pa) main.PlacePrefab(pa); }, "plus", Off: EditorState.Playing), new(L.T("Create a variant"), () => Try(() => { if (OverridesSheet.Variant(f) is { } made) EditorState.SelectFile(made); }), "package")] : []), new(L.T("Copy path"), () => _ = TopLevel.GetTopLevel(this)?.Clipboard?.SetTextAsync(f), "copy"), new(L.T("Find where it is used"), () => Uses.Open(main, f), "search", Off: dir), .. (dir || f.EndsWith(".cs") ? Array.Empty<MenuItem2>() : [new(L.T("Read the file again"), () => Try(() => { Assets.Forget(Project.Current.GuidOf(f)); PostImport.Again(f); EditorState.SwapAssets(); main.Refresh(); }), "refresh-cw")]), new(L.T("Export package"), () => UnityBring.Export(this, f), "package-plus"), new(L.T("Delete"), async () => { int n = dir ? Directory.EnumerateFiles(p.Full(f), "*", SearchOption.AllDirectories).Count(x => !Project.Hidden(x)) : 1; if (await Ui.Confirm(L.F("Delete {0}?", Path.GetFileName(f)), L.F("{0} items will be moved to the project's Trash folder.", n), L.T("Delete"), true)) { Try(() => p.Delete(f)); if (EditorState.SelectedFile == f) EditorState.SelectFile(null); EditorState.SwapAssets(); if (dir || ext == ".cs") _ = main.Compile(); } }, "trash-2", Danger: true)], Path.GetFileName(f)); } static void RenameClass(string f, string n) { var p = Project.Current.Full(f); var s = File.ReadAllText(p); Project.Write(p, System.Text.RegularExpressions.Regex.Replace(s, $@"(?<=\bclass\s+){System.Text.RegularExpressions.Regex.Escape(Path.GetFileNameWithoutExtension(f))}\b", n)); }
    public static string NewProfile(Project p, string folder) => p.CreateFile(folder, "Volume Profile", ".asset", new System.Text.Json.Nodes.JsonObject { ["type"] = "VolumeProfile", ["data"] = Json.Block(new Star3D.Rendering.VolumeProfile { bloom = { active = true }, tonemapping = { active = true } }, SceneFile.AssetRef) }.ToJsonString(Json.Pretty));
    internal MenuItem2[] CreateMenu()
{
    Project p = Project.Current;
    List<MenuItem2> list = new List<MenuItem2>();
    list.Add(new MenuItem2(L.T("Folder"), async () =>
    {
        string text = await Ui.Ask(L.T("New folder"), L.T("New folder"), L.T("Create"));
        if (!string.IsNullOrEmpty(text) && !text.Contains('/'))
        {
            p.CreateFolder(folder, text);
        }
    }, "folder-plus"));
    list.Add(new MenuItem2(L.T("C# script"), async () =>
    {
        string text = await Ui.Ask(L.T("Script name"), "NewScript", L.T("Create"));
        if (!string.IsNullOrEmpty(text))
        {
            await main.NewScript(text, folder, null);
        }
    }, "file-code"));
    list.Add(new MenuItem2(L.T("Material"), () =>
    {
        EditorState.SelectFile(p.CreateFile(folder, "New Material", ".mat", Json.Block(new Material(), SceneFile.AssetRef).ToJsonString(Json.Pretty)));
        main.Show("Inspector");
    }, "palette"));
    list.Add(new MenuItem2(L.T("Visual script"), () =>
    {
        VisualPanel.New(main, folder);
    }, "blocks"));
    list.Add(new MenuItem2(L.T("Effect graph"), () => EffectPanel.New(main, folder), "sparkles"));
    list.Add(new MenuItem2(L.T("Shader graph"), () =>
    {
        GraphPanel.New(main, folder);
    }, "workflow"));
    list.Add(new MenuItem2(L.T("Shader sub graph"), () =>
    {
        GraphPanel.New(main, folder, sub: true);
    }, "workflow"));
    list.Add(new MenuItem2(L.T("Shader (text)"), () =>
    {
        main.OpenCode(p.CreateFile(folder, "New Shader", ".shader", "// Star3D surface shader\nkind opaque\nproperty texture _MainTex \"Picture\" = white\nproperty color _Tint \"Color\" = (1, 1, 1, 1)\nproperty range _Glow \"Edge glow\" = 0.5 (0, 2)\n\nsurface {\n    vec4 c = texture(_MainTex, uv) * _Tint;\n    float edge = pow(1.0 - max(dot(worldNormal, viewDir), 0.0), 3.0);\n    s.albedo = c.rgb;\n    s.alpha = c.a;\n    s.smoothness = 0.4;\n    s.emission = _Tint.rgb * edge * _Glow;\n}\n"));
    }, "file-code"));
    list.Add(new MenuItem2(L.T("Shader in Unity's language"), null, "file-code", Sub: [new MenuItem2(L.T("Surface shader"), () => main.OpenCode(p.CreateFile(folder, "NewSurfaceShader", ".shader", LabTexts.Surface)), "file-code"), new MenuItem2(L.T("Unlit shader"), () => main.OpenCode(p.CreateFile(folder, "NewUnlitShader", ".shader", LabTexts.Unlit)), "file-code"), new MenuItem2(L.T("Image effect shader"), () => main.OpenCode(p.CreateFile(folder, "NewImageEffectShader", ".shader", LabTexts.Image)), "file-code"), new MenuItem2(L.T("Universal pipeline shader"), () => main.OpenCode(p.CreateFile(folder, "NewUniversalShader", ".shader", LabTexts.Universal)), "file-code")]));
    list.Add(new MenuItem2(L.T("Compute shader"), () =>
    {
        main.OpenCode(p.CreateFile(folder, "New Compute Shader", ".compute", "// Runs on the graphics chip, many points at once.\n#pragma kernel CSMain\n\nRWTexture2D<float4> Result;\nfloat time;\n\n[numthreads(8,8,1)]\nvoid CSMain (uint3 id : SV_DispatchThreadID)\n{\n    Result[id.xy] = float4((id.x & id.y) / 15.0, frac(id.x / 64.0 + time), frac(id.y / 64.0), 1.0);\n}\n"));
    }, "file-code"));
    list.Add(new MenuItem2(L.T("Interface document (UXML)"), () =>
    {
        main.OpenCode(p.CreateFile(folder, "NewInterface", ".uxml", "<ui:UXML xmlns:ui=\"UnityEngine.UIElements\">\n    <!-- <Style src=\"NewStyle.uss\"/> -->\n    <ui:VisualElement name=\"screen\" style=\"flex-grow: 1; align-items: center; justify-content: center;\">\n        <ui:Label name=\"title\" text=\"Hello\" style=\"font-size: 28px; color: white;\"/>\n        <ui:Button name=\"play\" text=\"Play\"/>\n    </ui:VisualElement>\n</ui:UXML>\n"));
    }, "app-window"));
    list.Add(new MenuItem2(L.T("Style sheet (USS)"), () =>
    {
        main.OpenCode(p.CreateFile(folder, "NewStyle", ".uss", "Label {\n    color: white;\n    font-size: 18px;\n}\n\nButton {\n    background-color: #1d8f7a;\n    color: white;\n    border-width: 0;\n    border-radius: 10px;\n    padding: 10px 24px;\n}\n\nButton:active {\n    background-color: #14665a;\n}\n"));
    }, "file-code"));
    list.Add(Tl("Panel Settings"));
    list.Add(Tl("String Table Collection"));
    list.Add(Tl("Asset Table Collection"));
    list.Add(new MenuItem2(L.T("Animator controller"), () =>
    {
        string rel = p.CreateFile(folder, "New Animator Controller", ".controller", Json.Block(AnimatorController.Empty(), SceneFile.AssetRef).ToJsonString(Json.Pretty));
        EditorState.SelectFile(rel);
        main.OpenAnimator(rel);
    }, "workflow"));
    list.Add(new MenuItem2(L.T("Render texture"), () =>
    {
        EditorState.SelectFile(p.CreateFile(folder, "New Render Texture", ".rendertexture", Json.Block(new RenderTexture(), SceneFile.AssetRef).ToJsonString(Json.Pretty)));
        main.Show("Inspector");
    }, "image"));
    list.Add(new MenuItem2(L.T("Painted texture (custom render texture)"), () =>
    {
        EditorState.SelectFile(p.CreateFile(folder, "New Custom Render Texture", ".customRenderTexture", Json.Block(new CustomRenderTexture(), SceneFile.AssetRef).ToJsonString(Json.Pretty)));
        main.Show("Inspector");
    }, "image"));
    list.Add(new MenuItem2(L.T("Input actions"), () =>
    {
        string rel = p.CreateFile(folder, "New Input Actions", ".inputactions", InputActionAsset.Default().ToJson());
        EditorState.SelectFile(rel);
        main.OpenActions(rel);
    }, "gamepad-2"));
    list.Add(new MenuItem2(L.T("Audio mixer"), () =>
    {
        string rel = p.CreateFile(folder, "New Audio Mixer", ".mixer", Json.Block(new AudioMixer(), SceneFile.AssetRef).ToJsonString(Json.Pretty));
        EditorState.SelectFile(rel);
        main.OpenMixer(rel);
    }, "sliders-horizontal"));
    list.Add(new MenuItem2(L.T("Animation clip"), () =>
    {
        EditorState.SelectFile(p.CreateFile(folder, "New Animation", ".anim", Json.Block(new AnimationClip
        {
            length = 1f
        }, SceneFile.AssetRef).ToJsonString(Json.Pretty)));
        main.Show("Inspector");
    }, "film"));
    list.Add(new MenuItem2(L.T("Avatar mask"), () =>
    {
        EditorState.SelectFile(p.CreateFile(folder, "New Avatar Mask", ".mask", Json.Block(new AvatarMask(), SceneFile.AssetRef).ToJsonString(Json.Pretty)));
        main.Show("Inspector");
    }, "person-standing"));
    list.Add(new MenuItem2(L.T("2D physics material"), () =>
    {
        EditorState.SelectFile(p.CreateFile(folder, "New Physics Material 2D", ".physicsMaterial2D", Json.Block(new PhysicsMaterial2D(), SceneFile.AssetRef).ToJsonString(Json.Pretty)));
        main.Show("Inspector");
    }, "circle-dot"));
    list.Add(new MenuItem2(L.T("Sprite Atlas"), () =>
    {
        EditorState.SelectFile(p.CreateFile(folder, "New Sprite Atlas", ".spriteatlas", new JsonObject { ["type"] = "SpriteAtlas", ["data"] = Json.Block(new Star3D.U2D.SpriteAtlas(), SceneFile.AssetRef) }.ToJsonString(Json.Pretty)));
        main.Show("Inspector");
    }, "blocks"));
    list.Add(Tl("Rule Tile"));
    list.Add(Tl("Animated Tile"));
    list.Add(Tl("Tile"));
    list.Add(new MenuItem2(L.T("Physics material"), () =>
    {
        EditorState.SelectFile(p.CreateFile(folder, "New Physics Material", ".physicMaterial", Json.Block(new PhysicsMaterial(), SceneFile.AssetRef).ToJsonString(Json.Pretty)));
        main.Show("Inspector");
    }, "circle-dot"));
    list.Add(new MenuItem2(L.T("Scene"), () =>
    {
        p.CreateFile(folder, "New Scene", ".scene", SceneFile.Write(Project.DefaultScene()));
    }, "clapperboard"));
    list.Add(new MenuItem2(L.T("Volume profile"), () =>
    {
        EditorState.SelectFile(NewProfile(p, folder));
        main.Show("Inspector");
    }, "sparkles"));
    list.AddRange(from t in Types.User
        where typeof(ScriptableObject).IsAssignableFrom(t) && !t.IsAbstract
        select new MenuItem2(t.Name, () =>
        {
            p.CreateFile(folder, t.Name, ".asset", new JsonObject
            {
                ["type"] = Types.NameOf(t),
                ["data"] = Json.Block(Activator.CreateInstance(t), SceneFile.AssetRef)
            }.ToJsonString(Json.Pretty));
        }, "settings"));
    list.AddRange(Scripted.Menus("Assets/"));
    return list.ToArray();
    MenuItem2 Tl(string n)
    {
        string ty = n.Replace(" ", "");
        return new MenuItem2(L.T(n), () =>
        {
            EditorState.SelectFile(p.CreateFile(folder, "New " + n, ".asset", new JsonObject
            {
                ["type"] = ty,
                ["data"] = Json.Block(Activator.CreateInstance(Types.Find(ty)), SceneFile.AssetRef)
            }.ToJsonString(Json.Pretty)));
            main.Show("Inspector");
        }, "layout-grid");
    }
}
    async void Import() { var top = TopLevel.GetTopLevel(this); if (top == null) return; try { var fs = await top.StorageProvider.OpenFilePickerAsync(new() { AllowMultiple = true }); foreach (var f in fs) { if (UnityBring.Named(f.Name) || f.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) { var k = await UnityBring.Keep(f); try { if (await Task.Run(() => UnityFiles.UnityImporter.Is(k))) { await UnityBring.Offer(main, k, Path.GetFileNameWithoutExtension(f.Name)); continue; } await using var z = File.OpenRead(k); Project.Current.Import(folder, f.Name, z); } finally { File.Delete(k); } continue; } await using var s = await f.OpenReadAsync(); Project.Current.Import(folder, f.Name, s); } if (fs.Any(f => f.Name.EndsWith(".cs"))) _ = main.Compile(); } catch (Exception e) { Ui.Toast(e.Message); } }

    public void Open(string f)
    {
        OpenFile(f);
    }
}
sealed class Tiles : Panel { public Tiles() => Margin = new(6, 0, 6, 20); int n; double h; protected override Size MeasureOverride(Size a) { double w = double.IsInfinity(a.Width) ? 340 : a.Width; n = Math.Max(2, (int)(w / (92 * Math.Min(S.Scale, 1.7)))); h = 0; foreach (var c in Children) { c.Measure(new(w / n, double.PositiveInfinity)); h = Math.Max(h, c.DesiredSize.Height); } return new(w, Math.Ceiling((double)Children.Count / n) * h); } protected override Size ArrangeOverride(Size a) { double w = a.Width / n; for (int i = 0; i < Children.Count; i++) Children[i].Arrange(new(i % n * w, i / n * h, w, h)); return a; } }
sealed class ConsolePanel : UserControl, IDisposable {
    sealed class Entry { public string Text, Trace, File; public int Line, Count = 1; public LogType Type; public bool Script; } readonly Main main; static readonly List<Entry> all = new(); static Project owner; readonly ListBox list; readonly Panel body = new(); readonly Btn e, w, i; bool queued; Control empty; public int Errors => all.Where(x => x.Type is not LogType.Log and not LogType.Warning).Sum(x => x.Count); readonly System.Collections.Concurrent.ConcurrentQueue<Entry> inbox = new();
    public ConsolePanel(Main m)
{
    main = m;
    if (owner != Project.Current)
    {
        owner = Project.Current;
        all.Clear();
    }
    AttachedToVisualTree += (object? _, VisualTreeAttachmentEventArgs _) =>
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (list.ItemCount > 0)
            {
                list.ScrollIntoView(list.ItemCount - 1);
            }
        }, DispatcherPriority.Background);
    };
    e = F("octagon-alert", "Errors", C.X);
    w = F("triangle-alert", "Warnings", C.Warn);
    i = F("info", "Messages", C.Dim);
    Bar bar = new Bar().Pin(new Btn("trash-2", null, () =>
    {
        all.RemoveAll((Entry x) => !x.Script);
        Fill();
    }, primary: false, danger: false, L.T("Clear"))).With(e, w, i);
    bar.Margin = new Thickness(6.0, 4.0);
    list = Picker.Virtual<Entry>(Make);
    body.Children.Add(list);
    Avalonia.Controls.Grid grid = new Avalonia.Controls.Grid
    {
        RowDefinitions = new RowDefinitions("Auto,*")
    };
    grid.Children.Add(bar);
    Avalonia.Controls.Grid.SetRow(body, 1);
    grid.Children.Add(body);
    Content = grid;
    Debug.logReceived += Got;
    Debug.cleared += Wipe;
    Fill();
    Btn F(string icon, string n, IBrush c)
    {
        Btn b = null;
        b = new Btn(icon, "0", () =>
        {
            b.Selected = !b.Selected;
            Fill();
        }, primary: false, danger: false, L.T(n))
        {
            Selected = true,
            Padding = new Thickness(8.0, 0.0)
        };
        b.Glyph.Brush = c;
        return b;
    }
} public void Dispose()
{
    Debug.logReceived -= Got;
    Debug.cleared -= Wipe;
}
    void Got(string s, string t, LogType k) { inbox.Enqueue(new() { Text = s, Trace = t, Type = k }); if (queued) return; queued = true; Dispatcher.UIThread.Post(() => { queued = false; while (inbox.TryDequeue(out var x)) { Place(x); var o = all.Count > 0 ? all[^1] : null; if (o != null && o.Text == x.Text && o.Type == x.Type && o.Trace == x.Trace) o.Count++; else all.Add(x); } if (all.Count > 2000) all.RemoveRange(0, all.Count - 2000); Fill(); }, DispatcherPriority.Background); } static void Place(Entry x) { var m = System.Text.RegularExpressions.Regex.Match(x.Trace ?? "", @"in (Assets/[^:\r\n]+):line (\d+)"); if (m.Success) { x.File = m.Groups[1].Value; x.Line = int.Parse(m.Groups[2].Value); } }
    public void OnPlay() { all.RemoveAll(x => !x.Script); Fill(); } public void Problems() { all.RemoveAll(x => x.Script); all.InsertRange(0, Project.Current.Problems.Select(p => new Entry { Text = p.Message, File = p.File, Line = p.Line, Type = p.IsError ? LogType.Error : LogType.Warning, Script = true })); Fill(); if (Project.Current.ScriptsBroken) Ui.Toast(L.T("Errors") + ": " + Project.Current.Problems.Count(p => p.IsError)); }
    void Fill() { e.Label.Text = Errors.ToString(); w.Label.Text = all.Where(x => x.Type == LogType.Warning).Sum(x => x.Count).ToString(); i.Label.Text = all.Where(x => x.Type == LogType.Log).Sum(x => x.Count).ToString(); var sc = list.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault(); bool end = sc == null || sc.Offset.Y >= sc.Extent.Height - sc.Viewport.Height - 30; var l = all.Where(x => x.Type == LogType.Log ? i.Selected : x.Type == LogType.Warning ? w.Selected : e.Selected).ToList(); list.ItemsSource = l; if (end && l.Count > 0) list.ScrollIntoView(l.Count - 1); if (l.Count == 0 && empty == null) body.Children.Add(empty = Ui.Empty("terminal", L.T("No messages"))); else if (l.Count > 0 && empty != null) { body.Children.Remove(empty); empty = null; } if (main.Ready) main.Badges(); }
    Control Make(Entry x) { var g = new Grid { ColumnDefinitions = new("40,*,Auto"), MinHeight = S.Hit }; g.Children.Add(new Icon(x.Type == LogType.Log ? "info" : x.Type == LogType.Warning ? "triangle-alert" : "octagon-alert", 18, x.Type == LogType.Log ? C.Dim : x.Type == LogType.Warning ? C.Warn : C.X)); var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new(0, 4, 8, 4) }; var t = Ui.Dir(Ui.Text(x.Text, 14)); t.MaxLines = 3; t.TextTrimming = TextTrimming.CharacterEllipsis; s.Children.Add(t); if (x.File != null) { var f = Ui.Text($"\u2066{Path.GetFileName(x.File)}:{x.Line}\u2069", 12.5, C.Dim, false); s.Children.Add(f); } Grid.SetColumn(s, 1); g.Children.Add(s); if (x.Count > 1) { var n = new Border { Background = C.Line, CornerRadius = new(10), Padding = new(8, 0), Margin = new(8, 0), VerticalAlignment = VerticalAlignment.Center, Child = Ui.Text(x.Count.ToString(), 12.5) }; Grid.SetColumn(n, 2); g.Children.Add(n); } return new Btn(null, null, () => Detail(x), tip: x.Text) { Child = g, HorizontalAlignment = HorizontalAlignment.Stretch, CornerRadius = new(0), Quiet = true }; }
    void Detail(Entry x) { if (x.Script && x.File != null) { main.OpenCode(x.File, x.Line); return; } var p = new StackPanel { Margin = new(16, 8), Spacing = 8 }; p.Children.Add(new SelectableTextBlock { Text = x.Text, FontSize = S.Pt(15), LineHeight = S.Pt(15) * 1.65, TextWrapping = TextWrapping.Wrap, Foreground = C.Text }); if (!string.IsNullOrWhiteSpace(x.Trace)) p.Children.Add(new SelectableTextBlock { Text = x.Trace.Trim(), FontFamily = C.Mono, FontSize = S.Pt(12.5), LineHeight = S.Pt(12.5) * 1.6, TextWrapping = TextWrapping.Wrap, Foreground = C.Dim, FlowDirection = FlowDirection.LeftToRight }); Control top = null; var bs = new List<Btn> { new(null, L.T("Copy"), async () => { if (TopLevel.GetTopLevel(this)?.Clipboard is { } c) await Avalonia.Input.Platform.ClipboardExtensions.SetTextAsync(c, x.Text + "\n" + x.Trace); }) }; if (x.File != null) bs.Add(new(null, L.T("Edit script"), () => { Ui.Close(top); main.OpenCode(x.File, x.Line); }, true)); top = Ui.Sheet(L.T("Console"), Ui.Scroll(p), bs.ToArray()); }

    private void Wipe()
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            all.Clear();
            Fill();
        });
    }
}
static class Settings {
    internal static Control Choice(string label, Func<string> now, (string id, string name)[] o, Action<string> set) { Btn b = null; b = new Btn("chevron-down", o.FirstOrDefault(x => x.id == now()).name ?? now(), () => Ui.Menu(b, o.Select(x => new MenuItem2(x.name, () => { set(x.id); b.Label.Text = x.name; }, null, x.id == now())).ToArray(), label), back: C.Raised, tip: label); return new Row(Ui.Text(label, 14, C.Dim), b, 140); }
    public static void Open(Root root) { var p = new StackPanel { Margin = new(6, 4, 6, 16) }; void Fill() { p.Children.Clear(); p.Children.Add(Choice(L.T("Language"), () => L.Lang, [("ar", "العربية"), ("en", "English")], x => { Prefs.Set("lang", x); L.Set(x); root.Reload(); })); void H(string s) { var t = Ui.Text(L.T(s), 15, w: FontWeight.SemiBold); t.Margin = new(10, 12, 10, 4); p.Children.Add(t); } if (App.Turn != null) p.Children.Add(Choice(L.T("Screen direction"), () => Prefs.Get("turn") ?? "auto", [("auto", L.T("Follow the phone")), ("tall", L.T("Upright")), ("wide", L.T("Sideways"))], x => { Prefs.Set("turn", x); App.Turn(x); })); ViewQuality.Page(p, () => { Fill(); root.Main?.View.Redraw(); }); if (root.Main != null) { p.Children.Add(new Btn("activity", L.T("Performance test"), () => _ = PerfTest.Run(root.Main), back: C.Raised) { Margin = new(8, 6), HorizontalAlignment = HorizontalAlignment.Left }); H("Quality of the project"); p.Children.Add(new Btn("gauge", L.T("Quality levels"), () => Publish.Quality(root.Main), back: C.Raised) { Margin = new(8, 2), HorizontalAlignment = HorizontalAlignment.Left }); } H("About"); var ab = Ui.Text("Star3D Studio " + (Crash.Version is { Length: > 0 } cv ? cv : "0.0.1"), 14, C.Dim); ab.Margin = new(10, 2); p.Children.Add(ab); p.Children.Add(new Btn("scroll-text", L.T("Licences"), Notices.Open, back: C.Raised) { Margin = new(8, 6), HorizontalAlignment = HorizontalAlignment.Left }); if (GL.renderer != "") { var g = Ui.Text(GL.renderer + "\n" + GL.version, 13, C.Dim); g.Margin = new(10, 2); g.FlowDirection = FlowDirection.LeftToRight; g.TextAlignment = L.Rtl ? Avalonia.Media.TextAlignment.Right : Avalonia.Media.TextAlignment.Left; g.HorizontalAlignment = HorizontalAlignment.Stretch; p.Children.Add(g); } } Fill(); Ui.Sheet(L.T("Settings"), Ui.Scroll(p)); }
    /// The steps that the project adds to every picture. The file for them is made when there is none.
    public static void Renderer(Main m) { var p = Project.Current; if (GameSettings.now.renderer?.guid is not { } g || p.PathOf(g) == null) { System.IO.Directory.CreateDirectory(p.Full("Assets/Settings")); var f = p.CreateFile("Assets/Settings", "Renderer", ".asset", new System.Text.Json.Nodes.JsonObject { ["type"] = Types.NameOf(typeof(Star3D.Rendering.Universal.UniversalRendererData)), ["data"] = Json.Block(new Star3D.Rendering.Universal.UniversalRendererData(), SceneFile.AssetRef) }.ToJsonString(Json.Pretty)); GameSettings.now.renderer = Assets.Get(p.GuidOf(f)) as Star3D.Rendering.Universal.UniversalRendererData; p.SaveSettings(); } EditorState.SelectFile(p.PathOf(GameSettings.now.renderer.guid)); m.Show("Inspector"); }
    /// Gravity, layer names and which layers touch each other.
    /// The names of the drawing layers, from back to front.
    public static void Sorting(Action done) { var p = new StackPanel { Margin = new(6, 4, 6, 16) }; void Save() { Project.Current.StorePhysics(); } void Fill() { p.Children.Clear(); for (int i = 0; i < SortingLayer.names.Count; i++) { int k = i; var g = new Grid { ColumnDefinitions = new("*,Auto,Auto,Auto"), MinHeight = S.Hit, Margin = new(4, 1) }; Control n = k == 0 ? Ui.Text("Default", 14) : Ui.Input(SortingLayer.names[k], v => { if (!string.IsNullOrWhiteSpace(v)) { SortingLayer.names[k] = v.Trim(); Save(); } }); if (k == 0) n.Margin = new(10, 0); g.Children.Add(n); void B(int c, string ic, string t, bool off, Action a) { var b = new Btn(ic, null, () => { a(); Save(); Fill(); }, tip: L.T(t)) { Off = off }; Grid.SetColumn(b, c); g.Children.Add(b); } var l = SortingLayer.names; B(1, "chevron-up", "Move up", k < 2, () => (l[k - 1], l[k]) = (l[k], l[k - 1])); B(2, "chevron-down", "Move down", k == 0 || k == l.Count - 1, () => (l[k + 1], l[k]) = (l[k], l[k + 1])); B(3, "trash-2", "Delete", k == 0, () => l.RemoveAt(k)); p.Children.Add(g); } p.Children.Add(new Btn("plus", L.T("Add layer"), () => { SortingLayer.names.Add("Layer " + SortingLayer.names.Count); Save(); Fill(); }, true) { Margin = new(8, 8), HorizontalAlignment = HorizontalAlignment.Left }); var t = Ui.Text(L.T("Layers lower in the list are drawn in front."), 13, C.Dim); t.Margin = new(10, 4); p.Children.Add(t); } Fill(); Ui.Sheet(L.T("Sorting layers"), Ui.Scroll(p), closed: done); }
    public static void Game(Main m) => ProjectPages.Open(m);
    public static void Scene(Main m)
{
    SceneRender rs = EditorState.Scene.render;
    StackPanel stackPanel = new StackPanel
    {
        Margin = new Thickness(0.0, 4.0, 0.0, 16.0)
    };
    StackPanel body = new StackPanel();
    stackPanel.Children.Add(body);
    Fill();
    Ui.Sheet(L.T("Scene settings"), Ui.Scroll(stackPanel), null, tall: false, () =>
    {
        m.Insp.Build();
    });
    void Fill()
    {
        m.View.Redraw();
        body.Children.Clear();
        m.Insp.Drop();
        bool grad = rs.sky == SkyType.Gradient;
        bool pan = rs.sky == SkyType.Panorama;
        Part("Sky", (string n) =>
        {
            if (n == "sky")
            {
                goto IL_0083;
            }
            if (rs.sky == SkyType.Material) return n == "skyMaterial";
            if (n == "skyMaterial") return false;
            if (grad)
            {
                switch (n)
                {
                case "skyColor":
                case "horizonColor":
                case "groundColor":
                    goto IL_0083;
                }
            }
            if (!grad)
            {
                switch (n)
                {
                case "skyRotation":
                case "skyExposure":
                case "skyTint":
                    goto IL_0083;
                }
            }
            int num = ((pan && n == "skyTexture") ? 1 : 0);
            goto IL_0084;
            IL_0083:
            num = 1;
            goto IL_0084;
            IL_0084:
            bool flag = (byte)num != 0;
            if (!flag)
            {
                bool flag2 = !grad && !pan;
                if (flag2)
                {
                    bool flag3;
                    switch (n)
                    {
                    case "skyFront":
                    case "skyBack":
                    case "skyLeft":
                    case "skyRight":
                    case "skyUp":
                    case "skyDown":
                        flag3 = true;
                        break;
                    default:
                        flag3 = false;
                        break;
                    }
                    flag2 = flag3;
                }
                flag = flag2;
            }
            return flag;
        });
        Part("Light", (string n) =>
        {
            bool flag;
            switch (n)
            {
            case "ambientMode":
            case "ambientIntensity":
            case "reflectionIntensity":
            case "defaultReflectionMode":
            case "reflectionBounces":
            case "exposure":
            case "filmic":
                flag = true;
                break;
            default:
                flag = false;
                break;
            }
            return flag || (n == "customReflection" && rs.defaultReflectionMode == DefaultReflectionMode.Custom) || (n == "ambientSky" && rs.ambientMode != AmbientMode.Skybox) || ((n == "ambientEquator" || n == "ambientGround") && rs.ambientMode == AmbientMode.Trilight);
        });
        Part("Fog", (string n) =>
        {
            if (!(n == "fog") && (!rs.fog || (!(n == "fogColor") && !(n == "fogMode"))))
            {
                if (rs.fog)
                {
                    if (rs.fogMode != FogMode.Linear)
                    {
                        return n == "fogDensity";
                    }
                    if (!(n == "fogStart"))
                    {
                        return n == "fogEnd";
                    }
                    return true;
                }
                return false;
            }
            return true;
        });
    }
    void Part(string title, Func<string, bool> pick)
    {
        TextBlock textBlock = Ui.Text(L.T(title), 14.0, null, wrap: true, FontWeight.DemiBold);
        textBlock.Margin = new Thickness(12.0, 10.0, 12.0, 2.0);
        body.Children.Add(textBlock);
        body.Children.Add(m.Insp.Rows(rs, () =>
        {
            Dispatcher.UIThread.Post(Fill);
        }, pick));
    }
}
    public static void Scenes(Main m) { var p = new StackPanel { Margin = new(6, 4) }; Control top = null; void Fill() { p.Children.Clear(); var l = SceneManager.buildScenes; for (int i = 0; i < l.Count; i++) { int k = i; var g = new Grid { ColumnDefinitions = new("Auto,*,Auto,Auto,Auto"), MinHeight = S.Hit }; g.Children.Add(new Border { MinWidth = 32, Child = Ui.Text(k.ToString(), 14, C.Dim), Padding = new(10, 0) }); var t = Ui.Text(Path.GetFileNameWithoutExtension(l[k]), 14.5, wrap: false); Grid.SetColumn(t, 1); g.Children.Add(t); void B(int c, string ic, string n, bool off, Action a) { var b = new Btn(ic, null, () => { a(); Project.Current.SaveSettings(); Fill(); }, tip: L.T(n)) { Off = off }; Grid.SetColumn(b, c); g.Children.Add(b); } B(2, "chevron-up", "Move up", k == 0, () => (l[k - 1], l[k]) = (l[k], l[k - 1])); B(3, "chevron-down", "Move down", k == l.Count - 1, () => (l[k + 1], l[k]) = (l[k], l[k + 1])); B(4, "trash-2", "Delete", false, () => l.RemoveAt(k)); p.Children.Add(g); } } Fill(); top = Ui.Sheet(L.T("Scenes in the game"), Ui.Scroll(p), [new Btn("plus", L.T("Add open scene"), () => { var s = EditorState.ScenePath; if (s != null && !SceneManager.buildScenes.Contains(s)) { SceneManager.buildScenes.Add(s); Project.Current.SaveSettings(); Fill(); } }, true)]); }
}
