using Android; using global::Android.App; using global::Android.Content; using global::Android.Content.PM; using global::Android.Hardware; using global::Android.OS; using global::Android.Runtime; using global::Android.Views; using Star3D.InputSystem; using Star3D.InputSystem.LowLevel; using System; using System.Collections.Generic; using Java.Interop; using Java.Lang;
namespace Star3D.Studio; using Math = System.Math;
using Axis = global::Android.Views.Axis; using Sensor = global::Android.Hardware.Sensor; using InputDevice = global::Android.Views.InputDevice;
/// Game controllers, motion sensors, shaking and the microphone question.
sealed class Hardware : Java.Lang.Object, ISensorEventListener {
    readonly Activity act; readonly SensorManager sm; int on; bool shown; Vector3 gravity = new(0, -1, 0); Action<bool> asked;
    public Hardware(Activity a) { act = a; sm = (SensorManager)a.GetSystemService(Context.SensorService); Input.sensorsChanged += Listen; Handheld.vibrate = ms => Shake(Motor(), ms, 1); Gamepad.rumble = (id, lo, hi) => { var d = InputDevice.GetDevice(id); if (d == null) return; var v = Build.VERSION.SdkInt >= BuildVersionCodes.S ? d.VibratorManager?.DefaultVibrator : d.Vibrator; float s = Math.Max(lo, hi); if (s <= .01f) v?.Cancel(); else Shake(v, 10000, s); }; Microphone.permission = Ask; }
    Vibrator Motor() => Build.VERSION.SdkInt >= BuildVersionCodes.S ? ((VibratorManager)act.GetSystemService(Context.VibratorManagerService))?.DefaultVibrator : (Vibrator)act.GetSystemService(Context.VibratorService);
    static void Shake(Vibrator v, int ms, float s) { if (v == null || !v.HasVibrator) return; try { v.Vibrate(VibrationEffect.CreateOneShot(ms, v.HasAmplitudeControl ? Math.Clamp((int)(s * 255), 1, 255) : VibrationEffect.DefaultAmplitude)); } catch (Java.Lang.Exception) { } }
    // --- sensors run only while a game reads them and the app is in front
    public void Front(bool yes) { shown = yes; Listen(); } private void Listen()
{
    int num = (shown ? Input.sensors : 0);
    if (num == on)
    {
        return;
    }
    sm.UnregisterListener(this);
    on = num;
    Add(1, SensorType.Accelerometer);
    Add(2, SensorType.Gyroscope);
    Add(4, SensorType.Gravity);
    Add(8, SensorType.LinearAcceleration);
    Add(16, SensorType.GameRotationVector);
    if ((on & 0x20) == 0)
    {
        return;
    }
    Add(32, SensorType.MagneticField);
    if ((on & 4) == 0)
    {
        global::Android.Hardware.Sensor defaultSensor = sm.GetDefaultSensor(SensorType.Gravity);
        if (defaultSensor != null)
        {
            sm.RegisterListener(this, defaultSensor, SensorDelay.Game);
        }
    }
    void Add(int bit, SensorType t)
    {
        if ((on & bit) != 0)
        {
            global::Android.Hardware.Sensor defaultSensor2 = sm.GetDefaultSensor(t);
            if (defaultSensor2 != null)
            {
                sm.RegisterListener(this, defaultSensor2, SensorDelay.Game);
            }
        }
    }
}
    public void OnAccuracyChanged(Sensor s, SensorStatus a) { } public void OnSensorChanged(SensorEvent e)
{
    IList<float> values = e.Values;
    float num = values[0];
    float num2 = values[1];
    float num3 = values[2];
    if (e.Sensor.Type == SensorType.GameRotationVector)
    {
        Input.gyro.attitude = new Quaternion(num, num2, num3, (values.Count > 3) ? values[3] : 0f);
        return;
    }
    (num, num2) = ((Build.VERSION.SdkInt >= BuildVersionCodes.R) ? act.Display : act.WindowManager.DefaultDisplay)?.Rotation switch
    {
        SurfaceOrientation.Rotation90 => (0f - num2, num), 
        SurfaceOrientation.Rotation180 => (0f - num, 0f - num2), 
        SurfaceOrientation.Rotation270 => (num2, 0f - num), 
        _ => (num, num2), 
    };
    switch (e.Sensor.Type)
    {
    case SensorType.Accelerometer:
        Input.acceleration = new Vector3(num * -0.10197162f, num2 * -0.10197162f, num3 * -0.10197162f);
        break;
    case SensorType.MagneticField:
    {
        Compass compass = Input.compass;
        compass.rawVector = new Vector3(num, num2, num3);
        compass.timestamp = (double)e.Timestamp / 1000000000.0;
        Compass compass2 = compass;
        compass2.headingAccuracy = e.Accuracy switch
        {
            SensorStatus.AccuracyHigh => 5, 
            SensorStatus.AccuracyMedium => 15, 
            SensorStatus.AccuracyLow => 30, 
            _ => -1, 
        };
        compass.magneticHeading = Head(num, num2, num3, gravity);
        if (Input.location.status == LocationServiceStatus.Running)
        {
            LocationInfo lastData = Input.location.lastData;
            if (float.IsNaN(declination))
            {
                declination = new GeomagneticField(lastData.latitude, lastData.longitude, lastData.altitude, JavaSystem.CurrentTimeMillis()).Declination;
            }
        }
        compass.trueHeading = (compass.magneticHeading + (float.IsNaN(declination) ? 0f : declination) + 360f) % 360f;
        break;
    }
    case SensorType.Gyroscope:
        Input.gyro.rotationRate = new Vector3(num, num2, num3);
        break;
    case SensorType.Gravity:
        Input.gyro.gravity = (gravity = new Vector3(num * -0.10197162f, num2 * -0.10197162f, num3 * -0.10197162f));
        break;
    case SensorType.LinearAcceleration:
        Input.gyro.userAcceleration = new Vector3(num * -0.10197162f, num2 * -0.10197162f, num3 * -0.10197162f);
        break;
    }
}
    // --- controllers
    static bool Pad(InputSourceType s) => (s & InputSourceType.Gamepad) == InputSourceType.Gamepad || (s & InputSourceType.Joystick) == InputSourceType.Joystick; internal static Func<bool> Listen_ = () => true; static bool Wanted => Listen_(); static PadState Of(InputDevice d) => Input.Pad(d?.Id ?? 0, d?.Name);
    public bool Key(KeyEvent e) { if (!Wanted || !Pad(e.Source)) return false; GamepadButton? b = e.KeyCode switch { Keycode.ButtonA => GamepadButton.South, Keycode.ButtonB => GamepadButton.East, Keycode.ButtonX => GamepadButton.West, Keycode.ButtonY => GamepadButton.North, Keycode.ButtonL1 => GamepadButton.LeftShoulder, Keycode.ButtonR1 => GamepadButton.RightShoulder, Keycode.ButtonSelect => GamepadButton.Select, Keycode.ButtonStart => GamepadButton.Start, Keycode.ButtonThumbl => GamepadButton.LeftStick, Keycode.ButtonThumbr => GamepadButton.RightStick, _ => null }; bool down = e.Action == KeyEventActions.Down; var p = Of(e.Device); if (b is { } k) { p.Press(k, down); return true; } float v = down ? 1 : 0; switch (e.KeyCode) { case Keycode.ButtonL2: p.leftTrigger = v; return true; case Keycode.ButtonR2: p.rightTrigger = v; return true; case Keycode.DpadUp: p.dpad.y = v; return true; case Keycode.DpadDown: p.dpad.y = -v; return true; case Keycode.DpadLeft: p.dpad.x = -v; return true; case Keycode.DpadRight: p.dpad.x = v; return true; } return false; }
    public bool Motion(MotionEvent e) { if (!Wanted || !Pad(e.Source) || e.Action != MotionEventActions.Move) return false; var p = Of(e.Device); float A(Axis a) => e.GetAxisValue(a); p.left = new(A(Axis.X), -A(Axis.Y)); p.right = new(A(Axis.Z), -A(Axis.Rz)); float hx = A(Axis.HatX), hy = A(Axis.HatY); p.dpad = new(hx, -hy); p.leftTrigger = Math.Max(A(Axis.Ltrigger), A(Axis.Brake)); p.rightTrigger = Math.Max(A(Axis.Rtrigger), A(Axis.Gas)); return true; }
    /// Forgets controllers that were unplugged or ran out of battery.
    public void Check() { foreach (var p in Input.pads.ToArray()) if (p.id != 0 && InputDevice.GetDevice(p.id) == null) Input.PadGone(p.id); }
    // --- microphone
    bool Ask() { if (act.CheckSelfPermission(Manifest.Permission.RecordAudio) == Permission.Granted) return true; act.RequestPermissions([Manifest.Permission.RecordAudio], 7301); return false; }

    private float declination = float.NaN;

    private static float Head(float x, float y, float z, Vector3 g)
    {
        Vector3 b = new Vector3(x, y, z);
        Vector3 normalized = Vector3.Cross(g, b).normalized;
        Vector3 normalized2 = Vector3.Cross(normalized, g).normalized;
        float num = MathF.Atan2(normalized.y, normalized2.y) * (180f / (float)System.Math.PI);
        if (!(num < 0f))
        {
            return num;
        }
        return num + 360f;
    }
}
