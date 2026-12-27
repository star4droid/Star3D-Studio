using Star3D.EventSystems;
using Star3D.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using TMPro;

namespace Star3D.UIElements;

public enum ScrollViewMode
{
    Vertical,
    Horizontal,
    VerticalAndHorizontal
}

public enum Wrap
{
    NoWrap,
    Wrap,
    WrapReverse
}

public struct StyleFont
{
    internal bool set;

    public Font value;

    public static implicit operator StyleFont(Font f)
    {
        return new StyleFont
        {
            set = true,
            value = f
        };
    }
}

public sealed class UQueryBuilder<T>(List<T> l) where T : VisualElement
{
    public List<T> ToList()
    {
        return l;
    }

    public UQueryBuilder<T> ForEach(Action<T> f)
    {
        foreach (T item in l)
        {
            f(item);
        }
        return this;
    }

    public T First()
    {
        return l.FirstOrDefault();
    }

    public T Last()
    {
        return l.LastOrDefault();
    }

    public T AtIndex(int i)
    {
        return l[i];
    }

    public UQueryBuilder<T> Where(Func<T, bool> f)
    {
        return new UQueryBuilder<T>(l.Where(f).ToList());
    }
}

public class Button : TextElement
{
    public event Action clicked;

    public Button()
    {
        focusable = true;
    }

    public Button(Action a)
        : this()
    {
        clicked += a;
    }

    private protected override void Own(EventBase e)
    {
        if (e is ClickEvent && enabledInHierarchy)
        {
            clicked?.Invoke();
        }
    }
}

public struct Length(float v, LengthUnit u = LengthUnit.Pixel)
{
    public float value = v;

    public LengthUnit unit = u;

    public static Length Percent(float v)
    {
        return new Length(v, LengthUnit.Percent);
    }

    public static implicit operator Length(float v)
    {
        return new Length(v);
    }
}

public sealed class ChangeEvent<T> : EventBase
{
    public T previousValue;

    public T newValue;

    public static ChangeEvent<T> GetPooled(T a, T b)
    {
        return new ChangeEvent<T>
        {
            previousValue = a,
            newValue = b
        };
    }
}

public sealed class VisualTreeAsset : Asset
{
    internal string source = "";

    internal Func<string, Asset> find;

    public string problem;

    private XElement root;

    private static readonly Dictionary<string, Type> kinds = new Dictionary<string, Type>();

    public static VisualTreeAsset Parse(string t, Func<string, Asset> find = null)
    {
        VisualTreeAsset visualTreeAsset = new VisualTreeAsset
        {
            source = t,
            find = find
        };
        try
        {
            visualTreeAsset.root = XDocument.Parse(t).Root;
        }
        catch (XmlException ex)
        {
            visualTreeAsset.problem = ex.Message;
        }
        return visualTreeAsset;
    }

    public TemplateContainer Instantiate()
    {
        TemplateContainer templateContainer = new TemplateContainer
        {
            templateAsset = this
        };
        CloneTree(templateContainer);
        return templateContainer;
    }

    public TemplateContainer CloneTree()
    {
        return Instantiate();
    }

    public void CloneTree(VisualElement into)
    {
        if (root == null)
        {
            return;
        }
        Dictionary<string, string> tpl = new Dictionary<string, string>();
        foreach (XElement item in root.Elements())
        {
            Make(item, into, tpl);
        }
    }

    private static Type Kind(string n)
    {
        if (kinds.Count == 0)
        {
            Type[] types = typeof(VisualElement).Assembly.GetTypes();
            foreach (Type type in types)
            {
                if (typeof(VisualElement).IsAssignableFrom(type) && !type.IsAbstract)
                {
                    kinds[type.Name] = type;
                }
            }
        }
        return Types.Every.FirstOrDefault((Type t) => typeof(VisualElement).IsAssignableFrom(t) && (t.Name == n || t.FullName == n)) ?? kinds.GetValueOrDefault(n.Substring(n.LastIndexOf('.') + 1));
    }

    private void Make(XElement x, VisualElement into, Dictionary<string, string> tpl)
    {
        string localName = x.Name.LocalName;
        switch (localName)
        {
        case "Style":
        {
            string text = A("src") ?? A("path");
            if (text != null && find?.Invoke(text) is StyleSheet item)
            {
                into.styleSheets.Add(item);
            }
            return;
        }
        case "Template":
            tpl[A("name")] = A("src") ?? A("path");
            return;
        case "Instance":
        {
            if (tpl.TryGetValue(A("template") ?? "", out var value) && find?.Invoke(value) is VisualTreeAsset visualTreeAsset)
            {
                TemplateContainer templateContainer = visualTreeAsset.Instantiate();
                templateContainer.name = A("name") ?? "";
                into.Add(templateContainer);
            }
            return;
        }
        }
        Type type = Kind(localName);
        if ((object)type == null)
        {
            Debug.LogWarning("UXML: there is no element '" + localName + "'");
            return;
        }
        VisualElement visualElement = (VisualElement)Activator.CreateInstance(type);
        foreach (XAttribute item2 in x.Attributes())
        {
            string value2 = item2.Value;
            switch (item2.Name.LocalName)
            {
            case "name":
                visualElement.name = value2;
                break;
            case "class":
            {
                string[] array = value2.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                foreach (string c in array)
                {
                    visualElement.AddToClassList(c);
                }
                break;
            }
            case "style":
                foreach (var (k, value3) in StyleSheet.Decl(value2, find, null))
                {
                    visualElement.style[k] = value3;
                }
                break;
            case "tooltip":
                visualElement.tooltip = value2;
                break;
            case "picking-mode":
                visualElement.pickingMode = ((value2 == "Ignore") ? PickingMode.Ignore : PickingMode.Position);
                break;
            default:
                visualElement.Attribute(item2.Name.LocalName, value2);
                break;
            }
        }
        into.Add(visualElement);
        foreach (XElement item3 in x.Elements())
        {
            Make(item3, visualElement, tpl);
        }
        string A(string text3)
        {
            return (string?)x.Attribute(text3);
        }
    }
}

public abstract class Manipulator
{
    private VisualElement t;

    public VisualElement target
    {
        get
        {
            return t;
        }
        set
        {
            if (t != null)
            {
                UnregisterCallbacksFromTarget();
            }
            t = value;
            if (t != null)
            {
                RegisterCallbacksOnTarget();
            }
        }
    }

    protected abstract void RegisterCallbacksOnTarget();

    protected abstract void UnregisterCallbacksFromTarget();
}

public class FloatField : TextField, INotifyValueChanged<float>
{
    public new float value
    {
        get
        {
            if (!float.TryParse(base.value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
            {
                return 0f;
            }
            return result;
        }
        set
        {
            float num = this.value;
            if (num != value)
            {
                base.SetValueWithoutNotify(value.ToString(CultureInfo.InvariantCulture));
                Send(ChangeEvent<float>.GetPooled(num, value));
            }
        }
    }

    public void SetValueWithoutNotify(float v)
    {
        base.SetValueWithoutNotify(v.ToString(CultureInfo.InvariantCulture));
    }

    private protected override void Typed(string s)
    {
        float num = value;
        base.SetValueWithoutNotify(s);
        if (value != num)
        {
            Send(ChangeEvent<float>.GetPooled(num, value));
        }
    }
}

public class ScrollView : VisualElement
{
    private readonly VisualElement body = new VisualElement();

    private Vector2 off;

    private Vector2 speed;

    private bool held;

    public ScrollViewMode mode { get; set; }

    public override VisualElement contentContainer => body ?? this;

    public Vector2 scrollOffset
    {
        get
        {
            return off;
        }
        set
        {
            off = value;
            Shift(default);
        }
    }

    public VisualElement contentViewport => this;

    public ScrollView()
        : this(ScrollViewMode.Vertical)
    {
    }

    public ScrollView(ScrollViewMode m)
    {
        mode = m;
        AddToClassList("unity-scroll-view");
        body.AddToClassList("unity-scroll-view__content");
        PutIn(0, body);
        RegisterCallback((PointerDownEvent _) =>
        {
            held = true;
            speed = default;
        });
        RegisterCallback((PointerUpEvent _) =>
        {
            held = false;
        });
        RegisterCallback((PointerMoveEvent e) =>
        {
            if (held || pressed)
            {
                Vector2 vector = -e.deltaPosition;
                Shift(vector);
                if (Time.unscaledDeltaTime > 0f)
                {
                    speed = Vector2.Lerp(speed, vector / Time.unscaledDeltaTime, 0.5f);
                }
            }
        });
    }

    internal void Shift(Vector2 d)
    {
        Vector2 vector = off + d;
        vector.x = ((mode == ScrollViewMode.Vertical) ? 0f : Mathf.Clamp(vector.x, 0f, Mathf.Max(0f, body.rect.width - rect.width)));
        vector.y = ((mode == ScrollViewMode.Horizontal) ? 0f : Mathf.Clamp(vector.y, 0f, Mathf.Max(0f, body.rect.height - rect.height)));
        if (!(vector == off) || !(d != default(Vector2)))
        {
            off = vector;
            body.style.translate = -off;
        }
    }

    internal void Glide(float dt)
    {
        if (!held && !(speed.sqrMagnitude < 25f))
        {
            Shift(speed * dt);
            speed *= MathF.Exp(-4f * dt);
        }
    }

    public void ScrollTo(VisualElement e)
    {
        scrollOffset = new Vector2(off.x, e.rect.y - body.rect.y);
    }

    internal override void Attribute(string k, string v)
    {
        if (k == "mode")
        {
            mode = Enum.Parse<ScrollViewMode>(v);
        }
        else
        {
            base.Attribute(k, v);
        }
    }
}

public enum Overflow
{
    Visible,
    Hidden
}

public sealed class PointerUpEvent : PointerEventBase
{
}

public abstract class EventBase
{
    internal bool stopped;

    internal bool prevented;

    public VisualElement target { get; internal set; }

    public VisualElement currentTarget { get; internal set; }

    public bool bubbles { get; internal set; } = true;

    public void StopPropagation()
    {
        stopped = true;
    }

    public void StopImmediatePropagation()
    {
        stopped = true;
    }

    public void PreventDefault()
    {
        prevented = true;
    }
}

public enum WhiteSpace
{
    Normal,
    NoWrap
}

public interface IVisualElementScheduledItem
{
    IVisualElementScheduledItem Every(long ms);

    IVisualElementScheduledItem StartingIn(long ms);

    IVisualElementScheduledItem Until(Func<bool> f);

    void Pause();

    void Resume();
}

public sealed class StyleSheet : Asset
{
    internal sealed class Sel
    {
        public List<(char join, string type, string name, List<string> cls, List<string> pseudo)> parts = new List<(char, string, string, List<string>, List<string>)>();

        public int weight;
    }

    internal readonly List<(Sel s, Dictionary<string, object> d)> rules = new List<(Sel, Dictionary<string, object>)>();

    internal readonly Dictionary<string, string> vars = new Dictionary<string, string>();

    public string problem;

    private static readonly CultureInfo I = CultureInfo.InvariantCulture;

    private static readonly string[] sides = new string[4] { "top", "right", "bottom", "left" };

    private static readonly string[] corners = new string[4] { "top-left", "top-right", "bottom-right", "bottom-left" };

    public static StyleSheet Parse(string t, Func<string, Asset> find = null)
    {
        StyleSheet styleSheet = new StyleSheet();
        styleSheet.Read(t, find);
        return styleSheet;
    }

    private void Read(string t, Func<string, Asset> find)
    {
        t = Regex.Replace(t, "/\\*.*?\\*/", " ", RegexOptions.Singleline);
        int num = 0;
        while (num < t.Length)
        {
            int num2 = t.IndexOf('{', num);
            if (num2 < 0)
            {
                break;
            }
            int num3 = t.IndexOf('}', num2);
            if (num3 < 0)
            {
                problem = "A } is missing";
                break;
            }
            string text = t;
            int num4 = num;
            string text2 = text.Substring(num4, num2 - num4).Trim();
            if (text2.StartsWith('@'))
            {
                text2 = text2.Substring(text2.LastIndexOf(';') + 1).Trim();
            }
            string text3 = t;
            num4 = num2 + 1;
            Dictionary<string, object> item = Decl(text3.Substring(num4, num3 - num4), find, vars, text2.Contains(":root"));
            string[] array = text2.Split(',');
            foreach (string text4 in array)
            {
                if (text4.Trim() != "")
                {
                    Sel sel = Of(text4.Trim());
                    if (sel != null)
                    {
                        rules.Add((sel, item));
                    }
                }
            }
            num = num3 + 1;
        }
    }

    private static Sel Of(string s)
    {
        Sel sel = new Sel();
        s = s.Replace(">", " > ");
        char item = ' ';
        string[] array = s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (string text in array)
        {
            if (text == ">")
            {
                item = '>';
                continue;
            }
            string item2 = null;
            string item3 = null;
            List<string> list = new List<string>();
            List<string> list2 = new List<string>();
            foreach (Match item4 in Regex.Matches(text, "([#.:]?)([\\w\\-*]+)"))
            {
                string value = item4.Groups[2].Value;
                switch (item4.Groups[1].Value)
                {
                case "#":
                    item3 = value;
                    sel.weight += 100;
                    continue;
                case ".":
                    list.Add(value);
                    sel.weight += 10;
                    continue;
                case ":":
                    list2.Add(value);
                    sel.weight += 10;
                    continue;
                }
                item2 = value;
                if (value != "*")
                {
                    sel.weight++;
                }
            }
            sel.parts.Add((item, item2, item3, list, list2));
            item = ' ';
        }
        if (sel.parts.Count != 0)
        {
            return sel;
        }
        return null;
    }

    internal static Dictionary<string, object> Decl(string t, Func<string, Asset> find, Dictionary<string, string> vars, bool root = false)
    {
        Dictionary<string, object> dictionary = new Dictionary<string, object>();
        string[] array = t.Split(';');
        foreach (string text in array)
        {
            int num = text.IndexOf(':');
            if (num < 0)
            {
                continue;
            }
            string text2 = text.Substring(0, num).Trim();
            string text3 = text.Substring(num + 1).Trim();
            if (text2.StartsWith("--"))
            {
                if (vars != null)
                {
                    vars[text2] = text3;
                }
            }
            else
            {
                text3 = Regex.Replace(text3, "var\\(\\s*(--[\\w-]+)\\s*(?:,\\s*([^)]*))?\\)", (Match m) => vars?.GetValueOrDefault(m.Groups[1].Value) ?? m.Groups[2].Value);
                Put(dictionary, text2, text3, find);
            }
        }
        return dictionary;
    }

    private static StyleLength Len(string v)
    {
        switch (v)
        {
        default:
        {
            Length length;
            if (!v.EndsWith('%'))
            {
                length = F(v.Replace("px", ""));
            }
            else
            {
                length = new Length(F(v.Substring(0, v.Length - 1)), LengthUnit.Percent);
            }
            return length;
        }
        case "none":
        case "initial":
            return StyleKeyword.None;
        case "auto":
            return StyleKeyword.Auto;
        }
    }

    private static float F(string v)
    {
        if (!float.TryParse(v, NumberStyles.Float, I, out var result))
        {
            return 0f;
        }
        return result;
    }

    private static StyleColor Col(string v)
    {
        v = v.Trim();
        if (v.StartsWith("rgb"))
        {
            float[] array = (from x in v.Substring(v.IndexOf('(') + 1).TrimEnd(')').Split(',')
                select F(x.Trim())).ToArray();
            return new Color(array[0] / 255f, array[1] / 255f, array[2] / 255f, (array.Length > 3) ? array[3] : 1f);
        }
        if (v == "transparent" || v == "none")
        {
            return Color.clear;
        }
        Color c;
        return ColorUtility.TryParseHtmlString(v, out c) ? c : Color.black;
    }

    private static string[] Words(string v)
    {
        return (from m in Regex.Matches(v, "[^\\s(]+\\([^)]*\\)|\\S+")
            select m.Value).ToArray();
    }

    private static T E<T>(string v) where T : struct
    {
        if (!Enum.TryParse<T>(v.Replace("-", ""), ignoreCase: true, out var result))
        {
            return default;
        }
        return result;
    }

    private static void Put(Dictionary<string, object> d, string k, string v, Func<string, Asset> find)
    {
        switch (k)
        {
        case "margin":
            Four("margin-", "", (string x) => Len(x), sides);
            return;
        case "padding":
            Four("padding-", "", (string x) => Len(x), sides);
            return;
        case "border-width":
            Four("border-", "-width", (string x) => (StyleFloat)F(x.Replace("px", "")), sides);
            return;
        case "border-color":
            Four("border-", "-color", (string x) => Col(x), sides);
            return;
        case "border-radius":
            Four("border-", "-radius", (string x) => Len(x), corners);
            return;
        case "flex":
        {
            string[] array = Words(v);
            if (array[0] == "none")
            {
                d["flex-grow"] = (StyleFloat)0f;
                d["flex-shrink"] = (StyleFloat)0f;
                return;
            }
            d["flex-grow"] = (StyleFloat)((array[0] == "auto") ? 1f : F(array[0]));
            if (array.Length > 1)
            {
                d["flex-shrink"] = (StyleFloat)F(array[1]);
            }
            d["flex-basis"] = ((array.Length > 2) ? Len(array[2]) : ((array[0] == "auto") ? ((StyleLength)StyleKeyword.Auto) : ((StyleLength)0f)));
            return;
        }
        case "flex-direction":
            d[k] = (StyleEnum<FlexDirection>)E<FlexDirection>(v);
            return;
        case "flex-wrap":
            d[k] = (StyleEnum<Wrap>)E<Wrap>(v);
            return;
        case "justify-content":
            d[k] = (StyleEnum<Justify>)E<Justify>(v);
            return;
        case "align-content":
        case "align-items":
        case "align-self":
            d[k] = (StyleEnum<Align>)E<Align>(v);
            return;
        case "position":
            d[k] = (StyleEnum<Position>)E<Position>(v);
            return;
        case "display":
            d[k] = (StyleEnum<DisplayStyle>)E<DisplayStyle>(v);
            return;
        case "overflow":
            d[k] = (StyleEnum<Overflow>)E<Overflow>(v);
            return;
        case "visibility":
            d[k] = (StyleEnum<Visibility>)E<Visibility>(v);
            return;
        case "white-space":
            d[k] = (StyleEnum<WhiteSpace>)E<WhiteSpace>(v);
            return;
        case "-unity-font-style":
            d[k] = (StyleEnum<FontStyle>)E<FontStyle>(v);
            return;
        case "-unity-text-align":
            d[k] = (StyleEnum<TextAnchor>)E<TextAnchor>(v);
            return;
        case "opacity":
        case "flex-grow":
        case "flex-shrink":
            d[k] = (StyleFloat)F(v);
            return;
        case "-unity-font":
        case "background-image":
        case "-unity-font-definition":
        {
            Match match = Regex.Match(v, "(?:url|resource)\\(\\s*[\"']?([^\"')]+)[\"']?\\s*\\)");
            if (!match.Success)
            {
                return;
            }
            Asset asset = find?.Invoke(match.Groups[1].Value);
            if (k == "background-image")
            {
                if (asset is Texture2D texture2D)
                {
                    d[k] = (StyleBackground)texture2D;
                }
                else if (asset is Sprite sprite)
                {
                    d[k] = (StyleBackground)sprite;
                }
            }
            else if (asset is Font font)
            {
                d["-unity-font"] = (StyleFont)font;
            }
            return;
        }
        case "translate":
        {
            string[] array3 = Words(v);
            d[k] = new Vector2(F(array3[0].Replace("px", "")), (array3.Length > 1) ? F(array3[1].Replace("px", "")) : 0f);
            return;
        }
        case "rotate":
            d[k] = F(v.Replace("deg", ""));
            return;
        case "scale":
        {
            string[] array2 = Words(v);
            d[k] = new Vector2(F(array2[0]), F(array2[^1]));
            return;
        }
        }
        if (k.EndsWith("color"))
        {
            d[k] = Col(v);
            return;
        }
        if (k.StartsWith("border-") && k.EndsWith("-width"))
        {
            d[k] = (StyleFloat)F(v.Replace("px", ""));
            return;
        }
        bool flag;
        switch (k)
        {
        case "right":
        case "width":
        case "bottom":
        case "height":
        case "left":
        case "top":
        case "font-size":
        case "flex-basis":
            flag = true;
            break;
        default:
            flag = false;
            break;
        }
        if (flag || k.StartsWith("min-") || k.StartsWith("max-") || k.StartsWith("margin-") || k.StartsWith("padding-") || k.EndsWith("-radius"))
        {
            d[k] = Len(v);
        }
        void Four(string pre, string post, Func<string, object> f, string[] n)
        {
            string[] array4 = Words(v);
            for (int i = 0; i < 4; i++)
            {
                d[pre + n[i] + post] = f(array4[(array4.Length != 1) ? ((array4.Length == 2) ? (i % 2) : ((array4.Length == 3) ? ((i == 3) ? 1 : i) : i)) : 0]);
            }
        }
    }

    internal static bool Meets(Sel s, VisualElement e)
    {
        return Meets(s, s.parts.Count - 1, e);
    }

    private static bool One(in (char join, string type, string name, List<string> cls, List<string> pseudo) p, VisualElement e)
    {
        string item = p.type;
        if (item != null && item != "*" && !Is(e.GetType(), item))
        {
            return false;
        }
        if (p.name != null && p.name != e.name)
        {
            return false;
        }
        foreach (string item2 in p.cls)
        {
            if (!e.ClassListContains(item2))
            {
                return false;
            }
        }
        foreach (string item3 in p.pseudo)
        {
            if (!(item3 switch
            {
                "hover" => e.hover, 
                "active" => e.pressed, 
                "checked" => e.isChecked, 
                "focus" => e.focused, 
                "disabled" => !e.enabledInHierarchy, 
                "enabled" => e.enabledInHierarchy, 
                "root" => e.parent == null, 
                _ => false, 
            }))
            {
                return false;
            }
        }
        return true;
    }

    private static bool Is(Type t, string n)
    {
        while (t != null)
        {
            if (t.Name == n)
            {
                return true;
            }
            t = t.BaseType;
        }
        return false;
    }

    private static bool Meets(Sel s, int i, VisualElement e)
    {
        if (!One(s.parts[i], e))
        {
            return false;
        }
        if (i == 0)
        {
            return true;
        }
        if (s.parts[i].join == '>')
        {
            if (e.parent != null)
            {
                return Meets(s, i - 1, e.parent);
            }
            return false;
        }
        for (VisualElement parent = e.parent; parent != null; parent = parent.parent)
        {
            if (Meets(s, i - 1, parent))
            {
                return true;
            }
        }
        return false;
    }
}

public class VisualElement
{
    public readonly struct ResolvedStyle(VisualElement e)
    {
        public float width => e.rect.width;

        public float height => e.rect.height;

        public float left => e.layout.x;

        public float top => e.layout.y;

        public Color backgroundColor => e.V<StyleColor>("background-color").value;

        public Color color => e.V<StyleColor>("color").value;

        public float opacity
        {
            get
            {
                StyleFloat styleFloat = e.V<StyleFloat>("opacity");
                if (!styleFloat.set)
                {
                    return 1f;
                }
                return styleFloat.value;
            }
        }

        public DisplayStyle display => e.V<StyleEnum<DisplayStyle>>("display").value;
    }

    internal readonly List<VisualElement> kids = new List<VisualElement>();

    private readonly List<string> classes = new List<string>();

    private VisualElement up;

    private UIDocument doc;

    internal Dictionary<string, object> got = new Dictionary<string, object>();

    internal bool hover;

    internal bool pressed;

    internal bool focused;

    internal GameObject go;

    internal PanelBox box;

    internal TextMeshProUGUI label;

    internal Rect rect;

    internal int arrow;

    private bool on = true;

    private readonly Dictionary<Type, List<Delegate>> calls = new Dictionary<Type, List<Delegate>>();

    public IStyle style { get; } = new IStyle();

    public string name { get; set; } = "";

    public string tooltip { get; set; } = "";

    public object userData { get; set; }

    public string viewDataKey { get; set; }

    public PickingMode pickingMode { get; set; }

    public bool focusable { get; set; }

    public int tabIndex { get; set; }

    public List<StyleSheet> styleSheets { get; } = new List<StyleSheet>();

    internal virtual bool isChecked => false;

    public Schedule schedule { get; }

    internal UIDocument Doc
    {
        get
        {
            VisualElement visualElement = this;
            while (visualElement.up != null)
            {
                visualElement = visualElement.up;
            }
            return visualElement.doc;
        }
        set
        {
            doc = value;
        }
    }

    public virtual VisualElement contentContainer => this;

    public VisualElement parent => up;

    public VisualElement hierarchy => this;

    public object panel => Doc;

    public int childCount => contentContainer.kids.Count;

    public VisualElement this[int i] => contentContainer.kids[i];

    public bool enabledSelf => on;

    public bool enabledInHierarchy
    {
        get
        {
            if (on)
            {
                return up?.enabledInHierarchy ?? true;
            }
            return false;
        }
    }

    public bool visible
    {
        get
        {
            StyleEnum<Visibility> visibility = style.visibility;
            return !visibility.set || visibility.value != Visibility.Hidden;
        }
        set
        {
            style.visibility = ((!value) ? Visibility.Hidden : Visibility.Visible);
        }
    }

    public Rect layout
    {
        get
        {
            if (up != null)
            {
                return new Rect(rect.x - up.rect.x, rect.y - up.rect.y, rect.width, rect.height);
            }
            return rect;
        }
    }

    public Rect worldBound => rect;

    public Rect localBound => layout;

    public Rect contentRect => new Rect(0f, 0f, rect.width, rect.height);

    public IReadOnlyDictionary<string, object> resolved => got;

    public ResolvedStyle resolvedStyle => new ResolvedStyle(this);

    internal virtual string Words_ => null;

    public VisualElement()
    {
        style.changed = Dirty;
        schedule = new Schedule(this);
    }

    internal void Dirty()
    {
        UIDocument uIDocument = Doc;
        if ((object)uIDocument != null)
        {
            uIDocument.dirty = true;
        }
    }

    public void MarkDirtyRepaint()
    {
        Dirty();
    }

    internal virtual void Attribute(string k, string v)
    {
        if (k == "enabled")
        {
            SetEnabled(v != "false");
        }
        else if (k == "focusable")
        {
            focusable = v == "true";
        }
    }

    public IEnumerable<VisualElement> Children()
    {
        return contentContainer.kids;
    }

    public VisualElement ElementAt(int i)
    {
        return this[i];
    }

    public int IndexOf(VisualElement e)
    {
        return contentContainer.kids.IndexOf(e);
    }

    public void Add(VisualElement e)
    {
        Insert(contentContainer.kids.Count, e);
    }

    public void Insert(int i, VisualElement e)
    {
        VisualElement visualElement = contentContainer;
        if (visualElement != this)
        {
            visualElement.Insert(i, e);
        }
        else
        {
            PutIn(i, e);
        }
    }

    internal void PutIn(int i, VisualElement e)
    {
        e.RemoveFromHierarchy();
        kids.Insert(Math.Min(i, kids.Count), e);
        e.up = this;
        Dirty();
        e.Send(new AttachToPanelEvent
        {
            bubbles = false
        });
    }

    public void Remove(VisualElement e)
    {
        if (e.up != null)
        {
            e.Let();
            e.up.kids.Remove(e);
            Dirty();
            e.up = null;
            e.Send(new DetachFromPanelEvent
            {
                bubbles = false
            });
        }
    }

    public void RemoveAt(int i)
    {
        Remove(this[i]);
    }

    public void RemoveFromHierarchy()
    {
        up?.Remove(this);
    }

    public void Clear()
    {
        VisualElement[] array = contentContainer.kids.ToArray();
        foreach (VisualElement e in array)
        {
            Remove(e);
        }
    }

    internal void Let()
    {
        if ((object)go != null && !go.destroyed)
        {
            Object.Destroy(go);
        }
        Wipe();
    }

    internal void Wipe()
    {
        go = null;
        box = null;
        label = null;
        foreach (VisualElement kid in kids)
        {
            kid.Wipe();
        }
    }

    public void BringToFront()
    {
        if (up != null)
        {
            VisualElement visualElement = up;
            visualElement.kids.Remove(this);
            visualElement.kids.Add(this);
            Dirty();
        }
    }

    public void SendToBack()
    {
        if (up != null)
        {
            up.kids.Remove(this);
            up.kids.Insert(0, this);
            Dirty();
        }
    }

    public void AddToClassList(string c)
    {
        if (!classes.Contains(c))
        {
            classes.Add(c);
            Dirty();
        }
    }

    public void RemoveFromClassList(string c)
    {
        if (classes.Remove(c))
        {
            Dirty();
        }
    }

    public void ToggleInClassList(string c)
    {
        if (!classes.Remove(c))
        {
            classes.Add(c);
        }
        Dirty();
    }

    public void EnableInClassList(string c, bool v)
    {
        if (v)
        {
            AddToClassList(c);
        }
        else
        {
            RemoveFromClassList(c);
        }
    }

    public bool ClassListContains(string c)
    {
        return classes.Contains(c);
    }

    public IEnumerable<string> GetClasses()
    {
        return classes;
    }

    public void ClearClassList()
    {
        classes.Clear();
        Dirty();
    }

    public void SetEnabled(bool v)
    {
        on = v;
        Dirty();
    }

    public bool ContainsPoint(Vector2 p)
    {
        return new Rect(0f, 0f, rect.width, rect.height).Contains(p);
    }

    public Vector2 WorldToLocal(Vector2 p)
    {
        return p - rect.position;
    }

    public Vector2 LocalToWorld(Vector2 p)
    {
        return p + rect.position;
    }

    public T Q<T>(string name = null, string className = null) where T : VisualElement
    {
        foreach (VisualElement item in Walk())
        {
            if (item != this && item is T result && (name == null || item.name == name) && (className == null || item.ClassListContains(className)))
            {
                return result;
            }
        }
        return null;
    }

    public VisualElement Q(string name = null, string className = null)
    {
        return Q<VisualElement>(name, className);
    }

    public UQueryBuilder<T> Query<T>(string name = null, string className = null) where T : VisualElement
    {
        return new UQueryBuilder<T>((from e in (from e in Walk()
                where e != this
                select e).OfType<T>()
            where (name == null || e.name == name) && (className == null || e.ClassListContains(className))
            select e).ToList());
    }

    public UQueryBuilder<VisualElement> Query(string name = null, string className = null)
    {
        return Query<VisualElement>(name, className);
    }

    internal IEnumerable<VisualElement> Walk()
    {
        yield return this;
        VisualElement[] array = kids.ToArray();
        foreach (VisualElement visualElement in array)
        {
            foreach (VisualElement item in visualElement.Walk())
            {
                yield return item;
            }
        }
    }

    public void RegisterCallback<T>(EventCallback<T> f, TrickleDown t = TrickleDown.NoTrickleDown) where T : EventBase
    {
        if (!calls.TryGetValue(typeof(T), out var value))
        {
            value = (calls[typeof(T)] = new List<Delegate>());
        }
        value.Add(f);
    }

    public void RegisterCallbackOnce<T>(EventCallback<T> f) where T : EventBase
    {
        EventCallback<T> g = null;
        g = (T e) =>
        {
            UnregisterCallback(g);
            f(e);
        };
        RegisterCallback(g);
    }

    public void UnregisterCallback<T>(EventCallback<T> f, TrickleDown t = TrickleDown.NoTrickleDown) where T : EventBase
    {
        if (calls.TryGetValue(typeof(T), out var value))
        {
            value.Remove(f);
        }
    }

    public void SendEvent(EventBase e)
    {
        Send(e);
    }

    internal void Send<T>(T e) where T : EventBase
    {
        e.target = this;
        VisualElement visualElement = this;
        while (visualElement != null && !e.stopped)
        {
            e.currentTarget = visualElement;
            visualElement.Own(e);
            if (visualElement.calls.TryGetValue(e.GetType(), out var value))
            {
                Delegate[] array = value.ToArray();
                foreach (Delegate obj in array)
                {
                    try
                    {
                        obj.DynamicInvoke(e);
                    }
                    catch (TargetInvocationException ex)
                    {
                        Debug.LogException(ex.InnerException ?? ex);
                    }
                }
            }
            visualElement = (e.bubbles ? visualElement.up : null);
        }
    }

    private protected virtual void Own(EventBase e)
    {
    }

    public virtual void Focus()
    {
        Doc?.Focus(this);
    }

    public virtual void Blur()
    {
        UIDocument uIDocument = Doc;
        if ((object)uIDocument != null && uIDocument.focus == this)
        {
            uIDocument.Focus(null);
        }
    }

    internal T V<T>(string k) where T : struct
    {
        object valueOrDefault = got.GetValueOrDefault(k);
        if (valueOrDefault is T)
        {
            return (T)valueOrDefault;
        }
        return default;
    }

    internal virtual void Built()
    {
    }

    internal virtual void Laid()
    {
    }
}

public sealed class PointerDownEvent : PointerEventBase
{
}

internal sealed class PanelBox : MaskableGraphic, IPointerDownHandler, IEventSystemHandler, IPointerUpHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IDragHandler, IScrollHandler, IInitializePotentialDragHandler
{
    internal VisualElement e;

    internal Color fill;

    internal new Color tint = Color.white;

    internal readonly Color[] edge = new Color[4];

    internal Vector4 wide;

    internal Vector4 round;

    internal Texture tex;

    internal Rect uv = new Rect(0f, 0f, 1f, 1f);

    private bool moved;

    public override Texture mainTexture => tex ?? Texture2D.whiteTexture;

    protected override void OnPopulateMesh(VertexHelper h)
    {
        h.Clear();
        Rect r = rectTransform.rect;
        float m = Mathf.Min(r.width, r.height) / 2f;
        if (m <= 0f)
        {
            return;
        }
        Vector2 c;
        float q;
        if (e.arrow != 0)
        {
            c = r.center;
            q = m * 0.8f;
            if (e.arrow == 1)
            {
                V(-1f, 0.6f);
                V(1f, 0.6f);
                V(0f, -0.6f);
            }
            else
            {
                V(-0.6f, 1f);
                V(0.6f, 0f);
                V(-0.6f, -1f);
            }
            h.AddTriangle(0, 1, 2);
            return;
        }
        Vector2[] array = Ring(0f, 0f, 0f, 0f);
        bool flag = wide.x + wide.y + wide.z + wide.w > 0f;
        if (tex == null)
        {
            Fan(array, fill, pic: false);
        }
        else
        {
            Fan(array, tint, pic: true);
        }
        if (!flag)
        {
            return;
        }
        Vector2[] array2 = Ring(wide.w, wide.x, wide.y, wide.z);
        int num = array.Length;
        int[] array3 = new int[4] { 1, 0, 3, 2 };
        int[] array4 = new int[4] { 0, 3, 2, 1 };
        for (int i = 0; i < num; i++)
        {
            int num2 = (i + 1) % num;
            int num3 = i / 8;
            int num4 = ((i % 8 < 3) ? array3[num3] : array4[num3]);
            Color color = edge[num4];
            if (!(color.a <= 0f))
            {
                int currentVertCount = h.currentVertCount;
                h.AddVert(array[i], color, new Vector4(0.5f, 0.5f, 0f));
                h.AddVert(array[num2], color, new Vector4(0.5f, 0.5f, 0f));
                h.AddVert(array2[num2], color, new Vector4(0.5f, 0.5f, 0f));
                h.AddVert(array2[i], color, new Vector4(0.5f, 0.5f, 0f));
                h.AddTriangle(currentVertCount, currentVertCount + 2, currentVertCount + 1);
                h.AddTriangle(currentVertCount, currentVertCount + 3, currentVertCount + 2);
            }
        }
        void Fan(Vector2[] p, Color color2, bool pic)
        {
            if (!(color2.a <= 0f))
            {
                int currentVertCount2 = h.currentVertCount;
                h.AddVert(r.center, color2, U(r.center));
                foreach (Vector2 vector in p)
                {
                    h.AddVert(vector, color2, U(vector));
                }
                for (int k = 0; k < p.Length; k++)
                {
                    h.AddTriangle(currentVertCount2, currentVertCount2 + 1 + (k + 1) % p.Length, currentVertCount2 + 1 + k);
                }
            }
            Vector4 U(Vector2 vector2)
            {
                if (!pic)
                {
                    return new Vector4(0.5f, 0.5f, 0f);
                }
                return new Vector4(uv.x + (vector2.x - r.x) / r.width * uv.width, uv.y + (vector2.y - r.y) / r.height * uv.height, 0f);
            }
        }
        float R(int i2)
        {
            return Mathf.Min(round[i2], m);
        }
        Vector2[] Ring(float l, float t, float ri, float b)
        {
            List<Vector2> o = new List<Vector2>();
            float x0 = r.x + l;
            float x1 = r.xMax - ri;
            float y0 = r.y + b;
            float y1 = r.yMax - t;
            C(1, left: false, top: true, 0f);
            C(0, left: true, top: true, 90f);
            C(3, left: true, top: false, 180f);
            C(2, left: false, top: false, 270f);
            return o.ToArray();
            void Arc(Vector2 vector, float rx, float ry, float a)
            {
                for (int j = 0; j <= 7; j++)
                {
                    float x2 = (a + 90f * (float)j / 7f) * ((float)Math.PI / 180f);
                    o.Add(vector + new Vector2(MathF.Cos(x2) * rx, MathF.Sin(x2) * ry));
                }
            }
            void C(int i2, bool left, bool top, float a)
            {
                float num5 = Mathf.Max(0f, R(i2) - (left ? l : ri));
                float num6 = Mathf.Max(0f, R(i2) - (top ? t : b));
                Arc(new Vector2(left ? (x0 + num5) : (x1 - num5), top ? (y1 - num6) : (y0 + num6)), num5, num6, a);
            }
        }
        void V(float x, float y)
        {
            h.AddVert(c + new Vector2(x, y) * q, fill, new Vector4(0.5f, 0.5f, 0f));
        }
    }

    private T Ev<T>(PointerEventData d) where T : PointerEventBase, new()
    {
        Vector2 vector = e.Doc.ToPanel(d.position);
        Vector2 vector2 = e.Doc.ToPanel(d.position - d.delta);
        return new T
        {
            position = vector,
            localPosition = vector - e.rect.position,
            deltaPosition = vector - vector2,
            pointerId = d.pointerId,
            clickCount = Math.Max(1, d.clickCount)
        };
    }

    private void Mark(Action<VisualElement> f)
    {
        for (VisualElement parent = e; parent != null; parent = parent.parent)
        {
            f(parent);
        }
        e.Dirty();
    }

    public void OnInitializePotentialDrag(PointerEventData d)
    {
        d.useDragThreshold = false;
    }

    public void OnPointerDown(PointerEventData d)
    {
        moved = false;
        Mark((VisualElement x) =>
        {
            x.pressed = true;
        });
        VisualElement parent = e;
        while (parent != null && !parent.focusable)
        {
            parent = parent.parent;
        }
        e.Doc.Focus(parent);
        e.Send(Ev<PointerDownEvent>(d));
    }

    public void OnPointerUp(PointerEventData d)
    {
        Mark((VisualElement x) =>
        {
            x.pressed = false;
        });
        if (e.Doc != null)
        {
            e.Send(Ev<PointerUpEvent>(d));
        }
    }

    public void OnPointerClick(PointerEventData d)
    {
        if (!moved && e.Doc != null)
        {
            e.Send(Ev<ClickEvent>(d));
        }
    }

    public void OnPointerEnter(PointerEventData d)
    {
        Mark((VisualElement x) =>
        {
            x.hover = true;
        });
        if (e.Doc != null)
        {
            PointerEnterEvent pointerEnterEvent = Ev<PointerEnterEvent>(d);
            pointerEnterEvent.bubbles = false;
            e.Send(pointerEnterEvent);
        }
    }

    public void OnPointerExit(PointerEventData d)
    {
        Mark((VisualElement x) =>
        {
            x.hover = false;
        });
        if (e.Doc != null)
        {
            PointerLeaveEvent pointerLeaveEvent = Ev<PointerLeaveEvent>(d);
            pointerLeaveEvent.bubbles = false;
            e.Send(pointerLeaveEvent);
        }
    }

    public void OnDrag(PointerEventData d)
    {
        if (!(e.Doc == null))
        {
            if ((d.position - d.pressPosition).magnitude > 12f * e.Doc.Scale)
            {
                moved = true;
            }
            e.Send(Ev<PointerMoveEvent>(d));
        }
    }

    public void OnScroll(PointerEventData d)
    {
        for (VisualElement parent = e; parent != null; parent = parent.parent)
        {
            if (parent is ScrollView scrollView)
            {
                scrollView.Shift(new Vector2(0f, (0f - d.scrollDelta.y) * 30f));
                break;
            }
        }
    }
}

public class Box : VisualElement
{
}

public struct StyleLength
{
    internal bool set;

    public Length value;

    public StyleKeyword keyword;

    internal readonly bool Auto
    {
        get
        {
            if (set)
            {
                return keyword != StyleKeyword.Undefined;
            }
            return true;
        }
    }

    public StyleLength(Length v)
    {
        keyword = StyleKeyword.Undefined;
        value = v;
        set = true;
    }

    public StyleLength(StyleKeyword k)
    {
        value = default;
        keyword = k;
        set = true;
    }

    public static implicit operator StyleLength(float v)
    {
        return new StyleLength(new Length(v));
    }

    public static implicit operator StyleLength(Length v)
    {
        return new StyleLength(v);
    }

    public static implicit operator StyleLength(StyleKeyword k)
    {
        return new StyleLength(k);
    }

    internal readonly float? Of(float all)
    {
        if (!Auto)
        {
            if (value.unit != LengthUnit.Percent)
            {
                return value.value;
            }
            if (!float.IsFinite(all))
            {
                return null;
            }
            return all * value.value / 100f;
        }
        return null;
    }
}

public sealed class FocusInEvent : EventBase
{
}

public enum DisplayStyle
{
    Flex,
    None
}

public sealed class DetachFromPanelEvent : EventBase
{
}

public abstract class BaseField<T> : VisualElement, INotifyValueChanged<T>
{
    private T v;

    private Label l;

    public new string label
    {
        get
        {
            return l?.text ?? "";
        }
        set
        {
            if (string.IsNullOrEmpty(value))
            {
                l?.RemoveFromHierarchy();
                l = null;
                return;
            }
            if (l == null)
            {
                l = new Label();
                l.AddToClassList("unity-base-field__label");
                PutIn(0, l);
            }
            l.text = value;
        }
    }

    public virtual T value
    {
        get
        {
            return v;
        }
        set
        {
            if (!EqualityComparer<T>.Default.Equals(v, value))
            {
                T a = v;
                SetValueWithoutNotify(value);
                Send(ChangeEvent<T>.GetPooled(a, v));
            }
        }
    }

    protected BaseField()
    {
        AddToClassList("unity-base-field");
        focusable = true;
    }

    public virtual void SetValueWithoutNotify(T x)
    {
        v = x;
        Show();
        Dirty();
    }

    private protected virtual void Show()
    {
    }

    private protected VisualElement In(string cls)
    {
        VisualElement visualElement = new VisualElement();
        visualElement.AddToClassList(cls);
        PutIn(kids.Count, visualElement);
        return visualElement;
    }

    internal override void Attribute(string k, string v)
    {
        if (k == "label")
        {
            label = v;
            return;
        }
        if (k == "value")
        {
            try
            {
                value = (typeof(T).IsEnum ? ((T)Enum.Parse(typeof(T), v)) : ((T)Convert.ChangeType(v, typeof(T), CultureInfo.InvariantCulture)));
                return;
            }
            catch (FormatException)
            {
                return;
            }
        }
        base.Attribute(k, v);
    }
}

public delegate void EventCallback<T>(T e);

public class TemplateContainer : VisualElement
{
    public VisualTreeAsset templateAsset { get; internal set; }
}

public class ListView : ScrollView
{
    private int built = -1;

    public IList itemsSource { get; set; }

    public Func<VisualElement> makeItem { get; set; }

    public Action<VisualElement, int> bindItem { get; set; }

    public float fixedItemHeight { get; set; } = 30f;

    public SelectionType selectionType { get; set; } = SelectionType.Single;

    public int selectedIndex { get; private set; } = -1;

    public object selectedItem
    {
        get
        {
            if (selectedIndex < 0 || itemsSource == null || selectedIndex >= itemsSource.Count)
            {
                return null;
            }
            return itemsSource[selectedIndex];
        }
    }

    public event Action<IEnumerable<object>> selectionChanged;

    public event Action<IEnumerable<object>> itemsChosen;

    public void Rebuild()
    {
        Clear();
        built = itemsSource?.Count ?? 0;
        for (int i = 0; i < built; i++)
        {
            int k = i;
            VisualElement visualElement = makeItem?.Invoke() ?? new Label();
            visualElement.style.height = fixedItemHeight;
            visualElement.style.flexShrink = 0f;
            visualElement.AddToClassList("unity-list-view__item");
            if (bindItem != null)
            {
                bindItem(visualElement, i);
            }
            else if (visualElement is Label label)
            {
                label.text = itemsSource[i]?.ToString();
            }
            visualElement.RegisterCallback((ClickEvent _) =>
            {
                SetSelection(k);
                itemsChosen?.Invoke(new object[1] { itemsSource[k] });
            });
            Add(visualElement);
        }
        Mark();
    }

    public void RefreshItems()
    {
        if (built != (itemsSource?.Count ?? 0))
        {
            Rebuild();
            return;
        }
        for (int i = 0; i < built; i++)
        {
            bindItem?.Invoke(base[i], i);
        }
    }

    public void SetSelection(int i)
    {
        if (selectionType == SelectionType.None)
        {
            return;
        }
        selectedIndex = i;
        Mark();
        Action<IEnumerable<object>> action = selectionChanged;
        if (action != null)
        {
            IEnumerable<object> obj;
            if (selectedItem != null)
            {
                IEnumerable<object> enumerable = new object[1] { selectedItem };
                obj = enumerable;
            }
            else
            {
                IEnumerable<object> enumerable = Array.Empty<object>();
                obj = enumerable;
            }
            action(obj);
        }
    }

    public void ClearSelection()
    {
        SetSelection(-1);
    }

    private void Mark()
    {
        for (int i = 0; i < childCount; i++)
        {
            base[i].EnableInClassList("unity-list-view__item--selected", i == selectedIndex);
        }
    }

    internal override void Built()
    {
        if (built < 0 && itemsSource != null)
        {
            Rebuild();
        }
    }
}

public class TextField : BaseField<string>
{
    internal readonly VisualElement input;

    private TMP_InputField f;

    public bool multiline { get; set; }

    public bool isPasswordField { get; set; }

    public int maxLength { get; set; } = -1;

    public bool isReadOnly { get; set; }

    public string placeholderText { get; set; } = "";

    public string text => value;

    private protected virtual string Shown => value ?? "";

    public TextField()
    {
        input = In("unity-text-field__input");
        SetValueWithoutNotify("");
    }

    public TextField(string l)
        : this()
    {
        label = l;
    }

    private protected virtual void Typed(string s)
    {
        value = s;
    }

    internal override void Built()
    {
        if (!(input.go == null) && ((object)f == null || f.destroyed || (object)f.gameObject != input.go))
        {
            f = input.go.AddComponent<TMP_InputField>();
            GameObject gameObject = new GameObject("text");
            gameObject.transform.SetParent(input.go.transform, keepWorld: false);
            TextMeshProUGUI textMeshProUGUI = gameObject.AddComponent<TextMeshProUGUI>();
            RectTransform rectTransform = textMeshProUGUI.rectTransform;
            rectTransform.anchorMin = default;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = new Vector2(8f, 2f);
            rectTransform.offsetMax = new Vector2(-8f, -2f);
            textMeshProUGUI.enableWordWrapping = multiline;
            textMeshProUGUI.alignment = (multiline ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Left);
            f.textViewport = rectTransform;
            f.textComponent = textMeshProUGUI;
            f.onValueChanged.AddListener(Typed);
        }
    }

    internal override void Laid()
    {
        if ((object)f != null && !f.destroyed)
        {
            TMP_Text textComponent = f.textComponent;
            textComponent.fontSize = input.V<StyleLength>("font-size").Of(0f) ?? 14f;
            StyleColor styleColor = input.V<StyleColor>("color");
            textComponent.color = (styleColor.set ? styleColor.value : Color.black);
            f.readOnly = isReadOnly;
            f.interactable = enabledInHierarchy;
            if (maxLength > 0)
            {
                f.characterLimit = maxLength;
            }
            if (isPasswordField)
            {
                f.contentType = InputFieldBase.ContentType.Password;
            }
            else if (multiline)
            {
                f.lineType = InputFieldBase.LineType.MultiLineNewline;
            }
            if (!f.isFocused && f.text != Shown)
            {
                f.SetTextWithoutNotify(Shown);
            }
        }
    }

    internal override void Attribute(string k, string v)
    {
        switch (k)
        {
        case "multiline":
            multiline = v == "true";
            break;
        case "password":
        case "is-password-field":
            isPasswordField = v == "true";
            break;
        case "max-length":
            maxLength = int.Parse(v);
            break;
        case "readonly":
            isReadOnly = v == "true";
            break;
        default:
            base.Attribute(k, v);
            break;
        }
    }
}

public sealed class ClickEvent : PointerEventBase
{
}

public sealed class IStyle
{
    internal Action changed;

    private readonly Dictionary<string, object> d = new Dictionary<string, object>();

    internal IReadOnlyDictionary<string, object> All => d;

    internal object this[string k]
    {
        get
        {
            return d.GetValueOrDefault(k);
        }
        set
        {
            if (value == null)
            {
                d.Remove(k);
            }
            else
            {
                d[k] = value;
            }
            changed?.Invoke();
        }
    }

    public StyleLength width
    {
        get
        {
            return G<StyleLength>("width");
        }
        set
        {
            P("width", value);
        }
    }

    public StyleLength height
    {
        get
        {
            return G<StyleLength>("height");
        }
        set
        {
            P("height", value);
        }
    }

    public StyleLength minWidth
    {
        get
        {
            return G<StyleLength>("min-width");
        }
        set
        {
            P("min-width", value);
        }
    }

    public StyleLength minHeight
    {
        get
        {
            return G<StyleLength>("min-height");
        }
        set
        {
            P("min-height", value);
        }
    }

    public StyleLength maxWidth
    {
        get
        {
            return G<StyleLength>("max-width");
        }
        set
        {
            P("max-width", value);
        }
    }

    public StyleLength maxHeight
    {
        get
        {
            return G<StyleLength>("max-height");
        }
        set
        {
            P("max-height", value);
        }
    }

    public StyleLength left
    {
        get
        {
            return G<StyleLength>("left");
        }
        set
        {
            P("left", value);
        }
    }

    public StyleLength top
    {
        get
        {
            return G<StyleLength>("top");
        }
        set
        {
            P("top", value);
        }
    }

    public StyleLength right
    {
        get
        {
            return G<StyleLength>("right");
        }
        set
        {
            P("right", value);
        }
    }

    public StyleLength bottom
    {
        get
        {
            return G<StyleLength>("bottom");
        }
        set
        {
            P("bottom", value);
        }
    }

    public StyleLength marginLeft
    {
        get
        {
            return G<StyleLength>("margin-left");
        }
        set
        {
            P("margin-left", value);
        }
    }

    public StyleLength marginRight
    {
        get
        {
            return G<StyleLength>("margin-right");
        }
        set
        {
            P("margin-right", value);
        }
    }

    public StyleLength marginTop
    {
        get
        {
            return G<StyleLength>("margin-top");
        }
        set
        {
            P("margin-top", value);
        }
    }

    public StyleLength marginBottom
    {
        get
        {
            return G<StyleLength>("margin-bottom");
        }
        set
        {
            P("margin-bottom", value);
        }
    }

    public StyleLength paddingLeft
    {
        get
        {
            return G<StyleLength>("padding-left");
        }
        set
        {
            P("padding-left", value);
        }
    }

    public StyleLength paddingRight
    {
        get
        {
            return G<StyleLength>("padding-right");
        }
        set
        {
            P("padding-right", value);
        }
    }

    public StyleLength paddingTop
    {
        get
        {
            return G<StyleLength>("padding-top");
        }
        set
        {
            P("padding-top", value);
        }
    }

    public StyleLength paddingBottom
    {
        get
        {
            return G<StyleLength>("padding-bottom");
        }
        set
        {
            P("padding-bottom", value);
        }
    }

    public StyleLength flexBasis
    {
        get
        {
            return G<StyleLength>("flex-basis");
        }
        set
        {
            P("flex-basis", value);
        }
    }

    public StyleFloat flexGrow
    {
        get
        {
            return G<StyleFloat>("flex-grow");
        }
        set
        {
            P("flex-grow", value);
        }
    }

    public StyleFloat flexShrink
    {
        get
        {
            return G<StyleFloat>("flex-shrink");
        }
        set
        {
            P("flex-shrink", value);
        }
    }

    public StyleEnum<FlexDirection> flexDirection
    {
        get
        {
            return G<StyleEnum<FlexDirection>>("flex-direction");
        }
        set
        {
            P("flex-direction", value);
        }
    }

    public StyleEnum<Wrap> flexWrap
    {
        get
        {
            return G<StyleEnum<Wrap>>("flex-wrap");
        }
        set
        {
            P("flex-wrap", value);
        }
    }

    public StyleEnum<Justify> justifyContent
    {
        get
        {
            return G<StyleEnum<Justify>>("justify-content");
        }
        set
        {
            P("justify-content", value);
        }
    }

    public StyleEnum<Align> alignItems
    {
        get
        {
            return G<StyleEnum<Align>>("align-items");
        }
        set
        {
            P("align-items", value);
        }
    }

    public StyleEnum<Align> alignSelf
    {
        get
        {
            return G<StyleEnum<Align>>("align-self");
        }
        set
        {
            P("align-self", value);
        }
    }

    public StyleEnum<Align> alignContent
    {
        get
        {
            return G<StyleEnum<Align>>("align-content");
        }
        set
        {
            P("align-content", value);
        }
    }

    public StyleEnum<Position> position
    {
        get
        {
            return G<StyleEnum<Position>>("position");
        }
        set
        {
            P("position", value);
        }
    }

    public StyleEnum<DisplayStyle> display
    {
        get
        {
            return G<StyleEnum<DisplayStyle>>("display");
        }
        set
        {
            P("display", value);
        }
    }

    public StyleEnum<Overflow> overflow
    {
        get
        {
            return G<StyleEnum<Overflow>>("overflow");
        }
        set
        {
            P("overflow", value);
        }
    }

    public StyleEnum<Visibility> visibility
    {
        get
        {
            return G<StyleEnum<Visibility>>("visibility");
        }
        set
        {
            P("visibility", value);
        }
    }

    public StyleEnum<WhiteSpace> whiteSpace
    {
        get
        {
            return G<StyleEnum<WhiteSpace>>("white-space");
        }
        set
        {
            P("white-space", value);
        }
    }

    public StyleColor backgroundColor
    {
        get
        {
            return G<StyleColor>("background-color");
        }
        set
        {
            P("background-color", value);
        }
    }

    public StyleColor color
    {
        get
        {
            return G<StyleColor>("color");
        }
        set
        {
            P("color", value);
        }
    }

    public StyleBackground backgroundImage
    {
        get
        {
            return G<StyleBackground>("background-image");
        }
        set
        {
            P("background-image", value);
        }
    }

    public StyleColor unityBackgroundImageTintColor
    {
        get
        {
            return G<StyleColor>("-unity-background-image-tint-color");
        }
        set
        {
            P("-unity-background-image-tint-color", value);
        }
    }

    public StyleFloat opacity
    {
        get
        {
            return G<StyleFloat>("opacity");
        }
        set
        {
            P("opacity", value);
        }
    }

    public StyleLength fontSize
    {
        get
        {
            return G<StyleLength>("font-size");
        }
        set
        {
            P("font-size", value);
        }
    }

    public StyleFont unityFont
    {
        get
        {
            return G<StyleFont>("-unity-font");
        }
        set
        {
            P("-unity-font", value);
        }
    }

    public StyleEnum<FontStyle> unityFontStyleAndWeight
    {
        get
        {
            return G<StyleEnum<FontStyle>>("-unity-font-style");
        }
        set
        {
            P("-unity-font-style", value);
        }
    }

    public StyleEnum<TextAnchor> unityTextAlign
    {
        get
        {
            return G<StyleEnum<TextAnchor>>("-unity-text-align");
        }
        set
        {
            P("-unity-text-align", value);
        }
    }

    public StyleColor borderLeftColor
    {
        get
        {
            return G<StyleColor>("border-left-color");
        }
        set
        {
            P("border-left-color", value);
        }
    }

    public StyleColor borderRightColor
    {
        get
        {
            return G<StyleColor>("border-right-color");
        }
        set
        {
            P("border-right-color", value);
        }
    }

    public StyleColor borderTopColor
    {
        get
        {
            return G<StyleColor>("border-top-color");
        }
        set
        {
            P("border-top-color", value);
        }
    }

    public StyleColor borderBottomColor
    {
        get
        {
            return G<StyleColor>("border-bottom-color");
        }
        set
        {
            P("border-bottom-color", value);
        }
    }

    public StyleFloat borderLeftWidth
    {
        get
        {
            return G<StyleFloat>("border-left-width");
        }
        set
        {
            P("border-left-width", value);
        }
    }

    public StyleFloat borderRightWidth
    {
        get
        {
            return G<StyleFloat>("border-right-width");
        }
        set
        {
            P("border-right-width", value);
        }
    }

    public StyleFloat borderTopWidth
    {
        get
        {
            return G<StyleFloat>("border-top-width");
        }
        set
        {
            P("border-top-width", value);
        }
    }

    public StyleFloat borderBottomWidth
    {
        get
        {
            return G<StyleFloat>("border-bottom-width");
        }
        set
        {
            P("border-bottom-width", value);
        }
    }

    public StyleLength borderTopLeftRadius
    {
        get
        {
            return G<StyleLength>("border-top-left-radius");
        }
        set
        {
            P("border-top-left-radius", value);
        }
    }

    public StyleLength borderTopRightRadius
    {
        get
        {
            return G<StyleLength>("border-top-right-radius");
        }
        set
        {
            P("border-top-right-radius", value);
        }
    }

    public StyleLength borderBottomLeftRadius
    {
        get
        {
            return G<StyleLength>("border-bottom-left-radius");
        }
        set
        {
            P("border-bottom-left-radius", value);
        }
    }

    public StyleLength borderBottomRightRadius
    {
        get
        {
            return G<StyleLength>("border-bottom-right-radius");
        }
        set
        {
            P("border-bottom-right-radius", value);
        }
    }

    public Vector2 translate
    {
        get
        {
            object valueOrDefault = d.GetValueOrDefault("translate");
            if (valueOrDefault is Vector2)
            {
                return (Vector2)valueOrDefault;
            }
            return default;
        }
        set
        {
            P("translate", value);
        }
    }

    public float rotate
    {
        get
        {
            object valueOrDefault = d.GetValueOrDefault("rotate");
            if (valueOrDefault is float)
            {
                return (float)valueOrDefault;
            }
            return 0f;
        }
        set
        {
            P("rotate", value);
        }
    }

    public Vector2 scale
    {
        get
        {
            object valueOrDefault = d.GetValueOrDefault("scale");
            if (valueOrDefault is Vector2)
            {
                return (Vector2)valueOrDefault;
            }
            return Vector2.one;
        }
        set
        {
            P("scale", value);
        }
    }

    private T G<T>(string k) where T : struct
    {
        object valueOrDefault = d.GetValueOrDefault(k);
        if (valueOrDefault is T)
        {
            return (T)valueOrDefault;
        }
        return default;
    }

    private void P(string k, object v)
    {
        this[k] = v;
    }
}

public class RepeatButton : Button
{
    private Action a;

    private long d;

    private long i;

    public RepeatButton()
    {
    }

    public RepeatButton(Action act, long delay, long interval)
    {
        SetAction(act, delay, interval);
    }

    public void SetAction(Action act, long delay, long interval)
    {
        a = act;
        d = delay;
        i = interval;
    }

    private protected override void Own(EventBase e)
    {
        if (!(e is PointerDownEvent) || a == null)
        {
            return;
        }
        a();
        schedule.Execute(() =>
        {
            if (pressed)
            {
                a();
            }
        }).StartingIn(d).Every(Math.Max(16L, i))
            .Until(() => !pressed);
    }
}

public enum StyleKeyword
{
    Undefined,
    Null,
    Auto,
    None,
    Initial
}

public abstract class BaseSlider<T> : BaseField<T>
{
    private readonly VisualElement track;

    private readonly VisualElement fill;

    private readonly VisualElement knob;

    private protected float lo;

    private protected float hi = 10f;

    public T lowValue
    {
        get
        {
            return To(lo);
        }
        set
        {
            lo = From(value);
            Show();
        }
    }

    public T highValue
    {
        get
        {
            return To(hi);
        }
        set
        {
            hi = From(value);
            Show();
        }
    }

    private protected abstract float From(T v);

    private protected abstract T To(float v);

    protected BaseSlider()
    {
        track = In("unity-base-slider__input");
        VisualElement visualElement = new VisualElement();
        visualElement.AddToClassList("unity-base-slider__tracker");
        track.Add(visualElement);
        fill = new VisualElement();
        fill.AddToClassList("unity-base-slider__fill");
        visualElement.Add(fill);
        knob = new VisualElement
        {
            pickingMode = PickingMode.Ignore
        };
        knob.AddToClassList("unity-base-slider__dragger");
        visualElement.Add(knob);
        track.RegisterCallback<PointerDownEvent>(At);
        track.RegisterCallback((PointerMoveEvent e) =>
        {
            if (track.pressed)
            {
                At(e);
            }
        });
        Show();
        void At(PointerEventBase e)
        {
            if (enabledInHierarchy)
            {
                float b = track.rect.width - 20f;
                value = To(Mathf.Lerp(lo, hi, Mathf.Clamp01((e.position.x - track.rect.x - 10f) / Mathf.Max(1f, b))));
                e.StopPropagation();
            }
        }
    }

    private protected override void Show()
    {
        if (knob != null)
        {
            float num = ((hi == lo) ? 0f : Mathf.Clamp01((From(value) - lo) / (hi - lo)));
            fill.style.width = Length.Percent(num * 100f);
            knob.style.left = Length.Percent(num * 100f);
        }
    }

    internal override void Attribute(string k, string v)
    {
        if (k == "low-value")
        {
            lowValue = To(float.Parse(v, CultureInfo.InvariantCulture));
        }
        else if (k == "high-value")
        {
            highValue = To(float.Parse(v, CultureInfo.InvariantCulture));
        }
        else
        {
            base.Attribute(k, v);
        }
    }
}

public struct StyleBackground
{
    internal bool set;

    public Texture2D texture;

    public Sprite sprite;

    public StyleBackground(Texture2D t)
    {
        sprite = null;
        set = true;
        texture = t;
    }

    public StyleBackground(Sprite t)
    {
        texture = null;
        set = true;
        sprite = t;
    }

    public static implicit operator StyleBackground(Texture2D t)
    {
        return new StyleBackground(t);
    }

    public static implicit operator StyleBackground(Sprite t)
    {
        return new StyleBackground(t);
    }
}

public class SliderInt : BaseSlider<int>
{
    public SliderInt()
    {
    }

    public SliderInt(int a, int b)
    {
        lo = a;
        hi = b;
    }

    public SliderInt(string l, int a, int b)
        : this(a, b)
    {
        label = l;
    }

    private protected override float From(int v)
    {
        return v;
    }

    private protected override int To(float v)
    {
        return Mathf.RoundToInt(v);
    }
}

public enum FlexDirection
{
    Column,
    ColumnReverse,
    Row,
    RowReverse
}

public class ProgressBar : BaseField<float>
{
    private readonly VisualElement fill;

    private readonly Label t;

    public float lowValue { get; set; }

    public float highValue { get; set; } = 100f;

    public string title
    {
        get
        {
            return t.text;
        }
        set
        {
            t.text = value;
        }
    }

    public ProgressBar()
    {
        VisualElement visualElement = In("unity-progress-bar__background");
        fill = new VisualElement();
        fill.AddToClassList("unity-progress-bar__progress");
        visualElement.Add(fill);
        t = new Label();
        t.AddToClassList("unity-progress-bar__title");
        visualElement.Add(t);
    }

    private protected override void Show()
    {
        if (fill != null)
        {
            fill.style.width = Length.Percent(100f * Mathf.InverseLerp(lowValue, highValue, value));
        }
    }

    internal override void Attribute(string k, string v)
    {
        switch (k)
        {
        case "title":
            title = v;
            break;
        case "low-value":
            lowValue = float.Parse(v, CultureInfo.InvariantCulture);
            break;
        case "high-value":
            highValue = float.Parse(v, CultureInfo.InvariantCulture);
            break;
        default:
            base.Attribute(k, v);
            break;
        }
        Show();
    }
}

public class Image : VisualElement
{
    public Texture2D image
    {
        set
        {
            style.backgroundImage = value;
        }
    }

    public Sprite sprite
    {
        set
        {
            style.backgroundImage = value;
        }
    }
}

public enum SelectionType
{
    None,
    Single,
    Multiple
}

public sealed class GeometryChangedEvent : EventBase
{
    public Rect oldRect;

    public Rect newRect;
}

public class DropdownField : BaseField<string>
{
    private readonly Label shown = new Label();

    private VisualElement list;

    public List<string> choices { get; set; } = new List<string>();

    public int index
    {
        get
        {
            return choices.IndexOf(value);
        }
        set
        {
            this.value = ((value >= 0 && value < choices.Count) ? choices[value] : "");
        }
    }

    public DropdownField()
    {
        VisualElement visualElement = In("unity-popup-field__input");
        visualElement.Add(shown);
        shown.AddToClassList("unity-popup-field__text");
        VisualElement visualElement2 = new VisualElement
        {
            arrow = 1
        };
        visualElement2.AddToClassList("unity-popup-field__arrow");
        visualElement.Add(visualElement2);
    }

    public DropdownField(List<string> c, int i = 0)
        : this()
    {
        choices = c;
        index = i;
    }

    public DropdownField(string l, List<string> c, int i = 0)
        : this(c, i)
    {
        label = l;
    }

    private protected override void Show()
    {
        if (shown != null)
        {
            shown.text = value ?? "";
        }
    }

    private protected override void Own(EventBase e)
    {
        if (e is ClickEvent && enabledInHierarchy)
        {
            if (list != null)
            {
                Shut();
            }
            else
            {
                Open();
            }
        }
    }

    private void Shut()
    {
        list?.RemoveFromHierarchy();
        list = null;
    }

    private void Open()
    {
        UIDocument uIDocument = Doc;
        if ((object)uIDocument == null)
        {
            return;
        }
        this.list = new VisualElement();
        this.list.AddToClassList("unity-popup__shade");
        this.list.RegisterCallback((ClickEvent _) =>
        {
            Shut();
        });
        ScrollView scrollView = new ScrollView();
        scrollView.AddToClassList("unity-popup__list");
        List<VisualElement> list = kids;
        Rect rect = list[list.Count - 1].rect;
        float num = uIDocument.root.rect.height - rect.yMax - 8f;
        bool flag = num < 120f && rect.y > num;
        scrollView.style.left = rect.x;
        scrollView.style.width = rect.width;
        if (flag)
        {
            scrollView.style.bottom = uIDocument.root.rect.height - rect.y + 2f;
        }
        else
        {
            scrollView.style.top = rect.yMax + 2f;
        }
        scrollView.style.maxHeight = Math.Max(80f, flag ? (rect.y - 8f) : num);
        foreach (string choice in choices)
        {
            string q = choice;
            Button button = new Button(() =>
            {
                Shut();
                value = q;
            })
            {
                text = choice
            };
            button.AddToClassList("unity-popup__item");
            if (choice == value)
            {
                button.AddToClassList("unity-popup__item--chosen");
            }
            scrollView.Add(button);
        }
        this.list.Add(scrollView);
        uIDocument.root.Add(this.list);
    }

    internal override void Attribute(string k, string v)
    {
        if (k == "choices")
        {
            choices = (from x in v.Split(',')
                select x.Trim()).ToList();
        }
        else if (k == "index")
        {
            index = int.Parse(v);
        }
        else
        {
            base.Attribute(k, v);
        }
    }
}

public class IntegerField : TextField, INotifyValueChanged<int>
{
    public new int value
    {
        get
        {
            if (!int.TryParse(base.value, out var result))
            {
                return 0;
            }
            return result;
        }
        set
        {
            int num = this.value;
            if (num != value)
            {
                base.SetValueWithoutNotify(value.ToString());
                Send(ChangeEvent<int>.GetPooled(num, value));
            }
        }
    }

    public void SetValueWithoutNotify(int v)
    {
        base.SetValueWithoutNotify(v.ToString());
    }

    private protected override void Typed(string s)
    {
        int num = value;
        base.SetValueWithoutNotify(s);
        if (value != num)
        {
            Send(ChangeEvent<int>.GetPooled(num, value));
        }
    }
}

public interface INotifyValueChanged<T>
{
    T value { get; set; }

    void SetValueWithoutNotify(T v);
}

public enum Justify
{
    FlexStart,
    Center,
    FlexEnd,
    SpaceBetween,
    SpaceAround,
    SpaceEvenly
}

public class GroupBox : VisualElement
{
    private Label t;

    public string text
    {
        get
        {
            return t?.text ?? "";
        }
        set
        {
            if (t == null)
            {
                PutIn(0, t = new Label());
            }
            t.text = value;
        }
    }

    internal override void Attribute(string k, string v)
    {
        if (k == "text")
        {
            text = v;
        }
        else
        {
            base.Attribute(k, v);
        }
    }
}

public static class VisualElementExtensions
{
    public static bool RegisterValueChangedCallback<T>(this INotifyValueChanged<T> c, EventCallback<ChangeEvent<T>> f)
    {
        ((VisualElement)c).RegisterCallback(f);
        return true;
    }

    public static void AddManipulator(this VisualElement e, Manipulator m)
    {
        m.target = e;
    }
}

public class Foldout : BaseField<bool>
{
    private readonly VisualElement top = new VisualElement();

    private readonly VisualElement tick = new VisualElement();

    private readonly Label h = new Label();

    private readonly VisualElement body = new VisualElement();

    private string t = "";

    public string text
    {
        get
        {
            return t;
        }
        set
        {
            t = value;
            Show();
        }
    }

    public override VisualElement contentContainer => body ?? this;

    public Foldout()
    {
        h.AddToClassList("unity-foldout__text");
        top.AddToClassList("unity-foldout__toggle");
        tick.AddToClassList("unity-foldout__arrow");
        top.PutIn(0, tick);
        top.PutIn(1, h);
        PutIn(0, top);
        body.AddToClassList("unity-foldout__content");
        PutIn(1, body);
        top.RegisterCallback((ClickEvent _) =>
        {
            value = !value;
        });
        SetValueWithoutNotify(x: true);
    }

    private protected override void Show()
    {
        if (h != null)
        {
            h.text = t;
            tick.arrow = (value ? 1 : 2);
            body.style.display = ((!value) ? DisplayStyle.None : DisplayStyle.Flex);
        }
    }

    internal override void Attribute(string k, string v)
    {
        if (k == "text")
        {
            text = v;
        }
        else
        {
            base.Attribute(k, v);
        }
    }
}

public abstract class PointerEventBase : EventBase
{
    public Vector2 position { get; internal set; }

    public Vector2 localPosition { get; internal set; }

    public Vector2 deltaPosition { get; internal set; }

    public int pointerId { get; internal set; }

    public int button { get; internal set; }

    public int clickCount { get; internal set; } = 1;
}

public enum Align
{
    Auto,
    FlexStart,
    Center,
    FlexEnd,
    Stretch
}

public struct StyleEnum<T> where T : struct
{
    internal bool set;

    public T value;

    public static implicit operator StyleEnum<T>(T v)
    {
        return new StyleEnum<T>
        {
            value = v,
            set = true
        };
    }

    public static implicit operator StyleEnum<T>(StyleKeyword k)
    {
        return default;
    }
}

public struct StyleFloat
{
    internal bool set;

    public float value;

    public static implicit operator StyleFloat(float v)
    {
        return new StyleFloat
        {
            value = v,
            set = true
        };
    }

    public static implicit operator StyleFloat(StyleKeyword k)
    {
        return default;
    }
}

public partial class Slider : BaseSlider<float>
{
    public Slider()
    {
    }

    public Slider(float a, float b)
    {
        lo = a;
        hi = b;
    }

    public Slider(string l, float a, float b)
        : this(a, b)
    {
        label = l;
    }

    private protected override float From(float v)
    {
        return v;
    }

    private protected override float To(float v)
    {
        return v;
    }
}

public sealed class PanelSettings : ScriptableObject
{
    public PanelScaleMode scaleMode = PanelScaleMode.ScaleWithScreenSize;

    [Min(0.01f)]
    public float scale = 1f;

    public Vector2Int referenceResolution = new Vector2Int(1200, 800);

    [Range(0f, 1f)]
    [Tooltip("0 follows the width, 1 the height")]
    public float match;

    public float sortingOrder;

    public StyleSheet themeStyleSheet;
}

public enum PickingMode
{
    Position,
    Ignore
}

public struct StyleColor(Color c)
{
    internal bool set = true;

    public Color value = c;

    public static implicit operator StyleColor(Color v)
    {
        return new StyleColor(v);
    }

    public static implicit operator StyleColor(Color32 v)
    {
        return new StyleColor(v);
    }

    public static implicit operator StyleColor(StyleKeyword k)
    {
        return default;
    }
}

public sealed class FocusOutEvent : EventBase
{
}

public enum LengthUnit
{
    Pixel,
    Percent
}

public enum Visibility
{
    Visible,
    Hidden
}

[DisallowMultipleComponent]
public sealed class UIDocument : MonoBehaviour
{
    private VisualTreeAsset tree;

    internal VisualElement root;

    internal bool dirty;

    internal VisualElement focus;

    private GameObject host;

    private Canvas canvas;

    private int sw;

    private int sh;

    private float k = 1f;

    private static StyleSheet basic;

    private static readonly string[] handed = new string[7] { "color", "font-size", "-unity-font", "-unity-font-style", "-unity-text-align", "white-space", "visibility" };

    private const string Default = "* { font-size: 14px; color: #1d2126; -unity-text-align: upper-left; }\nTemplateContainer { flex-grow: 1; }\nLabel { padding: 2px; }\nButton { background-color: #e4e6e9; border-width: 1px; border-color: #b7bcc3; border-radius: 5px; padding: 6px 12px; margin: 3px; -unity-text-align: middle-center; min-height: 34px; justify-content: center; }\nButton:hover { background-color: #eff1f3; } Button:active { background-color: #c9cdd3; }\n.unity-base-field { flex-direction: row; align-items: center; margin: 3px; min-height: 34px; }\n.unity-base-field__label { min-width: 110px; padding-right: 8px; }\n.unity-toggle__input { width: 24px; height: 24px; background-color: white; border-width: 1px; border-color: #8b929b; border-radius: 4px; align-items: center; justify-content: center; margin-right: 6px; }\n.unity-toggle__checkmark { width: 14px; height: 14px; border-radius: 2px; background-color: #1d8f7a; }\n.unity-radio-button > .unity-toggle__input { border-radius: 12px; } .unity-radio-button .unity-toggle__checkmark { border-radius: 7px; }\n.unity-base-slider__input { flex-grow: 1; height: 28px; min-width: 80px; justify-content: center; padding: 0 10px; }\n.unity-base-slider__tracker { height: 6px; border-radius: 3px; background-color: #c3c8ce; } .unity-base-slider__fill { height: 6px; border-radius: 3px; background-color: #1d8f7a; }\n.unity-base-slider__dragger { position: absolute; top: -7px; margin-left: -10px; width: 20px; height: 20px; border-radius: 10px; background-color: white; border-width: 1px; border-color: #8b929b; }\n.unity-text-field__input { flex-grow: 1; min-height: 34px; min-width: 60px; background-color: white; border-width: 1px; border-color: #8b929b; border-radius: 4px; }\n.unity-popup-field__input { flex-grow: 1; min-height: 34px; background-color: #e4e6e9; border-width: 1px; border-color: #b7bcc3; border-radius: 5px; flex-direction: row; align-items: center; padding: 4px 10px; } .unity-popup-field__text { flex-grow: 1; } .unity-popup-field__arrow { width: 12px; height: 12px; background-color: #1d2126; }\n.unity-popup__shade { position: absolute; left: 0; top: 0; right: 0; bottom: 0; background-color: rgba(0,0,0,0.05); } .unity-popup__list { position: absolute; background-color: white; border-width: 1px; border-color: #b7bcc3; border-radius: 5px; } .unity-popup__item { background-color: rgba(0,0,0,0); border-width: 0; border-radius: 0; margin: 0; -unity-text-align: middle-left; min-height: 40px; } .unity-popup__item--chosen { background-color: #cfe9e3; }\n.unity-progress-bar__background { flex-grow: 1; height: 24px; background-color: #c3c8ce; border-radius: 4px; overflow: hidden; justify-content: center; } .unity-progress-bar__progress { position: absolute; left: 0; top: 0; bottom: 0; background-color: #1d8f7a; } .unity-progress-bar__title { -unity-text-align: middle-center; }\nFoldout { flex-direction: column; align-items: stretch; } .unity-foldout__content { margin-left: 16px; } .unity-foldout__toggle { flex-direction: row; align-items: center; min-height: 34px; } .unity-foldout__arrow { width: 14px; height: 14px; margin: 0 6px 0 2px; background-color: #1d2126; } .unity-foldout__text { -unity-font-style: bold; }\n.unity-scroll-view { flex-shrink: 1; } .unity-scroll-view__content { flex-shrink: 0; }\n.unity-list-view__item { padding: 4px 8px; } .unity-list-view__item--selected { background-color: #cfe9e3; }";

    [Show]
    public PanelSettings panelSettings { get; set; }

    [Show]
    public VisualTreeAsset visualTreeAsset
    {
        get
        {
            return tree;
        }
        set
        {
            tree = value;
            if (Runtime.isPlaying && isActiveAndEnabled)
            {
                Fresh();
            }
        }
    }

    [Show]
    public float sortingOrder { get; set; }

    internal float Scale => k;

    public VisualElement rootVisualElement => root ?? Make();

    private static StyleSheet Basic => basic ?? (basic = StyleSheet.Parse("* { font-size: 14px; color: #1d2126; -unity-text-align: upper-left; }\nTemplateContainer { flex-grow: 1; }\nLabel { padding: 2px; }\nButton { background-color: #e4e6e9; border-width: 1px; border-color: #b7bcc3; border-radius: 5px; padding: 6px 12px; margin: 3px; -unity-text-align: middle-center; min-height: 34px; justify-content: center; }\nButton:hover { background-color: #eff1f3; } Button:active { background-color: #c9cdd3; }\n.unity-base-field { flex-direction: row; align-items: center; margin: 3px; min-height: 34px; }\n.unity-base-field__label { min-width: 110px; padding-right: 8px; }\n.unity-toggle__input { width: 24px; height: 24px; background-color: white; border-width: 1px; border-color: #8b929b; border-radius: 4px; align-items: center; justify-content: center; margin-right: 6px; }\n.unity-toggle__checkmark { width: 14px; height: 14px; border-radius: 2px; background-color: #1d8f7a; }\n.unity-radio-button > .unity-toggle__input { border-radius: 12px; } .unity-radio-button .unity-toggle__checkmark { border-radius: 7px; }\n.unity-base-slider__input { flex-grow: 1; height: 28px; min-width: 80px; justify-content: center; padding: 0 10px; }\n.unity-base-slider__tracker { height: 6px; border-radius: 3px; background-color: #c3c8ce; } .unity-base-slider__fill { height: 6px; border-radius: 3px; background-color: #1d8f7a; }\n.unity-base-slider__dragger { position: absolute; top: -7px; margin-left: -10px; width: 20px; height: 20px; border-radius: 10px; background-color: white; border-width: 1px; border-color: #8b929b; }\n.unity-text-field__input { flex-grow: 1; min-height: 34px; min-width: 60px; background-color: white; border-width: 1px; border-color: #8b929b; border-radius: 4px; }\n.unity-popup-field__input { flex-grow: 1; min-height: 34px; background-color: #e4e6e9; border-width: 1px; border-color: #b7bcc3; border-radius: 5px; flex-direction: row; align-items: center; padding: 4px 10px; } .unity-popup-field__text { flex-grow: 1; } .unity-popup-field__arrow { width: 12px; height: 12px; background-color: #1d2126; }\n.unity-popup__shade { position: absolute; left: 0; top: 0; right: 0; bottom: 0; background-color: rgba(0,0,0,0.05); } .unity-popup__list { position: absolute; background-color: white; border-width: 1px; border-color: #b7bcc3; border-radius: 5px; } .unity-popup__item { background-color: rgba(0,0,0,0); border-width: 0; border-radius: 0; margin: 0; -unity-text-align: middle-left; min-height: 40px; } .unity-popup__item--chosen { background-color: #cfe9e3; }\n.unity-progress-bar__background { flex-grow: 1; height: 24px; background-color: #c3c8ce; border-radius: 4px; overflow: hidden; justify-content: center; } .unity-progress-bar__progress { position: absolute; left: 0; top: 0; bottom: 0; background-color: #1d8f7a; } .unity-progress-bar__title { -unity-text-align: middle-center; }\nFoldout { flex-direction: column; align-items: stretch; } .unity-foldout__content { margin-left: 16px; } .unity-foldout__toggle { flex-direction: row; align-items: center; min-height: 34px; } .unity-foldout__arrow { width: 14px; height: 14px; margin: 0 6px 0 2px; background-color: #1d2126; } .unity-foldout__text { -unity-font-style: bold; }\n.unity-scroll-view { flex-shrink: 1; } .unity-scroll-view__content { flex-shrink: 0; }\n.unity-list-view__item { padding: 4px 8px; } .unity-list-view__item--selected { background-color: #cfe9e3; }"));

    private VisualElement Make()
    {
        root = new TemplateContainer
        {
            name = gameObject.name + "-container"
        };
        root.Doc = this;
        tree?.CloneTree(root);
        dirty = true;
        return root;
    }

    private void Fresh()
    {
        if ((object)host != null)
        {
            Object.Destroy(host);
        }
        host = null;
        root?.Wipe();
        Make();
    }

    private void OnEnable()
    {
        if (root == null)
        {
            Make();
        }
        dirty = true;
        if ((object)host != null)
        {
            host.SetActive(v: true);
        }
    }

    private void OnDisable()
    {
        if ((object)host != null && !host.destroyed)
        {
            host.SetActive(v: false);
        }
    }

    private void OnDestroy()
    {
        if ((object)host != null && !host.destroyed)
        {
            Object.Destroy(host);
        }
    }

    internal void Focus(VisualElement e)
    {
        if (e != focus)
        {
            if (focus != null)
            {
                focus.focused = false;
                focus.Send(new FocusOutEvent());
            }
            focus = e;
            if (e != null)
            {
                e.focused = true;
                e.Send(new FocusInEvent());
            }
            dirty = true;
        }
    }

    internal Vector2 ToPanel(Vector2 s)
    {
        return new Vector2(s.x / k, ((float)Screen.height - s.y) / k);
    }

    private void LateUpdate()
    {
        foreach (VisualElement item in root.Walk())
        {
            if (item is ScrollView scrollView)
            {
                scrollView.Glide(Time.unscaledDeltaTime);
            }
        }
        if (Screen.width != sw || Screen.height != sh)
        {
            dirty = true;
        }
        for (int i = 0; i < 4; i++)
        {
            if (!dirty)
            {
                break;
            }
            dirty = false;
            Paint();
        }
    }

    private void Paint()
    {
        sw = Screen.width;
        sh = Screen.height;
        PanelSettings panelSettings = this.panelSettings;
        float num = ((!(panelSettings == null)) ? (panelSettings.scaleMode switch
        {
            PanelScaleMode.ConstantPixelSize => panelSettings.scale, 
            PanelScaleMode.ConstantPhysicalSize => Screen.dpi / 96f * panelSettings.scale, 
            _ => MathF.Pow(2f, Mathf.Lerp(MathF.Log2((float)sw / (float)Math.Max(1, panelSettings.referenceResolution.x)), MathF.Log2((float)sh / (float)Math.Max(1, panelSettings.referenceResolution.y)), panelSettings.match)) * panelSettings.scale, 
        }) : Mathf.Max(0.1f, (float)Mathf.Min(sw, sh) / 400f));
        k = num;
        k = Mathf.Max(0.01f, k);
        if ((object)host == null || host.destroyed)
        {
            host = new GameObject("Panel")
            {
                hideFlags = HideFlags.DontSave
            };
            canvas = host.AddComponent<Canvas>();
            host.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            host.AddComponent<GraphicRaycaster>();
            if (EventSystem.current == null)
            {
                GameObject gameObject = new GameObject("EventSystem");
                gameObject.AddComponent<EventSystem>();
                gameObject.AddComponent<StandaloneInputModule>();
            }
        }
        host.GetComponent<CanvasScaler>().scaleFactor = k;
        canvas.sortingOrder = (int)(sortingOrder + (panelSettings?.sortingOrder ?? 0f));
        List<StyleSheet> list = new List<StyleSheet> { Basic };
        if (panelSettings?.themeStyleSheet != null)
        {
            list.Add(panelSettings.themeStyleSheet);
        }
        Styles(root, list, null);
        float w = (float)sw / k;
        float h = (float)sh / k;
        root.rect = new Rect(0f, 0f, w, h);
        Flex.Lay(root, 0f, 0f, w, h);
        Show(root, host.transform, default, 1f, 0);
    }

    private void Styles(VisualElement e, List<StyleSheet> sheets, Dictionary<string, object> up)
    {
        if (e.styleSheets.Count > 0)
        {
            List<StyleSheet> list = sheets;
            List<StyleSheet> styleSheets = e.styleSheets;
            int num = list.Count + styleSheets.Count;
            List<StyleSheet> list2 = new List<StyleSheet>(num);
            CollectionsMarshal.SetCount(list2, num);
            Span<StyleSheet> span = CollectionsMarshal.AsSpan(list2);
            int num2 = 0;
            Span<StyleSheet> span2 = CollectionsMarshal.AsSpan(list);
            span2.CopyTo(span.Slice(num2, span2.Length));
            num2 += span2.Length;
            Span<StyleSheet> span3 = CollectionsMarshal.AsSpan(styleSheets);
            span3.CopyTo(span.Slice(num2, span3.Length));
            num2 += span3.Length;
            sheets = list2;
        }
        Dictionary<string, object> dictionary = new Dictionary<string, object>();
        if (up != null)
        {
            string[] array = handed;
            foreach (string key in array)
            {
                if (up.TryGetValue(key, out var value))
                {
                    dictionary[key] = value;
                }
            }
        }
        string key2;
        object value2;
        for (int i = 0; i < sheets.Count; i++)
        {
            foreach (var item in from r in sheets[i].rules
                where StyleSheet.Meets(r.s, e)
                orderby r.s.weight
                select r)
            {
                foreach (KeyValuePair<string, object> item2 in item.d)
                {
                    item2.Deconstruct(out key2, out value2);
                    string key3 = key2;
                    object value3 = value2;
                    dictionary[key3] = value3;
                }
            }
        }
        foreach (KeyValuePair<string, object> item3 in e.style.All)
        {
            item3.Deconstruct(out key2, out value2);
            string key4 = key2;
            object value4 = value2;
            dictionary[key4] = value4;
        }
        e.got = dictionary;
        foreach (VisualElement kid in e.kids)
        {
            Styles(kid, sheets, dictionary);
        }
    }

    private void Show(VisualElement e, Transform into, Vector2 from, float alpha, int order)
    {
        if (e.V<StyleEnum<DisplayStyle>>("display").value == DisplayStyle.None)
        {
            e.go?.SetActive(v: false);
            return;
        }
        if ((object)e.go == null || e.go.destroyed)
        {
            e.go = new GameObject((e.name == "") ? e.GetType().Name : e.name)
            {
                hideFlags = HideFlags.DontSave
            };
            e.go.transform.SetParent(into, keepWorld: false);
            e.box = e.go.AddComponent<PanelBox>();
            e.box.e = e;
            RectTransform rectTransform = e.box.rectTransform;
            Vector2 vector = (rectTransform.pivot = new Vector2(0f, 1f));
            Vector2 anchorMin = (rectTransform.anchorMax = vector);
            rectTransform.anchorMin = anchorMin;
            e.Built();
        }
        e.go.SetActive(v: true);
        if (e.go.transform.GetSiblingIndex() != order)
        {
            e.go.transform.SetSiblingIndex(order);
        }
        Rect rect = e.rect;
        RectTransform rectTransform2 = e.box.rectTransform;
        Vector2 size = rectTransform2.rect.size;
        rectTransform2.pivot = new Vector2(0.5f, 0.5f);
        rectTransform2.sizeDelta = rect.size;
        Vector2 vector4;
        if (!e.style.All.ContainsKey("translate") && !e.got.ContainsKey("translate"))
        {
            vector4 = default;
        }
        else
        {
            vector4 = ((e.got["translate"] is Vector2 vector5) ? vector5 : default(Vector2));
        }
        rectTransform2.anchoredPosition = new Vector2(rect.x - from.x + rect.width / 2f + vector4.x, 0f - (rect.y - from.y + rect.height / 2f + vector4.y));
        rectTransform2.localEulerAngles = new Vector3(0f, 0f, (e.got.GetValueOrDefault("rotate") is float num) ? (0f - num) : 0f);
        rectTransform2.localScale = ((e.got.GetValueOrDefault("scale") is Vector2 vector6) ? new Vector3(vector6.x, vector6.y, 1f) : Vector3.one);
        bool flag = e.V<StyleEnum<Visibility>>("visibility").value == Visibility.Visible;
        StyleFloat styleFloat = e.V<StyleFloat>("opacity");
        if (styleFloat.set)
        {
            alpha *= styleFloat.value;
        }
        if (!e.enabledSelf)
        {
            alpha *= 0.5f;
        }
        PanelBox box = e.box;
        box.enabled = flag;
        box.fill = A(e.V<StyleColor>("background-color"));
        StyleBackground styleBackground = e.V<StyleBackground>("background-image");
        box.tex = styleBackground.sprite?.texture ?? styleBackground.texture;
        if (box.tex != null)
        {
            StyleColor styleColor = e.V<StyleColor>("-unity-background-image-tint-color");
            Color color = (styleColor.set ? styleColor.value : Color.white);
            Color tint = color;
            tint.a = color.a * alpha;
            box.tint = tint;
            Sprite sprite = styleBackground.sprite;
            if ((object)sprite != null)
            {
                Rect textureRect = sprite.textureRect;
                box.uv = new Rect(textureRect.x / (float)box.tex.width, textureRect.y / (float)box.tex.height, textureRect.width / (float)box.tex.width, textureRect.height / (float)box.tex.height);
            }
            else
            {
                box.uv = new Rect(0f, 0f, 1f, 1f);
            }
        }
        string[] array = new string[4] { "top", "right", "bottom", "left" };
        for (int i = 0; i < 4; i++)
        {
            box.edge[i] = A(e.V<StyleColor>("border-" + array[i] + "-color"));
            box.wide[i] = e.V<StyleFloat>("border-" + array[i] + "-width").value;
        }
        string[] array2 = new string[4] { "top-left", "top-right", "bottom-right", "bottom-left" };
        for (int j = 0; j < 4; j++)
        {
            box.round[j] = e.V<StyleLength>("border-" + array2[j] + "-radius").Of(Mathf.Min(rect.width, rect.height)).GetValueOrDefault();
        }
        box.raycastTarget = e.pickingMode == PickingMode.Position && e.enabledInHierarchy && e != root;
        box.SetAllDirty();
        bool flag2 = e is ScrollView || e.V<StyleEnum<Overflow>>("overflow").value == Overflow.Hidden;
        RectMask2D component = e.go.GetComponent<RectMask2D>();
        if (flag2 && component == null)
        {
            e.go.AddComponent<RectMask2D>();
        }
        else if (!flag2 && component != null)
        {
            Object.Destroy(component);
        }
        int num2 = 0;
        string words_ = e.Words_;
        if (words_ != null && words_.Length > 0)
        {
            if ((object)e.label == null || e.label.destroyed)
            {
                GameObject gameObject = new GameObject("text")
                {
                    hideFlags = HideFlags.DontSave
                };
                gameObject.transform.SetParent(e.go.transform, keepWorld: false);
                e.label = gameObject.AddComponent<TextMeshProUGUI>();
                e.label.raycastTarget = false;
                RectTransform rectTransform3 = e.label.rectTransform;
                rectTransform3.anchorMin = default;
                rectTransform3.anchorMax = Vector2.one;
            }
            TextMeshProUGUI label = e.label;
            label.enabled = flag;
            Flex.Dress(label, e);
            label.text = words_;
            Color tint = label.color;
            tint.a = label.color.a * alpha;
            label.color = tint;
            Vector4 vector7 = Flex.Edges(e, "padding", rect.width) + Flex.Border(e);
            label.rectTransform.offsetMin = new Vector2(vector7.w, vector7.z);
            label.rectTransform.offsetMax = new Vector2(0f - vector7.y, 0f - vector7.x);
            label.transform.SetSiblingIndex(0);
            num2 = 1;
        }
        else if ((object)e.label != null && !e.label.destroyed)
        {
            e.label.enabled = false;
        }
        foreach (VisualElement kid in e.kids)
        {
            Show(kid, e.go.transform, rect.position, alpha, num2);
            if (kid.V<StyleEnum<DisplayStyle>>("display").value != DisplayStyle.None)
            {
                num2++;
            }
        }
        if (e is TextField textField)
        {
            textField.Built();
        }
        e.Laid();
        if (size != rect.size)
        {
            e.Send(new GeometryChangedEvent
            {
                bubbles = false,
                oldRect = new Rect(0f, 0f, size.x, size.y),
                newRect = rect
            });
        }
        Color A(StyleColor c)
        {
            if (!c.set)
            {
                return Color.clear;
            }
            Color value = c.value;
            value.a = c.value.a * alpha;
            return value;
        }
    }

    internal static void TickAll()
    {
        Schedule.Tick();
    }
}

public class EnumField : DropdownField
{
    private Type t;

    public new Enum value
    {
        get
        {
            if (!(t == null))
            {
                return (Enum)Enum.Parse(t, base.value);
            }
            return null;
        }
        set
        {
            base.value = value.ToString();
        }
    }

    public EnumField()
    {
    }

    public EnumField(Enum v)
    {
        Init(v);
    }

    public EnumField(string l, Enum v)
        : this(v)
    {
        label = l;
    }

    public void Init(Enum v)
    {
        t = v.GetType();
        choices = Enum.GetNames(t).ToList();
        SetValueWithoutNotify(v.ToString());
    }
}

public class RadioButton : Toggle
{
    public RadioButton()
    {
        AddToClassList("unity-radio-button");
    }

    private protected override void Own(EventBase e)
    {
        if (!(e is ClickEvent) || !enabledInHierarchy || value)
        {
            return;
        }
        value = true;
        if (parent == null)
        {
            return;
        }
        foreach (VisualElement item in parent.Children())
        {
            if (item is RadioButton radioButton && radioButton != this)
            {
                radioButton.value = false;
            }
        }
    }
}

public partial class Toggle : BaseField<bool>
{
    private readonly VisualElement mark;

    private Label t;

    public string text
    {
        get
        {
            return t?.text ?? "";
        }
        set
        {
            if (t == null)
            {
                PutIn(kids.Count, t = new Label());
            }
            t.text = value;
        }
    }

    internal override bool isChecked => value;

    public Toggle()
    {
        VisualElement visualElement = In("unity-toggle__input");
        mark = new VisualElement();
        mark.AddToClassList("unity-toggle__checkmark");
        visualElement.Add(mark);
        Show();
    }

    public Toggle(string l)
        : this()
    {
        label = l;
    }

    private protected override void Show()
    {
        if (mark != null)
        {
            mark.style.visibility = ((!value) ? Visibility.Hidden : Visibility.Visible);
        }
    }

    private protected override void Own(EventBase e)
    {
        if (e is ClickEvent && enabledInHierarchy)
        {
            value = !value;
        }
    }

    internal override void Attribute(string k, string v)
    {
        if (k == "text")
        {
            text = v;
        }
        else
        {
            base.Attribute(k, v);
        }
    }
}

public sealed class PointerLeaveEvent : PointerEventBase
{
}

public sealed class AttachToPanelEvent : EventBase
{
}

public sealed class PointerMoveEvent : PointerEventBase
{
}

public abstract class TextElement : VisualElement
{
    private string t = "";

    public virtual string text
    {
        get
        {
            return t;
        }
        set
        {
            if (!(t == value))
            {
                t = value ?? "";
                Dirty();
            }
        }
    }

    public bool enableRichText { get; set; } = true;

    internal override string Words_ => t;

    internal override void Attribute(string k, string v)
    {
        if (k == "text")
        {
            text = v.Replace("\\n", "\n");
        }
        else
        {
            base.Attribute(k, v);
        }
    }
}

internal static class Flex
{
    private static readonly TextMeshProUGUI ruler = new TextMeshProUGUI();

    private static float N(StyleLength l, float all)
    {
        return l.Of(all).GetValueOrDefault();
    }

    internal static Vector4 Edges(VisualElement e, string k, float all)
    {
        return new Vector4(N(e.V<StyleLength>(k + "-top"), all), N(e.V<StyleLength>(k + "-right"), all), N(e.V<StyleLength>(k + "-bottom"), all), N(e.V<StyleLength>(k + "-left"), all));
    }

    internal static Vector4 Border(VisualElement e)
    {
        return new Vector4(e.V<StyleFloat>("border-top-width").value, e.V<StyleFloat>("border-right-width").value, e.V<StyleFloat>("border-bottom-width").value, e.V<StyleFloat>("border-left-width").value);
    }

    private static float Lim(VisualElement e, string axis, float v, float all)
    {
        float? num = e.V<StyleLength>("max-" + axis).Of(all);
        if (num.HasValue)
        {
            float valueOrDefault = num.GetValueOrDefault();
            v = Mathf.Min(v, valueOrDefault);
        }
        num = e.V<StyleLength>("min-" + axis).Of(all);
        if (num.HasValue)
        {
            float valueOrDefault2 = num.GetValueOrDefault();
            v = Mathf.Max(v, valueOrDefault2);
        }
        return Mathf.Max(0f, v);
    }

    internal static void Dress(TMP_Text l, VisualElement e)
    {
        l.fontSize = e.V<StyleLength>("font-size").Of(0f) ?? 14f;
        l.font = e.V<StyleFont>("-unity-font").value;
        FontStyle value = e.V<StyleEnum<FontStyle>>("-unity-font-style").value;
        l.fontStyle = (FontStyles)(((value == FontStyle.Bold || value == FontStyle.BoldAndItalic) ? 1 : 0) | ((value == FontStyle.Italic || value == FontStyle.BoldAndItalic) ? 2 : 0));
        StyleColor styleColor = e.V<StyleColor>("color");
        l.color = (styleColor.set ? styleColor.value : Color.black);
        l.enableWordWrapping = e.V<StyleEnum<WhiteSpace>>("white-space").value == WhiteSpace.Normal;
        l.richText = (e as TextElement)?.enableRichText ?? true;
        l.alignment = e.V<StyleEnum<TextAnchor>>("-unity-text-align").value switch
        {
            TextAnchor.UpperCenter => TextAlignmentOptions.Top, 
            TextAnchor.UpperRight => TextAlignmentOptions.TopRight, 
            TextAnchor.MiddleLeft => TextAlignmentOptions.Left, 
            TextAnchor.MiddleCenter => TextAlignmentOptions.Center, 
            TextAnchor.MiddleRight => TextAlignmentOptions.Right, 
            TextAnchor.LowerLeft => TextAlignmentOptions.BottomLeft, 
            TextAnchor.LowerCenter => TextAlignmentOptions.Bottom, 
            TextAnchor.LowerRight => TextAlignmentOptions.BottomRight, 
            _ => TextAlignmentOptions.TopLeft, 
        };
    }

    private static Vector2 Text(VisualElement e, float wide)
    {
        string words_ = e.Words_;
        if (words_ == null || words_.Length <= 0)
        {
            return default;
        }
        Dress(ruler, e);
        bool flag = ruler.enableWordWrapping && float.IsFinite(wide);
        Vector2 preferredValues = ruler.GetPreferredValues(words_, flag ? Mathf.Max(1f, wide) : 0f, 0f);
        return new Vector2(MathF.Ceiling(preferredValues.x + 0.5f), MathF.Ceiling(preferredValues.y));
    }

    private static bool Row(VisualElement e)
    {
        return e.V<StyleEnum<FlexDirection>>("flex-direction").value >= FlexDirection.Row;
    }

    private static IEnumerable<VisualElement> Flow(VisualElement e)
    {
        return e.kids.Where((VisualElement k) => k.V<StyleEnum<DisplayStyle>>("display").value == DisplayStyle.Flex && k.V<StyleEnum<Position>>("position").value == Position.Relative);
    }

    private static Align Al(VisualElement e, VisualElement k)
    {
        Align align = k.V<StyleEnum<Align>>("align-self").value;
        if (align == Align.Auto)
        {
            align = (e.got.ContainsKey("align-items") ? e.V<StyleEnum<Align>>("align-items").value : Align.Stretch);
        }
        if (align != Align.Auto)
        {
            return align;
        }
        return Align.Stretch;
    }

    private static void Share(List<VisualElement> ks, float[] sz, float edges, float room, string axis)
    {
        float[] first = (float[])sz.Clone();
        bool[] array = new bool[sz.Length];
        bool grow = room - edges - sz.Sum() > 0f;
        for (int i = 0; i <= sz.Length; i++)
        {
            float num = room - edges;
            float num2 = 0f;
            for (int j = 0; j < sz.Length; j++)
            {
                num -= (array[j] ? sz[j] : first[j]);
                if (!array[j])
                {
                    num2 += Part(j);
                }
            }
            if (num2 <= 0f || grow != num > 0f)
            {
                break;
            }
            if (grow && num2 < 1f)
            {
                num *= num2;
            }
            float num3 = 0f;
            float[] array2 = new float[sz.Length];
            for (int k = 0; k < sz.Length; k++)
            {
                if (!array[k])
                {
                    float num4 = first[k] + num * Part(k) / num2;
                    array2[k] = Lim(ks[k], axis, num4, room);
                    num3 += array2[k] - num4;
                }
            }
            bool flag = false;
            for (int l = 0; l < sz.Length; l++)
            {
                if (!array[l])
                {
                    float num5 = first[l] + num * Part(l) / num2;
                    sz[l] = array2[l];
                    if (num3 != 0f && array2[l] != num5 && num3 > 0f == array2[l] > num5)
                    {
                        flag = (array[l] = true);
                    }
                }
            }
            if (!flag)
            {
                break;
            }
        }
        float Part(int num6)
        {
            if (!grow)
            {
                StyleFloat styleFloat = ks[num6].V<StyleFloat>("flex-shrink");
                return (styleFloat.set ? styleFloat.value : 1f) * first[num6];
            }
            return ks[num6].V<StyleFloat>("flex-grow").value;
        }
    }

    private static Vector2 Want(VisualElement e, float availW, float availH, float allW, float allH, bool filled = false)
    {
        Vector4 vector = Edges(e, "padding", allW) + Border(e);
        float? num = e.V<StyleLength>("width").Of(allW);
        float? num2 = e.V<StyleLength>("height").Of(allH);
        if (filled)
        {
            float valueOrDefault = num.GetValueOrDefault();
            if (!num.HasValue)
            {
                valueOrDefault = availW;
                num = valueOrDefault;
            }
        }
        if (num.HasValue)
        {
            float valueOrDefault2 = num.GetValueOrDefault();
            if (num2.HasValue)
            {
                float valueOrDefault3 = num2.GetValueOrDefault();
                return new Vector2(Lim(e, "width", valueOrDefault2, allW), Lim(e, "height", valueOrDefault3, allH));
            }
        }
        if (num.HasValue)
        {
            float valueOrDefault4 = num.GetValueOrDefault();
            num = Lim(e, "width", valueOrDefault4, allW);
        }
        float num3 = Mathf.Max(0f, (num ?? availW) - vector.y - vector.w);
        float num4 = Mathf.Max(0f, (num2 ?? availH) - vector.x - vector.z);
        float? num5 = e.V<StyleLength>("max-width").Of(allW);
        if (num5.HasValue)
        {
            float valueOrDefault5 = num5.GetValueOrDefault();
            num3 = Mathf.Min(num3, valueOrDefault5 - vector.y - vector.w);
        }
        Vector2 vector2 = Text(e, num3);
        float a = 0f;
        float num6 = 0f;
        float num7 = 0f;
        float num8 = 0f;
        bool flag = Row(e);
        bool flag2 = e.V<StyleEnum<Wrap>>("flex-wrap").value != Wrap.NoWrap;
        if (e is ScrollView scrollView)
        {
            if (scrollView.mode != ScrollViewMode.Horizontal)
            {
                num4 = float.PositiveInfinity;
            }
            if (scrollView.mode != ScrollViewMode.Vertical)
            {
                num3 = float.PositiveInfinity;
            }
        }
        float num9 = (num.HasValue ? num3 : float.NaN);
        float allH2 = (num2.HasValue ? num4 : float.NaN);
        List<VisualElement> list = Flow(e).ToList();
        if (flag && !flag2 && num.HasValue && float.IsFinite(num3))
        {
            float[] array = new float[list.Count];
            float num10 = 0f;
            for (int i = 0; i < array.Length; i++)
            {
                Vector4 vector3 = Edges(list[i], "margin", num3);
                num10 += vector3.y + vector3.w;
                int num11 = i;
                num5 = list[i].V<StyleLength>("flex-basis").Of(num3);
                array[num11] = (num5.HasValue ? Lim(v: num5.GetValueOrDefault(), e: list[i], axis: "width", all: num3) : Want(list[i], num3 - vector3.y - vector3.w, num4, num9, allH2).x);
            }
            Share(list, array, num10, num3, "width");
            for (int j = 0; j < array.Length; j++)
            {
                Vector4 vector4 = Edges(list[j], "margin", num3);
                num8 = Mathf.Max(num8, Want(list[j], array[j], num4 - vector4.x - vector4.z, array[j], allH2, filled: true).y + vector4.x + vector4.z);
            }
            a = num3;
            num6 = num8;
        }
        else
        {
            foreach (VisualElement item in list)
            {
                Vector4 vector5 = Edges(item, "margin", num9);
                Vector2 vector6 = Want(item, num3 - vector5.y - vector5.w, num4 - vector5.x - vector5.z, num9, allH2, !flag && num.HasValue && Al(e, item) == Align.Stretch && item.V<StyleLength>("width").Auto);
                float num12 = vector6.x + vector5.y + vector5.w;
                float num13 = vector6.y + vector5.x + vector5.z;
                if (flag)
                {
                    if (flag2 && num7 > 0f && num7 + num12 > num3 + 0.01f)
                    {
                        a = Mathf.Max(a, num7);
                        num6 += num8;
                        num7 = (num8 = 0f);
                    }
                    num7 += num12;
                    num8 = Mathf.Max(num8, num13);
                }
                else
                {
                    num7 += num13;
                    num8 = Mathf.Max(num8, num12);
                }
            }
            if (flag)
            {
                a = Mathf.Max(a, num7);
                num6 += num8;
            }
            else
            {
                a = num8;
                num6 = num7;
            }
        }
        return new Vector2(Lim(e, "width", num ?? (Mathf.Max(a, vector2.x) + vector.y + vector.w), allW), Lim(e, "height", num2 ?? (Mathf.Max(num6, vector2.y) + vector.x + vector.z), allH));
    }

    internal static void Lay(VisualElement e, float x, float y, float w, float h)
    {
        e.rect = new Rect(x, y, w, h);
        Vector4 vector = Edges(e, "padding", w) + Border(e);
        float num = x + vector.w;
        float num2 = y + vector.x;
        float num3 = Mathf.Max(0f, w - vector.y - vector.w);
        float num4 = Mathf.Max(0f, h - vector.x - vector.z);
        FlexDirection value = e.V<StyleEnum<FlexDirection>>("flex-direction").value;
        bool row = value >= FlexDirection.Row;
        bool flag = value == FlexDirection.ColumnReverse || value == FlexDirection.RowReverse;
        Wrap value2 = e.V<StyleEnum<Wrap>>("flex-wrap").value;
        float num5 = (row ? num3 : num4);
        float num6 = (row ? num4 : num3);
        bool flag2 = e is ScrollView scrollView && (row ? (scrollView.mode != ScrollViewMode.Vertical) : (scrollView.mode != ScrollViewMode.Horizontal));
        List<VisualElement> list = Flow(e).ToList();
        List<List<(VisualElement, float, float, Vector4)>> list2 = new List<List<(VisualElement, float, float, Vector4)>>
        {
            new List<(VisualElement, float, float, Vector4)>()
        };
        float num7 = 0f;
        foreach (VisualElement item6 in list)
        {
            Vector4 item = Edges(item6, "margin", num3);
            float num8 = (row ? (item.y + item.w) : (item.x + item.z));
            float num9 = (row ? (item.x + item.z) : (item.y + item.w));
            Align align = Al(e, item6);
            bool flag3 = !item6.V<StyleLength>(row ? "height" : "width").Auto;
            float availW;
            if (row)
            {
                availW = (flag2 ? float.PositiveInfinity : (num3 - num8));
            }
            else
            {
                availW = num3 - num9;
            }
            float availH;
            if (row)
            {
                availH = num4 - num9;
            }
            else
            {
                availH = (flag2 ? float.PositiveInfinity : (num4 - num8));
            }
            Vector2 vector2 = Want(item6, availW, availH, num3, (flag2 && !row) ? float.NaN : num4, !row && value2 == Wrap.NoWrap && align == Align.Stretch && !flag3);
            float num10 = (row ? vector2.x : vector2.y);
            float? num11 = item6.V<StyleLength>("flex-basis").Of(num5);
            if (num11.HasValue)
            {
                float valueOrDefault = num11.GetValueOrDefault();
                num10 = Lim(item6, row ? "width" : "height", Mathf.Max(valueOrDefault, 0f), num5);
            }
            if (value2 != Wrap.NoWrap)
            {
                if (list2[list2.Count - 1].Count > 0 && num7 + num10 + num8 > num5 + 0.01f)
                {
                    list2.Add(new List<(VisualElement, float, float, Vector4)>());
                    num7 = 0f;
                }
            }
            num7 += num10 + num8;
            List<(VisualElement, float, float, Vector4)> list3 = list2[list2.Count - 1];
            float item2 = num10;
            float item3;
            if (align == Align.Stretch && !flag3 && value2 == Wrap.NoWrap)
            {
                item3 = Lim(item6, row ? "height" : "width", num6 - num9, num6);
            }
            else
            {
                item3 = (row ? vector2.y : vector2.x);
            }
            list3.Add((item6, item2, item3, item));
        }
        float num12 = 0f;
        if (value2 == Wrap.WrapReverse)
        {
            list2.Reverse();
        }
        foreach (List<(VisualElement, float, float, Vector4)> item7 in list2)
        {
            if (item7.Count == 0)
            {
                continue;
            }
            float num13 = item7.Sum(((VisualElement k, float main, float cross, Vector4 m) z) => z.main + (row ? (z.m.y + z.m.w) : (z.m.x + z.m.z)));
            float num14 = num5 - num13;
            float[] array = item7.Select(((VisualElement k, float main, float cross, Vector4 m) z) => z.main).ToArray();
            if (!flag2)
            {
                Share(item7.Select(((VisualElement k, float main, float cross, Vector4 m) z) => z.k).ToList(), array, num13 - item7.Sum(((VisualElement k, float main, float cross, Vector4 m) z) => z.main), num5, row ? "width" : "height");
            }
            float num15 = 0f;
            for (int num16 = 0; num16 < array.Length; num16++)
            {
                num15 += array[num16] + (row ? (item7[num16].Item4.y + item7[num16].Item4.w) : (item7[num16].Item4.x + item7[num16].Item4.z));
            }
            num14 = (flag2 ? 0f : (num5 - num15));
            int num17 = item7.Sum(((VisualElement k, float main, float cross, Vector4 m) z) => (Au(z.k, row ? "margin-left" : "margin-top") ? 1 : 0) + (Au(z.k, row ? "margin-right" : "margin-bottom") ? 1 : 0));
            float num18 = 0f;
            float num19 = 0f;
            if (num17 == 0)
            {
                switch (e.V<StyleEnum<Justify>>("justify-content").value)
                {
                case Justify.Center:
                    num18 = num14 / 2f;
                    break;
                case Justify.FlexEnd:
                    num18 = num14;
                    break;
                case Justify.SpaceBetween:
                    if (array.Length > 1 && num14 > 0f)
                    {
                        num19 = num14 / (float)(array.Length - 1);
                    }
                    break;
                case Justify.SpaceAround:
                    if (num14 > 0f)
                    {
                        num19 = num14 / (float)array.Length;
                        num18 = num19 / 2f;
                    }
                    break;
                case Justify.SpaceEvenly:
                    if (num14 > 0f)
                    {
                        num19 = num14 / (float)(array.Length + 1);
                        num18 = num19;
                    }
                    break;
                }
            }
            float num20 = ((num17 > 0 && num14 > 0f) ? (num14 / (float)num17) : 0f);
            float num21 = ((value2 == Wrap.NoWrap) ? num6 : item7.Max(((VisualElement k, float main, float cross, Vector4 m) z) => z.cross + (row ? (z.m.x + z.m.z) : (z.m.y + z.m.w))));
            for (int num22 = 0; num22 < item7.Count; num22++)
            {
                (VisualElement, float, float, Vector4) tuple = item7[num22];
                VisualElement item4 = tuple.Item1;
                float num23 = tuple.Item3;
                Vector4 item5 = tuple.Item4;
                float num24 = (row ? item5.w : item5.x);
                float num25 = (row ? item5.y : item5.z);
                float num26 = (row ? item5.x : item5.w);
                float num27 = (row ? item5.z : item5.y);
                if (Au(item4, row ? "margin-left" : "margin-top"))
                {
                    num24 += num20;
                }
                if (Au(item4, row ? "margin-right" : "margin-bottom"))
                {
                    num25 += num20;
                }
                Align align2 = Al(e, item4);
                if (value2 != Wrap.NoWrap && (align2 == Align.Auto || align2 == Align.Stretch) && item4.V<StyleLength>(row ? "height" : "width").Auto)
                {
                    num23 = Lim(item4, row ? "height" : "width", num21 - num26 - num27, num6);
                }
                if ((!row && align2 != Align.Auto && align2 != Align.Stretch) | row)
                {
                    Vector2 vector3 = (row ? Want(item4, array[num22], num4 - num26 - num27, array[num22], num4, filled: true) : new Vector2(num23, 0f));
                    if (row && align2 != Align.Auto && align2 != Align.Stretch && item4.V<StyleLength>("height").Auto)
                    {
                        num23 = vector3.y;
                    }
                }
                float num28 = num21 - num23 - num26 - num27;
                float num29 = align2 switch
                {
                    Align.Center => num28 / 2f, 
                    Align.FlexEnd => num28, 
                    _ => 0f, 
                };
                if (Au(item4, row ? "margin-top" : "margin-left") && Au(item4, row ? "margin-bottom" : "margin-right"))
                {
                    num29 = num28 / 2f;
                }
                float num30 = num18 + num24;
                if (flag)
                {
                    num30 = num5 - num18 - num24 - array[num22];
                }
                if (row)
                {
                    Lay(item4, num + num30, num2 + num12 + num26 + num29, array[num22], num23);
                }
                else
                {
                    Lay(item4, num + num12 + num26 + num29, num2 + num30, num23, array[num22]);
                }
                num18 += num24 + array[num22] + num25 + num19;
            }
            num12 += num21;
        }
        foreach (VisualElement kid in e.kids)
        {
            if (kid.V<StyleEnum<Position>>("position").value == Position.Absolute && kid.V<StyleEnum<DisplayStyle>>("display").value == DisplayStyle.Flex)
            {
                Vector4 vector4 = Border(e);
                float num31 = x + vector4.w;
                float num32 = y + vector4.x;
                float num33 = w - vector4.w - vector4.y;
                float num34 = h - vector4.x - vector4.z;
                Vector4 vector5 = Edges(kid, "margin", num33);
                float? num35 = kid.V<StyleLength>("left").Of(num33);
                float? num36 = kid.V<StyleLength>("top").Of(num34);
                float? num37 = kid.V<StyleLength>("right").Of(num33);
                float? num38 = kid.V<StyleLength>("bottom").Of(num34);
                Vector2 vector6 = Want(kid, num33, num34, num33, num34);
                float num39 = ((kid.V<StyleLength>("width").Auto && num35.HasValue && num37.HasValue) ? Lim(kid, "width", num33 - num35.Value - num37.Value - vector5.y - vector5.w, num33) : vector6.x);
                float num40 = ((kid.V<StyleLength>("height").Auto && num36.HasValue && num38.HasValue) ? Lim(kid, "height", num34 - num36.Value - num38.Value - vector5.x - vector5.z, num34) : vector6.y);
                float num41;
                if (num35.HasValue)
                {
                    num41 = num31 + num35.Value + vector5.w;
                }
                else
                {
                    num41 = (num37.HasValue ? (num31 + num33 - num37.Value - vector5.y - num39) : (num31 + vector5.w));
                }
                float x2 = num41;
                float y2;
                if (num36.HasValue)
                {
                    y2 = num32 + num36.Value + vector5.x;
                }
                else
                {
                    y2 = (num38.HasValue ? (num32 + num34 - num38.Value - vector5.z - num40) : (num32 + vector5.x));
                }
                Lay(kid, x2, y2, num39, num40);
            }
        }
        static bool Au(VisualElement k, string n)
        {
            StyleLength styleLength = k.V<StyleLength>(n);
            if (styleLength.set)
            {
                return styleLength.keyword == StyleKeyword.Auto;
            }
            return false;
        }
    }
}

public enum PanelScaleMode
{
    ConstantPixelSize,
    ConstantPhysicalSize,
    ScaleWithScreenSize
}

public class Label : TextElement
{
    public Label()
    {
    }

    public Label(string t)
    {
        text = t;
    }
}

public sealed class PointerEnterEvent : PointerEventBase
{
}

public sealed class Schedule(VisualElement e)
{
    public sealed class Item : IVisualElementScheduledItem
    {
        internal Action run;

        internal float next;

        internal float every = -1f;

        internal bool off;

        internal Func<bool> until;

        public IVisualElementScheduledItem Every(long ms)
        {
            every = (float)ms / 1000f;
            return this;
        }

        public IVisualElementScheduledItem StartingIn(long ms)
        {
            next = Time.unscaledTime + (float)ms / 1000f;
            return this;
        }

        public IVisualElementScheduledItem Until(Func<bool> f)
        {
            until = f;
            return this;
        }

        public void Pause()
        {
            off = true;
        }

        public void Resume()
        {
            off = false;
        }
    }

    internal static readonly List<(VisualElement e, Item i)> all = new List<(VisualElement, Item)>();

    public IVisualElementScheduledItem Execute(Action a)
    {
        Item item = new Item
        {
            run = a,
            next = Time.unscaledTime
        };
        all.Add((e, item));
        return item;
    }

    internal static void Tick()
    {
        (VisualElement, Item)[] array = all.ToArray();
        for (int i = 0; i < array.Length; i++)
        {
            (VisualElement, Item) item = array[i];
            Item item2 = item.Item2;
            if (item2.off || Time.unscaledTime < item2.next)
            {
                continue;
            }
            item2.run();
            if (!(item2.every < 0f))
            {
                Func<bool> until = item2.until;
                if (until == null || !until())
                {
                    item2.next = Time.unscaledTime + item2.every;
                    continue;
                }
            }
            all.Remove(item);
        }
    }
}

public enum Position
{
    Relative,
    Absolute
}

public enum TrickleDown
{
    NoTrickleDown,
    TrickleDown
}
