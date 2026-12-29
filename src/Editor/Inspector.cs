using System.Collections; using System.Globalization; using Avalonia; using Avalonia.Controls; using Avalonia.Input; using Avalonia.Interactivity; using Avalonia.Layout; using Avalonia.Media; using Avalonia.Threading; using Avalonia.VisualTree; using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using System.Runtime.InteropServices; using System.Text; using System.Text.Json.Nodes; using System.Text.RegularExpressions; using Star3D.AI; using Star3D.AddressableAssets; using Star3D.Animations; using Star3D.Animations.Rigging; using Star3D.Audio; using Star3D.Cinema; using Star3D.EventSystems; using Star3D.Events; using Star3D.InputSystem; using Star3D.InputSystem.OnScreen; using Star3D.Localization; using Star3D.Localization.Tables; using Star3D.Playables; using Star3D.ProBuilder; using Star3D.Rendering; using Star3D.Rendering.Universal; using Star3D.Splines; using Star3D.Tilemaps; using Star3D.Timeline; using Star3D.U2D; using Star3D.U2D.Animation; using Star3D.UI; using Star3D.UIElements; using Star3D.Video; using TMPro; using UnityEditor;
namespace Star3D.Editor;
using RG = Star3D.Animations.Rigging;
using Grid = Avalonia.Controls.Grid;
using Color = Star3D.Color; using Rect = Avalonia.Rect;
/// A number: type it, or drag its coloured name sideways to change it.
sealed class NumBox : Grid {
    public string Title { set => box.Tag = value; }
    readonly TextBox box; readonly Func<double?> get; readonly Action<double> set; readonly Action begin, end; readonly bool whole; double from; Point at; bool drag, armed; readonly float? lo, hi;
    public NumBox(string tag, IBrush color, Func<double?> get, Action<double> set, Action begin, Action end, bool whole = false, float? lo = null, float? hi = null)
{
    this.get = get;
    this.set = set;
    this.begin = begin;
    this.end = end;
    this.whole = whole;
    this.lo = lo;
    this.hi = hi;
    FlowDirection = FlowDirection.LeftToRight;
    ColumnDefinitions = new ColumnDefinitions("Auto,*");
    MinHeight = 48.0;
    box = Ui.Input(Show(get()), Typed, null, number: true);
    box.Tag = tag;
    box.Padding = new Thickness((tag == null) ? 8 : 4, 8.0, 4.0, 8.0);
    box.BorderThickness = new Thickness(0.0);
    box.MinHeight = 44.0;
    box.Margin = new Thickness(0.0, 1.0, 1.0, 1.0);
    Border border = new Border
    {
        Background = C.Clear,
        MinWidth = ((tag != null) ? 24 : 0),
        Child = ((tag == null) ? null : Ui.Text(tag, 13.0, color, wrap: true, FontWeight.DemiBold)),
        Cursor = new Avalonia.Input.Cursor(StandardCursorType.SizeWestEast),
        Padding = ((tag == null) ? new Thickness(0.0) : new Thickness(8.0, 0.0, 4.0, 0.0))
    };
    Avalonia.Controls.Grid.SetColumn(box, 1);
    Children.Add(new Border
    {
        Background = C.Field,
        CornerRadius = new CornerRadius(6.0),
        BorderBrush = C.Line,
        BorderThickness = new Thickness(1.0),
        [Avalonia.Controls.Grid.ColumnSpanProperty] = 2
    });
    Children.Add(border);
    Children.Add(box);
    Hook(border);
}
    public void Hook(Control grip) { grip.PointerPressed += (_, e) => { armed = true; drag = false; at = e.GetPosition(this); from = get() ?? 0; e.Pointer.Capture(grip); }; grip.PointerMoved += (_, e) => { if (!armed) return; var p = e.GetPosition(this); double dx = p.X - at.X; if (!drag) { if (Math.Abs(p.Y - at.Y) > 12) { armed = false; e.Pointer.Capture(null); return; } if (Math.Abs(dx) < 8) return; drag = true; begin(); at = p; dx = 0; } e.Handled = true; double k = whole ? .1 : Math.Max(.01, Math.Abs(from) * .008); set(Fix(from + dx * k)); Refresh(); }; void Done() { if (drag) end(); drag = armed = false; } grip.PointerReleased += (_, e) => { if (drag) e.Handled = true; Done(); }; grip.PointerCaptureLost += (_, _) => Done(); }
    /// The value with every digit, for typing, and what takes a typed value that a plain number can't hold.
    public Func<string> Full { set => ((Ui.NumField)box).Full = () => get() == null ? "" : value(); } public Func<string, bool> Put;
    double Fix(double v) { if (lo is { } a && v < a) v = a; if (hi is { } b && v > b) v = b; return whole ? Math.Round(v) : drag ? Math.Round(v, 4) : v; } string Show(double? v) => v is not { } d ? "—" : whole ? d.ToString("0", CultureInfo.InvariantCulture) : Math.Abs(d) < 1e-12 ? "0" : Math.Abs(d) >= 1e7 || Math.Abs(d) < 1e-4 ? d.ToString("G6", CultureInfo.InvariantCulture) : Math.Abs(d) < .1 ? ((double)(decimal)Math.Round(d, 3 - (int)Math.Floor(Math.Log10(Math.Abs(d))))).ToString("0.########", CultureInfo.InvariantCulture) : d.ToString("0.####", CultureInfo.InvariantCulture);
    void Typed(string s) { s = string.Concat(s.Select(c => c is >= '٠' and <= '٩' ? (char)(c - '٠' + '0') : c is '٫' or ',' ? '.' : c)); if (Put != null) { begin(); bool took = Put(s); end(); if (took) { Refresh(); return; } } if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v)) { begin(); set(Fix(v)); end(); } Refresh(); } public void Refresh() { if (!box.IsFocused) { var s = Show(get()); if (box.Text != s) box.Text = s; } } }
sealed partial class InspectorPanel : UserControl {
    readonly List<Action> live = new(); readonly DispatcherTimer timer; static readonly HashSet<string> folded = new(); static (Type t, System.Text.Json.Nodes.JsonObject d)? clip; readonly Main main; double keep; bool placing;
    public InspectorPanel(Main m) { main = m; Showing_ = Shown; Carry.On(this, new Spot { Can = (w, _) => ShownFile() == null && !EditorState.Playing && w is string f && Shown().LastOrDefault() is { } g ? Carry.Give(f, g, main).say : null, Drop = (w, _) => { if (Shown().LastOrDefault() is { } g) { Carry.Give((string)w, g, main).run?.Invoke(); Build(); } } }); EditorState.SelectionChanged += Build; EditorState.HierarchyChanged += () => { if (builtFor != Parts()) Build(); }; EditorState.SceneReplaced += Build; EditorState.PlayChanged += Build; EditorState.Restored += Back; timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) }; timer.Tick += (_, _) => { if (IsEffectivelyVisible) Refresh(); }; timer.Start(); Build(); }
    public static string Nice(string n) { if (n.Length > 0 && n[0] == '<' && n.IndexOf('>') is > 1 and var auto) n = n[1..auto]; /* [field: SerializeField] on a property */ n = n.TrimStart('_'); if (n.StartsWith("TMP_")) return "TMP " + Nice(n[4..]); if (n.StartsWith("m_")) n = n[2..]; var b = new System.Text.StringBuilder(); for (int i = 0; i < n.Length; i++) { if (i > 0 && char.IsUpper(n[i]) && (!char.IsUpper(n[i - 1]) || i + 1 < n.Length && char.IsLower(n[i + 1]))) b.Append(' '); b.Append(i == 0 ? char.ToUpperInvariant(n[i]) : n[i]); } return System.Text.RegularExpressions.Regex.Replace(b.ToString().Replace("local Position", "Position"), @"(\d) ?D\b", " $1D").Replace("  ", " "); }
    public static IEnumerable<string> Untranslated()
{
    List<string> l = new List<string>();
    Type[] types = typeof(Types).Assembly.GetTypes();
    foreach (Type type in types)
    {
        if (!type.IsAbstract && (typeof(Component).IsAssignableFrom(type) || typeof(VolumeComponent).IsAssignableFrom(type) || type == typeof(SceneRender) || type == typeof(Material) || typeof(ScriptableObject).IsAssignableFrom(type)))
        {
            T(type);
            if (typeof(Component).IsAssignableFrom(type))
            {
                l.Add(Nice(type.Name));
            }
        }
    }
    return from x in l.Distinct()
        where L.T(x) == x
        select x;
    void T(Type t)
    {
        Field[] array = Field.Of(t);
        foreach (Field field in array)
        {
            if (!field.Hidden)
            {
                l.Add(Nice(field.Name));
                if (field.Type.IsEnum)
                {
                    string[] names = Enum.GetNames(field.Type).Where(n => !field.Type.GetField(n)!.IsDefined(typeof(ObsoleteAttribute), false) && !field.Type.GetField(n)!.IsDefined(typeof(HideInInspector), false)).ToArray();
                    foreach (string n in names)
                    {
                        l.Add(Nice(n));
                    }
                }
            }
        }
    }
}
    static string Label(Field f, object o) => f.Get<InspectorNameAttribute>() is { } a ? L.T(a.displayName) : o == null ? Label(f.Name) : Label(f.Name, o);
    static string Label(string n, object o) => L.Lang == "ar" && o is ParticleSystem && n == "emission" ? "الإطلاق" : L.Lang == "ar" && o is Star3D.InputSystem.PlayerInput && n == "actions" ? "الأوامر" : o is Material && n == "shader" ? L.T("Lighting model") : Label(n);
    private static string Label(string n)
{
    string k;
    switch (n)
    {
    case "swapUVs":
        k = "Swap UVs";
        break;
    case "generateLightmapUVs":
        k = "Generate Lightmap UVs";
        break;
    case "sRGBAlbedoColors":
        k = "sRGB Albedo Colors";
        break;
    case "generateMeshLods":
        k = "Generate Mesh LODs";
        break;
    case "limitLods":
        k = "Limit LODs";
        break;
    case "bakeRotation":
    case "bakeY":
    case "bakeXZ":
        k = "Bake Into Pose";
        break;
    case "rotationBasis":
    case "planeBasis":
    case "heightBasis":
        k = "Based Upon";
        break;
    case "maskFrom":
        k = "Definition";
        break;
    case "minBoneWeight":
        k = "Min Bone Weight";
        break;
    case "localPosition":
        k = "Position";
        break;
    case "localEulerAngles":
        k = "Rotation";
        break;
    case "localScale":
        k = "Scale";
        break;
    case "materialsList":
        k = "Materials";
        break;
    case "sRGB":
        k = "sRGB (Color Texture)";
        break;
    case "nonPowerOfTwo":
        k = "Non-Power of 2";
        break;
    case "createFromGrayscale":
        k = "Create from Grayscale";
        break;
    case "mipMapsPreserveCoverage":
        k = "Mip Maps Preserve Coverage";
        break;
    case "alphaIsTransparency":
        k = "Alpha Is Transparency";
        break;
    case "allowMSAA":
        k = "MSAA";
        break;
    case "usePhysicalProperties":
        k = "Physical Camera";
        break;
    case "sharedMesh":
        k = "Mesh";
        break;
    case "shadowCastingMode":
        k = "Cast shadows";
        break;
    default:
        k = Nice(n);
        break;
    }
    return L.T(k);
}
    /// The rows of the shown object's own fields, so one of them can be made again without the rest.
    readonly Dictionary<(object, string), (Avalonia.Controls.Decorator box, Func<Control> make, List<Action> live, int shape)> made = new();
    void Back(SceneFile.Changes ch) { main.View.Redraw(); if (Locked || ch.heads || EditorState.SelectedFile != null || EditorState.Selection.Length != 1) { Build(); return; } var g = EditorState.Active; foreach (var (c, f) in ch.fields) { if (c.gameObject != g || f == "enabled") continue; if (c is Transform) continue; if (!made.TryGetValue((c, f), out var r) || Shape(c) != r.shape) { Build(); return; } } foreach (var (c, f) in ch.fields) if (made.TryGetValue((c, f), out var r) && c is not Transform) Again((c, f), r); Refresh(); }
    void Again((object, string) key, (Avalonia.Controls.Decorator box, Func<Control> make, List<Action> live, int shape) r) { foreach (var a in r.live) live.Remove(a); int n = live.Count; r.box.Child = r.make(); var mine = live.Skip(n).ToList(); made[key] = (r.box, r.make, mine, r.shape); }
    /// A field that takes a file or an object carried to it.
    Btn Take(Type t, Slot v, Btn b) { Carry.On(b, new Spot { Can = (w, _) => Carry.Fit(w, t) is { } o && o != null ? L.T("Put here") + ": " + o.name : null, Drop = (w, _) => { v.Set(Carry.Fit(w, t)); Build(); } }); return b; }
    /// The objects or the file that stay shown when something else is chosen.
    long[] pin; string pinFile; public bool Locked => pin != null || pinFile != null; GameObject[] Shown() { if (pin == null) return EditorState.Selection; var l = pin.Select(id => EditorState.All().FirstOrDefault(g => g.fileId == id)).Where(g => g != null).ToArray(); if (l.Length == 0) { pin = null; return EditorState.Selection; } return l; } string ShownFile() { if (pin != null) return null; if (pinFile != null && !System.IO.File.Exists(Project.Current.Full(pinFile))) pinFile = null; return pinFile ?? EditorState.SelectedFile; }
    static Asset AssetOf(string rel) => rel == EditorState.SelectedFile ? EditorState.SelectedAsset : Assets.Get(Project.Current.GuidOf(rel));
    ScrollViewer Roll => Content as ScrollViewer ?? (Content as Grid)?.Children.OfType<ScrollViewer>().FirstOrDefault(); Btn LockButton() => new(Locked ? "lock" : "lock-open", null, Lock, tip: L.T(Locked ? "Unlock the inspector" : "Lock the inspector on this")) { Selected = Locked };
    /// While it is locked a line on top says what is held and opens it again.
    Control Held_(Control body, string name) { if (!Locked) { if (ShownFile() != null && body is ScrollViewer { Content: StackPanel { Children.Count: > 0 } sp }) { var first = sp.Children[0]; sp.Children.RemoveAt(0); var row = new Grid { ColumnDefinitions = new("*,Auto"), Children = { first } }; var lb = LockButton(); lb.VerticalAlignment = VerticalAlignment.Top; Grid.SetColumn(lb, 1); row.Children.Add(lb); sp.Children.Insert(0, row); } return body; } var t = Ui.Text(L.T("Locked on") + ": " + name, 13.5, wrap: false); t.TextTrimming = TextTrimming.CharacterEllipsis; t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new(12, 0, 4, 0); var line = new Grid { Background = C.AccentSoft, ColumnDefinitions = new("*,Auto"), Children = { t } }; var b = LockButton(); Grid.SetColumn(b, 1); line.Children.Add(b); var g = new Grid { RowDefinitions = new("Auto,*"), Children = { line } }; Grid.SetRow(body, 1); g.Children.Add(body); return g; }
    void Lock() { if (Locked) { pin = null; pinFile = null; } else if (EditorState.SelectedFile != null) pinFile = EditorState.SelectedFile; else { pin = EditorState.Selection.Select(g => g.fileId).ToArray(); if (pin.Length == 0) pin = null; } Build(); }
    long builtFor; /* which parts the shown objects have */ static Func<GameObject[]> Showing_; static long Parts() { long h = 17; if (Showing_ == null) return h; foreach (var g in Showing_()) foreach (var c in g.GetComponents<Component>()) h = h * 31 + c.GetInstanceID(); return h; }
    public void Build()
{
    if (Hold != null)
    {
        if (EditorState.SelectedFile == HoldFor && !EditorState.Playing)
        {
            if (Roll?.Content != Hold)
            {
                Content = Ui.Scroll(Hold);
            }
            return;
        }
        Hold.Close();
        Hold = null;
    }
    builtFor = Parts();
    live.Clear();
    made.Clear();
    if (Roll is { } scrollViewer && !placing)
    {
        keep = scrollViewer.Offset.Y;
    }
    GameObject[] sel = Shown();
    string file = ShownFile();
    if (file != null)
    {
        Content = Held_(FileView(file), Path.GetFileName(file));
        return;
    }
    if (sel.Length == 0)
    {
        Content = Ui.Empty("sliders-horizontal", L.T("Select an object to see its properties"));
        return;
    }
    StackPanel stackPanel = new StackPanel
    {
        Margin = new Thickness(0.0, 0.0, 0.0, 24.0)
    };
    GameObject a = sel[^1];
    if (EditorState.Playing)
    {
        stackPanel.Children.Add(new Border
        {
            Background = C.AccentSoft,
            Padding = new Thickness(12.0, 6.0),
            Child = Ui.Text(L.T("Changes made while playing are not kept"), 13.0)
        });
    }
    stackPanel.Children.Add(Head(a, sel));
    int n = 0;
    Component[] components = a.GetComponents<Component>().Where(c => (c.hideFlags & HideFlags.HideInInspector) == 0).ToArray();
    foreach (Component c in components)
    {
        Component[] array = ((sel.Length != 1) ? sel.Select((GameObject g) => (from x in g.GetComponents<Component>()
            where x.GetType() == c.GetType()
            select x).ElementAtOrDefault(a.GetComponents<Component>().Take(n).Count((Component x) => x.GetType() == c.GetType()))).ToArray() : new Component[1] { c });
        int num = n;
        n = num + 1;
        if (!array.Any((Component x) => x == null))
        {
            stackPanel.Children.Add(Card(c, array));
        }
    }
    Btn btn = new Btn("plus", L.T("Add component"), () =>
    {
        AddComponent(sel);
    }, primary: true)
    {
        Margin = new Thickness(12.0, 14.0),
        HorizontalAlignment = HorizontalAlignment.Stretch
    };
    stackPanel.Children.Add(btn);
    Type[] array2 = (from type2 in Picker.Often(12)
        where sel[0].GetComponent(type2) == null || (!type2.IsDefined(typeof(DisallowMultipleComponent), inherit: true) && !typeof(Collider).IsAssignableFrom(type2))
        select type2).Take(4).ToArray();
    if (array2.Length != 0)
    {
        btn.Margin = new Thickness(12.0, 14.0, 12.0, 6.0);
        WrapPanel wrapPanel = new WrapPanel
        {
            Margin = new Thickness(12.0, 0.0, 12.0, 14.0),
            ItemSpacing = 6.0,
            LineSpacing = 6.0
        };
        Type[] array3 = array2;
        foreach (Type type in array3)
        {
            Type t = type;
            wrapPanel.Children.Add(new Btn(IconOf(t), Nice(t.Name), () =>
            {
                EditorState.Do(L.T("Add component"), () =>
                {
                    GameObject[] array4 = sel;
                    foreach (GameObject gameObject in array4)
                    {
                        if (gameObject != null)
                        {
                            PresetOps.Usual(gameObject.AddComponent(t));
                        }
                    }
                });
                Picker.Count(t);
                Build();
            }, primary: false, danger: false, null, C.Raised));
        }
        stackPanel.Children.Add(wrapPanel);
    }
    ScrollViewer sc = Ui.Scroll(stackPanel);
    Content = Held_(sc, a.name);
    double y = keep;
    placing = true;
    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
    {
        sc.Offset = new Vector(0.0, y);
        if (Roll == sc)
        {
            placing = false;
        }
    }, DispatcherPriority.Loaded);
}
    void Act(string label, Action a) { EditorState.Do(label, a); Build(); }
    Control Head(GameObject a, GameObject[] sel) { var p = new StackPanel { Background = C.Panel }; var g = new Grid { ColumnDefinitions = new("Auto,*,Auto"), Margin = new(8, 6, 4, 2) }; if (!Locked) { var lk = LockButton(); Grid.SetColumn(lk, 2); g.Children.Add(lk); } var on = Check(() => a.activeSelf, v => EditorState.Do(L.T("Active"), () => { foreach (var x in sel) x.SetActive(v); }), L.T("Active")); g.Children.Add(on); var nm = Ui.Input(sel.Length == 1 ? a.name : $"{a.name} (+{sel.Length - 1})", s => { if (sel.Length == 1 && s.Trim() != "") EditorState.Do(L.T("Rename"), () => a.name = s.Trim()); }, L.T("Name")); nm.IsEnabled = sel.Length == 1; Grid.SetColumn(nm, 1); g.Children.Add(nm); p.Children.Add(g); var w = new WrapPanel { Margin = new(8, 2, 10, 4), ItemSpacing = 4, LineSpacing = 4 }; w.Children.Add(Pick(() => L.T("Tag") + ": " + a.tag, b => { var all = TagList.All; Ui.Menu(b, all.Select(t => new MenuItem2(t, () => Act(L.T("Tag"), () => { foreach (var x in sel) x.tag = t; }), null, a.tag == t)).Append(new(L.T("New tag"), async () => { var s = await Ui.Ask(L.T("New tag"), ""); if (!string.IsNullOrEmpty(s)) { if (Project.Current.Settings["tags"] is not System.Text.Json.Nodes.JsonArray arr) Project.Current.Settings["tags"] = arr = new(); arr.Add(s); Project.Current.SaveSettings(); Act(L.T("Tag"), () => { foreach (var x in sel) x.tag = s; }); } }, "plus")).ToArray(), L.T("Tag")); })); w.Children.Add(Pick(() => L.T("Layer") + ": " + LayerMask.LayerToName(a.layer), b => Ui.Menu(b, Enumerable.Range(0, 32).Where(i => LayerMask.LayerToName(i) != "").Select(i => new MenuItem2(LayerMask.LayerToName(i), () => Act(L.T("Layer"), () => { foreach (var x in sel) x.layer = i; }), null, a.layer == i)).ToArray(), L.T("Layer")))); var st = new Btn(a.isStatic ? "check" : "square", L.T("Static"), null); st.Clicked += () => Act(L.T("Static"), () => { bool v = !a.isStatic; foreach (var x in sel) x.isStatic = v; }); w.Children.Add(st); p.Children.Add(w); if (a.prefabGuid != null && Assets.Get(a.prefabGuid) is PrefabAsset pf) { var q = new WrapPanel { Margin = new(8, 0, 8, 4), ItemSpacing = 4 }; q.Children.Add(new Btn("package", pf.name, () => { main.Show("Project"); EditorState.SelectFile(pf.assetPath); })); if (pf.assetPath.EndsWith(".prefab")) q.Children.Add(new Btn("folder-open", L.T("Open"), () => EditorState.OpenPrefab(pf.assetPath)) { Off = EditorState.Playing }); q.Children.Add(new Btn("sliders-horizontal", L.T("Overrides"), () => OverridesSheet.Open(main, a))); p.Children.Add(q); } return p; }
    Btn Pick(Func<string> text, Action<Btn> open) { Btn b = null; b = new Btn("chevron-down", Ui.Soft(text()), () => open(b), back: C.Raised); live.Add(() => { var s = Ui.Soft(text()); if (b.Label.Text != s) b.Label.Text = s; }); b.Label.TextWrapping = TextWrapping.Wrap; return b; }
     Btn Check(Func<bool?> get, Action<bool> set, string name) => Mark(get, set, name, live); internal static Btn Mark(Func<bool?> get, Action<bool> set, string name, List<Action> live) { Btn b = null; bool? shown = null; void Paint() { var v = get(); if (v == shown && b.Child != null) return; shown = v; b.Child = new Border { Width = 24, Height = 24, CornerRadius = new(5), Background = v == true ? C.Accent : C.Field, BorderBrush = v == true ? C.Accent : C.Dim, BorderThickness = new(1.5), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = v == true ? new Icon("check", 16) : v == null ? new Icon("minimize", 14, C.Dim) : null }; } b = new Btn(null, null, () => { set(!(get() ?? false)); Paint(); }, tip: name); Paint(); live.Add(Paint); return b; }
    public static string IconOf(Type t)
{
    switch (t.Name)
    {
    default:
    {
        string? text = t.Namespace;
        if (text == null || !text.EndsWith("Rigging"))
        {
            break;
        }
        goto case "Rig";
    }
    case "Rig":
    case "RigBuilder":
    case "BoneRenderer":
        return "bone";
    }
    string result;
    if (typeof(Collider).IsAssignableFrom(t))
    {
        result = t.Name switch
        {
            "SphereCollider" => "circle", 
            "WheelCollider" => "circle-dot", 
            "CharacterController" => "person-standing", 
            "CapsuleCollider" => "pill", 
            _ => "box", 
        };
    }
    else
    {
        string text3;
        if (typeof(Collider2D).IsAssignableFrom(t))
        {
            string name = t.Name;
            string text2;
            if (name == "CircleCollider2D")
            {
                text2 = "circle";
            }
            else
            {
                text2 = ((!(name == "CapsuleCollider2D")) ? "square" : "pill");
            }
            text3 = text2;
        }
        else
        {
            string name;
            if (typeof(Effector2D).IsAssignableFrom(t))
            {
                name = "wind";
            }
            else
            {
                string text2;
                if (typeof(Joint).IsAssignableFrom(t) || typeof(Joint2D).IsAssignableFrom(t))
                {
                    text2 = "link-2";
                }
                else
                {
                    string name2 = t.Name;
                    string text4;
                    switch (name2)
                    {
                    case "Rigidbody":
                    case "ArticulationBody":
                        text4 = "weight";
                        break;
                    case "UIDocument":
                        text4 = "app-window";
                        break;
                    case "PlayerInputManager":
                        text4 = "gamepad-2";
                        break;
                    case "ParticleSystem":
                    case "ParticleSystemRenderer":
                        text4 = "sparkles";
                        break;
                    case "LineRenderer":
                    case "TrailRenderer":
                        text4 = "spline";
                        break;
                    case "AudioSource":
                        text4 = "volume-2";
                        break;
                    case "AudioListener":
                        text4 = "headphones";
                        break;
                    case "AudioReverbZone":
                        text4 = "audio-lines";
                        break;
                    case "AudioLowPassFilter":
                    case "AudioEchoFilter":
                    case "AudioChorusFilter":
                    case "AudioReverbFilter":
                    case "AudioDistortionFilter":
                    case "AudioHighPassFilter":
                        text4 = "audio-waveform";
                        break;
                    case "ConstantForce":
                        text4 = "wind";
                        break;
                    case "PlayableDirector":
                        text4 = "clapperboard";
                        break;
                    case "VisualEffect":
                        text4 = "sparkles";
                        break;
                    case "LensFlare":
                        text4 = "aperture";
                        break;
                    case "DecalProjector":
                        text4 = "sticker";
                        break;
                    case "Cloth":
                        text4 = "flag";
                        break;
                    case "LightProbeGroup":
                        text4 = "lightbulb";
                        break;
                    case "SignalReceiver":
                    case "CinemachineImpulseSource":
                    case "CinemachineImpulseListener":
                        text4 = "zap";
                        break;
                    case "SplineAnimate":
                    case "SplineExtrude":
                    case "SplineContainer":
                    case "SplineInstantiate":
                        text4 = "spline";
                        break;
                    case "CinemachineTargetGroup":
                        text4 = "users";
                        break;
                    case "VideoPlayer":
                        text4 = "clapperboard";
                        break;
                    case "PlayerInput":
                        text4 = "gamepad-2";
                        break;
                    case "OnScreenStick":
                        text4 = "joystick";
                        break;
                    case "OnScreenButton":
                        text4 = "circle-dot";
                        break;
                    case "NavMeshSurface":
                        text4 = "map";
                        break;
                    case "NavMeshAgent":
                        text4 = "footprints";
                        break;
                    case "NavMeshObstacle":
                        text4 = "octagon-minus";
                        break;
                    case "NavMeshLink":
                    case "OffMeshLink":
                        text4 = "waypoints";
                        break;
                    case "NavMeshModifier":
                    case "NavMeshModifierVolume":
                        text4 = "layers";
                        break;
                    case "Transform":
                        text4 = "axis-3d";
                        break;
                    case "MeshFilter":
                        text4 = "grid-3x3";
                        break;
                    case "MeshRenderer":
                        text4 = "cuboid";
                        break;
                    case "Light":
                        text4 = "lightbulb";
                        break;
                    case "Camera":
                        text4 = "video";
                        break;
                    default:
                        if (!t.Name.StartsWith("Cinemachine"))
                        {
                            switch (name2)
                            {
                            case "Volume":
                                text4 = "sparkles";
                                break;
                            case "SpriteRenderer":
                                text4 = "image";
                                break;
                            case "TilemapRenderer":
                            case "Tilemap":
                                text4 = "layout-grid";
                                break;
                            case "Grid":
                                text4 = "grid-3x3";
                                break;
                            case "Rigidbody2D":
                                text4 = "weight";
                                break;
                            case "ConstantForce2D":
                                text4 = "wind";
                                break;
                            case "SpriteMask":
                                text4 = "scissors";
                                break;
                            case "SortingGroup":
                                text4 = "layers";
                                break;
                            case "ReflectionProbe":
                                text4 = "globe";
                                break;
                            case "MissingScript":
                                text4 = "triangle-alert";
                                break;
                            case "RectTransform":
                                text4 = "frame";
                                break;
                            case "Canvas":
                            case "CanvasGroup":
                            case "CanvasScaler":
                                text4 = "frame";
                                break;
                            case "Image":
                                text4 = "image";
                                break;
                            case "RawImage":
                                text4 = "images";
                                break;
                            case "TextMeshProUGUI":
                            case "Text":
                                text4 = "type";
                                break;
                            case "Button":
                                text4 = "square-mouse-pointer";
                                break;
                            case "Toggle":
                            case "ToggleGroup":
                                text4 = "toggle-left";
                                break;
                            case "Slider":
                                text4 = "sliders-horizontal";
                                break;
                            case "Scrollbar":
                                text4 = "move-vertical";
                                break;
                            case "ScrollRect":
                                text4 = "scroll-text";
                                break;
                            case "TMP_Dropdown":
                            case "Dropdown":
                                text4 = "list-tree";
                                break;
                            case "TMP_InputField":
                            case "InputField":
                                text4 = "text-cursor-input";
                                break;
                            case "Mask":
                            case "RectMask2D":
                                text4 = "scissors";
                                break;
                            case "EventSystem":
                            case "EventTrigger":
                            case "StandaloneInputModule":
                            case "GraphicRaycaster":
                            case "PhysicsRaycaster":
                            case "InputSystemUIInputModule":
                            case "Physics2DRaycaster":
                                text4 = "mouse-pointer-click";
                                break;
                            case "GridLayoutGroup":
                            case "LayoutElement":
                            case "HorizontalLayoutGroup":
                            case "AspectRatioFitter":
                            case "ContentSizeFitter":
                            case "VerticalLayoutGroup":
                                text4 = "layout-grid";
                                break;
                            default:
                                text4 = (typeof(MonoBehaviour).IsAssignableFrom(t) ? "file-code" : "component");
                                break;
                            }
                        }
                        else
                        {
                            text4 = "video";
                        }
                        break;
                    }
                    text2 = text4;
                }
                name = text2;
            }
            text3 = name;
        }
        result = text3;
    }
    return result;
}
    private Control Card(Component c, Component[] all)
{
    Type t = c.GetType();
    bool flag = !folded.Contains(t.FullName);
    StackPanel stackPanel = new StackPanel
    {
        Margin = new Thickness(0.0, 1.0, 0.0, 0.0)
    };
    Avalonia.Controls.Grid grid = new Avalonia.Controls.Grid
    {
        ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"),
        Background = C.Raised,
        MinHeight = 48.0
    };
    Avalonia.Controls.Grid grid2 = new Avalonia.Controls.Grid
    {
        ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*")
    };
    grid2.Children.Add(new Icon(flag ? "chevron-down" : "chevron-right", 18.0, C.Dim)
    {
        Margin = new Thickness(10.0, 0.0, 4.0, 0.0)
    });
    Icon icon = new Icon(IconOf(t), 18.0, C.Dim)
    {
        Margin = new Thickness(2.0, 0.0, 8.0, 0.0)
    };
    Avalonia.Controls.Grid.SetColumn(icon, 1);
    grid2.Children.Add(icon);
    TextBlock textBlock = Ui.Text((c is MissingScript missingScript) ? (L.T("Missing script") + " (" + missingScript.typeName + ")") : Nice(t.Name), 14.5, null, wrap: true, FontWeight.DemiBold);
    textBlock.Margin = new Thickness(0.0, 4.0);
    textBlock.FontSize = S.Pt(14.5) * Math.Min(1.0, 1.5 / S.Scale);
    Avalonia.Controls.Grid.SetColumn(textBlock, 2);
    grid2.Children.Add(textBlock);
    Btn item = new Btn(null, null, () =>
    {
        if (!folded.Remove(t.FullName))
        {
            folded.Add(t.FullName);
        }
        Build();
    }, primary: false, danger: false, Nice(t.Name))
    {
        Child = grid2,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        Quiet = true
    };
    grid.Children.Add(item);
    if (c is Behaviour || c is Renderer)
    {
        Btn btn = Check(() => (c is Behaviour behaviour) ? behaviour.enabled : ((Renderer)c).enabled, (bool v) =>
        {
            EditorState.Do(Nice(t.Name), () =>
            {
                Component[] array2 = all;
                foreach (Component component in array2)
                {
                    if (component is Behaviour behaviour)
                    {
                        behaviour.enabled = v;
                    }
                    else
                    {
                        ((Renderer)component).enabled = v;
                    }
                }
            }, tree: false);
        }, L.T("Active"));
        Avalonia.Controls.Grid.SetColumn(btn, 1);
        grid.Children.Add(btn);
    }
    Btn more = null;
    more = new Btn("ellipsis-vertical", null, () =>
    {
        Ui.Menu(more, CardMenu(c, all), Nice(t.Name));
    }, primary: false, danger: false, L.T("Actions"));
    Avalonia.Controls.Grid.SetColumn(more, 2);
    grid.Children.Add(more);
    stackPanel.Children.Add(grid);
    if (!flag)
    {
        return stackPanel;
    }
    if (c is MissingScript)
    {
        TextBlock textBlock2 = Ui.Text(L.T("This script is missing or has errors. Its values are kept."), 13.5, C.Warn);
        textBlock2.Margin = new Thickness(12.0, 8.0);
        stackPanel.Children.Add(textBlock2);
        return stackPanel;
    }
    StackPanel stackPanel2 = new StackPanel
    {
        Margin = new Thickness(0.0, 6.0, 0.0, 8.0)
    };
    Navigational(stackPanel2, c, all);
    PlayerCard(stackPanel2, c, all);
    SequenceCard(stackPanel2, c, all);
    PathCard(stackPanel2, c, all);
    LightCard(stackPanel2, c, all);
    EffectCard(stackPanel2, c, all);
    ShapeCard(stackPanel2, c, all);
    RigCard(stackPanel2, c, all);
    Physical(stackPanel2, c, all);
    if (c is Tilemap)
    {
        stackPanel2.Children.Add(new Btn("paintbrush", L.T("Paint tiles"), () =>
        {
            main.Show("Tiles");
        }, primary: true)
        {
            Margin = new Thickness(12.0, 4.0),
            HorizontalAlignment = HorizontalAlignment.Left
        });
    }
    if (all.Length == 1)
    {
        SpriteSkin sk = c as SpriteSkin;
        if ((object)sk != null)
        {
            WrapPanel wrapPanel = new WrapPanel
            {
                Margin = new Thickness(12.0, 4.0),
                ItemSpacing = 8.0,
                LineSpacing = 6.0
            };
            ISceneTool tool = main.View.Tool2;
            BonesTool bt = tool as BonesTool;
            if (bt != null && bt.For(sk))
            {
                bt.changed = null;
                wrapPanel.Children.Add(new Btn("check", L.T("Create bones"), () =>
                {
                    bt.Finish();
                    Build();
                }, primary: true));
                wrapPanel.Children.Add(new Btn("undo-2", L.T("Undo joint"), bt.Undo, primary: false, danger: false, null, C.Raised));
                wrapPanel.Children.Add(new Btn("x", L.T("Cancel"), () =>
                {
                    main.View.Tool2 = null;
                    Build();
                }, primary: false, danger: false, null, C.Raised));
                TextBlock textBlock3 = Ui.Text(L.T("Tap the picture to lay a chain of joints"), 13.0, C.Dim);
                textBlock3.TextWrapping = TextWrapping.Wrap;
                wrapPanel.Children.Add(textBlock3);
            }
            else
            {
                wrapPanel.Children.Add(new Btn("bone", L.T("Draw bones"), () =>
                {
                    main.View.Tool2 = new BonesTool(main, sk);
                    Build();
                }, primary: true));
                if (sk.boneTransforms.Length != 0)
                {
                    wrapPanel.Children.Add(new Btn("link", L.T("Bind here"), () =>
                    {
                        Act(L.T("Bind here"), sk.Bind);
                    }, primary: false, danger: false, back: C.Raised, tip: L.T("Takes the bones as they stand now as the rest pose")));
                    wrapPanel.Children.Add(new Btn("trash-2", L.T("Remove bones"), () =>
                    {
                        Act(L.T("Remove bones"), () =>
                        {
                            Transform[] boneTransforms = sk.boneTransforms;
                            foreach (Transform transform in boneTransforms)
                            {
                                if (transform != null)
                                {
                                    Object.DestroyImmediate(transform.gameObject);
                                }
                            }
                            sk.boneTransforms = Array.Empty<Transform>();
                            sk.bindPoses = Array.Empty<SpriteSkin.Matrix4x4Row>();
                            sk.rootBone = null;
                        });
                    }, primary: false, danger: false, null, C.Raised));
                }
            }
            stackPanel2.Children.Add(wrapPanel);
        }
    }
    if (all.Length == 1 && PointsTool.Fits(c))
    {
        WrapPanel wrapPanel2 = new WrapPanel
        {
            Margin = new Thickness(12.0, 4.0),
            ItemSpacing = 8.0,
            LineSpacing = 6.0
        };
        bool ed = main.View.Tool2 is PointsTool pointsTool && pointsTool.For(c);
        wrapPanel2.Children.Add(new Btn("pencil", L.T(ed ? "Done" : "Edit points"), () =>
        {
            if (!ed && c is ShadowCaster2D { shapePath: { } shapePath } && shapePath.Length == 0)
            {
                EditorState.Do(L.T("Edit points"), () =>
                {
                    PointsTool.Seed(c);
                });
            }
            main.View.Tool2 = (ed ? null : new PointsTool(main, c));
            Build();
        }, !ed, danger: false, null, ed ? C.Raised : null));
        if (ed)
        {
            wrapPanel2.Children.Add(new Btn("trash-2", L.T("Delete point"), () =>
            {
                (main.View.Tool2 as PointsTool)?.Delete();
            }, primary: false, danger: false, null, C.Raised));
        }
        if (ed && c is SpriteShapeController)
        {
            (ShapeTangentMode, string, string)[] array = new (ShapeTangentMode, string, string)[3]
            {
                (ShapeTangentMode.Linear, "Corner", "triangle"),
                (ShapeTangentMode.Continuous, "Smooth", "spline"),
                (ShapeTangentMode.Broken, "Two sides", "git-fork")
            };
            for (int num = 0; num < array.Length; num++)
            {
                var (bm, k, icon2) = array[num];
                wrapPanel2.Children.Add(new Btn(icon2, L.T(k), () =>
                {
                    (main.View.Tool2 as PointsTool)?.Bend(bm);
                }, primary: false, danger: false, null, C.Raised));
            }
        }
        stackPanel2.Children.Add(wrapPanel2);
    }
    if (c is RectTransform)
    {
        RectRows(stackPanel2, all.Cast<RectTransform>().ToArray());
    }
    else
    {
        Object[] o = all;
        UnityEditor.Editor editor = Scripted.For(o);
        if ((object)editor != null)
        {
            stackPanel2.Children.Add(Drawn(editor, Nice(t.Name)));
        }
        else
        {
            object[] targets = all;
            Fields(stackPanel2, targets, t, Nice(t.Name));
        }
    }
    if (c is Star3D.UI.Image image)
    {
        if ((object)image.sprite != null)
        {
            goto IL_0a95;
        }
    }
    else if (c is RawImage { texture: not null })
    {
        goto IL_0a95;
    }
    bool flag2 = false;
    goto IL_0a9d;
    IL_0a9d:
    if (flag2)
    {
        stackPanel2.Children.Add(new Btn("maximize", L.T("Set native size"), () =>
        {
            Act(L.T("Set native size"), () =>
            {
                Component[] array2 = all;
                for (int i = 0; i < array2.Length; i++)
                {
                    ((Graphic)array2[i]).SetNativeSize();
                }
            });
        }, primary: false, danger: false, null, C.Raised)
        {
            Margin = new Thickness(12.0, 4.0),
            HorizontalAlignment = HorizontalAlignment.Left
        });
    }
    if (c is MeshRenderer { sharedMaterial: { } sharedMaterial } && sharedMaterial != null)
    {
        string mg = sharedMaterial.guid;
        if (mg != null && !mg.StartsWith("builtin"))
        {
            stackPanel2.Children.Add(new Btn("palette", L.T("Material") + ": " + sharedMaterial.name, () =>
            {
                EditorState.SelectFile(Project.Current.PathOf(mg));
            }, primary: false, danger: false, null, C.Raised)
            {
                Margin = new Thickness(10.0, 4.0),
                HorizontalAlignment = HorizontalAlignment.Left
            });
        }
    }
    MethodInfo[] methods = t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    foreach (MethodInfo m in methods)
    {
        if (!(m.GetCustomAttributes(typeof(ContextMenu), inherit: true).FirstOrDefault() is ContextMenu contextMenu) || m.GetParameters().Length != 0)
        {
            continue;
        }
        stackPanel2.Children.Add(new Btn(null, contextMenu.name, () =>
                {
                    Scripted.Guard(contextMenu.name, () => m.Invoke(c, null));
                }, primary: false, danger: false, null, C.Raised)
        {
            Margin = new Thickness(10.0, 4.0),
            HorizontalAlignment = HorizontalAlignment.Left
        });
    }
    stackPanel.Children.Add(stackPanel2);
    return stackPanel;
    IL_0a95:
    flag2 = true;
    goto IL_0a9d;
}
    private MenuItem2[] CardMenu(Component c, Component[] all)
{
    Type t = c.GetType();
    GameObject g = c.gameObject;
    int num = g.GetComponents<Component>().ToList().IndexOf(c);
    int num2 = g.GetComponents<Component>().Length;
    bool tr = c is Transform;
    List<MenuItem2> list = new List<MenuItem2>();
    Field[] array = Field.Of(t);
    for (int i = 0; i < array.Length; i++)
    {
        foreach (ContextMenuItemAttribute ci in array[i].Attributes.OfType<ContextMenuItemAttribute>())
        {
            MethodInfo cf = t.GetMethod(ci.function, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if ((object)cf == null)
            {
                continue;
            }
            list.Add(new MenuItem2(ci.name, () =>
            {
                Scripted.Guard(ci.name, () =>
                {
                    cf.Invoke(c, null);
                });
            }, "play"));
        }
    }
    object[] customAttributes = t.GetCustomAttributes(typeof(HelpURLAttribute), inherit: true);
    if (customAttributes != null && customAttributes.Length >= 1)
    {
        object obj = customAttributes[0];
        HelpURLAttribute hu = obj as HelpURLAttribute;
        if (hu != null)
        {
            list.Add(new MenuItem2(L.T("Help"), () =>
            {
                Application.OpenURL(hu.URL);
            }, "circle-help"));
        }
    }
    list.AddRange(Scripted.Menus("CONTEXT/" + t.Name + "/", null, c));
    if (t.Name != "Component")
    {
        list.AddRange(Scripted.Menus("CONTEXT/Component/", null, c));
    }
    if (c is MonoBehaviour)
    {
        string file = Project.Current.AllFiles.FirstOrDefault((string f) => f.EndsWith("/" + t.Name + ".cs"));
        if (file != null)
        {
            list.Add(new MenuItem2(L.T("Edit script"), () =>
            {
                main.OpenCode(file);
            }, "code"));
        }
    }
    list.Add(new MenuItem2(L.T("Copy values"), () =>
    {
        clip = (t, Json.Block(c, SceneFile.AssetRef));
        Ui.Toast(L.T("Copy values"));
    }, "copy"));
    list.Add(new MenuItem2(L.T("Paste values"), () =>
    {
        Act(L.T("Paste values"), () =>
        {
            Component[] array2 = all;
            foreach (Component target in array2)
            {
                JsonObject jsonObject = (JsonObject)clip.Value.d.DeepClone();
                string[] array3 = (from k in jsonObject
                    where k.Value is JsonObject jsonObject2 && jsonObject2["id"] != null && jsonObject2["guid"] == null
                    select k.Key).ToArray();
                foreach (string propertyName in array3)
                {
                    jsonObject.Remove(propertyName);
                }
                Json.Fill(target, jsonObject, Refs);
            }
        });
    }, "clipboard-paste", Checked: false, clip?.t != t));
    if (!tr && c is not MissingScript) { list.Add(new MenuItem2(L.T("Paste as a new component"), () => Act(L.T("Paste as a new component"), () => { var pt = clip.Value.t; foreach (Component x in all) if (x.gameObject.AddComponent(pt) is { } made) { var j = (JsonObject)clip.Value.d.DeepClone(); foreach (var k in j.Where(k => k.Value is JsonObject q && q["id"] != null && q["guid"] == null).Select(k => k.Key).ToArray()) j.Remove(k); Json.Fill(made, j, Refs); } }), "clipboard-paste", Checked: false, clip == null)); }
    if (c is not MissingScript) list.Add(new MenuItem2(L.T("Preset"), null, "sliders-horizontal", Sub: PresetOps.Menu(main, all, () => Build())));
    list.Add(new MenuItem2(L.T("Reset"), () =>
    {
        Act(L.T("Reset"), () =>
        {
            Component[] array2 = all;
            foreach (Component component in array2)
            {
                if (tr)
                {
                    component.transform.localPosition = default;
                    component.transform.localRotation = Quaternion.identity;
                    component.transform.localScale = Vector3.one;
                }
                else
                {
                    Component o = (Component)Activator.CreateInstance(t);
                    Field[] array3 = Field.Of(t);
                    foreach (Field field in array3)
                    {
                        field.Write(component, field.Read(o));
                    }
                    PresetOps.Usual(component);
                }
            }
        });
    }, "rotate-cw", Checked: false, c is MissingScript));
    if (!tr)
    {
        list.Add(new MenuItem2(L.T("Move up"), () =>
        {
            Act(L.T("Move up"), () =>
            {
                g.MoveComponent(c, -1);
            });
        }, "chevron-up", Checked: false, num <= 1));
        list.Add(new MenuItem2(L.T("Move down"), () =>
        {
            Act(L.T("Move down"), () =>
            {
                g.MoveComponent(c, 1);
            });
        }, "chevron-down", Checked: false, num >= num2 - 1));
        list.Add(new MenuItem2(L.T("Remove component"), () =>
        {
            Act(L.T("Remove component"), () =>
            {
                Component[] array2 = all;
                foreach (Component x in array2)
                {
                    Component component = x.gameObject.GetComponents<Component>().FirstOrDefault((Component o) => o != x && o.GetType().GetCustomAttributes(typeof(RequireComponent), inherit: true).Cast<RequireComponent>()
                        .Any((RequireComponent r) => r.types.Any((Type q) => q.IsInstanceOfType(x))));
                    if (component != null)
                    {
                        Ui.Toast(L.F("{0} needs it", Nice(component.GetType().Name)));
                    }
                    else
                    {
                        Object.DestroyImmediate(x);
                    }
                }
            });
        }, "trash-2", Checked: false, Off: false, Danger: true));
    }
    return list.ToArray();
}
    static Object Refs(System.Text.Json.Nodes.JsonNode n, Type t) { var a = Assets.Get((string)n["guid"], t); return a is PrefabAsset p ? typeof(Component).IsAssignableFrom(t) ? p.Root.GetComponent(t) : p.Root : t.IsInstanceOfType(a) ? a : null; }
    void Fields(Panel into, object[] targets, Type t, string label, Func<string, bool> pick = null) { foreach (var f in Field.Of(t)) { if (f.Hidden || pick != null && !pick(f.Name) || Idle(targets[0], f.Name)) continue; foreach (var h in f.Attributes.OfType<HeaderAttribute>()) into.Children.Add(new TextBlock { Text = L.T(h.header), FontWeight = FontWeight.SemiBold, FontSize = S.Pt(14), LineHeight = S.Pt(14) * 1.65, Foreground = C.Text, Margin = new(12, 10, 12, 2), TextWrapping = TextWrapping.Wrap }); if (f.Get<SpaceAttribute>() is { } sp) into.Children.Add(new Border { Height = sp.height }); foreach (var de in UnityEditor.DecoratorDrawer.For(f.Info)) into.Children.Add(new FormView(main, this, de.Draw, "Decoration")); var v = new Slot(() => targets.Select(f.Read), (x, whole) => { int shape = Shape(targets[0]); foreach (var o in targets) { f.Write(o, whole ? x : Copy(x, f.Type)); if (o is Component c) Runtime.Validate(c); } EditorState.Touch(); main.View.Redraw(); if (Shape(targets[0]) != shape) Dispatcher.UIThread.Post(Build); }, f.Type, f, label); if (targets.Length == 1 && targets[0] is Component own) { int at = live.Count; var row = new Avalonia.Controls.Decorator(); Control One() => Make(Label(f, targets[0]), v); row.Child = One(); made[(own, f.Name)] = (row, One, live.Skip(at).ToList(), Shape(own)); into.Children.Add(Marked(row, own, f, v)); } else into.Children.Add(Make(Label(f, targets[0]), v)); } if (targets[0] is Material or ScriptableObject) { } }
    static object Copy(object v, Type t) { if (v == null || t.IsValueType || v is string or Object) return v; var j = Json.Write(v, t, o => new System.Text.Json.Nodes.JsonObject { ["i"] = o.GetInstanceID() }); var map = new Dictionary<int, Object>(); void Go(object x) { if (x is Object o && o != null) map[o.GetInstanceID()] = o; else if (x is IList l) foreach (var y in l) Go(y); else if (x != null && Field.IsBlock(x.GetType())) foreach (var f in Field.Of(x.GetType())) Go(f.Read(x)); } Go(v); return Json.Read(j, t, null, (n, _) => map.GetValueOrDefault((int)n["i"])); }
    /// One editable value, possibly shared by several selected objects.
    public void Dispose() { timer.Stop(); live.Clear(); }
    /// Another page is about to build its own rows here; Build brings the panel back.
    public void Drop() => live.Clear();
    public void Refresh() { foreach (var a in live.ToArray()) try { a(); } catch (NullReferenceException) { live.Remove(a); /* what this row showed is closed or gone */ } catch (Exception e) when (e is not OutOfMemoryException) { live.Remove(a); Star3D.Debug.LogException(e); } }
    /// Rows for the chosen fields of any settings object.
    static Asset unsaved; static readonly HashSet<string> openSubs = new();
    public Control Rows(object o, Action changed, Func<string, bool> pick = null) { var s = new StackPanel(); int shape = 0; void Fill() { s.Children.Clear(); shape = Shape(o); foreach (var f in Field.Of(o.GetType())) if (!f.Hidden && (pick == null || pick(f.Name)) && f.Attributes.OfType<ShowIfAttribute>().All(a => a.Holds(o))) s.Children.Add(Make(Label(f.Name), new Slot(() => [f.Read(o)], (v, _) => f.Write(o, v), f.Type, f, "") { Saved = () => { changed?.Invoke(); if (Shape(o) != shape) Dispatcher.UIThread.Post(Fill); } })); } Fill(); return s; } public Control Value(string label, Type t, Func<object> get, Action<object> set, Action saved = null) => Make(label, new Slot(() => [get()], (v, _) => set(v), t, null, "") { Saved = saved });
    sealed class Slot(Func<IEnumerable<object>> all, Action<object, bool> set, Type type, Field f, string undo) { public Type Type => type; public Field F => f; public object Get => all().First(); public bool Mixed { get { var l = all().ToArray(); return l.Length > 1 && l.Skip(1).Any(x => !Equals(x, l[0])); } } public Action Saved; public void Raw(object v) => set(v, false); public void Set(object v) { EditorState.Begin(undo); try { set(v, false); } finally { EditorState.End(); Saved?.Invoke(); } } public void Begin() => EditorState.Begin(undo); public void End() { EditorState.End(); Saved?.Invoke(); } public Slot Part(Func<object, object> get, Func<object, object, object> put, Type t) { var me = this; return new Slot(() => all().Select(get), (v, w) => { set(put(me.Get, v), w); }, t, f, undo) { Saved = Saved }; } 
    public (float lo, float hi)? Span;
}
    /// Before a value of an effect: whether the profile sets it at all.
    private Control Ticked(Slot v, Type t, Field f, Control row)
    {
        Avalonia.Controls.Grid g = new Avalonia.Controls.Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        bool On() => v.Get is VolumeComponent c && (f.Read(c) is VolumeParameter p ? p.overrideState : !c.off.Contains(f.Name));
        void Look() { row.IsEnabled = On(); row.Opacity = On() ? 1 : .45; }
        Btn b = Check(() => On(), (bool x) =>
        {
            object o = Copy(v.Get, t) ?? v.Get;
            VolumeComponent c = (VolumeComponent)o;
            if (f.Read(c) is VolumeParameter p) p.overrideState = x;
            else { c.off.Remove(f.Name); if (!x) c.off.Add(f.Name); }
            v.Set(o);
            Look();
        }, L.T("Set by this profile"));
        b.Margin = new Thickness(2, 0, -8, 0);
        b.VerticalAlignment = VerticalAlignment.Top;
        g.Children.Add(b);
        Avalonia.Controls.Grid.SetColumn(row, 1);
        g.Children.Add(row);
        Look();
        return g;
    }

    private Control AllNone(Slot v, Type t)
    {
        StackPanel p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 0), Spacing = 4 };
        foreach (bool on in new[] { true, false })
        {
            bool x = on;
            p.Children.Add(new Btn(null, L.T(x ? "All" : "None"), () =>
            {
                object o = Copy(v.Get, t) ?? v.Get;
                ((VolumeComponent)o).SetAllOverridesTo(x);
                v.Set(o);
                Build();
            }, primary: false, danger: false, L.T(x ? "Set every value" : "Set no value")));
        }
        return p;
    }

    private Control Make(string label, Slot v)
{
    Type t = v.Type;
    Field f = v.F;
    if (typeof(VolumeParameter).IsAssignableFrom(t) && v.Get is VolumeParameter vp)
    {
        // the value inside a parameter, with the limits that its script gave it
        System.Reflection.PropertyInfo q = t.GetProperty("value", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly) ?? t.GetProperties().First(x => x.Name == "value");
        float? lo = t.GetField("min")?.GetValue(vp) is { } a ? Convert.ToSingle(a) : null, hi = t.GetField("max")?.GetValue(vp) is { } z ? Convert.ToSingle(z) : null;
        return Make(label, new Slot(() => new object[1] { q.GetValue(v.Get) }, (object x, bool _) =>
        {
            q.SetValue(v.Get, x);
            v.Raw(v.Get);
        }, q.PropertyType, null, label) { Saved = v.Saved, Span = lo != null && hi != null ? (lo.Value, hi.Value) : null });
    }
    if (f != null && f.ByRef && Field.Element(t) == null)
    {
        return RefRow(label, v);
    }
    TextBlock lab;
    Type el;
    Avalonia.Controls.Grid w;
    bool effect;
    bool sys;
    string key2;
    Icon fold;
    if (!(t == typeof(LocalizedString)))
    {
        Type baseType = t.BaseType;
        if ((object)baseType == null || !baseType.IsGenericType || !(baseType.GetGenericTypeDefinition() == typeof(LocalizedAsset<>)))
        {
            FieldInfo fieldInfo = v.F?.Info;
            if ((object)fieldInfo != null)
            {
                PropertyDrawer dr = Scripted.Drawer(fieldInfo, t);
                if (dr != null)
                {
                    SerializedProperty sp = SerializedProperty.For((Object)(((object)EditorState.Active) ?? ((object)EditorState.SelectedAsset)), v.F.Name, t, () => v.Get, (object x) =>
                    {
                        v.Raw(x);
                    }, v.F);
                    if (dr.GetType().GetMethod("CreatePropertyGUI")?.DeclaringType != typeof(PropertyDrawer)) { Star3D.UIElements.VisualElement made = null; try { made = dr.CreatePropertyGUI(sp); } catch (Exception ex) { Debug.LogException(ex); } if (made != null) { var pg = new Star3D.UIElements.EditorPanel(); pg.root.Add(made); UnityEditor.UIElements.BindingExtensions.Bind(made, sp.serializedObject); return new PageView(main, pg, true, true) { Margin = new(8, 2) }; } }
                    return new FormView(main, this, () =>
                    {
                        dr.Draw(sp, new GUIContent(label));
                    }, label) { Margin = new Thickness(6.0, 0.0, 8.0, 0.0) };
                }
            }
            lab = Ui.Text(label, 14.0, C.Dim);
            TooltipAttribute tooltipAttribute = v.F?.Get<TooltipAttribute>();
            if (tooltipAttribute != null)
            {
                ToolTip.SetTip(lab, tooltipAttribute.tooltip);
            }
            if (t == typeof(int))
            {
                Control control = NavRow(label, v, R);
                if (control != null)
                {
                    return control;
                }
            }
            if (t == typeof(string))
            {
                Control control2 = ControlRow(label, v, R) ?? PlayerRow(label, v, R);
                if (control2 != null)
                {
                    return control2;
                }
            }
            if (t == typeof(bool))
            {
                return R(new Border
                {
                    Child = Check(() => (!v.Mixed) ? new bool?((bool)v.Get) : ((bool?)null), (bool x) =>
                    {
                        v.Set(x);
                    }, label),
                    HorizontalAlignment = HorizontalAlignment.Left
                }, 48.0);
            }
            if (t == typeof(int))
            {
                string text = v.F?.Name;
                if (text != null && text.EndsWith("ortingLayerID"))
                {
                    return R(Pick(() => SortingLayer.IDToName((int)v.Get), (Btn anchor) =>
                    {
                        Ui.Menu(anchor, SortingLayer.names.Select((string text2, int i) => new MenuItem2(text2, () =>
                        {
                            v.Set(i);
                        }, null, i == (int)v.Get)).Concat(new MenuItem2[2]
                        {
                            null,
                            new MenuItem2(L.T("Edit layers"), () =>
                            {
                                Settings.Sorting(Build);
                            }, "settings")
                        }).ToArray(), label);
                    }));
                }
            }
            if (t == typeof(uint) && v.F?.Name == "renderingLayerMask")
            {
                return R(Pick(() =>
                {
                    uint m = (uint)v.Get;
                    return (m != uint.MaxValue) ? ((m != 0) ? string.Join(", ", from i in Enumerable.Range(0, 32)
                        where (m & (uint)(1 << i)) != 0
                        select L.F("Light layer {0}", i)) : L.T("Nothing")) : L.T("Everything");
                }, (Btn anchor) =>
                {
                    uint m = (uint)v.Get;
                    Ui.Menu(anchor, new MenuItem2[3]
                    {
                        new MenuItem2(L.T("Nothing"), () =>
                        {
                            v.Set(0u);
                        }),
                        new MenuItem2(L.T("Everything"), () =>
                        {
                            v.Set(uint.MaxValue);
                        }),
                        null
                    }.Concat(from i in Enumerable.Range(0, 32)
                        select new MenuItem2(L.F("Light layer {0}", i), () =>
                        {
                            v.Set((uint)v.Get ^ (uint)(1 << i));
                        }, null, (m & (uint)(1 << i)) != 0)).ToArray(), label);
                }));
            }
            if (t == typeof(float) || t == typeof(double) || (t.IsPrimitive && t != typeof(char)))
            {
                bool whole = t != typeof(float) && t != typeof(double);
                (float, float)? span = v.Span;
                RangeAttribute rangeAttribute;
                if (!span.HasValue)
                {
                    rangeAttribute = v.F?.Get<RangeAttribute>();
                }
                else
                {
                    (float, float) valueOrDefault = span.GetValueOrDefault();
                    rangeAttribute = new RangeAttribute(valueOrDefault.Item1, valueOrDefault.Item2);
                }
                RangeAttribute rangeAttribute2 = rangeAttribute;
                NumBox n = Num(null, C.Dim, (object o) => Convert.ToDouble(o, CultureInfo.InvariantCulture), (object _, double x) => Conv(x), whole, (rangeAttribute2 != null) ? new float?(rangeAttribute2.min) : v.F?.Get<MinAttribute>()?.min, rangeAttribute2?.max);
                if (t == typeof(long) || t == typeof(ulong)) { n.Full = () => Convert.ToString(v.Get, CultureInfo.InvariantCulture); n.Put = s => { if (t == typeof(long) && long.TryParse(s, out var l)) { v.Raw(l); return true; } if (t == typeof(ulong) && ulong.TryParse(s, out var u)) { v.Raw(u); return true; } return false; }; }
                else if (!whole) n.Full = () => v.Get is float f ? f.ToString("G7", CultureInfo.InvariantCulture) : Convert.ToDouble(v.Get, CultureInfo.InvariantCulture).ToString("G15", CultureInfo.InvariantCulture);
                n.Hook(lab);
                lab.Background = C.Clear;
                lab.Padding = new Thickness(0.0, Math.Max(0.0, (40.0 - S.Pt(14.0) * 1.65) / 2.0));
                lab.Cursor = new Avalonia.Input.Cursor(StandardCursorType.SizeWestEast);
                if (rangeAttribute2 == null)
                {
                    return R(n);
                }
                Slide slide = new Slide(rangeAttribute2.min, rangeAttribute2.max, () => Convert.ToDouble(v.Get, CultureInfo.InvariantCulture), (double x) =>
                {
                    v.Raw(Conv(whole ? Math.Round(x) : Math.Round(x, 3)));
                    n.Refresh();
                }, v.Begin, v.End);
                live.Add(slide.InvalidateVisual);
                Avalonia.Controls.Grid grid = new Avalonia.Controls.Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("*,84"),
                    ColumnSpacing = 8.0
                };
                grid.Children.Add(slide);
                Avalonia.Controls.Grid.SetColumn(n, 1);
                grid.Children.Add(n);
                grid.SizeChanged += (_, e) => { bool slim = e.NewSize.Width < 130; if (slide.IsVisible == !slim) return; slide.IsVisible = !slim; grid.ColumnDefinitions = new ColumnDefinitions(slim ? "0,*" : "*,84"); grid.ColumnSpacing = slim ? 0 : 8; }; /* a small place keeps the number */
                return R(grid, 190.0);
            }
            if (t == typeof(Vector2))
            {
                return R(Line(new Control[2]
                {
                    Num(Between(v) ? "−" : "X", C.X, (object o) => ((Vector2)o).x, (object o, double x) =>
                    {
                        Vector2 vector = (Vector2)o;
                        vector.x = (float)x;
                        return vector;
                    }),
                    Num(Between(v) ? "+" : "Y", C.Y, (object o) => ((Vector2)o).y, (object o, double x) =>
                    {
                        Vector2 vector = (Vector2)o;
                        vector.y = (float)x;
                        return vector;
                    })
                }), 180.0);
            }
            if (t == typeof(Vector3))
            {
                return R(Line(new Control[3]
                {
                    Num("X", C.X, (object o) => ((Vector3)o).x, (object o, double x) =>
                    {
                        Vector3 vector = (Vector3)o;
                        vector.x = (float)x;
                        return vector;
                    }),
                    Num("Y", C.Y, (object o) => ((Vector3)o).y, (object o, double x) =>
                    {
                        Vector3 vector = (Vector3)o;
                        vector.y = (float)x;
                        return vector;
                    }),
                    Num("Z", C.Z, (object o) => ((Vector3)o).z, (object o, double x) =>
                    {
                        Vector3 vector = (Vector3)o;
                        vector.z = (float)x;
                        return vector;
                    })
                }), 260.0);
            }
            if (t == typeof(Vector4))
            {
                return R(Line(new Control[4]
                {
                    Num("X", C.X, (object o) => ((Vector4)o).x, (object o, double x) =>
                    {
                        Vector4 vector = (Vector4)o;
                        vector.x = (float)x;
                        return vector;
                    }),
                    Num("Y", C.Y, (object o) => ((Vector4)o).y, (object o, double x) =>
                    {
                        Vector4 vector = (Vector4)o;
                        vector.y = (float)x;
                        return vector;
                    }),
                    Num("Z", C.Z, (object o) => ((Vector4)o).z, (object o, double x) =>
                    {
                        Vector4 vector = (Vector4)o;
                        vector.z = (float)x;
                        return vector;
                    }),
                    Num("W", C.Dim, (object o) => ((Vector4)o).w, (object o, double x) =>
                    {
                        Vector4 vector = (Vector4)o;
                        vector.w = (float)x;
                        return vector;
                    })
                }), 330.0);
            }
            if (t == typeof(Vector2Int))
            {
                return R(Line(new Control[2]
                {
                    Num("X", C.X, (object o) => ((Vector2Int)o).x, (object o, double x) =>
                    {
                        Vector2Int vector2Int = (Vector2Int)o;
                        vector2Int.x = (int)x;
                        return vector2Int;
                    }, whole2: true),
                    Num("Y", C.Y, (object o) => ((Vector2Int)o).y, (object o, double x) =>
                    {
                        Vector2Int vector2Int = (Vector2Int)o;
                        vector2Int.y = (int)x;
                        return vector2Int;
                    }, whole2: true)
                }), 180.0);
            }
            if (t == typeof(Vector3Int))
            {
                return R(Line(new Control[3]
                {
                    Num("X", C.X, (object o) => ((Vector3Int)o).x, (object o, double x) =>
                    {
                        Vector3Int vector3Int = (Vector3Int)o;
                        vector3Int.x = (int)x;
                        return vector3Int;
                    }, whole2: true),
                    Num("Y", C.Y, (object o) => ((Vector3Int)o).y, (object o, double x) =>
                    {
                        Vector3Int vector3Int = (Vector3Int)o;
                        vector3Int.y = (int)x;
                        return vector3Int;
                    }, whole2: true),
                    Num("Z", C.Z, (object o) => ((Vector3Int)o).z, (object o, double x) =>
                    {
                        Vector3Int vector3Int = (Vector3Int)o;
                        vector3Int.z = (int)x;
                        return vector3Int;
                    }, whole2: true)
                }), 260.0);
            }
            if (t == typeof(Quaternion))
            {
                Slot v2 = v.Part((object o) => ((Quaternion)o).eulerAngles, (object _, object x) => Quaternion.Euler((Vector3)x), typeof(Vector3));
                return Make(label, v2);
            }
            _ = t == typeof(Rect2);
            if (t == typeof(Star3D.Rect))
            {
                return R(Line(new Control[4]
                {
                    Num("X", C.X, (object o) => ((Star3D.Rect)o).x, (object o, double x) =>
                    {
                        Star3D.Rect rect = (Star3D.Rect)o;
                        rect.x = (float)x;
                        return rect;
                    }),
                    Num("Y", C.Y, (object o) => ((Star3D.Rect)o).y, (object o, double x) =>
                    {
                        Star3D.Rect rect = (Star3D.Rect)o;
                        rect.y = (float)x;
                        return rect;
                    }),
                    Num("W", C.Dim, (object o) => ((Star3D.Rect)o).width, (object o, double x) =>
                    {
                        Star3D.Rect rect = (Star3D.Rect)o;
                        rect.width = (float)x;
                        return rect;
                    }),
                    Num("H", C.Dim, (object o) => ((Star3D.Rect)o).height, (object o, double x) =>
                    {
                        Star3D.Rect rect = (Star3D.Rect)o;
                        rect.height = (float)x;
                        return rect;
                    })
                }), 330.0);
            }
            if (t == typeof(PropertyName)) return Make(label, v.Part((object o) => ((PropertyName)o).ToString() is var pn && pn.LastIndexOf(':') is > 0 and var cut ? PropertyName.IsNullOrEmpty((PropertyName)o) ? "" : pn[..cut] : "", (object _, object x) => new PropertyName((string)x), typeof(string)));
            if (t == typeof(Matrix4x4))
            {
                var rows4 = new StackPanel();
                for (int i = 0; i < 4; i++) { int row = i; rows4.Children.Add(Make(label + " " + (row + 1), v.Part((object o) => ((Matrix4x4)o).GetRow(row), (object o, object x) => { var m = (Matrix4x4)o; m.SetRow(row, (Vector4)x); return m; }, typeof(Vector4)))); }
                return rows4;
            }
            if (t == typeof(Bounds))
            {
                return new StackPanel
                {
                    Children = 
                    {
                        Make(label + " center", v.Part((object o) => ((Bounds)o).center, (object o, object x) =>
                        {
                            Bounds bounds = (Bounds)o;
                            bounds.center = (Vector3)x;
                            return bounds;
                        }, typeof(Vector3))),
                        Make(label + " size", v.Part((object o) => ((Bounds)o).size, (object o, object x) => new Bounds(((Bounds)o).center, (Vector3)x), typeof(Vector3)))
                    }
                };
            }
            if (t == typeof(string))
            {
                int num = v.F?.Get<TextAreaAttribute>()?.minLines ?? (v.F?.Get<MultilineAttribute>()?.lines).GetValueOrDefault();
                bool flag = num > 0;
                TextBox b = Ui.Input(v.Mixed ? "" : ((string)v.Get), (string s) =>
                {
                    v.Set(s);
                }, v.Mixed ? "—" : null, number: false, flag);
                if (flag)
                {
                    b.MinHeight = S.Pt(14.0) * 1.7 * (double)num + 16.0;
                    b.MaxHeight = 240.0;
                }
                live.Add(() =>
                {
                    if (!b.IsFocused && !v.Mixed && b.Text != (((string)v.Get) ?? ""))
                    {
                        b.Text = (string)v.Get;
                    }
                });
                return R(b);
            }
            if (t == typeof(char))
            {
                return R(Ui.Input(v.Get.ToString(), (string s) =>
                {
                    if (s.Length > 0)
                    {
                        v.Set(s[0]);
                    }
                }));
            }
            if (t == typeof(Color))
            {
                return R(Swatch(v));
            }
            if (t == typeof(int[]) && v.F?.Name == "targetSortingLayers")
            {
                return R(Pick(() =>
                {
                    int[] array2 = (int[])v.Get;
                    return (array2 != null && array2.Length != 0) ? string.Join(", ", array2.Select(SortingLayer.IDToName)) : L.T("Everything");
                }, (Btn anchor) =>
                {
                    int[] m = ((int[])v.Get) ?? Array.Empty<int>();
                    Ui.Menu(anchor, new MenuItem2[2]
                    {
                        new MenuItem2(L.T("Everything"), () =>
                        {
                            v.Set(Array.Empty<int>());
                        }, null, m.Length == 0),
                        null
                    }.Concat(SortingLayer.names.Select((string text2, int i) => new MenuItem2(text2, () =>
                    {
                        int[] array2 = ((int[])v.Get) ?? Array.Empty<int>();
                        Slot slot = v;
                        int[] v6;
                        if (!array2.Contains(i))
                        {
                            int[] array3 = array2;
                            int num4 = 0;
                            int[] array4 = new int[1 + array3.Length];
                            ReadOnlySpan<int> readOnlySpan = new ReadOnlySpan<int>(array3);
                            readOnlySpan.CopyTo(new Span<int>(array4).Slice(num4, readOnlySpan.Length));
                            num4 += readOnlySpan.Length;
                            array4[num4] = i;
                            v6 = array4;
                        }
                        else
                        {
                            v6 = array2.Where((int q) => q != i).ToArray();
                        }
                        slot.Set(v6);
                    }, null, m.Contains(i)))).ToArray(), label);
                }));
            }
            if (t == typeof(LayerMask))
            {
                return R(Pick(() =>
                {
                    int m = ((LayerMask)v.Get).value;
                    return (m != -1) ? ((m != 0) ? string.Join(", ", (from i in Enumerable.Range(0, 32)
                        where (m & (1 << i)) != 0 && LayerMask.LayerToName(i) != ""
                        select i).Select(LayerMask.LayerToName)) : L.T("Nothing")) : L.T("Everything");
                }, (Btn anchor) =>
                {
                    int m = ((LayerMask)v.Get).value;
                    Ui.Menu(anchor, new MenuItem2[2]
                    {
                        new MenuItem2(L.T("Nothing"), () =>
                        {
                            v.Set((LayerMask)0);
                        }),
                        new MenuItem2(L.T("Everything"), () =>
                        {
                            v.Set((LayerMask)(-1));
                        })
                    }.Concat(from i in Enumerable.Range(0, 32)
                        where LayerMask.LayerToName(i) != ""
                        select new MenuItem2(LayerMask.LayerToName(i), () =>
                        {
                            v.Set((LayerMask)(m ^ (1 << i)));
                        }, null, (m & (1 << i)) != 0)).ToArray(), label);
                }));
            }
            if (t == typeof(TextAlignmentOptions) || t == typeof(TextAnchor))
            {
                return Align(label, v);
            }
            if (t.IsEnum)
            {
                bool flags = t.IsDefined(typeof(FlagsAttribute), inherit: false);
                return R(Pick(() => (!v.Mixed) ? EnumName(t, v.Get) : "—", (Btn anchor) =>
                {
                    Ui.Menu(anchor, (from object x in Enum.GetNames(t).Where(n => !t.GetField(n)!.IsDefined(typeof(ObsoleteAttribute), false) && !t.GetField(n)!.IsDefined(typeof(HideInInspector), false)).Select(n => Enum.Parse(t, n)).Distinct()
                        select new MenuItem2(EnumName(t, x), () =>
                        {
                            v.Set(flags ? Enum.ToObject(t, Convert.ToInt64(v.Get) ^ Convert.ToInt64(x)) : x);
                        }, null, flags ? ((Convert.ToInt64(v.Get) & Convert.ToInt64(x)) != 0) : object.Equals(x, v.Get))).ToArray(), label);
                }));
            }
            if (typeof(Object).IsAssignableFrom(t))
            {
                return R(Take(t, v, Pick(() => (!v.Mixed) ? ((!(v.Get is Object obj) || !(obj != null)) ? (L.T("None") + " (\u2060" + Nice(t.Name) + "\u2060)") : (obj.name + ((obj is Component component && !(component is Transform)) ? (" (\u2060" + Nice(obj.GetType().Name) + "\u2060)") : ""))) : "—", (Btn btn2) =>
                {
                    Picker.Object(t, v.Get as Object, (Object x) =>
                    {
                        v.Set(x);
                        Build();
                    });
                })), 150.0);
            }
            if (t == typeof(ParticleSystem.MinMaxCurve))
            {
                return Spread(lab, label, v, v.F?.Get<MinAttribute>()?.min);
            }
            if (t == typeof(ParticleSystem.MinMaxGradient))
            {
                return Tints(lab, label, v);
            }
            if (t == typeof(Gradient))
            {
                return R(new GradientBox((Gradient)v.Get, (Gradient c) =>
                {
                    v.Set(c);
                }), 150.0);
            }
            if (t == typeof(AnimationCurve))
            {
                return R(new CurveBox((AnimationCurve)v.Get, (AnimationCurve c) =>
                {
                    v.Set(c);
                }), 150.0);
            }
            el = Field.Element(t);
            if ((object)el != null)
            {
                string key = "list:" + v.F.Name;
                int n2 = (v.Get as IList)?.Count ?? 0;
                StackPanel stackPanel = new StackPanel();
                bool flag2 = folded.Contains(key);
                Btn btn = new Btn(flag2 ? "chevron-down" : "chevron-right", label + ": " + L.Items(n2), () =>
                {
                    if (!folded.Remove(key))
                    {
                        folded.Add(key);
                    }
                    Build();
                })
                {
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    Quiet = true
                };
                ((Panel)btn.Child).HorizontalAlignment = HorizontalAlignment.Left;
                stackPanel.Children.Add(btn);
                if (typeof(Object).IsAssignableFrom(el))
                {
                    Carry.On(btn, new Spot
                    {
                        Wait = 700,
                        Rest = () =>
                        {
                            if (!flag2)
                            {
                                folded.Add(key);
                                Build();
                            }
                        },
                        Can = (w, _) => Carry.Fit(w, el) is { } o && o != null ? L.T("Add to the list") + ": " + o.name : null,
                        Drop = (w, _) =>
                        {
                            v.Set(With((List<object> l) =>
                            {
                                l.Add(Carry.Fit(w, el));
                            }));
                            Build();
                        }
                    });
                }
                if (!flag2)
                {
                    return stackPanel;
                }
                StackPanel stackPanel2 = new StackPanel
                {
                    Margin = new Thickness(10.0, 0.0, 0.0, 0.0)
                };
                for (int num2 = 0; num2 < Math.Min(n2, 200); num2++)
                {
                    int k = num2;
                    Slot v3 = v.Part((object o) => (!(o is IList list) || k >= list.Count) ? Field.New(el) : list[k], (object _, object x) => With((List<object> l) =>
                    {
                        if (k < l.Count)
                        {
                            l[k] = x;
                        }
                    }), el);
                    Avalonia.Controls.Grid grid2 = new Avalonia.Controls.Grid
                    {
                        ColumnDefinitions = new ColumnDefinitions("*,Auto")
                    };
                    grid2.Children.Add(Make(v.F?.ByRef == true ? "" + (k + 1) : L.F("Element {0}", k), v3));
                    Btn mo = null;
                    mo = new Btn("ellipsis-vertical", null, () =>
                    {
                        Ui.Menu(mo, new MenuItem2[4]
                        {
                            new MenuItem2(L.T("Duplicate"), () =>
                            {
                                v.Set(With((List<object> l) =>
                                {
                                    l.Insert(k, Copy(l[k], el));
                                }));
                                Build();
                            }, "copy"),
                            new MenuItem2(L.T("Move up"), () =>
                            {
                                v.Set(With((List<object> l) =>
                                {
                                    int index = k - 1;
                                    int index2 = k;
                                    object value = l[k];
                                    object value2 = l[k - 1];
                                    l[index] = value;
                                    l[index2] = value2;
                                }));
                                Build();
                            }, "chevron-up", Checked: false, k == 0),
                            new MenuItem2(L.T("Move down"), () =>
                            {
                                v.Set(With((List<object> l) =>
                                {
                                    int index = k + 1;
                                    int index2 = k;
                                    object value = l[k];
                                    object value2 = l[k + 1];
                                    l[index] = value;
                                    l[index2] = value2;
                                }));
                                Build();
                            }, "chevron-down", Checked: false, k >= n2 - 1),
                            new MenuItem2(L.T("Delete"), () =>
                            {
                                v.Set(With((List<object> l) =>
                                {
                                    l.RemoveAt(k);
                                }));
                                Build();
                            }, "trash-2", Checked: false, Off: false, Danger: true)
                        }, L.F("Element {0}", k));
                    }, primary: false, danger: false, L.T("Actions"));
                    Avalonia.Controls.Grid.SetColumn(mo, 1);
                    mo.VerticalAlignment = VerticalAlignment.Top;
                    grid2.Children.Add(mo);
                    stackPanel2.Children.Add(grid2);
                }
                Btn adder = null;
                stackPanel2.Children.Add(adder = new Btn("plus", L.T("Add"), () =>
                {
                    if (v.F?.ByRef == true)
                    {
                        Ui.Menu(adder, Kinds(el).Select((Type q) => new MenuItem2(L.T(Nice(q.Name)), () =>
                        {
                            v.Set(With((List<object> l) => l.Add(Activator.CreateInstance(q))));
                            Build();
                        })).ToArray(), label);
                        return;
                    }
                    v.Set(With((List<object> l) =>
                    {
                        object item2;
                        if (l.Count > 0)
                        {
                            object obj = l[l.Count - 1];
                            if (obj != null && !(obj is Object))
                            {
                                item2 = Copy(obj, el);
                                goto IL_0057;
                            }
                        }
                        item2 = (typeof(Object).IsAssignableFrom(el) ? null : Field.New(el));
                        goto IL_0057;
                        IL_0057:
                        l.Add(item2);
                    }));
                    Build();
                }, primary: false, danger: false, null, C.Raised)
                {
                    Margin = new Thickness(10.0, 4.0),
                    HorizontalAlignment = HorizontalAlignment.Left
                });
                stackPanel.Children.Add(stackPanel2);
                return stackPanel;
            }
            if (typeof(UnityEventBase).IsAssignableFrom(t))
            {
                return EventRows(label, v);
            }
            if (t == typeof(Vector3Bool))
            {
                w = new Avalonia.Controls.Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("*,*,*")
                };
                One(0, "X", (Vector3Bool vector3Bool) => vector3Bool.x, (Vector3Bool vector3Bool, bool x) =>
                {
                    Vector3Bool result = vector3Bool;
                    result.x = x;
                    return result;
                });
                One(1, "Y", (Vector3Bool vector3Bool) => vector3Bool.y, (Vector3Bool vector3Bool, bool x) =>
                {
                    Vector3Bool result = vector3Bool;
                    result.y = x;
                    return result;
                });
                One(2, "Z", (Vector3Bool vector3Bool) => vector3Bool.z, (Vector3Bool vector3Bool, bool x) =>
                {
                    Vector3Bool result = vector3Bool;
                    result.z = x;
                    return result;
                });
                return R(w, 180.0);
            }
            if (t == typeof(WeightedTransform) || t == typeof(ConstraintSource))
            {
                bool rg = t == typeof(WeightedTransform);
                Btn item = Pick(() => (rg ? ((WeightedTransform)v.Get).transform : ((ConstraintSource)v.Get).sourceTransform)?.name ?? L.T("None"), (Btn btn2) =>
                {
                    Picker.Object(typeof(Transform), null, (Object o) =>
                    {
                        Slot slot = v;
                        object v6;
                        if (!rg)
                        {
                            ConstraintSource constraintSource = (ConstraintSource)v.Get;
                            constraintSource.sourceTransform = o as Transform;
                            v6 = constraintSource;
                        }
                        else
                        {
                            WeightedTransform weightedTransform = (WeightedTransform)v.Get;
                            weightedTransform.transform = o as Transform;
                            v6 = weightedTransform;
                        }
                        slot.Set(v6);
                        Build();
                    });
                });
                NumBox numBox = Num(null, null, (object o) => (o is WeightedTransform weightedTransform) ? weightedTransform.weight : ((ConstraintSource)o).weight, (object o, double x) =>
                {
                    if (!(o is WeightedTransform weightedTransform))
                    {
                        ConstraintSource constraintSource = (ConstraintSource)o;
                        constraintSource.weight = (float)x;
                        return constraintSource;
                    }
                    WeightedTransform weightedTransform2 = weightedTransform;
                    weightedTransform2.weight = (float)x;
                    return weightedTransform2;
                }, whole2: false, 0f, 1f);
                Avalonia.Controls.Grid grid3 = new Avalonia.Controls.Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("*,76"),
                    ColumnSpacing = 6.0,
                    Margin = new Thickness(4.0, 2.0),
                    Children = { (Control)item }
                };
                Avalonia.Controls.Grid.SetColumn(numBox, 1);
                grid3.Children.Add(numBox);
                return grid3;
            }
            if (Field.IsBlock(t) && v.F?.Get<InlineAttribute>() != null)
            {
                StackPanel stackPanel3 = new StackPanel();
                Field[] array = Field.Of(t);
                foreach (Field field in array)
                {
                    if (!field.Hidden && !Idle(v.Get, field.Name))
                    {
                        Field fs = field;
                        Slot v4 = new Slot(() => new object[1] { fs.Read(v.Get) }, (object x, bool _) =>
                        {
                            object get = v.Get;
                            fs.Write(get, x);
                            v.Raw(get);
                        }, field.Type, field, label)
                        {
                            Saved = v.Saved
                        };
                        stackPanel3.Children.Add(Make(Label(field, v.Get), v4));
                    }
                }
                return stackPanel3;
            }
            if (Field.IsBlock(t))
            {
                StackPanel stackPanel4 = new StackPanel();
                StackPanel inner = new StackPanel
                {
                    Margin = new Thickness(10.0, 0.0, 0.0, 0.0)
                };
                effect = typeof(ISwitch).IsAssignableFrom(t);
                sys = t.DeclaringType == typeof(ParticleSystem) && t.IsClass;
                key2 = "in/" + t.FullName;
                Avalonia.Controls.Grid g = new Avalonia.Controls.Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("Auto,*"),
                    MinHeight = 48.0,
                    Margin = new Thickness(0.0, 1.0, 0.0, 0.0),
                    Background = ((effect | sys) ? C.Raised : C.Clear)
                };
                TextBlock textBlock = Ui.Text(label, 14.0, null, wrap: true, FontWeight.DemiBold);
                textBlock.Margin = new Thickness(4.0, 6.0, 12.0, 6.0);
                Avalonia.Controls.Grid.SetColumn(textBlock, 1);
                if (effect)
                {
                    g.ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto");
                    fold = new Icon("chevron-down", 18.0, C.Dim)
                    {
                        Margin = new Thickness(8.0, 0.0, 12.0, 0.0)
                    };
                    Avalonia.Controls.Grid.SetColumn(fold, 2);
                    g.Children.Add(fold);
                    Way();
                    Btn on = Check(() => (!v.Mixed) ? new bool?(v.Get is ISwitch obj && obj.On) : ((bool?)null), (bool x) =>
                    {
                        object obj = Copy(v.Get, t) ?? Field.New(t);
                        ((ISwitch)obj).On = x;
                        v.Set(obj);
                        if (x)
                        {
                            folded.Remove(key2);
                        }
                        inner.IsVisible = x;
                        Way();
                    }, label);
                    g.Children.Add(on);
                    g.Children.Add(textBlock);
                    if (sys)
                    {
                        g.Tapped += (object? _, TappedEventArgs e) =>
                        {
                            if ((!(e.Source is Visual target) || !on.IsVisualAncestorOf(target)) && v.Get is ISwitch { On: not false })
                            {
                                if (!folded.Remove(key2))
                                {
                                    folded.Add(key2);
                                }
                                inner.IsVisible = Shown();
                                Way();
                            }
                        };
                    }
                }
                else
                {
                    Icon ch = new Icon(Shown() ? "chevron-down" : "chevron-right", 18.0, C.Dim)
                    {
                        Margin = new Thickness(10.0, 0.0, 4.0, 0.0)
                    };
                    g.Children.Add(ch);
                    g.Children.Add(textBlock);
                    g.Background = (sys ? C.Raised : C.Clear);
                    g.Tapped += (object? _, TappedEventArgs _) =>
                    {
                        if (!folded.Remove(key2))
                        {
                            folded.Add(key2);
                        }
                        inner.IsVisible = Shown();
                        g.Children.Remove(ch);
                        g.Children.Insert(0, ch = new Icon(Shown() ? "chevron-down" : "chevron-right", 18.0, C.Dim)
                        {
                            Margin = new Thickness(10.0, 0.0, 4.0, 0.0)
                        });
                    };
                }
                stackPanel4.Children.Add(g);
                inner.IsVisible = Shown();
                Field[] array = Field.Of(t);
                bool any = false;
                foreach (Field field2 in array)
                {
                    if (field2.Hidden || (effect && field2.Name == "active") || Idle(v.Get, field2.Name))
                    {
                        continue;
                    }
                    if (!any) { any = true; if (v.Get is VolumeComponent) inner.Children.Add(AllNone(v, t)); }
                    Field fs2 = field2;
                    Slot v5 = new Slot(() => new object[1] { (v.Get == null) ? Field.New(fs2.Type) : fs2.Read(v.Get) }, (object x, bool _) =>
                    {
                        object obj = Copy(v.Get, t) ?? Field.New(t);
                        if (t.IsValueType)
                        {
                            obj = v.Get;
                        }
                        fs2.Write(obj, x);
                        v.Raw(obj);
                    }, field2.Type, field2, label)
                    {
                        Saved = v.Saved
                    };
                    inner.Children.Add(v.Get is VolumeComponent ? Ticked(v, t, fs2, Make(Label(field2, v.Get), v5)) : Make(Label(field2, v.Get), v5));
                }
                stackPanel4.Children.Add(inner);
                return stackPanel4;
            }
            return R(Ui.Text(v.Get?.ToString() ?? ""));
        }
    }
    return WordRow(label, v);
    object Conv(double x)
    {
        try
        {
            return Convert.ChangeType(x, t, CultureInfo.InvariantCulture);
        }
        catch (OverflowException)
        {
            return t.GetField((x < 0.0) ? "MinValue" : "MaxValue").GetValue(null);
        }
    }
    static Control Line(params Control[] c)
    {
        VecPanel vecPanel = new VecPanel();
        foreach (Control item2 in c)
        {
            vecPanel.Children.Add(item2);
        }
        return vecPanel;
    }
    NumBox Num(string tag, IBrush c, Func<object, double> get, Func<object, double, object> put, bool whole2 = false, float? lo = null, float? hi = null)
    {
        NumBox numBox2 = new NumBox(tag, c, () =>
        {
            if (!v.Mixed)
            {
                return get(v.Get);
            }
            get(v.Get);
            return (double?)null;
        }, (double x) =>
        {
            v.Raw(put(v.Get, x));
        }, v.Begin, v.End, whole2, lo, hi)
        {
            Title = ((tag == null) ? label : (label + "  " + tag))
        };
        live.Add(numBox2.Refresh);
        return numBox2;
    }
    void One(int i, string text2, Func<Vector3Bool, bool> get, Func<Vector3Bool, bool, Vector3Bool> put)
    {
        StackPanel stackPanel5 = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            FlowDirection = FlowDirection.LeftToRight
        };
        stackPanel5.Children.Add(Check(() => get((Vector3Bool)v.Get), (bool x) =>
        {
            v.Set(put((Vector3Bool)v.Get, x));
        }, label + "  " + text2));
        stackPanel5.Children.Add(Ui.Text(text2, 13.5, C.Dim));
        Avalonia.Controls.Grid.SetColumn(stackPanel5, i);
        w.Children.Add(stackPanel5);
    }
    Control R(Control e, double need = 120.0)
    {
        return new Row(lab, e, need * Math.Min(S.Scale, 1.7));
    }
    bool Shown()
    {
        if (!effect)
        {
            return !folded.Contains(key2);
        }
        if (v.Get is ISwitch { On: not false })
        {
            if (sys)
            {
                return !folded.Contains(key2);
            }
            return true;
        }
        return false;
    }
    void Way()
    {
        fold.IsVisible = v.Get is ISwitch obj && obj.On;
        fold.RenderTransform = (Shown() ? null : new RotateTransform(L.Rtl ? 90 : (-90)));
    }
    IList With(Action<List<object>> ed)
    {
        IList obj = v.Get as IList;
        List<object> list = ((obj != null) ? obj.Cast<object>().ToList() : null) ?? new List<object>();
        ed(list);
        IList list2;
        if (!t.IsArray)
        {
            list2 = (IList)Activator.CreateInstance(t);
        }
        else
        {
            IList list3 = Array.CreateInstance(el, list.Count);
            list2 = list3;
        }
        IList list4 = list2;
        for (int i = 0; i < list.Count; i++)
        {
            if (t.IsArray)
            {
                list4[i] = list[i];
            }
            else
            {
                list4.Add(list[i]);
            }
        }
        return list4;
    }
}
    struct Rect2 { }
    Control Swatch(Slot v) { Btn b = null; b = new Btn(null, null, () => Picker.Color((Color)v.Get, v.Begin, c => v.Raw(c), v.End), tip: L.T("Color")) { HorizontalAlignment = HorizontalAlignment.Stretch, BorderBrush = C.Line, BorderThickness = new(1) }; Color shown = default; void P() { var c = (Color)v.Get; if (c == shown && b.Child != null) return; shown = c; b.Child = Picker.Chip(c); } P(); live.Add(P); return b; }
    async void AddComponent(GameObject[] sel) { var t = await Picker.Component(main); if (t == null) return; EditorState.Do(L.T("Add component"), () => { foreach (var g in sel) if (g != null) PresetOps.Usual(g.AddComponent(t)); }); Picker.Count(t); Build(); }
    // --- files
    private Control FileView(string rel)
{
    StackPanel p = new StackPanel
    {
        Margin = new Thickness(0.0, 0.0, 0.0, 24.0)
    };
    TextBlock textBlock = Ui.Text(Path.GetFileName(rel), 16.0, null, wrap: true, FontWeight.DemiBold); if (Project.Current.LibraryAt(rel) is { } lib) { textBlock.Margin = new(12, 10, 12, 4); p.Children.Add(textBlock); void Line(string t, IBrush b = null) { var x = Ui.Text(t, 13.5, b ?? C.Dim); x.Margin = new(12, 3); p.Children.Add(x); } if (lib.Problem != null) { Line(L.T(lib.Problem), C.Warn); return p; } Line(L.F("Compiled library {0}", Ui.Ltr(lib.Name))); Line(L.T(lib.EditorOnly ? "Used only in the editor, not in games" : "Goes into the game")); if (lib.Needs.Count > 0) Line(L.F("Needs: {0}", Ui.Ltr(string.Join(", ", lib.Needs)))); if (lib.Missing.Count == 0) Line(L.T("Everything it uses is here"), C.Accent); else { Line(L.F("{0} things that it uses are not here. Parts that need them will not work:", lib.Missing.Count), C.Warn); foreach (var x in lib.Missing.Take(200)) { var t = Ui.Text(x, 12.5); t.FontFamily = C.Mono; t.FlowDirection = FlowDirection.LeftToRight; t.Margin = new(16, 1); p.Children.Add(t); } } return p; }
    textBlock.Margin = new Thickness(12.0, 10.0, 12.0, 6.0);
    p.Children.Add(textBlock);
    if (rel.EndsWith(".so", StringComparison.OrdinalIgnoreCase)) { void Say(string t, IBrush b = null) { var x = Ui.Text(t, 13.5, b ?? C.Dim); x.Margin = new(12, 3); p.Children.Add(x); } var m = NativePlugins.Machine(Project.Current.Full(rel)); var n = NativePlugins.Plain(rel); Say(L.T("A library written in C or C++")); Say(L.T("Built for") + ": " + (m switch { "arm64" => "Android arm64", "arm" => "Android arm (32 bit)", "x64" => "x86_64", "x86" => "x86", _ => L.T("Unknown") })); if (m == "arm64") Say(L.T("It goes into the game when it is published")); else Say(L.T("This kind doesn't go into the game. Android phones need arm64"), C.Warn); Say(L.T("In a script") + ":"); Say("\u2066[DllImport(\"" + n + "\")]\u2069"); return Ui.Scroll(p); }
    if (UnityEditor.AssetImporters.ScriptedImporter.Any && UnityEditor.AssetImporter.GetAtPath(rel) is UnityEditor.AssetImporters.ScriptedImporter reader) { var ie = Scripted.For([reader]); if (ie == null && reader.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public).Length > 0) ie = Scripted.Make(reader, typeof(UnityEditor.AssetImporters.ScriptedImporterEditor)); if (ie != null) p.Children.Add(new FormView(main, this, ie.OnInspectorGUI, Nice(reader.GetType().Name), scene: false)); }
    if (rel.EndsWith(".vfx")) p.Children.Add(new Btn("sparkles", L.T("Edit the effect"), () => main.Effect.Open(rel), primary: true) { Margin = new Thickness(12.0), HorizontalAlignment = HorizontalAlignment.Left });
    if (rel.EndsWith(".vgraph")) { p.Children.Add(new Btn("blocks", L.T("Open"), () => main.OpenCode(rel), primary: true) { Margin = new Thickness(12.0), HorizontalAlignment = HorizontalAlignment.Left }); return Ui.Scroll(p); }
    Asset selectedAsset = AssetOf(rel);
    if (selectedAsset is ModelAsset a)
    {
        p.Children.Clear();
        p.Children.Add(new ModelInspector(main, a, rel, this));
    }
    else if (selectedAsset is AnimationClip c)
    {
        p.Children.Add(new ClipInspector(main, c, rel, this));
    }
    else if (selectedAsset is AnimatorController)
    {
        p.Children.Add(new Btn("workflow", L.T("Open"), () =>
        {
            main.OpenAnimator(rel);
        }, primary: true)
        {
            Margin = new Thickness(12.0),
            HorizontalAlignment = HorizontalAlignment.Left
        });
    }
    else
    {
        RuleTile rt = selectedAsset as RuleTile;
        if ((object)rt != null)
        {
            p.Children.Add(new RuleInspector(this, rt, () =>
            {
                Project.Current.SaveAsset(rt);
                foreach (GameObject item2 in EditorState.All())
                {
                    item2.GetComponent<Tilemap>()?.RefreshAllTiles();
                }
                main.View.Redraw();
            }));
        }
        else if (selectedAsset is LocalizationTableCollection x)
        {
            p.Children.Add(new TableInspector(main, x));
        }
        else if (selectedAsset is TilePalette)
        {
            p.Children.Add(new Btn("paintbrush", L.T("Paint with it"), () =>
            {
                main.Show("Tiles");
                main.Tiles.Open(rel);
            }, primary: true)
            {
                Margin = new Thickness(12.0),
                HorizontalAlignment = HorizontalAlignment.Left
            });
        }
        else
        {
            TimelineAsset tla = selectedAsset as TimelineAsset;
            if ((object)tla != null)
            {
                p.Children.Add(new Btn("clapperboard", L.T("Open"), () =>
                {
                    main.OpenTimeline(tla);
                }, primary: true)
                {
                    Margin = new Thickness(12.0),
                    HorizontalAlignment = HorizontalAlignment.Left
                });
            }
            else if (selectedAsset is InputActionAsset)
            {
                p.Children.Add(new Btn("gamepad-2", L.T("Open"), () =>
                {
                    main.OpenActions(rel);
                }, primary: true)
                {
                    Margin = new Thickness(12.0),
                    HorizontalAlignment = HorizontalAlignment.Left
                });
            }
            else if (selectedAsset is VideoClip c2)
            {
                p.Children.Add(new VideoView(c2, rel));
            }
            else
            {
                Material mt0 = selectedAsset as Material;
                if ((object)mt0 != null)
                {
                    int count = p.Children.Count;
                    Control item = ShaderRows(mt0, (Func<string, bool> o) =>
                    {
                        Fill(mt0, o);
                    });
                    p.Children.Insert(count, item);
                    VariantRows(p, mt0, rel);
                }
                else if (selectedAsset is ComputeShader)
                {
                    p.Children.Add(new Btn("pencil", L.T("Edit the shader"), () =>
                    {
                        main.OpenCode(rel);
                    }, primary: true)
                    {
                        Margin = new Thickness(12.0),
                        HorizontalAlignment = HorizontalAlignment.Left
                    });
                }
                else
                {
                    Shader sh0 = selectedAsset as Shader;
                    if ((object)sh0 != null)
                    {
                        p.Children.Add(new Btn("pencil", L.T("Edit the shader"), () =>
                        {
                            if (rel.EndsWith(".shadergraph"))
                            {
                                main.Graph.Open(rel);
                            }
                            else
                            {
                                main.OpenCode(rel);
                            }
                        }, primary: true)
                        {
                            Margin = new Thickness(12.0),
                            HorizontalAlignment = HorizontalAlignment.Left
                        });
                        p.Children.Add(new Btn("palette", L.T("Make a material with it"), () =>
                        {
                            EditorState.SelectFile(Project.Current.CreateFile(rel.Substring(0, rel.LastIndexOf('/')), sh0.name, ".mat", Json.Block(new Material(sh0)
                            {
                                surface = sh0.kind
                            }, SceneFile.AssetRef).ToJsonString(Json.Pretty)));
                        }, primary: false, danger: false, null, C.Raised)
                        {
                            Margin = new Thickness(12.0, 0.0),
                            HorizontalAlignment = HorizontalAlignment.Left
                        });
                        if (sh0.Problem != null)
                        {
                            TextBlock textBlock2 = Ui.Text(sh0.Problem, 13.0, C.Warn);
                            textBlock2.Margin = new Thickness(12.0, 6.0);
                            p.Children.Add(textBlock2);
                        }
                    }
                    else if (selectedAsset is Star3D.U2D.SpriteAtlas atl)
                    {
                        Fill(selectedAsset);
                        p.Children.Add(new AtlasPage(atl));
                    }
                    else if (selectedAsset is TerrainLayer)
                    {
                        Fill(selectedAsset);
                    }
                    else if ((selectedAsset is Material || selectedAsset is ScriptableObject || selectedAsset is RenderTexture || selectedAsset is PhysicsMaterial || selectedAsset is PhysicsMaterial2D || selectedAsset is AvatarMask || selectedAsset is AnimatorOverrideController) ? true : false)
                    {
                        if (OwnPage(selectedAsset) is { } page) p.Children.Add(page); else
                        Fill(selectedAsset);
                    }
                    else
                    {
                        AudioClip ac = selectedAsset as AudioClip;
                        if ((object)ac != null)
                        {
                            p.Children.Add(new SoundView(ac));
                            p.Children.Add(Rows(ac.settings, () =>
                            {
                                Project.Current.SaveSound(rel, ac);
                                Avalonia.Threading.Dispatcher.UIThread.Post(Build);
                            }));
                        }
                        else if (selectedAsset is AudioMixer)
                        {
                            p.Children.Add(new Btn("sliders-horizontal", L.T("Open"), () =>
                            {
                                main.OpenMixer(rel);
                            }, primary: true)
                            {
                                Margin = new Thickness(12.0),
                                HorizontalAlignment = HorizontalAlignment.Left
                            });
                        }
                        else
                        {
                            Font fo = selectedAsset as Font;
                            if ((object)fo != null)
                            {
                                TextBlock textBlock3 = Ui.Text(L.T("Letters this font lacks are looked for in these fonts"), 13.0, C.Dim);
                                textBlock3.Margin = new Thickness(12.0, 4.0);
                                p.Children.Add(textBlock3);
                                p.Children.Add(Rows(fo, () =>
                                {
                                    Project.Current.SaveFont(rel, fo);
                                    EditorState.SwapAssets();
                                }, (string n) => n == "fallbacks"));
                            }
                            else if (GameFiles.IsImage(rel))
                            {
                                p.Children.Add(new TextureInspector(main, selectedAsset, rel, this));
                            }
                            else if (rel.EndsWith(".cs"))
                            {
                                p.Children.Add(new Btn("code", L.T("Edit script"), () =>
                                {
                                    main.OpenCode(rel);
                                }, primary: true)
                                {
                                    Margin = new Thickness(12.0),
                                    HorizontalAlignment = HorizontalAlignment.Left
                                });
                            }
                            else if (rel.EndsWith(".scene"))
                            {
                                p.Children.Add(new Btn("folder-open", L.T("Open"), () =>
                                {
                                    main.OpenScene(rel);
                                }, primary: true)
                                {
                                    Margin = new Thickness(12.0),
                                    HorizontalAlignment = HorizontalAlignment.Left
                                });
                            }
                            else
                            {
                                PrefabAsset pf = selectedAsset as PrefabAsset;
                                if ((object)pf != null)
                                {
                                    if (rel.EndsWith(".prefab")) p.Children.Add(new Btn("folder-open", L.T("Open"), () => EditorState.OpenPrefab(rel), primary: true) { Margin = new Thickness(12.0, 12.0, 12.0, 0.0), HorizontalAlignment = HorizontalAlignment.Left });
                                    p.Children.Add(new Btn("plus", L.T("Add"), () =>
                                    {
                                        main.PlacePrefab(pf);
                                    }, primary: true)
                                    {
                                        Margin = new Thickness(12.0),
                                        HorizontalAlignment = HorizontalAlignment.Left
                                    });
                                }
                            }
                        }
                    }
                }
            }
        }
    }
    if (selectedAsset is UnityEditor.Presets.Preset preset_) PresetOps.Page(this, p, preset_);
    if (selectedAsset is ScriptableObject { subs.Count: > 0 } whole_)
    {
        var th = Ui.Text(L.T("Kept inside this file") + ": " + whole_.subs.Count, 14, C.Dim); th.Margin = new(12, 12, 12, 4); p.Children.Add(th);
        foreach (var inner in whole_.subs.ToArray())
        {
            var held = inner; var box = new StackPanel { IsVisible = openSubs.Contains(held.guid) }; Btn row = null, dots = null; bool made = false; void Open() { if (made) return; made = true; var all = p; p = box; Fill(held); p = all; } if (box.IsVisible) Open();
            row = new Btn(box.IsVisible ? "chevron-down" : "chevron-right", (string.IsNullOrEmpty(held.name) ? L.T("Unnamed") : held.name) + "  -  " + Nice(held.GetType().Name), () => { box.IsVisible = !box.IsVisible; if (box.IsVisible) { openSubs.Add(held.guid); Open(); } else openSubs.Remove(held.guid); Build(); }) { Quiet = true, HorizontalAlignment = HorizontalAlignment.Left };
            dots = new Btn("ellipsis-vertical", null, () => Ui.Menu(dots, [new(L.T("Rename"), async () => { var n = await Ui.Ask(L.T("Rename"), held.name); if (string.IsNullOrWhiteSpace(n)) return; held.name = n; Project.Current.SaveAsset(whole_); Build(); }, "pencil"), new(L.T("Delete"), () => { UnityEditor.AssetDatabase.RemoveObjectFromAsset(held); Build(); }, "trash-2")], held.name), tip: L.T("Options") + ": " + held.name);
            var line = new Grid { ColumnDefinitions = new("*,Auto") }; line.Children.Add(row); Grid.SetColumn(dots, 1); line.Children.Add(dots); p.Children.Add(line); p.Children.Add(box);
        }
    }
    if (selectedAsset is VisualTreeAsset || selectedAsset is StyleSheet)
    {
        p.Children.Add(new Btn("pencil", L.T("Edit"), () =>
        {
            main.OpenCode(rel);
        }, primary: true)
        {
            Margin = new Thickness(12.0),
            HorizontalAlignment = HorizontalAlignment.Left
        });
    }
    if (selectedAsset != null || rel.EndsWith(".scene"))
    {
        p.Children.Add(Named(rel));
    }
    return Ui.Scroll(p);
    void Fill(Asset asset, Func<string, bool> only = null)
    {
        (new object[1])[0] = asset;
        StackPanel stackPanel = new StackPanel();
        Field[] array = Field.Of(asset.GetType()); int shape = Shape(asset);
        foreach (Field f in array)
        {
            if (!f.Hidden && (only == null || only(f.Name)) && f.Attributes.OfType<ShowIfAttribute>().All(a => a.Holds(asset)))
            {
                foreach (var h in f.Attributes.OfType<HeaderAttribute>()) stackPanel.Children.Add(new TextBlock { Text = L.T(h.header), FontWeight = FontWeight.SemiBold, FontSize = S.Pt(14), LineHeight = S.Pt(14) * 1.65, Foreground = C.Text, Margin = new(12, 10, 12, 2), TextWrapping = TextWrapping.Wrap });
                if (f.Get<SpaceAttribute>() is { } sp) stackPanel.Children.Add(new Border { Height = sp.height });
                Slot slot = new Slot(() => new object[1] { f.Read(asset) }, (object o, bool _) =>
                {
                    f.Write(asset, o);
                    main.View.Redraw();
                }, f.Type, null, "")
                {
                    Saved = () =>
                    {
                        if (!EditorState.Playing)
                        {
                            Project.Current.SaveAsset(asset);
                        }
                        if (Shape(asset) != shape) Dispatcher.UIThread.Post(Build);
                    }
                };
                Slot v = new Slot(() => new object[1] { f.Read(asset) }, (object o, bool _) =>
                {
                    f.Write(asset, o);
                    main.View.Redraw();
                }, f.Type, f, "")
                {
                    Saved = slot.Saved
                };
                stackPanel.Children.Add(Make(Label(f, null), v));
            }
        }
        p.Children.Add(stackPanel);
    }
}
}
/// Number fields in one line, or in two columns or one when they would be too narrow to read.
sealed class VecPanel : Panel { int cols; double h; protected override Size MeasureOverride(Size a) { int n = Children.Count; double w = double.IsInfinity(a.Width) ? 300 : a.Width, min = 78 * Math.Min(S.Scale, 2); cols = n; while (cols > 1 && w / cols < min) cols = cols == 4 ? 2 : cols - 1; if (n == 3 && cols == 2) cols = 1; h = 0; foreach (var c in Children) { c.Measure(new(Math.Max(0, (w + 4) / cols - 4), double.PositiveInfinity)); h = Math.Max(h, c.DesiredSize.Height); } return new(w, (h + 2) * Math.Ceiling((double)n / cols)); } protected override Size ArrangeOverride(Size a) { FlowDirection = FlowDirection.LeftToRight; double w = (a.Width + 4) / Math.Max(1, cols); for (int i = 0; i < Children.Count; i++) Children[i].Arrange(new(i % cols * w, i / cols * (h + 2), Math.Max(0, w - 4), h)); return a; } }
sealed class Slide : Control { readonly double lo, hi; readonly Func<double> get; readonly Action<double> set; readonly Action begin, end; bool on, armed; Point at; public Slide(double lo, double hi, Func<double> get, Action<double> set, Action begin, Action end) { this.lo = lo; this.hi = hi; this.get = get; this.set = set; this.begin = begin; this.end = end; MinHeight = S.Hit; MinWidth = 90; FlowDirection = FlowDirection.LeftToRight; } public IBrush Track; public override void Render(DrawingContext c) { double y = Bounds.Height / 2, w = Bounds.Width - 24, k = Math.Clamp((get() - lo) / Math.Max(1e-9, hi - lo), 0, 1); c.FillRectangle(C.Clear, new(Bounds.Size)); if (Track != null) c.DrawRectangle(Track, null, new RoundedRect(new Rect(12, y - 7, w, 14), 7)); else { c.DrawRectangle(C.Line, null, new RoundedRect(new Rect(12, y - 2, w, 4), 2)); c.DrawRectangle(C.Accent, null, new RoundedRect(new Rect(12, y - 2, w * k, 4), 2)); } c.DrawEllipse(Brushes.White, new Pen(C.Bg, 2), new Point(12 + w * k, y), 10, 10); } void Move(double x) { set(lo + (hi - lo) * Math.Clamp((x - 12) / Math.Max(1, Bounds.Width - 24), 0, 1)); InvalidateVisual(); }
    protected override void OnPointerPressed(PointerPressedEventArgs e) { armed = true; at = e.GetPosition(this); if (e.Pointer.Type == Avalonia.Input.PointerType.Mouse) { on = true; begin(); Move(at.X); } e.Pointer.Capture(this); } protected override void OnPointerMoved(PointerEventArgs e) { if (!armed) return; var p = e.GetPosition(this); if (!on) { if (Math.Abs(p.Y - at.Y) > 12) { armed = false; e.Pointer.Capture(null); return; } if (Math.Abs(p.X - at.X) < 6) return; on = true; begin(); } e.Handled = true; Move(p.X); } protected override void OnPointerReleased(PointerReleasedEventArgs e) { if (!on && armed) { begin(); Move(e.GetPosition(this).X); on = true; } Done(); } protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) => Done(); void Done() { if (on) end(); on = armed = false; } }
/// A line with a knob at each end of the chosen part. The part between them moves both.
sealed class Slide2 : Control { readonly double lo, hi; readonly Func<Vector2> get; readonly Action<Vector2> set; readonly Action begin, end; bool on, armed; Point at; int which; Vector2 was; public Slide2(double lo, double hi, Func<Vector2> get, Action<Vector2> set, Action begin, Action end) { this.lo = lo; this.hi = hi; this.get = get; this.set = set; this.begin = begin; this.end = end; MinHeight = S.Hit; MinWidth = 60; FlowDirection = FlowDirection.LeftToRight; } double W => Math.Max(1, Bounds.Width - 24); double X(double v) => 12 + W * Math.Clamp((v - lo) / Math.Max(1e-9, hi - lo), 0, 1);
    public override void Render(DrawingContext c) { var v = get(); double y = Bounds.Height / 2, a = X(v.x), b = X(v.y), r = Math.Min(10, Bounds.Height / 2); c.FillRectangle(C.Clear, new(Bounds.Size)); c.DrawRectangle(C.Line, null, new RoundedRect(new Rect(12, y - 2, W, 4), 2)); c.DrawRectangle(C.Accent, null, new RoundedRect(new Rect(a, y - 2, Math.Max(0, b - a), 4), 2)); var ring = new Pen(C.Bg, 2); c.DrawEllipse(Brushes.White, ring, new Point(a, y), r, r); c.DrawEllipse(Brushes.White, ring, new Point(b, y), r, r); }
    protected override void OnPointerPressed(PointerPressedEventArgs e) { armed = true; at = e.GetPosition(this); was = get(); double a = X(was.x), b = X(was.y); which = at.X > a + 16 && at.X < b - 16 ? 2 : Math.Abs(at.X - a) < Math.Abs(at.X - b) || at.X < a ? 0 : 1; e.Pointer.Capture(this); } protected override void OnPointerMoved(PointerEventArgs e) { if (!armed) return; var p = e.GetPosition(this); if (!on) { if (Math.Abs(p.Y - at.Y) > 12) { armed = false; e.Pointer.Capture(null); return; } if (Math.Abs(p.X - at.X) < 5) return; if (a_same()) which = p.X < at.X ? 0 : 1; on = true; begin(); } e.Handled = true; Move(p.X); } bool a_same() => which != 2 && Math.Abs(X(was.x) - X(was.y)) < 2;
    void Move(double x) { float d = (float)((x - at.X) / W * (hi - lo)); var v = was; if (which == 0) v.x = Mathf.Clamp(was.x + d, (float)lo, was.y); else if (which == 1) v.y = Mathf.Clamp(was.y + d, was.x, (float)hi); else { d = Mathf.Clamp(d, (float)lo - was.x, (float)hi - was.y); v += new Vector2(d, d); } float step = Mathf.Pow(10, Mathf.Floor(Mathf.Log10(Mathf.Max(1e-6f, (float)(hi - lo)))) - 2); set(new(MathF.Round(v.x / step) * step, MathF.Round(v.y / step) * step)); InvalidateVisual(); }
    protected override void OnPointerReleased(PointerReleasedEventArgs e) => Done(); protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) => Done(); void Done() { if (on) end(); on = armed = false; } }
