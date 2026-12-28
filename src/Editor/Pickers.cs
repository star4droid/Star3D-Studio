using Avalonia; using Avalonia.Controls; using Avalonia.Input; using Avalonia.Layout; using Avalonia.Media; using Avalonia.Media.Imaging; using Avalonia.Threading; using SkiaSharp; using System; using System.Collections.Generic; using System.IO; using System.Runtime.InteropServices; using Avalonia.Platform; using System.Globalization; using System.Linq; using System.Threading.Tasks; using Avalonia.Controls.Presenters; using Avalonia.Controls.Primitives; using Avalonia.Controls.Templates; using Avalonia.Styling; using Star3D.Audio; using Star3D.InputSystem; using Star3D.Tilemaps; using Star3D.Timeline; using Star3D.UI; using Star3D.UIElements; using Star3D.Video; using TMPro;
namespace Star3D.Editor;
using Grid = Avalonia.Controls.Grid;
using Rect = Avalonia.Rect; using Color = Star3D.Color; using AColor = Avalonia.Media.Color;
static class Thumbs { private unsafe static Bitmap Hdr(byte[] d, int w)
{
    int num;
    int num2;
    Half[] array;
    if (HdrFile.Is(d))
    {
        (num, num2, array) = HdrFile.Read(d);
    }
    else
    {
        (int, int, byte[], Half[]) tuple2 = PictureFiles.Read(d) ?? throw new InvalidDataException();
        (num, num2, _, array) = tuple2;
        if (array == null)
        {
            w = Math.Min(w, num);
            int num3 = Math.Max(1, w * num2 / num);
            byte[] array2 = new byte[w * num3 * 4];
            for (int i = 0; i < num3; i++)
            {
                for (int j = 0; j < w; j++)
                {
                    Buffer.BlockCopy(tuple2.Item3, ((int)(((double)(num3 - 1 - i) + 0.5) * (double)num2 / (double)num3) * num + (int)(((double)j + 0.5) * (double)num / (double)w)) * 4, array2, (i * w + j) * 4, 4);
                }
            }
            fixed (byte* data = array2)
            {
                return new Bitmap(PixelFormat.Rgba8888, AlphaFormat.Unpremul, (nint)data, new PixelSize(w, num3), new Vector(96.0, 96.0), w * 4);
            }
        }
    }
    int num4 = Math.Max(1, w * num2 / num);
    byte[] array3 = new byte[w * num4 * 4];
    for (int k = 0; k < num4; k++)
    {
        for (int l = 0; l < w; l++)
        {
            int num5 = (int)(((double)(num4 - 1 - k) + 0.5) * (double)num2 / (double)num4) * num + (int)(((double)l + 0.5) * (double)num / (double)w);
            for (int m = 0; m < 3; m++)
            {
                float num6 = (float)array[num5 * 4 + m];
                array3[(k * w + l) * 4 + m] = (byte)(MathF.Pow(num6 / (1f + num6), 0.45454544f) * 255f);
            }
            array3[(k * w + l) * 4 + 3] = byte.MaxValue;
        }
    }
    fixed (byte* data2 = array3)
    {
        return new Bitmap(PixelFormat.Rgba8888, AlphaFormat.Opaque, (nint)data2, new PixelSize(w, num4), new Vector(96.0, 96.0), w * 4);
    }
} static readonly Dictionary<string, (DateTime t, Bitmap b)> cache = new(); public static Bitmap Get(string rel, int size = 128)
{
    string path = Project.Current.Full(rel);
    DateTime lastWriteTimeUtc = File.GetLastWriteTimeUtc(path);
    string key = rel + "|" + size;
    if (cache.TryGetValue(key, out (DateTime, Bitmap) value) && value.Item1 == lastWriteTimeUtc)
    {
        return value.Item2;
    }
    try
    {
        bool flag;
        switch (Path.GetExtension(path).ToLowerInvariant())
        {
        case ".hdr":
        case ".tga":
        case ".psd":
        case ".tif":
        case ".tiff":
        case ".exr":
            flag = true;
            break;
        default:
            flag = false;
            break;
        }
        if (flag)
        {
            Bitmap bitmap = Hdr(File.ReadAllBytes(path), size);
            cache[key] = (lastWriteTimeUtc, bitmap);
            return bitmap;
        }
        using FileStream stream = File.OpenRead(path);
        Bitmap bitmap2 = Bitmap.DecodeToWidth(stream, size);
        cache[key] = (lastWriteTimeUtc, bitmap2);
        return bitmap2;
    }
    catch (Exception)
    {
        cache[key] = (lastWriteTimeUtc, null);
        return null;
    }
}
    public static byte[] Png(Texture2D t) { int w = t.width, h = t.height; var o = new byte[w * h * 4]; for (int y = 0; y < h; y++) System.Buffer.BlockCopy(t.Raw, y * w * 4, o, (h - 1 - y) * w * 4, w * 4); using var b = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Unpremul)); System.Runtime.InteropServices.Marshal.Copy(o, 0, b.GetPixels(), o.Length); using var d = b.Encode(SKEncodedImageFormat.Png, 100); return d.ToArray(); }
    public static (int, int, byte[])? Decode(byte[] d) { using var src = SKBitmap.Decode(d); if (src == null) return null; int max = 4096; var bmp = src; if (src.Width > max || src.Height > max) { float k = Math.Min((float)max / src.Width, (float)max / src.Height); bmp = src.Resize(new SKImageInfo((int)(src.Width * k), (int)(src.Height * k)), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear)); } int w = bmp.Width, h = bmp.Height; var info = new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Unpremul); var px = new byte[w * h * 4]; var gc = System.Runtime.InteropServices.GCHandle.Alloc(px, System.Runtime.InteropServices.GCHandleType.Pinned); try { using var img = SKImage.FromBitmap(bmp); img.ReadPixels(info, gc.AddrOfPinnedObject(), w * 4, 0, 0); } finally { gc.Free(); } if (bmp != src) bmp.Dispose(); var o = new byte[px.Length]; for (int y = 0; y < h; y++) System.Buffer.BlockCopy(px, y * w * 4, o, (h - 1 - y) * w * 4, w * 4); return (w, h, o); } 
    public static Bitmap Whole(string rel)
    {
        string text = Project.Current.Full(rel);
        bool flag;
        switch (Path.GetExtension(text).ToLowerInvariant())
        {
        case ".hdr":
        case ".tga":
        case ".psd":
        case ".tif":
        case ".tiff":
        case ".exr":
            flag = true;
            break;
        default:
            flag = false;
            break;
        }
        if (!flag)
        {
            return new Bitmap(text);
        }
        return Hdr(File.ReadAllBytes(text), 8192);
    }
}
static class Picker {
    public static IBrush Brush(Color c, bool a = true) => new SolidColorBrush(AColor.FromArgb((byte)(a ? Mathf.Clamp01(c.a) * 255 : 255), (byte)(Mathf.Clamp01(c.r) * 255), (byte)(Mathf.Clamp01(c.g) * 255), (byte)(Mathf.Clamp01(c.b) * 255))); public static Control Chip(Color c) { var g = new Grid { RowDefinitions = new("*,8"), Margin = new(4), MinHeight = 36 }; if (c.a >= .999f) g.RowDefinitions = new("*,0"); g.Children.Add(new Border { Background = Brush(c, false), CornerRadius = new(5) }); var a = new Border { Background = Brushes.Black, Margin = new(0, 2, 0, 0), CornerRadius = new(3) }; var w = new Grid { ColumnDefinitions = new($"{Math.Max(.001f, Mathf.Clamp01(c.a)).ToString(System.Globalization.CultureInfo.InvariantCulture)}*,{Math.Max(.001f, 1 - Mathf.Clamp01(c.a)).ToString(System.Globalization.CultureInfo.InvariantCulture)}*") }; w.Children.Add(new Border { Background = Brushes.White, CornerRadius = new(3) }); a.Child = w; Grid.SetRow(a, 1); g.Children.Add(a); return g; }
    /// Everything of one kind: objects in the scene and files in the project.
    /// Everything that fits a field of this type: from the scene and the files, or from one file.
    internal static List<(string name, string detail, string icon, Func<Object> get, string key)> Options(Type t, string only = null)
{
    List<(string name, string detail, string icon, Func<Object> get, string key)> list = new List<(string name, string detail, string icon, Func<Object> get, string key)> { (L.T("None"), "", "x", () => (Object)null, "") };
    bool comp = typeof(Component).IsAssignableFrom(t);
    if (only == null && ((t == typeof(GameObject)) | comp))
    {
        foreach (GameObject g in EditorState.All())
        {
            if (t == typeof(GameObject))
            {
                list.Add((g.name, PathOf(g), "cuboid", () => g, g.GetInstanceID().ToString() ?? ""));
                continue;
            }
            Component[] components = g.GetComponents(t);
            foreach (Component c in components)
            {
                list.Add((g.name, PathOf(g) + " (" + c.GetType().Name + ")", "component", () => c, c.GetInstanceID().ToString() ?? ""));
            }
        }
    }
    Project p = Project.Current;
    IEnumerable<string> files = only == null ? p.AllFiles : new[] { only };
    foreach (string item4 in files.OrderBy((string result) => result))
    {
        string text = Path.GetExtension(item4).ToLowerInvariant();
        string gd = p.GuidOf(item4);
        if (((t == typeof(GameObject)) | comp) && text == ".prefab")
        {
            if (!comp || (Assets.Get(gd) as PrefabAsset)?.Root?.GetComponent(t) != null)
            {
                list.Add((Path.GetFileNameWithoutExtension(item4), item4, "package", () =>
                {
                    GameObject gameObject = (Assets.Get(gd) as PrefabAsset)?.Root;
                    return (!comp) ? ((Object)gameObject) : ((Object)(gameObject?.GetComponent(t)));
                }, gd));
            }
        }
        else if (t == typeof(AudioClip) && GameFiles.IsSound(item4))
        {
            list.Add((Path.GetFileNameWithoutExtension(item4), item4, "audio-waveform", () => Assets.Get(gd), gd));
        }
        else if (t == typeof(InputActionAsset) && text == ".inputactions")
        {
            list.Add((Path.GetFileNameWithoutExtension(item4), item4, "gamepad-2", () => Assets.Get(gd), gd));
        }
        else if (t == typeof(InputActionReference) && text == ".inputactions" && Assets.Get(gd) is InputActionAsset { maps: var maps } inputActionAsset)
        {
            foreach (InputAction item5 in maps.SelectMany((InputActionMap inputActionMap) => inputActionMap.acts))
            {
                InputActionReference rf = inputActionAsset.Part(item5.Id);
                list.Add((rf.name, item4, "zap", () => rf, rf.guid));
            }
        }
        else
        {
            if (t == typeof(InputActionReference))
            {
                continue;
            }
            if (t == typeof(AudioMixerGroup) && text == ".mixer" && Assets.Get(gd) is AudioMixer audioMixer)
            {
                foreach (MixerStrip strip in audioMixer.strips)
                {
                    AudioMixerGroup gr = audioMixer.Group(strip.id);
                    list.Add((audioMixer.PathOf(strip.id), item4, "sliders-horizontal", () => gr, gr.guid));
                }
            }
            else if ((t.IsAssignableFrom(typeof(Material)) && text == ".mat") || (t.IsAssignableFrom(typeof(PhysicsMaterial)) && text == ".physicmaterial") || (t.IsAssignableFrom(typeof(PhysicsMaterial2D)) && text == ".physicsmaterial2d") || (t.IsAssignableFrom(typeof(Texture2D)) && GameFiles.IsImage(item4)) || (typeof(Texture).IsAssignableFrom(t) && t.IsAssignableFrom(typeof(RenderTexture)) && (text == ".rendertexture" || text == ".customrendertexture") && typeof(Texture).IsAssignableFrom(t)) || (t == typeof(VisualTreeAsset) && text == ".uxml") || (t == typeof(StyleSheet) && (text == ".uss" || text == ".tss") && t == typeof(StyleSheet)) || (t == typeof(VideoClip) && GameFiles.IsVideo(item4)) || (t == typeof(TimelineAsset) && text == ".playable") || (t == typeof(Star3D.VFX.VisualEffectAsset) && text == ".vfx") || (t == typeof(TerrainData) && text == ".terrain") || (t == typeof(TerrainLayer) && text == ".terrainlayer") || (t == typeof(Shader) && (text == ".shader" || text == ".shadergraph") && t == typeof(Shader)) || (typeof(ScriptableObject).IsAssignableFrom(t) && text == ".asset" && t.IsInstanceOfType(Assets.Get(gd))))
            {
                string? fileNameWithoutExtension = Path.GetFileNameWithoutExtension(item4);
                string item;
                if (text == ".mat")
                {
                    item = "palette";
                }
                else
                {
                    item = (GameFiles.IsImage(item4) ? "image" : "file");
                }
                list.Add((fileNameWithoutExtension, item4, item, () => Assets.Get(gd), gd));
            }
        }
    }
    if (t.IsAssignableFrom(typeof(Tile)) && typeof(ScriptableObject).IsAssignableFrom(t) && t != typeof(ScriptableObject))
    {
        foreach (string item6 in from result in files
            where GameFiles.IsImage(result) && (string?)Project.Meta(p.Full(result))?["type"] == "sprite"
            orderby result
            select result)
        {
            if (!(Assets.Get(p.GuidOf(item6)) is Texture2D texture2D))
            {
                continue;
            }
            foreach (Sprite sprite in texture2D.sprites)
            {
                Tile tl = texture2D.TileOf(sprite);
                list.Add((sprite.name, item6, "layout-grid", () => tl, tl.guid));
            }
        }
    }
    if (t == typeof(Sprite))
    {
        foreach (string item7 in from result in files
            where GameFiles.IsImage(result) && (string?)Project.Meta(p.Full(result))?["type"] == "sprite"
            orderby result
            select result)
        {
            if (!(Assets.Get(p.GuidOf(item7)) is Texture2D texture2D2))
            {
                continue;
            }
            foreach (Sprite sp in texture2D2.sprites)
            {
                list.Add((sp.name, item7, "image", () => sp, sp.guid));
            }
        }
    }
    foreach (string item8 in files.OrderBy((string result) => result))
    {
        string text2 = Path.GetExtension(item8).ToLowerInvariant();
        string gd2 = p.GuidOf(item8);
        string fileNameWithoutExtension2 = Path.GetFileNameWithoutExtension(item8);
        if (Project.IsModel(item8))
        {
            if (t == typeof(GameObject))
            {
                list.Add((fileNameWithoutExtension2, item8, "package", () => (Assets.Get(gd2) as PrefabAsset)?.Root, gd2));
            }
            else
            {
                if (!typeof(Asset).IsAssignableFrom(t) || t.IsAssignableFrom(typeof(PrefabAsset)) || !(t != typeof(ScriptableObject)) || !(t.Assembly == typeof(Asset).Assembly) || !(Assets.Get(gd2) is ModelAsset modelAsset))
                {
                    continue;
                }
                foreach (KeyValuePair<string, Asset> part in modelAsset.Parts)
                {
                    var (_, x) = part;
                    if (t.IsInstanceOfType(x))
                    {
                        string name = x.name;
                        string item2;
                        if (x is Mesh)
                        {
                            item2 = "cuboid";
                        }
                        else if (x is AnimationClip)
                        {
                            item2 = "film";
                        }
                        else if (x is Texture2D)
                        {
                            item2 = "image";
                        }
                        else
                        {
                            item2 = ((x is Material) ? "palette" : "person-standing");
                        }
                        list.Add((name, item8, item2, () => x, x.guid));
                    }
                }
            }
        }
        else if ((t.IsAssignableFrom(typeof(AnimationClip)) && text2 == ".anim") || (t.IsAssignableFrom(typeof(AvatarMask)) && text2 == ".mask") || (typeof(RuntimeAnimatorController).IsAssignableFrom(t) && ((text2 == ".controller" && t.IsAssignableFrom(typeof(AnimatorController))) || (text2 == ".overridecontroller" && t.IsAssignableFrom(typeof(AnimatorOverrideController))))))
        {
            string item3;
            if (text2 == ".anim")
            {
                item3 = "film";
            }
            else
            {
                item3 = ((text2 == ".mask") ? "person-standing" : "workflow");
            }
            list.Add((fileNameWithoutExtension2, item8, item3, () => Assets.Get(gd2), gd2));
        }
    }
    if (t.IsAssignableFrom(typeof(Mesh)))
    {
        PrimitiveType[] values = Enum.GetValues<PrimitiveType>();
        for (int num = 0; num < values.Length; num++)
        {
            PrimitiveType q = values[num];
            list.Add((q.ToString(), "", "cuboid", () => Mesh.Builtin(q), "builtin/" + q));
        }
    }
    if (t.IsAssignableFrom(typeof(TMP_FontAsset)) && typeof(Font).IsAssignableFrom(t))
    {
        list.Add((L.T("Default font"), "", "type", () => (Object)null, ""));
        foreach (string item9 in from result in files.Where(GameFiles.IsFont)
            orderby result
            select result)
        {
            string gd3 = p.GuidOf(item9);
            list.Add((Path.GetFileNameWithoutExtension(item9), item9, "type", () => Assets.Get(gd3), gd3));
        }
    }
    if (t == typeof(Sprite))
    {
        string[] names = Skin.Names;
        foreach (string n in names)
        {
            list.Add((n, L.T("Built in"), "square", () => Skin.Get(n), "builtin/UI/" + n));
        }
    }
    if (t == typeof(Material))
    {
        list.Add(("Default-Material", "", "palette", () => Material.Default, "builtin/Default-Material"));
    }
    return list;
}
    public static void Object(Type t, Object now, Action<Object> done)
{
    List<(string name, string detail, string icon, Func<Object> get, string key)> list = Options(t);
    List(L.T("Choose") + ": " + t.Name, list.Select(((string name, string detail, string icon, Func<Object> get, string key) i) => ((string name, string detail, string icon, Action))(name: i.name, detail: i.detail, icon: i.icon, () =>
    {
        done(i.get());
    })).ToList());
}
    static string PathOf(GameObject g) { var l = new List<string>(); for (var t = g.transform.parent; t != null; t = t.parent) l.Insert(0, t.name); return string.Join("/", l); }
    /// A searchable list that stays quick with thousands of items.
    public static Control List(string title, List<(string name, string detail, string icon, Action run)> items, Action closed = null) { Control top = null; var g = new Grid { RowDefinitions = new("Auto,*") }; var q = Ui.Input("", hint: L.T("Search")); q.Margin = new(12, 6); g.Children.Add(q); var lb = Virtual<(string name, string detail, string icon, Action run)>(i => { var r = new Grid { ColumnDefinitions = new("44,*"), MinHeight = S.Hit }; r.Children.Add(new Icon(i.icon, 20, C.Dim)); var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new(0, 4, 12, 4) }; s.Children.Add(Ui.Text(i.name, 14.5, wrap: false)); if (!string.IsNullOrEmpty(i.detail)) { var d = Ui.Text(i.detail, 12.5, C.Dim, false); s.Children.Add(d); } Grid.SetColumn(s, 1); r.Children.Add(s); return new Btn(null, null, () => { Ui.Close(top); i.run(); }, tip: i.name + (string.IsNullOrEmpty(i.detail) ? "" : "\n" + i.detail)) { Child = r, HorizontalAlignment = HorizontalAlignment.Stretch, Quiet = true }; }); lb.ItemsSource = items; q.TextChanged += (_, _) => { var s = q.Text ?? ""; lb.ItemsSource = s == "" ? items : items.Where(i => i.name.Contains(s, StringComparison.OrdinalIgnoreCase) || i.detail.Contains(s, StringComparison.OrdinalIgnoreCase)).ToList(); }; Grid.SetRow(lb, 1); g.Children.Add(lb); return top = Ui.Sheet(title, g, tall: true, closed: closed); }
    public static ListBox Virtual<T>(Func<T, Control> make) { var l = new ListBox { Background = C.Clear, BorderThickness = new(0), Padding = new(0), ItemTemplate = new Avalonia.Controls.Templates.FuncDataTemplate<T>((x, _) => x is null ? null : make(x), false) }; ScrollViewer.SetHorizontalScrollBarVisibility(l, Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled); l.Styles.Add(new Avalonia.Styling.Style(x => Avalonia.Styling.Selectors.OfType<ListBoxItem>(x)) { Setters = { new Avalonia.Styling.Setter(ListBoxItem.PaddingProperty, new Thickness(0)), new Avalonia.Styling.Setter(ListBoxItem.MinHeightProperty, 0d), new Avalonia.Styling.Setter(ListBoxItem.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch), new Avalonia.Styling.Setter(ListBoxItem.FocusableProperty, false), new Avalonia.Styling.Setter(ListBoxItem.BackgroundProperty, C.Clear) } });
        // the rows show for themselves what is chosen: the list's own marking would stay on the row that was held
        l.Styles.Add(new Avalonia.Styling.Style(x => Avalonia.Styling.Selectors.OfType<Avalonia.Controls.Presenters.ContentPresenter>(Avalonia.Styling.Selectors.Template(Avalonia.Styling.Selectors.OfType<ListBoxItem>(x)))) { Setters = { new Avalonia.Styling.Setter(Avalonia.Controls.Presenters.ContentPresenter.BackgroundProperty, C.Clear) } }); l.SelectionChanged += (_, _) => { if (l.SelectedIndex >= 0) Dispatcher.UIThread.Post(() => l.SelectedIndex = -1); }; return l; }
    /// The components added most, in any project; what was added lately counts more.
    static List<(string name, float n)> Used() => Prefs.Get("used").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split(':')).Where(x => x.Length == 2).Select(x => (x[0], float.TryParse(x[1], System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : 0)).OrderByDescending(x => x.Item2).ToList();
    public static void Count(Type t) { var l = Used().Select(x => (x.name, n: x.n * .93f)).ToList(); int i = l.FindIndex(x => x.name == t.FullName); if (i >= 0) l[i] = (l[i].name, l[i].n + 1); else l.Add((t.FullName, 1)); Prefs.Set("used", string.Join(",", l.OrderByDescending(x => x.n).Take(40).Select(x => x.name + ":" + x.n.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)))); }
    public static Type[] Often(int most) => Used().Select(x => Types.Components.FirstOrDefault(t => t.FullName == x.name)).Where(t => t != null).Take(most).ToArray();
    private static string Group(Type t)
{
    string name = t.Name;
    if (name == "PlayerInput" || name == "PlayerInputManager")
    {
        return "Input";
    }
    if (t.Name == "UIDocument")
    {
        name = "UI";
    }
    else
    {
        string text;
        if (t.Namespace == "Star3D.Localization.Components")
        {
            text = "Languages";
        }
        else
        {
            string text2;
            if (t.Namespace == "Star3D.Cinema" || t.Namespace == "Cinemachine")
            {
                text2 = "Cameras";
            }
            else
            {
                string text8;
                switch (t.Name)
                {
                default:
                {
                    string? text3 = t.Namespace;
                    if (text3 == null || !text3.EndsWith("Rigging"))
                    {
                        string text4;
                        if (t.Name.StartsWith("Audio"))
                        {
                            text4 = "Audio";
                        }
                        else
                        {
                            string text5;
                            if (t == typeof(ParticleSystem) || typeof(FlowRenderer).IsAssignableFrom(t))
                            {
                                text5 = "Effects";
                            }
                            else
                            {
                                string text6;
                                if (typeof(Collider2D).IsAssignableFrom(t) || typeof(Joint2D).IsAssignableFrom(t) || typeof(Effector2D).IsAssignableFrom(t) || t == typeof(Rigidbody2D) || t == typeof(ConstantForce2D))
                                {
                                    text6 = "2D physics";
                                }
                                else
                                {
                                    string text7 = t.Namespace;
                                    bool flag = text7 == "Star3D.Tilemaps" || text7 == "Star3D.U2D.IK";
                                    if (!flag)
                                    {
                                        bool flag2;
                                        switch (t.Name)
                                        {
                                        case "Grid":
                                        case "SpriteRenderer":
                                        case "SpriteMask":
                                        case "SortingGroup":
                                            flag2 = true;
                                            break;
                                        default:
                                            flag2 = false;
                                            break;
                                        }
                                        flag = flag2;
                                    }
                                    if (flag)
                                    {
                                        text6 = "2D object";
                                    }
                                    else if (t.Namespace == "Star3D.UI")
                                    {
                                        text6 = ((typeof(ILayoutController).IsAssignableFrom(t) || t.Name == "LayoutElement") ? "Layout" : "UI");
                                    }
                                    else if (t.Namespace == "TMPro" || t == typeof(Canvas) || t == typeof(CanvasGroup) || t == typeof(RectTransform))
                                    {
                                        text6 = "UI";
                                    }
                                    else if (t.Namespace == "Star3D.EventSystems")
                                    {
                                        text6 = "Events";
                                    }
                                    else
                                    {
                                        text6 = ((typeof(Collider).IsAssignableFrom(t) || typeof(Joint).IsAssignableFrom(t) || t == typeof(Rigidbody) || t == typeof(ConstantForce) || t == typeof(ArticulationBody)) ? "Physics" : "Rendering");
                                    }
                                }
                                text5 = text6;
                            }
                            text4 = text5;
                        }
                        text8 = text4;
                        break;
                    }
                    goto case "Rig";
                }
                case "Rig":
                case "RigBuilder":
                case "BoneRenderer":
                    text8 = "Animation";
                    break;
                }
                text2 = text8;
            }
            text = text2;
        }
        name = text;
    }
    return name;
}
    public static Task<Type> Component(Main main)
{
    TaskCompletionSource<Type> r = new TaskCompletionSource<Type>();
    List<(string, string, string, Action)> list = new List<(string, string, string, Action)> { (L.T("New script"), "", "plus", async () =>
    {
        string text = await Ui.Ask(L.T("Script name"), "NewScript", L.T("Create"));
        r.TrySetResult(null);
        if (!string.IsNullOrEmpty(text))
        {
            long[] attach = EditorState.Selection.Select((GameObject g) => g.fileId).ToArray();
            await main.NewScript(text, "Assets/Scripts", attach);
        }
    }) };
    Type[] often = Often(8);
    Type[] array = often;
    foreach (Type t in array)
    {
        list.Add(One(t, L.T("Used often")));
    }
    foreach (Type t2 in (from type in Types.Components
        where !often.Contains(type, null) && type.Namespace != "Cinemachine" && (type.IsPublic || type.Assembly != typeof(GameObject).Assembly)
        where type != typeof(Transform) && type != typeof(MissingScript) && type != typeof(MonoBehaviour) && type != typeof(Behaviour) && type != typeof(Component)
        orderby type.Assembly == typeof(GameObject).Assembly
        select type).ThenBy(Group).ThenBy((Type type) => type.Name))
    {
        list.Add((InspectorPanel.Nice(t2.Name), (t2.Assembly == typeof(GameObject).Assembly) ? L.T(Group(t2)) : "C#", InspectorPanel.IconOf(t2), () =>
        {
            r.TrySetResult(t2);
        }));
    }
    List(L.T("Add component"), list, () =>
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (!Ui.AnyOpen)
            {
                r.TrySetResult(null);
            }
        }, DispatcherPriority.Background);
    });
    return r.Task;
    (string, string, string, Action) One(Type type, string about)
    {
        return (InspectorPanel.Nice(type.Name), about, InspectorPanel.IconOf(type), () =>
        {
            r.TrySetResult(type);
        });
    }
}
    public static void Color(Color start, Action begin, Action<Color> set, Action end) { Star3D.Color.RGBToHSV(start, out var h, out var s, out var v); float a = start.a, mul = Mathf.Max(1, Mathf.Max(start.r, Mathf.Max(start.g, start.b))); v = Mathf.Min(v / mul, 1); var p = new StackPanel { Margin = new(12, 4, 12, 8), Spacing = 2 }; var chips = new Grid { ColumnDefinitions = new("*,*"), Height = 48, Margin = new(8, 0) }; var now = new Border(); chips.Children.Add(new Border { Background = Brush(start), CornerRadius = new(8, 0, 0, 8) }); now.CornerRadius = new(0, 8, 8, 0); Grid.SetColumn(now, 1); chips.Children.Add(now); bool small = Ui.Area.Height < 480; if (small) chips.Height = 30; var rows = new Avalonia.Controls.Primitives.UniformGrid { Columns = small && Ui.Area.Width >= 620 ? 2 : 1 }; p.Children.Add(chips); p.Children.Add(rows); begin(); TextBox hex = null; var sl = new List<Slide>(); Star3D.Color Cur() { var c = Star3D.Color.HSVToRGB(h, s, v); return new(c.r * mul, c.g * mul, c.b * mul, a); } void Paint(bool text = true) { var c = Cur(); now.Background = Brush(c); set(c); sl[0].Track = Grad(Enumerable.Range(0, 7).Select(i => Star3D.Color.HSVToRGB(i / 6f, 1, 1))); sl[1].Track = Grad([Star3D.Color.HSVToRGB(h, 0, v), Star3D.Color.HSVToRGB(h, 1, v)]); sl[2].Track = Grad([Star3D.Color.black, Star3D.Color.HSVToRGB(h, s, 1)]); var o = Star3D.Color.HSVToRGB(h, s, v); sl[3].Track = Grad([new(.2f, .2f, .2f), o]); foreach (var x in sl) x.InvalidateVisual(); if (text && hex != null) hex.Text = $"{B(c.r / mul):X2}{B(c.g / mul):X2}{B(c.b / mul):X2}{B(a):X2}"; } static int B(float f) => (int)(Mathf.Clamp01(f) * 255 + .5f); static IBrush Grad(IEnumerable<Star3D.Color> c) { var l = c.ToArray(); var g = new LinearGradientBrush { StartPoint = new(0, 0, RelativeUnit.Relative), EndPoint = new(1, 0, RelativeUnit.Relative) }; for (int i = 0; i < l.Length; i++) g.GradientStops.Add(new(AColor.FromRgb((byte)B(l[i].r), (byte)B(l[i].g), (byte)B(l[i].b)), (double)i / (l.Length - 1))); return g; } void Add(string n, Func<double> get, Action<double> put) { var x = new Slide(0, 1, get, y => { put(y); Paint(); }, () => { }, () => { }); sl.Add(x); rows.Children.Add(new Row(Ui.Text(L.T(n), 14, C.Dim), x, 150)); } Add("Hue", () => h, x => h = (float)Math.Min(x, .9999)); Add("Saturation", () => s, x => s = (float)x); Add("Brightness", () => v, x => v = (float)x); Add("Alpha", () => a, x => a = (float)x); hex = Ui.Input("", t => { t = t.Trim().TrimStart('#'); if (t.Length is 6 or 8 && uint.TryParse(t, System.Globalization.NumberStyles.HexNumber, null, out var n)) { if (t.Length == 6) n = n << 8 | 255; Star3D.Color.RGBToHSV(new((n >> 24) / 255f, (n >> 16 & 255) / 255f, (n >> 8 & 255) / 255f), out h, out s, out v); a = (n & 255) / 255f; } Paint(); }); hex.FlowDirection = FlowDirection.LeftToRight; hex.FontFamily = C.Mono; rows.Children.Add(new Row(Ui.Text("Hex", 14, C.Dim), hex, 120)); Paint(); Control top = null; top = Ui.Sheet(L.T("Color"), Ui.Scroll(p), [new Btn(null, L.T("Cancel"), () => { set(start); Ui.Close(top); }), new Btn(null, L.T("Done"), () => Ui.Close(top), true)], closed: end, width: small && Ui.Area.Width >= 620 ? 720 : 460); }
}
/// A small picture of a curve; pressing it opens the editor.
sealed class CurveBox : Control { AnimationCurve c; public CurveBox(AnimationCurve curve, Action<AnimationCurve> set)
{
    CurveBox curveBox = this;
    c = curve ?? new AnimationCurve();
    MinHeight = 48.0;
    FlowDirection = FlowDirection.LeftToRight;
    Cursor = new Avalonia.Input.Cursor(StandardCursorType.Hand);
    Tapped += (object? _, TappedEventArgs _) =>
    {
        CurveEditor.Open(curveBox.c, (AnimationCurve x) =>
        {
            curveBox.c = x;
            set(x);
            curveBox.InvalidateVisual();
        });
    };
} public override void Render(DrawingContext d) { d.DrawRectangle(C.Field, new Pen(C.Line), new RoundedRect(new Rect(Bounds.Size).Deflate(.5), 6)); CurveEditor.Draw(d, c, new Rect(6, 6, Math.Max(1, Bounds.Width - 12), Math.Max(1, Bounds.Height - 12)), C.Accent, null); } }
sealed class CurveEditor : Control { AnimationCurve c; int sel = -1; bool drag; Rect area; public Action Changed; double t0, t1, v0, v1; CurveEditor(AnimationCurve c) { this.c = c; FlowDirection = FlowDirection.LeftToRight; MinHeight = 60; Range(); }
    static (double, double, double, double) Limits(AnimationCurve c) { if (c.length == 0) return (0, 1, 0, 1); double a = c.keys.Min(k => k.time), b = c.keys.Max(k => k.time), lo = double.MaxValue, hi = double.MinValue; for (int i = 0; i <= 60; i++) { double v = c.Evaluate((float)(a + (b - a) * i / 60)); lo = Math.Min(lo, v); hi = Math.Max(hi, v); } if (b - a < 1e-4) b = a + 1; if (hi - lo < 1e-4) { hi += .5; lo -= .5; } return (a, b, lo, hi); } void Range() { (t0, t1, v0, v1) = Limits(c); double m = (t1 - t0) * .08, n = (v1 - v0) * .15; t0 -= m; t1 += m; v0 -= n; v1 += n; }
    public static void Draw(DrawingContext d, AnimationCurve c, Rect r, IBrush b, (double, double, double, double)? lim) { var (a, e, lo, hi) = lim ?? Limits(c); if (c.length == 0) return; var g = new StreamGeometry(); using (var x = g.Open()) for (int i = 0; i <= 100; i++) { double t = a + (e - a) * i / 100; var p = new Point(r.X + r.Width * i / 100, r.Bottom - (c.Evaluate((float)t) - lo) / (hi - lo) * r.Height); if (i == 0) x.BeginFigure(p, false); else x.LineTo(p); } d.DrawGeometry(null, new Pen(b, 2), g); } Point P(Keyframe k) => new(area.X + (k.time - t0) / (t1 - t0) * area.Width, area.Bottom - (k.value - v0) / (v1 - v0) * area.Height);
    public override void Render(DrawingContext d) { area = new(8, 8, Math.Max(1, Bounds.Width - 16), Math.Max(1, Bounds.Height - 16)); d.FillRectangle(C.Field, new(Bounds.Size)); for (int i = 0; i <= 4; i++) { double x = area.X + area.Width * i / 4, y = area.Y + area.Height * i / 4; d.DrawLine(new Pen(C.Line), new(x, area.Y), new(x, area.Bottom)); d.DrawLine(new Pen(C.Line), new(area.X, y), new(area.Right, y)); void Mark(double n, double px, double py) => d.DrawText(new FormattedText(n.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture), System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(C.Font), S.Pt(11), C.Dim), new(px + 4, py - S.Pt(18))); if (i < 4) Mark(v1 + (v0 - v1) * (i + 1) / 4, area.X, y + area.Height / 4); if (i is > 0 and < 4) Mark(t0 + (t1 - t0) * i / 4, x, area.Bottom); } Draw(d, c, area, C.Accent, (t0, t1, v0, v1)); for (int i = 0; i < c.length; i++) d.DrawEllipse(i == sel ? C.Warn : Brushes.White, null, P(c[i]), i == sel ? 9 : 7, i == sel ? 9 : 7); }
    protected override void OnPointerPressed(PointerPressedEventArgs e) { var p = e.GetPosition(this); int best = -1; double bd = 26; for (int i = 0; i < c.length; i++) { var q = P(c[i]); double l = Math.Sqrt(Math.Pow(q.X - p.X, 2) + Math.Pow(q.Y - p.Y, 2)); if (l < bd) { bd = l; best = i; } } if (best < 0 && e.ClickCount == 2) { best = c.AddKey((float)(t0 + (p.X - area.X) / area.Width * (t1 - t0)), (float)(v0 + (area.Bottom - p.Y) / area.Height * (v1 - v0))); Smooth(); } sel = best; drag = best >= 0; e.Pointer.Capture(this); e.Handled = true; InvalidateVisual(); Changed?.Invoke(); } protected override void OnPointerMoved(PointerEventArgs e) { if (!drag || sel < 0) return; var p = e.GetPosition(this); double t = t0 + (p.X - area.X) / area.Width * (t1 - t0), v = v0 + (area.Bottom - p.Y) / area.Height * (v1 - v0); if (sel > 0) t = Math.Max(t, c[sel - 1].time + 1e-3); if (sel < c.length - 1) t = Math.Min(t, c[sel + 1].time - 1e-3); Put((float)t, (float)v); e.Handled = true; } protected override void OnPointerReleased(PointerReleasedEventArgs e) { drag = false; Range(); InvalidateVisual(); }
    void Put(float t, float v) { var k = c.list[sel]; k.time = t; k.value = v; c.list[sel] = k; Smooth(); InvalidateVisual(); Changed?.Invoke(); } void Smooth() { for (int i = 0; i < c.length; i++) { var k = c.list[i]; float a = i > 0 ? (k.value - c[i - 1].value) / (k.time - c[i - 1].time) : 0, b = i < c.length - 1 ? (c[i + 1].value - k.value) / (c[i + 1].time - k.time) : 0; float m = i == 0 || i == c.length - 1 ? 0 : a * b <= 0 ? 0 : (a + b) / 2; k.inTangent = k.outTangent = m; c.list[i] = k; } }
    public static void Open(AnimationCurve src, Action<AnimationCurve> done) { var c = new AnimationCurve(src.keys) { preWrapMode = src.preWrapMode, postWrapMode = src.postWrapMode }; var ed = new CurveEditor(c); var g = new Grid { RowDefinitions = new("*,Auto"), Margin = new(12, 4) }; g.Children.Add(ed); var row = new WrapPanel { ItemSpacing = 4, LineSpacing = 4, Margin = new(0, 4) }; TextBox tb = null, vb = null; void Num(ref TextBox b, string n, Action<float> put) { b = Ui.Input("", s => { if (float.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, out var f) && ed.sel >= 0) put(f); }, null, true); b.Width = Math.Ceiling(84 * Math.Clamp(S.Scale, 1, 1.5)); var tx = Ui.Text(L.T(n), 14, C.Dim); tx.Margin = new(6, 0, 2, 0); tx.MaxWidth = 110; row.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { tx, b } }); } Num(ref tb, "Time", f => ed.Put(f, c[ed.sel].value)); Num(ref vb, "Curve value", f => ed.Put(c[ed.sel].time, f)); var both = new StackPanel { Orientation = Orientation.Horizontal }; row.Children.Add(both); both.Children.Add(new Btn("plus", null, () => { c.AddKey((float)(ed.t0 + ed.t1) / 2, c.Evaluate((float)(ed.t0 + ed.t1) / 2)); ed.Smooth(); ed.InvalidateVisual(); }, tip: L.T("Add"))); var del = new Btn("trash-2", null, () => { if (ed.sel >= 0 && c.length > 1) { c.RemoveKey(ed.sel); ed.sel = -1; ed.InvalidateVisual(); ed.Changed(); } }, tip: L.T("Delete")); both.Children.Add(del); ed.Changed = () => { bool on = ed.sel >= 0; tb.IsEnabled = vb.IsEnabled = on; del.Off = !on; if (!on) { tb.Text = vb.Text = ""; return; } tb.Text = c[ed.sel].time.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); vb.Text = c[ed.sel].value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); }; ed.Changed(); Grid.SetRow(row, 1); g.Children.Add(row); Control top = null; var sv = Ui.Scroll(g); sv.SizeChanged += (_, _) => { row.Measure(new(Math.Max(1, sv.Bounds.Width - 24), double.PositiveInfinity)); g.Height = Math.Max(sv.Bounds.Height - 8, row.DesiredSize.Height + 90); }; top = Ui.Sheet(L.T("Curve"), sv, [new Btn(null, L.T("Cancel"), () => Ui.Close(top)), new Btn(null, L.T("Done"), () => { Ui.Close(top); done(c); }, true)], tall: true); } }
static class PrefabOps {
    /// Makes an object of the scene an instance of the prefab that was just written from it.
    public static void Connect(GameObject g, string guid) { if (guid == null) return; g.prefabGuid = guid; void Link(GameObject x) { x.prefabId = x.fileId; foreach (var c in x.GetComponents<Component>()) c.prefabId = c.fileId; if (x != g) x.prefabGuid = null; foreach (Transform k in x.transform) Link(k.gameObject); } Link(g); }
    public static void Make(GameObject g, string folder = "Assets/Prefabs") { Directory.CreateDirectory(Project.Current.Full(folder)); EditorState.Do(L.T("Make prefab"), () => { var j = SceneFile.WritePrefab(g); var p = Project.Current.CreateFile(folder, g.name, ".prefab", j); Connect(g, Project.Current.GuidOf(p)); Ui.Toast(p); }); EditorState.RaiseSelection(); }
    public static void Unpack(GameObject g) => EditorState.Do(L.T("Unpack prefab"), () => { g.prefabGuid = null; foreach (var t in g.GetComponentsInChildren<Transform>(true)) { t.gameObject.prefabId = 0; foreach (var c in t.gameObject.GetComponents<Component>()) c.prefabId = 0; } });
    /// Writes this instance's differences into the prefab file, keeping the file's ids so other instances stay linked.
    public static void Apply(GameObject g) { if (Assets.Get(g.prefabGuid) is not PrefabAsset p) return; EditorState.Do(L.T("Apply to prefab"), () => { var all = g.GetComponentsInChildren<Transform>(true).SelectMany(t => t.gameObject.GetComponents<Component>().Cast<Star3D.Object>().Prepend(t.gameObject)).ToArray(); var keep = all.ToDictionary(o => o, o => (o.fileId, o.prefabId)); var guid = g.prefabGuid; g.prefabGuid = null; var pos = g.transform.localPosition; var rot = g.transform.localEulerAngles; var root = p.Root.transform; g.transform.localPosition = root.localPosition; g.transform.localEulerAngles = root.localEulerAngles; foreach (var o in all) { if (o.prefabId == 0) o.prefabId = o.fileId = System.Random.Shared.NextInt64(1, 1L << 50); else o.fileId = o.prefabId; } var j = SceneFile.WritePrefab(g); g.prefabGuid = guid; g.transform.localPosition = pos; g.transform.localEulerAngles = rot; foreach (var o in all) { var id = o.fileId; o.fileId = keep[o].fileId; o.prefabId = id; } p.Reset(j); Project.Current.SaveAsset(p); }); EditorState.SwapAssets(); }
    public static void Revert(GameObject g) { if (Assets.Get(g.prefabGuid) is not PrefabAsset p) return; EditorState.Do(L.T("Revert to prefab"), () => { var pos = g.transform.localPosition; var rot = g.transform.localEulerAngles; var n = Star3D.Object.Instantiate(p.Root); n.name = g.name; n.transform.SetParent(g.transform.parent, false); n.transform.localPosition = pos; n.transform.localEulerAngles = rot; n.transform.SetSiblingIndex(g.transform.GetSiblingIndex()); Star3D.Object.DestroyImmediate(g); EditorState.Select(n); }); }
}
