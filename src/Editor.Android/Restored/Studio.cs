using global::Android.App;
using global::Android.Content;
using global::Android.Content.PM;
using global::Android.Graphics;
using global::Android.Hardware.Camera2;
using global::Android.Hardware.Camera2.Params;
using global::Android.Locations;
using global::Android.Media;
using global::Android.OS;
using global::Android.Runtime;
using global::Android.Util;
using global::Android.Views;
using Java.Interop;
using Java.Lang;
using Java.Lang.Reflect;
using Java.Nio;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Star3D.Studio; using Array = System.Array;

internal sealed class Senses : Java.Lang.Object, ILocationListener, IJavaObject, IDisposable, IJavaPeerable
{
    private sealed class Eye : CameraDevice.StateCallback, ImageReader.IOnImageAvailableListener, IJavaObject, IDisposable, IJavaPeerable
    {
        private sealed class Ready(Action<CameraCaptureSession> go) : CameraCaptureSession.StateCallback
        {
            public override void OnConfigured(CameraCaptureSession s)
            {
                go(s);
            }

            public override void OnConfigureFailed(CameraCaptureSession s)
            {
                Debug.LogWarning("The camera could not start");
            }
        }

        private readonly HandlerThread th;

        private readonly Handler h;

        private readonly ImageReader rd;

        private CameraDevice dev;

        private CameraCaptureSession ses;

        private readonly WebCamTexture.Frame got;

        private readonly int turned;

        private readonly bool front;

        private bool over;

        private readonly float fps;

        private byte[] by;

        private byte[] bu;

        private byte[] bv;

        public Eye(Activity a, string name, int w, int hh, float f, WebCamTexture.Frame g)
        {
            got = g;
            fps = f;
            CameraManager cameraManager = (CameraManager)a.GetSystemService("camera");
            string cameraId = cameraManager.GetCameraIdList().FirstOrDefault((string i) => "Camera " + i == name) ?? cameraManager.GetCameraIdList()[0];
            CameraCharacteristics cameraCharacteristics = cameraManager.GetCameraCharacteristics(cameraId);
            front = ((Integer)cameraCharacteristics.Get(CameraCharacteristics.LensFacing)).IntValue() == 0;
            int num = ((Integer)cameraCharacteristics.Get(CameraCharacteristics.SensorOrientation)).IntValue();
            int num2 = (((Build.VERSION.SdkInt >= BuildVersionCodes.R) ? a.Display : a.WindowManager.DefaultDisplay)?.Rotation ?? SurfaceOrientation.Rotation0) switch
            {
                SurfaceOrientation.Rotation90 => 90, 
                SurfaceOrientation.Rotation180 => 180, 
                SurfaceOrientation.Rotation270 => 270, 
                _ => 0, 
            };
            turned = (front ? ((360 - (num + num2) % 360) % 360) : ((num - num2 + 360) % 360));
            Size size = Sizes(cameraCharacteristics).MinBy((Size s) => System.Math.Abs(s.Width - w) + System.Math.Abs(s.Height - hh));
            th = new HandlerThread("eye");
            th.Start();
            h = new Handler(th.Looper);
            rd = ImageReader.NewInstance(size.Width, size.Height, ImageFormatType.Yuv420888, 2);
            rd.SetOnImageAvailableListener(this, h);
            cameraManager.OpenCamera(cameraId, this, h);
        }

        public override void OnOpened(CameraDevice d)
        {
            dev = d;
            if (over)
            {
                d.Close();
                return;
            }
            CaptureRequest.Builder b = d.CreateCaptureRequest(CameraTemplate.Preview);
            b.AddTarget(rd.Surface);
            b.Set(CaptureRequest.ControlAfMode, 3);
            int num = 1;
            List<Surface> list = new List<Surface>(num);
            CollectionsMarshal.SetCount(list, num);
            CollectionsMarshal.AsSpan(list)[0] = rd.Surface;
            d.CreateCaptureSession(list, new Ready((CameraCaptureSession s) =>
            {
                if (!over)
                {
                    ses = s;
                    s.SetRepeatingRequest(b.Build(), null, h);
                }
            }), h);
        }

        public override void OnDisconnected(CameraDevice d)
        {
            d.Close();
        }

        public override void OnError(CameraDevice d, CameraError e)
        {
            d.Close();
            Debug.LogWarning("The camera stopped: " + e);
        }

        public void OnImageAvailable(ImageReader r)
        {
            using (Image image = r.AcquireLatestImage())
            {
                if (image == null)
                {
                    return;
                }
                if (over)
                {
                    image.Close();
                    return;
                }
                int w = image.Width;
                int hh = image.Height;
                Image.Plane[] planes = image.GetPlanes();
                byte[] y = Get(planes[0], ref by);
                byte[] u = Get(planes[1], ref bu);
                byte[] v = Get(planes[2], ref bv);
                int ys = planes[0].RowStride;
                int us = planes[1].RowStride;
                int up = planes[1].PixelStride;
                int vs = planes[2].RowStride;
                int vp = planes[2].PixelStride;
                image.Close();
                byte[] o = new byte[w * hh * 4];
                Parallel.For(0, hh, (int j) =>
                {
                    int num = (hh - 1 - j) * w * 4;
                    int num2 = 0;
                    while (num2 < w)
                    {
                        byte b = y[j * ys + num2];
                        int num3 = u[(j >> 1) * us + (num2 >> 1) * up] - 128;
                        int num4 = v[(j >> 1) * vs + (num2 >> 1) * vp] - 128;
                        int value = b + (359 * num4 >> 8);
                        int value2 = b - (88 * num3 + 183 * num4 >> 8);
                        int value3 = b + (454 * num3 >> 8);
                        o[num] = (byte)System.Math.Clamp(value, 0, 255);
                        o[num + 1] = (byte)System.Math.Clamp(value2, 0, 255);
                        o[num + 2] = (byte)System.Math.Clamp(value3, 0, 255);
                        o[num + 3] = byte.MaxValue;
                        num2++;
                        num += 4;
                    }
                });
                got(o, w, hh, turned, front);
            }
            static byte[] Get(Image.Plane q, ref byte[] keep)
            {
                ByteBuffer? buffer = q.Buffer;
                int num = buffer.Remaining();
                if (keep == null || keep.Length < num)
                {
                    keep = new byte[num];
                }
                Marshal.Copy(buffer.GetDirectBufferAddress(), keep, 0, num);
                return keep;
            }
        }

        protected override void Dispose(bool all)
        {
            if (!over)
            {
                over = true;
                try
                {
                    ses?.Close();
                    dev?.Close();
                    rd?.Close();
                }
                catch (Java.Lang.Exception)
                {
                }
                th?.QuitSafely();
            }
            base.Dispose(all);
        }

        void IJavaPeerable.UnregisterFromRuntime()
        {
            UnregisterFromRuntime();
        }
    }

    private readonly Activity act;

    private LocationManager lm;

    private readonly Dictionary<int, Action<bool>> asked = new Dictionary<int, Action<bool>>();

    private int code = 7400;

    private static (float, BatteryStatus) level = (-1f, BatteryStatus.Unknown);

    private static long levelAt = -100000L;

    public Senses(Activity a, Func<(float x, float y, int w, int h)> scale)
    {
        Senses senses = this;
        act = a;
        AndroidJavaObject.bridge = new JavaCalls(a);
        Host.allowed = (string p) => a.CheckSelfPermission(p) == Permission.Granted;
        Host.ask = Ask; Host.explain = p => a.ShouldShowRequestPermissionRationale(p); Host.steady = on => a.RunOnUiThread(() => { if (a.GetSystemService(Context.PowerService) is PowerManager { IsSustainedPerformanceModeSupported: true }) a.Window.SetSustainedPerformanceMode(on); });
        LocationService.start = Begin;
        LocationService.stop = End;
        Host.brightness = (float v) =>
        {
            a.RunOnUiThread(() =>
            {
                WindowManagerLayoutParams attributes = a.Window.Attributes;
                attributes.ScreenBrightness = System.Math.Max(0.01f, v);
                a.Window.Attributes = attributes;
            });
        };
        Host.cutouts = () => senses.Cutouts(scale());
        SystemInfo.battery = Battery;
        WebCamTexture.list = List;
        WebCamTexture.open = (string n, int w, int h, float f, WebCamTexture.Frame got) => new Eye(a, n, w, h, f, got);
        Host.turns = (bool p, bool u, bool l, bool r) =>
        {
            a.RunOnUiThread(() =>
            {
                Activity activity = a;
                bool num = p | u;
                bool flag = l | r;
                global::Android.Content.PM.ScreenOrientation requestedOrientation = (num ? ((!flag) ? ((p & u) ? global::Android.Content.PM.ScreenOrientation.UserPortrait : (p ? global::Android.Content.PM.ScreenOrientation.Portrait : global::Android.Content.PM.ScreenOrientation.ReversePortrait)) : global::Android.Content.PM.ScreenOrientation.FullUser) : ((!flag) ? global::Android.Content.PM.ScreenOrientation.FullUser : ((l & r) ? global::Android.Content.PM.ScreenOrientation.UserLandscape : ((!l) ? global::Android.Content.PM.ScreenOrientation.ReverseLandscape : global::Android.Content.PM.ScreenOrientation.Landscape))));
                activity.RequestedOrientation = requestedOrientation;
            });
        };
    }

    private void Ask(string p, Action<bool> then)
    {
        act.RunOnUiThread(() =>
        {
            if (act.CheckSelfPermission(p) == Permission.Granted)
            {
                then(obj: true);
            }
            else
            {
                IList<string>? requestedPermissions = (OperatingSystem.IsAndroidVersionAtLeast(33) ? act.PackageManager.GetPackageInfo(act.PackageName, PackageManager.PackageInfoFlags.Of(4096L)) : act.PackageManager.GetPackageInfo(act.PackageName, PackageInfoFlags.Permissions)).RequestedPermissions;
                if (requestedPermissions == null || !requestedPermissions.Contains(p))
                {
                    Debug.LogWarning("'" + p + "' is not in the app's list of permissions. Turn it on in the publish settings.");
                    then(obj: false);
                }
                else
                {
                    asked[++code] = then;
                    act.RequestPermissions(new string[1] { p }, code);
                }
            }
        });
    }

    public void Answer(int c, Permission[] r)
    {
        if (asked.Remove(c, out var value))
        {
            value(r.Length != 0 && r[0] == Permission.Granted);
        }
    }

    private void Begin(float accuracy, float distance)
    {
        act.RunOnUiThread(() =>
        {
            try
            {
                if (lm == null)
                {
                    lm = (LocationManager)act.GetSystemService("location");
                }
                bool flag = false;
                string[] array = new string[2] { "gps", "network" };
                foreach (string provider in array)
                {
                    if (lm.IsProviderEnabled(provider))
                    {
                        lm.RequestLocationUpdates(provider, 1000L, distance, this, Looper.MainLooper);
                        flag = true;
                        Location lastKnownLocation = lm.GetLastKnownLocation(provider);
                        if (lastKnownLocation != null)
                        {
                            OnLocationChanged(lastKnownLocation);
                        }
                    }
                }
                if (!flag)
                {
                    Input.location.status = LocationServiceStatus.Failed;
                }
            }
            catch (Java.Lang.Exception ex)
            {
                Debug.LogWarning(ex.Message);
                Input.location.status = LocationServiceStatus.Failed;
            }
        });
    }

    private void End()
    {
        act.RunOnUiThread(() =>
        {
            lm?.RemoveUpdates(this);
        });
    }

    public void OnLocationChanged(Location l)
    {
        Input.location.lastData = new LocationInfo
        {
            latitude = (float)l.Latitude,
            longitude = (float)l.Longitude,
            altitude = (float)l.Altitude,
            horizontalAccuracy = l.Accuracy,
            verticalAccuracy = (l.HasVerticalAccuracy ? l.VerticalAccuracyMeters : (-1f)),
            timestamp = (double)l.Time / 1000.0
        };
        Input.location.status = LocationServiceStatus.Running;
    }

    public void OnProviderDisabled(string p)
    {
    }

    public void OnProviderEnabled(string p)
    {
    }

    public void OnStatusChanged(string p, Availability s, Bundle b)
    {
    }

    private (float, BatteryStatus) Battery()
    {
        if (SystemClock.ElapsedRealtime() - levelAt < 10000)
        {
            return level;
        }
        levelAt = SystemClock.ElapsedRealtime();
        Intent intent = act.RegisterReceiver(null, new IntentFilter("android.intent.action.BATTERY_CHANGED"));
        if (intent == null)
        {
            return level;
        }
        int intExtra = intent.GetIntExtra("status", 1);
        float item = (float)intent.GetIntExtra("level", -1) / (float)System.Math.Max(1, intent.GetIntExtra("scale", 100));
        return level = (item, intExtra switch
        {
            2 => BatteryStatus.Charging, 
            3 => BatteryStatus.Discharging, 
            4 => BatteryStatus.NotCharging, 
            5 => BatteryStatus.Full, 
            _ => BatteryStatus.Unknown, 
        });
    }

    private Rect[] Cutouts((float x, float y, int w, int h) k)
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(28))
        {
            DisplayCutout displayCutout = act.Window?.DecorView?.RootWindowInsets?.DisplayCutout;
            if (displayCutout != null)
            {
                return displayCutout.BoundingRects.Select((global::Android.Graphics.Rect r) => new Rect((float)r.Left * k.x, (float)(k.h - r.Bottom) * k.y, (float)r.Width() * k.x, (float)r.Height() * k.y)).ToArray();
            }
        }
        return Array.Empty<Rect>();
    }

    private WebCamDevice[] List()
    {
        CameraManager m = (CameraManager)act.GetSystemService("camera");
        return m.GetCameraIdList().Select((string id) =>
        {
            CameraCharacteristics cameraCharacteristics = m.GetCameraCharacteristics(id);
            return new WebCamDevice
            {
                name = "Camera " + id,
                isFrontFacing = (((Integer)cameraCharacteristics.Get(CameraCharacteristics.LensFacing)).IntValue() == 0),
                availableResolutions = (from z in Sizes(cameraCharacteristics)
                    select new Resolution
                    {
                        width = z.Width,
                        height = z.Height
                    }).ToArray()
            };
        }).ToArray();
    }

    private static Size[] Sizes(CameraCharacteristics c)
    {
        return ((StreamConfigurationMap)c.Get(CameraCharacteristics.ScalerStreamConfigurationMap)).GetOutputSizes(35);
    }

    void IJavaPeerable.UnregisterFromRuntime()
    {
        UnregisterFromRuntime();
    }
}

internal sealed class JavaCalls(Activity act) : IJava
{
    private sealed class Ear(Func<string, object[], object> on) : Java.Lang.Object, IInvocationHandler, IJavaObject, IDisposable, IJavaPeerable
    {
        private static object Plain(Java.Lang.Object o)
        {
            return o?.Class.Name switch
            {
                null => null, 
                "java.lang.String" => o.ToString(), 
                "java.lang.Integer" => Open(o, typeof(int)), 
                "java.lang.Long" => Open(o, typeof(long)), 
                "java.lang.Float" => Open(o, typeof(float)), 
                "java.lang.Double" => Open(o, typeof(double)), 
                "java.lang.Boolean" => Open(o, typeof(bool)), 
                "java.lang.Short" => Open(o, typeof(short)), 
                "java.lang.Byte" => Open(o, typeof(sbyte)), 
                "java.lang.Character" => Open(o, typeof(char)), 
                _ => o, 
            };
        }

        public Java.Lang.Object Invoke(Java.Lang.Object proxy, Method m, Java.Lang.Object[] a)
        {
            try
            {
                object[] array = a?.Select(Plain).ToArray() ?? System.Array.Empty<object>();
                object v = ((m.Name == "equals" && array.Length == 1) ? ((object)(proxy == array[0] || proxy.Handle == (array[0] as Java.Lang.Object)?.Handle)) : on(m.Name, array));
                Class returnType = m.ReturnType;
                if (returnType.Name == "void")
                {
                    return null;
                }
                if (Fit(returnType, v, out var o) >= 0)
                {
                    return o;
                }
                return returnType.Name switch
                {
                    "boolean" => (Java.Lang.Object)Java.Lang.Boolean.ValueOf(b: false), 
                    "int" => Integer.ValueOf(0), 
                    "long" => Long.ValueOf(0L), 
                    "float" => Float.ValueOf(0f), 
                    "double" => Java.Lang.Double.ValueOf(0.0), 
                    _ => null, 
                };
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                return null;
            }
        }

        void IJavaPeerable.UnregisterFromRuntime()
        {
            UnregisterFromRuntime();
        }
    }

    private const string Unity = "com.unity3d.player.UnityPlayer";

    private static Class Find(string n)
    {
        try
        {
            return Class.ForName(n, initialize: true, global::Android.App.Application.Context.ClassLoader);
        }
        catch (ClassNotFoundException inner)
        {
            throw new AndroidJavaException("There is no Java class '" + n + "'", inner);
        }
    }

    private static Class Of(object on, string cls)
    {
        if (!(on is Java.Lang.Object obj))
        {
            return Find(cls);
        }
        return obj.Class;
    }

    private static int Fit(Class p, object v, out Java.Lang.Object o)
    {
        o = null;
        string name = p.Name;
        if (v == null)
        {
            if (!p.IsPrimitive)
            {
                return 1;
            }
            return -1;
        }
        if (v is System.Enum value)
        {
            v = Convert.ToInt32(value);
        }
        switch (name)
        {
        case "java.lang.Integer":
        case "int":
            if ((v is int || v is short || v is byte || v is sbyte) ? true : false)
            {
                o = Integer.ValueOf(Convert.ToInt32(v));
                if (!(v is int))
                {
                    return 3;
                }
                return 5;
            }
            return -1;
        case "long":
        case "java.lang.Long":
            if ((v is long || v is int || v is uint || v is short) ? true : false)
            {
                o = Long.ValueOf(Convert.ToInt64(v));
                if (!(v is long))
                {
                    return 2;
                }
                return 5;
            }
            return -1;
        case "float":
        case "java.lang.Float":
            if (v is float || v is int)
            {
                o = Float.ValueOf(Convert.ToSingle(v));
                if (!(v is float))
                {
                    return 1;
                }
                return 5;
            }
            return -1;
        case "double":
        case "java.lang.Double":
            if (v is double || v is float || v is int)
            {
                o = Java.Lang.Double.ValueOf(Convert.ToDouble(v));
                if (!(v is double))
                {
                    return 2;
                }
                return 5;
            }
            return -1;
        case "java.lang.Boolean":
        case "boolean":
            if (v is bool b)
            {
                o = Java.Lang.Boolean.ValueOf(b);
                return 5;
            }
            return -1;
        case "byte":
        case "java.lang.Byte":
            if (v is sbyte || v is byte)
            {
                o = Java.Lang.Byte.ValueOf((sbyte)Convert.ToInt32(v));
                return 5;
            }
            return -1;
        case "short":
        case "java.lang.Short":
            if (v is short s)
            {
                o = Short.ValueOf(s);
                return 5;
            }
            return -1;
        case "char":
        case "java.lang.Character":
            if (v is char c)
            {
                o = Character.ValueOf(c);
                return 5;
            }
            return -1;
        default:
            if (p.IsArray && v is System.Array array)
            {
                Class componentType = p.ComponentType;
                Java.Lang.Object obj = Java.Lang.Reflect.Array.NewInstance(componentType, array.Length);
                for (int i = 0; i < array.Length; i++)
                {
                    if (Fit(componentType, array.GetValue(i), out var o2) < 0)
                    {
                        return -1;
                    }
                    if (o2 != null || !componentType.IsPrimitive)
                    {
                        Java.Lang.Reflect.Array.Set(obj, i, o2);
                    }
                }
                o = obj;
                return 4;
            }
            o = Box(v);
            if (o == null || !p.IsInstance(o))
            {
                return -1;
            }
            if (!(name == o.Class.Name))
            {
                if (!(name == "java.lang.Object"))
                {
                    return 3;
                }
                return 1;
            }
            return 5;
        }
    }

    private static Java.Lang.Object Box(object v)
    {
        if (v != null)
        {
            if (!(v is Java.Lang.Object result))
            {
                if (!(v is string toCopy))
                {
                    if (!(v is int i))
                    {
                        if (!(v is long l))
                        {
                            if (!(v is float f))
                            {
                                if (!(v is double d))
                                {
                                    if (!(v is bool b))
                                    {
                                        if (!(v is char c))
                                        {
                                            if (!(v is short s))
                                            {
                                                if (!(v is sbyte b2))
                                                {
                                                    if (v is byte b3)
                                                    {
                                                        return Java.Lang.Byte.ValueOf((sbyte)b3);
                                                    }
                                                    return null;
                                                }
                                                return Java.Lang.Byte.ValueOf(b2);
                                            }
                                            return Short.ValueOf(s);
                                        }
                                        return Character.ValueOf(c);
                                    }
                                    return Java.Lang.Boolean.ValueOf(b);
                                }
                                return Java.Lang.Double.ValueOf(d);
                            }
                            return Float.ValueOf(f);
                        }
                        return Long.ValueOf(l);
                    }
                    return Integer.ValueOf(i);
                }
                return new Java.Lang.String(toCopy);
            }
            return result;
        }
        return null;
    }

    private static object Open(Java.Lang.Object r, Type want)
    {
        if (r == null || want == typeof(void))
        {
            return null;
        }
        if (want == typeof(string))
        {
            return r.ToString();
        }
        if (want.IsArray)
        {
            int length = Java.Lang.Reflect.Array.GetLength(r);
            Type elementType = want.GetElementType();
            System.Array array = System.Array.CreateInstance(elementType, length);
            for (int i = 0; i < length; i++)
            {
                object obj = Open(Java.Lang.Reflect.Array.Get(r, i), elementType);
                array.SetValue((elementType == typeof(AndroidJavaObject)) ? AndroidJavaObject.Wrap(obj) : obj, i);
            }
            return array;
        }
        Type type = Nullable.GetUnderlyingType(want) ?? want;
        if (type == typeof(AndroidJavaObject) || type == typeof(object))
        {
            return r;
        }
        string name = r.Class.Name;
        if (!(name == "java.lang.Boolean"))
        {
            if (name == "java.lang.Character")
            {
                return Cast<Character>(r).CharValue();
            }
            if (Class.FromType(typeof(Number)).IsInstance(r))
            {
                Number number = Cast<Number>(r);
                if (!(type == typeof(int)))
                {
                    if (!(type == typeof(long)))
                    {
                        if (!(type == typeof(float)))
                        {
                            if (!(type == typeof(double)))
                            {
                                if (!(type == typeof(short)))
                                {
                                    if (!(type == typeof(sbyte)))
                                    {
                                        if (!(type == typeof(byte)))
                                        {
                                            if (!type.IsEnum)
                                            {
                                                return r;
                                            }
                                            return System.Enum.ToObject(type, number.IntValue());
                                        }
                                        return (byte)number.ByteValue();
                                    }
                                    return number.ByteValue();
                                }
                                return number.ShortValue();
                            }
                            return number.DoubleValue();
                        }
                        return number.FloatValue();
                    }
                    return number.LongValue();
                }
                return number.IntValue();
            }
            return r;
        }
        if (!(type == typeof(bool)))
        {
            return null;
        }
        return Cast<Java.Lang.Boolean>(r).BooleanValue();
    }

    private static T Cast<T>(Java.Lang.Object o) where T : class, IJavaObject
    {
        return (o as T) ?? global::Android.Runtime.Extensions.JavaCast<T>(o);
    }

    private static bool Args(Class[] p, object[] a, out Java.Lang.Object[] o, out int score)
    {
        o = new Java.Lang.Object[a.Length];
        score = 0;
        if (p.Length != a.Length)
        {
            return false;
        }
        for (int i = 0; i < a.Length; i++)
        {
            int num = Fit(p[i], a[i], out o[i]);
            if (num < 0)
            {
                return false;
            }
            score += num;
        }
        return true;
    }

    private static T Guard<T>(string what, Func<T> f)
    {
        try
        {
            return f();
        }
        catch (InvocationTargetException ex)
        {
            throw new AndroidJavaException($"{what}: {ex.TargetException ?? ex}", ex);
        }
        catch (Throwable throwable)
        {
            throw new AndroidJavaException($"{what}: {throwable}", throwable);
        }
    }

    private static string Kinds(object[] a)
    {
        return string.Join(", ", a.Select((object x) =>
        {
            if (x == null)
            {
                return "null";
            }
            return (x is Java.Lang.Object obj) ? obj.Class.Name : x.GetType().Name;
        }));
    }

    public object New(string cls, object[] a)
    {
        return Guard(cls, () =>
        {
            Constructor constructor = null;
            Java.Lang.Object[] initargs = null;
            int num = -1;
            Constructor[] constructors = Find(cls).GetConstructors();
            foreach (Constructor constructor2 in constructors)
            {
                if (Args(constructor2.GetParameterTypes(), a, out var o, out var score) && score > num)
                {
                    constructor = constructor2;
                    initargs = o;
                    num = score;
                }
            }
            if (constructor == null)
            {
                throw new AndroidJavaException(cls + " cannot be made from (" + Kinds(a) + ")");
            }
            return constructor.NewInstance(initargs);
        });
    }

    public object Call(object on, string cls, string name, object[] a, Type want)
    {
        return Guard(name, () =>
        {
            Method best = null;
            Java.Lang.Object[] bo = null;
            int bs = -1;
            Class obj = Of(on, cls);
            Look(obj.GetMethods());
            Class obj2 = obj;
            while (best == null && obj2 != null)
            {
                Look(obj2.GetDeclaredMethods());
                obj2 = obj2.Superclass;
            }
            if (best == null)
            {
                throw new AndroidJavaException($"{obj.Name} has no method {name}({Kinds(a)})");
            }
            if (!Modifier.IsPublic(best.Modifiers) || !Modifier.IsPublic(best.DeclaringClass.Modifiers))
            {
                best.Accessible = true;
            }
            return Open(best.Invoke(on as Java.Lang.Object, bo), want);
            void Look(Method[] l)
            {
                foreach (Method method in l)
                {
                    if (method.Name == name && (on != null || Modifier.IsStatic(method.Modifiers)) && Args(method.GetParameterTypes(), a, out var o, out var score) && score > bs)
                    {
                        best = method;
                        bo = o;
                        bs = score;
                    }
                }
            }
        });
    }

    private static Java.Lang.Reflect.Field F(Class k, string n)
    {
        try
        {
            return k.GetField(n);
        }
        catch (NoSuchFieldException)
        {
        }
        for (Class obj = k; obj != null; obj = obj.Superclass)
        {
            try
            {
                Java.Lang.Reflect.Field declaredField = obj.GetDeclaredField(n);
                declaredField.Accessible = true;
                return declaredField;
            }
            catch (NoSuchFieldException)
            {
            }
        }
        throw new AndroidJavaException(k.Name + " has no field '" + n + "'");
    }

    public object Get(object on, string cls, string name, Type want)
    {
        if (on == null && cls == "com.unity3d.player.UnityPlayer")
        {
            if (!(name == "currentActivity"))
            {
                throw new AndroidJavaException("com.unity3d.player.UnityPlayer." + name + " is not here, only currentActivity is");
            }
            return act;
        }
        return Guard(name, () => Open(F(Of(on, cls), name).Get(on as Java.Lang.Object), want));
    }

    public void Set(object on, string cls, string name, object v)
    {
        Guard(name, () =>
        {
            Java.Lang.Reflect.Field field = F(Of(on, cls), name);
            if (Fit(field.Type, v, out var o) < 0)
            {
                throw new AndroidJavaException(name + " is of the kind " + field.Type.Name);
            }
            field.Set(on as Java.Lang.Object, o);
            return 0;
        });
    }

    public object Proxy(string iface, Func<string, object[], object> on)
    {
        return Guard(iface, (Func<object>)(() => Java.Lang.Reflect.Proxy.NewProxyInstance(global::Android.App.Application.Context.ClassLoader, new Class[1] { Find(iface) }, new Ear(on))));
    }

    public void RunOnUi(Action a)
    {
        act.RunOnUiThread(a);
    }
}
