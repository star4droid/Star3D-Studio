using Avalonia; using Avalonia.Controls; using Avalonia.Input; using Avalonia.Interactivity; using Avalonia.Layout; using Avalonia.Media; using Avalonia.Threading; using AvaloniaEdit; using AvaloniaEdit.Document; using AvaloniaEdit.Rendering; using Star3D.Scripting; using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Text.RegularExpressions; using System.Threading.Tasks; using System.Xml; using System.Xml.Linq; using Avalonia.Controls.Documents; using Avalonia.Controls.Primitives; using Avalonia.Input.TextInput; using AvaloniaEdit.Indentation.CSharp; using Star3D.UIElements;
namespace Star3D.Editor; using Grid = Avalonia.Controls.Grid; using TextEditor = AvaloniaEdit.TextEditor;
using Rect = Avalonia.Rect;
/// The script editor: colours, live errors, completion strip and a row of symbols above the keyboard.
sealed class CodePage : UserControl {
    readonly Main main; readonly TextEditor ed; readonly StackPanel strip = new() { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.LeftToRight }; readonly ScrollViewer stripBox; readonly TextBlock name; readonly Btn errs, undo, redo; string file, saved; readonly DispatcherTimer check = new() { Interval = TimeSpan.FromMilliseconds(450) }; List<Problem> problems = new(); int ticket; readonly Marks marks; readonly StopMargin stops; HaltView halt; Grid all; readonly Border find; TextBox fq, fr; bool applying; static readonly Dictionary<string, (int caret, double y)> places = new();
    public CodePage(Main m) { main = m; name = Ui.Text("", 14.5, wrap: false, w: FontWeight.SemiBold); name.Margin = new(8, 0); name.MaxWidth = 240; name.FlowDirection = FlowDirection.LeftToRight; errs = new Btn("check", "0", ShowProblems, tip: L.T("Problems")); undo = new Btn("undo-2", null, () => { ed.Undo(); Fresh(); }, tip: L.T("Undo")); redo = new Btn("redo-2", null, () => { ed.Redo(); Fresh(); }, tip: L.T("Redo")); var back = new Btn("arrow-left", null, () => main.CloseCode(), tip: L.T("Back")); var save = new Btn("save", null, () => { Store(); Ui.Toast(L.T("Saved")); }, tip: L.T("Save")); var search = new Btn("search", null, () => { find.IsVisible = !find.IsVisible; if (find.IsVisible) { if (ed.SelectionLength > 0) fq.Text = ed.SelectedText; fq.Focus(); } }, tip: L.T("Find")); var bigger = new Btn("a-large-small", null, () => { ed.FontSize = ed.FontSize >= 22 ? 11 : ed.FontSize + 2; Prefs.Set("codeSize", ed.FontSize.ToString(System.Globalization.CultureInfo.InvariantCulture)); }, tip: L.T("Scale")); var bar = new Bar().Pin(back, save, undo, redo, errs).With(search, bigger, new Btn("bug", null, () => Btns(), tip: L.T("Stops")));
        ed = new TextEditor { FontFamily = C.Mono, FontSize = Prefs.Num("codeSize", (float)S.Pt(14)), Background = C.Field, Foreground = C.Text, ShowLineNumbers = true, LineNumbersForeground = C.Hex("#8B94A1"), FlowDirection = FlowDirection.LeftToRight, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, WordWrap = false, Padding = new(6, 4, 0, 4) }; ed.Options.ConvertTabsToSpaces = true; ed.Options.IndentationSize = 4; ed.Options.HighlightCurrentLine = true; ed.Options.EnableHyperlinks = false; ed.Options.EnableEmailHyperlinks = false; ed.Options.AllowScrollBelowDocument = false; ed.TextArea.IndentationStrategy = new AvaloniaEdit.Indentation.CSharp.CSharpIndentationStrategy(ed.Options); ed.TextArea.TextView.LineTransformers.Add(new Colours()); for (int i = 0; i < ed.TextArea.LeftMargins.Count; i++) ed.TextArea.LeftMargins[i].Margin = new(i == 0 ? 0 : 7, 0, i == 0 ? 0 : 8, 0); ed.TextArea.LeftMargins.Insert(0, stops = new StopMargin(() => file)); marks = new Marks(() => problems, () => Dbg.now is { } h && h.at.file == file ? h.at.line : 0); ed.TextArea.TextView.BackgroundRenderers.Add(marks); ed.TextArea.TextView.CurrentLineBackground = C.Hex("#20242B"); ed.TextArea.TextView.CurrentLineBorder = new Pen(C.Clear); ed.TextArea.SelectionBrush = C.Hex("#661F9C8A"); ed.TextArea.SelectionForeground = null; ed.TextArea.CaretBrush = Brushes.White; TextInputOptions(ed.TextArea);
        ed.AddHandler(TextInputMethodClientRequestedEvent, (_, e) => { if (e.Source == ed.TextArea) e.Client = phone ??= new CodeKeys(ed); }, RoutingStrategies.Bubble, true); ed.TextArea.TextView.ScrollOffsetChanged += (_, _) => Place(); ed.SizeChanged += (_, _) => Dispatcher.UIThread.Post(() => { if (ed.TextArea.IsFocused) ed.TextArea.Caret.BringCaretToView(); Place(); }, DispatcherPriority.Background); ed.TextArea.AddHandler(KeyDownEvent, Keys, RoutingStrategies.Tunnel);
        ed.TextChanged += (_, _) => { if (applying) return; check.Stop(); check.Start(); Suggest(); undo.Off = !ed.CanUndo; redo.Off = !ed.CanRedo; }; ed.TextArea.TextEntered += Typed; ed.TextArea.Caret.PositionChanged += (_, _) => { if (!applying) { if (stripFor != ed.CaretOffset) { Symbols(); pop.IsVisible = false; list.Clear(); } } }; check.Tick += (_, _) => { check.Stop(); Check(); };
        fq = Ui.Input("", hint: L.T("Find")); fr = Ui.Input("", hint: L.T("Replace")); foreach (var x in new[] { fq, fr }) { x.FontFamily = C.Mono; x.FlowDirection = FlowDirection.LeftToRight; x.MinWidth = 130; } fq.KeyDown += (_, e) => { if (e.Key == Key.Enter) { FindNext(); e.Handled = true; } }; var fw = new WrapPanel { ItemSpacing = 4, LineSpacing = 4, Margin = new(6, 4) }; var r1 = new Btn(null, L.T("Replace"), ReplaceOne, back: C.Raised); var r2 = new Btn(null, L.T("Replace all"), ReplaceAll, back: C.Raised); Btn rp = null; rp = new Btn("pencil", null, () => { bool on = !fr.IsVisible; fr.IsVisible = r1.IsVisible = r2.IsVisible = rp.Selected = on; }, tip: L.T("Find and replace")); fr.IsVisible = r1.IsVisible = r2.IsVisible = false; foreach (var x in new Control[] { fq, new Btn("chevron-down", null, FindNext, tip: L.T("Next")), rp, new Btn("x", null, () => find.IsVisible = false, tip: L.T("Close")), fr, r1, r2 }) fw.Children.Add(x); find = new Border { Background = C.Panel, Child = fw, IsVisible = false };
        stripBox = new ScrollViewer { Content = strip, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled, Height = S.Hit + 2, Background = C.Panel, FlowDirection = FlowDirection.LeftToRight }; var top = new Grid { ColumnDefinitions = new("Auto,*"), RowDefinitions = new("Auto,Auto") }; top.Children.Add(name); top.Children.Add(bar); void Name() { bool wide = Bounds.Width > bar.Wide() + 130, room = Bounds.Height > 330; stripBox.IsVisible = !find.IsVisible || Bounds.Height > 300; top.IsVisible = !find.IsVisible || Bounds.Height > 210; Grid.SetRow(name, 0); Grid.SetColumn(name, wide ? 1 : 0); Grid.SetColumnSpan(name, wide ? 1 : 2); Grid.SetRow(bar, wide ? 0 : 1); Grid.SetColumnSpan(bar, wide ? 1 : 2); name.IsVisible = wide || room; name.Margin = wide ? new(8, 0) : new(12, 4, 12, 0); name.HorizontalAlignment = HorizontalAlignment.Left; } SizeChanged += (_, _) => Name(); find.PropertyChanged += (_, c) => { if (c.Property == IsVisibleProperty) Name(); }; Name(); stripBox.ScrollChanged += (_, _) => Fade(); stripBox.SizeChanged += (_, _) => Fade(); void Fade() { double w = stripBox.Viewport.Width; bool l = stripBox.Offset.X > 2, more = stripBox.Extent.Width - stripBox.Offset.X - w > 2; strip.OpacityMask = null; stripBox.OpacityMask = !l && !more || w < 60 ? null : new LinearGradientBrush { StartPoint = new(0, 0, RelativeUnit.Relative), EndPoint = new(1, 0, RelativeUnit.Relative), GradientStops = { new(l ? Colors.Transparent : Colors.White, 0), new(Colors.White, 28 / w), new(Colors.White, 1 - 28 / w), new(more ? Colors.Transparent : Colors.White, 1) } }; } var g = new Grid { RowDefinitions = new("Auto,Auto,*,Auto") }; g.Children.Add(new Border { Child = top, Background = C.Panel, Padding = new(4, 0) }); Grid.SetRow(find, 1); g.Children.Add(find); Grid.SetRow(ed, 2); g.Children.Add(ed); fingers = new CodeTouch(ed, Keyboard); Grid.SetRow(fingers, 2); g.Children.Add(fingers); Grid.SetRow(pop, 2); g.Children.Add(pop); Grid.SetRow(stripBox, 3); g.Children.Add(stripBox); all = g; Content = g; Symbols(); Dbg.Changed += Halted; DetachedFromVisualTree += (_, _) => Dbg.Changed -= Halted; Dispatcher.UIThread.Post(ShowHalt); }
    readonly CodeTouch fingers; /// The phone's keyboard for the code, with what is chosen left as it is. A keyboard that has just come up is told once more what is chosen.
    void Keyboard() { ed.TextArea.Focus(); phone?.Ask(); foreach (int ms in new[] { 180, 600 }) DispatcherTimer.RunOnce(() => phone?.Tell(), TimeSpan.FromMilliseconds(ms)); }
    void Halted() => Dispatcher.UIThread.Post(ShowHalt); void ShowHalt() { bool on = Dbg.now != null; if (on && halt == null) { halt = new HaltView(main); all.RowDefinitions.Add(new(GridLength.Auto)); Grid.SetRow(halt, 4); all.Children.Add(halt); all.SizeChanged += (_, _) => { if (halt != null) halt.Height = Math.Clamp(all.Bounds.Height * .46, 150, 420); }; } if (halt != null) { halt.IsVisible = on; halt.Height = Math.Clamp(all.Bounds.Height * .46, 150, 420); halt.Fill(); } stripBox.IsVisible = !on; stops.InvalidateVisual(); marks.Redraw(ed); if (Dbg.now is { } h && h.at.file == file && h.at.line > 0 && h.at.line <= ed.Document.LineCount) Dispatcher.UIThread.Post(() => ed.ScrollToVerticalOffset(Math.Max(0, ed.TextArea.TextView.GetVisualTopByDocumentLine(h.at.line) - ed.Bounds.Height * .4)), DispatcherPriority.Background); }
    private void Btns()
{
    List<MenuItem2> list = new List<MenuItem2>
    {
        new MenuItem2(L.T("Stop at this line"), () =>
        {
            Stops_.Flip(file, ed.TextArea.Caret.Line);
            stops.InvalidateVisual();
        }, "circle-dot", Checked: false, Glsl || Sheet),
        new MenuItem2(L.T("Stop where an error happens"), () =>
        {
            Dbg.onErrors = !Dbg.onErrors;
            Stops_.Save();
        }, "octagon-alert", Dbg.onErrors),
        new MenuItem2(L.T("Stop at the next line that runs"), Dbg.Break, "pause", Checked: false, !Dbg.Ready || !EditorState.Playing),
        null
    };
    foreach (BreakPoint b in from breakPoint in Dbg.all
        orderby breakPoint.file, breakPoint.line
        select breakPoint)
    {
        list.Add(new MenuItem2($"{Path.GetFileName(b.file)}:{b.line}" + ((b.condition != "") ? ("   " + b.condition) : ""), () =>
        {
            main.OpenCode(b.file, b.line);
            Stops_.Edit(b, stops.InvalidateVisual);
        }, b.on ? "circle-dot" : "circle"));
    }
    if (Dbg.all.Count > 0)
    {
        list.Add(new MenuItem2(L.T("Delete all stops"), () =>
        {
            Dbg.all.Clear();
            Stops_.Save();
            stops.InvalidateVisual();
        }, "trash-2", Checked: false, Off: false, Danger: true));
    }
    Ui.Menu(null, list.ToArray(), L.T("Stops"));
}
    static void TextInputOptions(Control c) { Avalonia.Input.TextInput.TextInputOptions.SetMultiline(c, true); Avalonia.Input.TextInput.TextInputOptions.SetAutoCapitalization(c, false); Avalonia.Input.TextInput.TextInputOptions.SetShowSuggestions(c, false); Avalonia.Input.TextInput.TextInputOptions.SetIsSensitive(c, false); }
    public void Again() { if (file == null || !File.Exists(Project.Current.Full(file))) return; try { if (File.ReadAllText(Project.Current.Full(file)).Replace("\r\n", "\n") == saved) return; } catch (IOException) { return; } if (ed.Document.Text != saved) { Ui.Toast(L.T("Another app changed this script too. What you typed here is kept")); return; } places[file] = (ed.CaretOffset, ed.VerticalOffset); Open(file, 0); }
    public void Open(string rel, int line) { Store(); file = rel; saved = File.ReadAllText(Project.Current.Full(rel)).Replace("\r\n", "\n"); applying = true; ed.Document = new TextDocument(saved); applying = false; Fresh(); name.Text = Path.GetFileName(rel); undo.Off = redo.Off = true; if (places.TryGetValue(rel, out var p) && line == 0) { ed.CaretOffset = Math.Min(p.caret, ed.Document.TextLength); Dispatcher.UIThread.Post(() => ed.ScrollToVerticalOffset(p.y), DispatcherPriority.Loaded); } if (line > 0) { line = Math.Min(line, ed.Document.LineCount); ed.CaretOffset = ed.Document.GetLineByNumber(line).Offset; Dispatcher.UIThread.Post(() => { ed.ScrollTo(line, 1); ed.TextArea.Focus(); }, DispatcherPriority.Loaded); } Check(); }
    /// Writes the file if it changed. True when the scripts have to be compiled again.
    public bool Store()
{
    if (file == null)
    {
        return false;
    }
    places[file] = (ed.CaretOffset, ed.VerticalOffset);
    string text = ed.Text;
    if (text == saved)
    {
        return dirty;
    }
    try
    {
        Project.Write(Project.Current.Full(file), text);
        saved = text;
        if (Sheet)
        {
            Assets.Forget(Project.Current.GuidOf(file));
            VisualTreeAsset[] array = Assets.Loaded.OfType<VisualTreeAsset>().ToArray();
            for (int i = 0; i < array.Length; i++)
            {
                Assets.Forget(array[i].guid);
            }
            EditorState.SwapAssets();
            main.View.Redraw();
        }
        else if (Comp)
        {
            if (Assets.Get(Project.Current.GuidOf(file)) is ComputeShader computeShader)
            {
                computeShader.source = text;
            }
        }
        else if (Glsl)
        {
            if (Assets.Get(Project.Current.GuidOf(file)) is Shader shader)
            {
                try
                {
                    Shader.Parse(text, shader);
                    shader.Fail(null);
                }
                catch (FormatException ex)
                {
                    shader.Fail(ex.Message);
                }
                main.View.Redraw();
            }
        }
        else
        {
            Project.Current.Scripts.Update(file, text);
            dirty = true;
        }
    }
    catch (IOException ex2)
    {
        Ui.Toast(ex2.Message);
    }
    return dirty;
} bool dirty;
    private bool Glsl
{
    get
    {
        string text = file;
        if (text == null || !text.EndsWith(".shader"))
        {
            return Comp;
        }
        return true;
    }
} Shader probe; private void CheckShader()
{
    string t = ed.Text;
    if (Comp)
    {
        Show(ComputeShader.Parse(t).Problem);
        return;
    }
    try
    {
        probe = Shader.Parse(t);
    }
    catch (FormatException ex)
    {
        Show(ex.Message);
        return;
    }
    main.View.Try(probe, Show);
    void Show(string e)
    {
        if (!(t != ed.Text))
        {
            problems = new List<Problem>();
            if (e != null)
            {
                foreach (string item in e.Split('\n', StringSplitOptions.RemoveEmptyEntries).Take(20))
                {
                    Match match = Regex.Match(item, "(?:Line (\\d+):|\\d+:(\\d+)(?:\\((\\d+)\\))?:?)\\s*(.*)$");
                    int value = ((!match.Success) ? 1 : int.Parse(match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value));
                    if (match.Success || problems.Count == 0)
                    {
                        problems.Add(new Problem(file, Math.Clamp(value, 1, ed.Document.LineCount), (!match.Groups[3].Success) ? 1 : Math.Max(1, int.Parse(match.Groups[3].Value)), match.Success ? match.Groups[4].Value : item, !item.Contains("warning")));
                    }
                }
            }
            int num = Enumerable.Count(problems, (Problem p) => p.IsError);
            errs.Label.Text = num.ToString();
            ((Panel)errs.Child).Children[0] = new Icon((num > 0) ? "octagon-alert" : "check", 22.0, (num > 0) ? C.X : C.Accent);
            marks.Redraw(ed);
        }
    }
}
    static readonly string[] words = "s.albedo s.alpha s.normal s.bumped s.metallic s.smoothness s.occlusion s.emission s.cutoff uv worldPos worldNormal viewDir vertexColor time screenUV eyeDistance sunDir position normal color objectToWorld sceneDepth sceneColor pixelDepth simpleNoise gradientNoise voronoi hsvToRgb rgbToHsv unpackNormal blendNormals rotateUV texture mix clamp smoothstep step fract floor ceil mod pow sqrt abs min max dot cross normalize length distance reflect sin cos tan atan exp log vec2 vec3 vec4 float int bool if else for return property surface vertex kind opaque cutout transparent additive unlit range".Split(' ');
    static readonly string[] unity = "Shader Properties SubShader Pass Tags Cull ZWrite ZTest Blend BlendOp ColorMask Offset Stencil Fallback GrabPass UsePass CGPROGRAM ENDCG HLSLPROGRAM ENDHLSL CGINCLUDE HLSLINCLUDE float float2 float3 float4 half half2 half3 half4 fixed fixed4 int bool sampler2D samplerCUBE float4x4 float3x3 struct return if else for void inout tex2D tex2Dlod tex2Dproj texCUBE lerp saturate frac dot cross normalize length distance reflect refract pow sqrt abs min max clamp smoothstep step sin cos tan atan2 fmod floor ceil round clip ddx ddy fwidth mul transpose UnityObjectToClipPos UnityObjectToWorldNormal UnityObjectToWorldDir UnityWorldSpaceViewDir UnityWorldSpaceLightDir ObjSpaceViewDir TRANSFORM_TEX UnpackNormal ComputeScreenPos ComputeGrabScreenPos LinearEyeDepth Linear01Depth SAMPLE_DEPTH_TEXTURE ShadeSH9 UNITY_FOG_COORDS UNITY_TRANSFER_FOG UNITY_APPLY_FOG SHADOW_COORDS TRANSFER_SHADOW SHADOW_ATTENUATION UNITY_LIGHT_ATTENUATION UNITY_INITIALIZE_OUTPUT unity_ObjectToWorld unity_WorldToObject UNITY_MATRIX_MVP UNITY_MATRIX_V UNITY_MATRIX_P UNITY_MATRIX_VP _Time _SinTime _CosTime _WorldSpaceCameraPos _WorldSpaceLightPos0 _LightColor0 _ScreenParams _ProjectionParams _CameraDepthTexture appdata_base appdata_tan appdata_full appdata_img v2f_img vert_img SV_POSITION SV_Target POSITION NORMAL TANGENT COLOR TEXCOORD0 TEXCOORD1 SurfaceOutput SurfaceOutputStandard SurfaceOutputStandardSpecular Input uv_MainTex worldPos worldNormal viewDir screenPos Albedo Normal Emission Metallic Smoothness Occlusion Alpha TransformObjectToHClip TransformObjectToWorld TransformObjectToWorldNormal GetVertexPositionInputs GetVertexNormalInputs GetMainLight GetAdditionalLight GetAdditionalLightsCount SAMPLE_TEXTURE2D TEXTURE2D SAMPLER CBUFFER_START CBUFFER_END UniversalFragmentPBR UniversalFragmentBlinnPhong SampleSH MixFog".Split(' ');
    private async void Check()
{
    if (Sheet)
    {
        CheckSheet();
        return;
    }
    if (Glsl)
    {
        CheckShader();
        return;
    }
    string f = file;
    string t = ed.Text;
    List<Problem> source = await Task.Run(() =>
    {
        Project.Current.Scripts.Update(f, t);
        return Project.Current.Scripts.Check(f);
    });
    if (!(f != file) && !(t != ed.Text))
    {
        problems = source;
        int num = Enumerable.Count(source, (Problem p) => p.IsError);
        errs.Label.Text = num.ToString();
        ((Panel)errs.Child).Children[0] = new Icon((num > 0) ? "octagon-alert" : "check", 22.0, (num > 0) ? C.X : C.Accent);
        marks.Redraw(ed);
    }
}
    void ShowProblems() { if (problems.Count == 0) { Ui.Toast(L.T("No problems")); return; } Picker.List(L.T("Problems"), problems.Select(p => (p.Message, $"{p.Line}:{p.Column}", p.IsError ? "octagon-alert" : "triangle-alert", (Action)(() => { var ln = ed.Document.GetLineByNumber(Math.Min(p.Line, ed.Document.LineCount)); ed.CaretOffset = Math.Min(ln.EndOffset, ln.Offset + p.Column - 1); ed.ScrollTo(p.Line, p.Column); ed.TextArea.Focus(); }))).ToList()); }
    // --- completion and symbols share one strip, so the list never covers the code
    int stripFor = -1; static readonly string[] keys = ["Tab", "{", "}", "(", ")", ";", ".", ",", "\"", "=", "+", "-", "*", "/", "<", ">", "[", "]", "!", "&", "|", "_", ":", "?", "$", "%", "'", "\\", "#", "@"]; bool symbols; void Symbols() { stripFor = -1; if (symbols) return; symbols = true; strip.Children.Clear(); void Nav(string i, Action a, string t) { var n = new Btn(i, null, a, tip: L.T(t)); n.Glyph.Flip = false; n.Focusable = false; strip.Children.Add(n); } foreach (var k in keys) { var b = new Btn(null, k, () => Put(k)); b.Label.FontFamily = C.Mono; b.Padding = new(14, 0); b.Focusable = false; strip.Children.Add(b); if (k == "Tab") { Nav("arrow-left", () => Go(-1), "Left"); Nav("arrow-right", () => Go(1), "Right"); } } stripBox.Offset = default; } void Go(int d) { int a = ed.SelectionStart, n = ed.SelectionLength; ed.TextArea.ClearSelection(); ed.CaretOffset = n > 0 ? d < 0 ? a : a + n : Math.Clamp(ed.CaretOffset + d, 0, ed.Document.TextLength); ed.TextArea.Focus(); }
    void Put(string k) { var t = k == "Tab" ? "    " : k; int s = ed.SelectionStart, n = ed.SelectionLength; ed.Document.Replace(s, n, t); ed.CaretOffset = s + t.Length; Pair(t); Fresh(); ed.TextArea.Focus(); } void Typed(object s, TextInputEventArgs e) { Pair(e.Text); } void Pair(string t) { if (t is not { Length: 1 }) return; int o = ed.CaretOffset; char next = o < ed.Document.TextLength ? ed.Document.GetCharAt(o) : '\n'; string close = t switch { "{" => "}", "(" => ")", "[" => "]", "\"" => "\"", _ => null }; if (t[0] is ')' or ']' or '"' or '}' && next == t[0] && o >= 2 && (t[0] != '"' || ed.Document.GetCharAt(o - 2) != '\\')) { if (t[0] != '"' || Quotes(o - 1) % 2 == 1) { ed.Document.Remove(o, 1); return; } } if (close != null && (char.IsWhiteSpace(next) || next is ')' or ';' or ',' or ']' or '}') && (t != "\"" || Quotes(o) % 2 == 1)) { ed.Document.Insert(o, close); ed.CaretOffset = o; } } int Quotes(int end) { var ln = ed.Document.GetLineByOffset(end); int c = 0; for (int i = ln.Offset; i < end; i++) if (ed.Document.GetCharAt(i) == '"') c++; return c; }
    private async void Suggest()
{
    int my = ++ticket;
    await Task.Delay(60);
    if (my != ticket || !ed.IsEffectivelyVisible)
    {
        return;
    }
    int at = ed.CaretOffset;
    string t = ed.Text;
    string f = file;
    int start = 0;
    List<Suggestion> list;
    try
    {
        if (Sheet)
        {
            for (start = at; start > 0; start--)
            {
                if (!char.IsLetterOrDigit(t[start - 1]))
                {
                    char c = t[start - 1];
                    if (c != '-' && c != '_')
                    {
                        break;
                    }
                }
            }
            string text = t;
            int num = start;
            string w = text.Substring(num, at - num);
            list = ((w.Length < 1) ? new List<Suggestion>() : (from q in sheetWords
                where q.StartsWith(w, StringComparison.OrdinalIgnoreCase)
                select new Suggestion(q, "", "Property", 0)).ToList());
        }
        else if (Glsl)
        {
            for (start = at; start > 0; start--)
            {
                if (!char.IsLetterOrDigit(t[start - 1]))
                {
                    char c = t[start - 1];
                    if (c != '.' && c != '_')
                    {
                        break;
                    }
                }
            }
            string text2 = t;
            int num = start;
            string w2 = text2.Substring(num, at - num);
            list = ((w2 == "") ? new List<Suggestion>() : (from q in (probe?.Unity != null ? unity : words).Concat(probe?.properties.Select((ShaderProperty q) => q.name) ?? Array.Empty<string>())
                where q.StartsWith(w2, StringComparison.OrdinalIgnoreCase)
                select new Suggestion(q, "", "Method", 0)).ToList());
        }
        else
        {
            list = await Task.Run(() => Project.Current.Scripts.Complete(f, t, at, out start));
        }
    }
    catch (Exception)
    {
        return;
    }
    if (my != ticket || at != ed.CaretOffset)
    {
        return;
    }
    if (list.Count != 0 && (start != at || (at != 0 && t[at - 1] == '.')))
    {
        int num;
        if (list.Count == 1)
        {
            string text3 = list[0].Name;
            string text4 = t;
            num = start;
            if (text3 == text4.Substring(num, at - num))
            {
                goto IL_04e7;
            }
        }
        stripFor = at;
        from = start;
        this.list = list.Take(40).ToList();
        chosen = 0;
        CodePage codePage = this;
        string text5 = t;
        num = start;
        codePage.Rows(text5.Substring(num, at - num));
        Place();
        return;
    }
    goto IL_04e7;
    IL_04e7:
    Hide();
}
    // --- the bubble of suggestions: under the line being typed, over it when there is no room, never over the keyboard
    CodeKeys phone; List<Suggestion> list = new(); int from, chosen; readonly StackPanel rows = new(); ScrollViewer rowBox; readonly Border pop = new() { IsVisible = false, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, FlowDirection = FlowDirection.LeftToRight, Background = C.Raised, BorderBrush = C.Line, BorderThickness = new(1), CornerRadius = new(10), ClipToBounds = true, BoxShadow = new(new BoxShadow { OffsetY = 4, Blur = 14, Color = Avalonia.Media.Color.FromArgb(110, 0, 0, 0) }) };
    /// Starts the keyboard's view of the text again after the text was changed by something else than the keyboard.
    void Fresh() { phone?.Free(); phone = null; if (ed.TextArea.IsFocused) ed.TextArea.RaiseEvent(new Avalonia.Input.TextInput.TextInputMethodClientRequeryRequestedEventArgs { RoutedEvent = InputMethod.TextInputMethodClientRequeryRequestedEvent }); }
    static double RowH => Math.Max(S.Hit, S.Pt(14) * 1.65 + 12); void Hide() { ticket++; pop.IsVisible = false; list.Clear(); }
    void Rows(string typed) { rows.Children.Clear(); for (int i = 0; i < list.Count; i++) { var x = list[i]; var r = new Grid { ColumnDefinitions = new("30,Auto,*"), Height = RowH, Margin = new(8, 0, 10, 0) }; r.Children.Add(new Icon(x.Kind switch { "method" => "cuboid", "type" => "component", "keyword" => "code", "message" => "workflow", "namespace" => "folder", _ => "box" }, 17, C.Dim)); var n = Ui.Text("", 14, wrap: false); n.FontFamily = C.Mono; n.FlowDirection = FlowDirection.LeftToRight; n.TextAlignment = Avalonia.Media.TextAlignment.Left; int m = typed.Length > 0 && x.Name.StartsWith(typed, StringComparison.OrdinalIgnoreCase) ? typed.Length : 0; n.Inlines.Add(new Avalonia.Controls.Documents.Run(x.Name[..m]) { Foreground = C.Hex("#5CCFB8"), FontWeight = FontWeight.Bold }); n.Inlines.Add(new Avalonia.Controls.Documents.Run(x.Name[m..])); Grid.SetColumn(n, 1); r.Children.Add(n); var d = Ui.Text(x.Detail, 12, C.Dim, false); d.FlowDirection = FlowDirection.LeftToRight; d.TextAlignment = Avalonia.Media.TextAlignment.Right; d.Margin = new(12, 0, 0, 0); Grid.SetColumn(d, 2); r.Children.Add(d); var b = new Btn(null, null, () => Accept(x, from), tip: x.Name) { Child = r, Quiet = true, Focusable = false, CornerRadius = new(0), MinHeight = RowH, Padding = new(0), HorizontalAlignment = HorizontalAlignment.Stretch, Selected = i == 0 }; b.Held += () => Ui.Toast(x.Detail == "" ? x.Name : x.Detail); rows.Children.Add(b); } if (rowBox == null) pop.Child = rowBox = Ui.Scroll(rows); rowBox.Focusable = false; rowBox.Offset = default; }
    void Place() { if (list.Count == 0) { pop.IsVisible = false; return; } var v = ed.TextArea.TextView; if (!v.VisualLinesValid) { Dispatcher.UIThread.Post(Place, DispatcherPriority.Background); return; } var loc = ed.Document.GetLocation(Math.Min(from, ed.Document.TextLength)); var at = new TextViewPosition(loc.Line, loc.Column); if (v.TransformToVisual(ed) is not { } m) return; var lo = (v.GetVisualPosition(at, VisualYPosition.LineBottom) - (Avalonia.Vector)v.ScrollOffset).Transform(m); var hi = (v.GetVisualPosition(at, VisualYPosition.LineTop) - (Avalonia.Vector)v.ScrollOffset).Transform(m); double W = ed.Bounds.Width, H = ed.Bounds.Height, under = H - lo.Y - 8, over = hi.Y - 6, need = Math.Min(list.Count, 5) * RowH + 2; if (lo.Y < 0 || hi.Y > H || Math.Max(under, over) < RowH + 2) { pop.IsVisible = false; return; } bool down = under >= Math.Min(need, RowH * 2.5) || under >= over; double h = Math.Min(need, down ? under : over), w = Math.Min(W - 12, 340 * Math.Min(S.Scale, 1.5)); pop.Width = w; pop.Height = h; pop.Margin = new(Math.Clamp(lo.X - 38, 6, Math.Max(6, W - w - 6)), down ? lo.Y + 3 : hi.Y - h - 3, 0, 0); pop.IsVisible = true; }
    void Keys(object s, KeyEventArgs e) { if (!pop.IsVisible || list.Count == 0) return; if (e.Key == Key.Tab) { e.Handled = true; Accept(list[Math.Min(chosen, list.Count - 1)], from); } else if (e.Key == Key.Escape) { e.Handled = true; Hide(); } else if (e.Key is Key.Down or Key.Up) { e.Handled = true; chosen = (chosen + (e.Key == Key.Down ? 1 : list.Count - 1)) % list.Count; for (int i = 0; i < rows.Children.Count; i++) ((Btn)rows.Children[i]).Selected = i == chosen; rows.Children[chosen].BringIntoView(); } }
    void Accept(Suggestion x, int start) { ticket++; int end = ed.CaretOffset; if (end < start) return; string t = x.Name; int back = 0; if (x.Kind == "message") { var ln = ed.Document.GetLineByOffset(start); var ind = new string(' ', Math.Max(0, start - ln.Offset)); var before = ed.Document.GetText(ln.Offset, start - ln.Offset); if (before.Trim() == "") { ind = before; string arg = x.Name.StartsWith("OnCollision") ? "Collision collision" : x.Name.StartsWith("OnTrigger") ? "Collider other" : ""; t = $"void {x.Name}({arg})\n{ind}{{\n{ind}    \n{ind}}}"; back = ind.Length + 2; } } else if (x.Kind == "method") { char next = end < ed.Document.TextLength ? ed.Document.GetCharAt(end) : '\n'; if (next is not '(' and not '<') { t += "()"; back = x.Detail.Contains("()") && !x.Detail.Contains("(+") ? 0 : 1; } } ed.Document.Replace(start, end - start, t); ed.CaretOffset = start + t.Length - back; Symbols(); Hide(); Fresh(); ed.TextArea.Focus(); }
    void FindNext() { var q = fq.Text; if (string.IsNullOrEmpty(q)) return; var t = ed.Text; int i = t.IndexOf(q, Math.Min(t.Length, ed.SelectionStart + Math.Max(ed.SelectionLength, 0)), StringComparison.OrdinalIgnoreCase); if (i < 0) i = t.IndexOf(q, StringComparison.OrdinalIgnoreCase); if (i < 0) { Ui.Toast(L.T("None")); return; } ed.Select(i, q.Length); ed.CaretOffset = i + q.Length; ed.Select(i, q.Length); var p = ed.Document.GetLocation(i); ed.ScrollTo(p.Line, p.Column); } void ReplaceOne() { if (ed.SelectionLength > 0 && ed.SelectedText.Equals(fq.Text, StringComparison.OrdinalIgnoreCase)) ed.SelectedText = fr.Text ?? ""; FindNext(); } void ReplaceAll() { if (string.IsNullOrEmpty(fq.Text)) return; int n = 0; var t = ed.Text; ed.Document.BeginUpdate(); for (int i = t.LastIndexOf(fq.Text, StringComparison.OrdinalIgnoreCase); i >= 0; i = i == 0 ? -1 : t.LastIndexOf(fq.Text, i - 1, StringComparison.OrdinalIgnoreCase)) { ed.Document.Replace(i, fq.Text.Length, fr.Text ?? ""); n++; } ed.Document.EndUpdate(); Ui.Toast(L.F("{0} items", n)); }
    sealed class Marks(Func<List<Problem>> get, Func<int> now) : IBackgroundRenderer { public KnownLayer Layer => KnownLayer.Selection; public void Redraw(TextEditor e) => e.TextArea.TextView.InvalidateLayer(KnownLayer.Selection); public void Draw(TextView v, DrawingContext d) { if (!v.VisualLinesValid || v.Document == null) return; if (now() is > 0 and var nl && nl <= v.Document.LineCount) { foreach (var r in BackgroundGeometryBuilder.GetRectsForSegment(v, v.Document.GetLineByNumber(nl), true)) d.FillRectangle(C.Hex("#55C79A1E"), new Rect(0, r.Y, v.Bounds.Width, r.Height)); } foreach (var p in get()) { if (p.Line > v.Document.LineCount) continue; var ln = v.Document.GetLineByNumber(p.Line); int a = Math.Min(ln.EndOffset, ln.Offset + p.Column - 1), b = a; while (b < ln.EndOffset && (char.IsLetterOrDigit(v.Document.GetCharAt(b)) || v.Document.GetCharAt(b) == '_')) b++; if (b == a) b = Math.Min(ln.EndOffset, a + 1); foreach (var r in BackgroundGeometryBuilder.GetRectsForSegment(v, new TextSegment { StartOffset = a, EndOffset = Math.Max(b, a) }, true)) { double w = Math.Max(8, r.Width), y = r.Bottom - 2; var pen = new Pen(p.IsError ? C.X : C.Warn, 1.5); for (double x = 0; x < w; x += 4) d.DrawLine(pen, new(r.X + x, y + (x % 8 == 0 ? 0 : 2.5)), new(r.X + x + 4, y + (x % 8 == 0 ? 2.5 : 0))); } } } }
    sealed class Colours : DocumentColorizingTransformer { static readonly IBrush kw = C.Hex("#7FB2F0"), ty = C.Hex("#5CCFB8"), st = C.Hex("#E5B07B"), cm = C.Hex("#7C8A78"), nu = C.Hex("#C8A6F0"), fn = C.Hex("#EBDD9A"); static readonly System.Text.RegularExpressions.Regex rx = new(@"(?<c>//.*$|/\*.*?(\*/|$))|(?<s>\$?@?""(\\.|[^""\\])*""?|'(\\.|[^'\\])'?)|(?<n>\b\d[\d_.]*(f|d|m|L|u)?\b|\b0x[0-9A-Fa-f]+\b)|(?<k>\b(abstract|as|async|await|base|bool|break|byte|case|catch|char|class|const|continue|decimal|default|delegate|do|double|else|enum|event|explicit|extern|false|finally|fixed|float|for|foreach|get|goto|if|implicit|in|int|interface|internal|is|lock|long|namespace|new|null|object|operator|out|override|params|private|protected|public|readonly|ref|return|sbyte|sealed|set|short|sizeof|static|string|struct|switch|this|throw|true|try|typeof|uint|ulong|unsafe|ushort|using|var|virtual|void|volatile|when|where|while|yield)\b)|(?<f>\b[A-Za-z_]\w*(?=\s*(<[\w, ]+>)?\())|(?<t>\b[A-Z]\w*\b)", System.Text.RegularExpressions.RegexOptions.Compiled); protected override void ColorizeLine(DocumentLine line) { var t = CurrentContext.Document.GetText(line); int from = 0; if (InComment(line)) { int e = t.IndexOf("*/"); from = e < 0 ? t.Length : e + 2; Paint(line, 0, from, cm); } foreach (System.Text.RegularExpressions.Match m in rx.Matches(t)) { if (m.Index < from || m.Length == 0) continue; Paint(line, m.Index, m.Index + m.Length, m.Groups["c"].Success ? cm : m.Groups["s"].Success ? st : m.Groups["n"].Success ? nu : m.Groups["k"].Success ? kw : m.Groups["f"].Success ? fn : ty); } } void Paint(DocumentLine l, int a, int b, IBrush c) { if (b > a) ChangeLinePart(l.Offset + a, l.Offset + b, e => e.TextRunProperties.SetForegroundBrush(c)); } bool InComment(DocumentLine l) { if (l.Offset == 0) return false; var d = CurrentContext.Document; int from = Math.Max(0, l.Offset - 4000); var t = d.GetText(from, l.Offset - from); int a = t.LastIndexOf("/*"); return a >= 0 && t.IndexOf("*/", a + 2) < 0; } }

    private static readonly string[] sheetWords = "background-color color font-size flex-grow flex-shrink flex-basis flex-direction flex-wrap justify-content align-items align-self align-content position display overflow visibility opacity white-space width height min-width min-height max-width max-height left top right bottom margin margin-left margin-right margin-top margin-bottom padding padding-left padding-right padding-top padding-bottom border-width border-color border-radius border-left-width border-right-width border-top-width border-bottom-width background-image translate rotate scale -unity-font -unity-font-style -unity-text-align -unity-background-image-tint-color row column row-reverse column-reverse center flex-start flex-end stretch space-between space-around space-evenly absolute relative hidden visible none flex wrap nowrap auto bold italic bold-and-italic normal upper-left upper-center upper-right middle-left middle-center middle-right lower-left lower-center lower-right hover active checked focus disabled enabled root VisualElement Label Button Toggle RadioButton Slider SliderInt TextField IntegerField FloatField DropdownField ProgressBar Foldout ScrollView ListView GroupBox Image Box Style Template Instance name class style text label value choices low-value high-value src".Split(' ');

    private bool Sheet
    {
        get
        {
            string extension = Path.GetExtension(file ?? "");
            return extension == ".uxml" || extension == ".uss" || extension == ".tss";
        }
    }

    private bool Comp => file?.EndsWith(".compute") ?? false;

    private void CheckSheet()
    {
        string text = ed.Text;
        string text2 = null;
        int value = 1;
        if (file.EndsWith(".uxml"))
        {
            try
            {
                XDocument.Parse(text);
            }
            catch (XmlException ex)
            {
                text2 = ex.Message;
                value = Math.Max(1, ex.LineNumber);
            }
        }
        else
        {
            int num = 0;
            int num2 = 1;
            for (int i = 0; i < text.Length; i++)
            {
                if (text2 != null)
                {
                    break;
                }
                if (text[i] == '\n')
                {
                    num2++;
                }
                else if (text[i] == '{')
                {
                    if (++num > 1)
                    {
                        text2 = L.T("A } is missing before this line");
                        value = num2;
                    }
                }
                else if (text[i] == '}' && --num < 0)
                {
                    text2 = L.T("This } has no {");
                    value = num2;
                }
            }
            if (text2 == null && num > 0)
            {
                text2 = L.T("A } is missing");
                value = num2;
            }
        }
        List<Problem> list;
        if (text2 != null)
        {
            int num3 = 1;
            list = new List<Problem>(num3);
            CollectionsMarshal.SetCount(list, num3);
            CollectionsMarshal.AsSpan(list)[0] = new Problem(file, Math.Clamp(value, 1, ed.Document.LineCount), 1, text2, IsError: true);
        }
        else
        {
            list = new List<Problem>();
        }
        problems = list;
        errs.Label.Text = problems.Count.ToString();
        ((Panel)errs.Child).Children[0] = new Icon((text2 != null) ? "octagon-alert" : "check", 22.0, (text2 != null) ? C.X : C.Accent);
        marks.Redraw(ed);
    }
}
