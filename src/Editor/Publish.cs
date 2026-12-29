using System.Text.Json.Nodes; using System.Text.RegularExpressions; using Avalonia; using Avalonia.Controls; using Avalonia.Layout; using Avalonia.Media; using Avalonia.Platform.Storage; using Avalonia.Threading; using SkiaSharp; using Star3D.Packing; using Star3D.Scripting; using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Threading; using System.Threading.Tasks; using Avalonia.Input;
namespace Star3D.Editor;
using Color = Star3D.Color; using Grid = Avalonia.Controls.Grid; using Path = System.IO.Path;
/// Makes a finished app out of the open project: an APK to install, or an AAB for Google Play.
static class Publish {
    /// The app gives these: the ready player, this app's own package, a private folder for keys, and a way to install.
    public static Func<Stream> Kit, Own; public static string KeysDir, Work; public static Action<string> Install; static CancellationTokenSource stop; static bool busy;
    static GameSettings P => GameSettings.now;
    // --- names
    static string Word(string s) { s = new string((s ?? "").ToLowerInvariant().Where(char.IsAsciiLetterOrDigit).ToArray()); return s != "" && char.IsDigit(s[0]) ? "g" + s : s; } static string Suggest() { string c = Word(P.companyName), g = Word(P.productName); if (c == "") c = "mycompany"; if (g == "") g = "game" + (uint)Project.Current.Name.Aggregate(17, (h, x) => h * 31 + x) % 10000; return $"com.{c}.{g}"; }
    static readonly HashSet<string> words = ["abstract", "assert", "boolean", "break", "byte", "case", "catch", "char", "class", "const", "continue", "default", "do", "double", "else", "enum", "extends", "final", "finally", "float", "for", "goto", "if", "implements", "import", "instanceof", "int", "interface", "long", "native", "new", "package", "private", "protected", "public", "return", "short", "static", "strictfp", "super", "switch", "synchronized", "this", "throw", "throws", "transient", "try", "void", "volatile", "while", "true", "false", "null"];
    public static string Wrong(string p) => !Regex.IsMatch(p ?? "", @"^[a-zA-Z][a-zA-Z0-9_]*(\.[a-zA-Z][a-zA-Z0-9_]*)+$") ? "The package name needs at least two parts with a dot between them, such as com.company.game, in English letters" : p.Split('.').Any(words.Contains) ? "A part of the package name is a word that Android keeps for itself" : p.Length > 200 ? "The package name is too long" : p.StartsWith("com.example") ? "Google Play refuses names that start with com.example" : null;
    /// Everything that stops the game from being made, in plain words.
    static List<(string text, bool stops)> Checks(bool store) { var l = new List<(string, bool)>(); if (Wrong(P.packageName) is { } w) l.Add((L.T(w), true)); if (string.IsNullOrWhiteSpace(P.productName)) l.Add((L.T("The game needs a name"), true)); if (string.IsNullOrWhiteSpace(P.version)) l.Add((L.T("The game needs a version"), true)); var s = SceneManager.buildScenes; if (s.Count == 0) l.Add((L.T("Add at least one scene to the game"), true)); foreach (var x in s) if (!Project.Current.Has(x)) l.Add((L.F("The scene {0} is gone", Path.GetFileNameWithoutExtension(x)), true)); if (P.icon == null) l.Add((L.T("There is no icon, so a plain one is used"), false)); if (store) { if (KeyName() == "") l.Add((L.T("Choose or make your own signing key first. Google Play refuses the test key."), true)); if ((int?)Project.Current.Settings["published"] is { } was && P.versionCode <= was) l.Add((L.F("The version code has to be higher than {0}, which you have made already", was), true)); if (P.development) l.Add((L.T("This is a test build. Turn off Development before publishing."), true)); } if (Kit == null) l.Add((L.T("This copy of the app has no player inside"), true)); return l; }
    public static void Open(Main m)
{
    if (EditorState.Playing)
    {
        Ui.Toast(L.T("Stop the game first"));
        return;
    }
    if (P.packageName == "")
    {
        P.packageName = Suggest();
    }
    if (busy)
    {
        Ui.Toast(L.T("A game is being made already"));
        return;
    }
    StackPanel stackPanel = new StackPanel
    {
        Margin = new Thickness(6.0, 4.0, 6.0, 16.0)
    };
    StackPanel body = new StackPanel();
    stackPanel.Children.Add(body);
    StackPanel notes = null;
    Fill();
    Ui.Sheet(L.T("Publish the game"), Ui.Scroll(stackPanel), new Btn[3]
    {
        new Btn("package", L.T("AAB for Google Play"), () =>
        {
            Go(m, store: true, install: false);
        }, primary: false, danger: false, null, C.Raised),
        new Btn("download", L.T("Save APK"), () =>
        {
            Go(m, store: false, install: false);
        }, primary: false, danger: false, null, C.Raised),
        new Btn("play", L.T((Install != null) ? "Build and install" : "Build APK"), () =>
        {
            Go(m, store: false, install: true);
        }, primary: true)
    }, tall: true, Save, canClose: true, 560.0);
    Btn B(string ic, string n, Action a)
    {
        Btn btn = new Btn(ic, n, a, primary: false, danger: false, null, C.Raised)
        {
            Margin = new Thickness(8.0, 4.0),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        body.Children.Add(btn);
        return btn;
    }
    void Fill()
    {
        body.Children.Clear();
        H("The game");
        Rows(P, new string[3] { "productName", "companyName", "packageName" });
        Txt(L.T("The package name is the app's address in Google Play. It can't be changed after publishing."));
        Rows(P, new string[6] { "version", "versionCode", "icon", "iconBackground", "iconFront", "iconBack" });
        B("layers", L.F("Scenes in the game: {0}", SceneManager.buildScenes.Count), () =>
        {
            Settings.Scenes(m);
        });
        H("Screen");
        Rows(P, new string[4] { "turning", "fullScreen", "useCutout", "keepScreenOn" });
        B("gauge", L.T("Quality levels"), () =>
        {
            Quality(m);
        });
        H("When it opens");
        Rows(P, new string[4] { "splashColor", "splashPicture", "splashSeconds", "madeWith" });
        H("Android");
        Rows(P, new string[11] { "minAndroid", "internet", "vibration", "microphone", "camera", "location", "notifications", "exactNotifications", "notificationsAfterRestart", "development", "everyFile" });
        H("Signing key");
        string text = KeyName();
        Txt((text == "") ? L.T("The test key signs games for trying on your phone. To publish, make your own key and keep a copy of it.") : L.T("Every update has to be signed with this same key. If it is lost, updates become impossible, so keep a copy."));
        B("lock", (text == "") ? L.T("Test key") : text, () =>
        {
            Keys(Fill);
        });
        body.Children.Add(notes = new StackPanel
        {
            Margin = new Thickness(0.0, 6.0)
        });
        Notes();
    }
    void H(string s)
    {
        TextBlock textBlock = Ui.Text(L.T(s), 15.0, null, wrap: true, FontWeight.DemiBold);
        textBlock.Margin = new Thickness(12.0, 14.0, 12.0, 4.0);
        body.Children.Add(textBlock);
    }
    void Notes()
    {
        if (notes == null)
        {
            return;
        }
        notes.Children.Clear();
        foreach (var item3 in Checks(store: false))
        {
            string item = item3.text;
            bool item2 = item3.stops;
            TextBlock textBlock = Ui.Text((item2 ? "● " : "") + item, 13.5, item2 ? C.X : C.Warn);
            textBlock.Margin = new Thickness(12.0, 3.0);
            notes.Children.Add(textBlock);
        }
    }
    void Rows(object o, params string[] n)
    {
        body.Children.Add(m.Insp.Rows(o, () =>
        {
            Save();
            Dispatcher.UIThread.Post(Notes);
        }, ((IEnumerable<string>)n).Contains));
    }
    static void Save()
    {
        Project.Current.SaveSettings();
        Application.productName = P.productName;
    }
    void Txt(string s, IBrush b = null)
    {
        TextBlock textBlock = Ui.Text(s, 13.5, b ?? C.Dim);
        textBlock.Margin = new Thickness(12.0, 4.0);
        body.Children.Add(textBlock);
    }
}
    // --- making it
    static async void Go(Main m, bool store, bool install) { if (busy) return; var wrong = Checks(store).Where(x => x.stops).ToList(); if (wrong.Count > 0) { await Ui.Confirm(L.T("Something is missing"), string.Join("\n\n", wrong.Select(x => x.text)), L.T("OK")); return; } busy = true; stop = new(); Control top = null; bool shut = false; var t = Ui.Text("", 14.5); t.Margin = new(16, 10, 16, 6); var bar = new ProgressLine { Margin = new(16, 4, 16, 14) }; void Say(string s, double k) => Dispatcher.UIThread.Post(() => { t.Text = L.T(s); bar.Value = k; });
        top = Ui.Sheet(L.T("Making the game"), new StackPanel { Children = { t, bar } }, [new Btn("x", L.T("Cancel"), () => stop.Cancel(), back: C.Raised)], canClose: false); void Shut() { if (!shut) { shut = true; Ui.Close(top); } }
        try { var (file, big) = await Make(store, Say, stop.Token); Shut(); if (store) { Project.Current.Settings["published"] = P.versionCode; Project.Current.SaveSettings(); } var size = Size(new FileInfo(file).Length); if (install && Install != null) { Ui.Toast(L.F("Ready: {0}", Ui.Ltr(size))); Install(file); } else await SaveAs(m, file); Report(big, size, file, m, store); }
        catch (OperationCanceledException) { Shut(); Ui.Toast(L.T("Stopped")); } catch (BuildError e) { Shut(); await Ui.Confirm(L.T("The game wasn't made"), e.Message, L.T("OK")); if (e.File != null) { m.OpenCode(e.File, e.Line); } } catch (Exception e) { Shut(); Star3D.Debug.LogException(e); await Ui.Confirm(L.T("The game wasn't made"), L.T(e.Message), L.T("OK")); } finally { busy = false; } }
    sealed class BuildError(string s, string file = null, int line = 0) : Exception(s) { public readonly string File = file; public readonly int Line = line; } static string Size(long n) => n > 1 << 20 ? $"{n / 1048576.0:0.0} MB" : $"{n / 1024.0:0} KB";
    static void Report(List<(string p, long n)> big, string size, string file, Main m, bool store) { var p = new StackPanel { Margin = new(8, 4, 8, 12) }; void T(string s, IBrush b = null) { var t = Ui.Text(s, 14, b ?? C.Text); t.Margin = new(8, 4); p.Children.Add(t); } T(L.F("Whole size: {0}", Ui.Ltr(size))); T(L.F("Files of the game: {0}", big.Count), C.Dim); foreach (var (q, n) in big.OrderByDescending(x => x.n).Take(12)) { var g = new Grid { ColumnDefinitions = new("*,Auto"), Margin = new(8, 2) }; var a = Ui.Text(Path.GetFileName(q), 13.5, C.Dim, false); a.FlowDirection = FlowDirection.LeftToRight; g.Children.Add(a); var b = Ui.Text(Ui.Ltr(Size(n)), 13.5, wrap: false); Grid.SetColumn(b, 1); g.Children.Add(b); p.Children.Add(g); } Ui.Sheet(L.T(store ? "The AAB is ready" : "The APK is ready"), Ui.Scroll(p), [new Btn("download", L.T("Save a copy"), async () => await SaveAs(m, file), back: C.Raised)]); }
    static async Task SaveAs(Visual v, string file) { var top = TopLevel.GetTopLevel(v); if (top == null) return; var ext = Path.GetExtension(file)[1..]; var f = await top.StorageProvider.SaveFilePickerAsync(new() { SuggestedFileName = Path.GetFileName(file), DefaultExtension = ext }); if (f == null) return; await using var o = await f.OpenWriteAsync(); await using var i = File.OpenRead(file); await i.CopyToAsync(o); Ui.Toast(L.T("Saved")); }
    /// Does the whole job and gives the file with the sizes of what went in.
    public static async Task<(string file, List<(string, long)> parts)> Make(bool store, Action<string, double> say, CancellationToken c)
{
    Project pj = Project.Current; var clock = System.Diagnostics.Stopwatch.StartNew(); try { UnityEditor.Build.BuildSteps.Before("Builds/" + pj.Name + (store ? ".aab" : ".apk")); } catch (UnityEditor.Build.BuildFailedException e) { throw new BuildError(e.Message); }
    if (EditorState.Dirty)
    {
        EditorState.Save();
    }
    pj.SaveSettings();
    JsonObject set = (JsonObject)pj.Settings.DeepClone();
    Icons icons = Icon();
    AppInfo info = Info();
    string text = KeyName();
    SignKey signKey = ((!(text == "")) ? ((await Open(text)) ?? throw new OperationCanceledException()) : TestKey());
    SignKey key = signKey;
    List<string> sc = SceneManager.buildScenes.ToList();
    List<(string, string)> texts = new List<(string, string)>();
    string[] array = pj.AllFiles.ToArray();
    foreach (string text2 in array)
    {
        if (text2.Contains("/Editor/"))
        {
            continue;
        }
        if (text2.EndsWith(".cs"))
        {
            texts.Add((text2, pj.Text(text2)));
        }
        else
        {
            if (!text2.EndsWith(".vgraph"))
            {
                continue;
            }
            VisualGraph visualGraph = VisualGraph.FromJson(pj.Text(text2), Path.GetFileNameWithoutExtension(text2));
            visualGraph.path = text2;
            foreach (VNode node in visualGraph.nodes)
            {
                node.stop = false;
            }
            texts.Add((text2, visualGraph.ToCode()));
        }
    }
    var done = await Task.Run(() =>
    {
        Directory.CreateDirectory(Work);
        string[] files = Directory.GetFiles(Work);
        foreach (string text3 in files)
        {
            if (!text3.EndsWith(".kit"))
            {
                File.Delete(text3);
            }
        }
        say("Building the scripts", 0.04);
        byte[] code = null;
        if (texts.Count > 0)
        {
            ScriptService scriptService = new ScriptService(editor: false); scriptService.Define(P.scriptingDefineSymbols); scriptService.Use(pj.Scripts.Libs.Where(l => !l.EditorOnly).ToList());
            foreach (var (file, text4) in texts)
            {
                scriptService.Update(file, text4);
            }
            var (array2, _, source) = scriptService.Build();
            if (array2 == null)
            {
                Problem problem = source.First((Problem x) => x.IsError);
                throw new BuildError($"{Path.GetFileName(problem.File)}:{problem.Line}\n{problem.Message}", problem.File, problem.Line);
            }
            code = array2;
        }
        c.ThrowIfCancellationRequested();
        say("Choosing the files", 0.12);
        List<string> source2 = GameContents.Of(pj, sc, set, P.everyFile);
        try { UnityEditor.Build.BuildSteps.Shaders(source2.Select(pj.GuidOf).ToList()); } catch (Exception e) { Star3D.Debug.LogException(e); }
        say("Putting sprites together", 0.14);
        AtlasPacker.Plan plan = AtlasPacker.Prepare(pj, source2, Thumbs.Png);
        foreach (string x in plan.says) Debug.LogWarning(x);
        string text5 = Path.Combine(Work, "game.s3d");
        List<(string, long)> parts = new List<(string, long)>();
        /* what the game was seen to use when it was played here is made ready while it starts */
        var shaders = Path.Combine(pj.Root, "Library", "Shaders.bin"); try { var startAt = Path.Combine(pj.Root, "Library", "Start.json"); if (File.Exists(startAt) && JsonNode.Parse(File.ReadAllText(startAt))?["files"] is JsonArray begin) { var goes = source2.Select(pj.GuidOf).ToHashSet(); set["start"] = new JsonArray(begin.Select(x => (string)x).Where(goes.Contains).Select(x => (JsonNode)x).ToArray()); } } catch (Exception e) when (e is IOException or System.Text.Json.JsonException) { }
        say("Packing the files", 0.18);
        using (FileStream o = File.Create(text5))
        {
            GamePack.Write(o, set, code, source2.Select((string u) => ((string u, string, JsonObject, Func<byte[]>))(u: u, pj.GuidOf(u), plan.changed.TryGetValue(u, out var ch) ? ch.info : pj.Info(u), () =>
            {
                c.ThrowIfCancellationRequested();
                byte[] array3 = plan.changed.TryGetValue(u, out var ch) ? ch.data : pj.Read(u);
                lock (parts)
                {
                    parts.Add((u, array3.Length));
                    return array3;
                }
            })).Concat(plan.added.Select(a => (a.path, a.guid, a.info, (Func<byte[]>)(() => { lock (parts) parts.Add((a.path, a.data.Length)); return a.data; })))).Concat(source2.Where(u => !plan.changed.ContainsKey(u) && pj.Kept(pj.GuidOf(u)) != null).Select(u => ("//kept/" + pj.GuidOf(u), (string)null, (JsonObject)null, (Func<byte[]>)(() => pj.Kept(pj.GuidOf(u)))))).Concat(File.Exists(shaders) ? new (string, string, JsonObject, Func<byte[]>)[] { ("//shaders", null, null, () => File.ReadAllBytes(shaders)) } : []).Concat(pj.Scripts.Libs.Where(l => !l.EditorOnly && l.Code != null).Select(l => (("//lib/" + l.Name, (string)null, (JsonObject)null, (Func<byte[]>)(() => l.Code))))).ToList(), (float k) =>
            {
                say("Packing the files", 0.18 + 0.55 * (double)k);
            });
        }
        c.ThrowIfCancellationRequested();
        say(store ? "Making the AAB" : "Making the APK", 0.78);
        string text6 = string.Concat(info.Label.Select((char x) => (!char.IsLetterOrDigit(x) && x != ' ' && x != '-' && x != '_') ? '_' : x)).Trim();
        string text7 = Path.Combine(Work, $"{((text6 == "") ? "Game" : text6)} {string.Concat(info.VersionName.Select((char x) => (!char.IsAsciiLetterOrDigit(x) && x != '-' && x != '.') ? '_' : x))}.{(store ? "aab" : "apk")}");
        using (key)
        {
            Builder builder = new Builder(Seek(Kit, "player.kit"), Own?.Invoke());
            foreach (var so in pj.Natives("arm64")) if (!builder.Natives.TryAdd(Path.GetFileName(so), pj.Full(so))) throw new InvalidDataException(L.T("Two libraries have the same name") + ": " + Path.GetFileName(so));
            if (store)
            {
                builder.Aab(text7, info, text5, icons, key);
            }
            else
            {
                builder.Apk(text7, info, text5, icons, key);
            }
        }
        File.Delete(text5);
        say("Ready", 1.0);
        return (file: text7, parts: parts);
    }, c); try { UnityEditor.Build.BuildSteps.After(done.file, new FileInfo(done.file).Length, clock.Elapsed, done.parts); } catch (Exception e) { Star3D.Debug.LogException(e.InnerException ?? e); } return done;
}
    static Stream Seek(Func<Stream> f, string name) { var s = f(); if (s.CanSeek) return s; var to = Path.Combine(Work, name); using (s) using (var o = File.Create(to)) s.CopyTo(o); return File.OpenRead(to); }
    /// The permissions that the scripts of the game need, found by what they use, as Unity does.
    public static HashSet<string> Asked() { var r = new HashSet<string>(); const string A = "android.permission."; foreach (var f in Project.Current.AllFiles) { if (!f.EndsWith(".cs") || ("/" + f).Contains("/Editor/")) continue; string t; try { t = File.ReadAllText(Project.Current.Full(f)); } catch (IOException) { continue; } t = System.Text.RegularExpressions.Regex.Replace(t, @"//[^\n]*|/\*.*?\*/", "", System.Text.RegularExpressions.RegexOptions.Singleline); void If(string what, params string[] p) { if (System.Text.RegularExpressions.Regex.IsMatch(t, what)) foreach (var x in p) r.Add(A + x); }
        If(@"\bMicrophone\s*\.\s*Start\b|\bPermission\s*\.\s*Microphone\b|UserAuthorization\s*\.\s*Microphone", "RECORD_AUDIO"); If(@"\bnew\s+WebCamTexture\b|\bPermission\s*\.\s*Camera\b|UserAuthorization\s*\.\s*WebCam", "CAMERA"); If(@"\bInput\s*\.\s*location\b|\bPermission\s*\.\s*FineLocation\b", "ACCESS_FINE_LOCATION", "ACCESS_COARSE_LOCATION"); If(@"\bPermission\s*\.\s*CoarseLocation\b", "ACCESS_COARSE_LOCATION"); If(@"\bHandheld\s*\.\s*Vibrate\b", "VIBRATE"); If(@"\bUnityWebRequest\b|\bNetworkManager\b|\bSystem\.Net\b|\bnew\s+(HttpClient|TcpClient|UdpClient|ClientWebSocket)\b", "INTERNET", "ACCESS_NETWORK_STATE");
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(t, "\"(android\\.permission\\.[A-Z_]+)\"")) r.Add(m.Groups[1].Value); } return r; }
    private static AppInfo Info()
{
    List<string> list = new List<string>();
    if (P.internet)
    {
        list.Add("android.permission.INTERNET");
        list.Add("android.permission.ACCESS_NETWORK_STATE");
    }
    if (P.vibration)
    {
        list.Add("android.permission.VIBRATE");
    }
    if (P.microphone)
    {
        list.Add("android.permission.RECORD_AUDIO");
    }
    if (P.camera)
    {
        list.Add("android.permission.CAMERA");
    }
    if (P.notifications)
    {
        list.Add("android.permission.POST_NOTIFICATIONS");
        if (!list.Contains("android.permission.VIBRATE")) list.Add("android.permission.VIBRATE");
        if (P.exactNotifications) list.Add("android.permission.SCHEDULE_EXACT_ALARM");
        if (P.notificationsAfterRestart) list.Add("android.permission.RECEIVE_BOOT_COMPLETED");
    }
    if (P.location)
    {
        list.Add("android.permission.ACCESS_FINE_LOCATION");
        list.Add("android.permission.ACCESS_COARSE_LOCATION");
    }
    foreach (var p in Asked()) if (!list.Contains(p)) list.Add(p);
    string packageName = P.packageName;
    string productName = P.productName;
    string version = P.version;
    int versionCode = Math.Max(1, P.versionCode);
    int minSdk = Math.Clamp(P.minAndroid, 26, 37);
    return new AppInfo(packageName, productName, version, versionCode, minSdk, P.turning switch
    {
        GameTurn.Portrait => 7, 
        GameTurn.Landscape => 6, 
        GameTurn.PortraitOnly => 1, 
        GameTurn.LandscapeOnly => 0, 
        _ => 13, 
    }, list.ToArray());
}
    /// The icon in the three forms that phones ask for.
    static Icons Icon() { SKBitmap Pic(Texture2D t) => t?.guid is { } g && Project.Current.PathOf(g) is { } rel ? SKBitmap.Decode(Project.Current.Read(rel)) : null; SKBitmap pic = Pic(P.icon), front = Pic(P.iconFront), behind = Pic(P.iconBack); var bc = P.iconBackground; var back = new SKColor((byte)(Mathf.Clamp01(bc.r) * 255), (byte)(Mathf.Clamp01(bc.g) * 255), (byte)(Mathf.Clamp01(bc.b) * 255)); byte[] Draw(int n, Action<SKCanvas> d) { using var s = SKSurface.Create(new SKImageInfo(n, n, SKColorType.Rgba8888, SKAlphaType.Premul)); s.Canvas.Clear(SKColors.Transparent); d(s.Canvas); using var i = s.Snapshot(); using var e = i.Encode(SKEncodedImageFormat.Png, 100); return e.ToArray(); }
        void Whole(SKCanvas c, SKBitmap b, SKRect r) { using var im = SKImage.FromBitmap(b); c.DrawImage(im, r, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear)); }
        void Face(SKCanvas c, SKRect r) { if (pic == null && front != null) { if (behind != null) Whole(c, behind, r); Whole(c, front, r); return; } if (pic != null) { using var im = SKImage.FromBitmap(pic); float k = Math.Min(r.Width / pic.Width, r.Height / pic.Height); float w = pic.Width * k, h = pic.Height * k; c.DrawImage(im, new SKRect(r.MidX - w / 2, r.MidY - h / 2, r.MidX + w / 2, r.MidY + h / 2), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear)); return; } using var pt = new SKPaint { Color = back.Red + back.Green + back.Blue > 420 ? new SKColor(40, 45, 52) : SKColors.White, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round, IsAntialias = true }; using var ph = SKPath.ParseSvgPathData(IconData.Paths["gamepad-2"]); c.Save(); float z = r.Width * .56f / 24; c.Translate(r.MidX - 12 * z, r.MidY - 12 * z); c.Scale(z); if (ph != null) c.DrawPath(ph, pt); c.Restore(); }
        var ic = new Icons(Draw(192, c => { using var pt = new SKPaint { Color = back, IsAntialias = true }; using var rr = new SKRoundRect(new SKRect(8, 8, 184, 184), 36); c.DrawRoundRect(rr, pt); c.ClipRoundRect(rr, antialias: true); Face(c, new(8, 8, 184, 184)); }), Draw(432, c => { if (front == null) Face(c, new(72, 72, 360, 360)); else Whole(c, front, new(0, 0, 432, 432)); }), Draw(432, c => { c.Clear(back); if (behind != null) Whole(c, behind, new(0, 0, 432, 432)); })); pic?.Dispose(); front?.Dispose(); behind?.Dispose(); return ic; }
    // --- keys: kept in a folder that no other app and no shared project can see
    static string KeyFile(string n) => Path.Combine(KeysDir, n + ".p12"); static string KeyInfo(string n) => Path.Combine(KeysDir, n + ".json"); static string KeyName() { var n = (string)Project.Current.Settings["key"] ?? ""; return n != "" && File.Exists(KeyFile(n)) ? n : ""; } static void Use(string n) { Project.Current.Settings["key"] = n; Project.Current.SaveSettings(); }
    static SignKey TestKey() { Directory.CreateDirectory(KeysDir); var f = Path.Combine(KeysDir, "test.key"); if (File.Exists(f)) try { return SignKey.Load(File.ReadAllBytes(f), "star3dtest"); } catch (Exception) { } var k = SignKey.Create("test", "Star3D test", "", "", 50); File.WriteAllBytes(f, k.Save("star3dtest")); return k; }
    static readonly Dictionary<string, string> known = new(); static async Task<SignKey> Open(string n) { var j = File.Exists(KeyInfo(n)) ? JsonNode.Parse(File.ReadAllText(KeyInfo(n))) : null; var pw = known.GetValueOrDefault(n) ?? (string)j?["password"]; for (int i = 0; i < 5; i++) { if (pw == null) { pw = await Secret(L.F("Password of {0}", n)); if (pw == null) return null; } try { var data = File.ReadAllBytes(KeyFile(n)); var q = pw; var k = await Task.Run(() => SignKey.Load(data, q, (string)j?["alias"])); known[n] = pw; return k; } catch (UnauthorizedAccessException e) { Ui.Toast(L.T(e.Message)); pw = null; } } return null; }
    static Task<string> Secret(string title) { var r = new TaskCompletionSource<string>(); Control top = null; var t = Ui.Input(""); t.PasswordChar = '•'; t.Margin = new(16, 8); t.FlowDirection = FlowDirection.LeftToRight; void Go() { r.TrySetResult(t.Text ?? ""); Ui.Close(top); } t.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) { e.Handled = true; Go(); } }; top = Ui.Sheet(title, Ui.Scroll(t), [new Btn(null, L.T("Cancel"), () => Ui.Close(top)), new Btn(null, L.T("OK"), Go, true)], closed: () => r.TrySetResult(null)); Dispatcher.UIThread.Post(() => t.Focus()); return r.Task; }
    static void Keys(Action done) { Directory.CreateDirectory(KeysDir); var p = new StackPanel { Margin = new(8, 4, 8, 12) }; void Fill() { p.Children.Clear(); var now = KeyName(); void Row(string n, string name, string icon) { var g = new Grid { ColumnDefinitions = new("*,Auto") }; var b = new Btn(icon, name, () => { Use(n); Fill(); }, back: C.Raised) { Selected = now == n, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new(2, 3) }; g.Children.Add(b); if (n != "") { Btn mo = null; mo = new Btn("ellipsis-vertical", null, () => Ui.Menu(mo, [new(L.T("Save a copy"), () => Copy(mo, n), "download"), new(L.T("About this key"), async () => { using var k = await Open(n); if (k != null) await Ui.Confirm(n, $"{k.Owner}\n\n{L.F("Valid until {0}", Ui.Ltr(k.Until.ToString("yyyy-MM-dd")))}\n\nSHA-1\n{Ui.Ltr(k.Sha1)}\n\nSHA-256\n{Ui.Ltr(k.Sha256)}", L.T("OK")); }, "circle-help"), new(L.T("Delete"), async () => { if (await Ui.Confirm(L.F("Delete {0}?", n), L.T("Without this key, apps that were signed with it can't be updated any more. Save a copy first."), L.T("Delete"), true)) { File.Delete(KeyFile(n)); File.Delete(KeyInfo(n)); if (now == n) Use(""); Fill(); } }, "trash-2", Danger: true)], n), tip: L.T("Actions")); Grid.SetColumn(mo, 1); g.Children.Add(mo); } p.Children.Add(g); }
            Row("", L.T("Test key"), "bug"); foreach (var f in Directory.GetFiles(KeysDir, "*.p12").OrderBy(x => x)) Row(Path.GetFileNameWithoutExtension(f), Path.GetFileNameWithoutExtension(f), "lock"); var w = new WrapPanel { Margin = new(0, 10) }; w.Children.Add(new Btn("plus", L.T("Make a new key"), () => New(Fill), true) { Margin = new(4) }); w.Children.Add(new Btn("folder-open", L.T("Open a key file"), () => Import(w, Fill), back: C.Raised) { Margin = new(4) }); p.Children.Add(w); var t = Ui.Text(L.T("Files that end with .jks, .keystore or .p12 can be opened, also those made by Android Studio."), 13, C.Dim); t.Margin = new(6, 2); p.Children.Add(t); } Fill(); Ui.Sheet(L.T("Signing key"), Ui.Scroll(p), closed: done); }
    static string Free(string n) { n = string.Concat(n.Select(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_' ? c : '_')).Trim(); if (n is "" or "test") n = "key"; var m = n; for (int i = 2; File.Exists(KeyFile(m)); i++) m = n + " " + i; return m; } static void Put(string n, byte[] f, string alias, string pw, bool keep) { Directory.CreateDirectory(KeysDir); File.WriteAllBytes(KeyFile(n), f); File.WriteAllText(KeyInfo(n), new JsonObject { ["alias"] = alias, ["password"] = keep ? pw : null }.ToJsonString()); known[n] = pw; Use(n); }
    static async void Copy(Visual v, string n) { try { var top = TopLevel.GetTopLevel(v); var f = await top.StorageProvider.SaveFilePickerAsync(new() { SuggestedFileName = n + ".p12", DefaultExtension = "p12" }); if (f == null) return; await using var o = await f.OpenWriteAsync(); await o.WriteAsync(File.ReadAllBytes(KeyFile(n))); Ui.Toast(L.T("Saved. Keep the password too.")); } catch (Exception e) { Ui.Toast(e.Message); } }
    static void New(Action done) { var p = new StackPanel { Margin = new(8, 4, 8, 12) }; Control top = null; TextBox F(string n, string v, bool secret = false) { var t = Ui.Input(v); if (secret) { t.PasswordChar = '•'; t.FlowDirection = FlowDirection.LeftToRight; } p.Children.Add(new Row(Ui.Text(L.T(n), 14, C.Dim), t, 170)); return t; } var name = F("Name of the key", P.productName); var p1 = F("Password", "", true); var p2 = F("The password again", "", true); var own = F("Your name", ""); var org = F("Company", P.companyName == "MyCompany" ? "" : P.companyName); var land = F("Country code, such as SA", ""); bool keep = true; Btn kb = null; kb = new Btn("check", L.T("Remember the password on this phone"), () => { keep = !keep; kb.Selected = keep; }, back: C.Raised) { Selected = true, Margin = new(2, 8), HorizontalAlignment = HorizontalAlignment.Left }; p.Children.Add(kb); var say = Ui.Text(L.T("Write the password down somewhere safe. Nobody can bring it back."), 13, C.Warn); say.Margin = new(6, 2); p.Children.Add(say);
        top = Ui.Sheet(L.T("Make a new key"), Ui.Scroll(p), [new Btn(null, L.T("Cancel"), () => Ui.Close(top)), new Btn(null, L.T("Create"), async () => { if ((p1.Text ?? "").Length < 6) { Ui.Toast(L.T("The password needs at least 6 letters")); return; } if (p1.Text != p2.Text) { Ui.Toast(L.T("The two passwords differ")); return; } var n = Free(name.Text ?? ""); string pw = p1.Text, a = own.Text, o = org.Text, l = land.Text; var data = await Task.Run(() => { using var k = SignKey.Create("key", string.IsNullOrWhiteSpace(a) ? n : a, o, l, 50); return k.Save(pw); }); Put(n, data, "key", pw, keep); Ui.Close(top); done(); Ui.Toast(L.T("The key is ready. Save a copy of it now.")); }, true)]); }
    static async void Import(Visual v, Action done) { try { var fs = await TopLevel.GetTopLevel(v).StorageProvider.OpenFilePickerAsync(new()); if (fs.Count == 0) return; using var m = new MemoryStream(); await using (var s = await fs[0].OpenReadAsync()) await s.CopyToAsync(m); var data = m.ToArray(); var nm = Path.GetFileNameWithoutExtension(fs[0].Name); while (true) { var pw = await Secret(L.F("Password of {0}", fs[0].Name)); if (pw == null) return; string alias = null, kp = null; while (true) try { using var k = await Task.Run(() => SignKey.Load(data, pw, alias, kp)); var n = Free(nm); Put(n, k.Save(pw), k.Alias, pw, true); done(); Ui.Toast(L.F("The key {0} is ready", n)); return; } catch (UnauthorizedAccessException e) when (e.Message.Contains("own password")) { kp = await Secret(L.T("The key's own password")); if (kp == null) return; } catch (UnauthorizedAccessException e) { Ui.Toast(L.T(e.Message)); break; } } } catch (Exception e) { Ui.Toast(L.T(e.Message)); } }
    // --- how heavy the picture is
    public static void Quality(Main m) { var p = new StackPanel { Margin = new(6, 4, 6, 14) }; void Save() { QualitySettings.SetQualityLevel(QualitySettings.GetQualityLevel()); Project.Current.SaveSettings(); m.View.Redraw(); } void Fill() { p.Children.Clear(); var t = Ui.Text(L.T("The chosen level is used in the editor and when the game starts. Scripts can change it with QualitySettings.SetQualityLevel."), 13.5, C.Dim); t.Margin = new(10, 4); p.Children.Add(t); var w = new WrapPanel { Margin = new(4, 4) }; int at = QualitySettings.GetQualityLevel(); for (int i = 0; i < QualitySettings.levels.Count; i++) { int k = i; w.Children.Add(new Btn(k == at ? "check" : null, L.T(QualitySettings.levels[i].name), () => { QualitySettings.SetQualityLevel(k); Save(); Fill(); }, back: C.Raised) { Selected = k == at, Margin = new(4) }); } w.Children.Add(new Btn("plus", null, () => { var l = QualitySettings.levels[at]; QualitySettings.levels.Add(new() { name = L.T("New level"), renderScale = l.renderScale, upscaling = l.upscaling, antiAliasing = l.antiAliasing, shadowCascades = l.shadowCascades, shadowDistance = l.shadowDistance, shadowResolution = l.shadowResolution, frameRate = l.frameRate }); QualitySettings.SetQualityLevel(QualitySettings.levels.Count - 1); Save(); Fill(); }, tip: L.T("Add")) { Margin = new(4) }); if (QualitySettings.levels.Count > 1) w.Children.Add(new Btn("trash-2", null, () => { QualitySettings.levels.RemoveAt(at); QualitySettings.SetQualityLevel(Math.Max(0, at - 1)); Save(); Fill(); }, tip: L.T("Delete")) { Margin = new(4) }); p.Children.Add(w); p.Children.Add(m.Insp.Rows(QualitySettings.levels[at], Save)); } Fill(); Ui.Sheet(L.T("Quality levels"), Ui.Scroll(p)); }
}
sealed class ProgressLine : Control { double v; public double Value { get => v; set { v = value; InvalidateVisual(); } } public ProgressLine() { Height = 10; } public override void Render(DrawingContext c) { c.DrawRectangle(C.Field, null, new RoundedRect(new Avalonia.Rect(Bounds.Size), 5)); if (v > 0) c.DrawRectangle(C.Accent, null, new RoundedRect(new Avalonia.Rect(0, 0, Math.Max(10, Bounds.Width * Math.Clamp(v, 0, 1)), Bounds.Height), 5)); } }
