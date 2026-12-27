using System; using System.IO; using System.Runtime.InteropServices; using System.Collections.Generic; using System.Linq; using Star3D.InputSystem;
namespace Star3D;
public enum TouchPhase { Began, Moved, Stationary, Ended, Canceled }
public struct Touch { public int fingerId, tapCount; public Vector2 position, deltaPosition, rawPosition; public float deltaTime; public TouchPhase phase; 
    public float pressure;

    public float radius;

    public float radiusVariance;

    public float altitudeAngle;

    public float azimuthAngle;

    public TouchType type;

    public readonly float maximumPossiblePressure => 1f;
}
public enum KeyCode { None = 0, Backspace = 8, Tab = 9, Return = 13, Escape = 27, Space = 32, Quote = 39, Comma = 44, Minus, Period, Slash, Alpha0 = 48, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9, Semicolon = 59, Equals = 61, LeftBracket = 91, Backslash, RightBracket, BackQuote = 96, A = 97, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z, Delete = 127, Keypad0 = 256, Keypad1, Keypad2, Keypad3, Keypad4, Keypad5, Keypad6, Keypad7, Keypad8, Keypad9, KeypadPeriod, KeypadDivide, KeypadMultiply, KeypadMinus, KeypadPlus, KeypadEnter, KeypadEquals, UpArrow = 273, DownArrow, RightArrow, LeftArrow, Insert, F1 = 282, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12, Home = 278, End, PageUp, PageDown, Pause = 19, Numlock = 300, CapsLock, ScrollLock, RightShift = 303, LeftShift, RightControl, LeftControl, RightAlt, LeftAlt, RightMeta, LeftMeta, Print = 316, Menu = 319, Mouse0 = 323, Mouse1, Mouse2, Mouse3, Mouse4, Mouse5, Mouse6, JoystickButton0 = 330, JoystickButton1, JoystickButton2, JoystickButton3, JoystickButton4, JoystickButton5, JoystickButton6, JoystickButton7, JoystickButton8, JoystickButton9, JoystickButton10, JoystickButton11 }
/// Positions are in game pixels, origin at the bottom left.
public static class Input {
    static readonly HashSet<KeyCode> held = new(), down = new(), up = new(); static readonly List<Touch> list = new(); static readonly Dictionary<string, float> smooth = new(), virt = new(); public static Vector3 mousePosition { get; private set; } public static Vector2 mouseScrollDelta { get; private set; } static Vector2 mouseDelta; public static bool multiTouchEnabled { get; set; } = true; static Vector3 accel = new(0, -1, 0); internal static Vector3 RawAccel => accel; public static Vector3 acceleration { get { Want(1, true); return accel; } set => accel = value; } public static Gyroscope gyro { get; } = new(); internal static Vector2 MouseDelta => mouseDelta; internal static bool fromMouse;
    /// Which sensors the running game reads: 1 acceleration, 2 turning, 4 gravity, 8 own movement, 16 attitude. The host turns them on when this changes.
    public static int sensors { get; private set; } public static event Action sensorsChanged; internal static void Want(int bit, bool on) { int n = on ? sensors | bit : sensors & ~bit; if (n == sensors || on && !Runtime.isPlaying) return; sensors = n; sensorsChanged?.Invoke(); }
    /// The connected game controllers. The host fills these.
    public static readonly List<InputSystem.PadState> pads = new(); public static InputSystem.PadState Pad(int id, string name = null) { var p = pads.Find(x => x.id == id); if (p == null) pads.Add(p = new() { id = id, name = name ?? "Gamepad" }); return p; } public static void PadGone(int id) => pads.RemoveAll(p => p.id == id); public static string[] GetJoystickNames() => pads.Select(p => p.name).ToArray(); static Vector2 PadMove() { Vector2 v = default; foreach (var p in pads) { if (p.left.magnitude > .19f) v += p.left; v += p.dpad; } return v; }
    public static int touchCount => list.Count; public static Touch GetTouch(int i) => list[i]; public static Touch[] touches => list.ToArray(); public static bool GetKey(KeyCode k) => held.Contains(k); public static bool GetKeyDown(KeyCode k) => down.Contains(k); public static bool GetKeyUp(KeyCode k) => up.Contains(k); public static bool GetMouseButton(int b) => GetKey(KeyCode.Mouse0 + b); public static bool GetMouseButtonDown(int b) => GetKeyDown(KeyCode.Mouse0 + b); public static bool GetMouseButtonUp(int b) => GetKeyUp(KeyCode.Mouse0 + b); public static bool anyKey => held.Count > 0; public static bool anyKeyDown => down.Count > 0;
    static float Raw(string n) { float v = virt.GetValueOrDefault(n); int K(KeyCode a) => held.Contains(a) ? 1 : 0; var pm = pads.Count > 0 ? PadMove() : default; return Mathf.Clamp(v + (n == "Horizontal" ? pm.x : n == "Vertical" ? pm.y : 0) + n switch { "Horizontal" => Math.Max(K(KeyCode.D), K(KeyCode.RightArrow)) - Math.Max(K(KeyCode.A), K(KeyCode.LeftArrow)), "Vertical" => Math.Max(K(KeyCode.W), K(KeyCode.UpArrow)) - Math.Max(K(KeyCode.S), K(KeyCode.DownArrow)), _ => 0 }, -1, 1); }
    public static float GetAxisRaw(string n) => n switch { "Mouse X" => mouseDelta.x * .05f, "Mouse Y" => mouseDelta.y * .05f, "Mouse ScrollWheel" => mouseScrollDelta.y * .1f, _ => Raw(n) }; public static float GetAxis(string n) => n.StartsWith("Mouse") ? GetAxisRaw(n) : smooth.TryGetValue(n, out var v) ? v : smooth[n] = Raw(n);
    static KeyCode Paired(string n) => n switch { "Jump" or "Submit" => KeyCode.JoystickButton0, "Fire2" or "Cancel" => KeyCode.JoystickButton1, "Fire1" => KeyCode.JoystickButton2, "Fire3" => KeyCode.JoystickButton3, _ => 0 }; static KeyCode Named(string n) => n switch { "Jump" => KeyCode.Space, "Fire1" => KeyCode.Mouse0, "Fire2" => KeyCode.Mouse1, "Fire3" => KeyCode.Mouse2, "Submit" => KeyCode.Return, "Cancel" => KeyCode.Escape, _ => Enum.TryParse<KeyCode>(n, true, out var k) ? k : KeyCode.None }; public static bool GetButton(string n) => GetKey(Named(n)) || Paired(n) is var j && j != 0 && GetKey(j); public static bool GetButtonDown(string n) => GetKeyDown(Named(n)) || Paired(n) is var j && j != 0 && GetKeyDown(j); public static bool GetButtonUp(string n) => GetKeyUp(Named(n)) || Paired(n) is var j && j != 0 && GetKeyUp(j);
    /// On-screen sticks and tests feed an axis here.
    public static void SetVirtualAxis(string n, float v) => virt[n] = v; public static void FeedKey(KeyCode k, bool on) { if (on) { if (held.Add(k)) down.Add(k); } else if (held.Remove(k)) up.Add(k); }
    public static void FeedPointer(int id, Vector2 p, TouchPhase ph, bool touch, int button = 0) { fromMouse = !touch; if (id == 0 || !touch) { if (ph != TouchPhase.Began || !touch) mouseDelta += p - (Vector2)mousePosition; mousePosition = p; if (ph == TouchPhase.Began) FeedKey(KeyCode.Mouse0 + button, true); if (ph is TouchPhase.Ended or TouchPhase.Canceled) FeedKey(KeyCode.Mouse0 + button, false); } if (!touch) return; int i = list.FindIndex(t => t.fingerId == id); if (i < 0) { if (ph != TouchPhase.Began) return; list.Add(new Touch { fingerId = id, position = p, rawPosition = p, phase = ph, tapCount = 1 }); return; } var o = list[i]; o.deltaPosition += p - o.position; o.position = p; if (!(o.phase == TouchPhase.Began && ph == TouchPhase.Moved)) o.phase = ph; o.deltaTime = Time.unscaledDeltaTime; list[i] = o; } /// Letters typed since the last frame.
    public static string inputString { get; private set; } = ""; public static void FeedText(string s) => inputString += s; public static void FeedScroll(float y) => mouseScrollDelta += new Vector2(0, y);
    internal static void EndFrame() { inputString = ""; down.Clear(); up.Clear(); mouseDelta = default; mouseScrollDelta = default; list.RemoveAll(t => t.phase is TouchPhase.Ended or TouchPhase.Canceled); for (int i = 0; i < list.Count; i++) { var t = list[i]; t.phase = TouchPhase.Stationary; t.deltaPosition = default; list[i] = t; } foreach (var k in smooth.Keys.ToArray()) { float t = Raw(k), c = smooth[k]; if (t != 0 && Mathf.Sign(t) != Mathf.Sign(c)) c = 0; smooth[k] = Mathf.MoveTowards(c, t, 3 * Time.unscaledDeltaTime); } } internal static void Clear() { held.Clear(); down.Clear(); up.Clear(); list.Clear(); smooth.Clear(); virt.Clear(); if (sensors != 0) { sensors = 0; sensorsChanged?.Invoke(); } mouseDelta = mouseScrollDelta = default; }

    public static Compass compass { get; } = new Compass();

    public static LocationService location { get; } = new LocationService();

    public static int accelerationEventCount => 1;

    public static AccelerationEvent[] accelerationEvents => new AccelerationEvent[1] { GetAccelerationEvent(0) };

    public static bool backButtonLeavesApp { get; set; }

    public static bool compensateSensors { get; set; } = true;

    public static bool simulateMouseWithTouches { get; set; } = true;

    public static string compositionString => "";

    public static Vector2 compositionCursorPos { get; set; }

    public static IMECompositionMode imeCompositionMode { get; set; }

    public static bool isGyroAvailable => SystemInfo.supportsGyroscope;

    public static bool mousePresent => !OperatingSystem.IsAndroid();

    public static bool touchSupported => OperatingSystem.IsAndroid();

    public static bool touchPressureSupported => OperatingSystem.IsAndroid();

    public static bool stylusTouchSupported => OperatingSystem.IsAndroid();

    public static Vector3 mousePositionDelta => mouseDelta;

    public static DeviceOrientation deviceOrientation
    {
        get
        {
            Vector3 vector = acceleration;
            float num = MathF.Abs(vector.x);
            float num2 = MathF.Abs(vector.y);
            float num3 = MathF.Abs(vector.z);
            if (num3 > num && num3 > num2)
            {
                if (!(vector.z < 0f))
                {
                    return DeviceOrientation.FaceDown;
                }
                return DeviceOrientation.FaceUp;
            }
            if (Screen.width > Screen.height)
            {
                if (!(num2 >= num))
                {
                    if (!(vector.x < 0f))
                    {
                        return DeviceOrientation.Portrait;
                    }
                    return DeviceOrientation.PortraitUpsideDown;
                }
                if (!(vector.y < 0f))
                {
                    return DeviceOrientation.LandscapeRight;
                }
                return DeviceOrientation.LandscapeLeft;
            }
            if (!(num2 >= num))
            {
                if (!(vector.x < 0f))
                {
                    return DeviceOrientation.LandscapeRight;
                }
                return DeviceOrientation.LandscapeLeft;
            }
            if (!(vector.y < 0f))
            {
                return DeviceOrientation.PortraitUpsideDown;
            }
            return DeviceOrientation.Portrait;
        }
    }

    public static AccelerationEvent GetAccelerationEvent(int i)
    {
        return new AccelerationEvent
        {
            acceleration = acceleration,
            deltaTime = Time.deltaTime
        };
    }

    public static bool IsJoystickPreconfigured(string n)
    {
        return true;
    }

    public static void ResetInputAxes()
    {
        held.Clear();
        down.Clear();
        up.Clear();
        smooth.Clear();
        virt.Clear();
        mouseDelta = default;
    }
}
/// Turning and gravity from the phone's sensors, in the axes of the screen.
public sealed class Gyroscope { bool on; public bool enabled { get => on; set { on = value; Input.Want(2 | 4 | 8 | 16, value); } } public Quaternion attitude { get; set; } = Quaternion.identity; public Vector3 rotationRate { get; set; } public Vector3 rotationRateUnbiased => rotationRate; public Vector3 gravity { get; set; } = new(0, -1, 0); public Vector3 userAcceleration { get; set; } public float updateInterval { get; set; } = 1 / 60f; }
public static partial class SystemInfo { public static bool supportsAccelerometer => OperatingSystem.IsAndroid(); public static bool supportsGyroscope => OperatingSystem.IsAndroid(); public static bool supportsVibration => OperatingSystem.IsAndroid(); public static string deviceModel { get; set; } = "PC"; public static string operatingSystem => Environment.OSVersion.ToString(); public static int processorCount => Environment.ProcessorCount; public static string graphicsDeviceName => GL.renderer; public static DeviceType deviceType => OperatingSystem.IsAndroid() ? DeviceType.Handheld : DeviceType.Desktop; public static int maxTextureSize => 4096; 
    public static Func<(float level, BatteryStatus status)> battery;

    public static bool supportsComputeShaders => GL.CanCompute;

    public static bool supportsInstancing => true;

    public static int systemMemorySize => (int)(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes >> 20);

    public static string graphicsDeviceVersion => GL.version;

    public static string deviceUniqueIdentifier => Application.identifier + "-" + deviceModel;

    public static float batteryLevel => battery?.Invoke().level ?? (-1f);

    public static BatteryStatus batteryStatus => battery?.Invoke().status ?? BatteryStatus.Unknown;

    public static string deviceName { get; set; } = Environment.MachineName;

    public static string graphicsDeviceVendor => GL.vendor;

    public static string graphicsDeviceType => "OpenGLES3";

    public static int graphicsShaderLevel
    {
        get
        {
            if (!GL.CanCompute)
            {
                return 35;
            }
            return 45;
        }
    }

    public static OperatingSystemFamily operatingSystemFamily
    {
        get
        {
            if (!OperatingSystem.IsWindows())
            {
                if (!OperatingSystem.IsMacOS())
                {
                    if (!OperatingSystem.IsAndroid())
                    {
                        return OperatingSystemFamily.Linux;
                    }
                    return OperatingSystemFamily.Other;
                }
                return OperatingSystemFamily.MacOSX;
            }
            return OperatingSystemFamily.Windows;
        }
    }

    public static string processorType => RuntimeInformation.ProcessArchitecture.ToString();

    public static int processorFrequency
    {
        get
        {
            try
            {
                return int.Parse(File.ReadAllText("/sys/devices/system/cpu/cpu0/cpufreq/cpuinfo_max_freq").Trim()) / 1000;
            }
            catch
            {
                return 0;
            }
        }
    }

    public static bool supportsShadows => true;

    public static bool supportsLocationService => OperatingSystem.IsAndroid();

    public static bool supportsAudio => true;

    public static int supportedRenderTargetCount => 4;

    public static bool SupportsTextureFormat(TextureFormat f)
    {
        return true;
    }

    public static bool SupportsRenderTextureFormat(RenderTextureFormat f)
    {
        if ((f == RenderTextureFormat.ARGBHalf || f == RenderTextureFormat.DefaultHDR || (uint)(f - 11) <= 4u) ? true : false)
        {
            return GL.HalfTargets;
        }
        return true;
    }
} public enum DeviceType { Unknown, Handheld, Console, Desktop }
public static class Handheld { /// Set by the host: shakes the phone for some milliseconds.
    public static Action<int> vibrate; public static void Vibrate() => vibrate?.Invoke(400); }
