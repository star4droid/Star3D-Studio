using Avalonia; using Avalonia.Controls; using Avalonia.Layout; using Avalonia.Media; using Avalonia.Threading; using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json.Nodes; using Avalonia.Controls.Shapes;
namespace Star3D.Editor;
using Grid = Avalonia.Controls.Grid;
/// Import settings of a model file, with the model itself shown in the scene view while it is selected.
sealed class ModelInspector : UserControl {
    readonly Main main; readonly ModelAsset asset; readonly string rel; readonly InspectorPanel insp; readonly StackPanel body = new(); readonly WrapPanel foot = new() { ItemSpacing = 8, LineSpacing = 6, Margin = new(12, 4) }; ModelSettings s; static string tab = "Model"; bool dirty; readonly GameObject dummy; AnimationClip playing;
    public ModelInspector(Main m, ModelAsset a, string rel, InspectorPanel i)
{
    ModelInspector modelInspector = this;
    main = m;
    asset = a;
    this.rel = rel;
    insp = i;
    s = Copy(a.settings);
    dummy = SceneFile.Dummy(a.Root);
    StackPanel stackPanel = new StackPanel();
    Avalonia.Controls.Grid h = new Avalonia.Controls.Grid
    {
        ColumnDefinitions = new ColumnDefinitions("*,Auto"),
        RowDefinitions = new RowDefinitions("Auto,Auto"),
        Margin = new Thickness(12.0, 6.0, 6.0, 2.0)
    };
    h.Children.Add(Ui.Text(System.IO.Path.GetFileName(rel), 16.0, null, wrap: true, FontWeight.DemiBold));
    Btn add = new Btn("plus", L.T("Add to scene"), () =>
    {
        modelInspector.Stop();
        modelInspector.main.PlacePrefab(modelInspector.asset);
    }, primary: true);
    add.HorizontalAlignment = HorizontalAlignment.Left;
    h.Children.Add(add);
    h.SizeChanged += (object? _, SizeChangedEventArgs _) =>
    {
        Fit();
    };
    Fit();
    stackPanel.Children.Add(h);
    if (a.problem != null)
    {
        TextBlock textBlock = Ui.Text(a.problem.IndexOf(": ") is > 0 and var cut ? L.T(a.problem[..cut]) + ": " + a.problem[(cut + 2)..] : a.problem, 13.5, C.Warn);
        textBlock.Margin = new Thickness(12.0, 4.0);
        stackPanel.Children.Add(textBlock);
    }
    WrapPanel tabs = new WrapPanel
    {
        Margin = new Thickness(8.0, 4.0),
        ItemSpacing = 4.0,
        LineSpacing = 4.0
    };
    (string, string)[] array = new (string, string)[5]
    {
        ("Model", "box"),
        ("Rig", "person-standing"),
        ("Animation", "film"),
        ("Materials", "palette"),
        ("Parts", "layers")
    };
    for (int num = 0; num < array.Length; num++)
    {
        (string, string) tuple = array[num];
        string item = tuple.Item1;
        string item2 = tuple.Item2;
        string k = item;
        tabs.Children.Add(new Btn(item2, L.T(item), () =>
        {
            tab = k;
            foreach (Btn item3 in tabs.Children.OfType<Btn>())
            {
                item3.Selected = item3.Command == L.T(k);
            }
            modelInspector.Fill();
        })
        {
            Selected = (tab == item),
            Padding = new Thickness(10.0, 4.0)
        });
    }
    stackPanel.Children.Add(tabs);
    stackPanel.Children.Add(foot);
    stackPanel.Children.Add(body);
    Content = stackPanel;
    Fill();
    Look(null);
    DetachedFromVisualTree += (object? _, VisualTreeAttachmentEventArgs _) =>
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (EditorState.SelectedFile != rel)
            {
                modelInspector.main.View.Look(null);
            }
        });
    };
    void Fit()
    {
        bool flag = h.Bounds.Width < S.Pt(330.0);
        Avalonia.Controls.Grid.SetColumn(add, (!flag) ? 1 : 0);
        Avalonia.Controls.Grid.SetColumnSpan(add, (!flag) ? 1 : 2);
        Avalonia.Controls.Grid.SetRow(add, flag ? 1 : 0);
        Avalonia.Controls.Grid.SetColumnSpan(h.Children[0], (!flag) ? 1 : 2);
    }
}
    static ModelSettings Copy(ModelSettings s) { var n = new ModelSettings(); Json.Fill(n, Json.Block(s, SceneFile.AssetRef), (j, t) => Assets.Get((string)j["guid"], t)); return n; }
    void Look(AnimationClip c) { playing = c; main.View.Look(new() { root = dummy, clip = c, name = rel, loop = true }); } void Stop() => main.View.Look(null); void Touch() { dirty = true; Foot(); }
    void Foot() { foot.Children.Clear(); if (!dirty) return; foot.Children.Add(new Btn("check", L.T("Apply"), Apply, true)); foot.Children.Add(new Btn("undo-2", L.T("Undo change"), () => { s = Copy(asset.settings); dirty = false; Fill(); }, back: C.Raised)); } bool putting; async void Apply() { if (putting) return; putting = true; try { dirty = false; await Project.Current.ReimportAsync(rel, s); EditorState.SelectFile(rel); } finally { putting = false; } }
    void Text(string t, IBrush b = null) { var x = Ui.Text(t, 13.5, b ?? C.Dim); x.Margin = new(12, 6); body.Children.Add(x); } void Head(string t) { var x = Ui.Text(L.T(t), 15, w: FontWeight.SemiBold); x.Margin = new(12, 10, 12, 4); body.Children.Add(x); }
    private void Fill()
{
    body.Children.Clear();
    Foot();
    switch (tab)
    {
    case "Model":
        ModelTab();
        break;
    case "Rig":
        RigTab();
        break;
    case "Animation":
        Clips();
        break;
    case "Materials":
        Materials();
        break;
    default:
        Parts();
        break;
    }
}
    void Pick(string label, Func<string> get, Action<string> set, bool warn = false) { Btn b = null; string Name(string v) => string.IsNullOrEmpty(v) ? L.T("None") : v[(v.LastIndexOf('/') + 1)..]; b = new Btn("chevron-down", Name(get()), () => { var l = new List<(string, string, string, Action)> { (L.T("None"), "", "x", () => Put("")) }; void Go(Transform t, string p, int d) { foreach (Transform k in t) { var q = p == "" ? k.name : p + "/" + k.name; l.Add((new string(' ', Math.Min(d, Ui.Narrow ? 5 : 12)) + (k.name.StartsWith("mixamorig:") ? k.name[10..] : k.name), "", "bone", () => Put(q))); Go(k, q, d + 1); } } Go(asset.Root.transform, "", 0); Picker.List(label, l); }, back: C.Raised, tip: label); void Put(string v) { set(v); b.Label.Text = Name(v); Touch(); } body.Children.Add(new Row(Ui.Text(label, 14, warn ? C.Warn : C.Dim), b, 140)); }
    /// Which bone is which part of the body.
    private void Human()
{
    Avatar avatar = asset.avatar;
    bool flag = asset.settings.rig == ModelRig.Humanoid && avatar != null;
    if (s.avatarFrom == AvatarSource.CopyFromOtherAvatar)
    {
        return;
    }
    if (!flag)
    {
        Text(L.T("Apply to find the parts of the body."));
    }
    else if (avatar.isHuman)
    {
        Text(L.T("This model is a humanoid: any humanoid animation can play on it."), C.Accent);
    }
    else
    {
        Text(avatar.problem ?? "", C.X);
    }
    body.Children.Add(new Btn("person-standing", L.T("Configure..."), async () =>
    {
        if (dirty)
        {
            dirty = false;
            await Project.Current.ReimportAsync(rel, s);
        }
        ModelAsset modelAsset = (Assets.Get(Project.Current.GuidOf(rel)) as ModelAsset) ?? asset;
        _ = modelAsset.Root;
        if (modelAsset.avatar == null)
        {
            Ui.Toast(L.T("This model has no bones."));
        }
        else
        {
            insp.HoldFor = rel;
            insp.Hold = new AvatarPanel(main, modelAsset, rel, modelAsset.settings, insp, (ModelSettings _) =>
            {
            });
            EditorState.SelectFile(rel);
            insp.Build();
            insp.Hold?.Begin();
        }
    }, primary: true)
    {
        Margin = new Thickness(12.0, 6.0),
        HorizontalAlignment = HorizontalAlignment.Left
    });
}
    private void Clips()
{
    SetAgain("importAnimation");
    (string name, float length)[] takes = asset.source.anims.Select((ModelData.Anim a) => (name: Take(a.name), length: a.length)).ToArray();
    if (takes.Length == 0)
    {
        Text(L.T("There is no animation in this file."));
    }
    else
    {
        if (!s.importAnimation)
        {
            return;
        }
        if (s.clips.Count == 0)
        {
            foreach (AnimationClip c in asset.Parts.Values.OfType<AnimationClip>())
            {
                s.clips.Add(new ClipSettings
                {
                    name = c.name,
                    take = (takes.Any(((string name, float length) t) => t.name == c.name) ? c.name : takes[0].name),
                    end = c.length
                });
            }
        }
        Set("resampleCurves");
        SetAgain("animationCompression");
        if (s.animationCompression != AnimationCompression.Off)
        {
            Set("rotationError", "positionError", "scaleError");
            Text(L.T("Rotation error is in degrees, the others are percentages. Higher errors make smaller clips."));
        }
        Set("removeConstantScaleCurves");
        if (open == null || !s.clips.Contains(open))
        {
            open = s.clips.Find((ClipSettings x) => rel + x.name == openName) ?? s.clips.FirstOrDefault();
        }
        openName = rel + open?.name;
        Head("Clips");
        StackPanel stackPanel = new StackPanel();
        body.Children.Add(stackPanel);
        ClipSettings[] array = s.clips.ToArray();
        foreach (ClipSettings c2 in array)
        {
            Avalonia.Controls.Grid grid = new Avalonia.Controls.Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,Auto"),
                MinHeight = 48.0,
                Margin = new Thickness(8.0, 1.0)
            };
            bool flag = c2 == open;
            Btn btn = new Btn("film", $"{c2.name}  \u2066{((c2.end > c2.start) ? (c2.end - c2.start) : 0f):0.##} s\u2069", () =>
            {
                if (open != c2)
                {
                    open = c2;
                    seen = c2.start;
                    Fill();
                }
            }, primary: false, danger: false, back: flag ? C.Raised : null, tip: c2.name)
            {
                Selected = flag
            };
            btn.Child.HorizontalAlignment = HorizontalAlignment.Stretch;
            grid.Children.Add(btn);
            Btn mo = null;
            mo = new Btn("ellipsis-vertical", null, () =>
            {
                Ui.Menu(mo, new MenuItem2[3]
                {
                    new MenuItem2(L.T("Duplicate"), () =>
                    {
                        ClipSettings clipSettings = Json.Read(Json.Block(c2, SceneFile.AssetRef), new ClipSettings(), null);
                        clipSettings.mask = c2.mask;
                        clipSettings.name += " 2";
                        s.clips.Add(clipSettings);
                        open = clipSettings;
                        Touch();
                        Fill();
                    }, "copy-plus"),
                    new MenuItem2(L.T("Save as a project clip"), () =>
                    {
                        Extract(c2.name);
                    }, "download"),
                    new MenuItem2(L.T("Delete"), () =>
                    {
                        s.clips.Remove(c2);
                        Touch();
                        Fill();
                    }, "trash-2", Checked: false, s.clips.Count == 1, Danger: true)
                }, c2.name);
            }, primary: false, danger: false, L.T("Actions"));
            Avalonia.Controls.Grid.SetColumn(mo, 1);
            grid.Children.Add(mo);
            stackPanel.Children.Add(grid);
        }
        body.Children.Add(new Btn("plus", L.T("Add clip"), () =>
        {
            ClipSettings item = new ClipSettings
            {
                name = takes[0].name + " " + s.clips.Count,
                take = takes[0].name,
                end = takes[0].length
            };
            s.clips.Add(item);
            open = item;
            Touch();
            Fill();
        }, primary: false, danger: false, null, C.Raised)
        {
            Margin = new Thickness(12.0, 6.0),
            HorizontalAlignment = HorizontalAlignment.Left
        });
        if (open != null)
        {
            One(open, takes);
        }
    }
}
    
    private void Extract(string name)
{
    AnimationClip animationClip = asset.Parts.Values.OfType<AnimationClip>().FirstOrDefault((AnimationClip x) => x.name == name);
    if (animationClip == null)
    {
        Ui.Toast(L.T("Apply first"));
    }
    else
    {
        Ui.Toast(Project.Current.CreateFile(System.IO.Path.GetDirectoryName(rel).Replace('\\', '/'), string.Concat(animationClip.name.Split(System.IO.Path.GetInvalidFileNameChars())), ".anim", Json.Block(animationClip, SceneFile.AssetRef).ToJsonString()));
    }
}
    private void Materials()
{
    SetAgain("materials");
    if (s.materials == ModelMaterials.None)
    {
        Text(L.T("Every part gets the default material."));
        return;
    }
    Set("sRGBAlbedoColors");
    Material[] array = asset.Parts.Values.OfType<Material>().ToArray();
    int num = asset.Parts.Values.OfType<Texture2D>().Count();
    WrapPanel wrapPanel = new WrapPanel
    {
        Margin = new Thickness(12.0, 6.0),
        ItemSpacing = 8.0,
        LineSpacing = 8.0
    };
    wrapPanel.Children.Add(new Btn("image-down", L.F("Extract textures ({0})", num), () =>
    {
        Out(all: false);
    }, primary: false, danger: false, null, C.Raised)
    {
        Off = (num == 0)
    });
    wrapPanel.Children.Add(new Btn("download", L.F("Extract materials ({0})", array.Length), () =>
    {
        Out(all: true);
    }, primary: false, danger: false, null, C.Raised)
    {
        Off = (array.Length == 0)
    });
    body.Children.Add(wrapPanel);
    Text(L.T("Extracting puts copies in the project, where you can edit them, and the model uses the copies."));
    Head("Remapped materials");
    Set("naming", "search");
    body.Children.Add(new Btn("search", L.T("Search and remap"), Remap, primary: false, danger: false, null, C.Raised)
    {
        Margin = new Thickness(12.0, 4.0),
        HorizontalAlignment = HorizontalAlignment.Left
    });
    Material[] array2 = array;
    foreach (Material material in array2)
    {
        string k = material.name;
        body.Children.Add(insp.Value(k, typeof(Material), () => s.swaps.Find((MaterialSwap x) => x.name == k)?.material, (object v) =>
        {
            s.swaps.RemoveAll((MaterialSwap x) => x.name == k);
            if (v is Material material2)
            {
                s.swaps.Add(new MaterialSwap
                {
                    name = k,
                    material = material2
                });
            }
        }, Touch));
    }
    if (array.Length != 0)
    {
        Text(L.T("Choose a project material to replace one from the file."));
    }
}
    /// Copies the file's materials and pictures into the project and uses the copies.
    
    void Parts() { foreach (var (k, a) in asset.Parts) { var g = new Grid { ColumnDefinitions = new("40,*"), MinHeight = 40 }; g.Children.Add(new Icon(a switch { Mesh => "cuboid", AnimationClip => "film", Material => "palette", Texture2D => "image", _ => "person-standing" }, 18, C.Dim)); var d = a switch { Mesh m => $"{m.vertexCount:N0} v" + (m.blendShapeCount > 0 ? $", {m.blendShapeCount} blend shapes" : ""), AnimationClip c => $"{c.length:0.##} s" + (c.human ? ", humanoid" : ""), Texture2D t => $"{t.width} × {t.height}", _ => "" }; var st = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; st.Children.Add(Ui.Text(a.name, 14, wrap: false)); if (d != "") { var x = Ui.Text("\u200e" + d, 12.5, C.Dim, false); st.Children.Add(x); } Grid.SetColumn(st, 1); g.Children.Add(st); body.Children.Add(g); } }

    private ClipSettings open;

    private static string openName;

    private AnimationClip tried;

    private float seen;

    private string hip
    {
        get
        {
            string text;
            if (asset.settings.rig == ModelRig.Humanoid)
            {
                Avatar avatar = asset.avatar;
                if ((object)avatar != null && avatar.isHuman)
                {
                    text = "#Hips";
                    goto IL_0050;
                }
            }
            text = asset.avatar?.root;
            if (text == null)
            {
                return "";
            }
            goto IL_0050;
            IL_0050:
            return text;
        }
    }

    private bool Rooted => hip != "";

    private void RigTab()
    {
        R((string n) => n == "rig", again: true);
        ModelRig rig = s.rig;
        if (rig == ModelRig.Generic || rig == ModelRig.Humanoid)
        {
            R((string n) => n == "avatarFrom", again: true);
        }
        if (s.rig == ModelRig.Generic && s.avatarFrom == AvatarSource.CreateFromThisModel)
        {
            Pick(L.T("Root node"), () => s.rootBone, (string v) =>
            {
                s.rootBone = v;
            });
            Text(L.T("The bone that carries the whole model along. Its movement becomes root motion."));
        }
        if (s.avatarFrom == AvatarSource.CopyFromOtherAvatar)
        {
            rig = s.rig;
            if (rig == ModelRig.Generic || rig == ModelRig.Humanoid)
            {
                R((string n) => n == "sourceAvatar");
                Text(L.T("Choose the avatar of a model with the same skeleton."));
            }
        }
        if (s.rig == ModelRig.Humanoid)
        {
            Human();
        }
        if (s.rig != ModelRig.None)
        {
            Head("Skin weights");
            R((string n) => n == "maxBones" || n == "minBoneWeight" || n == "stripBones");
            if (s.rig != ModelRig.Legacy)
            {
                Head("Bones");
                int num = asset.avatar?.bones.Count ?? 0;
                Text(L.F("{0} bones", num));
            }
        }
        void R(Func<string, bool> p, bool again = false)
        {
            body.Children.Add(insp.Rows(s, () =>
            {
                Touch();
                if (again)
                {
                    Fill();
                }
            }, p));
        }
    }

    private void Set(params string[] names)
    {
        body.Children.Add(insp.Rows(s, Touch, ((IEnumerable<string>)names).Contains));
    }

    private void SetAgain(params string[] names)
    {
        body.Children.Add(insp.Rows(s, () =>
        {
            Touch();
            Fill();
        }, ((IEnumerable<string>)names).Contains));
    }

    private void ModelTab()
    {
        Head("Scene");
        Set("scale", "convertUnits", "importBlendShapes");
        if (s.importBlendShapes)
        {
            Set("importDeformPercent");
        }
        Set("importVisibility", "importCameras", "importLights", "preserveHierarchy", "sortHierarchyByName");
        Head("Meshes");
        Set("optimizeMesh", "generateColliders");
        SetAgain("generateMeshLods");
        if (s.generateMeshLods)
        {
            Set("discardOddLevels");
            SetAgain("limitLods");
            if (s.limitLods)
            {
                Set("maximumLevels");
            }
        }
        Head("Geometry");
        Set("weldVertices");
        SetAgain("normals");
        if (s.importBlendShapes && s.normals != ModelNormals.None)
        {
            Set("blendShapeNormals");
        }
        if (s.normals == ModelNormals.Calculate)
        {
            Set("normalsMode");
            SetAgain("smoothnessSource");
            if (s.smoothnessSource != SmoothnessSource.None)
            {
                Set("smoothingAngle");
            }
        }
        if (s.normals != ModelNormals.None)
        {
            Set("tangents");
        }
        Set("swapUVs");
        SetAgain("generateLightmapUVs");
        if (s.generateLightmapUVs)
        {
            Set("hardAngle", "packMargin");
        }
        Head("In this file");
        Mesh[] ms = asset.Parts.Values.OfType<Mesh>().ToArray();
        Text(L.F("{0} vertices, {1} triangles, {2} meshes", ms.Sum((Mesh m) => m.vertexCount).ToString("N0"), ((IEnumerable<Mesh>)ms).Sum((Func<Mesh, int>)Tris).ToString("N0"), ms.Length));
        int num = ((ms.Length != 0) ? ms.Max((Mesh m) => m.lods.Length) : 0);
        if (num <= 0)
        {
            return;
        }
        Text(L.F("Lighter copies: {0}", "\u2066" + string.Join(" → ", from i in Enumerable.Range(0, num + 1)
            select ms.Sum((Mesh m) => Tris((i == 0 || m.lods.Length == 0) ? m : m.lods[Math.Min(i, m.lods.Length) - 1])).ToString("N0")) + "\u2069"));
        static int Tris(Mesh m)
        {
            return Enumerable.Range(0, m.subMeshCount).Sum((Func<int, int>)m.TriangleCount);
        }
    }

    private float Long(ClipSettings c)
    {
        return asset.source.anims.FirstOrDefault((ModelData.Anim a) => ((a.name == "") ? "Take" : a.name) == c.take)?.length ?? c.end;
    }

    private string Take(string n)
    {
        if (!(n == ""))
        {
            return n;
        }
        return "Take";
    }

    private void Try(bool look)
    {
        if (open == null)
        {
            return;
        }
        try
        {
            tried = asset.Try(s, open);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            tried = null;
        }
        if (look && tried != null && main.View.Preview != null)
        {
            bool flag = main.View.Preview.playing && main.View.Preview.clip != null;
            float time = main.View.Preview.time;
            Look(tried);
            SceneView.Show_ preview = main.View.Preview;
            if (preview != null)
            {
                preview.time = Mathf.Min(time, tried.length);
                preview.playing = flag;
            }
        }
    }

    private void One(ClipSettings c, (string name, float length)[] takes)
    {
        Head("Clip settings");
        ClipBar bar = null;
        List<Action> lights = new List<Action>();
        Again(new string[1] { "name" });
        if (takes.Length > 1)
        {
            Btn b = null;
            b = new Btn("chevron-down", c.take, () =>
            {
                Ui.Menu(b, takes.Select(((string name, float length) t) => new MenuItem2(t.name, () =>
                {
                    c.take = t.name;
                    c.start = 0f;
                    c.end = t.length;
                    Changed();
                    Fill();
                }, null, c.take == t.name)).ToArray(), L.T("Source take"));
            }, primary: false, danger: false, back: C.Raised, tip: L.T("Source take"));
            body.Children.Add(new Row(Ui.Text(L.T("Source take"), 14.0, C.Dim), b, 140.0));
        }
        Try(look: false);
        AnimationClip animationClip = asset.Try(s, new ClipSettings
        {
            name = "whole",
            take = c.take,
            end = Long(c)
        });
        WrapPanel wrapPanel = new WrapPanel
        {
            Margin = new Thickness(8.0, 4.0),
            ItemSpacing = 6.0,
            LineSpacing = 6.0
        };
        Btn pl = null;
        pl = new Btn("play", null, () =>
        {
            SceneView.Show_ preview = main.View.Preview;
            if (preview != null && (object)preview.clip != null && playing == tried)
            {
                preview.playing = !preview.playing;
                main.View.Redraw();
            }
            else if (tried != null)
            {
                Look(tried);
            }
            Icons();
        }, primary: false, danger: false, L.T("Play"), C.Raised);
        Icons();
        wrapPanel.Children.Add(pl);
        wrapPanel.Children.Add(new Btn("skip-back", null, () =>
        {
            At(0f);
        }, primary: false, danger: false, L.T("To the start"), C.Raised));
        wrapPanel.Children.Add(new Btn("skip-forward", null, () =>
        {
            At(tried?.length ?? 0f);
        }, primary: false, danger: false, L.T("To the end"), C.Raised));
        body.Children.Add(wrapPanel);
        bar = new ClipBar(c, Long(c), animationClip, hip, () =>
        {
            SceneView.Show_ preview = main.View.Preview;
            return (preview == null || (object)preview.clip == null || !(playing == tried)) ? (-1f) : (c.start + preview.time);
        }, (float t) =>
        {
            At(t - c.start);
        }, () =>
        {
            Changed(timing: true);
        });
        body.Children.Add(bar);
        R(new string[2] { "start", "end" });
        body.Children.Add(insp.Value(L.T("Loop Time"), typeof(bool), () => c.loop, (object obj) =>
        {
            c.loop = (bool)obj;
        }, () =>
        {
            Changed();
            Fill();
        }));
        if (c.loop)
        {
            R(new string[1] { "loopPose" });
            Light("Loop match", ((float turn, float height, float place, float pose) g) => g.pose, 6f, 18f);
            R(new string[1] { "cycleOffset" });
        }
        if (Rooted)
        {
            Head("Root Transform Rotation");
            R(new string[1] { "bakeRotation" });
            Light("Loop match", ((float turn, float height, float place, float pose) g) => g.turn, 3f, 12f);
            R(new string[2] { "rotationBasis", "rotationOffset" });
            Head("Root Transform Position (Y)");
            R(new string[1] { "bakeY" });
            if (hip == "#Hips")
            {
                _ = asset.avatar.humanScale;
            }
            float size = ((hip == "#Hips") ? 1f : Mathf.Max(0.01f, (from r in asset.Root.GetComponentsInChildren<Renderer>(includeInactive: true)
                select r.bounds.size.y).DefaultIfEmpty(1f).Max()));
            Light("Loop match", ((float turn, float height, float place, float pose) g) => g.height / size, 0.02f, 0.08f);
            R(new string[2] { "heightBasis", "heightOffset" });
            Head("Root Transform Position (XZ)");
            R(new string[1] { "bakeXZ" });
            Light("Loop match", ((float turn, float height, float place, float pose) g) => g.place / size, 0.03f, 0.12f);
            R(new string[1] { "planeBasis" });
        }
        Head("More");
        if (hip == "#Hips")
        {
            R(new string[1] { "mirror" });
        }
        Again(new string[1] { "additiveReferencePose" });
        if (c.additiveReferencePose)
        {
            R(new string[1] { "additivePoseTime" });
            body.Children.Add(new Btn("clock", L.T("Use the shown moment"), () =>
            {
                SceneView.Show_ preview = main.View.Preview;
                if (preview != null && (object)preview.clip != null)
                {
                    c.additivePoseTime = preview.time;
                    Changed();
                    Fill();
                }
            }, primary: false, danger: false, null, C.Raised)
            {
                Margin = new Thickness(12.0, 4.0),
                HorizontalAlignment = HorizontalAlignment.Left
            });
        }
        Head("Curves");
        Text(L.T("A curve with the name of an Animator parameter sets that parameter while the clip plays. Its time goes from 0 to 1."));
        ClipCurve[] array = c.curves.ToArray();
        foreach (ClipCurve v in array)
        {
            body.Children.Add(insp.Rows(v, () =>
            {
                Changed();
            }, (string _) => true));
            body.Children.Add(new Btn("trash-2", L.T("Remove"), () =>
            {
                c.curves.Remove(v);
                Changed();
                Fill();
            }, primary: false, danger: false, back: C.Raised, tip: L.T("Remove") + " " + v.name)
            {
                Margin = new Thickness(12.0, 2.0, 12.0, 8.0),
                HorizontalAlignment = HorizontalAlignment.Left
            });
        }
        body.Children.Add(new Btn("plus", L.T("Add curve"), () =>
        {
            c.curves.Add(new ClipCurve
            {
                name = "Curve" + ((c.curves.Count == 0) ? "" : (" " + (c.curves.Count + 1)))
            });
            Changed();
            Fill();
        }, primary: false, danger: false, null, C.Raised)
        {
            Margin = new Thickness(12.0, 4.0),
            HorizontalAlignment = HorizontalAlignment.Left
        });
        Head("Events");
        AnimationEvent[] array2 = c.events.OrderBy((AnimationEvent e) => e.time).ToArray();
        foreach (AnimationEvent v2 in array2)
        {
            body.Children.Add(insp.Rows(v2, () =>
            {
                Changed();
            }, (string _) => true));
            body.Children.Add(new Btn("trash-2", L.T("Remove"), () =>
            {
                c.events.Remove(v2);
                Changed();
                Fill();
            }, primary: false, danger: false, back: C.Raised, tip: L.T("Remove") + " " + v2.functionName)
            {
                Margin = new Thickness(12.0, 2.0, 12.0, 8.0),
                HorizontalAlignment = HorizontalAlignment.Left
            });
        }
        body.Children.Add(new Btn("plus", L.T("Add event at the shown moment"), () =>
        {
            List<AnimationEvent> events = c.events;
            AnimationEvent animationEvent = new AnimationEvent
            {
                functionName = "NewEvent"
            };
            SceneView.Show_ preview = main.View.Preview;
            animationEvent.time = ((preview != null && (object)preview.clip != null) ? preview.time : 0f);
            events.Add(animationEvent);
            Changed();
            Fill();
        }, primary: false, danger: false, null, C.Raised)
        {
            Margin = new Thickness(12.0, 4.0),
            HorizontalAlignment = HorizontalAlignment.Left
        });
        Head("Mask");
        Again(new string[1] { "maskFrom" });
        string[] bones;
        if (c.maskFrom == MaskSource.CopyFromOtherMask)
        {
            R(new string[1] { "mask" });
        }
        else
        {
            if (c.maskFrom != MaskSource.CreateFromThisModel)
            {
                return;
            }
            if (hip == "#Hips")
            {
                Text(L.T("Parts that are off keep what they were doing."));
                string[] parts = ClipSettings.Parts;
                foreach (string text in parts)
                {
                    Tick(L.T(InspectorPanel.Nice(text)), "#" + text);
                }
            }
            bones = ((animationClip == null) ? Array.Empty<string>() : (from t in animationClip.tracks
                select t.path into p
                where p != "" && p[0] != '#'
                select p).Distinct().ToArray());
            if (bones.Length != 0)
            {
                Btn item = new Btn("chevron-down", L.F("Transforms: {0}", bones.Length), () =>
                {
                    Ui.Sheet(L.T("Transforms"), Ui.Scroll(Bones()));
                }, primary: false, danger: false, null, C.Raised)
                {
                    Margin = new Thickness(12.0, 4.0)
                };
                body.Children.Add(item);
            }
        }
        void Again(params string[] n)
        {
            body.Children.Add(insp.Rows(c, () =>
            {
                Changed();
                Fill();
            }, ((IEnumerable<string>)n).Contains));
        }
        void At(float t)
        {
            if (!(tried == null))
            {
                if (playing != tried || main.View.Preview?.clip == null)
                {
                    Look(tried);
                }
                SceneView.Show_ preview = main.View.Preview;
                if (preview != null)
                {
                    preview.playing = false;
                    preview.time = Mathf.Clamp(t, 0f, tried.length);
                }
                main.View.Redraw();
                Icons();
                bar.InvalidateVisual();
            }
        }
        Control Bones()
        {
            StackPanel stackPanel = new StackPanel();
            string[] array3 = bones;
            foreach (string b2 in array3)
            {
                stackPanel.Children.Add(insp.Value(new string(' ', Math.Min(b2.Count((char x) => x == '/'), 8) * 2) + b2.Substring(b2.LastIndexOf('/') + 1), typeof(bool), () => !c.masked.Contains(b2), (object obj) =>
                {
                    c.masked.RemoveAll((string x) => x == b2 || x.StartsWith(b2 + "/"));
                    if (!(bool)obj)
                    {
                        c.masked.AddRange(bones.Where((string x) => x == b2 || x.StartsWith(b2 + "/")));
                    }
                }, () =>
                {
                    Changed();
                }));
            }
            return stackPanel;
        }
        void Changed(bool timing = false)
        {
            Touch();
            Try(look: true);
            bar?.InvalidateVisual();
            foreach (Action item2 in lights)
            {
                item2();
            }
        }
        void Icons()
        {
            if (pl != null)
            {
                pl.Child = new Icon(Runs() ? "pause" : "play");
            }
        }
        void Light(string what, Func<(float turn, float height, float place, float pose), float> pick, float good, float bad)
        {
            Ellipse dot = new Ellipse
            {
                Width = 14.0,
                Height = 14.0,
                VerticalAlignment = VerticalAlignment.Center
            };
            TextBlock tx = Ui.Text("", 13.0, C.Dim);
            tx.Margin = new Thickness(8.0, 0.0, 0.0, 0.0);
            Avalonia.Controls.Grid g = new Avalonia.Controls.Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*"),
                Margin = new Thickness(14.0, 2.0, 12.0, 6.0)
            };
            g.Children.Add(dot);
            Avalonia.Controls.Grid.SetColumn(tx, 1);
            g.Children.Add(tx);
            lights.Add(Show);
            Show();
            body.Children.Add(g);
            void Show()
            {
                if (tried == null)
                {
                    g.IsVisible = false;
                }
                else
                {
                    float num2 = pick(tried.LoopGap(hip));
                    Ellipse ellipse = dot;
                    IBrush fill;
                    if (num2 <= good)
                    {
                        fill = C.Accent;
                    }
                    else
                    {
                        fill = ((num2 <= bad) ? C.Warn : C.X);
                    }
                    ellipse.Fill = fill;
                    TextBlock textBlock = tx;
                    string text2 = L.T(what);
                    string k;
                    if (num2 <= good)
                    {
                        k = "good match";
                    }
                    else
                    {
                        k = ((num2 <= bad) ? "close" : "far apart");
                    }
                    textBlock.Text = text2 + ": " + L.T(k);
                }
            }
        }
        void R(params string[] n)
        {
            body.Children.Add(insp.Rows(c, () =>
            {
                Changed();
            }, ((IEnumerable<string>)n).Contains));
        }
        bool Runs()
        {
            SceneView.Show_ preview = main.View.Preview;
            if (preview != null && (object)preview.clip != null)
            {
                return preview.playing;
            }
            return false;
        }
        void Tick(string label, string key)
        {
            body.Children.Add(insp.Value(label, typeof(bool), () => !c.masked.Contains(key), (object obj) =>
            {
                c.masked.Remove(key);
                if (!(bool)obj)
                {
                    c.masked.Add(key);
                }
            }, () =>
            {
                Changed();
            }));
        }
    }

    private void Remap()
    {
        Project pj = Project.Current;
        string text = System.IO.Path.GetDirectoryName(rel).Replace('\\', '/');
        List<string> list = new List<string> { text + "/Materials" };
        if (s.search != MaterialSearch.LocalMaterialsFolder)
        {
            string text2 = text;
            while (text2 != "")
            {
                list.Add(text2 + "/Materials");
                list.Add(text2);
                text2 = (text2.Contains('/') ? text2.Substring(0, text2.LastIndexOf('/')) : "");
            }
        }
        string[] all = Tree("Assets").ToArray();
        int num = 0;
        foreach (Material item in asset.Parts.Values.OfType<Material>())
        {
            Material m = item;
            string text3 = list.Select((string d) => all.FirstOrDefault((string f) => System.IO.Path.GetDirectoryName(f).Replace('\\', '/') == d && Same(f))).FirstOrDefault((string f) => f != null) ?? ((s.search == MaterialSearch.ProjectWide) ? all.FirstOrDefault(Same) : null);
            if (text3 != null && Assets.Get(pj.GuidOf(text3)) is Material material)
            {
                s.swaps.RemoveAll((MaterialSwap x) => x.name == m.name);
                s.swaps.Add(new MaterialSwap
                {
                    name = m.name,
                    material = material
                });
                num++;
            }
            bool Same(string f)
            {
                return string.Equals(System.IO.Path.GetFileNameWithoutExtension(f), m.name, StringComparison.OrdinalIgnoreCase);
            }
        }
        if (num > 0)
        {
            Touch();
            Fill();
        }
        Ui.Toast(L.F("Materials found: {0} of {1}", num, asset.Parts.Values.OfType<Material>().Count()));
        IEnumerable<string> Tree(string f)
        {
            return pj.List(f).SelectMany(((string path, bool folder) x) => (!x.folder) ? ((!x.path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase)) ? Enumerable.Empty<string>() : new string[1] { x.path }) : Tree(x.path));
        }
    }

    private bool taking; async void Out(bool all)
    {
        string folder = System.IO.Path.GetDirectoryName(rel).Replace('\\', '/');
        if (taking) return; taking = true; using var work = Works.Begin(L.T(all ? "Taking out materials" : "Taking out textures")); Project pj = Project.Current;
        Dictionary<Texture2D, string> pics = new Dictionary<Texture2D, string>();
        try { int done = 0, many = asset.Parts.Values.Count(x => x is Texture2D);
        foreach (KeyValuePair<string, Asset> part in asset.Parts)
        {
            part.Deconstruct(out var _, out var value);
            if (value is Texture2D texture2D)
            {
                work.Set(done++ / (float)Math.Max(1, many), texture2D.name); string value2 = pj.Free(folder, Safe(texture2D.name), ".png");
                await Task.Run(() => File.WriteAllBytes(pj.Full(value2), Thumbs.Png(texture2D)));
                pics[texture2D] = value2;
            }
        }
        work.Set(1); await Works.Breathe(); pj.Scan();
        if (!all)
        {
            Ui.Toast(L.T("Saved"));
            return;
        }
        Material[] array = asset.Parts.Values.OfType<Material>().ToArray();
        foreach (Material m in array)
        {
            Material material = new Material(m)
            {
                name = m.name
            };
            material.normalMap = T(material.normalMap, "normal");
            material.occlusionMap = T(material.occlusionMap, "data");
            material.maskMap = T(material.maskMap, "data");
            material.mainTexture = T(material.mainTexture as Texture2D, null);
            material.emissionMap = T(material.emissionMap as Texture2D, null);
            string text = pj.CreateFile(folder, Safe(m.name), ".mat", Json.Block(material, SceneFile.AssetRef).ToJsonString(Json.Pretty));
            s.swaps.RemoveAll((MaterialSwap x) => x.name == m.name);
            s.swaps.Add(new MaterialSwap
            {
                name = m.name,
                material = (Assets.Get(pj.GuidOf(text)) as Material)
            });
        }
        await Works.Breathe(); Apply();
        Ui.Toast(L.T("Saved")); } finally { taking = false; }
        static string Safe(string n)
        {
            return string.Concat(n.Split(System.IO.Path.GetInvalidFileNameChars()));
        }
        Texture2D T(Texture2D x, string type)
        {
            if ((object)x == null || !pics.TryGetValue(x, out var value3))
            {
                return x;
            }
            if (type != null)
            {
                string text2 = pj.Full(value3);
                JsonObject jsonObject = Project.Meta(text2) ?? new JsonObject();
                jsonObject["type"] = type;
                Project.Write(text2 + ".meta", jsonObject.ToJsonString());
            }
            return Assets.Get(pj.GuidOf(value3)) as Texture2D;
        }
    }
}
/// A clip made in the project: how it repeats, its events, and a way into the timeline.
sealed class ClipInspector : UserControl { public ClipInspector(Main main, AnimationClip c, string rel, InspectorPanel insp) { var p = new StackPanel(); void Save() => Project.Current.SaveAsset(c); p.Children.Add(new Btn("film", L.T("Edit on the timeline"), () => main.OpenAnimation(c), true) { Margin = new(12, 6), HorizontalAlignment = HorizontalAlignment.Left }); p.Children.Add(insp.Rows(c, Save, n => n is not ("tracks" or "length" or "human"))); var t = Ui.Text($"\u200e{c.length:0.##} s, {c.tracks.Count} tracks" + (c.human ? ", humanoid" : ""), 13, C.Dim); t.Margin = new(12, 6); p.Children.Add(t); Content = p; } }
