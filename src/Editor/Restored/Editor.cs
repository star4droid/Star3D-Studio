using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Star3D.Localization;
using Star3D.Localization.Settings;
using Star3D.Localization.Tables;
using Star3D.U2D.Animation;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEditor;

namespace Star3D.Editor; using MenuItem = UnityEditor.MenuItem;

internal sealed class TextureInspector : UserControl
{
    private readonly Main main;

    private readonly string rel;

    private readonly InspectorPanel insp;

    private readonly StackPanel body = new StackPanel();

    private readonly WrapPanel foot = new WrapPanel
    {
        ItemSpacing = 8.0,
        LineSpacing = 6.0,
        Margin = new Thickness(12.0, 4.0)
    };

    private readonly Image pic = new Image
    {
        MaxHeight = 150.0,
        Margin = new Thickness(12.0, 6.0),
        Stretch = Stretch.Uniform
    };

    private readonly TextBlock info = Ui.Text("", 13.0, C.Dim);

    private TextureImport s;

    private SpriteSheet sheet;

    private bool dirty;

    private bool more;

    private Asset asset;

    private static int show;

    private static int step;

    private byte[][] sizes;

    private int aw;

    private int ah;

    public TextureInspector(Main m, Asset a, string rel, InspectorPanel i)
    {
        main = m;
        this.rel = rel;
        insp = i;
        asset = a;
        Load();
        StackPanel stackPanel = new StackPanel();
        info.Margin = new Thickness(12.0, 0.0, 12.0, 4.0);
        info.TextWrapping = TextWrapping.Wrap;
        stackPanel.Children.Add(pic);
        WrapPanel see = new WrapPanel
        {
            Margin = new Thickness(8.0, 2.0),
            ItemSpacing = 4.0,
            LineSpacing = 4.0
        };
        (string, int)[] array = new (string, int)[5]
        {
            ("RGB", 0),
            ("R", 1),
            ("G", 2),
            ("B", 3),
            ("A", 4)
        };
        for (int j = 0; j < array.Length; j++)
        {
            (string, int) tuple = array[j];
            string n = tuple.Item1;
            int v;
            int num = (v = tuple.Item2);
            see.Children.Add(new Btn(null, n, () =>
            {
                show = v;
                foreach (Btn item in see.Children.OfType<Btn>())
                {
                    item.Selected = item.Command == n;
                }
                Paint();
            }, primary: false, danger: false, (num == 4) ? L.T("See-through part") : n)
            {
                Selected = (show == num),
                Padding = new Thickness(10.0, 4.0)
            });
        }
        see.Children.Add(new Btn("minus", null, () =>
        {
            step = Math.Max(0, step - 1);
            Paint();
        }, primary: false, danger: false, L.T("Bigger copy")));
        see.Children.Add(new Btn("plus", null, () =>
        {
            step++;
            Paint();
        }, primary: false, danger: false, L.T("Smaller copy")));
        stackPanel.Children.Add(see);
        stackPanel.Children.Add(info);
        stackPanel.Children.Add(foot);
        stackPanel.Children.Add(body);
        Content = stackPanel;
        Fill();
        step = 0;
        Paint();
    }

    private void Load()
    {
        JsonObject jsonObject = Project.Current.Info(rel);
        s = TextureImport.Of(jsonObject);
        sheet = new SpriteSheet();
        if (jsonObject?["sheet"] is JsonObject n)
        {
            Json.Read(n, sheet, (JsonNode _, Type _) => (Object)null);
        }
        dirty = false;
    }

    private unsafe void Paint()
    {
        if (!(this.asset is Texture2D texture2D))
        {
            try
            {
                pic.Source = Thumbs.Get(rel, 512);
            }
            catch (Exception)
            {
            }
            TextBlock textBlock = info;
            Asset asset = this.asset;
            string text;
            if (asset is Cubemap cubemap)
            {
                text = $"\u200eCube {cubemap.width} × {cubemap.width}";
            }
            else if (asset is Texture2DArray texture2DArray)
            {
                text = $"\u200e{texture2DArray.width} × {texture2DArray.height}, {texture2DArray.depth} " + L.T("layers");
            }
            else
            {
                text = ((!(asset is Texture3D texture3D)) ? "" : $"\u200e{texture3D.width} × {texture3D.height} × {texture3D.depth}");
            }
            textBlock.Text = text;
            return;
        }
        try
        {
            if (texture2D.isHdr)
            {
                pic.Source = Thumbs.Get(rel, 512);
                step = 0;
            }
            else
            {
                if (sizes == null)
                {
                    sizes = (texture2D.mipmaps ? TextureImport.Mips(texture2D.Raw, texture2D.width, texture2D.height, !s.Linear) : new byte[1][] { texture2D.Raw });
                }
                step = Math.Clamp(step, 0, sizes.Length - 1);
                int num = Math.Max(1, texture2D.width >> step);
                int num2 = Math.Max(1, texture2D.height >> step);
                aw = num;
                ah = num2;
                int num3 = 512;
                int num4 = Math.Max(1, (Math.Max(num, num2) + num3 - 1) / num3);
                int num5 = Math.Max(1, num / num4);
                int num6 = Math.Max(1, num2 / num4);
                byte[] array = sizes[step];
                byte[] array2 = new byte[num5 * num6 * 4];
                for (int i = 0; i < num6; i++)
                {
                    for (int j = 0; j < num5; j++)
                    {
                        int num7 = ((num2 - 1 - i * num4) * num + j * num4) * 4;
                        int num8 = (i * num5 + j) * 4;
                        if (show == 0)
                        {
                            array2[num8] = array[num7];
                            array2[num8 + 1] = array[num7 + 1];
                            array2[num8 + 2] = array[num7 + 2];
                            array2[num8 + 3] = array[num7 + 3];
                        }
                        else
                        {
                            array2[num8] = (array2[num8 + 1] = (array2[num8 + 2] = array[num7 + show - 1]));
                            array2[num8 + 3] = byte.MaxValue;
                        }
                    }
                }
                fixed (byte* data = array2)
                {
                    pic.Source = new Bitmap(PixelFormat.Rgba8888, AlphaFormat.Unpremul, (nint)data, new PixelSize(num5, num6), new Vector(96.0, 96.0), num5 * 4);
                }
                RenderOptions.SetBitmapInterpolationMode(pic, (num5 < 128) ? BitmapInterpolationMode.None : BitmapInterpolationMode.HighQuality);
            }
        }
        catch (Exception ex2) when (ex2 is IOException || ex2 is InvalidDataException || ex2 is ArgumentException)
        {
            info.Text = ex2.Message;
            return;
        }
        info.Text = $"\u200e{Math.Max(1, texture2D.width >> step)} × {Math.Max(1, texture2D.height >> step)}, " + (texture2D.isHdr ? "RGBA Half" : ((s.compression == TextureCompression.None) ? "RGBA 32 bit" : $"ASTC {Astc.Side(s.compression)}×{Astc.Side(s.compression)}")) + (s.Linear ? ", Linear" : ", sRGB") + ", " + mem(texture2D.GpuBytes) + ((step > 0) ? $", Mip {step}" : "");
        static string mem(long b)
        {
            if (b > 1048576)
            {
                return $"{(double)b / 1048576.0:0.#} MB";
            }
            return $"{(double)b / 1024.0:0.#} KB";
        }
    }

    private void Touch()
    {
        dirty = true;
        Fill();
    }

    private void Foot()
    {
        foot.Children.Clear();
        if (dirty)
        {
            foot.Children.Add(new Btn("check", L.T("Apply"), Apply, primary: true));
            foot.Children.Add(new Btn("undo-2", L.T("Undo change"), () =>
            {
                Load();
                Fill();
            }, primary: false, danger: false, null, C.Raised));
        }
    }

    private void Apply()
    {
        string text = Project.Current.Full(rel);
        JsonObject jsonObject = Project.Meta(text) ?? new JsonObject();
        JsonObject jsonObject2 = jsonObject;
        string text2;
        switch (s.textureType)
        {
        case TextureImporterType.NormalMap:
            text2 = "normal";
            break;
        case TextureImporterType.SingleChannel:
        case TextureImporterType.Data:
            text2 = "data";
            break;
        case TextureImporterType.Sprite:
            text2 = "sprite";
            break;
        default:
            text2 = "color";
            break;
        }
        jsonObject2["type"] = text2;
        jsonObject["filter"] = s.filterMode.ToString();
        jsonObject["wrap"] = ((s.wrapMode == TextureWrapChoice.PerAxis) ? "Repeat" : s.wrapMode.ToString());
        jsonObject["texture"] = Json.Block(s, (Object _) => (JsonNode)null);
        if (s.textureType == TextureImporterType.Sprite)
        {
            jsonObject["sheet"] = Json.Block(sheet, (Object _) => (JsonNode)null);
        }
        Project.Write(text + ".meta", jsonObject.ToJsonString());
        Assets.Forget(asset.guid);
        EditorState.SwapAssets();
        EditorState.SelectFile(rel);
    }

    private void Part(string title, params string[] names)
    {
        TextBlock textBlock = Ui.Text(L.T(title), 14.5, null, wrap: true, FontWeight.DemiBold);
        textBlock.Margin = new Thickness(12.0, 10.0, 12.0, 2.0);
        body.Children.Add(textBlock);
        Add(names);
    }

    private void Add(params string[] names)
    {
        foreach (string n in names)
        {
            body.Children.Add(insp.Rows(s, Touch, (string x) => x == n));
        }
    }

    private void Fill()
    {
        body.Children.Clear();
        Foot();
        TextureImporterType textureType = s.textureType;
        body.Children.Add(insp.Value(L.T("Texture Type"), typeof(TextureImporterType), () => s.textureType, (object v) =>
        {
            s.Kind((TextureImporterType)v);
        }, Touch));
        if (textureType == TextureImporterType.Default || textureType == TextureImporterType.Cookie)
        {
            Add("textureShape");
        }
        TextureShape textureShape = s.textureShape;
        if (textureShape == TextureShape.Texture2DArray || textureShape == TextureShape.Texture3D)
        {
            Add("columns", "rows");
        }
        switch (textureType)
        {
        case TextureImporterType.Default:
            Add("sRGB", "alphaSource");
            if (s.alphaSource != TextureAlphaSource.None)
            {
                Add("alphaIsTransparency");
            }
            break;
        case TextureImporterType.NormalMap:
            Add("createFromGrayscale");
            if (s.createFromGrayscale)
            {
                Add("bumpiness", "filtering");
            }
            Add("flipGreenChannel");
            break;
        case TextureImporterType.SingleChannel:
            Add("channel", "alphaSource");
            break;
        case TextureImporterType.Cookie:
            Add("alphaSource");
            break;
        case TextureImporterType.Sprite:
        {
            body.Children.Add(insp.Rows(sheet, Touch, (string n) => n == "mode" || n == "pixelsPerUnit"));
            WrapPanel wrapPanel = new WrapPanel
            {
                Margin = new Thickness(10.0, 8.0),
                ItemSpacing = 8.0,
                LineSpacing = 6.0
            };
            Asset asset = this.asset;
            Texture2D tx = asset as Texture2D;
            if ((object)tx != null && tx.sheet != null)
            {
                wrapPanel.Children.Add(new Btn("scissors", L.T("Sprite Editor"), () =>
                {
                    main.OpenSprites(rel);
                }, primary: true));
                wrapPanel.Children.Add(new Btn("plus", L.T("Add to scene"), () =>
                {
                    main.PlaceSprite(tx);
                }, primary: false, danger: false, null, C.Raised));
                if (tx.sprites.Count > 1)
                {
                    wrapPanel.Children.Add(new Btn("film", L.T("Make an animation"), () =>
                    {
                        main.AnimateSprites(tx);
                    }, primary: false, danger: false, null, C.Raised));
                }
                body.Children.Add(wrapPanel);
                TextBlock textBlock = Ui.Text(L.F("{0} sprites", tx.sprites.Count), 13.0, C.Dim);
                textBlock.Margin = new Thickness(12.0, 2.0);
                body.Children.Add(textBlock);
            }
            Add("sRGB", "alphaSource", "alphaIsTransparency");
            break;
        }
        }
        Btn item = new Btn(more ? "chevron-down" : "chevron-right", L.T("Advanced"), () =>
        {
            more = !more;
            Fill();
        })
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(4.0, 6.0, 4.0, 0.0)
        };
        body.Children.Add(item);
        if (more)
        {
            if (textureType != TextureImporterType.Sprite)
            {
                Add("nonPowerOfTwo");
            }
            Add("generateMipMaps");
            if (s.generateMipMaps)
            {
                Add("mipMapsPreserveCoverage");
                if (s.mipMapsPreserveCoverage)
                {
                    Add("alphaCutoff");
                }
                Add("fadeoutToGray");
                if (s.fadeoutToGray)
                {
                    Add("fadeStart", "fadeEnd");
                }
            }
            Add("swizzleR", "swizzleG", "swizzleB", "swizzleA");
        }
        Part("Edges", "wrapMode");
        if (s.wrapMode == TextureWrapChoice.PerAxis)
        {
            Add("wrapU", "wrapV");
        }
        Add("filterMode");
        if (s.filterMode != FilterMode.Point && s.generateMipMaps)
        {
            Add("anisoLevel");
        }
        Part("Size in the game");
        Btn b = null;
        b = new Btn("chevron-down", "\u200e" + s.maxSize, () =>
        {
            Ui.Menu(b, TextureImport.Sizes.Select((int z) => new MenuItem2("\u200e" + z, () =>
            {
                s.maxSize = z;
                Touch();
            }, null, s.maxSize == z)).ToArray(), L.T("Max Size"));
        }, primary: false, danger: false, back: C.Raised, tip: L.T("Max Size"));
        body.Children.Add(new Row(Ui.Text(L.T("Max Size"), 14.0, C.Dim), b, 120.0));
        Add("compression");
    }
}

internal sealed class Strip : Border
{
    private readonly Panel over;

    private Point from;

    private Point was;

    private bool down;

    private bool drag;

    private readonly TranslateTransform t = new TranslateTransform();

    private double fx;

    private double fy;

    public Action Moved;

    private string read;

    private string Key
    {
        get
        {
            if (!(over.Bounds.Width > over.Bounds.Height))
            {
                return "strip";
            }
            return "stripWide";
        }
    }

    public Avalonia.Rect Box => new Avalonia.Rect(t.X + Margin.Left, t.Y + Margin.Top, Bounds.Width, Bounds.Height);

    public Strip(Panel p)
    {
        over = p;
        RenderTransform = t;
        AddHandler(InputElement.PointerPressedEvent, (object? _, PointerPressedEventArgs e) =>
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                down = true;
                drag = false;
                from = e.GetPosition(over);
                was = new Point(t.X, t.Y);
            }
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(InputElement.PointerMovedEvent, (object? _, PointerEventArgs e) =>
        {
            if (down)
            {
                Point point = e.GetPosition(over) - from;
                if (!drag)
                {
                    if (Math.Abs(point.X) + Math.Abs(point.Y) < 16.0)
                    {
                        return;
                    }
                    drag = true;
                    e.Pointer.Capture(this);
                }
                To(was.X + point.X, was.Y + point.Y);
                e.Handled = true;
            }
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(InputElement.PointerReleasedEvent, (object? _, PointerReleasedEventArgs e) =>
        {
            bool flag = drag;
            End(keep: true);
            if (flag)
            {
                e.Handled = true;
            }
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        PointerCaptureLost += (object? _, PointerCaptureLostEventArgs _) =>
        {
            End(keep: true);
        };
        over.SizeChanged += (object? _, SizeChangedEventArgs _) =>
        {
            Place();
        };
        SizeChanged += (object? _, SizeChangedEventArgs _) =>
        {
            Place();
        };
        void End(bool keep)
        {
            if (drag & keep)
            {
                (double, double) tuple = Free();
                double item = tuple.Item1;
                double item2 = tuple.Item2;
                fx = ((item > 0.0) ? (t.X / item) : fx);
                fy = ((item2 > 0.0) ? (t.Y / item2) : fy);
                Prefs.Set(Key, FormattableString.Invariant($"{fx:0.###},{fy:0.###}"));
            }
            down = (drag = false);
        }
    }

    private (double, double) Free()
    {
        return (Math.Max(0.0, over.Bounds.Width - Bounds.Width - Margin.Left - Margin.Right), Math.Max(0.0, over.Bounds.Height - Bounds.Height - Margin.Top - Margin.Bottom));
    }

    private void To(double x, double y)
    {
        var (max, max2) = Free();
        t.X = Math.Clamp(x, 0.0, max);
        t.Y = Math.Clamp(y, 0.0, max2);
        Moved?.Invoke();
    }

    private void Place()
    {
        if (drag)
        {
            return;
        }
        if (read != Key)
        {
            read = Key;
            fx = (fy = 0.0);
            string[] array = Prefs.Get(Key)?.Split(',');
            if (array != null && array.Length == 2)
            {
                double.TryParse(array[0], CultureInfo.InvariantCulture, out fx);
                double.TryParse(array[1], CultureInfo.InvariantCulture, out fy);
            }
        }
        var (num, num2) = Free();
        To(fx * num, fy * num2);
    }
}

internal sealed class BonesTool(Main main, SpriteSkin skin) : ISceneTool
{
    private readonly long id = skin.gameObject.fileId;

    private readonly List<Vector2> at = new List<Vector2>();

    private int held = -1;

    public Action changed;

    private SpriteSkin K => EditorState.All().FirstOrDefault((GameObject g) => g.fileId == id)?.GetComponent<SpriteSkin>();

    public int Count => at.Count;

    public bool For(SpriteSkin s)
    {
        return (object)K == s;
    }

    private bool On(Ray r, out Vector2 l)
    {
        l = default;
        SpriteSkin k = K;
        if ((object)k == null || !new Plane(k.transform.forward, k.transform.position).Raycast(r, out var t))
        {
            return false;
        }
        l = k.transform.InverseTransformPoint(r.GetPoint(t));
        return true;
    }

    bool ISceneTool.Down(Ray r, float reach)
    {
        if (!On(r, out var q))
        {
            return false;
        }
        reach /= Mathf.Max(0.0001f, MathF.Abs(K.transform.lossyScale.x));
        held = at.FindIndex((Vector2 p) => (p - q).magnitude < reach);
        if (held < 0)
        {
            at.Add(q);
            held = at.Count - 1;
        }
        main.View.Redraw();
        changed?.Invoke();
        return true;
    }

    void ISceneTool.Move(Ray r)
    {
        if (held >= 0 && On(r, out var l))
        {
            at[held] = l;
            main.View.Redraw();
        }
    }

    void ISceneTool.Up(bool lost)
    {
        held = -1;
    }

    public void Undo()
    {
        if (at.Count > 0)
        {
            at.RemoveAt(at.Count - 1);
        }
        main.View.Redraw();
        changed?.Invoke();
    }

    public void Finish()
    {
        if (at.Count < 2 || (object)K == null)
        {
            Ui.Toast(L.T("Tap at least two joints on the picture"));
            return;
        }
        EditorState.Do(L.T("Create bones"), () =>
        {
            K.MakeBones(at);
        });
        main.View.Tool2 = null;
        EditorState.RaiseHierarchy();
    }

    void ISceneTool.Draw()
    {
        SpriteSkin k = K;
        if ((object)k == null)
        {
            main.View.Tool2 = null;
            return;
        }
        Gizmos.onTop = true;
        for (int i = 0; i < at.Count; i++)
        {
            Vector3 vector = k.transform.TransformPoint(at[i]);
            float num = main.View.Unit(vector);
            Gizmos.color = new Color(1f, 0.85f, 0.25f);
            Gizmos.DrawCircle(vector, k.transform.forward, num * 8f, 20);
            if (i + 1 < at.Count)
            {
                Bone(vector, k.transform.TransformPoint(at[i + 1]), k.transform.forward);
            }
        }
        Gizmos.onTop = false;
    }

    public static void Bone(Vector3 a, Vector3 b, Vector3 f)
    {
        Vector3 vector = b - a;
        Vector3 vector2 = Vector3.Cross(f, vector) * 0.12f;
        Vector3 vector3 = a + vector * 0.2f;
        Gizmos.DrawLine(a, vector3 + vector2);
        Gizmos.DrawLine(vector3 + vector2, b);
        Gizmos.DrawLine(b, vector3 - vector2);
        Gizmos.DrawLine(vector3 - vector2, a);
    }
}

internal sealed class BodyPic : Control
{
    private readonly Func<int> part;

    private readonly Func<string, (bool has, bool need, bool bad)> state;

    private readonly Func<string> now;

    private readonly Action<string> pick;

    private static readonly (string, double, double)[] body = Both(new (string, double, double)[4]
    {
        ("Hips", 100.0, 150.0),
        ("Spine", 100.0, 128.0),
        ("Chest", 100.0, 106.0),
        ("UpperChest", 100.0, 84.0)
    }, new (string, double, double)[8]
    {
        ("Shoulder", 118.0, 74.0),
        ("UpperArm", 137.0, 80.0),
        ("LowerArm", 156.0, 122.0),
        ("Hand", 173.0, 162.0),
        ("UpperLeg", 115.0, 164.0),
        ("LowerLeg", 119.0, 216.0),
        ("Foot", 122.0, 266.0),
        ("Toes", 129.0, 282.0)
    });

    private static readonly (string, double, double)[] head = new (string, double, double)[5]
    {
        ("Neck", 100.0, 262.0),
        ("Head", 100.0, 88.0),
        ("LeftEye", 126.0, 132.0),
        ("RightEye", 74.0, 132.0),
        ("Jaw", 100.0, 206.0)
    };

    private static readonly (string f, double x0, double y0, double x1, double y1)[] fingers = new (string, double, double, double, double)[5]
    {
        ("Thumb", 62.0, 196.0, 18.0, 132.0),
        ("Index", 72.0, 136.0, 58.0, 30.0),
        ("Middle", 98.0, 130.0, 96.0, 14.0),
        ("Ring", 122.0, 134.0, 132.0, 28.0),
        ("Little", 142.0, 146.0, 166.0, 58.0)
    };

    private double K => Math.Min(Bounds.Width / 200.0, Bounds.Height / 300.0);

    private Point O => new Point((Bounds.Width - 200.0 * K) / 2.0, (Bounds.Height - 300.0 * K) / 2.0);

    public BodyPic(Func<int> part, Func<string, (bool, bool, bool)> state, Func<string> now, Action<string> pick)
    {
        this.part = part;
        this.state = state;
        this.now = now;
        this.pick = pick;
        FlowDirection = FlowDirection.LeftToRight;
        Height = 330.0 * Math.Min(1.15, S.Scale);
        ClipToBounds = true;
        Cursor = new Avalonia.Input.Cursor(StandardCursorType.Hand);
    }

    private static (string, double, double)[] Both((string, double, double)[] mid, (string n, double x, double y)[] side)
    {
        return mid.Concat(side.SelectMany(((string n, double x, double y) s) => new (string, double, double)[2]
        {
            ("Left" + s.n, s.x, s.y),
            ("Right" + s.n, 200.0 - s.x, s.y)
        })).ToArray();
    }

    private static (string, double, double)[] Hand(bool left)
    {
        return fingers.SelectMany(((string f, double x0, double y0, double x1, double y1) f) => new (string, double)[3]
        {
            ("Proximal", 0.0),
            ("Intermediate", 0.42),
            ("Distal", 0.76)
        }.Select(((string, double) p) =>
        {
            double num = f.x0 + (f.x1 - f.x0) * p.Item2;
            double item = f.y0 + (f.y1 - f.y0) * p.Item2;
            return ((left ? "Left" : "Right") + f.f + p.Item1, left ? num : (200.0 - num), y: item);
        })).ToArray();
    }

    public static IEnumerable<string> Slots(int part)
    {
        return from m in Marks(part)
            select m.Item1;
    }

    private static (string, double, double)[] Marks(int p)
    {
        return p switch
        {
            0 => body, 
            1 => head, 
            2 => Hand(left: true), 
            _ => Hand(left: false), 
        };
    }

    public static int PartOf(string s)
    {
        bool flag;
        switch (s)
        {
        case "Neck":
        case "Head":
        case "LeftEye":
        case "RightEye":
        case "Jaw":
            flag = true;
            break;
        default:
            flag = false;
            break;
        }
        if (!flag)
        {
            if (!fingers.Any(((string f, double x0, double y0, double x1, double y1) f) => s.Contains(f.f)))
            {
                return 0;
            }
            if (!s.StartsWith("Left"))
            {
                return 3;
            }
            return 2;
        }
        return 1;
    }

    public override void Render(DrawingContext c)
    {
        c.DrawRectangle(C.Field, null, new RoundedRect(new Avalonia.Rect(Bounds.Size), 10.0));
        double k = K;
        Point o = O;
        using (c.PushTransform(Matrix.CreateScale(k, k) * Matrix.CreateTranslation(o.X, o.Y)))
        {
            int num = part();
            IBrush skin = C.Hex("#3A424D");
            switch (num)
            {
            case 0:
            {
                c.DrawEllipse(skin, null, new Point(100.0, 34.0), 18.0, 23.0);
                Line(15.0, new double[4] { 100.0, 50.0, 100.0, 66.0 });
                Shape("M 66 70 Q 100 60 134 70 Q 131 108 125 128 Q 124 146 130 164 L 70 164 Q 76 146 75 128 Q 69 108 66 70 Z");
                double[] array2 = new double[2] { 1.0, -1.0 };
                foreach (double s in array2)
                {
                    Line(20.0, new double[4]
                    {
                        X2(135.0),
                        80.0,
                        X2(156.0),
                        122.0
                    });
                    Line(15.0, new double[4]
                    {
                        X2(156.0),
                        122.0,
                        X2(172.0),
                        160.0
                    });
                    c.DrawEllipse(skin, null, new Point(X2(176.0), 170.0), 9.0, 12.0);
                    Line(27.0, new double[4]
                    {
                        X2(115.0),
                        164.0,
                        X2(119.0),
                        216.0
                    });
                    Line(19.0, new double[4]
                    {
                        X2(119.0),
                        216.0,
                        X2(122.0),
                        262.0
                    });
                    Line(14.0, new double[4]
                    {
                        X2(122.0),
                        270.0,
                        X2(131.0),
                        283.0
                    });
                    double X2(double num3)
                    {
                        return 100.0 + (num3 - 100.0) * s;
                    }
                }
                break;
            }
            case 1:
            {
                Line(56.0, new double[4] { 100.0, 200.0, 100.0, 278.0 });
                c.DrawEllipse(skin, null, new Point(100.0, 118.0), 66.0, 84.0);
                Shape("M 42 140 Q 50 206 84 226 Q 100 232 116 226 Q 150 206 158 140 Z");
                double[] array2 = new double[2] { 74.0, 126.0 };
                foreach (double x in array2)
                {
                    c.DrawEllipse(C.Field, null, new Point(x, 132.0), 17.0, 10.0);
                }
                c.DrawLine(new Pen(C.Field, 3.0, null, PenLineCap.Round), new Point(82.0, 184.0), new Point(118.0, 184.0));
                break;
            }
            default:
            {
                bool l = num == 2;
                double X(double x) => l ? x : 200.0 - x;
                Shape(l ? "M 60 140 Q 104 118 152 146 Q 156 200 138 234 L 76 234 Q 56 200 60 140 Z" : "M 140 140 Q 96 118 48 146 Q 44 200 62 234 L 124 234 Q 144 200 140 140 Z");
                Line(50.0, new double[2]);
                Line(44.0, new double[4]
                {
                    X(107.0),
                    236.0,
                    X(107.0),
                    290.0
                });
                (string, double, double, double, double)[] array = fingers;
                for (int i = 0; i < array.Length; i++)
                {
                    (string, double, double, double, double) tuple = array[i];
                    Line((tuple.Item1 == "Thumb") ? 24 : 21, new double[4]
                    {
                        X(tuple.Item2),
                        tuple.Item3,
                        X(tuple.Item4),
                        tuple.Item5
                    });
                }
                break;
            }
            }
            (string, double, double)[] array3 = Marks(num);
            for (int i = 0; i < array3.Length; i++)
            {
                (string, double, double) tuple2 = array3[i];
                string item = tuple2.Item1;
                double item2 = tuple2.Item2;
                double item3 = tuple2.Item3;
                (bool, bool, bool) tuple3 = state(item);
                bool item4 = tuple3.Item1;
                bool item5 = tuple3.Item2;
                bool item6 = tuple3.Item3;
                bool flag = now() == item;
                IBrush brush;
                if (item6)
                {
                    brush = C.X;
                }
                else
                {
                    brush = (item4 ? C.Hex("#4FCB6B") : C.Dim);
                }
                Point center = new Point(item2, item3);
                double num2 = ((num == 0) ? 6.4 : 8.0);
                if (flag)
                {
                    c.DrawEllipse(C.Accent, null, center, num2 + 4.0, num2 + 4.0);
                }
                c.DrawEllipse(C.Field, new Pen(brush, 1.8, item5 ? null : new DashStyle(new double[2] { 1.6, 1.5 }, 0.0)), center, num2, num2);
                if (item4 | item6)
                {
                    c.DrawEllipse(brush, null, center, num2 * 0.55, num2 * 0.55);
                }
            }
            Pen L(double w)
            {
                return new Pen(skin, w, null, PenLineCap.Round, PenLineJoin.Round);
            }
            void Line(double w, params double[] q)
            {
                for (int j = 0; j + 3 < q.Length; j += 2)
                {
                    c.DrawLine(L(w), new Point(q[j], q[j + 1]), new Point(q[j + 2], q[j + 3]));
                }
            }
            void Shape(string s2)
            {
                c.DrawGeometry(skin, null, Geometry.Parse(s2));
            }
        }
        if (part() < 2)
        {
            T(L.T("Right"), 12.0, 10.0);
            T(L.T("Left"), -12.0, 10.0);
        }
        else
        {
            T(L.T((part() == 2) ? "Left hand" : "Right hand"), 12.0, 10.0);
        }
        void T(string textToFormat, double num3, double y)
        {
            FormattedText formattedText = new FormattedText(textToFormat, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(C.Font), S.Pt(12.5), C.Dim);
            c.DrawText(formattedText, new Point((num3 < 0.0) ? (Bounds.Width + num3 - formattedText.Width) : num3, y));
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        Point position = e.GetPosition(this);
        double k = K;
        double num = 22.0 / k;
        Point o = O;
        string text = null;
        (string, double, double)[] array = Marks(part());
        for (int i = 0; i < array.Length; i++)
        {
            (string, double, double) tuple = array[i];
            string item = tuple.Item1;
            double item2 = tuple.Item2;
            double item3 = tuple.Item3;
            double num2 = (position.X - o.X) / k - item2;
            double num3 = (position.Y - o.Y) / k - item3;
            double num4 = Math.Sqrt(num2 * num2 + num3 * num3);
            if (num4 < num)
            {
                num = num4;
                text = item;
            }
        }
        if (text != null)
        {
            pick(text);
            InvalidateVisual();
        }
    }
}

internal sealed class AvatarPanel : UserControl, IShaper, ISceneTool
{
    private readonly Main main;

    private readonly ModelAsset asset;

    private readonly string rel;

    private readonly InspectorPanel insp;

    private readonly Action<ModelSettings> done;

    private ModelSettings s;

    private string was;

    private readonly GameObject dummy;

    private readonly Dictionary<string, Transform> at = new Dictionary<string, Transform>();

    private readonly HashSet<string> joints = new HashSet<string>();

    private Avatar av;

    private Dictionary<string, string> faults = new Dictionary<string, string>();

    private static int tab;

    private static int part;

    private string slot = "Hips";

    private string bone;

    private bool take;

    private readonly StackPanel body = new StackPanel();

    private readonly StackPanel p = new StackPanel();

    private readonly WrapPanel foot = new WrapPanel
    {
        ItemSpacing = 8.0,
        LineSpacing = 6.0,
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly float[] look = new float[HumanTrait.MuscleCount];

    private readonly float[] groups = new float[7];

    private readonly Border here = new Border();

    private ScrollViewer scroll;

    private readonly Tool toolWas;

    private static readonly (string name, string tip, Func<string, float, float?> f)[] whole = new (string, string, Func<string, float, float?>)[7]
    {
        ("Open Close", "", (string n, float v) => ((!n.EndsWith("Front-Back") || n.Contains("Arm") || n.Contains("Shoulder") || n.Contains("Leg")) && !n.EndsWith("Nod Down-Up") && !n.Contains("Forearm Stretch") && !n.Contains("Lower Leg Stretch")) ? ((!n.Contains("Upper Leg Front-Back") && !n.Contains("Arm Down-Up")) ? ((float?)null) : new float?(v)) : new float?(v)),
        ("Left Right", "", (string n, float v) =>
        {
            bool flag;
            switch (n)
            {
            case "Spine Left-Right":
            case "Chest Left-Right":
            case "UpperChest Left-Right":
            case "Neck Tilt Left-Right":
            case "Head Tilt Left-Right":
                flag = true;
                break;
            default:
                flag = false;
                break;
            }
            return (!flag) ? ((float?)null) : new float?(v);
        }),
        ("Roll Left Right", "", (string n, float v) => (!n.Contains("Twist Left-Right") && !n.Contains("Turn Left-Right")) ? ((float?)null) : new float?(v)),
        ("In Out", "", (string n, float v) => ((!n.EndsWith("In-Out") || n.Contains("Twist") || n.Contains("Eye")) && !n.EndsWith("Arm Front-Back") && !n.EndsWith("Shoulder Front-Back")) ? ((float?)null) : new float?(v)),
        ("Roll In Out", "", (string n, float v) => (!n.EndsWith("Twist In-Out")) ? ((float?)null) : new float?(v)),
        ("Finger Open Close", "", (string n, float v) => (!n.EndsWith("Stretched")) ? ((float?)null) : new float?(v)),
        ("Finger In Out", "", (string n, float v) => (!n.EndsWith("Spread")) ? ((float?)null) : new float?(v))
    };

    private readonly HashSet<string> open = new HashSet<string>();

    private Quaternion start;

    private Quaternion held;

    private bool Dirty => Text(s) != was;

    private HumanSettings H => s.humanSettings;

    private Dictionary<string, string> Map => (from x in s.human
        group x by x.human).ToDictionary((IGrouping<string, BonePick> g) => g.Key, (IGrouping<string, BonePick> g) => g.Last().bone);

    bool IShaper.Boxing => false;

    public AvatarPanel(Main m, ModelAsset a, string rel, ModelSettings set, InspectorPanel i, Action<ModelSettings> done)
    {
        main = m;
        asset = a;
        this.rel = rel;
        insp = i;
        this.done = done;
        toolWas = m.View.Tool;
        s = Copy(set);
        if (s.human.Count == 0 && a.avatar != null)
        {
            foreach (var (human, text3) in a.avatar.human)
            {
                s.human.Add(new BonePick
                {
                    human = human,
                    bone = text3
                });
            }
        }
        was = Text(s);
        dummy = SceneFile.Dummy(a.Root);
        Go(dummy.transform, "");
        SkinnedMeshRenderer[] componentsInChildren = dummy.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
        for (int j = 0; j < componentsInChildren.Length; j++)
        {
            Transform[] array = componentsInChildren[j].bones ?? Array.Empty<Transform>();
            foreach (Transform b in array)
            {
                if ((object)b != null)
                {
                    string text4 = at.FirstOrDefault((KeyValuePair<string, Transform> x) => (object)x.Value == b).Key;
                    while (!string.IsNullOrEmpty(text4))
                    {
                        joints.Add(text4);
                        text4 = (text4.Contains('/') ? text4.Substring(0, text4.LastIndexOf('/')) : null);
                    }
                }
            }
        }
        if (joints.Count == 0)
        {
            foreach (string key in at.Keys)
            {
                joints.Add(key);
            }
        }
        Avalonia.Controls.Grid grid = new Avalonia.Controls.Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            Margin = new Thickness(12.0, 4.0, 6.0, 0.0)
        };
        grid.Children.Add(Ui.Text(Path.GetFileNameWithoutExtension(rel), 16.0, null, wrap: false, FontWeight.DemiBold));
        Avalonia.Controls.Grid.SetColumn(foot, 1);
        grid.Children.Add(foot);
        p.Children.Add(grid);
        WrapPanel tabs = new WrapPanel
        {
            Margin = new Thickness(8.0, 4.0),
            ItemSpacing = 4.0,
            LineSpacing = 4.0
        };
        (string, string, int)[] array2 = new (string, string, int)[2]
        {
            ("Mapping", "person-standing", 0),
            ("Muscles & Settings", "sliders-horizontal", 1)
        };
        for (int j = 0; j < array2.Length; j++)
        {
            (string, string, int) tuple = array2[j];
            string t = tuple.Item1;
            string item = tuple.Item2;
            int n;
            int num = (n = tuple.Item3);
            tabs.Children.Add(new Btn(item, L.T(t), () =>
            {
                tab = n;
                foreach (Btn item2 in tabs.Children.OfType<Btn>())
                {
                    item2.Selected = item2.Command == L.T(t);
                }
                Fill();
            })
            {
                Selected = (tab == num),
                Padding = new Thickness(12.0, 4.0)
            });
        }
        p.Children.Add(tabs);
        p.Children.Add(body);
        Content = p;
        Rebuild();
        Fill();
        void Go(Transform transform, string q)
        {
            foreach (Transform item3 in transform)
            {
                string text5 = ((q == "") ? item3.name : (q + "/" + item3.name));
                at.TryAdd(text5, item3);
                Go(item3, text5);
            }
        }
    }

    public void Begin()
    {
        Main main = this.main;
        main.View.Look(null);
        main.View.Look(new SceneView.Show_
        {
            root = dummy,
            name = rel + "#avatar",
            edit = true
        });
        main.View.Tool2 = this;
        main.View.Tool = Tool.Rotate;
        main.Refresh();
    }

    private static ModelSettings Copy(ModelSettings s)
    {
        ModelSettings modelSettings = new ModelSettings();
        Json.Fill(modelSettings, Json.Block(s, SceneFile.AssetRef), (JsonNode j, Type t) => Assets.Get((string?)j["guid"], t));
        return modelSettings;
    }

    private static string Text(ModelSettings s)
    {
        return Json.Block(s, SceneFile.AssetRef).ToJsonString();
    }

    public void Close()
    {
        if (main.View.Tool2 == this)
        {
            main.View.Tool2 = null;
        }
        main.View.Tool = toolWas;
        if (main.View.Preview?.root == dummy)
        {
            main.View.Look(null);
        }
        main.Refresh();
    }

    private string Get(string k)
    {
        return s.human.Find((BonePick b) => b.human == k)?.bone;
    }

    private void Set(string k, string v)
    {
        s.human.RemoveAll((BonePick b) => b.human == k);
        if (!string.IsNullOrEmpty(v))
        {
            s.human.Add(new BonePick
            {
                human = k,
                bone = v
            });
        }
    }

    private void Rebuild()
    {
        av = asset.avatar?.With(Map, H);
        if (!(av == null))
        {
            faults = av.Faults();
            Show();
        }
    }

    private void Show()
    {
        if (av == null)
        {
            return;
        }
        if (av.isHuman && tab == 1)
        {
            HumanRig rig = av.Rig();
            rig.Pose((int r) => (r != 0) ? av.Axes.From(r, look) : Quaternion.identity, rig_Hips(rig), move: true);
            for (int num = 0; num < av.bones.Count; num++)
            {
                if (at.TryGetValue(av.bones[num].path, out var value))
                {
                    value.localRotation = rig.lr[num];
                    value.localPosition = rig.lp[num];
                }
            }
        }
        else
        {
            Quaternion[] array = (av.isHuman ? av.RestTurns() : null);
            for (int num2 = 0; num2 < av.bones.Count; num2++)
            {
                if (at.TryGetValue(av.bones[num2].path, out var value2))
                {
                    value2.localPosition = av.bones[num2].p;
                    value2.localRotation = ((array != null) ? array[num2] : av.bones[num2].r);
                }
            }
            if (!av.isHuman)
            {
                foreach (PosePick item in H.pose)
                {
                    if (at.TryGetValue(item.bone, out var value3))
                    {
                        value3.localRotation = item.rotation;
                    }
                }
            }
        }
        main.View.Redraw();
    }

    private static Vector3 rig_Hips(HumanRig r)
    {
        r.Reset();
        r.Solve();
        r.Normalise();
        return r.hips;
    }

    private (float lo, float hi) Range(int i)
    {
        MuscleLimit muscleLimit = H.Limit(HumanTrait.all[i].name);
        if (muscleLimit == null)
        {
            return (lo: HumanTrait.all[i].min, hi: HumanTrait.all[i].max);
        }
        return (lo: muscleLimit.min, hi: muscleLimit.max);
    }

    private void Head(string t)
    {
        TextBlock textBlock = Ui.Text(L.T(t), 15.0, null, wrap: true, FontWeight.DemiBold);
        textBlock.Margin = new Thickness(12.0, 12.0, 12.0, 4.0);
        body.Children.Add(textBlock);
    }

    private void Say(string t, IBrush b = null)
    {
        TextBlock textBlock = Ui.Text(t, 13.5, b ?? C.Dim);
        textBlock.Margin = new Thickness(12.0, 4.0);
        body.Children.Add(textBlock);
    }

    private void Foot()
    {
        foot.Children.Clear();
        bool dirty = Dirty;
        foot.Children.Add(new Btn("undo-2", null, () =>
        {
            s = Json.Read(JsonNode.Parse(was), new ModelSettings(), (JsonNode j, Type t) => Assets.Get((string?)j["guid"], t));
            Rebuild();
            Fill();
        }, primary: false, danger: false, back: C.Raised, tip: L.T("Revert"))
        {
            Off = !dirty
        });
        foot.Children.Add(new Btn("check", null, Apply, dirty, danger: false, back: dirty ? null : C.Raised, tip: L.T("Apply"))
        {
            Off = !dirty
        });
        foot.Children.Add(new Btn(null, L.T("Done"), async () =>
        {
            if (Dirty)
            {
                bool? flag = await Ui.Choose(L.T("Avatar"), L.T("Keep the changes?"), L.T("Apply"), L.T("Leave them out"));
                if (flag.HasValue)
                {
                    if (flag == true)
                    {
                        was = Text(s);
                    }
                    else
                    {
                        s = Json.Read(JsonNode.Parse(was), new ModelSettings(), (JsonNode j, Type t) => Assets.Get((string?)j["guid"], t));
                    }
                    Finish(flag == true);
                }
            }
            else
            {
                Finish(save: false);
            }
        }, primary: false, danger: false, null, C.Raised));
    }

    private async void Apply()
    {
        was = Text(s);
        await Project.Current.ReimportAsync(rel, Copy(s));
        Foot();
        Ui.Toast(L.T("Applied"));
    }

    private async void Finish(bool save)
    {
        Close();
        insp.Hold = null;
        if (save)
        {
            await Project.Current.ReimportAsync(rel, Copy(s));
        }
        done(s);
        EditorState.SelectFile(rel);
    }

    private void Fill()
    {
        body.Children.Clear();
        Foot();
        if (av == null)
        {
            Say(L.T("This model has no bones."), C.Warn);
            return;
        }
        if (tab == 0)
        {
            Mapping();
        }
        else
        {
            Muscles();
        }
        Show();
    }

    private void Mapping()
    {
        if (av.isHuman)
        {
            Say(L.T("Every needed bone is in place."), C.Accent);
        }
        else
        {
            Say((faults.Count > 0) ? string.Join("\n", from f in faults.Take(6)
                select L.T(InspectorPanel.Nice(f.Key)) + ": " + Fault(f.Value)) : (av.problem ?? ""), C.X);
        }
        WrapPanel wrapPanel = new WrapPanel
        {
            Margin = new Thickness(8.0, 4.0),
            ItemSpacing = 4.0,
            LineSpacing = 4.0
        };
        string[] array = new string[4] { "Body", "Head", "Left hand", "Right hand" };
        for (int num = 0; num < 4; num++)
        {
            int k = num;
            wrapPanel.Children.Add(new Btn(null, L.T(array[num]), () =>
            {
                part = k;
                slot = BodyPic.Slots(k).First();
                Fill();
                Seek(row: false);
            }, primary: false, danger: false, null, C.Raised)
            {
                Selected = (part == num)
            });
        }
        body.Children.Add(wrapPanel);
        BodyPic bodyPic = null;
        bodyPic = new BodyPic(() => part, (string n) => (Get(n) != null, Avatar.Needed.Any((HumanBodyBones x) => x.ToString() == n), faults.ContainsKey(n)), () => slot, (string n) =>
        {
            slot = n;
            bone = Get(n);
            Fill();
            Seek(row: true);
        })
        {
            Margin = new Thickness(12.0, 4.0)
        };
        body.Children.Add(bodyPic);
        WrapPanel wrapPanel2 = new WrapPanel
        {
            Margin = new Thickness(8.0, 4.0),
            ItemSpacing = 6.0,
            LineSpacing = 6.0
        };
        Btn mb = null;
        Btn pb = null;
        mb = new Btn("chevron-down", L.T("Mapping"), () =>
        {
            Ui.Menu(mb, new MenuItem2[4]
            {
                new MenuItem2(L.T("Clear"), () =>
                {
                    s.human.Clear();
                    Changed();
                }, "x"),
                new MenuItem2(L.T("Automap"), () =>
                {
                    s.human.Clear();
                    foreach (var (human, text3) in asset.avatar.With(null, new HumanSettings()).human)
                    {
                        s.human.Add(new BonePick
                        {
                            human = human,
                            bone = text3
                        });
                    }
                    Changed();
                }, "wand-sparkles"),
                new MenuItem2(L.T("Load"), Load, "folder-open"),
                new MenuItem2(L.T("Save"), Save, "save")
            }, L.T("Mapping"));
        }, primary: false, danger: false, null, C.Raised);
        pb = new Btn("chevron-down", L.T("Pose"), () =>
        {
            Ui.Menu(pb, new MenuItem2[3]
            {
                new MenuItem2(L.T("Reset"), () =>
                {
                    H.pose.Clear();
                    foreach (Avatar.Bone bone in av.bones)
                    {
                        H.pose.Add(new PosePick
                        {
                            bone = bone.path,
                            rotation = bone.r
                        });
                    }
                    Changed();
                }, "rotate-ccw"),
                new MenuItem2(L.T("Sample Bind-Pose"), Bind, "accessibility"),
                new MenuItem2(L.T("Enforce T-Pose"), () =>
                {
                    H.pose.Clear();
                    Changed();
                }, "person-standing")
            }, L.T("Pose"));
        }, primary: false, danger: false, null, C.Raised);
        wrapPanel2.Children.Add(mb);
        wrapPanel2.Children.Add(pb);
        wrapPanel2.Children.Add(new Btn("crosshair", L.T("Take from the scene"), () =>
        {
            take = !take;
            Fill();
            if (take)
            {
                Ui.Toast(L.F("Tap the bone for {0} in the scene", L.T(InspectorPanel.Nice(slot))));
            }
        }, primary: false, danger: false, null, C.Raised)
        {
            Selected = take
        });
        body.Children.Add(wrapPanel2);
        (string, string[])[] array2 = part switch
        {
            0 => new (string, string[])[5]
            {
                ("Body", new string[4] { "Hips", "Spine", "Chest", "UpperChest" }),
                ("Left Arm", new string[4] { "LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand" }),
                ("Right Arm", new string[4] { "RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand" }),
                ("Left Leg", new string[4] { "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes" }),
                ("Right Leg", new string[4] { "RightUpperLeg", "RightLowerLeg", "RightFoot", "RightToes" })
            }, 
            1 => new (string, string[])[1] { ("Head", new string[5] { "Neck", "Head", "LeftEye", "RightEye", "Jaw" }) }, 
            _ => new string[5] { "Thumb", "Index", "Middle", "Ring", "Little" }.Select((string f) => (f: f, new string[3] { "Proximal", "Intermediate", "Distal" }.Select((string x) => ((part == 2) ? "Left" : "Right") + f + x).ToArray())).ToArray(), 
        };
        for (int num2 = 0; num2 < array2.Length; num2++)
        {
            var (t, array3) = array2[num2];
            Head(t);
            string[] array4 = array3;
            foreach (string k2 in array4)
            {
                Slot(k2);
            }
        }
        Say(L.T("A full ring is needed, a dotted one is optional."));
        if (bone != null)
        {
            Bone();
        }
    }

    private string Fault(string f)
    {
        if (!f.StartsWith("has to be below "))
        {
            return L.T(f);
        }
        return L.F("has to be below {0}", L.T(InspectorPanel.Nice(f.Substring(16))));
    }

    private void Slot(string k)
    {
        bool need = Avatar.Needed.Any((HumanBodyBones x) => x.ToString() == k);
        bool flag = faults.ContainsKey(k);
        bool flag2 = slot == k;
        string v = Get(k);
        string text = ((v == null) ? L.T("None") : v.Substring(v.LastIndexOf('/') + 1));
        Btn btn = new Btn(null, L.T(InspectorPanel.Nice(k)), () =>
        {
            slot = k;
            bone = v;
            Fill();
        })
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Selected = flag2
        };
        Btn btn2 = new Btn("chevron-down", text, () =>
        {
            slot = k;
            Choose(k);
        }, primary: false, danger: false, back: C.Raised, tip: L.T(InspectorPanel.Nice(k)));
        if (flag)
        {
            btn2.Label.Foreground = C.X;
        }
        Avalonia.Controls.Grid grid = new Avalonia.Controls.Grid
        {
            ColumnDefinitions = new ColumnDefinitions("26,*"),
            Children = { (Control)new Dot(v != null, need, flag)
            {
                VerticalAlignment = VerticalAlignment.Center
            } }
        };
        Avalonia.Controls.Grid.SetColumn(btn, 1);
        grid.Children.Add(btn);
        Row row = new Row(grid, btn2, 170.0);
        if (flag2)
        {
            here.Tag = row;
        }
        body.Children.Add(row);
    }

    private void Choose(string k)
    {
        List<(string, string, string, Action)> list = new List<(string, string, string, Action)> { (L.T("None"), "", "x", () =>
        {
            Set(k, null);
            Changed();
        }) };
        foreach (string q in at.Keys)
        {
            int val = q.Count((char c) => c == '/');
            string text = q.Substring(q.LastIndexOf('/') + 1);
            string item = new string(' ', Math.Min(val, Ui.Narrow ? 6 : 14)) + (text.Contains(':') ? text.Substring(text.LastIndexOf(':') + 1) : text);
            BonePick bonePick = s.human.Find((BonePick x) => x.bone == q);
            list.Add((item, (bonePick != null) ? L.T(InspectorPanel.Nice(bonePick.human)) : "", joints.Contains(q) ? "bone" : "box", () =>
            {
                Set(k, q);
                bone = q;
                Changed();
            }));
        }
        Picker.List(L.T(InspectorPanel.Nice(k)), list);
    }

    private void Bone()
    {
        Head("Turn of the chosen bone");
        if (!at.TryGetValue(bone, out var t))
        {
            return;
        }
        Say(bone.Substring(bone.LastIndexOf('/') + 1));
        VecPanel vecPanel = new VecPanel();
        for (int i = 0; i < 3; i++)
        {
            int c = i;
            vecPanel.Children.Add(new NumBox("XYZ"[i].ToString(), i switch
            {
                1 => C.Y, 
                0 => C.X, 
                _ => C.Z, 
            }, () => Math.Round(t.localEulerAngles[c], 2), (double v) =>
            {
                Vector3 localEulerAngles = t.localEulerAngles;
                localEulerAngles[c] = (float)v;
                t.localEulerAngles = localEulerAngles;
                main.View.Redraw();
            }, () =>
            {
            }, Keep)
            {
                Title = "XYZ"[i].ToString()
            });
        }
        body.Children.Add(new Row(Ui.Text(L.T("Rotation"), 14.0, C.Dim), vecPanel, 230.0));
        Say(L.T("Turn the rings in the scene, or type the numbers. The arms should point straight to the sides."));
    }

    private void Changed()
    {
        Rebuild();
        Fill();
    }

    private void Keep()
    {
        H.pose.Clear();
        foreach (Avatar.Bone bone in av.bones)
        {
            if (at.TryGetValue(bone.path, out var value))
            {
                H.pose.Add(new PosePick
                {
                    bone = bone.path,
                    rotation = value.localRotation
                });
            }
        }
        av = asset.avatar.With(Map, H);
        faults = av.Faults();
        Foot();
    }

    private void Bind()
    {
        H.pose.Clear();
        Dictionary<Transform, Matrix4x4> dictionary = new Dictionary<Transform, Matrix4x4>(ReferenceEqualityComparer.Instance);
        SkinnedMeshRenderer[] componentsInChildren = dummy.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
        foreach (SkinnedMeshRenderer skinnedMeshRenderer in componentsInChildren)
        {
            Matrix4x4[] array = skinnedMeshRenderer.sharedMesh?.rawBindposes;
            if (array == null)
            {
                continue;
            }
            Transform[] bones = skinnedMeshRenderer.bones;
            if (bones == null)
            {
                continue;
            }
            for (int j = 0; j < bones.Length && j < array.Length; j++)
            {
                if ((object)bones[j] != null)
                {
                    dictionary.TryAdd(bones[j], array[j].inverse);
                }
            }
        }
        foreach (Avatar.Bone bone in av.bones)
        {
            if (!at.TryGetValue(bone.path, out var value))
            {
                continue;
            }
            Quaternion rotation = bone.r;
            if (dictionary.TryGetValue(value, out var value2))
            {
                Transform parent = value.parent;
                if ((object)parent != null && dictionary.TryGetValue(parent, out var value3))
                {
                    rotation = (value3.inverse * value2).rotation;
                }
            }
            H.pose.Add(new PosePick
            {
                bone = bone.path,
                rotation = rotation
            });
        }
        Changed();
        Ui.Toast(L.T("The pose is taken from the skin"));
    }

    private async void Save()
    {
        _ = 3;
        try
        {
            IStorageFile storageFile = await TopLevel.GetTopLevel(this).StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                SuggestedFileName = Path.GetFileNameWithoutExtension(rel) + ".ht",
                DefaultExtension = "ht"
            });
            if (storageFile == null)
            {
                return;
            }
            StringBuilder b = new StringBuilder("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!1105 &110500000\nHumanTemplate:\n  m_ObjectHideFlags: 0\n  m_Name: " + Path.GetFileNameWithoutExtension(rel) + "\n  m_BoneTemplate:\n");
            foreach (BonePick item in s.human)
            {
                StringBuilder stringBuilder = b;
                StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(7, 2, stringBuilder);
                handler.AppendLiteral("    ");
                handler.AppendFormatted(InspectorPanel.Nice(item.human));
                handler.AppendLiteral(": ");
                handler.AppendFormatted(item.bone.Substring(item.bone.LastIndexOf('/') + 1));
                handler.AppendLiteral("\n");
                stringBuilder.Append(ref handler);
            }
            await using Stream o = await storageFile.OpenWriteAsync();
            await o.WriteAsync(Encoding.UTF8.GetBytes(b.ToString()));
            Ui.Toast(L.T("Saved"));
        }
        catch (Exception ex)
        {
            Ui.Toast(ex.Message);
        }
    }

    private async void Load()
    {
        _ = 2;
        try
        {
            IReadOnlyList<IStorageFile> readOnlyList = await TopLevel.GetTopLevel(this).StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions());
            if (readOnlyList.Count != 0)
            {
                using StreamReader r = new StreamReader(await readOnlyList[0].OpenReadAsync());
                int num = Read(await r.ReadToEndAsync());
                Changed();
                Ui.Toast(L.F("{0} bones were found", num));
            }
        }
        catch (Exception ex)
        {
            Ui.Toast(ex.Message);
        }
    }

    internal int Read(string text)
    {
        HashSet<string> hashSet = HumanTrait.BoneName.ToHashSet();
        s.human.Clear();
        int num = 0;
        bool flag = false;
        string[] array = text.Split('\n');
        foreach (string obj in array)
        {
            string text2 = obj.Trim();
            if (text2.StartsWith("m_BoneTemplate"))
            {
                flag = true;
                continue;
            }
            int num2 = text2.IndexOf(": ");
            if (!flag || num2 < 0)
            {
                continue;
            }
            string text3 = text2.Substring(0, num2).Replace(" ", "").Trim(new char[2] { '"', '\'' });
            string v = text2.Substring(num2 + 2).Trim().Trim(new char[2] { '"', '\'' });
            if (hashSet.Contains(text3))
            {
                string text4 = at.Keys.FirstOrDefault((string x) => x == v || x.EndsWith("/" + v));
                if (text4 != null)
                {
                    Set(text3, text4);
                    num++;
                }
            }
        }
        return num;
    }

    private void Muscles()
    {
        if (!av.isHuman)
        {
            Say(L.T("Finish the mapping first."), C.Warn);
            return;
        }
        Head("Muscle Group Preview");
        body.Children.Add(new Btn("rotate-ccw", L.T("Reset All"), () =>
        {
            Array.Clear(look);
            Array.Clear(groups);
            Fill();
        }, primary: false, danger: false, null, C.Raised)
        {
            Margin = new Thickness(12.0, 2.0),
            HorizontalAlignment = HorizontalAlignment.Left
        });
        for (int num = 0; num < whole.Length; num++)
        {
            int k = num;
            Slider(whole[num].name, () => groups[k], (float v) =>
            {
                groups[k] = v;
                for (int j = 0; j < look.Length; j++)
                {
                    float? num4 = whole[k].f(HumanTrait.all[j].name, v);
                    if (num4.HasValue)
                    {
                        float valueOrDefault = num4.GetValueOrDefault();
                        look[j] = valueOrDefault;
                    }
                }
                Show();
            });
        }
        Head("Per-Muscle Settings");
        (string, Func<string, bool>)[] array = new (string, Func<string, bool>)[8]
        {
            ("Body", (string n) => n.StartsWith("Spine") || n.StartsWith("Chest") || n.StartsWith("UpperChest")),
            ("Head", (string n) => n.StartsWith("Neck") || n.StartsWith("Head") || n.Contains(" Eye ") || n.StartsWith("Jaw")),
            ("Left Arm", (string n) => n.StartsWith("Left ") && (n.Contains("Shoulder") || n.Contains("Arm") || n.Contains("Forearm") || n.Contains("Hand"))),
            ("Left Fingers", (string n) => n.StartsWith("Left ") && (n.EndsWith("Stretched") || n.EndsWith("Spread"))),
            ("Right Arm", (string n) => n.StartsWith("Right ") && (n.Contains("Shoulder") || n.Contains("Arm") || n.Contains("Forearm") || n.Contains("Hand"))),
            ("Right Fingers", (string n) => n.StartsWith("Right ") && (n.EndsWith("Stretched") || n.EndsWith("Spread"))),
            ("Left Leg", (string n) => n.StartsWith("Left ") && (n.Contains("Leg") || n.Contains("Foot") || n.Contains("Toes"))),
            ("Right Leg", (string n) => n.StartsWith("Right ") && (n.Contains("Leg") || n.Contains("Foot") || n.Contains("Toes")))
        };
        for (int num2 = 0; num2 < array.Length; num2++)
        {
            (string, Func<string, bool>) tuple = array[num2];
            string item = tuple.Item1;
            Func<string, bool> f = tuple.Item2;
            bool flag = open.Contains(item);
            string key = item;
            int[] array2 = (from num4 in Enumerable.Range(0, look.Length)
                where f(HumanTrait.all[num4].name) && av.human.ContainsKey(HumanTrait.all[num4].bone.ToString())
                select num4).ToArray();
            body.Children.Add(new Btn(flag ? "chevron-down" : "chevron-right", $"{L.T(item)}  ({array2.Length})", () =>
            {
                if (!open.Remove(key))
                {
                    open.Add(key);
                }
                Fill();
            }, primary: false, danger: false, null, C.Raised)
            {
                Margin = new Thickness(8.0, 3.0),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Off = (array2.Length == 0)
            });
            if (flag)
            {
                int[] array3 = array2;
                foreach (int i in array3)
                {
                    Muscle(i);
                }
            }
        }
        Head("Additional Settings");
        body.Children.Add(insp.Rows(H, () =>
        {
            Rebuild();
            Foot();
        }));
        Btn mm = null;
        mm = new Btn("chevron-down", L.T("Muscles"), () =>
        {
            Ui.Menu(mm, new MenuItem2[1]
            {
                new MenuItem2(L.T("Reset"), () =>
                {
                    s.humanSettings = new HumanSettings
                    {
                        pose = H.pose
                    };
                    Changed();
                }, "rotate-ccw")
            }, L.T("Muscles"));
        }, primary: false, danger: false, null, C.Raised)
        {
            Margin = new Thickness(12.0, 8.0),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        body.Children.Add(mm);
    }

    private void Slider(string n, Func<float> get, Action<float> set)
    {
        Slide editor = new Slide(-1.0, 1.0, () => get(), (double v) =>
        {
            set((Math.Abs(v) < 0.04) ? 0f : ((float)v));
        }, () =>
        {
        }, () =>
        {
        });
        body.Children.Add(new Row(Ui.Text(L.T(n), 14.0, C.Dim), editor, 170.0));
    }

    private void Muscle(int i)
    {
        HumanTrait.Muscle m = HumanTrait.all[i];
        Slider(m.name, () => look[i], (float v) =>
        {
            look[i] = v;
            Show();
        });
        Range(i);
        VecPanel vecPanel = new VecPanel();
        vecPanel.Children.Add(new NumBox(L.T("Min"), C.Dim, () => Range(i).lo, (double v) =>
        {
            Put(top: false, (float)v);
        }, () =>
        {
        }, Foot)
        {
            Title = L.T("Min")
        });
        vecPanel.Children.Add(new NumBox(L.T("Max"), C.Dim, () => Range(i).hi, (double v) =>
        {
            Put(top: true, (float)v);
        }, () =>
        {
        }, Foot)
        {
            Title = L.T("Max")
        });
        body.Children.Add(new Row(Ui.Text(""), vecPanel, 190.0));
        void Put(bool top, float v)
        {
            MuscleLimit muscleLimit = H.Limit(m.name);
            if (muscleLimit == null)
            {
                List<MuscleLimit> limits = H.limits;
                MuscleLimit muscleLimit2 = new MuscleLimit
                {
                    name = m.name,
                    min = m.min,
                    max = m.max
                };
                muscleLimit = muscleLimit2;
                limits.Add(muscleLimit2);
            }
            if (top)
            {
                muscleLimit.max = Mathf.Clamp(v, 0f, 180f);
            }
            else
            {
                muscleLimit.min = Mathf.Clamp(v, -180f, 0f);
            }
            if (muscleLimit.min == m.min && muscleLimit.max == m.max)
            {
                H.limits.Remove(muscleLimit);
            }
            av = asset.avatar.With(Map, H);
            Show();
        }
    }

    internal void Try(int k, float v)
    {
        groups[k] = v;
        for (int i = 0; i < look.Length; i++)
        {
            float? num = whole[k].f(HumanTrait.all[i].name, v);
            if (num.HasValue)
            {
                float valueOrDefault = num.GetValueOrDefault();
                look[i] = valueOrDefault;
            }
        }
        Fill();
    }

    private void Seek(bool row)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (row && here.Tag is Control control)
            {
                control.BringIntoView();
            }
        }, DispatcherPriority.Background);
    }

    bool IShaper.Pose(out Vector3 o, out Quaternion q)
    {
        o = default;
        q = Quaternion.identity;
        if (tab != 0 || bone == null || !at.TryGetValue(bone, out var value))
        {
            return false;
        }
        o = value.position;
        q = value.rotation;
        return true;
    }

    void IShaper.Begin()
    {
        if (at.TryGetValue(bone ?? "", out var value))
        {
            start = (held = value.rotation);
        }
    }

    void IShaper.Apply(Vector3 move, Quaternion turn, Vector3 size)
    {
        if (at.TryGetValue(bone ?? "", out var value))
        {
            value.rotation = turn * start;
        }
        main.View.Redraw();
    }

    void IShaper.Finish()
    {
        if (bone != null)
        {
            Keep();
            Fill();
        }
    }

    void IShaper.Box(Avalonia.Rect r, bool add)
    {
    }

    bool IShaper.Tap(Point p, bool touch, bool add)
    {
        string b = null;
        double num = (touch ? 30 : 14);
        foreach (string joint in joints)
        {
            if (!at.TryGetValue(joint, out var value))
            {
                continue;
            }
            Point? point = main.View.Screen(value.position);
            if (point.HasValue)
            {
                Point valueOrDefault = point.GetValueOrDefault();
                double num2 = SceneView.Len(valueOrDefault, p);
                if (num2 < num)
                {
                    num = num2;
                    b = joint;
                }
            }
        }
        if (b == null)
        {
            return true;
        }
        if (take && tab == 0)
        {
            Set(slot, b);
            take = false;
            bone = b;
            Changed();
            return true;
        }
        bone = b;
        BonePick bonePick = s.human.Find((BonePick x) => x.bone == b);
        if (bonePick != null && tab == 0)
        {
            slot = bonePick.human;
            part = BodyPic.PartOf(slot);
        }
        Fill();
        return true;
    }

    bool ISceneTool.Down(Ray r, float reach)
    {
        return false;
    }

    void ISceneTool.Move(Ray r)
    {
    }

    void ISceneTool.Up(bool lost)
    {
    }

    void ISceneTool.Draw()
    {
        HashSet<string> hashSet = s.human.Select((BonePick bonePick) => bonePick.bone).ToHashSet();
        Gizmos.onTop = true;
        foreach (string joint in joints)
        {
            if (!at.TryGetValue(joint, out var value))
            {
                continue;
            }
            bool flag = joint == bone;
            Color color;
            if (flag)
            {
                color = new Color(0.2f, 0.85f, 0.75f);
            }
            else
            {
                color = (hashSet.Contains(joint) ? new Color(0.35f, 0.85f, 0.45f) : new Color(0.62f, 0.66f, 0.72f, 0.8f));
            }
            float num = main.View.Unit(value.position);
            Gizmos.color = color;
            Gizmos.DrawMesh(Mesh.Builtin(PrimitiveType.Sphere), value.position, Quaternion.identity, Vector3.one * (num * (float)(flag ? 13 : 7)));
            int num2 = joint.LastIndexOf('/');
            if (num2 < 0 || !joints.Contains(joint.Substring(0, num2)) || !at.TryGetValue(joint.Substring(0, num2), out var value2))
            {
                continue;
            }
            Vector3 position = value2.position;
            Vector3 position2 = value.position;
            Vector3 vector = position2 - position;
            float magnitude = vector.magnitude;
            if (magnitude < 0.0001f)
            {
                continue;
            }
            Gizmos.color = ((hashSet.Contains(joint.Substring(0, num2)) && hashSet.Contains(joint)) ? new Color(0.35f, 0.85f, 0.45f) : new Color(0.62f, 0.66f, 0.72f, 0.8f));
            Quaternion quaternion = Quaternion.LookRotation(vector, (Mathf.Abs(vector.normalized.y) > 0.95f) ? Vector3.forward : Vector3.up);
            float num3 = Mathf.Min(magnitude * 0.11f, num * 9f);
            Vector3 vector2 = position + vector * 0.16f;
            Vector3[] array = new Vector3[4];
            for (int num4 = 0; num4 < 4; num4++)
            {
                int num5 = num4;
                float x;
                switch (num4)
                {
                default:
                    x = 0f - num3;
                    break;
                case 1:
                    x = num3;
                    break;
                case 0:
                case 2:
                    x = 0f;
                    break;
                }
                array[num5] = vector2 + quaternion * new Vector3(x, num4 switch
                {
                    2 => 0f - num3, 
                    0 => num3, 
                    _ => 0f, 
                }, 0f);
            }
            for (int num6 = 0; num6 < 4; num6++)
            {
                Gizmos.DrawLine(position, array[num6]);
                Gizmos.DrawLine(array[num6], position2);
                Gizmos.DrawLine(array[num6], array[(num6 + 1) % 4]);
            }
        }
        Gizmos.onTop = false;
    }
}

internal sealed class Dot(bool has, bool need, bool bad) : Control
{
    public override void Render(DrawingContext c)
    {
        Point center = new Point(Bounds.Width / 2.0, Bounds.Height / 2.0);
        IBrush brush;
        if (bad)
        {
            brush = C.X;
        }
        else
        {
            brush = (has ? C.Hex("#4FCB6B") : C.Dim);
        }
        c.DrawEllipse(null, new Pen(brush, 1.8, need ? null : new DashStyle(new double[2] { 1.6, 1.5 }, 0.0)), center, 7.0, 7.0);
        if (has || bad)
        {
            c.DrawEllipse(brush, null, center, 3.6, 3.6);
        }
    }

    protected override Size MeasureOverride(Size a)
    {
        return new Size(20.0, 20.0);
    }
}

/// The window of a tool. It stands beside the other panels as a tab, or over the whole editor.
internal sealed class WindowPage : UserControl
{
    public EditorWindow Window { get; }

    public bool Docked { get; }

    /// Set while the window only changes its place.
    public bool Moving;

    readonly TextBlock title;

    public string Title => string.IsNullOrWhiteSpace(Window.titleContent?.text) ? Window.GetType().Name : Window.titleContent.text;

    public WindowPage(Main m, EditorWindow w, bool docked = false)
    {
        Window = w; Docked = docked;
        var grid = new Avalonia.Controls.Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        title = Ui.Text(Title, docked ? 13.5 : 14.5, null, wrap: false, FontWeight.DemiBold); title.Margin = new Thickness(docked ? 12.0 : 8.0, 0.0); title.VerticalAlignment = VerticalAlignment.Center; title.TextTrimming = TextTrimming.CharacterEllipsis;
        var more = new List<Btn>(); if (w is IHasCustomMenu menu) more.Add(new Btn("ellipsis-vertical", null, () => { var g = new GenericMenu(); menu.AddItemsToMenu(g); g.ShowAsContext(); }, tip: L.T("More")));
        if (!docked) { var bar = new Bar().Pin(new Btn("arrow-left", null, () => m.ClosePage(), primary: false, danger: false, L.T("Back"))).With([title, .. more, .. w.floats ? new Btn[0] : [new Btn("minimize", null, () => m.DockWindow(w), tip: L.T("Beside the other panels"))]]); grid.Children.Add(bar); m.Insp.Drop(); }
        else { var head = new Avalonia.Controls.Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Background = C.Panel }; head.Children.Add(title); var side = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var b in more) side.Children.Add(b); side.Children.Add(new Btn("maximize", null, () => m.FloatWindow(w), tip: L.T("Over the whole screen"))); side.Children.Add(new Btn("x", null, () => w.Close(), tip: L.T("Close") + ": " + Title)); Avalonia.Controls.Grid.SetColumn(side, 1); head.Children.Add(side); grid.Children.Add(head); }
        static Control Paged(PageView v) { var s = Ui.Scroll(v); v.Within = s; return s; }
        MethodInfo info = w.GetType().GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, Type.EmptyTypes) ?? typeof(ScriptableWizard).GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.NonPublic);
        var make = w.GetType().GetMethod("CreateGUI", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, Type.EmptyTypes); if (make != null && w.PanelNow == null) { _ = w.rootVisualElement; try { make.Invoke(w, null); } catch (TargetInvocationException e) { Debug.LogException(e.InnerException ?? e); } }
        Control control = w.PanelNow is { } made ? Paged(new PageView(m, made, false, false)) : ((info == null || !info.DeclaringType.IsInstanceOfType(w)) ? Ui.Empty("app-window", L.T("This window has no OnGUI method")) : Ui.Scroll(new FormView(m, m.Insp, () => info.Invoke(w, null), Title, scene: false, window: w) { Margin = new Thickness(0.0, 6.0, 0.0, 24.0) }));
        Avalonia.Controls.Grid.SetRow(control, 1); grid.Children.Add(control); Content = grid;
        AddHandler(PointerPressedEvent, (_, _) => m.Touched(w), Avalonia.Interactivity.RoutingStrategies.Tunnel, true);
    }

    /// The title may have changed since. Tells whether it did.
    public bool Retitle() { if (title.Text == Title) return false; title.Text = Title; return true; }
}

internal static class Scripted
{
    private static Main main;

    private static DispatcherTimer timer;

    private static readonly Dictionary<int, UnityEditor.Editor> editors = new Dictionary<int, UnityEditor.Editor>();

    private static List<object> said = new List<object>();

    private static int at;

    private static (string kind, string title, string text, string ok, string no, string value)? asked;

    private static Type[] seenTypes;

    private static bool drawers;

    public static Action Again;

    public static readonly SceneHands Hands = new SceneHands();

    private static bool busy;

    public static bool Draws
    {
        get
        {
            if (Types.Every.Length != 0)
            {
                if (!UnityEditor.SceneView.Wanted)
                {
                    return SceneEditors().Length != 0;
                }
                return true;
            }
            return false;
        }
    }

    public static void Guard(string label, Action run, List<object> answers = null)
    {
        said = answers ?? new List<object>();
        at = 0;
        asked = null;
        int num = EditorState.History.Count();
        bool wait = false, done = false, back = false;
        Undo.name = "";
        try
        {
            EditorState.Do(label, () =>
            {
                try
                {
                    run(); done = true;
                }
                catch (Exception ex)
                {
                    for (Exception ex2 = ex; ex2 != null; ex2 = ex2.InnerException)
                    {
                        if (ex2 is Undo.Reverted) { back = true; return; }
                        if (ex2 is Waiting)
                        {
                            wait = true;
                            return;
                        }
                    }
                    if (ex is TargetInvocationException)
                    {
                        Exception innerException = ex.InnerException;
                        if (innerException != null)
                        {
                            ex = innerException;
                        }
                    }
                    if (!(ex is ExitGUIException))
                    {
                        Debug.LogException(ex);
                    }
                }
            });
        }
        catch (InvalidOperationException e)
        {
            Debug.LogException(e);
        }
        if (back && EditorState.History.Count() > num) EditorState.Undo();
        List<object> mine = said;
        if (!wait)
        {
            if (done) Hooks.Hand();
            return;
        }
        (string, string, string, string, string, string)? tuple = asked;
        (string kind, string title, string text, string ok, string no, string value) q;
        if (tuple.HasValue)
        {
            q = tuple.GetValueOrDefault();
            if (EditorState.History.Count() > num)
            {
                EditorState.Undo();
            }
            _ = Ask(label, run, mine, q);
        }
    }

    /// The messages of tools that only want to be read come one after the other, and nothing waits for them.
    private static Task telling = Task.CompletedTask;

    private static bool pending;

    /// Asks what a tool wants to know, and runs it once more with the answer.
    private static async Task Ask(string label, Action run, List<object> mine, (string kind, string title, string text, string ok, string no, string value) q)
    {
        await telling; pending = true;
        try
        {
            if (q.kind == "ask") { bool? flag = await Ui.Choose(q.title, q.text, q.ok, q.no); if (!flag.HasValue) return; mine.Add(flag.Value); }
            else if (q.kind != "name") { var got = await Hooks.Answer(q.kind, q.title, q.value); if (got == null) return; mine.Add(got); }
            else { string text = await Ui.Ask(q.title, q.value, L.T("Save")); if (text == null) return; mine.Add(text); }
        }
        finally { pending = false; }
        Guard(label, run, mine);
        Again?.Invoke();
    }

    /// Code that runs by itself, not at a tap, wants to know something.
    public static bool Later(Action run) { if (pending || asked is not { } q) return false; asked = null; var mine = new List<object>(said); _ = Ask("Script", run, mine, q); return true; }

    private static bool Told(string title, string text, string ok) { if (at < said.Count) return said[at++] is true; said.Add(true); at++; telling = Then(telling); return true; async Task Then(Task was) { await was; await Task.Yield(); await Ui.Tell(title, text, ok); } }

    private static object Said(string kind, string title, string text, string ok, string no, string value)
    {
        if (at < said.Count)
        {
            return said[at++];
        }
        asked = (kind, title, text, ok, no, value);
        return null;
    }

    /// A new file can be loaded right after the project was read again, as in Unity.
    static bool scanning;

    public static void Start(Main m)
    {
        main = m;
        editors.Clear();
        Project p = Project.Current;
        EditorHost.ask = (string t, string x, string ok, string no) => string.IsNullOrEmpty(no) ? Told(t, x, ok) : (bool?)Said("ask", t, x, ok, no, null); EditorHost.later = Later;
        EditorHost.askName = (string t, string n, string x) => (string)Said("name", t, x, null, null, n);
        EditorHost.toast = Ui.Toast; EditorHost.wait = ToolWait.Step; EditorHost.icon = ToolIcons.Get; EditorHost.menu = x => BuiltInMenu.Run(main, x); GUISkin.named = EditorStyles.Named; Hooks.Join(m, Said); EditorHost.scenePath = () => EditorState.ScenePath;
        EditorHost.openScene = (string s) => { if (s != EditorState.ScenePath || EditorState.Dirty) EditorState.OpenScene(s); };
        EditorHost.save = EditorState.Save; EditorHost.saveScene = (path, copy) => { if (string.IsNullOrEmpty(path)) return EditorState.ScenePath != null ? EditorState.Save() : false; Directory.CreateDirectory(Path.GetDirectoryName(p.Full(path))); if (copy) { Project.Write(p.Full(path), SceneFile.Write(EditorState.Scene)); p.Scan(); } else if (path == EditorState.ScenePath) return EditorState.Save(); else EditorState.SaveAs(path); return true; };
        EditorHost.play = (string k, bool on) =>
        {
            if (k == "step")
            {
                Runtime.Tick(1f / 60f);
                m.View.Redraw();
            }
            else if (on != EditorState.Playing)
            {
                Dispatcher.UIThread.Post(m.TogglePlay);
            }
        };
        EditorHost.undo = EditorState.Undo;
        EditorHost.redo = EditorState.Redo;
        EditorHost.refresh = () =>
        {
            if (Dispatcher.UIThread.CheckAccess() && !scanning)
            {
                scanning = true;
                try
                {
                    p.Scan();
                }
                finally
                {
                    scanning = false;
                }
            }
            else
            {
                Dispatcher.UIThread.Post(p.Scan);
            }
        };
        EditorHost.withPicture = (Action a) => { if (!m.View.IsEffectivelyVisible || m.View.Bounds.Width < 1) return false; m.View.Later(a); return true; };
        EditorHost.repaint = () =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                m.View.Redraw();
                Again?.Invoke();
            });
        };
        EditorHost.dirty = () =>
        {
            EditorState.Touch();
            m.View.Redraw();
        };
        EditorHost.sendEvent = FormView.Sent; EditorHost.show = (EditorWindow w) =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                m.OpenWindow(w);
            });
        };
        EditorHost.close = (EditorWindow w) =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                m.CloseWindow(w);
            });
        };
        EditorHost.files = () => p.AllFiles.ToArray();
        EditorHost.guidOf = p.GuidOf;
        EditorHost.pathOf = p.PathOf;
        EditorHost.full = p.Full;
        EditorHost.select = (Object[] o) =>
        {
            GameObject[] array = (from x in o.Select((Object x) =>
                {
                    object obj2 = x as GameObject;
                    if (obj2 == null)
                    {
                        Component obj3 = x as Component;
                        if ((object)obj3 == null)
                        {
                            return (GameObject)null;
                        }
                        obj2 = obj3.gameObject;
                    }
                    return (GameObject)obj2;
                })
                where x != null && x.owner != null
                select x).ToArray();
            if (array.Length != 0)
            {
                EditorState.Select(array[0]);
                {
                    foreach (GameObject item in array.Skip(1))
                    {
                        EditorState.Select(item, add: true);
                    }
                    return;
                }
            }
            Object obj = o.FirstOrDefault();
            if ((object)obj != null)
            {
                string assetPath = AssetDatabase.GetAssetPath(obj);
                if (assetPath != null && assetPath.Length > 0)
                {
                    EditorState.SelectFile(assetPath);
                    return;
                }
            }
            EditorState.Select(null);
        };
        EditorHost.selected = () =>
        {
            Asset selectedAsset = EditorState.SelectedAsset;
            return ((object)selectedAsset != null) ? new Object[1] { selectedAsset } : EditorState.Selection.Cast<Object>().ToArray();
        };
        EditorHost.store = Store; EditorHost.readSettings = n => (Project.Current.Settings[n] as System.Text.Json.Nodes.JsonArray)?.Select(x => (string)x).ToArray(); EditorHost.keepList = (n, l) => { if (n != null) Project.Current.Settings[n] = new System.Text.Json.Nodes.JsonArray(l.Select(x => (System.Text.Json.Nodes.JsonNode)x).ToArray()); Project.Current.StorePhysics(); };
        EditorHost.prefab = (GameObject g, string f) =>
        {
            Directory.CreateDirectory(Path.GetDirectoryName(p.Full(f)));
            Project.Write(p.Full(f), SceneFile.WritePrefab(g));
            p.Scan();
            string text = p.GuidOf(f);
            if (text != null)
            {
                Assets.Forget(text);
            }
        };
        EditorHost.connect = (GameObject g, string f) => PrefabOps.Connect(g, p.GuidOf(f));
        EditorHost.applyPrefab = PrefabOps.Apply; EditorHost.revertPrefab = PrefabOps.Revert; EditorHost.unpackPrefab = PrefabOps.Unpack;
        EditorHost.keepSettings = () => p.SaveSettings(); EditorHost.bake = () => Lighting.Start(m); EditorHost.stopBake = Lighting.Halt; EditorHost.clearBake = () => { if (EditorState.Scene is { } bs) { bs.render.lightingData = null; RenderPipeline.ForgetBaked(); EditorState.Touch(); m.View.Redraw(); } }; EditorHost.baking = () => Lighting.Busy; EditorHost.bakeProgress = () => Lighting.Progress;
        EditorHost.tool = () => (int)m.View.Tool; EditorHost.setTool = (int t) => { if (Enum.IsDefined((Tool)t)) m.SetTool((Tool)t); }; EditorHost.global = () => !m.View.Local; EditorHost.setGlobal = (bool v) => { m.View.Local = !v; m.View.Redraw(); };
        EditorHost.prefabOf = (Object o) =>
        {
            GameObject gameObject = (o as GameObject) ?? (o as Component)?.gameObject;
            if ((object)gameObject != null)
            {
                string prefabGuid = gameObject.prefabGuid;
                if (prefabGuid != null)
                {
                    return p.PathOf(prefabGuid);
                }
            }
            return "";
        };
        EditorHost.unit = m.View.Unit;
        m.View.Join();
        EditorHost.ping = (string f) =>
        {
            EditorState.SelectFile(f);
        };
        EditorHost.open = (Object o) =>
        {
            string assetPath = AssetDatabase.GetAssetPath(o);
            if (assetPath != null && assetPath.Length > 0)
            {
                m.OpenAny(assetPath);
            }
        };
        GenericMenu.show = (List<(string path, bool on, bool off, Action run)> l) =>
        {
            Ui.Menu(null, Tree(l.Select(((string path, bool on, bool off, Action run) x) => (path: x.path, (x.path == null) ? null : new MenuItem2(x.path.Substring(x.path.LastIndexOf('/') + 1), () =>
            {
                Guard(x.path, x.run);
            }, null, x.on, x.off)))), L.T("Actions"));
        };
        EditorState.SelectionChanged += Selection.Tell;
        EditorState.HierarchyChanged += () =>
        {
            EditorApplication.Changed(project: false);
        };
        p.FilesChanged += () =>
        {
            EditorApplication.Changed(project: true);
        };
        EditorState.PlayChanged += () =>
        {
            EditorApplication.isPaused = EditorState.Paused;
            EditorApplication.Tell(EditorState.Playing ? PlayModeStateChange.EnteredPlayMode : PlayModeStateChange.EnteredEditMode);
        };
        p.Compiled += Fresh;
        Fresh();
        timer?.Stop();
        timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(40L)
        };
        timer.Tick += (object? _, EventArgs _) =>
        {
            // where the game is drawn, so that tools can draw with cameras of their own and read the picture
            if (EditorApplication.Busy && !waits)
            {
                waits = true; if (EditorHost.withPicture?.Invoke(() => { waits = false; EditorApplication.Tick(); }) != true) { waits = false; EditorApplication.Tick(); }
            }
            foreach (EditorWindow item2 in EditorWindow.Opened)
            {
                if (UnityEditor.Editor.Has(item2, "Update"))
                {
                    UnityEditor.Editor.Tell(item2, "Update");
                }
            }
        };
        timer.Start();
    }

    static bool waits;

    public static void Stop()
    {
        timer?.Stop();
        waits = false;
    }

    private static void Fresh()
    {
        if (seenTypes != Types.Every)
        {
            seenTypes = Types.Every;
            editors.Clear();
            drawers = Types.Every.Any((Type t) => typeof(PropertyDrawer).IsAssignableFrom(t));
            EditorApplication.Loaded();
            Dispatcher.UIThread.Post(() =>
            {
                try { UnityEditor.AssetImporters.ScriptedImporter.Refresh(); } catch (Exception e) { Debug.LogException(e); }
                main.Reopen();
            });
        }
    }

    private static void Store(Object o, string f)
    {
        Project current = Project.Current;
        if (f == null)
        {
            if (o is Asset { guid: { } guid } asset && current.PathOf(guid) != null)
            {
                current.SaveAsset(asset);
            }
            return;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(current.Full(f)));
        string text = o is GameObject g ? SceneFile.WritePrefab(g) : o is Asset wa ? Project.TextOf(wa) : null; if (o is Mesh me) { File.WriteAllBytes(current.Full(f), me.ToFile()); current.Scan(); if (current.GuidOf(f) is { } mg) { me.guid = mg; Assets.Put(me); } return; } if (o is TerrainData td) { File.WriteAllBytes(current.Full(f), td.Save(x => SceneFile.AssetRef(x))); current.Scan(); if (current.GuidOf(f) is { } tg) td.guid = tg; return; }
        string text2 = text;
        if (o is Texture2D t)
        {
            File.WriteAllBytes(current.Full(f), t.EncodeToPNG());
        }
        else
        {
            if (text2 == null)
            {
                Debug.LogError("A " + o.GetType().Name + " cannot be saved as a file");
                return;
            }
            Project.Write(current.Full(f), text2);
        }
        current.Scan();
        if (o is Asset asset2)
        {
            string text3 = current.GuidOf(f);
            if (text3 != null)
            {
                asset2.guid = text3;
                // what stood in this file before is gone, also for whoever loads it next
                if (asset2 is Texture2D or PrefabAsset) Assets.Forget(text3); else Assets.Put(asset2);
            }
        }
    }

    /// An inspector of this kind for one object, kept as long as the object is looked at.
    public static UnityEditor.Editor Make(Object o, Type t) { if (editors.TryGetValue(o.GetInstanceID(), out var e) && ReferenceEquals(e.target, o) && t.IsInstanceOfType(e)) return e; return editors[o.GetInstanceID()] = UnityEditor.Editor.CreateEditor(o, t); }

    public static UnityEditor.Editor For(Object[] o)
    {
        if (Types.Every.Length != 0)
        {
            Type type = UnityEditor.Editor.Of(o[0].GetType());
            if ((object)type != null)
            {
                if (o.Length > 1 && type.GetCustomAttribute<CanEditMultipleObjects>() == null)
                {
                    return null;
                }
                int instanceID = o[0].GetInstanceID();
                if (editors.TryGetValue(instanceID, out var value) && (object)value.target == o[0] && value.targets.Length == o.Length)
                {
                    return value;
                }
                try
                {
                    return editors[instanceID] = ((o.Length > 1) ? UnityEditor.Editor.CreateEditor(o, type) : UnityEditor.Editor.CreateEditor(o[0], type));
                }
                catch (Exception ex)
                {
                    Exception e;
                    if (ex is TargetInvocationException)
                    {
                        Exception innerException = ex.InnerException;
                        if (innerException != null)
                        {
                            e = innerException;
                            goto IL_00a5;
                        }
                    }
                    e = ex;
                    goto IL_00a5;
                    IL_00a5:
                    Debug.LogException(e);
                    return null;
                }
            }
        }
        return null;
    }

    public static PropertyDrawer Drawer(FieldInfo f, Type t)
    {
        if (!drawers)
        {
            return null;
        }
        return PropertyDrawer.For(f, t);
    }

    public static MenuItem2[] Items(IEnumerable<(string path, bool on, bool off, Action run)> l) => Tree(l.Select(x => (x.path, x.path == null ? null : new MenuItem2(x.path[(x.path.LastIndexOf('/') + 1)..], () => Guard(x.path, x.run), null, x.on, x.off))));
    private static MenuItem2[] Tree(IEnumerable<(string path, MenuItem2 item)> l)
    {
        List<object> list = new List<object>();
        foreach (var item3 in l)
        {
            string item = item3.path;
            MenuItem2 item2 = item3.item;
            List<object> list2 = list;
            if (item == null)
            {
                list2.Add(null);
                continue;
            }
            string[] parts = item.Split('/');
            int i;
            for (i = 0; i + 1 < parts.Length; i++)
            {
                (string, List<object>) tuple = list2.OfType<(string, List<object>)>().FirstOrDefault(((string n, List<object> k) x) => x.n == parts[i]);
                if (tuple.Item2 == null)
                {
                    tuple = (parts[i], new List<object>());
                    list2.Add(tuple);
                }
                list2 = tuple.Item2;
            }
            list2.Add(item2);
        }
        return Go(list);
        static MenuItem2[] Go(List<object> k)
        {
            return k.Select((object x) => (!(x is ITuple { Length: 2 } tuple2) || !(tuple2[0] is string text) || !(tuple2[1] is List<object> k2)) ? ((MenuItem2)x) : new MenuItem2(text, null, "folder", Checked: false, Off: false, Danger: false, Go(k2))).ToArray();
        }
    }

    private static string Name(string p)
    {
        return Regex.Replace(p, "\\s+[%#&_][%#&_]*[A-Za-z0-9]+$", "");
    }

    public static MenuItem2[] Menus(string start, Func<string, bool> pick = null, Object about = null)
    {
        if (Types.Every.Length == 0)
        {
            return Array.Empty<MenuItem2>();
        }
        List<(MethodInfo m, MenuItem a)> all = EditorApplication.Menus().ToList();
        return Tree((from x in all
            where !x.a.validate && x.a.menuItem.StartsWith(start) && (pick == null || pick(x.a.menuItem))
            orderby x.a.priority
            select x).Select(((MethodInfo m, MenuItem a) x) =>
        {
            string p = Name(x.a.menuItem).Substring(start.Length);
            return (p: p, new MenuItem2(p.Substring(p.LastIndexOf('/') + 1), () =>
            {
                Guard(p.Substring(p.LastIndexOf('/') + 1), () =>
                {
                    x.m.Invoke(null, (x.m.GetParameters().Length == 0) ? null : new object[1]
                    {
                        new MenuCommand(about ?? Selection.activeObject)
                    });
                });
            }, null, Checked: UnityEditor.Menu.GetChecked(x.a.menuItem), !Ok(x.a.menuItem)));
        }).Concat(pick != null && !pick("Tools/Settings/") || !"Tools/Settings/".StartsWith(start) ? [] : SettingsService.All().Select(p => ("Tools/Settings/".Substring(start.Length) + p.label, new MenuItem2(p.label, () => Guard(p.label, () => SettingsService.Show(p)), "settings")))));
        bool Ok(string path)
        {
            MethodInfo item = all.FirstOrDefault(((MethodInfo m, MenuItem a) x) => x.a.validate && x.a.menuItem == path).m;
            if (item == null)
            {
                return true;
            }
            try
            {
                object obj = item.Invoke(null, (item.GetParameters().Length == 0) ? null : new object[1]
                {
                    new MenuCommand(about)
                });
                return !(obj is bool) || (bool)obj;
            }
            catch (TargetInvocationException ex)
            {
                Debug.LogException(ex.InnerException);
                return false;
            }
        }
    }

    private static UnityEditor.Editor[] SceneEditors()
    {
        if (!EditorState.Playing && !(EditorState.Active == null))
        {
            return (from c in EditorState.Active.GetComponents<Component>()
                where c is MonoBehaviour || Types.Every.Length != 0
                select For(new Object[1] { c }) into e
                where e != null && UnityEditor.Editor.Has(e, "OnSceneGUI")
                select e).ToArray();
        }
        return Array.Empty<UnityEditor.Editor>();
    }

    private static readonly Form solid = new Form();

    public static void Scene()
    {
        if (busy || Types.Every.Length == 0)
        {
            return;
        }
        Handles.wanted = false;
        try { Handles.Solid(solid, Scene_, main.View.Flats?.Mouse ?? default); }
        catch (Exception e) when (e is Waiting || e.InnerException is Waiting or ExitGUIException) { }
        if (main.View.Flats is { } f) { f.IsVisible = Draws && !EditorState.Playing && !main.View.Game; if (f.IsVisible) f.Soon(); }
    }

    /// The same code of scripts once more, only for what lies flat over the scene.
    public static void Flat() => Handles.OnlyFlat(Scene_);

    private static void Scene_()
    {
        if (busy) return;
        busy = true;
        try
        {
            UnityEditor.Editor[] array = SceneEditors();
            if (array.Length == 0 && !UnityEditor.SceneView.Wanted)
            {
                if (!Handles.flatOnly) { Handles.grips.Clear(); Handles.labels.Clear(); }
                return;
            }
            if (!Handles.flatOnly) Handles.Start();
            UnityEditor.Editor[] array2 = array;
            foreach (UnityEditor.Editor o in array2)
            {
                Gizmos.color = Color.white;
                Gizmos.matrix = Matrix4x4.identity;
                UnityEditor.Editor.Tell(o, "OnSceneGUI");
            }
            UnityEditor.SceneView lastActiveSceneView = UnityEditor.SceneView.lastActiveSceneView;
            main.View.Tell(lastActiveSceneView);
            UnityEditor.SceneView.Draw();
            Gizmos.color = Color.white;
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.onTop = false;
        }
        finally
        {
            busy = false;
        }
    }
}

internal sealed class SceneHands
{
    private Handles.Grip g;

    private Plane plane;

    private Vector3 from;

    private Vector3 off;

    public bool Held => g != null;

    public bool Down(Ray r, Func<Vector3, float> unit, float reach)
    {
        if (Handles.grips.Count == 0)
        {
            return false;
        }
        Handles.Grip grip = null;
        float num = float.PositiveInfinity;
        foreach (Handles.Grip grip2 in Handles.grips)
        {
            float num2 = (r.origin + r.direction * Mathf.Max(0f, Vector3.Dot(grip2.at - r.origin, r.direction)) - grip2.at).magnitude / Mathf.Max(1E-06f, unit(grip2.at));
            float num3 = Mathf.Max(reach, grip2.size / Mathf.Max(1E-06f, unit(grip2.at)));
            if (num2 < num3 && num2 < num)
            {
                num = num2;
                grip = grip2;
            }
        }
        if (grip == null)
        {
            return false;
        }
        if (grip.button)
        {
            EditorState.Begin("Edit");
            Handles.pressed = grip.id;
            Scripted.Scene();
            Handles.pressed = -1;
            EditorState.End();
            return false;
        }
        g = grip;
        from = grip.at;
        EditorState.Begin(L.T("Move"));
        plane = new Plane(grip.flat ?? (-r.direction), grip.at);
        Vector3? along = grip.along;
        if (along.HasValue)
        {
            Vector3 valueOrDefault = along.GetValueOrDefault();
            Vector3 normalized = Vector3.Cross(valueOrDefault, Vector3.Cross(r.direction, valueOrDefault)).normalized;
            if (normalized != Vector3.zero)
            {
                plane = new Plane(normalized, grip.at);
            }
        }
        along = At(r);
        Vector3 vector;
        if (along.HasValue)
        {
            Vector3 valueOrDefault2 = along.GetValueOrDefault();
            vector = grip.at - valueOrDefault2;
        }
        else
        {
            vector = default;
        }
        off = vector;
        return true;
    }

    private Vector3? At(Ray r)
    {
        if (!plane.Raycast(r, out var t))
        {
            return null;
        }
        Vector3 vector = r.GetPoint(t);
        Vector3? along = g.along;
        if (along.HasValue)
        {
            Vector3 valueOrDefault = along.GetValueOrDefault();
            vector = from + valueOrDefault.normalized * Vector3.Dot(vector - from, valueOrDefault.normalized);
        }
        return vector;
    }

    public void Move(Ray r)
    {
        if (g == null)
        {
            return;
        }
        Vector3? vector = At(r);
        if (vector.HasValue)
        {
            Vector3 valueOrDefault = vector.GetValueOrDefault();
            Handles.held = g.id;
            vector = g.along;
            Vector3 vector2;
            if (vector.HasValue)
            {
                Vector3 valueOrDefault2 = vector.GetValueOrDefault();
                vector2 = valueOrDefault2.normalized * Vector3.Dot(off, valueOrDefault2.normalized);
            }
            else
            {
                vector2 = off;
            }
            Handles.to = valueOrDefault + vector2;
            Scripted.Scene();
            Handles.held = -1;
        }
    }

    public void Up()
    {
        g = null;
        EditorState.End();
    }
}

internal sealed partial class FormView : UserControl
{
    private readonly Main main;

    private readonly InspectorPanel insp;

    private readonly Action gui;

    private readonly string label;

    private readonly Form form = new Form();

    private readonly StackPanel host = new StackPanel();

    private readonly Dictionary<string, Form.Cell> now = new Dictionary<string, Form.Cell>();

    private readonly List<Action> live = new List<Action>();

    private string shape;

    private readonly bool scene;

    private bool later;

    private FreeView free;

    private readonly UnityEditor.EditorWindow window;

    /// Goes over to free drawing, because the code places or draws things itself.
    private void GoFree()
    {
        host.Children.Clear();
        live.Clear();
        now.Clear();
        free = new FreeView(main, form, gui, label, window, now, One);
        Content = free;
    }

    /// Only makes the controls for code that is drawn over the scene.
    internal FormView(Main m, InspectorPanel i, Form f, Dictionary<string, Form.Cell> cells, SceneView over)
    {
        main = m;
        insp = i;
        form = f;
        now = cells;
        free = over.Flats;
    }

    internal Control One(Form.Cell c, Action<List<Action>> take)
    {
        int n = live.Count;
        Control k = One(c, c.rect.Value.width < 170f);
        take(live.Skip(n).ToList());
        live.RemoveRange(n, live.Count - n);
        return k;
    }

    public FormView(Main m, InspectorPanel i, Action gui, string label, bool scene = true, UnityEditor.EditorWindow window = null)
    {
        this.window = window; if (window != null) shown.AddOrUpdate(window, this);
        main = m;
        insp = i;
        this.gui = gui;
        this.label = label;
        this.scene = scene;
        Content = host;
        AttachedToVisualTree += (object? _, VisualTreeAttachmentEventArgs _) =>
        {
            Scripted.Again = (Action)Delegate.Combine(Scripted.Again, new Action(Show));
        };
        DetachedFromVisualTree += (object? _, VisualTreeAttachmentEventArgs _) =>
        {
            Scripted.Again = (Action)Delegate.Remove(Scripted.Again, new Action(Show));
        };
        Show();
    }

    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<EditorWindow, FormView> shown = new();
    /// Gives an event that a script made to a window, as if a finger or a key had made it.
    public static bool Sent(EditorWindow w, Star3D.Event e) { if (!shown.TryGetValue(w, out var v)) return false; if (v.free == null) { v.GoFree(); v.UpdateLayout(); } return v.free.Take(e); }

    public void Show()
    {
        if (free != null)
        {
            free.Soon();
            return;
        }
        bool flag = false;
        try
        {
            form.Run(gui);
            if (form.Wants)
            {
                GoFree();
                return;
            }
        }
        catch (Exception ex)
        {
            flag = true;
            for (Exception ex2 = ex; ex2 != null; ex2 = ex2.InnerException)
            {
                if (ex2 is Waiting)
                {
                    return;
                }
            }
            Exception e;
            if (ex is TargetInvocationException)
            {
                Exception innerException = ex.InnerException;
                if (innerException != null)
                {
                    e = innerException;
                    goto IL_0050;
                }
            }
            e = ex;
            goto IL_0050;
            IL_0050:
            Debug.LogException(e);
        }
        if (form.Root == null)
        {
            return;
        }
        now.Clear();
        Go(form.Root);
        string text = Form.Shape(form.Root) + string.Join(",", from c in now.Values.Where((Form.Cell c) =>
            {
                string kind = c.kind;
                return (kind == "field" || kind == "default") && c.target is Object[];
            })
            select InspectorPanel.ShapeOf(((Object[])c.target)[0]) + ":" + string.Join(".", from l in (from f in Field.Of(((Object[])c.target)[0].GetType())
                    where c.field == null || f.Name == c.field
                    select f.Read(((Object[])c.target)[0])).OfType<IList>()
                select l.Count));
        if (text == shape && !flag)
        {
            foreach (Action item in live)
            {
                item();
            }
            insp.Refresh();
            return;
        }
        shape = text;
        live.Clear();
        host.Children.Clear();
        Fill(host, form.Root.kids);
        if (flag)
        {
            TextBlock textBlock = Ui.Text(L.T("This script stopped with an error. See the Console."), 13.0, C.X);
            textBlock.Margin = new Thickness(12.0, 6.0);
            textBlock.TextWrapping = TextWrapping.Wrap;
            host.Children.Add(textBlock);
        }
        void Go(Form.Cell c)
        {
            now[c.id] = c;
            if (c.kids != null)
            {
                foreach (Form.Cell kid in c.kids)
                {
                    Go(kid);
                }
            }
        }
    }

    private void Edit(string id, object v)
    {
        if (free != null) { free.Edit(id, v); return; }
        if (scene)
        {
            Scripted.Guard(label, Run);
        }
        else
        {
            Scripted.Guard(label, Run);
        }
        main.View.Redraw();
        Avalonia.Threading.Dispatcher.UIThread.Post(Show);
        void Run()
        {
            try
            {
                form.Run(gui, id, v);
            }
            catch (ExitGUIException)
            {
            }
        }
    }

    private void Fill(Panel into, List<Form.Cell> l)
    {
        for (int i = 0; i < l.Count; i++)
        {
            Rect? rect = l[i].rect;
            if (rect.HasValue)
            {
                Rect valueOrDefault = rect.GetValueOrDefault();
                int j;
                for (j = i + 1; j < l.Count; j++)
                {
                    rect = l[j].rect;
                    if (!rect.HasValue || !(MathF.Abs(rect.GetValueOrDefault().y - valueOrDefault.y) < 2f))
                    {
                        break;
                    }
                }
                if (j > i + 1)
                {
                    Avalonia.Controls.Grid grid = new Avalonia.Controls.Grid
                    {
                        ColumnSpacing = 4.0,
                        ColumnDefinitions = new ColumnDefinitions(string.Join(",", from c in l.Skip(i).Take(j - i)
                            select Math.Max(1f, c.rect.Value.width).ToString(CultureInfo.InvariantCulture) + "*"))
                    };
                    for (int num = i; num < j; num++)
                    {
                        Control control = One(l[num], tight: true);
                        Avalonia.Controls.Grid.SetColumn(control, num - i);
                        grid.Children.Add(control);
                    }
                    into.Children.Add(grid);
                    i = j - 1;
                    continue;
                }
            }
            into.Children.Add(One(l[i], tight: false));
        }
    }

    private Control Side(List<Form.Cell> l)
    {
        l = l.Where((Form.Cell c) => !(c.kind != "space") || true).ToList();
        if (l.Count == 0)
        {
            return new Border();
        }
        bool any = l.Any((Form.Cell c) => c.kind == "flex");
        if (l.Count > 3 && l.All((Form.Cell c) =>
        {
            string kind2 = c.kind;
            return kind2 == "button" || kind2 == "toggle";
        }))
        {
            WrapPanel wrapPanel = new WrapPanel
            {
                ItemSpacing = 4.0,
                LineSpacing = 4.0,
                Margin = new Thickness(8.0, 2.0)
            };
            {
                foreach (Form.Cell item in l)
                {
                    wrapPanel.Children.Add(One(item, tight: true));
                }
                return wrapPanel;
            }
        }
        Avalonia.Controls.Grid grid = new Avalonia.Controls.Grid
        {
            ColumnDefinitions = new ColumnDefinitions(string.Join(",", l.Select(W))),
            ColumnSpacing = 4.0
        };
        for (int num = 0; num < l.Count; num++)
        {
            string kind = l[num].kind;
            Control control = ((kind == "flex" || kind == "space") ? new Border() : One(l[num], tight: true));
            if (l[num].width > 0f)
            {
                control.MinWidth = Math.Min(l[num].width, 160f);
                kind = l[num].kind;
                if (!(kind == "button") && !(kind == "toggle"))
                {
                    control.MaxWidth = Math.Max(48.0, (double)l[num].width * S.Scale);
                }
            }
            Avalonia.Controls.Grid.SetColumn(control, num);
            grid.Children.Add(control);
        }
        return grid;
        static string Px(float v)
        {
            return Math.Max(0f, v).ToString(CultureInfo.InvariantCulture);
        }
        string W(Form.Cell c)
        {
            if (!(c.kind == "flex"))
            {
                if (!(c.kind == "space"))
                {
                    if (!(c.width > 0f))
                    {
                        if (!any && (!(c.kind == "button") || c.wide) && (!(c.kind == "label") || !l.Any((Form.Cell x) =>
                        {
                            string kind2 = x.kind;
                            return kind2 == "value" || kind2 is "slider" or "minmax" || kind2 == "popup";
                        })))
                        {
                            return "*";
                        }
                        return "Auto";
                    }
                    return "Auto";
                }
                return Px(Convert.ToSingle(c.value));
            }
            return "*";
        }
    }

    private Control One(Form.Cell c, bool tight)
    {
        Control control = Make(c, tight);
        if (c.depth > 0)
        {
            control.Margin = new Thickness(control.Margin.Left + (double)(c.depth * 12), control.Margin.Top, control.Margin.Right, control.Margin.Bottom);
        }
        if (!c.on)
        {
            control.IsEnabled = false;
            control.Opacity = 0.5;
        }
        if (c.tip != "")
        {
            ToolTip.SetTip(control, c.tip);
        }
        return control;
    }

    private Control Make(Form.Cell c, bool tight)
    {
        string id = c.id;
        switch (c.kind)
        {
        case "v":
        {
            StackPanel stackPanel3 = new StackPanel();
            Fill(stackPanel3, c.kids);
            return stackPanel3;
        }
        case "box":
        {
            StackPanel stackPanel4 = new StackPanel();
            if (c.label != "")
            {
                stackPanel4.Children.Add(new Border
                {
                    Padding = new Thickness(8.0, 2.0),
                    Child = Ui.Text(c.label, 14.0, null, wrap: true, FontWeight.DemiBold)
                });
            }
            Fill(stackPanel4, c.kids);
            return new Border
            {
                Background = C.Raised,
                CornerRadius = new CornerRadius(6.0),
                Padding = new Thickness(4.0, 6.0),
                Margin = new Thickness(8.0, 4.0),
                Child = stackPanel4
            };
        }
        case "h":
            return Side(c.kids);
        case "hbox":
            return new Border
            {
                Background = C.Raised,
                CornerRadius = new CornerRadius(6.0),
                Padding = new Thickness(4.0, 4.0),
                Margin = new Thickness(8.0, 4.0),
                Child = Side(c.kids)
            };
        case "label":
        {
            double size;
            if (c.text.Contains("size18"))
            {
                size = 18.0;
            }
            else if (c.text.Contains("size10"))
            {
                size = 11.5;
            }
            else
            {
                size = ((c.text.Contains("size") && int.TryParse(c.text.Split("size")[1].Split(' ')[0], out var result)) ? Math.Clamp((double)result * 1.15, 11.0, 34.0) : 14.0);
            }
            if (c.image != null)
            {
                return Pic(c, 48.0);
            }
            TextBlock textBlock = Ui.Text(c.label, size, (c.text.Contains("Mini") || c.text.Contains("mini")) ? C.Dim : Tint(c, C.Text), wrap: true, c.text.Contains("bold") ? FontWeight.DemiBold : FontWeight.Normal);
            textBlock.TextWrapping = TextWrapping.Wrap;
            textBlock.Margin = (tight ? new Thickness(4.0, 0.0) : new Thickness(12.0, 4.0));
            textBlock.VerticalAlignment = VerticalAlignment.Center;
            if (c.text.Contains("center"))
            {
                textBlock.TextAlignment = Avalonia.Media.TextAlignment.Center;
            }
            return textBlock;
        }
        case "pair":
        {
            TextBlock t2 = Ui.Text(c.text);
            t2.TextWrapping = TextWrapping.Wrap;
            t2.VerticalAlignment = VerticalAlignment.Center;
            live.Add(() =>
            {
                t2.Text = N().text;
            });
            return new Row(Ui.Text(c.label, 14.0, C.Dim), t2, 80.0);
        }
        case "help":
        {
            Avalonia.Controls.Grid grid2 = new Avalonia.Controls.Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*"),
                ColumnSpacing = 8.0
            };
            grid2.Children.Add(new Icon((c.text == "Error") ? "octagon-alert" : ((c.text == "Warning") ? "triangle-alert" : "info"), 20.0, (c.text == "Error") ? C.X : ((c.text == "Warning") ? C.Warn : C.Dim))
            {
                VerticalAlignment = VerticalAlignment.Top
            });
            TextBlock textBlock3 = Ui.Text(c.label, 13.5);
            textBlock3.TextWrapping = TextWrapping.Wrap;
            Avalonia.Controls.Grid.SetColumn(textBlock3, 1);
            grid2.Children.Add(textBlock3);
            return new Border
            {
                Background = C.Raised,
                CornerRadius = new CornerRadius(6.0),
                Padding = new Thickness(10.0, 8.0),
                Margin = new Thickness(8.0, 4.0),
                Child = grid2
            };
        }
        case "button":
        {
            Btn btn2 = new Btn(null, Ui.Soft(c.label), () =>
            {
                Edit(id, true);
            }, primary: false, danger: false, back: (c.text == "link") ? null : ((c.tint != Color.white) ? Paint(c.tint) : C.Raised), tip: (c.label == "") ? c.tip : null)
            {
                Margin = (tight ? new Thickness(2.0) : new Thickness(10.0, 3.0)),
                HorizontalAlignment = ((c.width > 0f || c.text == "link") ? HorizontalAlignment.Left : HorizontalAlignment.Stretch)
            };
            if (c.image != null)
            {
                btn2.Child = Pic(c, 32.0);
            }
            return btn2;
        }
        case "toggle":
        {
            Avalonia.Controls.Grid grid = new Avalonia.Controls.Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*"),
                ColumnSpacing = 6.0,
                Margin = (tight ? new Thickness(2.0, 0.0) : new Thickness(10.0, 2.0)),
                MinHeight = 48.0
            };
            string text = c.text;
            if (text != null && text.Contains("utton"))
            {
                return new Btn(null, c.label, () =>
                {
                    Edit(id, !(bool)N().value);
                }, primary: false, danger: false, null, C.Raised)
                {
                    Selected = (bool)c.value,
                    Margin = new Thickness(2.0)
                };
            }
            Control k = insp.CheckOf(() => (bool)N().value, (bool x) =>
            {
                Edit(id, x);
            }, c.label);
            live.Add(() =>
            {
                k.InvalidateVisual();
            });
            grid.Children.Add(k);
            TextBlock textBlock2 = Ui.Text(c.label);
            textBlock2.TextWrapping = TextWrapping.Wrap;
            textBlock2.VerticalAlignment = VerticalAlignment.Center;
            Avalonia.Controls.Grid.SetColumn(textBlock2, 1);
            grid.Children.Add(textBlock2);
            return grid;
        }
        case "foldout":
        {
            object value = c.value;
            bool open = value is bool && (bool)value;
            Btn btn = new Btn(open ? "chevron-down" : "chevron-right", c.label, () =>
            {
                Edit(id, !open);
            })
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Quiet = true,
                Margin = new Thickness(4.0, 2.0)
            };
            ((Panel)btn.Child).HorizontalAlignment = HorizontalAlignment.Left;
            return btn;
        }
        case "popup":
        {
            Btn b3 = null;
            b3 = new Btn("chevron-down", Ui.Soft(T2()), () =>
            {
                Form.Cell n = N();
                Ui.Menu(b3, n.options.Select((string o, int i) => new MenuItem2(o, () =>
                {
                    Edit(id, i);
                }, null, i == Convert.ToInt32(n.value))).ToArray(), c.label);
            }, primary: false, danger: false, back: C.Raised, tip: c.label);
            live.Add(() =>
            {
                b3.Label.Text = Ui.Soft(T2());
            });
            return Lab(c, b3, tight);
        }
        case "mask":
        {
            Btn b2 = null;
            b2 = new Btn("chevron-down", Ui.Soft(T()), () =>
            {
                Form.Cell cell = N();
                int v = Convert.ToInt32(cell.value);
                Ui.Menu(b2, new MenuItem2[3]
                {
                    new MenuItem2(L.T("Nothing"), () =>
                    {
                        Edit(id, 0);
                    }),
                    new MenuItem2(L.T("Everything"), () =>
                    {
                        Edit(id, -1);
                    }),
                    null
                }.Concat(cell.options.Select((string o, int i) => new MenuItem2(o, () =>
                {
                    Edit(id, v ^ (1 << i));
                }, null, (v & (1 << i)) != 0))).ToArray(), c.label);
            }, primary: false, danger: false, back: C.Raised, tip: c.label);
            live.Add(() =>
            {
                b2.Label.Text = Ui.Soft(T());
            });
            return Lab(c, b2, tight);
        }
        case "tabs":
        {
            WrapPanel w = new WrapPanel
            {
                ItemSpacing = 4.0,
                LineSpacing = 4.0,
                Margin = new Thickness(8.0, 4.0)
            };
            for (int num = 0; num < c.options.Length; num++)
            {
                int k2 = num;
                w.Children.Add(new Btn(null, c.options[num], () =>
                {
                    Edit(id, k2);
                }, primary: false, danger: false, null, C.Raised)
                {
                    Selected = (Convert.ToInt32(c.value) == num)
                });
            }
            live.Add(() =>
            {
                int num2 = Convert.ToInt32(N().value);
                for (int i = 0; i < w.Children.Count; i++)
                {
                    ((Btn)w.Children[i]).Selected = i == num2;
                }
            });
            return w;
        }
        case "area":
        case "password":
        {
            TextBox b = Ui.Input((string)c.value, (string s) =>
            {
                if (s != (string)N().value)
                {
                    Quiet(id, s);
                }
            }, null, number: false, c.kind == "area");
            if (c.kind == "area")
            {
                b.MinHeight = S.Pt(14.0) * 1.7 * 3.0 + 16.0;
                b.MaxHeight = 280.0;
            }
            else
            {
                b.PasswordChar = '•';
            }
            live.Add(() =>
            {
                if (!b.IsFocused && b.Text != (string)N().value)
                {
                    b.Text = (string)N().value;
                }
            });
            if (c.kind == "password")
            {
                return Lab(c, b, tight);
            }
            b.Margin = new Thickness(10.0, 4.0);
            return b;
        }
        case "minmax":
            return Ends(c, () => N().value is Vector2 q ? q : (Vector2)c.value, v => Quiet(id, v), tight);
        case "slider":
            { var ranged = insp.Ranged(c.label, c.type, () => N().value ?? c.value, (object v) =>
            {
                Quiet(id, v);
            }, c.min, c.max); return c.label == "" && ranged is Row rr ? rr.Bare() : ranged; }
        case "value":
            return Value(c, id, N, tight);
        case "space":
            return new Border
            {
                Height = Math.Max(0f, Convert.ToSingle(c.value))
            };
        case "flex":
            return new Border
            {
                Height = 8.0
            };
        case "progress":
        {
            TextBlock t = Ui.Text(c.label, 13.0);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.VerticalAlignment = VerticalAlignment.Center;
            Border bar = new Border
            {
                Background = C.Accent,
                HorizontalAlignment = HorizontalAlignment.Left,
                CornerRadius = new CornerRadius(4.0)
            };
            Avalonia.Controls.Grid g = new Avalonia.Controls.Grid
            {
                MinHeight = 28.0,
                Margin = new Thickness(10.0, 4.0),
                Background = C.Raised,
                ClipToBounds = true,
                Children = 
                {
                    (Control)bar,
                    (Control)t
                }
            };
            void P() => bar.Width = g.Bounds.Width * Mathf.Clamp01(Convert.ToSingle(N().value));
            g.SizeChanged += (object? _, SizeChangedEventArgs _) =>
            {
                P();
            };
            live.Add(() =>
            {
                P();
                t.Text = N().label;
            });
            return g;
        }
        case "image":
            return Pic(c, (c.max > 0f) ? c.max : 160f);
        case "line":
            return new Border
            {
                Height = 2.0,
                Background = Paint(c.tint),
                Margin = new Thickness(10.0, 4.0)
            };
        case "default":
        {
            StackPanel stackPanel2 = new StackPanel();
            insp.Plain(stackPanel2, (Object[])c.target);
            return stackPanel2;
        }
        case "field":
        {
            StackPanel stackPanel = new StackPanel();
            insp.Plain(stackPanel, (Object[])c.target, c.field);
            return stackPanel;
        }
        default:
            return new Border();
        }
        Form.Cell N()
        {
            return now.GetValueOrDefault(id) ?? c;
        }
        string T()
        {
            Form.Cell cell = N();
            int v = Convert.ToInt32(cell.value);
            if (v != 0)
            {
                if (v != -1)
                {
                    return string.Join(", ", cell.options.Where((string _, int i) => (v & (1 << i)) != 0));
                }
                return L.T("Everything");
            }
            return L.T("Nothing");
        }
        string T2()
        {
            Form.Cell cell = N();
            int num2 = Convert.ToInt32(cell.value);
            if (num2 < 0 || num2 >= cell.options.Length)
            {
                return "—";
            }
            return cell.options[num2];
        }
    }

    private void Quiet(string id, object v)
    {
        if (free != null) { free.Edit(id, v); return; }
        Scripted.Guard(label, Run);
        main.View.Redraw();
        if (!later)
        {
            later = true;
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                later = false;
                Show();
            }, DispatcherPriority.Background);
        }
        if (now.TryGetValue(id, out var value))
        {
            value.value = v;
        }
        void Run()
        {
            try
            {
                form.Run(gui, id, v);
            }
            catch (ExitGUIException)
            {
            }
        }
    }

    private Control Value(Form.Cell c, string id, Func<Form.Cell> N, bool tight)
    {
        Type t = c.type ?? typeof(string);
        if (!(t == typeof(double)))
        {
            _ = t == typeof(long);
        }
        Control control = insp.Value(c.label, t, Get, (object v) =>
        {
            Quiet(id, v);
        });
        if (c.label == "" && control is Row row)
        {
            return row.Bare();
        }
        return control;
        object Get()
        {
            object obj = N().value;
            if (obj == null)
            {
                if (!typeof(Object).IsAssignableFrom(t))
                {
                    return Field.New(t);
                }
                obj = null;
            }
            return obj;
        }
    }

    /// A line with two ends. With a name there are also two numbers.
    private Control Ends(Form.Cell c, Func<Vector2> get, Action<object> set, bool tight)
    {
        var slide = new Slide2(c.min, c.max, get, v => set(v), () => { }, () => { }); live.Add(slide.InvalidateVisual);
        if (string.IsNullOrEmpty(c.label)) return new Border { Child = slide, Margin = tight ? new Thickness(2.0) : new Thickness(10.0, 2.0) };
        NumBox One(int i) { var n = new NumBox(null, C.Dim, () => get()[i], x => { var v = get(); v[i] = Mathf.Clamp((float)x, i == 0 ? c.min : v.x, i == 0 ? v.y : c.max); set(v); }, () => { }, () => { }) { Title = c.label + "  " + L.T(i == 0 ? "From" : "To") }; live.Add(n.Refresh); return n; }
        var g = new Avalonia.Controls.Grid { ColumnDefinitions = new ColumnDefinitions("62,*,62"), ColumnSpacing = 2, FlowDirection = FlowDirection.LeftToRight }; var a = One(0); var b = One(1); Avalonia.Controls.Grid.SetColumn(slide, 1); Avalonia.Controls.Grid.SetColumn(b, 2); g.Children.Add(a); g.Children.Add(slide); g.Children.Add(b); slide.MinWidth = 60;
        return new Row(Ui.Text(c.label, 14.0, C.Dim), g, 200.0);
    }

    private Control Lab(Form.Cell c, Control e, bool tight)
    {
        if (!(c.label == ""))
        {
            return new Row(Ui.Text(c.label, 14.0, C.Dim), e, 120.0);
        }
        return new Border
        {
            Child = e,
            Margin = (tight ? new Thickness(2.0) : new Thickness(10.0, 2.0))
        };
    }

    private static IBrush Paint(Color c)
    {
        return new SolidColorBrush(Avalonia.Media.Color.FromArgb((byte)(Mathf.Clamp01(c.a) * 255f), (byte)(Mathf.Clamp01(c.r) * 200f), (byte)(Mathf.Clamp01(c.g) * 200f), (byte)(Mathf.Clamp01(c.b) * 200f)));
    }

    private static IBrush Tint(Form.Cell c, IBrush d)
    {
        if (!(c.tint == Color.white))
        {
            return Picker.Brush(c.tint, a: false);
        }
        return d;
    }

    private static Control Pic(Form.Cell c, double h)
    {
        try
        {
            if (c.image is Texture2D { isHdr: false } texture2D)
            {
                using MemoryStream stream = new MemoryStream(Thumbs.Png(texture2D));
                return new Image
                {
                    Source = new Bitmap(stream),
                    MaxHeight = h,
                    Stretch = Stretch.Uniform,
                    Margin = new Thickness(4.0)
                };
            }
        }
        catch (Exception)
        {
        }
        return new Icon("image", 24.0, C.Dim);
    }
}

internal static class RagdollSheet
{
    private static string Say(string p)
    {
        (string, string)[] array = new (string, string)[3]
        {
            (" is not chosen", "{0} is not chosen"),
            (" has to be under ", "{0} has to be under {1}"),
            (" are the same bone", "{0} and {1} are the same bone")
        };
        for (int i = 0; i < array.Length; i++)
        {
            (string, string) tuple = array[i];
            string item = tuple.Item1;
            string item2 = tuple.Item2;
            int num = p.IndexOf(item);
            if (num >= 0)
            {
                if (item == " are the same bone")
                {
                    string[] array2 = p.Substring(0, num).Split(" and ");
                    return L.F(item2, L.T(array2[0]), L.T(array2[1]));
                }
                return L.F(item2, L.T(p.Substring(0, num)), L.T(p.Substring(num + item.Length)));
            }
        }
        return p;
    }

    public static void Open(Main m)
    {
        GameObject active = EditorState.Active;
        Animator animator = null;
        Transform transform = active?.transform;
        while (transform != null && animator == null)
        {
            animator = transform.GetComponent<Animator>();
            transform = transform.parent;
        }
        if ((object)animator == null)
        {
            animator = active?.GetComponentInChildren<Animator>();
        }
        Ragdoll r = Ragdoll.From(animator);
        StackPanel list = new StackPanel
        {
            Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
        };
        TextBlock warn = Ui.Text("", 13.0, C.Warn);
        warn.Margin = new Thickness(12.0, 6.0);
        Btn ok = null;
        TextBlock textBlock = Ui.Text(L.T((animator != null && animator.isHuman) ? "The bones were taken from the figure. Change any that is wrong." : "Choose the bones of the figure. A figure whose rig is Humanoid fills them by itself."), 13.0, C.Dim);
        textBlock.Margin = new Thickness(12.0, 6.0);
        list.Children.Add(textBlock);
        list.Children.Add(warn);
        Bone("Pelvis", () => r.pelvis, (Transform v) =>
        {
            r.pelvis = v;
        });
        Bone("Left Hips", () => r.leftHips, (Transform v) =>
        {
            r.leftHips = v;
        });
        Bone("Left Knee", () => r.leftKnee, (Transform v) =>
        {
            r.leftKnee = v;
        });
        Bone("Left Foot", () => r.leftFoot, (Transform v) =>
        {
            r.leftFoot = v;
        });
        Bone("Right Hips", () => r.rightHips, (Transform v) =>
        {
            r.rightHips = v;
        });
        Bone("Right Knee", () => r.rightKnee, (Transform v) =>
        {
            r.rightKnee = v;
        });
        Bone("Right Foot", () => r.rightFoot, (Transform v) =>
        {
            r.rightFoot = v;
        });
        Bone("Left Arm", () => r.leftArm, (Transform v) =>
        {
            r.leftArm = v;
        });
        Bone("Left Elbow", () => r.leftElbow, (Transform v) =>
        {
            r.leftElbow = v;
        });
        Bone("Right Arm", () => r.rightArm, (Transform v) =>
        {
            r.rightArm = v;
        });
        Bone("Right Elbow", () => r.rightElbow, (Transform v) =>
        {
            r.rightElbow = v;
        });
        Bone("Middle Spine", () => r.middleSpine, (Transform v) =>
        {
            r.middleSpine = v;
        });
        Bone("Head", () => r.head, (Transform v) =>
        {
            r.head = v;
        });
        list.Children.Add(m.Insp.Value(L.T("Total Mass"), typeof(float), () => r.totalMass, (object o) =>
        {
            r.totalMass = Mathf.Max(0.1f, (float)o);
        }));
        ok = new Btn("check", L.T("Create"), () =>
        {
            if (r.Problem == null)
            {
                EditorState.Do(L.T("Ragdoll"), r.Build);
                Ui.Back();
                Ui.Toast(L.T("The ragdoll is ready. Turn its Animator off to let it fall."));
            }
        }, primary: true);
        Look();
        Ui.Sheet(L.T("Ragdoll"), Ui.Scroll(list), new Btn[1] { ok }, tall: true);
        void Bone(string n, Func<Transform> get, Action<Transform> set)
        {
            list.Children.Add(m.Insp.Value(L.T(n), typeof(Transform), () => get(), (object o) =>
            {
                set(o as Transform);
                Look();
            }));
        }
        void Look()
        {
            string problem = r.Problem;
            warn.Text = ((problem == null) ? "" : Say(problem));
            warn.IsVisible = problem != null;
            if (ok != null)
            {
                ok.Off = problem != null;
            }
        }
    }
}

internal sealed class SceneWords : Control
{
    private readonly SceneView v;

    private int had;

    public SceneWords(SceneView view)
    {
        v = view;
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
        v.Frame += () =>
        {
            int count = Handles.labels.Count;
            if (count > 0 || had > 0)
            {
                InvalidateVisual();
            }
            had = count;
        };
    }

    public override void Render(DrawingContext d)
    {
        if (v.Game || v.Preview != null)
        {
            return;
        }
        (Vector3, string, Color)[] array = Handles.labels.ToArray();
        for (int i = 0; i < array.Length; i++)
        {
            var (w, t, color) = array[i];
            if (string.IsNullOrEmpty(t))
            {
                continue;
            }
            Point? point = v.Screen(w);
            if (!point.HasValue)
            {
                continue;
            }
            Point valueOrDefault = point.GetValueOrDefault();
            bool rtl;
            if (new Avalonia.Rect(Bounds.Size).Inflate(40.0).Contains(valueOrDefault))
            {
                rtl = t.Any((char x) => x >= '\u0590' && x < '\u0900');
                FormattedText text = F(new SolidColorBrush(Avalonia.Media.Color.FromArgb((byte)(Math.Clamp(color.a, 0f, 1f) * 255f), (byte)(Math.Clamp(color.r, 0f, 1f) * 255f), (byte)(Math.Clamp(color.g, 0f, 1f) * 255f), (byte)(Math.Clamp(color.b, 0f, 1f) * 255f))));
                d.DrawText(F(C.Hex("#CC101215")), new Point(valueOrDefault.X + 1.0, valueOrDefault.Y + 1.0));
                d.DrawText(text, valueOrDefault);
            }
            FormattedText F(IBrush b)
            {
                return new FormattedText(t, CultureInfo.CurrentUICulture, rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight, new Typeface(C.Font), S.Pt(13.0), b);
            }
        }
    }
}

internal sealed class TableInspector : StackPanel
{
    private readonly Main main;

    private readonly LocalizationTableCollection t;

    private readonly StackPanel rows = new StackPanel();

    private string find = "";

    private int page;

    private const int Many = 25;

    private static string only;

    private readonly WrapPanel langs = new WrapPanel
    {
        ItemSpacing = 6.0,
        LineSpacing = 6.0,
        Margin = new Thickness(12.0, 4.0)
    };

    public TableInspector(Main m, LocalizationTableCollection x)
    {
        TableInspector tableInspector = this;
        main = m;
        t = x;
        WrapPanel wrapPanel = new WrapPanel
        {
            ItemSpacing = 6.0,
            LineSpacing = 6.0,
            Margin = new Thickness(12.0, 6.0)
        };
        wrapPanel.Children.Add(new Btn("plus", L.T("Add row"), Add, primary: true));
        LocalizationTableCollection localizationTableCollection = t;
        StringTableCollection s = localizationTableCollection as StringTableCollection;
        if ((object)s != null)
        {
            wrapPanel.Children.Add(new Btn("import", L.T("Read CSV"), () =>
            {
                tableInspector.Read(s);
            }, primary: false, danger: false, null, C.Raised));
            wrapPanel.Children.Add(new Btn("save", L.T("Write CSV"), () =>
            {
                tableInspector.Write(s);
            }, primary: false, danger: false, null, C.Raised));
        }
        else
        {
            AssetTableCollection at = (AssetTableCollection)t;
            Btn kind = null;
            kind = new Btn("chevron-down", L.T(at.assetType), () =>
            {
                Ui.Menu(kind, AssetTableCollection.Kinds.Select(((string name, Type type) k) => new MenuItem2(L.T(k.name), () =>
                {
                    at.assetType = k.name;
                    kind.Label.Text = L.T(k.name);
                    tableInspector.Save();
                    tableInspector.Rows();
                }, (at.assetType == k.name) ? "check" : null)).ToArray(), L.T("Kind of files"));
            }, primary: false, danger: false, null, C.Raised);
            wrapPanel.Children.Add(kind);
        }
        Children.Add(langs);
        Children.Add(wrapPanel);
        TextBox q = Ui.Input("", null, L.T("Search"));
        q.Margin = new Thickness(12.0, 4.0);
        q.TextChanged += (object? _, TextChangedEventArgs _) =>
        {
            if (!(tableInspector.find == q.Text))
            {
                tableInspector.find = q.Text ?? "";
                tableInspector.page = 0;
                tableInspector.Rows();
            }
        };
        Children.Add(q);
        Children.Add(rows);
        Langs();
        Rows();
    }

    private void Save()
    {
        Project.Current.SaveAsset(t);
        LocalizationSettings.Refresh();
    }

    private new static string Name(string code)
    {
        try
        {
            CultureInfo cultureInfo = CultureInfo.GetCultureInfo(code);
            return (L.Lang == "ar") ? cultureInfo.NativeName : cultureInfo.EnglishName;
        }
        catch (CultureNotFoundException)
        {
            return code;
        }
    }

    private void Langs()
    {
        langs.Children.Clear();
        if (only != null && !t.locales.Contains(only))
        {
            only = null;
        }
        langs.Children.Add(new Btn(null, L.T("All languages"), () =>
        {
            only = null;
            Langs();
            Rows();
        })
        {
            Selected = (only == null)
        });
        foreach (string locale in t.locales)
        {
            string k = locale;
            langs.Children.Add(new Btn(null, Name(locale), () =>
            {
                if (only != k)
                {
                    only = k;
                    Langs();
                    Rows();
                }
                else
                {
                    Ui.Menu(null, new MenuItem2[3]
                    {
                        new MenuItem2(L.T("Show only this language"), () =>
                        {
                        }, "check", Checked: true),
                        new MenuItem2(L.T("Speak it in the game"), () =>
                        {
                            LocalizationSettings.SelectedLocale = new Locale(k);
                            Ui.Toast(Name(k));
                        }, "play"),
                        new MenuItem2(L.T("Remove the language"), async () =>
                        {
                            if (await Ui.Confirm(L.F("Remove {0}?", Name(k)), L.T("Its words in this table will be deleted."), L.T("Delete"), danger: true))
                            {
                                t.RemoveLocale(k);
                                Save();
                                Langs();
                                Rows();
                            }
                        }, "trash-2", Checked: false, t.locales.Count < 2, Danger: true)
                    }, Name(k));
                }
            })
            {
                Selected = (only == k)
            });
        }
        langs.Children.Add(new Btn("plus", null, NewLang, primary: false, danger: false, L.T("Add a language")));
    }

    private void NewLang()
    {
        string[] array = new string[16]
        {
            "ar", "en", "fr", "es", "de", "tr", "pt", "ru", "zh-Hans", "ja",
            "ko", "hi", "ur", "fa", "id", "it"
        };
        IEnumerable<string> first = from c in CultureInfo.GetCultures(CultureTypes.NeutralCultures)
            where c.Name != ""
            select c.Name;
        Picker.List(L.T("Add a language"), (from c in array.Concat(from x in first.Except(array)
                orderby x
                select x)
            where !t.locales.Contains(c)
            select ((string, string c, string, Action))(Name(c), c: c, "globe", () =>
            {
                t.AddLocale(c);
                Save();
                Langs();
                Rows();
            })).ToList());
    }

    private async void Add()
    {
        string text = await Ui.Ask(L.T("Name of the row"), "", L.T("Create"));
        if (!string.IsNullOrWhiteSpace(text))
        {
            text = text.Trim();
            if (t is StringTableCollection stringTableCollection)
            {
                stringTableCollection.AddEntry(text);
            }
            else
            {
                ((AssetTableCollection)t).AddEntry(text);
            }
            Save();
            find = "";
            page = (t.Count - 1) / 25;
            Rows();
        }
    }

    private async void Read(StringTableCollection s)
    {
        _ = 2;
        try
        {
            IReadOnlyList<IStorageFile> readOnlyList = await TopLevel.GetTopLevel(this).StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions());
            if (readOnlyList.Count != 0)
            {
                using StreamReader r = new StreamReader(await readOnlyList[0].OpenReadAsync());
                int num = s.FromCsv(await r.ReadToEndAsync());
                Save();
                Langs();
                Rows();
                Ui.Toast(L.F("{0} rows were read", num));
            }
        }
        catch (Exception ex)
        {
            Ui.Toast(ex.Message);
        }
    }

    private async void Write(StringTableCollection s)
    {
        _ = 4;
        try
        {
            IStorageFile storageFile = await TopLevel.GetTopLevel(this).StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                SuggestedFileName = t.name + ".csv",
                DefaultExtension = "csv"
            });
            if (storageFile != null)
            {
                await using Stream o = await storageFile.OpenWriteAsync();
                await o.WriteAsync(Encoding.UTF8.GetPreamble());
                await o.WriteAsync(Encoding.UTF8.GetBytes(s.ToCsv()));
                Ui.Toast(L.T("Saved"));
            }
        }
        catch (Exception ex)
        {
            Ui.Toast(ex.Message);
        }
    }

    private void Rows()
    {
        rows.Children.Clear();
        if (t.Count == 0)
        {
            TextBlock textBlock = Ui.Text(L.T("A row is one sentence of the game with its words in every language. Add the first one."), 13.0, C.Dim);
            textBlock.Margin = new Thickness(12.0, 8.0);
            rows.Children.Add(textBlock);
            return;
        }
        List<int> list = Enumerable.Range(0, t.Count).Where(Hit).ToList();
        int num = Math.Max(1, (list.Count + 25 - 1) / 25);
        page = Math.Clamp(page, 0, num - 1);
        foreach (int item in list.Skip(page * 25).Take(25))
        {
            rows.Children.Add(Card(item));
        }
        if (num > 1)
        {
            StackPanel stackPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Spacing = 8.0
            };
            stackPanel.Children.Add(new Btn("chevron-left", null, () =>
            {
                page--;
                Rows();
            }, primary: false, danger: false, L.T("Previous"))
            {
                Off = (page == 0)
            });
            TextBlock textBlock2 = Ui.Text($"{page + 1} / {num}");
            textBlock2.VerticalAlignment = VerticalAlignment.Center;
            stackPanel.Children.Add(textBlock2);
            stackPanel.Children.Add(new Btn("chevron-right", null, () =>
            {
                page++;
                Rows();
            }, primary: false, danger: false, L.T("Next"))
            {
                Off = (page >= num - 1)
            });
            rows.Children.Add(stackPanel);
        }
        bool Hit(int i)
        {
            if (!(find == "") && !t.KeyAt(i).Contains(find, StringComparison.OrdinalIgnoreCase))
            {
                if (t is StringTableCollection stringTableCollection)
                {
                    return stringTableCollection.entries[i].texts.Any((string w) => w?.Contains(find, StringComparison.OrdinalIgnoreCase) ?? false);
                }
                return false;
            }
            return true;
        }
    }

    private Control Card(int i)
    {
        StackPanel stackPanel = new StackPanel
        {
            Spacing = 4.0
        };
        Avalonia.Controls.Grid grid = new Avalonia.Controls.Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto")
        };
        TextBox textBox = Ui.Input(t.KeyAt(i), (string v) =>
        {
            v = v.Trim();
            if (!(v == "") && !(v == t.KeyAt(i)))
            {
                if (Enumerable.Range(0, t.Count).Any((int num2) => num2 != i && t.KeyAt(num2) == v))
                {
                    Ui.Toast(L.T("Another row has this name"));
                }
                else
                {
                    if (t is StringTableCollection stringTableCollection2)
                    {
                        stringTableCollection2.entries[i].key = v;
                    }
                    else
                    {
                        ((AssetTableCollection)t).entries[i].key = v;
                    }
                    Save();
                }
            }
        }, L.T("Name of the row"));
        textBox.FlowDirection = FlowDirection.LeftToRight;
        textBox.FontWeight = FontWeight.DemiBold;
        grid.Children.Add(textBox);
        Btn btn = new Btn("trash-2", null, () =>
        {
            if (t is StringTableCollection stringTableCollection2)
            {
                stringTableCollection2.entries.RemoveAt(i);
            }
            else
            {
                ((AssetTableCollection)t).entries.RemoveAt(i);
            }
            Save();
            Rows();
        }, primary: false, danger: false, L.T("Delete"));
        Avalonia.Controls.Grid.SetColumn(btn, 1);
        grid.Children.Add(btn);
        stackPanel.Children.Add(grid);
        for (int num = 0; num < t.locales.Count; num++)
        {
            int k = num;
            string text = t.locales[num];
            if (only != null && only != text)
            {
                continue;
            }
            if (t is StringTableCollection stringTableCollection)
            {
                StringTableEntry e = stringTableCollection.entries[i];
                while (e.texts.Count <= k)
                {
                    e.texts.Add("");
                }
                TextBox textBox2 = Ui.Input(e.texts[k], (string v) =>
                {
                    if (!(e.texts[k] == v))
                    {
                        e.texts[k] = v;
                        Save();
                    }
                }, Name(text), number: false, multi: true);
                textBox2.FlowDirection = (new Locale(text).RightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight);
                stackPanel.Children.Add(new Row(Ui.Text(Name(text), 13.0, C.Dim), textBox2, 200.0));
            }
            else
            {
                AssetTableEntry e2 = ((AssetTableCollection)t).entries[i];
                while (e2.assets.Count <= k)
                {
                    e2.assets.Add(null);
                }
                stackPanel.Children.Add(main.Insp.Value(Name(text), ((AssetTableCollection)t).AssetType, () => e2.assets[k], (object o) =>
                {
                    e2.assets[k] = o as Object;
                    Save();
                }));
            }
        }
        return new Border
        {
            Child = stackPanel,
            Background = C.Raised,
            CornerRadius = new CornerRadius(10.0),
            Padding = new Thickness(8.0),
            Margin = new Thickness(10.0, 5.0)
        };
    }
}

internal sealed class ClipBar : Control
{
    private readonly ClipSettings c;

    private readonly float len;

    private readonly Func<float> now;

    private readonly Action<float> seek;

    private readonly Action done;

    private readonly float[] fit;

    private int grab = -1;

    private readonly DispatcherTimer t;

    private const double Pad = 16.0;

    private readonly AnimationClip whole;

    private readonly string hip;

    private float End
    {
        get
        {
            if (!(c.end > c.start))
            {
                return len;
            }
            return c.end;
        }
    }

    public ClipBar(ClipSettings c, float len, AnimationClip whole, string hip, Func<float> now, Action<float> seek, Action done)
    {
        ClipBar clipBar = this;
        this.c = c;
        this.len = Math.Max(0.001f, len);
        this.now = now;
        this.seek = seek;
        this.done = done;
        Height = 92.0 * Math.Min(1.3, S.Scale);
        FlowDirection = FlowDirection.LeftToRight;
        Margin = new Thickness(4.0, 2.0);
        Cursor = new Avalonia.Input.Cursor(StandardCursorType.SizeWestEast);
        this.whole = whole;
        this.hip = hip;
        fit = new float[72];
        AutomationProperties.SetName(this, L.T("Clip range"));
        t = new DispatcherTimer(TimeSpan.FromMilliseconds(60L), DispatcherPriority.Background, (object? _, EventArgs _) =>
        {
            if (now() >= 0f)
            {
                clipBar.InvalidateVisual();
            }
        });
        AttachedToVisualTree += (object? _, VisualTreeAttachmentEventArgs _) =>
        {
            clipBar.t.Start();
        };
        DetachedFromVisualTree += (object? _, VisualTreeAttachmentEventArgs _) =>
        {
            clipBar.t.Stop();
        };
        Fit();
    }

    private void Fit()
    {
        for (int i = 0; i < fit.Length; i++)
        {
            fit[i] = ((whole == null) ? 99f : whole.LoopGap(hip, c.start, len * (float)i / (float)(fit.Length - 1)).pose);
        }
    }

    private double X(float v)
    {
        return 16.0 + (double)(v / len) * (Bounds.Width - 32.0);
    }

    private float V(double x)
    {
        return Mathf.Clamp((float)((x - 16.0) / Math.Max(1.0, Bounds.Width - 32.0)) * len, 0f, len);
    }

    public override void Render(DrawingContext g)
    {
        double width = Bounds.Width;
        double height = Bounds.Height;
        double num = S.Pt(12.0) * 1.7 + 4.0;
        double num2 = height - 14.0;
        g.FillRectangle(C.Clear, new Avalonia.Rect(Bounds.Size));
        g.DrawRectangle(C.Field, null, new RoundedRect(new Avalonia.Rect(8.0, num, width - 32.0 + 16.0, num2 - num), 6.0));
        double num3 = X(c.start);
        double num4 = X(End);
        g.FillRectangle(C.Raised, new Avalonia.Rect(num3, num, Math.Max(1.0, num4 - num3), num2 - num));
        double num5 = (width - 32.0) / (double)(fit.Length - 1);
        for (int i = 0; i < fit.Length; i++)
        {
            double num6 = 16.0 + num5 * (double)i;
            IBrush brush;
            if (fit[i] <= 6f)
            {
                brush = C.Accent;
            }
            else
            {
                brush = ((fit[i] <= 18f) ? C.Warn : C.Hex("#5A3B3B"));
            }
            g.FillRectangle(brush, new Avalonia.Rect(num6 - num5 / 2.0, num2 + 4.0, num5 + 0.5, 6.0));
        }
        float num7 = 1f;
        float[] array = new float[10] { 0.05f, 0.1f, 0.25f, 0.5f, 1f, 2f, 5f, 10f, 30f, 60f };
        for (int j = 0; j < array.Length; j++)
        {
            if ((double)((num7 = array[j]) / len) * (width - 32.0) >= S.Pt(12.0) * 4.0)
            {
                break;
            }
        }
        for (float num8 = 0f; num8 <= len + 0.0001f; num8 += num7)
        {
            double num9 = X(num8);
            g.DrawLine(new Pen(C.Dim), new Point(num9, num - 5.0), new Point(num9, num));
            FormattedText formattedText = new FormattedText(num8.ToString("0.##", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(C.Font), S.Pt(12.0), C.Dim);
            g.DrawText(formattedText, new Point(Math.Clamp(num9 - formattedText.Width / 2.0, 0.0, width - formattedText.Width), 0.0));
        }
        double[] array2 = new double[2] { num3, num4 };
        foreach (double num10 in array2)
        {
            g.DrawLine(new Pen(C.Accent, 3.0), new Point(num10, num), new Point(num10, num2));
            g.DrawRectangle(C.Accent, null, new RoundedRect(new Avalonia.Rect(num10 - 7.0, (num + num2) / 2.0 - 13.0, 14.0, 26.0), 5.0));
        }
        float num11 = now();
        if (num11 >= 0f)
        {
            g.DrawLine(new Pen(Brushes.White, 2.0), new Point(X(num11), num - 4.0), new Point(X(num11), num2));
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        double x = e.GetPosition(this).X;
        double num = Math.Abs(x - X(c.start));
        double num2 = Math.Abs(x - X(End));
        grab = ((Math.Min(num, num2) > 26.0) ? 2 : ((!(num < num2) && (num != num2 || !(x < X(c.start)))) ? 1 : 0));
        e.Pointer.Capture(this);
        e.Handled = true;
        Move(x);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (grab >= 0)
        {
            e.Handled = true;
            Move(e.GetPosition(this).X);
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        Stop();
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        Stop();
    }

    private void Move(double x)
    {
        float num = V(x);
        float num2 = Math.Min(len * 0.5f, 0.02f);
        if (grab == 2)
        {
            seek(Mathf.Clamp(num, c.start, End));
        }
        else if (grab == 0)
        {
            c.end = End;
            c.start = MathF.Round(Mathf.Min(num, c.end - num2) * 1000f) / 1000f;
            Fit();
        }
        else
        {
            c.end = MathF.Round(Mathf.Max(num, c.start + num2) * 1000f) / 1000f;
        }
        InvalidateVisual();
    }

    private void Stop()
    {
        int num = grab;
        grab = -1;
        if (num == 0 || num == 1)
        {
            done();
        }
    }
}
