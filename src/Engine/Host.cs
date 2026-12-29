using System.Collections; using System.Text.Json.Nodes; using System; using System.IO; using System.Linq; using Star3D.Events; using System.Collections.Concurrent; using System.Globalization; using System.Collections.Generic; using System.Runtime.InteropServices;
namespace Star3D;
public enum ScreenOrientation { Portrait = 1, PortraitUpsideDown, LandscapeLeft, LandscapeRight, AutoRotation } public enum NetworkReachability { NotReachable, ReachableViaCarrierDataNetwork, ReachableViaLocalAreaNetwork }
public enum SystemLanguage { Afrikaans, Arabic, Basque, Belarusian, Bulgarian, Catalan, Chinese, Czech, Danish, Dutch, English, Estonian, Faroese, Finnish, French, German, Greek, Hebrew, Hungarian, Icelandic, Indonesian, Italian, Japanese, Korean, Latvian, Lithuanian, Norwegian, Polish, Portuguese, Romanian, Russian, SerboCroatian, Slovak, Slovenian, Spanish, Swedish, Thai, Turkish, Ukrainian, Vietnamese, ChineseSimplified, ChineseTraditional, Unknown, Hindi }
public static class SleepTimeout { public const int NeverSleep = -1, SystemSetting = -2; } public struct Resolution { public int width, height; public float refreshRate; public override string ToString() => $"{width} x {height} @ {refreshRate:0}Hz"; }
/// What only the device can do. The app that shows the game fills these in.
public static class Host { public static Action<string> openUrl; public static Action<ScreenOrientation> turn; public static Action<bool> awake; public static Func<Rect> safe; public static Func<int> net; public static string language = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName; public static Action<bool> bars; public static float refresh = 60; /// Hears after every picture of a running game how long the processor and the graphics chip worked on it, and how long they may, in thousandths of a second.
    public static Action<double, double, double> worked; public static int memory = 4096;
    internal static readonly System.Collections.Concurrent.ConcurrentQueue<Action> later = new(); /// Runs something in the game's own thread before the next frame.
    public static void Post(Action a) => later.Enqueue(a); internal static void RunLater() { while (later.TryDequeue(out var a)) try { a(); } catch (Exception e) { Debug.LogException(e); } } 
    public static Action<bool, bool, bool, bool> turns;

    public static Action<float> brightness;

    public static Func<Rect[]> cutouts;

    public static Func<string, bool> allowed;

    public static Action<string, Action<bool>> ask;

    /// True when the phone wants the reason for a permission to be explained before it is asked for again.
    public static Func<string, bool> explain;

    public static Action<bool> steady;
}
public static partial class Application {
    public static bool isPlaying { get; internal set; } public static bool isEditor { get; set; } public static bool isFocused { get; internal set; } = true; public static bool isMobilePlatform => OperatingSystem.IsAndroid(); public static bool runInBackground { get; set; } public static RuntimePlatform platform => OperatingSystem.IsAndroid() ? RuntimePlatform.Android : OperatingSystem.IsWindows() ? RuntimePlatform.WindowsPlayer : RuntimePlatform.LinuxPlayer;
    public static string persistentDataPath { get; set; } = Path.GetTempPath(); public static string temporaryCachePath { get; set; } = Path.GetTempPath(); public static string dataPath { get; set; } = ""; static string stream; public static string streamingAssetsPath { get => stream ?? Path.Combine(dataPath, "StreamingAssets"); set => stream = value; } public static int targetFrameRate { get; set; } = -1; public static string version { get; set; } = "1.0"; public static string productName { get; set; } = "Game"; public static string companyName { get; set; } = ""; public static string identifier { get; set; } = ""; public static string unityVersion => "6000.0"; public static bool genuine => true;
    public static event Action<bool> focusChanged; public static event Action quitting, lowMemory; public static event Func<bool> wantsToQuit; public delegate void LogCallback(string condition, string stackTrace, LogType type); public static event LogCallback logMessageReceived { add => Debug.logReceived += Same(value); remove => Debug.logReceived -= Same(value); } static Action<string, string, LogType> Same(LogCallback v) => v == null ? null : v.Method.CreateDelegate<Action<string, string, LogType>>(v.Target);
    public static Action quitRequested; public static void Quit() => Quit(0); public static void Quit(int exitCode) { if (wantsToQuit != null) foreach (Func<bool> f in wantsToQuit.GetInvocationList()) if (!f()) return; quitting?.Invoke(); quitRequested?.Invoke(); } public static void OpenURL(string url) { if (Host.openUrl != null) Host.openUrl(url); else Debug.Log("Would open " + url); } internal static void Focused(bool on) { isFocused = on; focusChanged?.Invoke(on); } public static void LowMemory() { lowMemory?.Invoke(); GiveBack(true); }
    static double gaveAt = -1000; /// Loading a large scene leaves much room behind that nothing uses any more. The phone gets it back, but only when it is worth the short stop.
    internal static void GiveBack(bool now) { double t = Time.realtimeSinceStartupAsDouble; if (!now) { if (t - gaveAt < 20) return; var i = GC.GetGCMemoryInfo(); if (i.TotalCommittedBytes - GC.GetTotalMemory(false) < 96L << 20 && GC.GetTotalMemory(false) < 256L << 20) return; } gaveAt = t; System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce; GC.Collect(2, GCCollectionMode.Aggressive, true, true); } internal static void Forget() { focusChanged = null; quitting = lowMemory = null; wantsToQuit = null; }
    public static NetworkReachability internetReachability => (NetworkReachability)(Host.net?.Invoke() ?? 2); public static SystemLanguage systemLanguage => Host.language switch { "ar" => SystemLanguage.Arabic, "en" => SystemLanguage.English, "fr" => SystemLanguage.French, "de" => SystemLanguage.German, "es" => SystemLanguage.Spanish, "tr" => SystemLanguage.Turkish, "ru" => SystemLanguage.Russian, "zh" => SystemLanguage.Chinese, "ja" => SystemLanguage.Japanese, "ko" => SystemLanguage.Korean, "it" => SystemLanguage.Italian, "pt" => SystemLanguage.Portuguese, "nl" => SystemLanguage.Dutch, "pl" => SystemLanguage.Polish, "uk" => SystemLanguage.Ukrainian, "id" or "in" => SystemLanguage.Indonesian, "hi" => SystemLanguage.Hindi, "vi" => SystemLanguage.Vietnamese, "th" => SystemLanguage.Thai, "he" or "iw" => SystemLanguage.Hebrew, "sv" => SystemLanguage.Swedish, "da" => SystemLanguage.Danish, "fi" => SystemLanguage.Finnish, "no" or "nb" => SystemLanguage.Norwegian, "cs" => SystemLanguage.Czech, "el" => SystemLanguage.Greek, "hu" => SystemLanguage.Hungarian, "ro" => SystemLanguage.Romanian, "bg" => SystemLanguage.Bulgarian, _ => SystemLanguage.Unknown };

    public static string absoluteURL { get; set; } = "";

    public static ThreadPriority backgroundLoadingPriority { get; set; } = ThreadPriority.Normal;

    public static string buildGUID { get; set; } = "";

    public static string consoleLogPath => Path.Combine(persistentDataPath, "game.log");

    public static ApplicationInstallMode installMode
    {
        get
        {
            if (!isEditor)
            {
                return ApplicationInstallMode.Unknown;
            }
            return ApplicationInstallMode.Editor;
        }
    }

    public static string installerName { get; set; } = "";

    public static bool isBatchMode => false;

    public static bool isConsolePlatform => false;

    public static event Action<string> deepLinkActivated;

    public static event LogCallback logMessageReceivedThreaded
    {
        add
        {
            logMessageReceived += value;
        }
        remove
        {
            logMessageReceived -= value;
        }
    }

    public static event UnityAction onBeforeRender;

    public static void OpenedWith(string url)
    {
        absoluteURL = url;
        deepLinkActivated?.Invoke(url);
    }

    public static bool CanStreamedLevelBeLoaded(int levelIndex)
    {
        if (levelIndex >= 0)
        {
            return levelIndex < SceneManager.buildScenes.Count;
        }
        return false;
    }

    public static bool CanStreamedLevelBeLoaded(string levelName)
    {
        return SceneManager.buildScenes.Any((string p) => p == levelName || Path.GetFileNameWithoutExtension(p) == levelName);
    }

    public static bool HasUserAuthorization(UserAuthorization mode)
    {
        return Host.allowed?.Invoke((mode == UserAuthorization.WebCam) ? "android.permission.CAMERA" : "android.permission.RECORD_AUDIO") ?? true;
    }

    public static AsyncOperation RequestUserAuthorization(UserAuthorization mode)
    {
        AsyncOperation r = new AsyncOperation();
        if (Host.ask == null)
        {
            r.Finish();
        }
        else
        {
            Host.ask((mode == UserAuthorization.WebCam) ? "android.permission.CAMERA" : "android.permission.RECORD_AUDIO", (bool _) =>
            {
                Host.Post(r.Finish);
            });
        }
        return r;
    }

    internal static void BeforeRender()
    {
        onBeforeRender?.Invoke();
    }

    internal static void ForgetMore()
    {
        deepLinkActivated = null;
        onBeforeRender = null;
    }
}
public static partial class Screen { public static int width { get; internal set; } = 1; public static int height { get; internal set; } = 1; public static float dpi { get; set; } = 160; /// The part no camera hole, rounded corner or system bar covers.
    public static Rect safeArea => Host.safe?.Invoke() is { width: > 0 } r ? r : new(0, 0, width, height); public static void SetSize(int w, int h) { width = Math.Max(1, w); height = Math.Max(1, h); }
    static ScreenOrientation want = ScreenOrientation.AutoRotation; public static ScreenOrientation orientation { get => want == ScreenOrientation.AutoRotation ? width > height ? ScreenOrientation.LandscapeLeft : ScreenOrientation.Portrait : want; set { want = value; Host.turn?.Invoke(value); } } static int sleep = SleepTimeout.SystemSetting; public static int sleepTimeout { get => sleep; set { sleep = value; Host.awake?.Invoke(value == SleepTimeout.NeverSleep); } } static bool full = true; public static bool fullScreen { get => full; set { full = value; Host.bars?.Invoke(!value); } }
    public static Resolution currentResolution => new() { width = width, height = height, refreshRate = Host.refresh }; public static Resolution[] resolutions => [currentResolution]; public static void SetResolution(int w, int h, bool fullscreen) { if (w > 0 && width > 0) QualitySettings.renderScale = Mathf.Clamp((float)Math.Min(w, h) / Math.Min(width, height) * QualitySettings.renderScale, .25f, 1); } internal static void Forget() { want = ScreenOrientation.AutoRotation; sleep = SleepTimeout.SystemSetting; } 
    private static readonly bool[] turns = new bool[4] { true, true, true, true };

    private static float lum = -1f;

    public static bool autorotateToPortrait
    {
        get
        {
            return turns[0];
        }
        set
        {
            turns[0] = value;
            Turns();
        }
    }

    public static bool autorotateToPortraitUpsideDown
    {
        get
        {
            return turns[1];
        }
        set
        {
            turns[1] = value;
            Turns();
        }
    }

    public static bool autorotateToLandscapeLeft
    {
        get
        {
            return turns[2];
        }
        set
        {
            turns[2] = value;
            Turns();
        }
    }

    public static bool autorotateToLandscapeRight
    {
        get
        {
            return turns[3];
        }
        set
        {
            turns[3] = value;
            Turns();
        }
    }

    public static float brightness
    {
        get
        {
            if (!(lum < 0f))
            {
                return lum;
            }
            return 1f;
        }
        set
        {
            lum = Mathf.Clamp01(value);
            Host.brightness?.Invoke(lum);
        }
    }

    public static Rect[] cutouts => Host.cutouts?.Invoke() ?? Array.Empty<Rect>();

    public static FullScreenMode fullScreenMode
    {
        get
        {
            if (!fullScreen)
            {
                return FullScreenMode.Windowed;
            }
            return FullScreenMode.FullScreenWindow;
        }
        set
        {
            fullScreen = value != FullScreenMode.Windowed;
        }
    }

    private static void Turns()
    {
        _ = orientation;
        if (want == ScreenOrientation.AutoRotation)
        {
            Host.turns?.Invoke(turns[0], turns[1], turns[2], turns[3]);
        }
    }

    public static void SetResolution(int width, int height, FullScreenMode fullscreenMode)
    {
        SetResolution(width, height, fullscreenMode != FullScreenMode.Windowed);
    }
}
/// Files under any folder named Resources, loaded by name while the game runs.
public static partial class Resources {
    static string Key(string p) { int i = p.LastIndexOf("/Resources/", StringComparison.Ordinal); if (i < 0) return null; p = p[(i + 11)..]; int d = p.LastIndexOf('.'); return d > p.LastIndexOf('/') ? p[..d] : p; }
    static Object As(string rel, Type t) { var a = Assets.Get(GameFiles.Current.GuidOf(rel), t); if (a == null) return null; if (a is PrefabAsset p && t != typeof(PrefabAsset)) return typeof(Component).IsAssignableFrom(t) ? p.Root.GetComponent(t) : t.IsAssignableFrom(typeof(GameObject)) ? p.Root : null; if (t == typeof(Sprite) && a is Texture2D x) return x.sprites.FirstOrDefault(); return t.IsInstanceOfType(a) ? a : null; }
    public static Object Load(string path, Type systemTypeInstance) { path = path.Trim('/'); foreach (var f in GameFiles.Current?.All.ToArray() ?? []) if (Key(f) == path && As(f, systemTypeInstance) is { } o) return o; return null; } public static Object Load(string path) => Load(path, typeof(Object)); public static T Load<T>(string path) where T : Object => Load(path, typeof(T)) as T;
    public static T[] LoadAll<T>(string path) where T : Object { path = path.Trim('/'); var l = new List<T>(); foreach (var f in GameFiles.Current?.All.ToArray() ?? []) if (Key(f) is { } k && (path == "" || k == path || k.StartsWith(path + "/"))) { if (typeof(T) == typeof(Sprite) && Assets.Get(GameFiles.Current.GuidOf(f)) is Texture2D x) l.AddRange(x.sprites.Cast<T>()); else if (As(f, typeof(T)) is T o) l.Add(o); } return l.ToArray(); }
    public static ResourceRequest LoadAsync<T>(string path) where T : Object { var r = new ResourceRequest(); Host.Post(() => { r.asset = Load<T>(path); r.Finish(); }); return r; } public static AsyncOperation UnloadUnusedAssets() { Application.GiveBack(true); var r = new AsyncOperation(); r.Finish(); return r; } /// Frees a file of the project that was loaded; it is read again when something asks for it.
    public static void UnloadAsset(Object assetToUnload) { if (assetToUnload is GameObject or Component) throw new ArgumentException("UnloadAsset may only be used on individual assets and can not be used on GameObject's / Components / AssetBundles"); if (assetToUnload is Asset { guid: { } g } && !g.Contains('#')) Assets.Forget(g); } 
    public static T[] FindObjectsOfTypeAll<T>() where T : Object
    {
        List<T> list = new List<T>();
        if (typeof(Asset).IsAssignableFrom(typeof(T)))
        {
            list.AddRange(Assets.Loaded.OfType<T>());
        }
        list.AddRange(Object.FindObjectsOfType<T>(includeInactive: true));
        return list.Distinct().ToArray();
    }
}
public sealed class ResourceRequest : AsyncOperation { public Object asset { get; internal set; } }
public class AsyncOperation : YieldInstruction { public bool isDone { get; private set; } public float progress { get; internal set; } public bool allowSceneActivation { get; set; } = true; public int priority { get; set; } Action<AsyncOperation> then; public event Action<AsyncOperation> completed { add { if (isDone) value(this); else then += value; } remove => then -= value; } internal void Finish() { if (isDone) return; progress = 1; isDone = true; var t = then; then = null; try { t?.Invoke(this); } catch (Exception e) { Debug.LogException(e); } }
    public System.Runtime.CompilerServices.TaskAwaiter GetAwaiter() { var s = new TaskCompletionSource(); completed += _ => s.TrySetResult(); return ((Task)s.Task).GetAwaiter(); } }
public enum PictureFilter { Automatic, [InspectorName("Bilinear")] Bilinear, [InspectorName("Nearest-Neighbor")] Nearest, [InspectorName("Super Resolution")] SuperResolution }
[Serializable] public sealed class QualityLevel { public string name = "Medium"; [Tooltip("Lower draws fewer dots and is faster")] [Range(.3f, 1)] public float renderScale = 1; [Tooltip("How the picture of fewer dots is made as large as the screen. Automatic leaves it to the screen, which costs nothing but makes the interface coarser too. The others keep the interface sharp, and Super Resolution follows the edges")] public PictureFilter upscaling; [Tooltip("Smooths edges: 1, 2 or 4")] [Range(1, 4)] public int antiAliasing = 4; [Range(256, 4096)] public int shadowResolution = 2048; [Range(1, 4)] public int shadowCascades = 2; [Min(1)] public float shadowDistance = 60; [Tooltip("0 follows the screen")] [Range(0, 120)] public int frameRate; 
    [Tooltip("The most lamps drawn at once")]
    [Range(1f, 32f)]
    public int pixelLights = 32;

    public ShadowQuality shadows = ShadowQuality.All;

    [Tooltip("Keeps pictures sharp on floors seen from low")]
    public AnisotropicFiltering anisotropic = AnisotropicFiltering.Enable;

    [Tooltip("Uses pictures at half their size for each step")]
    [Range(0f, 3f)]
    public int textureLimit;

    [Tooltip("Above 1 keeps detailed models longer")]
    [Range(0.1f, 4f)]
    public float lodBias = 1f;

    [Tooltip("Leaves out the most detailed models")]
    [Range(0f, 7f)]
    public int maximumLOD;
}
public static partial class QualitySettings { /// How a picture drawn with fewer dots is made as large as the screen, and how sharp.
    public static Rendering.Universal.UpscalingFilterSelection upscaling; public static float sharpness = .92f; public static int shadowCascades = 2, shadowResolution = 2048, antiAliasing = 4; public static float shadowDistance = 60; public static float renderScale = 1; public static int vSyncCount { get; set; } = 1;
    static List<QualityLevel> Fresh() => [new() { name = "Low", renderScale = .7f, antiAliasing = 1, shadowResolution = 1024, shadowCascades = 1, shadowDistance = 30, frameRate = 30 }, new(), new() { name = "High", shadowCascades = 4, shadowResolution = 4096, shadowDistance = 120 }]; public static List<QualityLevel> levels = Fresh(); static int level = 1; public static string[] names => levels.Select(l => l.name).ToArray(); public static int GetQualityLevel() => level;
    public static void SetQualityLevel(int index, bool applyExpensiveChanges = true)
{
    level = Mathf.Clamp(index, 0, levels.Count - 1);
    QualityLevel qualityLevel = levels[level];
    renderScale = Mathf.Clamp(qualityLevel.renderScale, 0.25f, 1f); upscaling = (Rendering.Universal.UpscalingFilterSelection)(int)qualityLevel.upscaling;
    antiAliasing = ((qualityLevel.antiAliasing >= 4) ? 4 : ((qualityLevel.antiAliasing < 2) ? 1 : 2));
    int num = 256;
    while (num < qualityLevel.shadowResolution && num < 4096)
    {
        num *= 2;
    }
    shadowResolution = num;
    shadowCascades = Mathf.Clamp(qualityLevel.shadowCascades, 1, 4);
    shadowDistance = qualityLevel.shadowDistance;
    pixelLightCount = Math.Max(1, qualityLevel.pixelLights);
    shadows = qualityLevel.shadows;
    anisotropicFiltering = qualityLevel.anisotropic;
    globalTextureMipmapLimit = Math.Clamp(qualityLevel.textureLimit, 0, 3);
    lodBias = qualityLevel.lodBias;
    maximumLODLevel = qualityLevel.maximumLOD;
    if (!Application.isEditor)
    {
        Application.targetFrameRate = ((qualityLevel.frameRate > 0) ? qualityLevel.frameRate : (-1));
    }
} public static void IncreaseLevel(bool applyExpensiveChanges = false) => SetQualityLevel(level + 1); public static void DecreaseLevel(bool applyExpensiveChanges = false) => SetQualityLevel(level - 1);
    internal static void Load(JsonObject j) { levels = Fresh(); if (j?["levels"] is JsonArray a && a.Count > 0) levels = a.Select(x => Json.Read(x, new QualityLevel(), (_, _) => null)).ToList(); SetQualityLevel((int?)j?["level"] ?? 1); } public static JsonObject Save() => new() { ["level"] = level, ["levels"] = new JsonArray(levels.Select(l => (JsonNode)Json.Block(l, _ => null)).ToArray()) }; 
    public static float lodBias = 1f;

    public static int maximumLODLevel;

    public static int pixelLightCount = 32;

    public static int globalTextureMipmapLimit;

    public static AnisotropicFiltering anisotropicFiltering = AnisotropicFiltering.Enable;

    public static ShadowQuality shadows = ShadowQuality.All;

    public static int masterTextureLimit
    {
        get
        {
            return globalTextureMipmapLimit;
        }
        set
        {
            globalTextureMipmapLimit = value;
        }
    }

    public static ColorSpace activeColorSpace => ColorSpace.Linear;

    internal static float Aniso(int level)
    {
        return anisotropicFiltering switch
        {
            AnisotropicFiltering.Disable => 1, 
            AnisotropicFiltering.ForceEnable => Math.Max(level, 9), 
            _ => level, 
        };
    }
}
public enum GameTurn { AnyDirection, Portrait, Landscape, PortraitOnly, LandscapeOnly }
/// What a finished game is called and how it opens.
[Serializable] public sealed class GameSettings { public static GameSettings now = new();
    public string productName = "", companyName = "MyCompany", packageName = ""; public string version = "1.0"; [Min(1)] public int versionCode = 1; public Texture2D icon; [Tooltip("Shown around the icon by phones that cut icons to a shape")] public Color iconBackground = new(.13f, .15f, .18f); [Tooltip("The front of an icon with two layers. Phones cut its edges to their shape, so keep the picture in the middle two thirds")] public Texture2D iconFront; [Tooltip("The picture behind the front one")] public Texture2D iconBack;
    public GameTurn turning = GameTurn.AnyDirection; public bool fullScreen = true, keepScreenOn = true; [Tooltip("Uses the space beside the camera hole")] public bool useCutout = true;
    public Color splashColor = new(.08f, .09f, .11f); public Texture2D splashPicture; [Range(0, 5)] public float splashSeconds = .5f; public bool madeWith = true;
    [Range(26, 37)] public int minAndroid = 26; public bool internet = true, vibration = true, microphone, development; [Tooltip("Off leaves out files that nothing uses")] public bool everyFile; 
    [Tooltip("Shows messages of the game on the phone, also when it is closed")] public bool notifications; [ShowIf("notifications"), Tooltip("Shows them at the exact minute. The player has to allow it in the phone's settings, and Google Play asks why")] public bool exactNotifications; [ShowIf("notifications"), Tooltip("Waiting notifications still come after the phone was switched off and on")] public bool notificationsAfterRestart = true;
    public bool camera;

    public bool location;

    [Tooltip("Static values of scripts begin anew whenever the game is started in the editor, as they do on a phone. Off: they stay as the last play left them, and stopping is a little quicker"), InspectorName("Static values begin anew")] public bool freshStatics = true;

    [Tooltip("Words that code can test with #if, with ; between them")] public string scriptingDefineSymbols = "";

    [InspectorName("Volume profile")] public Rendering.VolumeProfile volumeProfile;

    [HideInInspector] public Rendering.Universal.UniversalRendererData renderer;

    [HideInInspector] public List<ScriptableObject> defaultPresets = new(); [HideInInspector] public List<VirtualAxis> axes = VirtualAxis.Usual(); [HideInInspector] public List<ScriptOrder> scriptOrder = new();
}
