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
public enum KeyCode { None = 0, Backspace = 8, Tab = 9, Return = 13, Escape = 27, Space = 32, Quote = 39, Comma = 44, Minus, Period, Slash, Alpha0 = 48, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9, Semicolon = 59, Equals = 61, LeftBracket = 91, Backslash, RightBracket, BackQuote = 96, A = 97, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z, Delete = 127, Keypad0 = 256, Keypad1, Keypad2, Keypad3, Keypad4, Keypad5, Keypad6, Keypad7, Keypad8, Keypad9, KeypadPeriod, KeypadDivide, KeypadMultiply, KeypadMinus, KeypadPlus, KeypadEnter, KeypadEquals, UpArrow = 273, DownArrow, RightArrow, LeftArrow, Insert, F1 = 282, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12, Home = 278, End, PageUp, PageDown, Pause = 19, Numlock = 300, CapsLock, ScrollLock, RightShift = 303, LeftShift, RightControl, LeftControl, RightAlt, LeftAlt, RightMeta, LeftMeta, Print = 316, Menu = 319, Mouse0 = 323, Mouse1, Mouse2, Mouse3, Mouse4, Mouse5, Mouse6, JoystickButton0 = 330, JoystickButton1, JoystickButton2, JoystickButton3, JoystickButton4, JoystickButton5, JoystickButton6, JoystickButton7, JoystickButton8, JoystickButton9, JoystickButton10, JoystickButton11, Clear = 12, F13 = 294, F14 = 295, F15 = 296, Exclaim = 33, DoubleQuote = 34, Hash = 35, Dollar = 36, Percent = 37, Ampersand = 38, LeftParen = 40, RightParen = 41, Asterisk = 42, Plus = 43, Colon = 58, Less = 60, Greater = 62, Question = 63, At = 64, Caret = 94, Underscore = 95, LeftCurlyBracket = 123, Pipe = 124, RightCurlyBracket = 125, Tilde = 126, LeftCommand = 310, LeftApple = 310, LeftWindows = 311, RightCommand = 309, RightApple = 309, RightWindows = 312, AltGr = 313, Help = 315, SysReq = 317, Break = 318, JoystickButton12 = 342, JoystickButton13 = 343, JoystickButton14 = 344, JoystickButton15 = 345, JoystickButton16 = 346, JoystickButton17 = 347, JoystickButton18 = 348, JoystickButton19 = 349, Joystick1Button0 = 350, Joystick1Button1 = 351, Joystick1Button2 = 352, Joystick1Button3 = 353, Joystick1Button4 = 354, Joystick1Button5 = 355, Joystick1Button6 = 356, Joystick1Button7 = 357, Joystick1Button8 = 358, Joystick1Button9 = 359, Joystick1Button10 = 360, Joystick1Button11 = 361, Joystick1Button12 = 362, Joystick1Button13 = 363, Joystick1Button14 = 364, Joystick1Button15 = 365, Joystick1Button16 = 366, Joystick1Button17 = 367, Joystick1Button18 = 368, Joystick1Button19 = 369, Joystick2Button0 = 370, Joystick2Button1 = 371, Joystick2Button2 = 372, Joystick2Button3 = 373, Joystick2Button4 = 374, Joystick2Button5 = 375, Joystick2Button6 = 376, Joystick2Button7 = 377, Joystick2Button8 = 378, Joystick2Button9 = 379, Joystick2Button10 = 380, Joystick2Button11 = 381, Joystick2Button12 = 382, Joystick2Button13 = 383, Joystick2Button14 = 384, Joystick2Button15 = 385, Joystick2Button16 = 386, Joystick2Button17 = 387, Joystick2Button18 = 388, Joystick2Button19 = 389, Joystick3Button0 = 390, Joystick3Button1 = 391, Joystick3Button2 = 392, Joystick3Button3 = 393, Joystick3Button4 = 394, Joystick3Button5 = 395, Joystick3Button6 = 396, Joystick3Button7 = 397, Joystick3Button8 = 398, Joystick3Button9 = 399, Joystick3Button10 = 400, Joystick3Button11 = 401, Joystick3Button12 = 402, Joystick3Button13 = 403, Joystick3Button14 = 404, Joystick3Button15 = 405, Joystick3Button16 = 406, Joystick3Button17 = 407, Joystick3Button18 = 408, Joystick3Button19 = 409, Joystick4Button0 = 410, Joystick4Button1 = 411, Joystick4Button2 = 412, Joystick4Button3 = 413, Joystick4Button4 = 414, Joystick4Button5 = 415, Joystick4Button6 = 416, Joystick4Button7 = 417, Joystick4Button8 = 418, Joystick4Button9 = 419, Joystick4Button10 = 420, Joystick4Button11 = 421, Joystick4Button12 = 422, Joystick4Button13 = 423, Joystick4Button14 = 424, Joystick4Button15 = 425, Joystick4Button16 = 426, Joystick4Button17 = 427, Joystick4Button18 = 428, Joystick4Button19 = 429, Joystick5Button0 = 430, Joystick5Button1 = 431, Joystick5Button2 = 432, Joystick5Button3 = 433, Joystick5Button4 = 434, Joystick5Button5 = 435, Joystick5Button6 = 436, Joystick5Button7 = 437, Joystick5Button8 = 438, Joystick5Button9 = 439, Joystick5Button10 = 440, Joystick5Button11 = 441, Joystick5Button12 = 442, Joystick5Button13 = 443, Joystick5Button14 = 444, Joystick5Button15 = 445, Joystick5Button16 = 446, Joystick5Button17 = 447, Joystick5Button18 = 448, Joystick5Button19 = 449, Joystick6Button0 = 450, Joystick6Button1 = 451, Joystick6Button2 = 452, Joystick6Button3 = 453, Joystick6Button4 = 454, Joystick6Button5 = 455, Joystick6Button6 = 456, Joystick6Button7 = 457, Joystick6Button8 = 458, Joystick6Button9 = 459, Joystick6Button10 = 460, Joystick6Button11 = 461, Joystick6Button12 = 462, Joystick6Button13 = 463, Joystick6Button14 = 464, Joystick6Button15 = 465, Joystick6Button16 = 466, Joystick6Button17 = 467, Joystick6Button18 = 468, Joystick6Button19 = 469, Joystick7Button0 = 470, Joystick7Button1 = 471, Joystick7Button2 = 472, Joystick7Button3 = 473, Joystick7Button4 = 474, Joystick7Button5 = 475, Joystick7Button6 = 476, Joystick7Button7 = 477, Joystick7Button8 = 478, Joystick7Button9 = 479, Joystick7Button10 = 480, Joystick7Button11 = 481, Joystick7Button12 = 482, Joystick7Button13 = 483, Joystick7Button14 = 484, Joystick7Button15 = 485, Joystick7Button16 = 486, Joystick7Button17 = 487, Joystick7Button18 = 488, Joystick7Button19 = 489, Joystick8Button0 = 490, Joystick8Button1 = 491, Joystick8Button2 = 492, Joystick8Button3 = 493, Joystick8Button4 = 494, Joystick8Button5 = 495, Joystick8Button6 = 496, Joystick8Button7 = 497, Joystick8Button8 = 498, Joystick8Button9 = 499, Joystick8Button10 = 500, Joystick8Button11 = 501, Joystick8Button12 = 502, Joystick8Button13 = 503, Joystick8Button14 = 504, Joystick8Button15 = 505, Joystick8Button16 = 506, Joystick8Button17 = 507, Joystick8Button18 = 508, Joystick8Button19 = 509 }
/// Positions are in game pixels, origin at the bottom left.
public static class Input {
    static readonly HashSet<KeyCode> held = new(), down = new(), up = new(); static readonly List<Touch> list = new(); static readonly Dictionary<string, float> smooth = new(), virt = new(); public static Vector3 mousePosition { get; private set; } public static Vector2 mouseScrollDelta { get; private set; } static Vector2 mouseDelta; public static bool multiTouchEnabled { get; set; } = true; static Vector3 accel = new(0, -1, 0); internal static Vector3 RawAccel => accel; public static Vector3 acceleration { get { Want(1, true); return accel; } set => accel = value; } public static Gyroscope gyro { get; } = new(); internal static Vector2 MouseDelta => mouseDelta; internal static bool fromMouse;
    /// Which sensors the running game reads: 1 acceleration, 2 turning, 4 gravity, 8 own movement, 16 attitude. The host turns them on when this changes.
    public static int sensors { get; private set; } public static event Action sensorsChanged; internal static void Want(int bit, bool on) { int n = on ? sensors | bit : sensors & ~bit; if (n == sensors || on && !Runtime.isPlaying) return; sensors = n; sensorsChanged?.Invoke(); }
    /// The connected game controllers. The host fills these.
    public static readonly List<InputSystem.PadState> pads = new(); public static InputSystem.PadState Pad(int id, string name = null) { var p = pads.Find(x => x.id == id); if (p == null) pads.Add(p = new() { id = id, name = name ?? "Gamepad" }); return p; } public static void PadGone(int id) => pads.RemoveAll(p => p.id == id); public static string[] GetJoystickNames() => pads.Select(p => p.name).ToArray(); static Vector2 PadMove() { Vector2 v = default; foreach (var p in pads) { if (p.left.magnitude > .19f) v += p.left; v += p.dpad; } return v; }
    public static int touchCount => list.Count; public static Touch GetTouch(int index) => list[index]; public static Touch[] touches => list.ToArray(); public static bool GetKey(KeyCode key) => held.Contains(key); public static bool GetKeyDown(KeyCode key) => down.Contains(key); public static bool GetKeyUp(KeyCode key) => up.Contains(key); public static bool GetMouseButton(int button) => GetKey(KeyCode.Mouse0 + button); public static bool GetMouseButtonDown(int button) => GetKeyDown(KeyCode.Mouse0 + button); public static bool GetMouseButtonUp(int button) => GetKeyUp(KeyCode.Mouse0 + button); public static bool anyKey => held.Count > 0; public static bool anyKeyDown => down.Count > 0;
    static readonly Dictionary<string, VirtualAxis[]> byName = new(); static List<VirtualAxis> readFrom; static int readCount; static VirtualAxis[] Axes(string n) { var l = GameSettings.now.axes; if (!ReferenceEquals(l, readFrom) || l.Count != readCount) { byName.Clear(); readFrom = l; readCount = l.Count; } if (byName.TryGetValue(n, out var r)) return r; return byName[n] = l.Where(a => a.name == n).ToArray(); } public static void Reread() => byName.Clear(); internal static void AxesChanged() { byName.Clear(); }
    static float Stick(VirtualAxis a) { float v = 0; for (int i = 0; i < pads.Count; i++) { if (a.controller > 0 && a.controller != i + 1) continue; var p = pads[i]; float x = a.axis switch { VirtualAxis.Direction.X => p.left.x, VirtualAxis.Direction.Y => p.left.y, VirtualAxis.Direction.WheelOr3rd => p.rightTrigger - p.leftTrigger, VirtualAxis.Direction.RightStickX => p.right.x, VirtualAxis.Direction.RightStickY => p.right.y, VirtualAxis.Direction.DPadX => p.dpad.x, VirtualAxis.Direction.DPadY => p.dpad.y, VirtualAxis.Direction.LeftTrigger => p.leftTrigger, VirtualAxis.Direction.RightTrigger => p.rightTrigger, _ => 0 }; if (MathF.Abs(x) > MathF.Abs(v)) v = x; } return MathF.Abs(v) < a.dead ? 0 : Mathf.Clamp(v * a.sensitivity, -1, 1); }
    static float Keys(VirtualAxis a) { bool K(KeyCode k) => k != 0 && held.Contains(k); return (K(a.positiveButton) || K(a.altPositiveButton) ? 1 : 0) - (K(a.negativeButton) || K(a.altNegativeButton) ? 1 : 0); }
    static float Best(float a, float b) => MathF.Abs(b) > MathF.Abs(a) ? b : a; static float Raw(string n) { float v = virt.GetValueOrDefault(n), k = 0; foreach (var a in Axes(n)) if (a.type != VirtualAxisType.MouseMovement) { float x = a.type == 0 ? Keys(a) : Stick(a); k = Best(k, a.invert ? -x : x); } return Mathf.Clamp(v + k, -1, 1); }
    static bool Mouse(string n, out float v) { v = 0; bool any = false; foreach (var a in Axes(n)) if (a.type == VirtualAxisType.MouseMovement) { any = true; float x = (a.axis == VirtualAxis.Direction.X ? mouseDelta.x : a.axis == VirtualAxis.Direction.Y ? mouseDelta.y : mouseScrollDelta.y) * a.sensitivity; v += a.invert ? -x : x; } return any; }
    static readonly HashSet<string> told = new(); static void Known(string n) { if (Axes(n).Length > 0 || virt.ContainsKey(n) || !told.Add(n)) return; Debug.LogError($"There is no input axis or button named '{n}'. Add it in Project settings, Input."); }
    public static float GetAxisRaw(string axisName) { Known(axisName); return Mouse(axisName, out var m) ? m + virt.GetValueOrDefault(axisName) : Raw(axisName); } public static float GetAxis(string axisName) { Known(axisName); if (Mouse(axisName, out var m)) return m + virt.GetValueOrDefault(axisName); return smooth.TryGetValue(axisName, out var v) ? v : smooth[axisName] = Raw(axisName); }
    /// The named axis moved one frame on: keys rise by their sensitivity and fall by their gravity.
    static float Eased(string n, float c, float dt) { float t = Raw(n); VirtualAxis k = null; foreach (var a in Axes(n)) if (a.type == 0) { k = a; break; } if (k == null) return t; if (t != 0 && k.snap && c != 0 && Mathf.Sign(t) != Mathf.Sign(c)) c = 0; return Mathf.MoveTowards(c, t, (t != 0 ? k.sensitivity : k.gravity) * dt); }
    static bool Any(string n, HashSet<KeyCode> of) { var l = Axes(n); if (l.Length == 0) return Enum.TryParse<KeyCode>(n, true, out var k) && of.Contains(k); foreach (var a in l) if (a.positiveButton != 0 && of.Contains(a.positiveButton) || a.altPositiveButton != 0 && of.Contains(a.altPositiveButton) || a.negativeButton != 0 && of.Contains(a.negativeButton) || a.altNegativeButton != 0 && of.Contains(a.altNegativeButton)) return true; return false; } public static bool GetButton(string buttonName) => Any(buttonName, held); public static bool GetButtonDown(string buttonName) => Any(buttonName, down); public static bool GetButtonUp(string buttonName) => Any(buttonName, up);
    /// On-screen sticks and tests feed an axis here.
    public static void SetVirtualAxis(string n, float v) => virt[n] = v; public static void FeedKey(KeyCode k, bool on) { if (on) { if (held.Add(k)) down.Add(k); } else if (held.Remove(k)) up.Add(k); }
    public static void FeedPointer(int id, Vector2 p, TouchPhase ph, bool touch, int button = 0) { fromMouse = !touch; if (id == 0 || !touch) { if (ph != TouchPhase.Began || !touch) mouseDelta += p - (Vector2)mousePosition; mousePosition = p; if (ph == TouchPhase.Began) FeedKey(KeyCode.Mouse0 + button, true); if (ph is TouchPhase.Ended or TouchPhase.Canceled) FeedKey(KeyCode.Mouse0 + button, false); } if (!touch) return; int i = list.FindIndex(t => t.fingerId == id); if (i < 0) { if (ph != TouchPhase.Began) return; list.Add(new Touch { fingerId = id, position = p, rawPosition = p, phase = ph, tapCount = 1 }); return; } var o = list[i]; o.deltaPosition += p - o.position; o.position = p; if (!(o.phase == TouchPhase.Began && ph == TouchPhase.Moved)) o.phase = ph; o.deltaTime = Time.unscaledDeltaTime; list[i] = o; } /// Letters typed since the last frame.
    public static string inputString { get; private set; } = ""; public static void FeedText(string s) => inputString += s; public static void FeedScroll(float y) => mouseScrollDelta += new Vector2(0, y);
    internal static void EndFrame() { inputString = ""; down.Clear(); up.Clear(); mouseDelta = default; mouseScrollDelta = default; list.RemoveAll(t => t.phase is TouchPhase.Ended or TouchPhase.Canceled); for (int i = 0; i < list.Count; i++) { var t = list[i]; t.phase = TouchPhase.Stationary; t.deltaPosition = default; list[i] = t; } foreach (var k in smooth.Keys.ToArray()) { smooth[k] = Eased(k, smooth[k], Time.unscaledDeltaTime); } } internal static void Clear() { held.Clear(); down.Clear(); up.Clear(); list.Clear(); smooth.Clear(); virt.Clear(); told.Clear(); AxesChanged(); if (sensors != 0) { sensors = 0; sensorsChanged?.Invoke(); } mouseDelta = mouseScrollDelta = default; }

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

    public static AccelerationEvent GetAccelerationEvent(int index)
    {
        return new AccelerationEvent
        {
            acceleration = acceleration,
            deltaTime = Time.deltaTime
        };
    }

    public static bool IsJoystickPreconfigured(string joystickName)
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

    public static bool SupportsTextureFormat(TextureFormat format)
    {
        return true;
    }

    public static bool SupportsRenderTextureFormat(RenderTextureFormat format)
    {
        if ((format == RenderTextureFormat.ARGBHalf || format == RenderTextureFormat.DefaultHDR || (uint)(format - 11) <= 4u) ? true : false)
        {
            return GL.HalfTargets;
        }
        return true;
    }
} public enum DeviceType { Unknown, Handheld, Console, Desktop }
public static class Handheld { /// Set by the host: shakes the phone for some milliseconds.
    public static Action<int> vibrate; public static void Vibrate() => vibrate?.Invoke(400); }
