using Star3D.Rendering;
using Star3D.UI;
using System;
using System.Buffers.Binary;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEditor;

namespace Star3D;

public enum ParticleSystemGameObjectFilter
{
    LayerMask,
    List,
    LayerMaskAndList
}

[AttributeUsage(AttributeTargets.Field)]
public sealed class SerializeReference : Attribute
{
}



public struct AwaitableBuilder
{
    private Awaitable a;

    public readonly Awaitable Task => a;

    public static AwaitableBuilder Create()
    {
        return new AwaitableBuilder
        {
            a = new Awaitable()
        };
    }

    public readonly void SetResult()
    {
        a.Done();
    }

    public readonly void SetException(Exception e)
    {
        if (a.then == null)
        {
            Debug.LogException(e);
        }
        a.Done(e);
    }

    public readonly void SetStateMachine(IAsyncStateMachine m)
    {
    }

    public readonly void Start<M>(ref M m) where M : IAsyncStateMachine
    {
        m.MoveNext();
    }

    public readonly void AwaitOnCompleted<W, M>(ref W w, ref M m) where W : INotifyCompletion where M : IAsyncStateMachine
    {
        IAsyncStateMachine asyncStateMachine = m;
        w.OnCompleted(asyncStateMachine.MoveNext);
    }

    public readonly void AwaitUnsafeOnCompleted<W, M>(ref W w, ref M m) where W : ICriticalNotifyCompletion where M : IAsyncStateMachine
    {
        IAsyncStateMachine asyncStateMachine = m;
        w.OnCompleted(asyncStateMachine.MoveNext);
    }
}



public enum MeshOptimizationFlags
{
    Nothing,
    Everything,
    PolygonOrder,
    VertexOrder
}

public enum AvatarTarget
{
    Root,
    Body,
    LeftFoot,
    RightFoot,
    LeftHand,
    RightHand
}

public static partial class ImageConversion
{
    private static readonly uint[] crc = Enumerable.Range(0, 256).Select((int n) =>
    {
        uint num = (uint)n;
        for (int i = 0; i < 8; i++)
        {
            num = (((num & 1) != 0) ? (0xEDB88320u ^ (num >> 1)) : (num >> 1));
        }
        return num;
    }).ToArray();

    public static bool LoadImage(this Texture2D tex, byte[] data, bool markNonReadable)
    {
        return tex.LoadImage(data);
    }

    private static void Chunk(Stream o, string n, byte[] d)
    {
        byte[] bytes = Encoding.ASCII.GetBytes(n);
        U((uint)d.Length);
        o.Write(bytes);
        o.Write(d);
        uint num = uint.MaxValue;
        byte[] array = bytes;
        foreach (byte b in array)
        {
            num = crc[(num ^ b) & 0xFF] ^ (num >> 8);
        }
        array = d;
        foreach (byte b2 in array)
        {
            num = crc[(num ^ b2) & 0xFF] ^ (num >> 8);
        }
        U(num ^ 0xFFFFFFFFu);
        void U(uint v)
        {
            Stream stream = o;
            InlineArray4<byte> buffer = default;
            buffer[0] = (byte)(v >> 24);
            buffer[1] = (byte)(v >> 16);
            buffer[2] = (byte)(v >> 8);
            buffer[3] = (byte)v;
            stream.Write(buffer);
        }
    }

    public static byte[] Png(byte[] px, int w, int h)
    {
        byte[] array = new byte[(w * 4 + 1) * h];
        for (int i = 0; i < h; i++)
        {
            int num = i * (w * 4 + 1);
            int num2 = (h - 1 - i) * w * 4;
            array[num++] = 1;
            for (int j = 0; j < w * 4; j++)
            {
                array[num + j] = (byte)(px[num2 + j] - ((j >= 4) ? px[num2 + j - 4] : 0));
            }
        }
        MemoryStream memoryStream = new MemoryStream();
        using (ZLibStream zLibStream = new ZLibStream(memoryStream, System.IO.Compression.CompressionLevel.Fastest, leaveOpen: true))
        {
            zLibStream.Write(array);
        }
        MemoryStream memoryStream2 = new MemoryStream();
        memoryStream2.Write(new byte[8] { 137, 80, 78, 71, 13, 10, 26, 10 });
        byte[] array2 = B(w);
        byte[] array3 = B(h);
        int num3 = 0;
        byte[] array4 = new byte[5 + (array2.Length + array3.Length)];
        ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(array2);
        readOnlySpan.CopyTo(new Span<byte>(array4).Slice(num3, readOnlySpan.Length));
        num3 += readOnlySpan.Length;
        ReadOnlySpan<byte> readOnlySpan2 = new ReadOnlySpan<byte>(array3);
        readOnlySpan2.CopyTo(new Span<byte>(array4).Slice(num3, readOnlySpan2.Length));
        num3 += readOnlySpan2.Length;
        array4[num3] = 8;
        num3++;
        array4[num3] = 6;
        num3++;
        array4[num3] = 0;
        num3++;
        array4[num3] = 0;
        num3++;
        array4[num3] = 0;
        Chunk(memoryStream2, "IHDR", array4);
        Chunk(memoryStream2, "IDAT", memoryStream.ToArray());
        Chunk(memoryStream2, "IEND", Array.Empty<byte>());
        return memoryStream2.ToArray();
        static byte[] B(int v)
        {
            return new byte[4]
            {
                (byte)(v >> 24),
                (byte)(v >> 16),
                (byte)(v >> 8),
                (byte)v
            };
        }
    }

    private static byte[] Bytes(Texture2D t)
    {
        if (!t.isHdr)
        {
            return t.Raw;
        }
        Color[] pixels = t.GetPixels();
        byte[] array = new byte[pixels.Length * 4];
        for (int i = 0; i < pixels.Length; i++)
        {
            array[i * 4] = (byte)(Mathf.Clamp01(Mathf.LinearToGammaSpace(pixels[i].r)) * 255f + 0.5f);
            array[i * 4 + 1] = (byte)(Mathf.Clamp01(Mathf.LinearToGammaSpace(pixels[i].g)) * 255f + 0.5f);
            array[i * 4 + 2] = (byte)(Mathf.Clamp01(Mathf.LinearToGammaSpace(pixels[i].b)) * 255f + 0.5f);
            array[i * 4 + 3] = byte.MaxValue;
        }
        return array;
    }

    public static byte[] EncodeToPNG(this Texture2D tex)
    {
        return Png(Bytes(tex), tex.width, tex.height);
    }

    public static byte[] EncodeToJPG(this Texture2D tex, int quality = 75)
    {
        return Jpeg.Write(Bytes(tex), tex.width, tex.height, quality);
    }

    public static byte[] EncodeToTGA(this Texture2D tex)
    {
        byte[] array = Bytes(tex);
        byte[] array2 = new byte[18 + array.Length];
        array2[2] = 2;
        array2[12] = (byte)tex.width;
        array2[13] = (byte)(tex.width >> 8);
        array2[14] = (byte)tex.height;
        array2[15] = (byte)(tex.height >> 8);
        array2[16] = 32;
        array2[17] = 8;
        for (int i = 0; i < array.Length; i += 4)
        {
            array2[18 + i] = array[i + 2];
            array2[19 + i] = array[i + 1];
            array2[20 + i] = array[i];
            array2[21 + i] = array[i + 3];
        }
        return array2;
    }

    public static byte[] EncodeToEXR(this Texture2D tex)
    {
        int width = tex.width;
        int height = tex.height;
        MemoryStream memoryStream = new MemoryStream();
        BinaryWriter b = new BinaryWriter(memoryStream);
        b.Write(20000630);
        b.Write(2);
        A("channels", "chlist", 73);
        string[] array = new string[4] { "A", "B", "G", "R" };
        for (int i = 0; i < array.Length; i++)
        {
            Z(array[i]);
            b.Write(1);
            b.Write(0);
            b.Write(1);
            b.Write(1);
        }
        b.Write((byte)0);
        A("compression", "compression", 1);
        b.Write((byte)0);
        array = new string[2] { "dataWindow", "displayWindow" };
        for (int i = 0; i < array.Length; i++)
        {
            A(array[i], "box2i", 16);
            b.Write(0);
            b.Write(0);
            b.Write(width - 1);
            b.Write(height - 1);
        }
        A("lineOrder", "lineOrder", 1);
        b.Write((byte)0);
        A("pixelAspectRatio", "float", 4);
        b.Write(1f);
        A("screenWindowCenter", "v2f", 8);
        b.Write(0f);
        b.Write(0f);
        A("screenWindowWidth", "float", 4);
        b.Write(1f);
        b.Write((byte)0);
        long num = memoryStream.Position + (long)height * 8L;
        for (int j = 0; j < height; j++)
        {
            b.Write(num + j * (8L + (long)(width * 8)));
        }
        for (int k = 0; k < height; k++)
        {
            b.Write(k);
            b.Write(width * 8);
            Color[] array2 = new Color[width];
            for (int l = 0; l < width; l++)
            {
                Color pixel = tex.GetPixel(l, height - 1 - k);
                int num2 = l;
                Color color;
                if (!tex.isHdr)
                {
                    Color linear = pixel.linear;
                    linear.a = pixel.a;
                    color = linear;
                }
                else
                {
                    color = pixel;
                }
                array2[num2] = color;
            }
            Func<Color, float>[] array3 = new Func<Color, float>[4]
            {
                (Color c) => c.a,
                (Color c) => c.b,
                (Color c) => c.g,
                (Color c) => c.r
            };
            foreach (Func<Color, float> func in array3)
            {
                Color[] array4 = array2;
                foreach (Color arg in array4)
                {
                    b.Write((Half)func(arg));
                }
            }
        }
        return memoryStream.ToArray();
        void A(string n, string ty, int size)
        {
            Z(n);
            Z(ty);
            b.Write(size);
        }
        void Z(string s)
        {
            b.Write(Encoding.ASCII.GetBytes(s));
            b.Write((byte)0);
        }
    }
}

public partial class CustomRenderTexture : RenderTexture
{
    private static readonly List<WeakReference<CustomRenderTexture>> all = new List<WeakReference<CustomRenderTexture>>();

    private int due;

    private bool begin = true;

    private bool first = true;

    private float next;

    private int at = -1;

    private RenderTexture back;

    private Material tinted;

    [Show]
    public Material material { get; set; }

    [Show]
    public CustomRenderTextureUpdateMode initializationMode { get; set; }

    [Show]
    public CustomRenderTextureInitializationSource initializationSource { get; set; }

    [Show]
    public Texture initializationTexture { get; set; }

    [Show]
    public Color initializationColor { get; set; } = Color.white;

    [Show]
    public Material initializationMaterial { get; set; }

    [Show]
    public CustomRenderTextureUpdateMode updateMode { get; set; } = CustomRenderTextureUpdateMode.Realtime;

    [Show]
    [Min(0f)]
    [Tooltip("Seconds between two paintings, 0 for every frame")]
    public float updatePeriod { get; set; }

    [Show]
    [Tooltip("Lets the material read what it painted before")]
    public bool doubleBuffered { get; set; } = true;

    public CustomRenderTexture()
    {
        all.Add(new WeakReference<CustomRenderTexture>(this));
    }

    public CustomRenderTexture(int width, int height)
        : base(width, height)
    {
        all.Add(new WeakReference<CustomRenderTexture>(this));
    }

    public CustomRenderTexture(int width, int height, RenderTextureFormat format)
        : base(width, height, 0, format)
    {
        all.Add(new WeakReference<CustomRenderTexture>(this));
    }

    public void Update(int count = 1)
    {
        due += count;
    }

    public void Initialize()
    {
        begin = true;
    }

    internal static void PaintAll()
    {
        for (int num = all.Count - 1; num >= 0; num--)
        {
            if (!all[num].TryGetTarget(out var target) || target.destroyed)
            {
                all.RemoveAt(num);
            }
            else
            {
                target.Paint();
            }
        }
    }

    private void Paint()
    {
        if (at == Time.frameCount && Runtime.isPlaying)
        {
            return;
        }
        at = Time.frameCount;
        if (initializationMode == CustomRenderTextureUpdateMode.Realtime || begin)
        {
            begin = false;
            if (initializationSource == CustomRenderTextureInitializationSource.Material && initializationMaterial != null)
            {
                Graphics.Blit(Texture2D.whiteTexture, this, initializationMaterial);
            }
            else
            {
                Material material = tinted;
                if ((object)material == null)
                {
                    Material material2 = new Material
                    {
                        shading = MaterialShader.Unlit
                    };
                    Material material3 = material2;
                    tinted = material2;
                    material = material3;
                }
                Material material4 = material;
                material4.color = initializationColor;
                Graphics.Blit(initializationTexture ?? Texture2D.whiteTexture, this, material4);
            }
        }
        if (this.material == null)
        {
            return;
        }
        int num = due;
        due = 0;
        if (updateMode == CustomRenderTextureUpdateMode.OnLoad && first)
        {
            num++;
        }
        first = false;
        if (updateMode == CustomRenderTextureUpdateMode.Realtime && Time.unscaledTime >= next)
        {
            num++;
            next = Time.unscaledTime + updatePeriod;
        }
        for (int i = 0; i < Math.Min(num, 32); i++)
        {
            Texture whiteTexture = Texture2D.whiteTexture;
            if (doubleBuffered)
            {
                if (back == null || back.width != width || back.height != height)
                {
                    back = new RenderTexture(width, height, 0, format);
                }
                Graphics.Blit(this, back);
                whiteTexture = back;
            }
            if (this.material.HasProperty("_SelfTexture2D"))
            {
                this.material.SetTexture("_SelfTexture2D", whiteTexture);
            }
            Graphics.Blit(whiteTexture, this, this.material);
        }
    }
}

[Serializable]
public sealed class HumanSettings
{
    [Range(0f, 1f)]
    public float upperArmTwist = 0.5f;

    [Range(0f, 1f)]
    public float lowerArmTwist = 0.5f;

    [Range(0f, 1f)]
    public float upperLegTwist = 0.5f;

    [Range(0f, 1f)]
    public float lowerLegTwist = 0.5f;

    [Range(0f, 1f)]
    public float armStretch = 0.05f;

    [Range(0f, 1f)]
    public float legStretch = 0.05f;

    [Range(0f, 1f)]
    public float feetSpacing;

    [HideInInspector]
    public bool translationDoF;

    [HideInInspector]
    public List<MuscleLimit> limits = new List<MuscleLimit>();

    [HideInInspector]
    public List<PosePick> pose = new List<PosePick>();

    internal bool Plain => limits.Count == 0;

    public MuscleLimit Limit(string n)
    {
        return limits.Find((MuscleLimit l) => l.name == n);
    }
}

public enum ArticulationJointType
{
    FixedJoint,
    PrismaticJoint,
    RevoluteJoint,
    SphericalJoint
}



[AttributeUsage(AttributeTargets.Field)]
public sealed class ColorUsageAttribute(bool showAlpha, bool hdr = false) : PropertyAttribute
{
    public readonly bool showAlpha = showAlpha;

    public readonly bool hdr = hdr;
}

public sealed partial class Projector : Behaviour
{
    internal static readonly List<Projector> all = new List<Projector>();

    [Show]
    public Material material { get; set; }

    [Show]
    [Min(0.01f)]
    public float nearClipPlane { get; set; } = 0.1f;

    [Show]
    [Min(0.1f)]
    public float farClipPlane { get; set; } = 20f;

    [Show]
    public bool orthographic { get; set; } = true;

    [Show]
    [Min(0.01f)]
    public float orthographicSize { get; set; } = 2f;

    [Show]
    [Range(1f, 170f)]
    [Tooltip("How wide the picture gets at the far end")]
    public float fieldOfView { get; set; } = 40f;

    [Show]
    [Min(0.01f)]
    public float aspectRatio { get; set; } = 1f;

    internal Matrix4x4 Room
    {
        get
        {
            float num = (orthographic ? (orthographicSize * 2f) : (MathF.Tan(fieldOfView * 0.5f * ((float)Math.PI / 180f)) * (nearClipPlane + farClipPlane)));
            float num2 = farClipPlane - nearClipPlane;
            return Matrix4x4.TRS(transform.position + transform.forward * (nearClipPlane + num2 / 2f), transform.rotation, new Vector3(num * aspectRatio, num, num2));
        }
    }

    internal override void Enter()
    {
        all.Add(this);
    }

    internal override void Leave()
    {
        all.Remove(this);
    }
}

public enum OperatingSystemFamily
{
    Other,
    MacOSX,
    Windows,
    Linux
}

internal static class Jpeg
{
    private static readonly byte[] zig = new byte[64]
    {
        0, 1, 8, 16, 9, 2, 3, 10, 17, 24,
        32, 25, 18, 11, 4, 5, 12, 19, 26, 33,
        40, 48, 41, 34, 27, 20, 13, 6, 7, 14,
        21, 28, 35, 42, 49, 56, 57, 50, 43, 36,
        29, 22, 15, 23, 30, 37, 44, 51, 58, 59,
        52, 45, 38, 31, 39, 46, 53, 60, 61, 54,
        47, 55, 62, 63
    };

    private static readonly byte[] ql = new byte[64]
    {
        16, 11, 10, 16, 24, 40, 51, 61, 12, 12,
        14, 19, 26, 58, 60, 55, 14, 13, 16, 24,
        40, 57, 69, 56, 14, 17, 22, 29, 51, 87,
        80, 62, 18, 22, 37, 56, 68, 109, 103, 77,
        24, 35, 55, 64, 81, 104, 113, 92, 49, 64,
        78, 87, 103, 121, 120, 101, 72, 92, 95, 98,
        112, 100, 103, 99
    };

    private static readonly byte[] qc = new byte[64]
    {
        17, 18, 24, 47, 99, 99, 99, 99, 18, 21,
        26, 66, 99, 99, 99, 99, 24, 26, 56, 99,
        99, 99, 99, 99, 47, 66, 99, 99, 99, 99,
        99, 99, 99, 99, 99, 99, 99, 99, 99, 99,
        99, 99, 99, 99, 99, 99, 99, 99, 99, 99,
        99, 99, 99, 99, 99, 99, 99, 99, 99, 99,
        99, 99, 99, 99
    };

    private static readonly byte[] dl = new byte[16]
    {
        0, 1, 5, 1, 1, 1, 1, 1, 1, 0,
        0, 0, 0, 0, 0, 0
    };

    private static readonly byte[] dc = new byte[16]
    {
        0, 3, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 0, 0, 0, 0, 0
    };

    private static readonly byte[] dv = new byte[12]
    {
        0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
        10, 11
    };

    private static readonly (byte[] n, byte[] v) ac = Table();

    private static (byte[], byte[]) Table()
    {
        List<byte> list = new List<byte> { 0 };
        for (int i = 1; i <= 10; i++)
        {
            for (int j = 0; j < 16; j++)
            {
                list.Add((byte)((j << 4) | i));
            }
        }
        list.Add(240);
        list = list.OrderBy(Cost).ToList();
        byte[] array = new byte[16]
        {
            0, 1, 2, 3, 3, 4, 6, 8, 0, 0,
            0, 0, 0, 0, 0, 0
        };
        int num = list.Count - 27;
        array[8] = 12;
        array[9] = 16;
        array[10] = 24;
        num -= 52;
        array[11] = (byte)num;
        return (array, list.ToArray());
        static int Cost(byte b)
        {
            return b switch
            {
                240 => 30, 
                0 => 0, 
                _ => (b >> 4) * 2 + (b & 0xF) * 3, 
            };
        }
    }

    private static (int c, int l)[] Codes(byte[] n, byte[] v)
    {
        (int, int)[] array = new (int, int)[256];
        int num = 0;
        int num2 = 0;
        for (int i = 1; i <= 16; i++)
        {
            for (int j = 0; j < n[i - 1]; j++)
            {
                array[v[num2++]] = (num++, i);
            }
            num <<= 1;
        }
        return array;
    }

    public static byte[] Write(byte[] px, int w, int h, int quality)
    {
        List<byte> o = new List<byte>(w * h / 2 + 1024);
        int q = Mathf.Clamp(quality, 1, 100);
        q = ((q < 50) ? (5000 / q) : (200 - q * 2));
        byte[] tl = ql.Select((byte x) => (byte)Mathf.Clamp((x * q + 50) / 100, 1, 255)).ToArray();
        byte[] tc = qc.Select((byte x) => (byte)Mathf.Clamp((x * q + 50) / 100, 1, 255)).ToArray();
        o.Add(byte.MaxValue);
        o.Add(216);
        S(224, new byte[14]
        {
            74, 70, 73, 70, 0, 1, 1, 0, 0, 1,
            0, 1, 0, 0
        });
        List<byte> list = new List<byte>();
        list.Add(0);
        list.AddRange(zig.Select((byte z) => tl[z]));
        list.Add(1);
        list.AddRange(zig.Select((byte z) => tc[z]));
        S(219, list);
        S(192, new byte[15]
        {
            8,
            (byte)(h >> 8),
            (byte)h,
            (byte)(w >> 8),
            (byte)w,
            3,
            1,
            17,
            0,
            2,
            17,
            1,
            3,
            17,
            1
        });
        byte[] array = dv;
        byte b = 0;
        byte[] array2 = dl;
        byte[] array3 = array;
        int num = 0;
        byte[] array4 = new byte[1 + (array2.Length + array3.Length)];
        array4[num] = b;
        num++;
        ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(array2);
        readOnlySpan.CopyTo(new Span<byte>(array4).Slice(num, readOnlySpan.Length));
        num += readOnlySpan.Length;
        ReadOnlySpan<byte> readOnlySpan2 = new ReadOnlySpan<byte>(array3);
        readOnlySpan2.CopyTo(new Span<byte>(array4).Slice(num, readOnlySpan2.Length));
        num += readOnlySpan2.Length;
        S(196, array4);
        b = 1;
        array4 = dc;
        array3 = array;
        num = 0;
        array2 = new byte[1 + (array4.Length + array3.Length)];
        array2[num] = b;
        num++;
        readOnlySpan2 = new ReadOnlySpan<byte>(array4);
        readOnlySpan2.CopyTo(new Span<byte>(array2).Slice(num, readOnlySpan2.Length));
        num += readOnlySpan2.Length;
        readOnlySpan = new ReadOnlySpan<byte>(array3);
        readOnlySpan.CopyTo(new Span<byte>(array2).Slice(num, readOnlySpan.Length));
        num += readOnlySpan.Length;
        S(196, array2);
        b = 16;
        array2 = ac.n;
        array3 = ac.v;
        num = 0;
        array4 = new byte[1 + (array2.Length + array3.Length)];
        array4[num] = b;
        num++;
        readOnlySpan = new ReadOnlySpan<byte>(array2);
        readOnlySpan.CopyTo(new Span<byte>(array4).Slice(num, readOnlySpan.Length));
        num += readOnlySpan.Length;
        readOnlySpan2 = new ReadOnlySpan<byte>(array3);
        readOnlySpan2.CopyTo(new Span<byte>(array4).Slice(num, readOnlySpan2.Length));
        num += readOnlySpan2.Length;
        S(196, array4);
        S(218, new byte[10] { 3, 1, 0, 2, 16, 3, 16, 0, 63, 0 });
        (int, int)[] array5 = Codes(dl, array);
        (int, int)[] array6 = Codes(dc, array);
        (int, int)[] array7 = Codes(ac.n, ac.v);
        uint buf = 0u;
        int bits = 0;
        float[] array8 = new float[64];
        for (int num2 = 0; num2 < 8; num2++)
        {
            for (int num3 = 0; num3 < 8; num3++)
            {
                array8[num2 * 8 + num3] = MathF.Cos((float)((2 * num3 + 1) * num2) * (float)Math.PI / 16f) * ((num2 == 0) ? MathF.Sqrt(0.125f) : 0.5f);
            }
        }
        int[] array9 = new int[3];
        float[] array10 = new float[64];
        float[] array11 = new float[64];
        int[] array12 = new int[64];
        for (int num4 = 0; num4 < h; num4 += 8)
        {
            for (int num5 = 0; num5 < w; num5 += 8)
            {
                for (int num6 = 0; num6 < 3; num6++)
                {
                    for (int num7 = 0; num7 < 8; num7++)
                    {
                        for (int num8 = 0; num8 < 8; num8++)
                        {
                            int num9 = ((h - 1 - Math.Min(num4 + num7, h - 1)) * w + Math.Min(num5 + num8, w - 1)) * 4;
                            float num10 = (int)px[num9];
                            float num11 = (int)px[num9 + 1];
                            float num12 = (int)px[num9 + 2];
                            array10[num7 * 8 + num8] = num6 switch
                            {
                                1 => -0.168736f * num10 - 0.331264f * num11 + 0.5f * num12, 
                                0 => 0.299f * num10 + 0.587f * num11 + 0.114f * num12 - 128f, 
                                _ => 0.5f * num10 - 0.418688f * num11 - 0.081312f * num12, 
                            };
                        }
                    }
                    for (int num13 = 0; num13 < 8; num13++)
                    {
                        for (int num14 = 0; num14 < 8; num14++)
                        {
                            float num15 = 0f;
                            for (int num16 = 0; num16 < 8; num16++)
                            {
                                num15 += array10[num13 * 8 + num16] * array8[num14 * 8 + num16];
                            }
                            array11[num13 * 8 + num14] = num15;
                        }
                    }
                    byte[] array13 = ((num6 == 0) ? tl : tc);
                    for (int num17 = 0; num17 < 8; num17++)
                    {
                        for (int num18 = 0; num18 < 8; num18++)
                        {
                            float num19 = 0f;
                            for (int num20 = 0; num20 < 8; num20++)
                            {
                                num19 += array11[num20 * 8 + num17] * array8[num18 * 8 + num20];
                            }
                            array10[num18 * 8 + num17] = num19;
                        }
                    }
                    for (int num21 = 0; num21 < 64; num21++)
                    {
                        array12[num21] = (int)MathF.Round(array10[zig[num21]] / (float)(int)array13[zig[num21]]);
                    }
                    int num22 = array12[0] - array9[num6];
                    array9[num6] = array12[0];
                    int num23 = Size(num22);
                    var (v, n) = ((num6 == 0) ? array5 : array6)[num23];
                    Put(v, n);
                    Put((num22 < 0) ? (num22 + (1 << num23) - 1) : num22, num23);
                    int num24 = 0;
                    int num25 = 63;
                    while (num25 > 0 && array12[num25] == 0)
                    {
                        num25--;
                    }
                    for (int num26 = 1; num26 <= num25; num26++)
                    {
                        if (array12[num26] == 0)
                        {
                            num24++;
                            continue;
                        }
                        while (num24 > 15)
                        {
                            Put(array7[240].Item1, array7[240].Item2);
                            num24 -= 16;
                        }
                        int num27 = Mathf.Clamp(array12[num26], -1023, 1023);
                        num23 = Size(num27);
                        var (v2, n2) = array7[(num24 << 4) | num23];
                        Put(v2, n2);
                        Put((num27 < 0) ? (num27 + (1 << num23) - 1) : num27, num23);
                        num24 = 0;
                    }
                    if (num25 < 63)
                    {
                        Put(array7[0].Item1, array7[0].Item2);
                    }
                }
            }
        }
        while (bits != 0)
        {
            Put(1, 1);
        }
        o.Add(byte.MaxValue);
        o.Add(217);
        return o.ToArray();
        void Put(int num30, int num29)
        {
            for (int num28 = num29 - 1; num28 >= 0; num28--)
            {
                buf = (buf << 1) | (uint)((num30 >> num28) & 1);
                if (++bits == 8)
                {
                    byte b2 = (byte)buf;
                    o.Add(b2);
                    if (b2 == byte.MaxValue)
                    {
                        o.Add(0);
                    }
                    bits = 0;
                    buf = 0u;
                }
            }
        }
        void S(int m, IEnumerable<byte> d)
        {
            byte[] array14 = d.ToArray();
            o.Add(byte.MaxValue);
            o.Add((byte)m);
            int num28 = array14.Length + 2;
            o.Add((byte)(num28 >> 8));
            o.Add((byte)num28);
            o.AddRange(array14);
        }
        static int Size(int num28)
        {
            num28 = Math.Abs(num28);
            int num29 = 0;
            while (num28 > 0)
            {
                num29++;
                num28 >>= 1;
            }
            return num29;
        }
    }
}

public enum ThreadPriority
{
    Low = 0,
    BelowNormal = 1,
    Normal = 2,
    High = 4
}

public enum TextureImporterType
{
    Default,
    NormalMap,
    Sprite,
    Cookie,
    SingleChannel,
    Data
}

public enum IMECompositionMode
{
    Auto,
    On,
    Off
}

[AttributeUsage(AttributeTargets.Method)]
public sealed class RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType = RuntimeInitializeLoadType.AfterSceneLoad) : Attribute
{
    public RuntimeInitializeLoadType loadType { get; } = loadType;
}

[Serializable]
public sealed class SceneRender
{
    public SkyType sky;

    public Color skyColor = new Color(0.32f, 0.52f, 0.82f);

    public Color horizonColor = new Color(0.78f, 0.85f, 0.92f);

    public Color groundColor = new Color(0.33f, 0.32f, 0.31f);

    public float ambientIntensity = 1f;

    public bool fog;

    public Color fogColor = new Color(0.7f, 0.77f, 0.85f);

    public FogMode fogMode = FogMode.ExponentialSquared;

    public float fogDensity = 0.01f;

    public float fogStart;

    public float fogEnd = 300f;

    public AmbientMode ambientMode;

    public Color ambientSky = new Color(0.21f, 0.23f, 0.26f);

    public Color ambientEquator = new Color(0.11f, 0.13f, 0.13f);

    public Color ambientGround = new Color(0.05f, 0.04f, 0.04f);

    public float exposure = 1f;

    public Texture2D skyTexture;

    public Texture2D skyFront;

    public Texture2D skyBack;

    public Texture2D skyLeft;

    public Texture2D skyRight;

    public Texture2D skyUp;

    public Texture2D skyDown;

    public float skyRotation;

    public float skyExposure = 1f;

    public DefaultReflectionMode defaultReflectionMode;

    public Cubemap customReflection;

    public float reflectionIntensity = 1f;

    [Range(1, 5)] public int reflectionBounces = 1;

    public Color skyTint = Color.white;

    [HideInInspector]
    public BakeSettings bake = new BakeSettings();

    [HideInInspector] public LightingSettings lightingSettings;

    [HideInInspector]
    public LightingData lightingData;

    internal IEnumerable<Texture2D> SkyTextures
    {
        get
        {
            if (sky != SkyType.Panorama)
            {
                return new Texture2D[6] { skyFront, skyBack, skyLeft, skyRight, skyUp, skyDown };
            }
            return new Texture2D[1] { skyTexture };
        }
    }
}

public sealed class Compass
{
    private bool on;

    public bool enabled
    {
        get
        {
            return on;
        }
        set
        {
            on = value;
            Input.Want(32, value);
        }
    }

    public float magneticHeading { get; set; }

    public float trueHeading { get; set; }

    public float headingAccuracy { get; set; }

    public Vector3 rawVector { get; set; }

    public double timestamp { get; set; }
}

public class AndroidJavaException : Exception
{
    public AndroidJavaException(string m, Exception inner = null)
        : base(m, inner)
    {
    }
}

public enum ImagePosition
{
    ImageLeft,
    ImageAbove,
    ImageOnly,
    TextOnly
}

public static partial class GUIUtility
{
    internal static int next;

    private static readonly Dictionary<int, object> states = new Dictionary<int, object>();

    public static int hotControl { get; set; }

    public static int keyboardControl { get; set; }

    public static string systemCopyBuffer { get; set; } = "";

    public static int GetControlID(FocusType focus)
    {
        return ++next;
    }

    public static int GetControlID(int hint, FocusType focus)
    {
        return ++next;
    }

    public static int GetControlID(FocusType focus, Rect position)
    {
        return ++next;
    }

    public static int GetControlID(int hint, FocusType focusType, Rect rect)
    {
        return ++next;
    }

    public static object GetStateObject(Type t, int controlID)
    {
        if (!states.TryGetValue(controlID, out var value) || !(value.GetType() == t))
        {
            return states[controlID] = Activator.CreateInstance(t);
        }
        return value;
    }

    public static Vector2 GUIToScreenPoint(Vector2 guiPoint)
    {
        return GuiPaint.ToScreen(guiPoint);
    }

    public static Vector2 ScreenToGUIPoint(Vector2 screenPoint)
    {
        return GuiPaint.FromScreen(screenPoint);
    }

    public static Rect GUIToScreenRect(Rect guiRect)
    {
        Vector2 vector = GuiPaint.ToScreen(new Vector2(guiRect.x, guiRect.y));
        return new Rect(vector.x, vector.y, guiRect.width, guiRect.height);
    }

    public static void ExitGUI()
    {
        throw new ExitGUIException();
    }

    public static void RotateAroundPivot(float angle, Vector2 pivotPoint)
    {
        GUI.matrix = Matrix4x4.TRS(pivotPoint, Quaternion.Euler(0f, 0f, angle), Vector3.one) * Matrix4x4.TRS(-(Vector3)pivotPoint, Quaternion.identity, Vector3.one) * GUI.matrix;
    }

    public static void ScaleAroundPivot(Vector2 scale, Vector2 pivotPoint)
    {
        GUI.matrix = Matrix4x4.TRS(pivotPoint, Quaternion.identity, new Vector3(scale.x, scale.y, 1f)) * Matrix4x4.TRS(-(Vector3)pivotPoint, Quaternion.identity, Vector3.one) * GUI.matrix;
    }

    internal static void Forget()
    {
        states.Clear();
        hotControl = (keyboardControl = 0);
    }
}

[AttributeUsage(AttributeTargets.Field, AllowMultiple = true)]
public sealed class ContextMenuItemAttribute(string name, string function) : PropertyAttribute
{
    public readonly string name = name;

    public readonly string function = function;
}

public enum DeviceOrientation
{
    Unknown,
    Portrait,
    PortraitUpsideDown,
    LandscapeLeft,
    LandscapeRight,
    FaceUp,
    FaceDown
}

public sealed class GUILayoutOption
{
    internal int kind;

    internal float v;
}

public static partial class Cursor
{
    private static CursorLockMode l;

    private static bool v = true;

    public static CursorLockMode lockState
    {
        get
        {
            return l;
        }
        set
        {
            l = value;
            if (value == CursorLockMode.Locked)
            {
                v = false;
            }
            changed?.Invoke();
        }
    }

    public static bool visible
    {
        get
        {
            return v;
        }
        set
        {
            v = value;
            changed?.Invoke();
        }
    }

    public static Texture2D texture { get; private set; }

    public static Vector2 hotspot { get; private set; }

    public static event Action changed;

    public static void SetCursor(Texture2D t, Vector2 spot, CursorMode cursorMode)
    {
        texture = t;
        hotspot = spot;
        changed?.Invoke();
    }

    internal static void Reset()
    {
        l = CursorLockMode.None;
        v = true;
        texture = null;
        changed?.Invoke();
    }
}

[AttributeUsage(AttributeTargets.Field)]
public sealed class DelayedAttribute : PropertyAttribute
{
}

public static class StaticBatchingUtility
{
    public static void Combine(GameObject staticBatchRoot)
    {
        Combine((from f in staticBatchRoot.GetComponentsInChildren<MeshFilter>()
            select f.gameObject).ToArray(), staticBatchRoot);
    }

    public static void Combine(GameObject[] gos, GameObject staticBatchRoot)
    {
        Matrix4x4 to = staticBatchRoot.transform.worldToLocalMatrix;
        foreach (IGrouping<string, (MeshFilter, MeshRenderer)> item2 in from x in gos.Select((GameObject o) => (f: o.GetComponent<MeshFilter>(), r: o.GetComponent<MeshRenderer>())).Where(((MeshFilter f, MeshRenderer r) x) =>
            {
                if (x.f != null)
                {
                    MeshRenderer item = x.r;
                    if ((object)item != null && item.enabled && x.f.sharedMesh != null)
                    {
                        return x.f.gameObject.activeInHierarchy;
                    }
                }
                return false;
            })
            group x by string.Join(",", x.r.sharedMaterials.Select((Material m) => (!(m == null)) ? m.GetInstanceID() : 0)))
        {
            List<(MeshFilter, MeshRenderer)> list = item2.ToList();
            if (list.Count < 2)
            {
                continue;
            }
            int num = list.Max(((MeshFilter f, MeshRenderer r) x) => x.f.sharedMesh.subMeshCount);
            CombineInstance[] array = new CombineInstance[num];
            int s;
            for (s = 0; s < num; s++)
            {
                Mesh mesh = new Mesh();
                mesh.CombineMeshes(list.Where(((MeshFilter f, MeshRenderer r) x) => s < x.f.sharedMesh.subMeshCount).Select(((MeshFilter f, MeshRenderer r) x) => new CombineInstance
                {
                    mesh = x.f.sharedMesh,
                    subMeshIndex = s,
                    transform = to * x.f.transform.localToWorldMatrix
                }).ToArray());
                array[s] = new CombineInstance
                {
                    mesh = mesh,
                    transform = Matrix4x4.identity
                };
            }
            Mesh mesh2 = new Mesh
            {
                name = "Combined Mesh"
            };
            mesh2.CombineMeshes(array, mergeSubMeshes: false, useMatrices: false);
            GameObject gameObject = new GameObject("Combined Mesh");
            gameObject.transform.SetParent(staticBatchRoot.transform, worldPositionStays: false);
            gameObject.layer = staticBatchRoot.layer;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh2;
            MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterials = list[0].Item2.sharedMaterials;
            meshRenderer.shadowCastingMode = list[0].Item2.shadowCastingMode;
            meshRenderer.receiveShadows = list[0].Item2.receiveShadows;
            foreach (var item3 in list)
            {
                item3.Item2.enabled = false;
            }
        }
    }
}

[Serializable]
public sealed class GUIStyleState
{
    public Texture2D background; public Texture2D[] scaledBackgrounds = [];

    public Color textColor = Color.white;

    internal Color back = Color.clear;

    internal GUIStyleState Copy()
    {
        return (GUIStyleState)MemberwiseClone();
    }
}

public sealed partial class PhysicsShapeGroup2D
{
    internal readonly List<Collider2D.Piece> l = new List<Collider2D.Piece>();

    public int shapeCount => l.Count;

    public void Clear()
    {
        l.Clear();
    }

    public int AddCircle(Vector2 center, float radius)
    {
        l.Add(new Collider2D.Piece(0, new Vector2[1] { center }, radius));
        return l.Count - 1;
    }

    public int AddCapsule(Vector2 vertex0, Vector2 vertex1, float radius)
    {
        l.Add(new Collider2D.Piece(1, new Vector2[2] { vertex0, vertex1 }, radius));
        return l.Count - 1;
    }

    public int AddPolygon(List<Vector2> vertices)
    {
        foreach (Vector2[] item in Convex.Split(vertices.ToArray()))
        {
            l.Add(new Collider2D.Piece(2, item));
        }
        return l.Count - 1;
    }

    public int AddBox(Vector2 center, Vector2 size, float angle = 0f, float edgeRadius = 0f)
    {
        Vector2 vector = size / 2f;
        float s = MathF.Sin(angle * ((float)Math.PI / 180f));
        float k = MathF.Cos(angle * ((float)Math.PI / 180f));
        l.Add(new Collider2D.Piece(2, new Vector2[4]
        {
            R(0f - vector.x, 0f - vector.y),
            R(vector.x, 0f - vector.y),
            R(vector.x, vector.y),
            R(0f - vector.x, vector.y)
        }));
        return l.Count - 1;
        Vector2 R(float x, float y)
        {
            return center + new Vector2(x * k - y * s, x * s + y * k);
        }
    }

    public int AddEdges(List<Vector2> vertices, float edgeRadius = 0f)
    {
        for (int i = 0; i + 1 < vertices.Count; i++)
        {
            l.Add(new Collider2D.Piece(3, new Vector2[2]
            {
                vertices[i],
                vertices[i + 1]
            }));
        }
        return l.Count - 1;
    }

    public void Add(PhysicsShapeGroup2D physicsShapeGroup)
    {
        l.AddRange(physicsShapeGroup.l);
    }

    public void DeleteShape(int shapeIndex)
    {
        l.RemoveAt(shapeIndex);
    }
}

public enum CursorMode
{
    Auto,
    ForceSoftware
}

public enum TextureAlphaSource
{
    None,
    InputTextureAlpha,
    FromGrayScale
}

[Flags]
public enum DepthTextureMode
{
    None = 0,
    Depth = 1,
    DepthNormals = 2,
    MotionVectors = 4
}

public sealed partial class ParticleSystemForceField : Behaviour
{
    internal static readonly List<ParticleSystemForceField> all = new List<ParticleSystemForceField>();

    [Show]
    public ParticleSystemForceFieldShape shape { get; set; }

    [Show]
    [Min(0f)]
    public float startRange { get; set; }

    [Show]
    [Min(0.01f)]
    public float endRange { get; set; } = 1f;

    [Show]
    [Min(0.01f)]
    public float length { get; set; } = 1f;

    [Show]
    public ParticleSystem.MinMaxCurve directionX { get; set; } = 0f;

    [Show]
    public ParticleSystem.MinMaxCurve directionY { get; set; } = 0f;

    [Show]
    public ParticleSystem.MinMaxCurve directionZ { get; set; } = 0f;

    [Show]
    [Tooltip("Towards the focus. Below zero pushes away")]
    public ParticleSystem.MinMaxCurve gravity { get; set; } = 0f;

    [Show]
    [Range(0f, 1f)]
    [Tooltip("Where particles are pulled: 0 the middle, 1 the outer edge")]
    public float gravityFocus { get; set; }

    [Show]
    [Tooltip("Speed around the up axis")]
    public ParticleSystem.MinMaxCurve rotationSpeed { get; set; } = 0f;

    [Show]
    [Tooltip("How strongly particles take the turning speed")]
    public ParticleSystem.MinMaxCurve rotationAttraction { get; set; } = 0f;

    [Show]
    public Vector2 rotationRandomness { get; set; }

    [Show]
    public ParticleSystem.MinMaxCurve drag { get; set; } = 0f;

    [Show]
    public bool multiplyDragByParticleSize { get; set; }

    [Show]
    public bool multiplyDragByParticleVelocity { get; set; }

    internal override void Enter()
    {
        all.Add(this);
    }

    internal override void Leave()
    {
        all.Remove(this);
    }

    internal void Push(Vector3 p, ref Vector3 v, float size, uint seed, float dt)
    {
        Transform transform = base.transform;
        Vector3 vector = Quaternion.Inverse(transform.rotation) * (p - transform.position);
        Vector3 lossyScale = transform.lossyScale;
        float num = Mathf.Max(MathF.Abs(lossyScale.x), MathF.Abs(lossyScale.y), MathF.Abs(lossyScale.z));
        float num2 = endRange * num;
        float num3 = startRange * num;
        float num4;
        switch (shape)
        {
        case ParticleSystemForceFieldShape.Box:
            num4 = Mathf.Max(MathF.Abs(vector.x), MathF.Abs(vector.y), MathF.Abs(vector.z));
            break;
        case ParticleSystemForceFieldShape.Cylinder:
            if (MathF.Abs(vector.y) > length * num * 0.5f)
            {
                return;
            }
            num4 = MathF.Sqrt(vector.x * vector.x + vector.z * vector.z);
            break;
        case ParticleSystemForceFieldShape.Hemisphere:
            if (vector.y < 0f)
            {
                return;
            }
            num4 = vector.magnitude;
            break;
        default:
            num4 = vector.magnitude;
            break;
        }
        if (num4 > num2 || num4 < num3)
        {
            return;
        }
        float t = ((num2 > num3) ? ((num4 - num3) / (num2 - num3)) : 0f);
        float num5 = (float)((uint)((int)seed * -1640531535) >> 8) / 16777216f;
        v += transform.rotation * new Vector3(directionX.Evaluate(t, num5), directionY.Evaluate(t, num5), directionZ.Evaluate(t, num5)) * dt;
        float num6 = gravity.Evaluate(t, num5);
        if (num6 != 0f && num4 > 0.0001f)
        {
            Vector3 vector2 = ((shape == ParticleSystemForceFieldShape.Cylinder) ? (new Vector3(vector.x, 0f, vector.z) / num4) : (vector / Mathf.Max(0.0001f, vector.magnitude))) * Mathf.Lerp(num3, num2, gravityFocus) - ((shape == ParticleSystemForceFieldShape.Cylinder) ? new Vector3(vector.x, 0f, vector.z) : vector);
            if (vector2.sqrMagnitude > 1E-08f)
            {
                v += transform.rotation * vector2.normalized * (num6 * dt);
            }
        }
        float num7 = rotationSpeed.Evaluate(t, num5);
        float num8 = rotationAttraction.Evaluate(t, num5);
        if (num7 != 0f && num8 != 0f)
        {
            Vector3 a = Quaternion.Euler((num5 - 0.5f) * 360f * rotationRandomness.x, 0f, (num5 * 7f % 1f - 0.5f) * 360f * rotationRandomness.y) * Vector3.up;
            Vector3 b = transform.rotation * Vector3.Cross(a, vector) * num7;
            v = Vector3.Lerp(v, b, 1f - MathF.Exp((0f - num8) * dt * 10f));
        }
        float num9 = drag.Evaluate(t, num5);
        if (num9 > 0f)
        {
            if (multiplyDragByParticleSize)
            {
                num9 *= size;
            }
            if (multiplyDragByParticleVelocity)
            {
                num9 *= v.magnitude;
            }
            v *= MathF.Exp((0f - num9) * dt);
        }
    }
}

public enum SpriteMeshType
{
    FullRect,
    Tight
}

public enum AvatarSource
{
    CreateFromThisModel,
    CopyFromOtherAvatar,
    NoAvatar
}

[Serializable]
public struct ArticulationDrive
{
    public float lowerLimit;

    public float upperLimit;

    [Min(0f)]
    public float stiffness;

    [Min(0f)]
    public float damping;

    [Min(0f)]
    public float forceLimit;

    public float target;

    public float targetVelocity;

    public ArticulationDriveType driveType;
}

public static partial class GUILayoutUtility
{
    internal sealed class Node
    {
        public bool tall = true;

        public bool group;

        public GUIStyle s;

        public GUIContent c;

        public float minW;

        public float maxW = float.MaxValue;

        public float minH;

        public float maxH = float.MaxValue;

        public float w;

        public float h;

        public bool? growW;

        public bool? growH;

        public bool space;

        public float flex;

        public Rect r;

        public readonly List<Node> kids = new List<Node>();

        public int at;

        public bool wrap;

        public Func<float, float> high;

        public Vector2 view;
    }

    internal static bool layout;

    private static readonly Dictionary<object, Node> trees = new Dictionary<object, Node>(ReferenceEqualityComparer.Instance);

    private static readonly Stack<Node> open = new Stack<Node>();

    private static Node root;

    private static Rect area;

    private static RectOffset pad;

    private static bool fit;

    internal static readonly ConditionalWeakTable<Node, GUILayoutOption[]> opts = new ConditionalWeakTable<Node, GUILayoutOption[]>();

    private static readonly RectOffset none = new RectOffset();

    private static readonly RectOffset thin = new RectOffset();

    private static readonly Stack<(Node root, Node[] open, Rect area, RectOffset pad, bool fit)> outer = new Stack<(Node, Node[], Rect, RectOffset, bool)>();

    internal static void Begin(object who, Rect? r = null, RectOffset p = null, bool grow = false)
    {
        Rect rect;
        if (r.HasValue)
        {
            Rect valueOrDefault = r.GetValueOrDefault();
            rect = new Rect(0f, 0f, valueOrDefault.width, valueOrDefault.height);
        }
        else
        {
            rect = new Rect(0f, 0f, Screen.width, Screen.height);
        }
        area = rect;
        pad = p ?? new RectOffset();
        fit = grow;
        open.Clear();
        if (layout || !trees.TryGetValue(who, out root))
        {
            Dictionary<object, Node> dictionary = trees;
            Node node = new Node
            {
                group = true
            };
            Node node2 = node;
            dictionary[who] = node;
            root = node2;
        }
        Zero(root);
        open.Push(root);
    }

    private static void Zero(Node n)
    {
        n.at = 0;
        foreach (Node kid in n.kids)
        {
            Zero(kid);
        }
    }

    internal static Vector2 End()
    {
        if (!layout || root == null)
        {
            return default;
        }
        Measure(root);
        float num = area.width - (float)pad.horizontal;
        if (fit)
        {
            num = Mathf.Max(num, root.w);
        }
        Tall(root, num);
        Tall_ = root.h;
        Place(root, new Rect(pad.left, pad.top, num, Mathf.Max(root.h, area.height - (float)pad.vertical)));
        if (!fit)
        {
            return default;
        }
        return new Vector2(root.w, root.h);
    }

    internal static void Clear()
    {
        trees.Clear();
    }

    /// How tall the content that was laid out last is.
    internal static float Tall_;

    internal static Node Next(Func<Node> make)
    {
        if (Form.On) { Form.Now.Ask(); Node n = make(); n.r = new Rect(0, 0, n.w, n.h); return n; }
        Node node = open.Peek();
        if (layout)
        {
            Node node2 = make();
            node.kids.Add(node2);
            return node2;
        }
        if (node.at < node.kids.Count)
        {
            return node.kids[node.at++];
        }
        return new Node
        {
            r = default
        };
    }

    internal static Rect Rect_(GUIContent c, GUIStyle s, GUILayoutOption[] o, Func<float, float> high = null)
    {
        return Next(() =>
        {
            Vector2 vector = s.CalcSize(c);
            Node node = new Node
            {
                s = s,
                c = c,
                minW = (s.wordWrap ? Mathf.Min(vector.x, 40f) : vector.x),
                w = vector.x,
                h = vector.y,
                minH = vector.y,
                wrap = (s.wordWrap && c.text != ""),
                growW = s.stretchWidth,
                growH = s.stretchHeight,
                high = high
            };
            Opt(node, o);
            return node;
        }).r;
    }

    internal static void Opt(Node n, GUILayoutOption[] o)
    {
        GUILayoutOption[] array = o ?? Array.Empty<GUILayoutOption>();
        foreach (GUILayoutOption gUILayoutOption in array)
        {
            switch (gUILayoutOption.kind)
            {
            case 0:
                n.w = (n.minW = (n.maxW = gUILayoutOption.v));
                n.growW = false;
                break;
            case 1:
                n.h = (n.minH = (n.maxH = gUILayoutOption.v));
                n.growH = false;
                n.wrap = false;
                break;
            case 2:
                n.minW = gUILayoutOption.v;
                n.w = Mathf.Max(n.w, gUILayoutOption.v);
                break;
            case 3:
                n.maxW = gUILayoutOption.v;
                n.w = Mathf.Min(n.w, gUILayoutOption.v);
                n.minW = Mathf.Min(n.minW, gUILayoutOption.v);
                break;
            case 4:
                n.minH = gUILayoutOption.v;
                n.h = Mathf.Max(n.h, gUILayoutOption.v);
                break;
            case 5:
                n.maxH = gUILayoutOption.v;
                n.h = Mathf.Min(n.h, gUILayoutOption.v);
                break;
            case 6:
                n.growW = gUILayoutOption.v != 0f;
                break;
            case 7:
                n.growH = gUILayoutOption.v != 0f;
                break;
            }
        }
    }

    internal static Node Open(bool tall, GUIContent c, GUIStyle s, GUILayoutOption[] o)
    {
        Node node = Next(() => new Node
        {
            group = true,
            tall = tall,
            s = s,
            c = c,
            minW = 0f
        });
        node.tall = tall;
        if (layout)
        {
            Keep(node, o);
        }
        open.Push(node);
        if (s != GUIStyle.none)
        {
            s.Draw(node.r, c, isHover: false, isActive: false, on: false, hasKeyboardFocus: false);
        }
        return node;
    }

    private static void Keep(Node n, GUILayoutOption[] o)
    {
        if (o != null && o.Length > 0)
        {
            opts.AddOrUpdate(n, o);
        }
    }

    /// The place of the group that is open.
    internal static Rect Group => open.Count > 0 ? open.Peek().r : default;

    internal static void Shut()
    {
        if (open.Count > 1)
        {
            open.Pop();
        }
    }

    private static RectOffset M(Node n)
    {
        return n.s?.margin ?? none;
    }

    private static RectOffset P(Node n)
    {
        return n.s?.padding ?? none;
    }

    private static float Gap(Node a, Node b, bool tall)
    {
        return (a != null && !a.space && !b.space) ? (tall ? Math.Max(M(a).bottom, M(b).top) : Math.Max(M(a).right, M(b).left)) : 0;
    }

    private static void Measure(Node n)
    {
        if (!n.group)
        {
            return;
        }
        float num = 0f;
        float num2 = 0f;
        Node a = null;
        bool flag = false;
        bool flag2 = false;
        foreach (Node kid in n.kids)
        {
            Measure(kid);
            if (kid.space)
            {
                num += kid.w;
                if (kid.flex > 0f)
                {
                    if (n.tall)
                    {
                        flag2 = true;
                    }
                    else
                    {
                        flag = true;
                    }
                }
                a = kid;
            }
            else
            {
                num += Gap(a, kid, n.tall) + (n.tall ? 0f : kid.w);
                num2 = Mathf.Max(num2, n.tall ? kid.w : 0f);
                flag |= kid.growW == true;
                flag2 |= kid.growH == true;
                a = kid;
            }
        }
        n.w = (n.tall ? num2 : num) + (float)P(n).horizontal;
        n.minW = 0f;
        Node node = n;
        bool valueOrDefault = node.growW == true;
        if (!node.growW.HasValue)
        {
            valueOrDefault = flag || (n.tall && n.kids.Count == 0);
            node.growW = valueOrDefault;
        }
        node = n;
        valueOrDefault = node.growH == true;
        if (!node.growH.HasValue)
        {
            valueOrDefault = flag2;
            node.growH = valueOrDefault;
        }
        if (n.view.x > 0f)
        {
            n.growW = true;
            n.growH = true;
            n.w = n.view.x;
        }
        if (opts.TryGetValue(n, out var value))
        {
            Opt(n, value);
        }
    }

    private static void Tall(Node n, float w)
    {
        n.w = w;
        if (!n.group)
        {
            if (n.high != null)
            {
                n.h = Mathf.Clamp(n.high(w), n.minH, n.maxH);
            }
            else if (n.wrap)
            {
                n.h = Mathf.Clamp(n.s.CalcHeight(n.c, w), n.minH, n.maxH);
            }
            return;
        }
        float num = w - (float)P(n).horizontal;
        if (n.view.x > 0f)
        {
            num = w - 16f;
        }
        float num2 = 0f;
        Node a = null;
        if (n.tall)
        {
            foreach (Node kid in n.kids)
            {
                if (kid.space)
                {
                    num2 += kid.w;
                    a = kid;
                    continue;
                }
                float num3 = M(kid).left + M(kid).right;
                float w2 = ((kid.growW == true) ? Mathf.Clamp(num - ((n.s == null || n.s == GUIStyle.none) ? num3 : 0f), kid.minW, kid.maxW) : Mathf.Min(kid.w, Mathf.Max(kid.minW, num)));
                Tall(kid, w2);
                num2 += Gap(a, kid, tall: true) + kid.h;
                a = kid;
            }
        }
        else
        {
            float num4 = 0f;
            float num5 = 0f;
            float num6 = 0f;
            foreach (Node kid2 in n.kids)
            {
                if (kid2.space)
                {
                    num4 += kid2.w;
                    num6 += kid2.flex;
                }
                else
                {
                    num4 += Gap(a, kid2, tall: false) + kid2.w;
                    if (kid2.growW == true)
                    {
                        num5++;
                    }
                }
                a = kid2;
            }
            float num7 = num - num4;
            if (num7 > 0f && num6 > 0f)
            {
                foreach (Node kid3 in n.kids)
                {
                    if (kid3.flex > 0f)
                    {
                        kid3.w = num7 / num6;
                    }
                }
            }
            float num8 = ((num7 > 0f && num6 == 0f && num5 > 0f) ? (num7 / num5) : 0f);
            float b = ((num7 < 0f) ? ((0f - num7) / Mathf.Max(1f, n.kids.Where((Node k) => !k.space).Sum((Node k) => Mathf.Max(0f, k.w - k.minW)))) : 0f);
            foreach (Node kid4 in n.kids)
            {
                if (!kid4.space)
                {
                    float num9 = kid4.w;
                    if (kid4.growW == true)
                    {
                        num9 = Mathf.Min(kid4.maxW, num9 + num8);
                    }
                    num9 -= Mathf.Max(0f, kid4.w - kid4.minW) * Mathf.Min(1f, b);
                    Tall(kid4, num9);
                    num2 = Mathf.Max(num2, kid4.h);
                }
            }
        }
        n.h = num2 + (float)P(n).vertical;
        if (n.view.x > 0f)
        {
            n.view.y = num2;
            n.h = 60f;
        }
        if (!opts.TryGetValue(n, out var value))
        {
            return;
        }
        GUILayoutOption[] array = value;
        foreach (GUILayoutOption gUILayoutOption in array)
        {
            int kind = gUILayoutOption.kind;
            if (kind == 1 || kind == 4 || kind == 5)
            {
                ref float h = ref n.h;
                float num11;
                if (gUILayoutOption.kind == 1)
                {
                    num11 = gUILayoutOption.v;
                }
                else
                {
                    num11 = ((gUILayoutOption.kind == 4) ? Mathf.Max(n.h, gUILayoutOption.v) : Mathf.Min(n.h, gUILayoutOption.v));
                }
                h = num11;
            }
        }
    }

    private static void Place(Node n, Rect r)
    {
        n.r = r;
        if (!n.group)
        {
            return;
        }
        float num = r.x + (float)P(n).left;
        float num2 = r.y + (float)P(n).top;
        if (n.view.x > 0f)
        {
            num = (num2 = 0f);
            foreach (Node kid in n.kids)
            {
                _ = kid;
            }
        }
        float num3 = r.height - (float)P(n).vertical;
        _ = P(n).horizontal;
        Node a = null;
        if (n.tall)
        {
            float num4 = 0f;
            float num5 = 0f;
            float num6 = 0f;
            foreach (Node kid2 in n.kids)
            {
                if (kid2.space)
                {
                    num4 += kid2.w;
                    num5 += kid2.flex;
                }
                else
                {
                    num4 += Gap(a, kid2, tall: true) + kid2.h;
                    if (kid2.growH == true)
                    {
                        num6++;
                    }
                }
                a = kid2;
            }
            float num7 = ((n.view.x > 0f) ? 0f : (num3 - num4));
            a = null;
            {
                foreach (Node kid3 in n.kids)
                {
                    if (kid3.space)
                    {
                        num2 += ((kid3.flex > 0f && num7 > 0f) ? (num7 / num5 * kid3.flex) : kid3.w);
                        a = kid3;
                        continue;
                    }
                    num2 += Gap(a, kid3, tall: true);
                    float num8 = ((kid3.growH == true && num7 > 0f && num5 == 0f) ? Mathf.Min(kid3.maxH, kid3.h + num7 / num6) : kid3.h);
                    float num9 = ((n.s == null || n.s == GUIStyle.none) ? M(kid3).left : 0);
                    Place(kid3, new Rect(num + num9, num2, kid3.w, num8));
                    num2 += num8;
                    a = kid3;
                }
                return;
            }
        }
        foreach (Node kid4 in n.kids)
        {
            if (kid4.space)
            {
                num += kid4.w;
                a = kid4;
                continue;
            }
            num += Gap(a, kid4, tall: false);
            Place(kid4, new Rect(num, num2, kid4.w, (kid4.growH == true) ? Mathf.Min(kid4.maxH, Mathf.Max(num3, kid4.h)) : kid4.h));
            num += kid4.w;
            a = kid4;
        }
    }

    internal static void Area(Rect r, GUIStyle s)
    {
        Node item = Next(() => new Node
        {
            group = true,
            space = true,
            w = 0f
        });
        outer.Push((root, open.Reverse().ToArray(), area, pad, fit));
        root = item;
        area = new Rect(0f, 0f, r.width, r.height);
        pad = s.padding;
        fit = false;
        open.Clear();
        open.Push(item);
    }

    internal static void EndArea()
    {
        if (outer.Count != 0)
        {
            if (layout)
            {
                Node node = root;
                node.space = false;
                Measure(node);
                float w = area.width - (float)pad.horizontal;
                Tall(node, w);
                Place(node, new Rect(pad.left, pad.top, w, Mathf.Max(node.h, area.height - (float)pad.vertical)));
                node.space = true;
                node.group = false;
                node.w = 0f;
            }
            (Node root, Node[] open, Rect area, RectOffset pad, bool fit) tuple = outer.Pop();
            (root, _, area, pad, fit) = tuple;
            open.Clear();
            Node[] item = tuple.open;
            foreach (Node item2 in item)
            {
                open.Push(item2);
            }
        }
    }

    public static Rect GetRect(float width, float height, params GUILayoutOption[] options)
    {
        return Next(() =>
        {
            Node node = new Node
            {
                w = width,
                minW = width,
                h = height,
                minH = height,
                growW = false,
                growH = false
            };
            Opt(node, options);
            return node;
        }).r;
    }

    public static Rect GetRect(float width, float height, GUIStyle style, params GUILayoutOption[] options) => GetRect(width, height, options);

    /// A place that takes at least the first width and height and grows up to the second ones.
    public static Rect GetRect(float minWidth, float maxWidth, float minHeight, float maxHeight, params GUILayoutOption[] options) => Next(() => { var n = new Node { w = minWidth, minW = minWidth, maxW = maxWidth, h = minHeight, minH = minHeight, maxH = maxHeight, growW = maxWidth > minWidth, growH = maxHeight > minHeight }; Opt(n, options); return n; }).r;

    public static Rect GetRect(float minWidth, float maxWidth, float minHeight, float maxHeight, GUIStyle style, params GUILayoutOption[] options) => GetRect(minWidth, maxWidth, minHeight, maxHeight, options);

    /// A place as wide as there is room for, with this width for each height.
    public static Rect GetAspectRect(float aspect, params GUILayoutOption[] options) => Rect_(GUIContent.none, GUIStyle.none, [GUILayout.ExpandWidth(true), .. options], w => w / aspect);

    public static Rect GetRect(GUIContent content, GUIStyle style, params GUILayoutOption[] options)
    {
        return Rect_(content, style, options);
    }

    public static Rect GetLastRect()
    {
        if (Form.On) { Form.Now.Ask(); return default; }
        Node node = open.Peek();
        if (node.at <= 0 || node.at > node.kids.Count)
        {
            return default;
        }
        return node.kids[node.at - 1].r;
    }
}

public sealed partial class WebCamTexture : Texture
{
    public delegate void Frame(byte[] rgba, int w, int h, int turned, bool mirrored);

    public static Func<WebCamDevice[]> list;

    public static Func<string, int, int, float, Frame, IDisposable> open;

    private static readonly List<WebCamTexture> live = new List<WebCamTexture>();

    private IDisposable cam;

    private Texture2D pic;

    private readonly object gate = new object();

    private byte[] fresh;

    private int fw;

    private int fh;

    private int newAt = -1;

    private bool want;

    private bool paused;

    public static WebCamDevice[] devices => list?.Invoke() ?? Array.Empty<WebCamDevice>();

    public string deviceName { get; set; }

    public int requestedWidth { get; set; }

    public int requestedHeight { get; set; }

    public float requestedFPS { get; set; }

    public bool isPlaying
    {
        get
        {
            if (cam != null)
            {
                return !paused;
            }
            return false;
        }
    }

    public int videoRotationAngle { get; private set; }

    public bool videoVerticallyMirrored { get; private set; }

    public bool didUpdateThisFrame => newAt == Time.frameCount;

    public WebCamTexture(string device = "", int w = 640, int h = 480, int fps = 30)
    {
        deviceName = device;
        requestedWidth = w;
        requestedHeight = h;
        requestedFPS = fps;
        width = (height = 16);
        wrapMode = TextureWrapMode.Clamp;
        pic = Fresh(16, 16);
        live.Add(this);
    }

    public WebCamTexture(int requestedWidth, int requestedHeight, int requestedFPS = 30)
        : this("", requestedWidth, requestedHeight, requestedFPS)
    {
    }

    private static Texture2D Fresh(int w, int h)
    {
        return new Texture2D(w, h)
        {
            mipmaps = false,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
    }

    public void Play()
    {
        if (cam != null)
        {
            paused = false;
            return;
        }
        want = true;
        if (open == null)
        {
            Debug.LogWarning("There is no camera here");
            return;
        }
        Func<string, bool> allowed = Host.allowed;
        if (allowed != null && !allowed("android.permission.CAMERA") && Host.ask != null)
        {
            Host.ask("android.permission.CAMERA", (bool ok) =>
            {
                Host.Post(() =>
                {
                    if (ok && want)
                    {
                        Start();
                    }
                    else if (!ok)
                    {
                        Debug.LogWarning("The camera was not allowed");
                    }
                });
            });
        }
        else
        {
            Start();
        }
    }

    private void Start()
    {
        if (cam != null)
        {
            return;
        }
        try
        {
            cam = open(string.IsNullOrEmpty(deviceName) ? devices.FirstOrDefault().name : deviceName, requestedWidth, requestedHeight, requestedFPS, (byte[] d, int w, int h, int t, bool m) =>
            {
                lock (gate)
                {
                    fresh = d;
                    fw = w;
                    fh = h;
                    videoRotationAngle = t;
                    videoVerticallyMirrored = m;
                }
            });
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    public void Pause()
    {
        paused = true;
    }

    public void Stop()
    {
        want = false;
        cam?.Dispose();
        cam = null;
        paused = false;
    }

    internal static void StopAll()
    {
        foreach (WebCamTexture item in live)
        {
            item.Stop();
        }
        live.Clear();
    }

    private void Take()
    {
        lock (gate)
        {
            if (fresh == null || paused)
            {
                return;
            }
            if (fw != pic.width || fh != pic.height)
            {
                pic = Fresh(fw, fh);
                width = fw;
                height = fh;
            }
            pic.LoadRawTextureData(fresh);
            fresh = null;
        }
        pic.Apply();
        newAt = Time.frameCount;
        updateCount++;
    }

    internal static void Tick()
    {
        foreach (WebCamTexture item in live)
        {
            item.Take();
        }
    }

    internal override int Handle()
    {
        return pic.Handle();
    }

    public Color GetPixel(int x, int y)
    {
        return pic.GetPixel(x, y);
    }

    public Color[] GetPixels()
    {
        return pic.GetPixels();
    }

    public Color32[] GetPixels32(Color32[] colors = null)
    {
        Color32[] pixels = pic.GetPixels32();
        if (colors == null || colors.Length != pixels.Length)
        {
            return pixels;
        }
        pixels.CopyTo(colors, 0);
        return colors;
    }
}

public enum ShadowQuality
{
    Disable,
    HardOnly,
    All
}

public enum CustomRenderTextureUpdateMode
{
    OnLoad,
    Realtime,
    OnDemand
}

[AttributeUsage(AttributeTargets.Field)]
public sealed partial class GradientUsageAttribute(bool hdr) : PropertyAttribute
{
    public readonly bool hdr = hdr;
}

public enum SimulationMode
{
    FixedUpdate,
    Update,
    Script
}

[AttributeUsage(AttributeTargets.Class)]
public sealed class ExecuteInEditMode : Attribute
{
}

public struct ArticulationReducedSpace
{
    private float a;

    private float b;

    private float c;

    public int dofCount;

    public float this[int i]
    {
        readonly get
        {
            return i switch
            {
                0 => a, 
                1 => b, 
                2 => c, 
                _ => throw new IndexOutOfRangeException(), 
            };
        }
        set
        {
            switch (i)
            {
            case 0:
                a = value;
                break;
            case 1:
                b = value;
                break;
            case 2:
                c = value;
                break;
            default:
                throw new IndexOutOfRangeException();
            }
        }
    }

    public ArticulationReducedSpace(float x)
    {
        a = x;
        b = (c = 0f);
        dofCount = 1;
    }

    public ArticulationReducedSpace(float x, float y)
    {
        a = x;
        b = y;
        c = 0f;
        dofCount = 2;
    }

    public ArticulationReducedSpace(float x, float y, float z)
    {
        a = x;
        b = y;
        c = z;
        dofCount = 3;
    }
}

public struct HumanPose
{
    public Vector3 bodyPosition;

    public Quaternion bodyRotation;

    public float[] muscles;
}

[Serializable]
public sealed class GUIContent
{
    public string text = "";

    public string tooltip = "";

    public Texture image;

    public static readonly GUIContent none = new GUIContent("");

    public GUIContent()
    {
    }

    public GUIContent(string t)
    {
        text = t ?? "";
    }

    public GUIContent(string t, string tip)
    {
        text = t ?? "";
        tooltip = tip ?? "";
    }

    public GUIContent(Texture i)
    {
        image = i;
    }

    public GUIContent(string t, Texture i)
    {
        text = t ?? "";
        image = i;
    }

    public GUIContent(string t, Texture i, string tip)
    {
        text = t ?? "";
        image = i;
        tooltip = tip ?? "";
    }

    public GUIContent(GUIContent src)
    {
        text = src.text;
        image = src.image;
        tooltip = src.tooltip;
    }

    public static implicit operator GUIContent(string s)
    {
        return new GUIContent(s);
    }

    public static implicit operator GUIContent(Texture t)
    {
        return new GUIContent(t);
    }
}

public partial class AndroidJavaObject : IDisposable
{
    public static IJava bridge;

    internal object raw;

    internal string cls;

    internal static IJava B => bridge ?? throw new AndroidJavaException("Java can be called on an Android phone only");

    private string Cls => cls ?? Call<AndroidJavaObject>("getClass", Array.Empty<object>()).Call<string>("getName", Array.Empty<object>());

    internal AndroidJavaObject()
    {
    }

    public AndroidJavaObject(string className, params object[] args)
    {
        cls = className.Replace('/', '.');
        raw = B.New(cls, Down(args));
    }

    public static AndroidJavaObject Wrap(object raw)
    {
        if (raw != null)
        {
            return new AndroidJavaObject
            {
                raw = raw
            };
        }
        return null;
    }

    public object GetRawObject()
    {
        return raw;
    }

    internal static object[] Down(object[] a)
    {
        return (a ?? new object[1]).Select(Down).ToArray();
    }

    internal static object Down(object x)
    {
        if (!(x is AndroidJavaObject { raw: var obj }))
        {
            if (!(x is AndroidJavaProxy { Raw: var result }))
            {
                AndroidJavaRunnable androidJavaRunnable = x as AndroidJavaRunnable;
                if (androidJavaRunnable != null)
                {
                    return B.Proxy("java.lang.Runnable", (string n, object[] _) =>
                    {
                        if (n == "run")
                        {
                            androidJavaRunnable();
                        }
                        return (object)null;
                    });
                }
                return x;
            }
            return result;
        }
        if (obj == null)
        {
            throw new AndroidJavaException("A Java class was given where an object is needed");
        }
        return obj;
    }

    internal static T Up<T>(object r)
    {
        if (r == null)
        {
            return default;
        }
        if (r is T)
        {
            return (T)r;
        }
        if (typeof(T) == typeof(AndroidJavaObject) || typeof(T) == typeof(object))
        {
            return (T)(object)Wrap(r);
        }
        throw new AndroidJavaException("Java gave back " + r.GetType().Name + ", not " + typeof(T).Name);
    }

    public void Call(string methodName, params object[] args)
    {
        B.Call(raw ?? throw new ObjectDisposedException(cls), null, methodName, Down(args), typeof(void));
    }

    public T Call<T>(string methodName, params object[] args)
    {
        return Up<T>(B.Call(raw ?? throw new ObjectDisposedException(cls), null, methodName, Down(args), typeof(T)));
    }

    public void CallStatic(string methodName, params object[] args)
    {
        B.Call(null, Cls, methodName, Down(args), typeof(void));
    }

    public T CallStatic<T>(string methodName, params object[] args)
    {
        return Up<T>(B.Call(null, Cls, methodName, Down(args), typeof(T)));
    }

    public T Get<T>(string fieldName)
    {
        return Up<T>(B.Get(raw ?? throw new ObjectDisposedException(cls), null, fieldName, typeof(T)));
    }

    public void Set<T>(string fieldName, T val)
    {
        B.Set(raw ?? throw new ObjectDisposedException(cls), null, fieldName, Down(val));
    }

    public T GetStatic<T>(string fieldName)
    {
        return Up<T>(B.Get(null, Cls, fieldName, typeof(T)));
    }

    public void SetStatic<T>(string fieldName, T val)
    {
        B.Set(null, Cls, fieldName, Down(val));
    }

    public void Dispose()
    {
        (raw as IDisposable)?.Dispose();
        raw = null;
        GC.SuppressFinalize(this);
    }
}

public enum RootBasis
{
    Original,
    BodyOrientation
}

public enum UserAuthorization
{
    WebCam = 1,
    Microphone
}

public enum NormalsMode
{
    UnweightedLegacy,
    Unweighted,
    AreaWeighted,
    AngleWeighted,
    AreaAndAngleWeighted
}

public class AndroidJavaClass : AndroidJavaObject
{
    public AndroidJavaClass(string className)
    {
        cls = className.Replace('/', '.');
    }
}

public enum AnimatorRecorderMode
{
    Offline,
    Playback,
    Record
}

public enum ModelNormals
{
    Import,
    Calculate,
    None
}

public interface IJava
{
    object New(string cls, object[] a);

    object Call(object on, string cls, string name, object[] a, Type want);

    object Get(object on, string cls, string name, Type want);

    void Set(object on, string cls, string name, object v);

    object Proxy(string iface, Func<string, object[], object> on);

    void RunOnUi(Action a);
}

public enum CubemapFace
{
    Unknown = -1,
    PositiveX,
    NegativeX,
    PositiveY,
    NegativeY,
    PositiveZ,
    NegativeZ
}

public enum TextureWrapChoice
{
    Repeat,
    Clamp,
    Mirror,
    PerAxis
}

public sealed partial class Texture3D : Texture
{
    private readonly byte[] px;

    private int id;

    private int epoch;

    private int stamp = 1;

    private int sent;

    public int depth { get; }

    public Texture3D(int w, int h, int d, TextureFormat textureFormat = TextureFormat.RGBA32, bool mipChain = false)
    {
        width = w;
        height = h;
        depth = d;
        px = new byte[w * h * d * 4];
    }

    public void SetPixels(Color[] colors)
    {
        for (int i = 0; i < colors.Length && i * 4 < px.Length; i++)
        {
            Color32 color = colors[i];
            px[i * 4] = color.r;
            px[i * 4 + 1] = color.g;
            px[i * 4 + 2] = color.b;
            px[i * 4 + 3] = color.a;
        }
    }

    public Color[] GetPixels()
    {
        Color[] array = new Color[px.Length / 4];
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = new Color32(px[i * 4], px[i * 4 + 1], px[i * 4 + 2], px[i * 4 + 3]);
        }
        return array;
    }

    public void SetPixel(int x, int y, int z, Color c)
    {
        Color32 color = c;
        int num = ((z * height + y) * width + x) * 4;
        px[num] = color.r;
        px[num + 1] = color.g;
        px[num + 2] = color.b;
        px[num + 3] = color.a;
    }

    public Color GetPixel(int x, int y, int z)
    {
        int num = ((z * height + y) * width + x) * 4;
        return new Color32(px[num], px[num + 1], px[num + 2], px[num + 3]);
    }

    public void Apply(bool updateMipmaps = false)
    {
        stamp++;
    }

    internal override int Handle()
    {
        return 0;
    }

    GL.Owned own;

    internal int Volume()
    {
        if (epoch == GL.epoch && sent == stamp)
        {
            return id;
        }
        if (epoch != GL.epoch)
        {
            id = GL.NewTexture(ref own);
        }
        epoch = GL.epoch;
        sent = stamp;
        GL.BindTex(20, 32879, id);
        GL.TexVolume(32879, width, height, depth, px);
        int v = ((filterMode == FilterMode.Point) ? 9728 : 9729);
        int v2;
        if (wrapMode == TextureWrapMode.Clamp)
        {
            v2 = 33071;
        }
        else
        {
            v2 = ((wrapMode == TextureWrapMode.Mirror) ? 33648 : 10497);
        }
        GL.Param(32879, 10241, v);
        GL.Param(32879, 10240, v);
        GL.Param(32879, 10242, v2);
        GL.Param(32879, 10243, v2);
        GL.Param(32879, 32882, v2);
        GL.BindTex(20, 32879, 0);
        return id;
    }
}



[Serializable]
public sealed class ClipCurve
{
    public string name = "Curve";

    public AnimationCurve curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
}

public enum LightRenderMode
{
    Auto,
    ForcePixel,
    ForceVertex
}

public sealed partial class BillboardRenderer : Renderer
{
    private Material mat;

    private Mesh quad;

    private int shown = -1;

    [Show]
    public Texture2D sheet { get; set; }

    [Show]
    [Min(1f)]
    [Tooltip("Views around the thing, side by side in the picture")]
    public int views { get; set; } = 1;

    [Show]
    [Min(0.01f)]
    public float width { get; set; } = 1f;

    [Show]
    [Min(0.01f)]
    public float height { get; set; } = 2f;

    [Show]
    public float bottom { get; set; }

    [Show]
    public bool standUpright { get; set; } = true;

    internal override Mesh DrawMesh
    {
        get
        {
            if (quad == null)
            {
                quad = new Mesh
                {
                    name = "Billboard"
                };
            }
            int num = Math.Max(1, views);
            Vector3 p = ((Camera.main != null) ? Camera.main.transform.position : Vector3.back);
            Vector3? eyeNow = RenderPipeline.eyeNow;
            if (eyeNow.HasValue)
            {
                Vector3 valueOrDefault = eyeNow.GetValueOrDefault();
                p = valueOrDefault;
            }
            Vector3 vector = transform.InverseTransformPoint(p);
            float num2 = MathF.Atan2(vector.x, vector.z);
            int num3 = ((int)MathF.Round(num2 / ((float)Math.PI * 2f) * (float)num) % num + num) % num;
            Vector3 vector2 = new Vector3(MathF.Sin(num2), 0f, MathF.Cos(num2));
            Vector3 vector3 = new Vector3(vector2.z, 0f, 0f - vector2.x) * ((0f - width) * 0.5f);
            Vector3 vector4 = Vector3.up;
            if (!standUpright)
            {
                Vector3 normalized = Vector3.Cross(vector.normalized, vector3).normalized;
                vector4 = ((normalized.y < 0f) ? (-normalized) : normalized);
            }
            Vector3 vector5 = Vector3.up * bottom;
            quad.rawVertices = new Vector3[4]
            {
                vector5 - vector3,
                vector5 + vector3,
                vector5 + vector3 + vector4 * height,
                vector5 - vector3 + vector4 * height
            };
            quad.rawNormals = new Vector3[4] { vector2, vector2, vector2, vector2 };
            quad.rawTangents = new Vector4[4]
            {
                new Vector4(vector3.x, 0f, vector3.z, 1f),
                new Vector4(vector3.x, 0f, vector3.z, 1f),
                new Vector4(vector3.x, 0f, vector3.z, 1f),
                new Vector4(vector3.x, 0f, vector3.z, 1f)
            };
            quad.rawUv = new Vector2[4]
            {
                new Vector2((float)num3 / (float)num, 0f),
                new Vector2(((float)num3 + 1f) / (float)num, 0f),
                new Vector2(((float)num3 + 1f) / (float)num, 1f),
                new Vector2((float)num3 / (float)num, 1f)
            };
            if (shown < 0)
            {
                shown = 1;
                quad.triangles = new int[6] { 0, 2, 1, 0, 3, 2 };
            }
            quad.bounds = Box;
            if (sharedMaterial == null || (object)sharedMaterial == mat)
            {
                if ((object)mat == null)
                {
                    mat = new Material
                    {
                        name = "Billboard",
                        surface = SurfaceType.Cutout,
                        doubleSided = true,
                        smoothness = 0f
                    };
                }
                mat.mainTexture = sheet;
                sharedMaterial = mat;
            }
            return quad;
        }
    }

    private Bounds Box => new Bounds(Vector3.up * (bottom + height / 2f), new Vector3(width, height, width));

    public override Bounds bounds => Box.Transformed(transform.localToWorldMatrix);
}

public sealed partial class HumanPoseHandler : IDisposable
{
    private readonly Avatar av;

    private readonly HumanRig rig;

    private readonly Transform root;

    private readonly Transform[] t;

    public HumanPoseHandler(Avatar avatar, Transform root)
    {
        av = avatar;
        this.root = root;
        if (!av.isHuman)
        {
            throw new ArgumentException("The avatar is not a humanoid");
        }
        rig = av.Rig();
        t = av.bones.Select((Avatar.Bone b) => root.Find(b.path)).ToArray();
    }

    public void Dispose()
    {
    }

    private void Read()
    {
        for (int i = 0; i < t.Length; i++)
        {
            if (t[i] != null)
            {
                rig.lp[i] = t[i].localPosition;
                rig.lr[i] = t[i].localRotation;
                rig.ls[i] = t[i].localScale;
            }
        }
    }

    public void GetHumanPose(ref HumanPose humanPose)
    {
        Read();
        rig.Solve();
        rig.Normalise();
        ref float[] muscles = ref humanPose.muscles;
        if (muscles == null)
        {
            muscles = new float[HumanTrait.MuscleCount];
        }
        humanPose.bodyPosition = rig.hips;
        humanPose.bodyRotation = rig.norm[0];
        Span<float> deg = stackalloc float[3];
        for (int i = 0; i < rig.bones.Length; i++)
        {
            HumanBodyBones b = Enum.Parse<HumanBodyBones>(rig.bones[i]);
            int[] array = HumanTrait.Of(b);
            HumanTrait.Angles(b, av.ToBody(rig.norm[i]), deg);
            for (int j = 0; j < array.Length; j++)
            {
                HumanTrait.Muscle muscle = HumanTrait.all[array[j]];
                humanPose.muscles[array[j]] = ((deg[j] >= 0f) ? (deg[j] / muscle.max) : (deg[j] / (0f - muscle.min)));
            }
        }
    }

    public void SetHumanPose(ref HumanPose humanPose)
    {
        Read();
        float[] m = humanPose.muscles;
        Quaternion br = humanPose.bodyRotation;
        if (br.x == 0f && br.y == 0f && br.z == 0f && br.w == 0f)
        {
            br = Quaternion.identity;
        }
        rig.Pose((int r) => (r != 0) ? av.FromMuscles(rig.bones[r], m) : br, humanPose.bodyPosition, move: true, upper: false);
        for (int num = 0; num < t.Length; num++)
        {
            if (t[num] != null)
            {
                t[num].localPosition = rig.lp[num];
                t[num].localRotation = rig.lr[num];
            }
        }
    }
}

public enum GateFitMode
{
    None,
    Vertical,
    Horizontal,
    Fill,
    Overscan
}

public sealed class LocationService
{
    public static Action<float, float> start;

    public static Action stop;

    public bool isEnabledByUser => Host.allowed?.Invoke("android.permission.ACCESS_FINE_LOCATION") ?? false;

    public LocationServiceStatus status { get; set; }

    public LocationInfo lastData { get; set; }

    public void Start(float desiredAccuracyInMeters = 10f, float updateDistanceInMeters = 10f)
    {
        if (start == null)
        {
            status = LocationServiceStatus.Failed;
            return;
        }
        status = LocationServiceStatus.Initializing;
        if (isEnabledByUser || Host.ask == null)
        {
            Go();
            return;
        }
        Host.ask("android.permission.ACCESS_FINE_LOCATION", (bool ok) =>
        {
            Host.Post(() =>
            {
                if (ok)
                {
                    Go();
                }
                else
                {
                    status = LocationServiceStatus.Failed;
                }
            });
        });
        void Go()
        {
            start(desiredAccuracyInMeters, updateDistanceInMeters);
        }
    }

    public void Stop()
    {
        stop?.Invoke();
        status = LocationServiceStatus.Stopped;
    }
}

public static partial class Graphics
{
    internal struct Shot
    {
        public float tint;

        /// Many copies at once, or null for a single one.
        public Crowd crowd;

        public Mesh mesh;

        public int sub;

        public int layer;

        public Material mat;

        public Matrix4x4 m;

        public Camera cam;

        public bool cast;

        public bool only;

        public bool receive;
    }

    internal static readonly List<Shot> shots = new List<Shot>();

    private static int made;

    internal static Material now;

    public static RenderTexture activeRenderTexture
    {
        get
        {
            return RenderTexture.active;
        }
        set
        {
            RenderTexture.active = value;
        }
    }

    private static Material Dress(Material m, MaterialPropertyBlock b, out float tint)
    {
        tint = 0f;
        if (m == null)
        {
            m = Material.Default;
        }
        if (b == null || b.isEmpty)
        {
            return m;
        }
        if (b.Tint(m, out tint))
        {
            return m;
        }
        Material material = m.Twin(null);
        b.On(material);
        return material;
    }

    public static void DrawMesh(Mesh mesh, Matrix4x4 matrix, Material material, int layer, Camera camera = null, int submeshIndex = 0, MaterialPropertyBlock properties = null, ShadowCastingMode castShadows = ShadowCastingMode.On, bool receiveShadows = true)
    {
        if (mesh != null)
        {
            shots.Add(new Shot
            {
                mesh = mesh,
                sub = submeshIndex,
                layer = layer,
                mat = Dress(material, properties, out float tint),
                tint = tint,
                m = matrix,
                cam = camera,
                cast = (castShadows != ShadowCastingMode.Off),
                only = (castShadows == ShadowCastingMode.ShadowsOnly),
                receive = receiveShadows
            });
        }
    }

    public static void DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Material material, int layer, Camera camera = null, int submeshIndex = 0, MaterialPropertyBlock properties = null)
    {
        DrawMesh(mesh, Matrix4x4.TRS(position, rotation, Vector3.one), material, layer, camera, submeshIndex, properties);
    }

    public static void DrawMesh(Mesh mesh, Matrix4x4 matrix, Material material, int layer, Camera camera, int submeshIndex, MaterialPropertyBlock properties, bool castShadows, bool receiveShadows = true)
    {
        DrawMesh(mesh, matrix, material, layer, camera, submeshIndex, properties, castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows);
    }

    public static void DrawMeshInstanced(Mesh mesh, int submeshIndex, Material material, Matrix4x4[] matrices, int count = -1, MaterialPropertyBlock properties = null, ShadowCastingMode castShadows = ShadowCastingMode.On, bool receiveShadows = true, int layer = 0, Camera camera = null)
    {
        Material mat2 = Dress(material, properties, out float tint);
        var many = properties?.Colours();
        if (count < 0)
        {
            count = matrices.Length;
        }
        if (count >= Crowd.Least && Crowd.Fits(mesh, mat2))
        {
            var c = Crowd.Lend(count);
            for (int i = 0; i < count; i++)
            {
                c.Add(in matrices[i], many != null && i < many.Length ? MaterialPropertyBlock.Pack(many[i]) : tint);
            }
            DrawCrowd(mesh, submeshIndex, mat2, c, castShadows, receiveShadows, layer, camera);
            return;
        }
        for (int i = 0; i < count; i++)
        {
            shots.Add(new Shot
            {
                mesh = mesh,
                sub = submeshIndex,
                layer = layer,
                mat = mat2,
                tint = many != null && i < many.Length ? MaterialPropertyBlock.Pack(many[i]) : tint,
                m = matrices[i],
                cam = camera,
                cast = (castShadows != ShadowCastingMode.Off),
                only = (castShadows == ShadowCastingMode.ShadowsOnly),
                receive = receiveShadows
            });
        }
    }

    /// Draws the copies together. They must stay as they are until the next picture.
    internal static void DrawCrowd(Mesh mesh, int sub, Material mat, Crowd c, ShadowCastingMode cast, bool receive, int layer, Camera cam = null)
    {
        if (c.n > 0) shots.Add(new Shot { crowd = c, mesh = mesh, sub = sub, layer = layer, mat = mat, m = Matrix4x4.identity, cam = cam, cast = cast != ShadowCastingMode.Off, only = cast == ShadowCastingMode.ShadowsOnly, receive = receive });
    }

    public static void DrawMeshInstanced(Mesh mesh, int submeshIndex, Material material, List<Matrix4x4> matrices, MaterialPropertyBlock properties = null, ShadowCastingMode castShadows = ShadowCastingMode.On, bool receiveShadows = true, int layer = 0, Camera camera = null)
    {
        DrawMeshInstanced(mesh, submeshIndex, material, matrices.ToArray(), matrices.Count, properties, castShadows, receiveShadows, layer, camera);
    }

    public static void RenderMesh(in RenderParams p, Mesh mesh, int sub, Matrix4x4 m)
    {
        DrawMesh(mesh, m, p.material, p.layer, p.camera, sub, p.matProps, p.shadowCastingMode, p.receiveShadows);
    }

    public static void RenderMeshInstanced(in RenderParams p, Mesh mesh, int sub, Matrix4x4[] m, int count = -1, int start = 0)
    {
        DrawMeshInstanced(mesh, sub, p.material, (start == 0) ? m : m[start..], count, p.matProps, p.shadowCastingMode, p.receiveShadows, p.layer, p.camera);
    }

    public static void SetRenderTarget(RenderTexture rt)
    {
        RenderTexture.active = rt;
    }

    public static void Blit(Texture source, RenderTexture dest)
    {
        RenderPipeline.Copy(source, dest ?? RenderTexture.active, null, new Vector4(1f, 1f, 0f));
    }

    public static void Blit(Texture source, RenderTexture dest, Vector2 scale, Vector2 offset)
    {
        RenderPipeline.Copy(source, dest ?? RenderTexture.active, null, new Vector4(scale.x, scale.y, offset.x, offset.y));
    }

    public static void Blit(Texture source, RenderTexture dest, Material mat, int pass = -1)
    {
        RenderPipeline.Copy(source, dest ?? RenderTexture.active, mat, new Vector4(1f, 1f, 0f), pass);
    }

    public static void Blit(Texture source, Material mat, int pass = -1)
    {
        Blit(source, null, mat, pass);
    }

    public static void CopyTexture(Texture src, Texture b)
    {
        if (b is RenderTexture dst)
        {
            RenderPipeline.Copy(src, dst, null, new Vector4(1f, 1f, 0f));
        }
        else if (src is Texture2D texture2D && b is Texture2D texture2D2 && texture2D.width == texture2D2.width && texture2D.height == texture2D2.height)
        {
            texture2D2.SetPixels(texture2D.GetPixels());
            texture2D2.Apply();
        }
        else if (src is RenderTexture renderTexture && b is Texture2D texture2D3)
        {
            RenderTexture active = RenderTexture.active;
            RenderTexture.active = renderTexture;
            texture2D3.ReadPixels(new Rect(0f, 0f, renderTexture.width, renderTexture.height), 0, 0);
            texture2D3.Apply();
            RenderTexture.active = active;
        }
    }

    public static void DrawMeshNow(Mesh mesh, Matrix4x4 matrix)
    {
        DrawMeshNow(mesh, matrix, 0);
    }

    public static void DrawMeshNow(Mesh mesh, Matrix4x4 matrix, int materialIndex)
    {
        DrawMesh(mesh, matrix, now, 0, null, materialIndex);
    }

    public static void DrawMeshNow(Mesh mesh, Vector3 position, Quaternion rotation)
    {
        DrawMeshNow(mesh, Matrix4x4.TRS(position, rotation, Vector3.one));
    }

    public static void DrawTexture(Rect screenRect, Texture texture)
    {
        GUI.DrawTexture(screenRect, texture);
    }

    public static void ExecuteCommandBuffer(CommandBuffer buffer)
    {
        RenderPipeline.Execute(buffer);
    }
}

internal static class MeshTools
{
    private struct Quad
    {
        private double a;

        private double b;

        private double c;

        private double d;

        private double e;

        private double f;

        private double g;

        private double h;

        private double i;

        private double j;

        public void Add(Vector3 n, float d0, double w)
        {
            double num = n.x;
            double num2 = n.y;
            double num3 = n.z;
            double num4 = d0;
            a += w * num * num;
            b += w * num * num2;
            c += w * num * num3;
            d += w * num * num4;
            e += w * num2 * num2;
            f += w * num2 * num3;
            g += w * num2 * num4;
            h += w * num3 * num3;
            i += w * num3 * num4;
            j += w * num4 * num4;
        }

        public void Add(in Quad q)
        {
            a += q.a;
            b += q.b;
            c += q.c;
            d += q.d;
            e += q.e;
            f += q.f;
            g += q.g;
            h += q.h;
            i += q.i;
            j += q.j;
        }

        public readonly double At(Vector3 p)
        {
            double num = p.x;
            double num2 = p.y;
            double num3 = p.z;
            return Math.Abs(a * num * num + 2.0 * b * num * num2 + 2.0 * c * num * num3 + 2.0 * d * num + e * num2 * num2 + 2.0 * f * num2 * num3 + 2.0 * g * num2 + h * num3 * num3 + 2.0 * i * num3 + j);
        }
    }

    private static T[] Pick<T>(T[] a, int[] src)
    {
        if (a == null || a.Length == 0)
        {
            return a;
        }
        T[] array = new T[src.Length];
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = a[src[i]];
        }
        return array;
    }

    private static ModelData.Geo From(ModelData.Geo g, int[] src, List<(int, int[])> parts, Vector3[] n = null)
    {
        return new ModelData.Geo
        {
            name = g.name,
            v = Pick(g.v, src),
            n = (n ?? Pick(g.n, src)),
            tan = ((n != null) ? null : Pick(g.tan, src)),
            uv = Pick(g.uv, src),
            uv2 = Pick(g.uv2, src),
            col = Pick(g.col, src),
            w = Pick(g.w, src),
            skin = g.skin,
            parts = parts,
            shapes = g.shapes.Select((ModelData.Shape s) => new ModelData.Shape
            {
                name = s.name,
                id = s.id,
                weight = s.weight,
                dv = Pick(s.dv, src),
                dn = Pick(s.dn, src)
            }).ToList()
        };
    }

    private static int[] Places(Vector3[] v)
    {
        Dictionary<Vector3, int> dictionary = new Dictionary<Vector3, int>(v.Length);
        int[] array = new int[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            ref int valueRefOrAddDefault = ref CollectionsMarshal.GetValueRefOrAddDefault(dictionary, v[i], out var exists);
            if (!exists)
            {
                valueRefOrAddDefault = i;
            }
            array[i] = valueRefOrAddDefault;
        }
        return array;
    }

    public static ModelData.Geo Unweld(ModelData.Geo g)
    {
        List<int> list = new List<int>();
        List<(int, int[])> list2 = new List<(int, int[])>();
        foreach (var part in g.parts)
        {
            int item = part.mat;
            int[] item2 = part.tri;
            int[] array = new int[item2.Length];
            for (int i = 0; i < item2.Length; i++)
            {
                array[i] = list.Count;
                list.Add(item2[i]);
            }
            list2.Add((item, array));
        }
        return From(g, list.ToArray(), list2);
    }

    public static ModelData.Geo Weld(ModelData.Geo g)
    {
        Dictionary<(Vector3, Vector3, Vector2, Vector2, Color, BoneWeight), int> dictionary = new Dictionary<(Vector3, Vector3, Vector2, Vector2, Color, BoneWeight), int>();
        int[] to = new int[g.v.Length];
        List<int> list = new List<int>();
        for (int i = 0; i < to.Length; i++)
        {
            if (g.shapes.Count > 0)
            {
                to[i] = i;
                list.Add(i);
                continue;
            }
            (Vector3, Vector3, Vector2, Vector2, Color, BoneWeight) key = (g.v[i], At<Vector3>(g.n, i), At<Vector2>(g.uv, i), At<Vector2>(g.uv2, i), At<Color>(g.col, i), At<BoneWeight>(g.w, i));
            if (!dictionary.TryGetValue(key, out var value))
            {
                value = (dictionary[key] = list.Count);
                list.Add(i);
            }
            to[i] = value;
        }
        if (list.Count != g.v.Length)
        {
            return From(g, list.ToArray(), g.parts.Select(((int mat, int[] tri) p) => (mat: p.mat, p.tri.Select((int num) => to[num]).ToArray())).ToList());
        }
        return g;
        static T At<T>(T[] a, int num)
        {
            if (a == null || num >= a.Length)
            {
                return default;
            }
            return a[num];
        }
    }

    public static ModelData.Geo Normals(ModelData.Geo g, float angle, NormalsMode mode, bool hard = false)
    {
        int[] array = Places(g.v);
        int[] tris = g.parts.SelectMany(((int mat, int[] tri) p) => p.tri).ToArray();
        int num = tris.Length / 3;
        Vector3[] array2 = new Vector3[num];
        float[] array3 = new float[num];
        List<int>[] array4 = new List<int>[g.v.Length];
        for (int num2 = 0; num2 < num; num2++)
        {
            Vector3 vector = g.v[tris[num2 * 3]];
            Vector3 vector2 = g.v[tris[num2 * 3 + 1]];
            Vector3 vector3 = Vector3.Cross(rhs: g.v[tris[num2 * 3 + 2]] - vector, lhs: vector2 - vector);
            array3[num2] = vector3.magnitude;
            array2[num2] = ((array3[num2] > 1E-14f) ? (vector3 / array3[num2]) : Vector3.zero);
            for (int num3 = 0; num3 < 3; num3++)
            {
                List<int>[] array5 = array4;
                int num4 = array[tris[num2 * 3 + num3]];
                (array5[num4] ?? (array5[num4] = new List<int>(6))).Add(num2 * 3 + num3);
            }
        }
        float num5 = MathF.Cos(Mathf.Clamp(angle, 0f, 180f) * ((float)Math.PI / 180f)) - 0.0001f;
        if (angle >= 179.9f)
        {
            num5 = -2f;
        }
        Dictionary<(int, Vector3), int> dictionary = new Dictionary<(int, Vector3), int>();
        List<int> list = new List<int>();
        List<Vector3> list2 = new List<Vector3>();
        int[] array6 = new int[tris.Length];
        for (int num6 = 0; num6 < tris.Length; num6++)
        {
            int num7 = num6 / 3;
            Vector3 vector4 = Vector3.zero;
            if (hard)
            {
                vector4 = array2[num7];
            }
            else
            {
                foreach (int item2 in array4[array[tris[num6]]])
                {
                    int num8 = item2 / 3;
                    if (num8 == num7 || !(Vector3.Dot(array2[num7], array2[num8]) < num5))
                    {
                        float num9;
                        switch (mode)
                        {
                        case NormalsMode.UnweightedLegacy:
                        case NormalsMode.AreaWeighted:
                            num9 = array3[num8];
                            break;
                        case NormalsMode.AngleWeighted:
                            num9 = Corner(item2);
                            break;
                        case NormalsMode.AreaAndAngleWeighted:
                            num9 = array3[num8] * Corner(item2);
                            break;
                        default:
                            num9 = 1f;
                            break;
                        }
                        float num10 = num9;
                        vector4 += array2[num8] * num10;
                    }
                }
            }
            vector4 = ((vector4.sqrMagnitude > 1E-20f) ? vector4.normalized : Vector3.up);
            vector4 = new Vector3(MathF.Round(vector4.x * 2048f) / 2048f, MathF.Round(vector4.y * 2048f) / 2048f, MathF.Round(vector4.z * 2048f) / 2048f);
            (int, Vector3) key = (tris[num6], vector4);
            if (!dictionary.TryGetValue(key, out var value))
            {
                value = (dictionary[key] = list.Count);
                list.Add(tris[num6]);
                list2.Add(vector4.normalized);
            }
            array6[num6] = value;
        }
        List<(int, int[])> list3 = new List<(int, int[])>();
        int num11 = 0;
        foreach (var (item, array7) in g.parts)
        {
            list3.Add((item, array6[num11..(num11 + array7.Length)]));
            num11 += array7.Length;
        }
        return From(g, list.ToArray(), list3, list2.ToArray());
        float Corner(int i)
        {
            int num12 = i / 3;
            int num13 = i % 3;
            Vector3 vector5 = g.v[tris[i]];
            Vector3 vector6 = g.v[tris[num12 * 3 + (num13 + 1) % 3]];
            return Vector3.Angle(to: g.v[tris[num12 * 3 + (num13 + 2) % 3]] - vector5, from: vector6 - vector5);
        }
    }

    public static void ShapeNormals(ModelData.Geo g)
    {
        if (g.n == null)
        {
            return;
        }
        Vector3[] array = All(g.v);
        foreach (ModelData.Shape shape in g.shapes)
        {
            Vector3[] array2 = new Vector3[g.v.Length];
            for (int i = 0; i < array2.Length; i++)
            {
                array2[i] = g.v[i] + shape.dv[i];
            }
            Vector3[] array3 = All(array2);
            shape.dn = new Vector3[array2.Length];
            for (int j = 0; j < array2.Length; j++)
            {
                shape.dn[j] = Quaternion.FromToRotation(array[j], array3[j]) * g.n[j] - g.n[j];
            }
        }
        Vector3[] All(Vector3[] v)
        {
            Vector3[] array4 = new Vector3[v.Length];
            int[] array5 = Places(g.v);
            foreach (var part in g.parts)
            {
                int[] item = part.tri;
                for (int k = 0; k + 2 < item.Length; k += 3)
                {
                    Vector3 vector = Vector3.Cross(v[item[k + 1]] - v[item[k]], v[item[k + 2]] - v[item[k]]);
                    for (int l = 0; l < 3; l++)
                    {
                        array4[array5[item[k + l]]] += vector;
                    }
                }
            }
            for (int m = 0; m < array4.Length; m++)
            {
                array4[m] = array4[array5[m]].normalized;
            }
            return array4;
        }
    }

    private static int[] Order(int[] t, int verts)
    {
        int num = t.Length / 3;
        if (num < 32)
        {
            return t;
        }
        int[] array = new int[verts];
        foreach (int num2 in t)
        {
            array[num2]++;
        }
        int[] array2 = new int[verts + 1];
        for (int j = 0; j < verts; j++)
        {
            array2[j + 1] = array2[j] + array[j];
        }
        int[] array3 = new int[t.Length];
        int[] array4 = (int[])array2.Clone();
        for (int k = 0; k < num; k++)
        {
            for (int l = 0; l < 3; l++)
            {
                array3[array4[t[k * 3 + l]]++] = k;
            }
        }
        int[] array5 = new int[verts];
        bool[] array6 = new bool[num];
        Stack<int> stack = new Stack<int>();
        int[] array7 = new int[t.Length];
        int num3 = 0;
        int num4 = 25;
        int num5 = 0;
        int num6 = t[0];
        List<int> list = new List<int>();
        while (num6 >= 0)
        {
            list.Clear();
            for (int m = array2[num6]; m < array2[num6 + 1]; m++)
            {
                int num7 = array3[m];
                if (array6[num7])
                {
                    continue;
                }
                array6[num7] = true;
                for (int n = 0; n < 3; n++)
                {
                    int num8 = t[num7 * 3 + n];
                    array7[num3++] = num8;
                    stack.Push(num8);
                    list.Add(num8);
                    array[num8]--;
                    if (num4 - array5[num8] > 24)
                    {
                        array5[num8] = num4++;
                    }
                }
            }
            int num9 = -1;
            int num10 = -1;
            foreach (int item in list)
            {
                if (array[item] > 0)
                {
                    int num11 = 0;
                    if (num4 - array5[item] + 2 * array[item] <= 24)
                    {
                        num11 = num4 - array5[item];
                    }
                    if (num11 > num10)
                    {
                        num10 = num11;
                        num9 = item;
                    }
                }
            }
            if (num9 < 0)
            {
                int result;
                while (stack.TryPop(out result))
                {
                    if (array[result] > 0)
                    {
                        num9 = result;
                        break;
                    }
                }
                while (num9 < 0 && num5 < verts)
                {
                    if (array[num5] > 0)
                    {
                        num9 = num5;
                    }
                    num5++;
                }
            }
            num6 = num9;
        }
        return array7;
    }

    public static ModelData.Geo Optimize(ModelData.Geo g, MeshOptimizationFlags how)
    {
        List<(int mat, int[] tri)> list;
        switch (how)
        {
        case MeshOptimizationFlags.Nothing:
            return g;
        default:
            list = g.parts.Select(((int mat, int[] tri) p) => (mat: p.mat, Order(p.tri, g.v.Length))).ToList();
            break;
        case MeshOptimizationFlags.VertexOrder:
            list = g.parts;
            break;
        }
        List<(int, int[])> list2 = list;
        if (how == MeshOptimizationFlags.PolygonOrder)
        {
            return new ModelData.Geo
            {
                name = g.name,
                v = g.v,
                n = g.n,
                tan = g.tan,
                uv = g.uv,
                uv2 = g.uv2,
                col = g.col,
                w = g.w,
                skin = g.skin,
                shapes = g.shapes,
                parts = list2
            };
        }
        int[] to = new int[g.v.Length];
        Array.Fill(to, -1);
        List<int> src = new List<int>(g.v.Length);
        List<(int, int[])> parts = list2.Select(((int mat, int[]) p) => (p.mat, p.Item2.Select((int i) =>
        {
            if (to[i] < 0)
            {
                to[i] = src.Count;
                src.Add(i);
            }
            return to[i];
        }).ToArray())).ToList();
        return From(g, src.ToArray(), parts);
    }

    public static List<(int mat, int[] tri)> Simplify(ModelData.Geo g, List<(int mat, int[] tri)> from, float keep)
    {
        int[] at = Places(g.v);
        List<(int mat, int[] tri)> parts = from.Select(((int mat, int[] tri) p) => (mat: p.mat, tri: (int[])p.tri.Clone())).ToList();
        int num = parts.Sum(((int mat, int[] tri) p) => p.tri.Length / 3);
        int num2 = Math.Max(4, (int)((float)num * keep));
        int num3 = g.v.Length;
        int[] array = new int[num3];
        bool[] array2 = new bool[num3];
        int value;
        foreach (var item18 in parts)
        {
            int[] item = item18.tri;
            for (value = 0; value < item.Length; value++)
            {
                int num4 = item[value];
                if (!array2[num4])
                {
                    array2[num4] = true;
                    array[at[num4]]++;
                }
            }
        }
        Quad[] q = new Quad[num3];
        Planes();
        for (int num5 = 0; num5 < 40; num5++)
        {
            if (num <= num2)
            {
                break;
            }
            Dictionary<(int, int), int> dictionary = new Dictionary<(int, int), int>();
            foreach (var item19 in parts)
            {
                int[] item2 = item19.tri;
                for (int num6 = 0; num6 < item2.Length; num6 += 3)
                {
                    for (int num7 = 0; num7 < 3; num7++)
                    {
                        (int, int) key = (at[item2[num6 + num7]], at[item2[num6 + (num7 + 1) % 3]]);
                        dictionary[key] = dictionary.GetValueOrDefault(key) + 1;
                    }
                }
            }
            HashSet<int> hashSet = new HashSet<int>();
            (int, int) key2;
            foreach (KeyValuePair<(int, int), int> item20 in dictionary)
            {
                item20.Deconstruct(out key2, out value);
                var (num8, num9) = key2;
                if (!dictionary.ContainsKey((num9, num8)))
                {
                    hashSet.Add(num8);
                    hashSet.Add(num9);
                }
            }
            List<(int, int)>[] array3 = new List<(int, int)>[num3];
            for (int num10 = 0; num10 < parts.Count; num10++)
            {
                for (int num11 = 0; num11 < parts[num10].tri.Length; num11 += 3)
                {
                    for (int num12 = 0; num12 < 3; num12++)
                    {
                        List<(int, int)>[] array4 = array3;
                        value = at[parts[num10].tri[num11 + num12]];
                        (array4[value] ?? (array4[value] = new List<(int, int)>(6))).Add((num10, num11));
                    }
                }
            }
            List<(double, int, int)> list = new List<(double, int, int)>(dictionary.Count);
            foreach (KeyValuePair<(int, int), int> item21 in dictionary)
            {
                item21.Deconstruct(out key2, out value);
                (int, int) tuple2 = key2;
                int item3 = tuple2.Item1;
                int item4 = tuple2.Item2;
                (int, int)[] array5 = new (int, int)[2]
                {
                    (item3, item4),
                    (item4, item3)
                };
                for (value = 0; value < array5.Length; value++)
                {
                    var (num13, num14) = array5[value];
                    if ((num13 != item3 || num13 <= num14 || !dictionary.ContainsKey((num14, num13))) && (!hashSet.Contains(num13) || (hashSet.Contains(num14) && (!dictionary.ContainsKey((num14, num13)) || !dictionary.ContainsKey((num13, num14))))) && array[num13] <= 2 && (array[num13] != 2 || array[num14] >= 2))
                    {
                        Quad quad = q[num13];
                        quad.Add(in q[num14]);
                        list.Add((quad.At(g.v[num14]) + 1E-12 * (double)(g.v[num13] - g.v[num14]).sqrMagnitude, num13, num14));
                    }
                }
            }
            list.Sort(((double c, int u, int v) x, (double c, int u, int v) y) => x.c.CompareTo(y.c));
            bool[] array6 = new bool[num3];
            int num15 = 0;
            int num16 = Math.Max(1, num - num2);
            int num17 = Math.Max(8, list.Count / 3);
            foreach (var item22 in list)
            {
                int item5 = item22.Item2;
                int item6 = item22.Item3;
                if (num15 >= num16 || num17-- <= 0)
                {
                    break;
                }
                if (array6[item5] || array6[item6])
                {
                    continue;
                }
                Dictionary<int, int> dictionary2 = new Dictionary<int, int>(3);
                bool flag = true;
                foreach (var item23 in array3[item5])
                {
                    int item7 = item23.Item1;
                    int item8 = item23.Item2;
                    int[] item9 = parts[item7].tri;
                    int num18 = -1;
                    int num19 = -1;
                    for (int num20 = 0; num20 < 3; num20++)
                    {
                        if (at[item9[item8 + num20]] == item5)
                        {
                            num18 = item9[item8 + num20];
                        }
                        else if (at[item9[item8 + num20]] == item6)
                        {
                            num19 = item9[item8 + num20];
                        }
                    }
                    if (num18 >= 0 && num19 >= 0)
                    {
                        if (dictionary2.TryGetValue(num18, out var value2) && value2 != num19)
                        {
                            flag = false;
                        }
                        dictionary2[num18] = num19;
                    }
                }
                if (!flag || dictionary2.Count == 0)
                {
                    continue;
                }
                int num21 = 0;
                foreach (var item24 in array3[item5])
                {
                    int item10 = item24.Item1;
                    int item11 = item24.Item2;
                    int[] item12 = parts[item10].tri;
                    bool flag2 = false;
                    Vector3[] array7 = new Vector3[3];
                    Vector3[] array8 = new Vector3[3];
                    for (int num22 = 0; num22 < 3; num22++)
                    {
                        int num23 = item12[item11 + num22];
                        array7[num22] = (array8[num22] = g.v[num23]);
                        if (at[num23] == item6)
                        {
                            flag2 = true;
                        }
                        if (at[num23] == item5)
                        {
                            if (!dictionary2.ContainsKey(num23))
                            {
                                flag = false;
                            }
                            array8[num22] = g.v[item6];
                        }
                    }
                    if (!flag)
                    {
                        break;
                    }
                    if (flag2)
                    {
                        num21++;
                        continue;
                    }
                    Vector3 a = Vector3.Cross(array7[1] - array7[0], array7[2] - array7[0]);
                    Vector3 b = Vector3.Cross(array8[1] - array8[0], array8[2] - array8[0]);
                    if (!(Vector3.Dot(a, b) <= 0.2f * a.magnitude * b.magnitude))
                    {
                        continue;
                    }
                    flag = false;
                    break;
                }
                if (!flag || num21 == 0)
                {
                    continue;
                }
                foreach (var item25 in array3[item5])
                {
                    int item13 = item25.Item1;
                    int item14 = item25.Item2;
                    int[] item15 = parts[item13].tri;
                    for (int num24 = 0; num24 < 3; num24++)
                    {
                        array6[at[item15[item14 + num24]]] = true;
                        if (at[item15[item14 + num24]] == item5)
                        {
                            item15[item14 + num24] = dictionary2[item15[item14 + num24]];
                        }
                    }
                }
                array6[item5] = (array6[item6] = true);
                q[item6].Add(in q[item5]);
                num15 += num21;
            }
            if (num15 == 0)
            {
                break;
            }
            num = 0;
            for (int num25 = 0; num25 < parts.Count; num25++)
            {
                int[] item16 = parts[num25].tri;
                List<int> list2 = new List<int>(item16.Length);
                for (int num26 = 0; num26 < item16.Length; num26 += 3)
                {
                    if (at[item16[num26]] != at[item16[num26 + 1]] && at[item16[num26 + 1]] != at[item16[num26 + 2]] && at[item16[num26]] != at[item16[num26 + 2]])
                    {
                        list2.Add(item16[num26]);
                        list2.Add(item16[num26 + 1]);
                        list2.Add(item16[num26 + 2]);
                    }
                }
                parts[num25] = (parts[num25].mat, list2.ToArray());
                num += list2.Count / 3;
            }
        }
        return parts;
        void Planes()
        {
            foreach (var item26 in parts)
            {
                int[] item17 = item26.tri;
                for (int i = 0; i < item17.Length; i += 3)
                {
                    Vector3 vector = g.v[item17[i]];
                    Vector3 vector2 = g.v[item17[i + 1]];
                    Vector3 vector3 = Vector3.Cross(rhs: g.v[item17[i + 2]] - vector, lhs: vector2 - vector);
                    float magnitude = vector3.magnitude;
                    if (!(magnitude < 1E-14f))
                    {
                        vector3 /= magnitude;
                        for (int j = 0; j < 3; j++)
                        {
                            q[at[item17[i + j]]].Add(vector3, 0f - Vector3.Dot(vector3, vector), magnitude);
                        }
                    }
                }
            }
        }
    }

    public static ModelData.Geo Only(ModelData.Geo g, List<(int, int[])> parts)
    {
        int[] to = new int[g.v.Length];
        Array.Fill(to, -1);
        List<int> src = new List<int>();
        List<(int, int[])> parts2 = parts.Select(((int, int[]) p) => (p.Item1, p.Item2.Select((int i) =>
        {
            if (to[i] < 0)
            {
                to[i] = src.Count;
                src.Add(i);
            }
            return to[i];
        }).ToArray())).ToList();
        return From(g, src.ToArray(), parts2);
    }

    public static ModelData.Geo Prepare(ModelData.Geo g, ModelSettings s)
    {
        if (g.v.Length == 0)
        {
            return g;
        }
        if (!s.weldVertices)
        {
            g = Unweld(g);
        }
        else if (g.v.Length == g.parts.Sum(((int mat, int[] tri) p) => p.tri.Length))
        {
            g = Weld(g);
        }
        if (s.swapUVs && g.uv2 != null)
        {
            g = new ModelData.Geo
            {
                name = g.name,
                v = g.v,
                n = g.n,
                tan = null,
                uv = g.uv2,
                uv2 = g.uv,
                col = g.col,
                w = g.w,
                skin = g.skin,
                shapes = g.shapes,
                parts = g.parts
            };
        }
        bool flag = s.normals == ModelNormals.Calculate || s.calculateNormals || (g.n == null && s.normals != ModelNormals.None);
        ModelData.Geo geo;
        if (s.normals == ModelNormals.None)
        {
            g = new ModelData.Geo
            {
                name = g.name,
                v = g.v,
                n = Enumerable.Repeat(Vector3.up, g.v.Length).ToArray(),
                uv = g.uv,
                uv2 = g.uv2,
                col = g.col,
                w = g.w,
                skin = g.skin,
                shapes = g.shapes,
                parts = g.parts
            };
            foreach (ModelData.Shape shape in g.shapes)
            {
                shape.dn = null;
            }
        }
        else if (flag)
        {
            if (g.n != null)
            {
                SmoothnessSource smoothnessSource = s.smoothnessSource;
                if ((smoothnessSource == SmoothnessSource.PreferSmoothingGroups || smoothnessSource == SmoothnessSource.FromSmoothingGroups) && g.n != null && s.normalsMode == NormalsMode.AreaAndAngleWeighted && s.normals != ModelNormals.Calculate)
                {
                    geo = g;
                    goto IL_0258;
                }
            }
            geo = Normals(g, (s.smoothnessSource == SmoothnessSource.None) ? 0f : s.smoothingAngle, s.normalsMode, s.smoothnessSource == SmoothnessSource.None);
            goto IL_0258;
        }
        goto IL_025a;
        IL_025a:
        if (g.shapes.Count > 0 && s.normals != ModelNormals.None)
        {
            if (s.blendShapeNormals == ModelNormals.Calculate)
            {
                ShapeNormals(g);
            }
            else if (s.blendShapeNormals == ModelNormals.None)
            {
                foreach (ModelData.Shape shape2 in g.shapes)
                {
                    shape2.dn = null;
                }
            }
        }
        if (s.optimizeMesh != MeshOptimizationFlags.Nothing)
        {
            g = Optimize(g, s.optimizeMesh);
        }
        return g;
        IL_0258:
        g = geo;
        goto IL_025a;
    }
}

/// The scene's sky as the material Unity's scripts expect, both ways.
internal static class Sky
{
    static readonly string[] sides = ["_FrontTex", "_BackTex", "_LeftTex", "_RightTex", "_UpTex", "_DownTex"];

    internal static Material Of(SceneRender s)
    {
        var m = new Material { name = "Skybox", shaderName = s.sky == SkyType.Panorama ? "Skybox/Panoramic" : s.sky == SkyType.SixSided ? "Skybox/6 Sided" : "Skybox/Procedural", shading = MaterialShader.Unlit, color = s.sky == SkyType.Gradient ? s.skyColor : s.skyTint, mainTexture = s.sky == SkyType.Panorama ? s.skyTexture : null };
        m.SetFloat("_Exposure", s.skyExposure); m.SetFloat("_Rotation", s.skyRotation); m.SetColor("_Tint", new(s.skyTint.r / 2, s.skyTint.g / 2, s.skyTint.b / 2, .5f)); m.SetColor("_SkyTint", s.skyColor); m.SetColor("_GroundColor", s.groundColor);
        if (s.sky == SkyType.SixSided) { Texture2D[] t = [s.skyFront, s.skyBack, s.skyLeft, s.skyRight, s.skyUp, s.skyDown]; for (int i = 0; i < 6; i++) m.SetTexture(sides[i], t[i]); }
        return m;
    }

    internal static void Take(SceneRender s, Material m)
    {
        if (m == null) { s.sky = SkyType.Gradient; return; }
        s.skyExposure = m.Value("_Exposure")?.value.x ?? m.emissionIntensity; s.skyRotation = m.Value("_Rotation")?.value.x ?? s.skyRotation;
        var tint = m.Value("_Tint") is { } q ? new Color(q.value.x * 2, q.value.y * 2, q.value.z * 2) : m.color;
        if (m.GetTexture("_FrontTex") is Texture2D) { s.sky = SkyType.SixSided; s.skyTint = tint; s.skyFront = m.GetTexture(sides[0]) as Texture2D; s.skyBack = m.GetTexture(sides[1]) as Texture2D; s.skyLeft = m.GetTexture(sides[2]) as Texture2D; s.skyRight = m.GetTexture(sides[3]) as Texture2D; s.skyUp = m.GetTexture(sides[4]) as Texture2D; s.skyDown = m.GetTexture(sides[5]) as Texture2D; return; }
        if ((m.mainTexture ?? m.GetTexture("_Tex")) is Texture2D t && t != null) { s.sky = SkyType.Panorama; s.skyTexture = t; s.skyTint = tint; return; }
        s.sky = SkyType.Gradient;
        if (m.Value("_SkyTint") is { } k) { s.skyColor = new(k.value.x, k.value.y, k.value.z); if (m.Value("_GroundColor") is { } gr) s.groundColor = new(gr.value.x, gr.value.y, gr.value.z); }
        else s.skyColor = m.color;
    }
}

public enum RuntimeInitializeLoadType
{
    AfterSceneLoad,
    BeforeSceneLoad,
    AfterAssembliesLoaded,
    BeforeSplashScreen,
    SubsystemRegistration
}

public enum WindZoneMode
{
    Directional,
    Spherical
}

public enum LocationServiceStatus
{
    Stopped,
    Initializing,
    Running,
    Failed
}

public enum MeshTopology
{
    Triangles = 0,
    Quads = 2,
    Lines = 3,
    LineStrip = 4,
    Points = 5
}

public enum ColorSpace
{
    Uninitialized = -1,
    Gamma,
    Linear
}

public enum BatteryStatus
{
    Unknown,
    Charging,
    Discharging,
    NotCharging,
    Full
}

public enum ComputeBufferType
{
    Default = 0,
    Raw = 1,
    Append = 2,
    Counter = 4,
    Structured = 0x10,
    IndirectArguments = 0x100, Constant = 8 }

public enum SmoothnessSource
{
    PreferSmoothingGroups,
    FromSmoothingGroups,
    FromAngle,
    None
}

[Serializable]
public sealed class MuscleLimit
{
    public string name = "";

    public float min;

    public float max;
}

public static class LineUtility
{
    public static void Simplify(List<Vector3> points, float tolerance, List<Vector3> simplifiedPoints)
    {
        simplifiedPoints.Clear();
        List<int> list = new List<int>();
        Simplify(points, tolerance, list);
        foreach (int item in list)
        {
            simplifiedPoints.Add(points[item]);
        }
    }

    public static void Simplify(List<Vector3> points, float tolerance, List<int> pointsToKeep)
    {
        pointsToKeep.Clear();
        if (points.Count < 3)
        {
            for (int i = 0; i < points.Count; i++)
            {
                pointsToKeep.Add(i);
            }
            return;
        }
        bool[] array = new bool[points.Count];
        array[0] = (array[^1] = true);
        Stack<(int, int)> stack = new Stack<(int, int)>();
        stack.Push((0, points.Count - 1));
        while (stack.Count > 0)
        {
            (int, int) tuple = stack.Pop();
            int item = tuple.Item1;
            int item2 = tuple.Item2;
            float num = 0f;
            int num2 = -1;
            for (int j = item + 1; j < item2; j++)
            {
                float num3 = Off(points[j], points[item], points[item2]);
                if (num3 > num)
                {
                    num = num3;
                    num2 = j;
                }
            }
            if (num2 >= 0 && !(num <= tolerance))
            {
                array[num2] = true;
                stack.Push((item, num2));
                stack.Push((num2, item2));
            }
        }
        for (int k = 0; k < array.Length; k++)
        {
            if (array[k])
            {
                pointsToKeep.Add(k);
            }
        }
    }

    private static float Off(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 vector = b - a;
        float sqrMagnitude = vector.sqrMagnitude;
        if (sqrMagnitude < 1E-12f)
        {
            return (p - a).magnitude;
        }
        float num = Mathf.Clamp01(Vector3.Dot(p - a, vector) / sqrMagnitude);
        return (p - a - vector * num).magnitude;
    }
}

public enum AudioSourceCurveType
{
    CustomRolloff,
    SpatialBlend,
    ReverbZoneMix,
    Spread
}

[Serializable]
public sealed class PosePick
{
    public string bone = "";

    public Quaternion rotation = Quaternion.identity;
}

public enum TextureFormat
{
    Alpha8 = 1,
    RGB24 = 3,
    RGBA32 = 4,
    ARGB32 = 5,
    R8 = 63,
    RHalf = 15,
    RGHalf = 16,
    RGBAHalf = 17,
    RFloat = 18,
    RGFloat = 19,
    RGBAFloat = 20,
    BGRA32 = 14,
    DXT1 = 10,
    DXT5 = 12,
    ETC_RGB4 = 34,
    ETC2_RGB = 45,
    ETC2_RGBA8 = 47,
    ASTC_4x4 = 48,
    ASTC_6x6 = 50,
    ASTC_8x8 = 51, ARGB4444 = 2, RGB565 = 7, R16 = 9, RGBA4444 = 13, YUY2 = 21, RGB9e5Float = 22, BC4 = 26, BC5 = 27, BC6H = 24, BC7 = 25, DXT1Crunched = 28, DXT5Crunched = 29, PVRTC_RGB2 = 30, PVRTC_RGBA2 = 31, PVRTC_RGB4 = 32, PVRTC_RGBA4 = 33, EAC_R = 41, EAC_R_SIGNED = 42, EAC_RG = 43, EAC_RG_SIGNED = 44, ETC2_RGBA1 = 46, ASTC_5x5 = 49, ASTC_10x10 = 52, ASTC_12x12 = 53, RG16 = 62, ETC_RGB4Crunched = 64, ETC2_RGBA8Crunched = 65, ASTC_HDR_4x4 = 66, ASTC_HDR_5x5 = 67, ASTC_HDR_6x6 = 68, ASTC_HDR_8x8 = 69, ASTC_HDR_10x10 = 70, ASTC_HDR_12x12 = 71, RG32 = 72, RGB48 = 73, RGBA64 = 74 }

public enum HeightBasis
{
    Original,
    CenterOfMass,
    Feet
}

public enum EventType
{
    MouseDown,
    MouseUp,
    MouseMove,
    MouseDrag,
    KeyDown,
    KeyUp,
    ScrollWheel,
    Repaint,
    Layout,
    DragUpdated,
    DragPerform,
    Ignore,
    Used,
    ValidateCommand,
    ExecuteCommand,
    DragExited,
    ContextClick,
    MouseEnterWindow = 20,
    MouseLeaveWindow,
    TouchDown = 30,
    TouchUp,
    TouchMove,
    TouchEnter,
    TouchLeave,
    TouchStationary
}

public enum AnimationCompression
{
    Off,
    KeyframeReduction,
    Optimal
}

public struct MatchTargetWeightMask(Vector3 p, float r)
{
    public Vector3 positionXYZWeight = p;

    public float rotationWeight = r;
}

public static partial class DynamicGI
{
    public static float indirectScale { get; set; } = 1f;

    public static void UpdateEnvironment()
    {
        RenderPipeline.ForgetSky();
    }
}

public partial class ComputeBuffer : IDisposable
{
    private byte[] mine;

    private int id;

    private int epoch;

    private bool ahead;

    public int count { get; }

    public int stride { get; }

    public ComputeBuffer(int count, int stride, ComputeBufferType type = ComputeBufferType.Default)
    {
        if (count <= 0 || stride <= 0)
        {
            throw new ArgumentException("A compute buffer needs a count and a stride above zero");
        }
        this.count = count;
        this.stride = stride;
        mine = new byte[count * stride];
        ahead = true;
    }

    public bool IsValid()
    {
        return mine != null;
    }

    public void Release()
    {
        if (id != 0 && epoch == GL.epoch)
        {
            GL.DelBuffer(id);
        }
        if (cid != 0 && cepoch == GL.epoch) GL.DelBuffer(cid);
        cid = 0;
        id = 0;
        mine = null;
    }

    public void Dispose()
    {
        Release();
    }

    public void SetData<T>(T[] d) where T : struct
    {
        MemoryMarshal.AsBytes((Span<T>)d).CopyTo(mine);
        ahead = true;
    }

    public void SetData<T>(List<T> data) where T : struct
    {
        SetData(data.ToArray());
    }

    public void SetData<T>(NativeArray<T> data) where T : struct
    {
        SetData(data.ToArray());
    }

    public void SetData<T>(T[] d, int from, int to, int n) where T : struct
    {
        int num = Marshal.SizeOf<T>();
        if (id != 0 && epoch == GL.epoch)
        {
            mine = GL.Fetch(id, mine.Length);
        }
        MemoryMarshal.AsBytes(d.AsSpan(from, n)).CopyTo(mine.AsSpan(to * num));
        ahead = true;
    }

    public void GetData<T>(T[] d) where T : struct
    {
        if (!ahead && id != 0 && epoch == GL.epoch)
        {
            mine = GL.Fetch(id, mine.Length);
        }
        Span<byte> destination = MemoryMarshal.AsBytes((Span<T>)d);
        mine.AsSpan(0, Math.Min(destination.Length, mine.Length)).CopyTo(destination);
    }

    internal int Handle()
    {
        if (epoch != GL.epoch)
        {
            id = GL.NewBuffer();
            epoch = GL.epoch;
            ahead = true;
        }
        if (ahead)
        {
            GL.Store(id, mine);
            ahead = false;
        }
        return id;
    }
}

public enum ParticleSystemOverlapAction
{
    Ignore,
    Kill,
    Callback
}

public sealed partial class Cubemap : Texture
{
    internal readonly Texture2D[] face;

    private int id;

    private int epoch;

    private int stamp = 1;

    private int sent;

    private Texture2D pano;

    public Texture2D this[CubemapFace f]
    {
        get
        {
            return face[(int)f];
        }
        set
        {
            face[(int)f] = value;
        }
    }

    public Cubemap(int size, TextureFormat textureFormat = TextureFormat.RGBA32, bool mipChain = true)
    {
        width = (height = size);
        face = (from _ in Enumerable.Range(0, 6)
            select new Texture2D(size, size)
            {
                wrapMode = TextureWrapMode.Clamp
            }).ToArray();
    }

    public void SetPixels(Color[] colors, CubemapFace f)
    {
        face[(int)f].SetPixels(Flip(colors));
    }

    public Color[] GetPixels(CubemapFace f)
    {
        return Flip(face[(int)f].GetPixels());
    }

    public void SetPixel(CubemapFace f, int x, int y, Color color)
    {
        face[(int)f].SetPixel(x, height - 1 - y, color);
    }

    public Color GetPixel(CubemapFace f, int x, int y)
    {
        return face[(int)f].GetPixel(x, height - 1 - y);
    }

    public void Apply()
    {
        Texture2D[] array = face;
        for (int i = 0; i < array.Length; i++)
        {
            array[i].Apply();
        }
        stamp++;
        pano = null;
    }

    private Color[] Flip(Color[] c)
    {
        Color[] array = new Color[c.Length];
        for (int i = 0; i < height; i++)
        {
            Array.Copy(c, i * width, array, (height - 1 - i) * width, width);
        }
        return array;
    }

    public Color Sample(Vector3 d)
    {
        Vector3 vector = new Vector3(MathF.Abs(d.x), MathF.Abs(d.y), MathF.Abs(d.z));
        float num;
        int num2;
        float num3;
        float num4;
        if (vector.x >= vector.y && vector.x >= vector.z)
        {
            num = vector.x;
            num2 = ((!(d.x > 0f)) ? 1 : 0);
            num3 = ((d.x > 0f) ? (0f - d.z) : d.z);
            num4 = d.y;
        }
        else if (vector.y >= vector.z)
        {
            num = vector.y;
            num2 = ((d.y > 0f) ? 2 : 3);
            num3 = d.x;
            num4 = ((d.y > 0f) ? (0f - d.z) : d.z);
        }
        else
        {
            num = vector.z;
            num2 = ((d.z > 0f) ? 4 : 5);
            num3 = ((d.z > 0f) ? d.x : (0f - d.x));
            num4 = d.y;
        }
        return face[num2].GetPixelBilinear(num3 / num * 0.5f + 0.5f, num4 / num * 0.5f + 0.5f);
    }

    public Texture2D ToPanorama()
    {
        if (pano != null)
        {
            return pano;
        }
        int h = Math.Max(64, height * 2);
        int w = h * 2;
        Texture2D p = new Texture2D(w, h)
        {
            name = name
        };
        Parallel.For(0, h, (int y) =>
        {
            float x = (((float)y + 0.5f) / (float)h - 0.5f) * (float)Math.PI;
            for (int i = 0; i < w; i++)
            {
                float x2 = (((float)i + 0.5f) / (float)w - 0.5f) * 2f * (float)Math.PI;
                p.SetPixel(i, y, Sample(new Vector3(MathF.Sin(x2) * MathF.Cos(x), MathF.Sin(x), MathF.Cos(x2) * MathF.Cos(x))));
            }
        });
        p.Apply();
        return pano = p;
    }

    internal override int Handle()
    {
        return ToPanorama().Handle();
    }

    GL.Owned own;

    internal int CubeHandle()
    {
        if (epoch == GL.epoch && sent == stamp)
        {
            return id;
        }
        if (epoch != GL.epoch)
        {
            id = GL.NewTexture(ref own);
        }
        epoch = GL.epoch;
        sent = stamp;
        GL.BindTex(20, 34067, id);
        for (int i = 0; i < 6; i++)
        {
            byte[] array = new byte[width * height * 4];
            for (int j = 0; j < height; j++)
            {
                Buffer.BlockCopy(face[i].Raw, (height - 1 - j) * width * 4, array, j * width * 4, width * 4);
            }
            GL.CubeFace(i, width, array);
        }
        GL.MipmapOf(34067);
        GL.Param(34067, 10241, 9987);
        GL.Param(34067, 10240, 9729);
        GL.Param(34067, 10242, 33071);
        GL.Param(34067, 10243, 33071);
        GL.BindTex(20, 34067, 0);
        return id;
    }
}

public static partial class GUI
{
    public delegate void WindowFunction(int id);

    private sealed class Typing
    {
        public int caret;

        public TouchScreenKeyboard key;

        public string seen;
    }

    private sealed class Dragging
    {
        public float off;
    }

    private sealed class Rolling
    {
        public Vector2 from;

        public Vector2 at;

        public Vector2 speed;

        public bool on;
    }

    private sealed class Win
    {
        public Rect r;

        public WindowFunction f;

        public GUIContent c;

        public GUIStyle s;

        public int id;

        public int order;

        public int seen;

        public bool lay;

        public bool moved;

        public Vector2 grab;
    }

    public class Scope : IDisposable
    {
        private readonly Action end;

        protected Scope(Action e)
        {
            end = e;
        }

        protected Scope() { }

        protected virtual void CloseScope() => end?.Invoke();

        bool shut;

        public void Dispose()
        {
            if (shut) return;
            shut = true;
            CloseScope();
        }
    }

    public partial class GroupScope : GUI.Scope
    {
        public GroupScope(Rect position)
            : base(EndGroup)
        {
            BeginGroup(position);
        }
    }

    public partial class ScrollViewScope : GUI.Scope
    {
        public Vector2 scrollPosition;

        public ScrollViewScope(Rect position, Vector2 p, Rect viewRect)
            : base(EndScrollView)
        {
            scrollPosition = BeginScrollView(position, p, viewRect);
        }
    }

    private static GUISkin sk;

    private static GUISkin plain;

    private static Matrix4x4 mt = Matrix4x4.identity;

    private static string focusName = "";

    private static string nextName;

    private static readonly Dictionary<string, int> named = new Dictionary<string, int>();

    private static readonly Stack<(Rect r, Rect v, Rolling s, int id)> scrolls = new Stack<(Rect, Rect, Rolling, int)>();

    private static Vector2? moved;

    private static Dictionary<int, Win> wins = new Dictionary<int, Win>();

    private static int top;

    private static int turn;

    private static Win inside;

    public static GUISkin skin
    {
        get
        {
            if (!(sk != null))
            {
                if (!(plain != null))
                {
                    return plain = GUISkin.Plain();
                }
                return plain;
            }
            return sk;
        }
        set
        {
            sk = value;
        }
    }

    public static Color color { get; set; } = Color.white;

    public static Color backgroundColor { get; set; } = Color.white;

    public static Color contentColor { get; set; } = Color.white;

    public static bool enabled { get; set; } = true;

    public static bool changed { get; set; }

    public static int depth { get; set; }

    public static string tooltip { get; set; } = "";

    public static Matrix4x4 matrix
    {
        get
        {
            return mt;
        }
        set
        {
            mt = value;
            GuiPaint.Moved();
        }
    }

    private static Event E => Event.current;

    internal static void Fresh()
    {
        GUI.color = (backgroundColor = (contentColor = Color.white));
        enabled = true;
        changed = false;
        depth = 0;
        mt = Matrix4x4.identity;
        sk = GuiPaint.pen != null ? GuiPaint.EditorSkin : null;
        tooltip = "";
    }

    private static bool Over(Rect r)
    {
        return r.Contains(E.mousePosition);
    }

    public static void SetNextControlName(string name)
    {
        nextName = name;
    }

    public static string GetNameOfFocusedControl()
    {
        return named.FirstOrDefault((KeyValuePair<string, int> x) => x.Value == GUIUtility.keyboardControl && x.Value != 0).Key ?? "";
    }

    public static void FocusControl(string name)
    {
        focusName = name;
        GUIUtility.keyboardControl = ((name != null && named.TryGetValue(name, out var value)) ? value : 0);
    }

    private static void Name(int id)
    {
        if (nextName != null)
        {
            named[nextName] = id;
            nextName = null;
        }
    }

    private static bool Press(Rect r, int id)
    {
        if (!enabled)
        {
            return false;
        }
        switch (E.GetTypeForControl(id))
        {
        case EventType.MouseDown:
            if (Over(r))
            {
                GUIUtility.hotControl = id;
                GUIUtility.keyboardControl = 0;
                E.Use();
            }
            break;
        case EventType.MouseDrag:
            if (GUIUtility.hotControl == id)
            {
                E.Use();
            }
            break;
        case EventType.MouseUp:
            if (GUIUtility.hotControl == id)
            {
                GUIUtility.hotControl = 0;
                E.Use();
                if (Over(r))
                {
                    changed = true;
                    return true;
                }
            }
            break;
        }
        return false;
    }

    private static void Show(Rect r, GUIContent c, GUIStyle s, int id, bool on = false)
    {
        s.Draw(r, c, enabled && Over(r), GUIUtility.hotControl == id && Over(r), on, hasKeyboardFocus: false);
    }

    public static void Label(Rect position, GUIContent content)
    {
        Label(position, content, skin.label);
    }

    public static void Label(Rect position, GUIContent content, GUIStyle style)
    {
        if (Form.On)
        {
            Form.Now.At(position, () =>
            {
                Form.Now.Label(content, style);
                return 0;
            });
        }
        else
        {
            style.Draw(position, content, isHover: false, isActive: false, on: false, hasKeyboardFocus: false);
        }
    }

    public static void Label(Rect position, string text)
    {
        Label(position, (GUIContent)text);
    }

    public static void Label(Rect position, string text, GUIStyle style)
    {
        Label(position, (GUIContent)text, style);
    }

    public static void Label(Rect position, Texture image)
    {
        Label(position, (GUIContent)image);
    }

    public static void Box(Rect position, GUIContent content)
    {
        Box(position, content, skin.box);
    }

    public static void Box(Rect position, GUIContent content, GUIStyle style)
    {
        GUIUtility.GetControlID(FocusType.Passive);
        style.Draw(position, content, isHover: false, isActive: false, on: false, hasKeyboardFocus: false);
    }

    public static void Box(Rect position, string text)
    {
        Box(position, (GUIContent)text);
    }

    public static void Box(Rect position, string text, GUIStyle style)
    {
        Box(position, (GUIContent)text, style);
    }

    public static void Box(Rect position, Texture image)
    {
        Box(position, (GUIContent)image);
    }

    public static bool Button(Rect position, GUIContent content)
    {
        return Button(position, content, skin.button);
    }

    public static bool Button(Rect position, GUIContent content, GUIStyle style)
    {
        if (Form.On)
        {
            return Form.Now.At(position, () => Form.Now.Hit(content.text, null, (Form.Cell x) =>
            {
                x.image = content.image;
                x.tip = content.tooltip;
            }));
        }
        int controlID = GUIUtility.GetControlID(FocusType.Passive);
        Name(controlID);
        Show(position, content, style, controlID);
        return Press(position, controlID);
    }

    public static bool Button(Rect position, string text)
    {
        return Button(position, (GUIContent)text);
    }

    public static bool Button(Rect position, string text, GUIStyle style)
    {
        return Button(position, (GUIContent)text, style);
    }

    public static bool Button(Rect position, Texture image)
    {
        return Button(position, (GUIContent)image);
    }

    public static bool Button(Rect position, Texture image, GUIStyle style)
    {
        return Button(position, (GUIContent)image, style);
    }

    public static bool RepeatButton(Rect position, GUIContent content)
    {
        return RepeatButton(position, content, skin.button);
    }

    public static bool RepeatButton(Rect position, GUIContent content, GUIStyle style)
    {
        int controlID = GUIUtility.GetControlID(FocusType.Passive);
        Show(position, content, style, controlID);
        Press(position, controlID);
        if (GUIUtility.hotControl == controlID && GuiPaint.Painting)
        {
            return Over(position);
        }
        return false;
    }

    public static bool RepeatButton(Rect position, string text)
    {
        return RepeatButton(position, (GUIContent)text);
    }

    public static bool Toggle(Rect position, bool value, GUIContent content)
    {
        return Toggle(position, value, content, skin.toggle);
    }

    public static bool Toggle(Rect position, bool value, string text)
    {
        return Toggle(position, value, (GUIContent)text);
    }

    public static bool Toggle(Rect position, bool value, string text, GUIStyle style)
    {
        return Toggle(position, value, (GUIContent)text, style);
    }

    public static bool Toggle(Rect position, bool value, GUIContent content, GUIStyle style)
    {
        int controlID = GUIUtility.GetControlID(FocusType.Passive);
        Name(controlID);
        Show(position, content, style, controlID, value);
        if (style.name == "toggle" && style.normal.background == null && GuiPaint.Painting)
        {
            float num = Mathf.Min(position.height, 15f);
            Rect r2 = new Rect(position.x + 1f, position.y + (position.height - num) / 2f, num, num);
            GuiPaint.Back(r2, new GUIStyleState
            {
                back = (value ? new Color(0.2f, 0.5f, 0.85f) : new Color(0.08f, 0.08f, 0.08f, 0.95f))
            }, style.border);
            if (value)
            {
                GuiPaint.Picture(new Rect(r2.x + 1f, r2.y + 1f, num - 2f, num - 2f), Skin.Get("Checkmark").texture, color * contentColor);
            }
        }
        if (!Press(position, controlID))
        {
            return value;
        }
        return !value;
    }

    public static string TextField(Rect position, string text)
    {
        return Field_(position, text, -1, skin.textField, many: false, secret: false);
    }

    public static string TextField(Rect position, string text, int maxLength)
    {
        return Field_(position, text, maxLength, skin.textField, many: false, secret: false);
    }

    public static string TextField(Rect position, string text, GUIStyle style)
    {
        return Field_(position, text, -1, style, many: false, secret: false);
    }

    public static string TextField(Rect position, string text, int maxLength, GUIStyle style)
    {
        return Field_(position, text, maxLength, style, many: false, secret: false);
    }

    public static string TextArea(Rect position, string text)
    {
        return Field_(position, text, -1, skin.textArea, many: true, secret: false);
    }

    public static string TextArea(Rect position, string text, int maxLength)
    {
        return Field_(position, text, maxLength, skin.textArea, many: true, secret: false);
    }

    public static string TextArea(Rect position, string text, GUIStyle style)
    {
        return Field_(position, text, -1, style, many: true, secret: false);
    }

    public static string PasswordField(Rect position, string password, char maskChar)
    {
        return Field_(position, password, -1, skin.textField, many: false, secret: true, maskChar);
    }

    public static string PasswordField(Rect position, string password, char maskChar, int maxLength)
    {
        return Field_(position, password, maxLength, skin.textField, many: false, secret: true, maskChar);
    }

    private static string Field_(Rect r, string t, int max, GUIStyle s, bool many, bool secret, char mask = '*')
    {
        if (t == null)
        {
            t = "";
        }
        if (Form.Now is { Free: true } fm) { string got = fm.At(r, () => fm.Take(many ? "area" : secret ? "password" : "value", "", t, typeof(string))) ?? ""; return max >= 0 && got.Length > max ? got.Substring(0, max) : got; }
        int controlID = GUIUtility.GetControlID(FocusType.Keyboard);
        Name(controlID);
        Typing typing = (Typing)GUIUtility.GetStateObject(typeof(Typing), controlID);
        bool flag = GUIUtility.keyboardControl == controlID;
        string text = t;
        if (enabled)
        {
            switch (E.type)
            {
            case EventType.MouseDown:
                if (Over(r))
                {
                    GUIUtility.keyboardControl = controlID;
                    flag = true;
                    typing.caret = t.Length;
                    if (TouchScreenKeyboard.isSupported)
                    {
                        typing.key = TouchScreenKeyboard.Open(t, TouchScreenKeyboardType.Default, autocorrection: false, many, secret);
                        typing.seen = t;
                    }
                    E.Use();
                }
                else if (flag)
                {
                    GUIUtility.keyboardControl = 0;
                    flag = false;
                }
                break;
            case EventType.KeyDown:
            {
                if (!flag || typing.key != null)
                {
                    break;
                }
                typing.caret = Mathf.Clamp(typing.caret, 0, t.Length);
                if (E.keyCode == KeyCode.Backspace)
                {
                    if (typing.caret > 0)
                    {
                        t = t.Remove(--typing.caret, 1);
                    }
                    E.Use();
                    break;
                }
                if (E.keyCode == KeyCode.Delete)
                {
                    if (typing.caret < t.Length)
                    {
                        t = t.Remove(typing.caret, 1);
                    }
                    E.Use();
                    break;
                }
                if (E.keyCode == KeyCode.LeftArrow)
                {
                    typing.caret = Math.Max(0, typing.caret - 1);
                    E.Use();
                    break;
                }
                if (E.keyCode == KeyCode.RightArrow)
                {
                    typing.caret = Math.Min(t.Length, typing.caret + 1);
                    E.Use();
                    break;
                }
                if (E.keyCode == KeyCode.Home)
                {
                    typing.caret = 0;
                    E.Use();
                    break;
                }
                if (E.keyCode == KeyCode.End)
                {
                    typing.caret = t.Length;
                    E.Use();
                    break;
                }
                KeyCode keyCode = E.keyCode;
                if ((keyCode == KeyCode.Return || keyCode == KeyCode.KeypadEnter) & many)
                {
                    t = t.Insert(typing.caret++, "\n");
                    E.Use();
                }
                else if (E.character >= ' ')
                {
                    t = t.Insert(typing.caret++, E.character.ToString());
                    E.Use();
                }
                break;
            }
            }
        }
        if (flag && typing.key != null)
        {
            if (typing.key.text != typing.seen)
            {
                t = typing.key.text;
                typing.seen = t;
                typing.caret = t.Length;
            }
            if (!typing.key.active)
            {
                typing.key = null;
                GUIUtility.keyboardControl = 0;
            }
        }
        if (max >= 0 && t.Length > max)
        {
            t = t.Substring(0, max);
            typing.caret = Math.Min(typing.caret, max);
        }
        if (t != text)
        {
            changed = true;
        }
        string text2 = (secret ? new string(mask, t.Length) : t);
        if (GuiPaint.Painting)
        {
            GuiPaint.Push(r, default);
            Rect r2 = new Rect(0f, 0f, r.width, r.height);
            s.Draw(r2, text2, isHover: false, isActive: false, on: false, flag);
            if (flag && Time.unscaledTime % 1f < 0.6f)
            {
                string text3 = text2[..Mathf.Clamp(typing.caret, 0, text2.Length)];
                int num = text3.LastIndexOf('\n');
                int num2 = text3.Count((char c) => c == '\n');
                float x = (float)s.padding.left + GuiPaint.Measure(text3.Substring(num + 1) + "|", s, 0f).w - GuiPaint.Measure("|", s, 0f).w;
                float lineHeight = s.lineHeight;
                float y = (many ? ((float)s.padding.top + (float)num2 * lineHeight) : ((r.height - lineHeight) / 2f));
                GuiPaint.Back(new Rect(x, y, 1.5f, lineHeight), new GUIStyleState
                {
                    back = s.normal.textColor
                }, s.border);
            }
            GuiPaint.Pop();
        }
        return t;
    }

    private static float Slide(Rect r, float v, float size, float a, float b, GUIStyle bar, GUIStyle knob, bool tall)
    {
        int controlID = GUIUtility.GetControlID(FocusType.Passive);
        Name(controlID);
        float num = (tall ? r.height : r.width);
        float x = b - a;
        float num2;
        if (size > 0f)
        {
            num2 = Mathf.Max(12f, num * Mathf.Clamp01(size / Mathf.Max(1E-06f, MathF.Abs(x))));
        }
        else if (tall)
        {
            num2 = ((knob.fixedHeight > 0f) ? knob.fixedHeight : 12f);
        }
        else
        {
            num2 = ((knob.fixedWidth > 0f) ? knob.fixedWidth : 12f);
        }
        float num3 = Mathf.Max(1f, num - num2);
        float num4 = b - (float)MathF.Sign(x) * size;
        if (MathF.Abs(x) <= size)
        {
            num4 = a;
        }
        float num5 = ((num4 == a) ? 0f : Mathf.Clamp01((v - a) / (num4 - a)));
        Rect r2 = (tall ? new Rect(r.x, r.y + num5 * num3, r.width, num2) : new Rect(r.x + num5 * num3, r.y, num2, r.height));
        Dragging dragging = (Dragging)GUIUtility.GetStateObject(typeof(Dragging), controlID);
        if (enabled)
        {
            float num6 = (tall ? (E.mousePosition.y - r.y) : (E.mousePosition.x - r.x));
            EventType typeForControl = E.GetTypeForControl(controlID);
            if (typeForControl == EventType.MouseDown && Over(r))
            {
                GUIUtility.hotControl = controlID;
                GUIUtility.keyboardControl = 0;
                dragging.off = (r2.Contains(E.mousePosition) ? (num6 - num5 * num3) : (num2 / 2f));
                v = a + (num4 - a) * Mathf.Clamp01((num6 - dragging.off) / num3);
                changed = true;
                E.Use();
            }
            else if (typeForControl == EventType.MouseDrag && GUIUtility.hotControl == controlID)
            {
                v = a + (num4 - a) * Mathf.Clamp01((num6 - dragging.off) / num3);
                changed = true;
                E.Use();
            }
            else if (typeForControl == EventType.MouseUp && GUIUtility.hotControl == controlID)
            {
                GUIUtility.hotControl = 0;
                E.Use();
            }
        }
        if (GuiPaint.Painting)
        {
            Rect r3;
            if (size > 0f)
            {
                r3 = r;
            }
            else
            {
                r3 = (tall ? new Rect(r.x + r.width / 2f - 3f, r.y, 6f, r.height) : new Rect(r.x, r.y + r.height / 2f - 3f, r.width, 6f));
            }
            bar.Draw(r3, GUIContent.none, isHover: false, isActive: false, on: false, hasKeyboardFocus: false);
            knob.Draw(r2, GUIContent.none, Over(r2), GUIUtility.hotControl == controlID, on: false, hasKeyboardFocus: false);
        }
        return Mathf.Clamp(v, Mathf.Min(a, num4), Mathf.Max(a, num4));
    }

    public static float HorizontalSlider(Rect position, float value, float leftValue, float rightValue)
    {
        return Slide(position, value, 0f, leftValue, rightValue, skin.horizontalSlider, skin.horizontalSliderThumb, tall: false);
    }

    public static float HorizontalSlider(Rect position, float value, float leftValue, float rightValue, GUIStyle slider, GUIStyle thumb)
    {
        return Slide(position, value, 0f, leftValue, rightValue, slider, thumb, tall: false);
    }

    public static float VerticalSlider(Rect position, float value, float topValue, float bottomValue)
    {
        return Slide(position, value, 0f, topValue, bottomValue, skin.verticalSlider, skin.verticalSliderThumb, tall: true);
    }

    public static float VerticalSlider(Rect position, float value, float topValue, float bottomValue, GUIStyle slider, GUIStyle thumb)
    {
        return Slide(position, value, 0f, topValue, bottomValue, slider, thumb, tall: true);
    }

    public static float HorizontalScrollbar(Rect position, float value, float size, float leftValue, float rightValue)
    {
        return Slide(position, value, size, leftValue, rightValue, skin.horizontalScrollbar, skin.horizontalSliderThumb, tall: false);
    }

    public static float VerticalScrollbar(Rect position, float value, float size, float topValue, float bottomValue)
    {
        return Slide(position, value, size, topValue, bottomValue, skin.verticalScrollbar, skin.verticalSliderThumb, tall: true);
    }

    public static int Toolbar(Rect position, int selected, string[] texts)
    {
        return SelectionGrid(position, selected, texts, texts.Length);
    }

    public static int Toolbar(Rect position, int selected, GUIContent[] contents)
    {
        return SelectionGrid(position, selected, contents, contents.Length, skin.button);
    }

    public static int Toolbar(Rect position, int selected, string[] texts, GUIStyle style)
    {
        return SelectionGrid(position, selected, ((IEnumerable<string>)texts).Select((Func<string, GUIContent>)((string x) => x)).ToArray(), texts.Length, style);
    }

    public static int SelectionGrid(Rect position, int selected, string[] texts, int xCount)
    {
        return SelectionGrid(position, selected, ((IEnumerable<string>)texts).Select((Func<string, GUIContent>)((string x) => x)).ToArray(), xCount, skin.button);
    }

    public static int SelectionGrid(Rect position, int selected, GUIContent[] contents, int xCount, GUIStyle style)
    {
        if (contents.Length == 0)
        {
            return selected;
        }
        xCount = Math.Max(1, xCount);
        int num = (contents.Length + xCount - 1) / xCount;
        float num2 = (position.width - 3f * (float)(xCount - 1)) / (float)xCount;
        float num3 = (position.height - 3f * (float)(num - 1)) / (float)num;
        for (int i = 0; i < contents.Length; i++)
        {
            Rect r2 = new Rect(position.x + (float)(i % xCount) * (num2 + 3f), position.y + (float)(i / xCount) * (num3 + 3f), num2, num3);
            int controlID = GUIUtility.GetControlID(FocusType.Passive);
            Show(r2, contents[i], style, controlID, i == selected);
            if (Press(r2, controlID))
            {
                selected = i;
            }
        }
        return selected;
    }

    public static void DrawTexture(Rect position, Texture image)
    {
        GuiPaint.Picture(position, image, color);
    }

    public static void DrawTexture(Rect position, Texture image, ScaleMode scaleMode)
    {
        GuiPaint.Picture(position, image, color, scaleMode);
    }

    public static void DrawTexture(Rect position, Texture image, ScaleMode scaleMode, bool alphaBlend)
    {
        GuiPaint.Picture(position, image, color, scaleMode);
    }

    public static void DrawTexture(Rect position, Texture image, ScaleMode scaleMode, bool alphaBlend, float imageAspect)
    {
        GuiPaint.Picture(position, image, color, scaleMode, imageAspect);
    }

    public static void DrawTexture(Rect position, Texture image, ScaleMode scaleMode, bool alphaBlend, float imageAspect, Color color, float borderWidth, float borderRadius)
    {
        GuiPaint.Picture(position, image, color, scaleMode, imageAspect);
    }

    public static void DrawTextureWithTexCoords(Rect position, Texture image, Rect texCoords, bool alphaBlend = true)
    {
        GuiPaint.Picture(position, image, color, ScaleMode.StretchToFill, 0f, texCoords);
    }

    public static void BeginGroup(Rect position)
    {
        GuiPaint.Push(position, default);
    }

    public static void BeginGroup(Rect position, GUIContent content)
    {
        BeginGroup(position, content, skin.box);
    }

    public static void BeginGroup(Rect position, GUIStyle style)
    {
        BeginGroup(position, GUIContent.none, style);
    }

    public static void BeginGroup(Rect position, GUIContent content, GUIStyle style)
    {
        style.Draw(position, content, isHover: false, isActive: false, on: false, hasKeyboardFocus: false);
        GuiPaint.Push(position, default);
    }

    public static void EndGroup()
    {
        GuiPaint.Pop();
    }

    public static void BeginClip(Rect position)
    {
        GuiPaint.Push(position, default);
    }

    public static void EndClip()
    {
        GuiPaint.Pop();
    }

    public static Vector2 BeginScrollView(Rect position, Vector2 scrollPosition, Rect viewRect)
    {
        return BeginScrollView(position, scrollPosition, viewRect, alwaysShowHorizontal: false, alwaysShowVertical: false);
    }

    public static Vector2 BeginScrollView(Rect position, Vector2 scrollPosition, Rect viewRect, bool alwaysShowHorizontal, bool alwaysShowVertical)
    {
        bool flag = alwaysShowVertical || viewRect.height > position.height;
        bool flag2 = alwaysShowHorizontal || viewRect.width > position.width - (float)(flag ? 15 : 0);
        if (flag2 && !flag)
        {
            flag = viewRect.height > position.height - 15f;
        }
        float num = position.width - (float)(flag ? 15 : 0);
        float num2 = position.height - (float)(flag2 ? 15 : 0);
        int controlID = GUIUtility.GetControlID(FocusType.Passive);
        Rolling rolling = (Rolling)GUIUtility.GetStateObject(typeof(Rolling), controlID);
        if (rolling.on)
        {
            scrollPosition = rolling.at;
        }
        if (flag)
        {
            scrollPosition.y = VerticalScrollbar(new Rect(position.xMax - 15f, position.y, 15f, num2), scrollPosition.y, num2, 0f, Mathf.Max(num2, viewRect.height));
        }
        if (flag2)
        {
            scrollPosition.x = HorizontalScrollbar(new Rect(position.x, position.yMax - 15f, num, 15f), scrollPosition.x, num, 0f, Mathf.Max(num, viewRect.width));
        }
        if (E.type == EventType.ScrollWheel && Over(position))
        {
            scrollPosition += E.delta * 10f;
            E.Use();
        }
        scrollPosition = new Vector2(Mathf.Clamp(scrollPosition.x, 0f, Mathf.Max(0f, viewRect.width - num)), Mathf.Clamp(scrollPosition.y, 0f, Mathf.Max(0f, viewRect.height - num2)));
        rolling.on = false;
        scrolls.Push((new Rect(position.x, position.y, num, num2), viewRect, rolling, controlID));
        rolling.at = scrollPosition;
        GuiPaint.Push(new Rect(position.x, position.y, num, num2), scrollPosition + new Vector2(0f - viewRect.x, 0f - viewRect.y));
        return scrollPosition;
    }

    public static void EndScrollView()
    {
        GuiPaint.Pop();
        if (scrolls.TryPop(out (Rect, Rect, Rolling, int) result) && enabled)
        {
            if (E.type == EventType.MouseDown && Over(result.Item1))
            {
                GUIUtility.hotControl = result.Item4;
                result.Item3.from = E.mousePosition;
                E.Use();
            }
            else if (E.type == EventType.MouseDrag && GUIUtility.hotControl == result.Item4)
            {
                result.Item3.at += result.Item3.from - E.mousePosition;
                result.Item3.from = E.mousePosition;
                result.Item3.on = true;
                E.Use();
            }
        }
    }

    public static Rect Window(int id, Rect clientRect, WindowFunction func, GUIContent content)
    {
        return Window(id, clientRect, func, content, skin.window);
    }

    public static Rect Window(int id, Rect clientRect, WindowFunction func, string text)
    {
        return Window(id, clientRect, func, (GUIContent)text);
    }

    public static Rect Window(int id, Rect clientRect, WindowFunction func, string text, GUIStyle style)
    {
        return Window(id, clientRect, func, (GUIContent)text, style);
    }

    public static Rect ModalWindow(int id, Rect clientRect, WindowFunction func, string text)
    {
        BringWindowToFront(id);
        return Window(id, clientRect, func, text);
    }

    public static Rect Window(int id, Rect clientRect, WindowFunction func, GUIContent title, GUIStyle style)
    {
        return Win_(id, clientRect, func, title, style, lay: false);
    }

    internal static Rect Win_(int id, Rect r, WindowFunction f, GUIContent c, GUIStyle s, bool lay)
    {
        if (Form.On) { Form.Now.Ask(); return r; }
        if (!wins.TryGetValue(id, out var value))
        {
            Dictionary<int, Win> dictionary = wins;
            Win win = new Win
            {
                id = id,
                order = ++top,
                r = r
            };
            value = win;
            dictionary[id] = win;
        }
        else if (value.moved)
        {
            r = value.r;
            value.moved = false;
        }
        value.r = r;
        value.f = f;
        value.c = c;
        value.s = s;
        value.lay = lay;
        value.seen = turn;
        return r;
    }

    public static void BringWindowToFront(int windowID)
    {
        if (wins.TryGetValue(windowID, out var value))
        {
            value.order = ++top;
        }
    }

    public static void FocusWindow(int windowID)
    {
        BringWindowToFront(windowID);
    }

    public static void DragWindow()
    {
        DragWindow(new Rect(0f, 0f, 100000f, 100000f));
    }

    public static void DragWindow(Rect position)
    {
        if (inside != null)
        {
            int controlID = GUIUtility.GetControlID(FocusType.Passive);
            EventType typeForControl = E.GetTypeForControl(controlID);
            if (typeForControl == EventType.MouseDown && Over(position))
            {
                GUIUtility.hotControl = controlID;
                inside.grab = E.mousePosition;
                E.Use();
            }
            else if (typeForControl == EventType.MouseDrag && GUIUtility.hotControl == controlID)
            {
                Vector2 vector = E.mousePosition - inside.grab;
                inside.r = new Rect(inside.r.x + vector.x, inside.r.y + vector.y, inside.r.width, inside.r.height);
                inside.moved = true;
                E.Use();
            }
        }
    }

    /// The windows that OnGUI code of one place has open. Each editor window has its own ones.
    internal static object Wins(object mine)
    {
        object was = wins;
        wins = (mine as Dictionary<int, Win>) ?? new Dictionary<int, Win>();
        return was;
    }

    internal static void Windows(bool lay)
    {
        Win[] array = wins.Values.Where((Win w) => w.seen != turn).ToArray();
        foreach (Win win in array)
        {
            wins.Remove(win.id);
        }
        turn++;
        Win[] array2 = wins.Values.OrderBy((Win w) => w.order).ToArray();
        EventType type = E.type;
        if (type != EventType.Repaint && type != EventType.Layout)
        {
            Array.Reverse(array2);
        }
        array = array2;
        for (int num = 0; num < array.Length; num++)
        {
            Win win2 = (inside = array[num]);
            Fresh();
            GUIUtility.next = (GuiPaint.pen != null ? 500000000 : 1000000) + win2.id * 10000;
            if (GuiPaint.pen != null) Form.Now?.covers.Add((Form.Now.placed.Count, win2.r));
            bool flag = E.type == EventType.MouseDown && Over(win2.r);
            if (flag)
            {
                win2.order = ++top;
            }
            win2.s.Draw(new Rect(win2.r.x, win2.r.y, win2.r.width, win2.r.height), win2.c, isHover: false, isActive: false, on: false, hasKeyboardFocus: false);
            GuiPaint.Push(win2.r, default);
            GUILayoutUtility.Begin(win2, win2.r, win2.s.padding, win2.lay);
            try
            {
                win2.f(win2.id);
            }
            catch (ExitGUIException)
            {
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            Vector2 vector = GUILayoutUtility.End();
            if ((win2.lay & lay) && vector != default(Vector2))
            {
                win2.r = new Rect(win2.r.x, win2.r.y, Mathf.Max(win2.r.width, vector.x + (float)win2.s.padding.horizontal), Mathf.Max(win2.r.height, vector.y + (float)win2.s.padding.vertical));
                win2.moved = true;
            }
            GuiPaint.Pop();
            if (flag && E.type == EventType.MouseDown)
            {
                E.Use();
            }
        }
        inside = null;
    }

    internal static void Forget()
    {
        wins.Clear();
        named.Clear();
        scrolls.Clear();
        GUIUtility.Forget();
        plain = null;
    }
}

[AttributeUsage(AttributeTargets.Field)]
public sealed class MultilineAttribute(int lines = 3) : PropertyAttribute
{
    public readonly int lines = lines;
}

public sealed partial class Event
{
    public static Event current { get; set; } = new Event();

    public EventType type { get; set; } = EventType.Repaint;

    public EventType rawType => type;

    private Vector2 mouse;

    public Vector2 mousePosition { get { if (Form.On) Form.Now.Ask(); return mouse; } set => mouse = value; }

    public Vector2 delta { get; set; }

    public int button { get; set; }

    public int clickCount { get; set; } = 1;

    public KeyCode keyCode { get; set; }

    public char character { get; set; }

    private bool? shift_;

    public bool shift { get => shift_ ?? (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)); set => shift_ = value; }

    private bool? control_;

    public bool control { get => control_ ?? (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)); set => control_ = value; }

    private bool? alt_;

    public bool alt { get => alt_ ?? (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)); set => alt_ = value; }


    public bool isMouse => type <= EventType.MouseDrag;

    public bool isKey
    {
        get
        {
            EventType eventType = type;
            return eventType == EventType.KeyDown || eventType == EventType.KeyUp;
        }
    }

    public void Use()
    {
        EventType eventType = type;
        if (eventType != EventType.Repaint && eventType != EventType.Layout)
        {
            type = EventType.Used;
        }
    }

    public EventType GetTypeForControl(int controlID)
    {
        if (GUIUtility.hotControl == 0 || GUIUtility.hotControl == controlID || !isMouse)
        {
            return type;
        }
        return EventType.Ignore;
    }

    public static bool KeyboardEvent(KeyCode k)
    {
        if (current.type == EventType.KeyDown)
        {
            return current.keyCode == k;
        }
        return false;
    }
}

public struct AudioConfiguration
{
    public AudioSpeakerMode speakerMode;

    public int dspBufferSize;

    public int sampleRate;

    public int numRealVoices;

    public int numVirtualVoices;
}

public enum RenderTextureReadWrite
{
    Default,
    Linear,
    sRGB
}

public enum SingleChannel
{
    Alpha,
    Red
}

public enum FocusType
{
    Keyboard,
    Passive
}

[Serializable]
public sealed class TextureImport
{
    public TextureImporterType textureType;

    [Tooltip("Cube makes a sky or reflections from a panorama or from six pictures in a row. The others cut a sheet into layers")]
    public TextureShape textureShape;

    [Min(1f)]
    public int columns = 4;

    [Min(1f)]
    public int rows = 4;

    [Header("Colour")]
    [Tooltip("On for pictures people look at. Off for numbers kept in a picture")]
    public bool sRGB = true;

    public TextureAlphaSource alphaSource = TextureAlphaSource.InputTextureAlpha;

    [Tooltip("Spreads the colours into the see-through part, so that edges have no dark line")]
    public bool alphaIsTransparency;

    public SingleChannel channel;

    [Tooltip("Makes the normals from how bright the picture is")]
    public bool createFromGrayscale;

    [Range(0f, 0.3f)]
    public float bumpiness = 0.1f;

    public NormalFilter filtering = NormalFilter.Smooth;

    [Tooltip("For normal maps made for DirectX")]
    public bool flipGreenChannel;

    public TextureSwizzle swizzleR;

    public TextureSwizzle swizzleG = TextureSwizzle.G;

    public TextureSwizzle swizzleB = TextureSwizzle.B;

    public TextureSwizzle swizzleA = TextureSwizzle.A;

    [Header("Smaller copies")]
    [Tooltip("What changes a size that is not 2, 4, 8, 16 ...")]
    public TextureNpot nonPowerOfTwo;

    [Tooltip("Keeps smaller copies for far away, so that the picture does not flicker")]
    public bool generateMipMaps = true;

    [Tooltip("Leaves and fences stay as thick far away")]
    public bool mipMapsPreserveCoverage;

    [Range(0f, 1f)]
    public float alphaCutoff = 0.5f;

    [Tooltip("Turns the far copies gray, for fine patterns")]
    public bool fadeoutToGray;

    [Range(0f, 12f)]
    public int fadeStart = 1;

    [Range(0f, 12f)]
    public int fadeEnd = 3;

    [Header("Edges")]
    [HideInInspector]
    public int at;

    public TextureWrapChoice wrapMode;

    public TextureWrapMode wrapU;

    public TextureWrapMode wrapV;

    public FilterMode filterMode = FilterMode.Trilinear;

    [Range(0f, 16f)]
    [Tooltip("Keeps floors sharp when seen from low")]
    public int anisoLevel = 1;

    [Header("Size in the game")]
    [Tooltip("Bigger pictures are made smaller")]
    public int maxSize = 4096;

    [Tooltip("Takes a quarter of the memory or less, and draws faster. High takes longer to make")]
    public TextureCompression compression;

    public static readonly int[] Sizes = new int[8] { 32, 64, 128, 256, 512, 1024, 2048, 4096 };

    [NonSerialized]
    private string print = "";

    private static readonly float[] toL = (from i in Enumerable.Range(0, 256)
        select new Color((float)i / 255f, 0f, 0f).linear.r).ToArray();

    private static readonly byte[] toS = (from i in Enumerable.Range(0, 4097)
        select (byte)(new Color((float)i / 4096f, 0f, 0f).gamma.r * 255f + 0.5f)).ToArray();

    public bool Linear
    {
        get
        {
            TextureImporterType textureImporterType = textureType;
            if (textureImporterType != TextureImporterType.NormalMap && textureImporterType != TextureImporterType.SingleChannel && textureImporterType != TextureImporterType.Data)
            {
                if (textureType == TextureImporterType.Default)
                {
                    return !sRGB;
                }
                return false;
            }
            return true;
        }
    }

    public static TextureImport Of(JsonObject meta)
    {
        TextureImport textureImport = new TextureImport();
        if (meta == null)
        {
            return textureImport;
        }
        TextureImport textureImport2 = textureImport;
        textureImport2.textureType = ((string?)meta["type"]) switch
        {
            "normal" => TextureImporterType.NormalMap, 
            "data" => TextureImporterType.Data, 
            "sprite" => TextureImporterType.Sprite, 
            _ => TextureImporterType.Default, 
        };
        if (textureImport.textureType == TextureImporterType.Sprite)
        {
            textureImport.Kind(textureImport.textureType);
        }
        if (Enum.TryParse<FilterMode>((string?)meta["filter"], out var result))
        {
            textureImport.filterMode = result;
        }
        if (Enum.TryParse<TextureWrapChoice>((string?)meta["wrap"], out var result2))
        {
            textureImport.wrapMode = result2;
        }
        if (meta["texture"] is JsonObject o)
        {
            Json.Fill(textureImport, o, (JsonNode _, Type _) => (Object)null);
        }
        return textureImport;
    }

    public void Kind(TextureImporterType k)
    {
        textureType = k;
        switch (k)
        {
        case TextureImporterType.Sprite:
            generateMipMaps = false;
            wrapMode = TextureWrapChoice.Clamp;
            filterMode = FilterMode.Bilinear;
            alphaIsTransparency = true;
            textureShape = TextureShape.Texture2D;
            break;
        case TextureImporterType.Default:
            generateMipMaps = true;
            break;
        case TextureImporterType.NormalMap:
        case TextureImporterType.Data:
            generateMipMaps = true;
            textureShape = TextureShape.Texture2D;
            break;
        }
    }

    public Asset Make(byte[] file, JsonObject meta)
    {
        Texture2D texture2D = new Texture2D(1, 1, Linear)
        {
            filterMode = filterMode,
            mipmaps = generateMipMaps,
            anisoLevel = anisoLevel,
            alphaIsTransparency = alphaIsTransparency
        };
        texture2D.wrapMode = wrapMode switch
        {
            TextureWrapChoice.Clamp => TextureWrapMode.Clamp, 
            TextureWrapChoice.Mirror => TextureWrapMode.Mirror, 
            _ => TextureWrapMode.Repeat, 
        };
        if (wrapMode == TextureWrapChoice.PerAxis)
        {
            texture2D.wrapModeU = wrapU;
            texture2D.wrapModeV = wrapV;
        }
        if (textureType == TextureImporterType.Sprite)
        {
            texture2D.sheet = new SpriteSheet();
            if (meta?["sheet"] is JsonObject n)
            {
                Json.Read(n, texture2D.sheet, (JsonNode _, Type _) => (Object)null);
            }
        }
        if (!texture2D.LoadImage(file))
        {
            return null;
        }
        if (meta?["atlas"] is JsonObject at) { texture2D.atlas = at; if ((bool?)at["stub"] == true) { texture2D.shrunk = (float)at["k"]; return texture2D; } }
        if (compression != TextureCompression.None)
        {
            print = Convert.ToHexString(MD5.HashData(file));
        }
        Work(texture2D);
        return textureShape switch
        {
            TextureShape.Cube => (Asset)Cube(texture2D), 
            TextureShape.Texture2DArray => Layers(texture2D), 
            TextureShape.Texture3D => Solid(texture2D), 
            _ => texture2D, 
        };
    }

    private static bool Pow(int v)
    {
        return (v & (v - 1)) == 0;
    }

    private int Pot(int v)
    {
        int num;
        for (num = 1; num < v; num *= 2)
        {
        }
        return nonPowerOfTwo switch
        {
            TextureNpot.ToLarger => num, 
            TextureNpot.ToSmaller => Pow(v) ? v : (num / 2), 
            _ => (num - v < v - num / 2) ? num : Math.Max(1, num / 2), 
        };
    }

    private void Work(Texture2D t)
    {
        int num = t.width;
        int num2 = t.height;
        if (nonPowerOfTwo != TextureNpot.None && textureType != TextureImporterType.Sprite)
        {
            num = Pot(num);
            num2 = Pot(num2);
        }
        if (Math.Max(num, num2) > maxSize)
        {
            float num3 = (float)maxSize / (float)Math.Max(num, num2);
            num = Math.Max(1, Mathf.RoundToInt((float)num * num3));
            num2 = Math.Max(1, Mathf.RoundToInt((float)num2 * num3));
        }
        if (t.isHdr)
        {
            if (num != t.width || num2 != t.height)
            {
                t.Shrink(num, num2);
            }
            t.Touched();
            return;
        }
        if (num != t.width || num2 != t.height)
        {
            int width = t.width;
            t.Take(num, num2, t.Scaled(num, num2));
            t.shrunk = (float)num / (float)width;
        }
        byte[] raw = t.Raw;
        int num4 = num * num2;
        if (textureType == TextureImporterType.SingleChannel)
        {
            for (int i = 0; i < num4; i++)
            {
                int num5 = i * 4;
                byte b = ((alphaSource == TextureAlphaSource.InputTextureAlpha) ? raw[num5 + 3] : ((byte)(raw[num5] * 54 + raw[num5 + 1] * 183 + raw[num5 + 2] * 19 >> 8)));
                if (channel == SingleChannel.Alpha)
                {
                    int num6 = num5 + 1;
                    byte b2;
                    raw[num5 + 2] = (b2 = byte.MaxValue);
                    raw[num5] = (raw[num6] = b2);
                    raw[num5 + 3] = b;
                }
                else
                {
                    raw[num5] = b;
                    raw[num5 + 1] = (raw[num5 + 2] = 0);
                    raw[num5 + 3] = byte.MaxValue;
                }
            }
        }
        else if (alphaSource != TextureAlphaSource.InputTextureAlpha)
        {
            for (int j = 0; j < num4; j++)
            {
                int num7 = j * 4;
                raw[num7 + 3] = ((alphaSource == TextureAlphaSource.None) ? byte.MaxValue : ((byte)(raw[num7] * 54 + raw[num7 + 1] * 183 + raw[num7 + 2] * 19 >> 8)));
            }
        }
        if (textureType == TextureImporterType.NormalMap)
        {
            if (createFromGrayscale)
            {
                Bump(raw, num, num2);
            }
            if (flipGreenChannel)
            {
                for (int k = 1; k < raw.Length; k += 4)
                {
                    raw[k] = (byte)(255 - raw[k]);
                }
            }
        }
        if (swizzleR != TextureSwizzle.R || swizzleG != TextureSwizzle.G || swizzleB != TextureSwizzle.B || swizzleA != TextureSwizzle.A)
        {
            for (int l = 0; l < raw.Length; l += 4)
            {
                byte r = raw[l];
                byte g = raw[l + 1];
                byte b3 = raw[l + 2];
                byte a = raw[l + 3];
                ref byte reference = ref raw[l];
                ref byte reference2 = ref raw[l + 1];
                ref byte reference3 = ref raw[l + 2];
                ref byte reference4 = ref raw[l + 3];
                byte b2 = S(swizzleR);
                byte b4 = S(swizzleG);
                byte b5 = S(swizzleB);
                byte b6 = S(swizzleA);
                reference = b2;
                reference2 = b4;
                reference3 = b5;
                reference4 = b6;
                byte S(TextureSwizzle s)
                {
                    return s switch
                    {
                        TextureSwizzle.R => r, 
                        TextureSwizzle.G => g, 
                        TextureSwizzle.B => b3, 
                        TextureSwizzle.A => a, 
                        TextureSwizzle.OneMinusR => (byte)(255 - r), 
                        TextureSwizzle.OneMinusG => (byte)(255 - g), 
                        TextureSwizzle.OneMinusB => (byte)(255 - b3), 
                        TextureSwizzle.OneMinusA => (byte)(255 - a), 
                        TextureSwizzle.One => byte.MaxValue, 
                        _ => (byte)0, 
                    };
                }
            }
        }
        if (alphaIsTransparency)
        {
            TextureImporterType textureImporterType = textureType;
            if ((textureImporterType == TextureImporterType.Default || textureImporterType == TextureImporterType.Sprite) && alphaIsTransparency)
            {
                Bleed(raw, num, num2);
            }
        }
        if (generateMipMaps && (mipMapsPreserveCoverage || fadeoutToGray))
        {
            t.chain = Mips(raw, num, num2, !Linear, mipMapsPreserveCoverage ? alphaCutoff : (-1f), fadeoutToGray ? fadeStart : (-1), fadeEnd);
        }
        t.squeeze = compression;
        if (compression != TextureCompression.None)
        {
            t.key = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(Json.Block(this, (Object _) => (JsonNode)null).ToJsonString() + t.width + "x" + t.height + print)));
        }
        t.Touched();
    }

    private void Bump(byte[] p, int w, int h)
    {
        float[] g = new float[w * h];
        for (int i = 0; i < g.Length; i++)
        {
            g[i] = ((float)(int)p[i * 4] * 0.2126f + (float)(int)p[i * 4 + 1] * 0.7152f + (float)(int)p[i * 4 + 2] * 0.0722f) / 255f;
        }
        float k = bumpiness * 20f;
        bool wrap = wrapMode != TextureWrapChoice.Clamp;
        Parallel.For(0, h, (int y) =>
        {
            for (int j = 0; j < w; j++)
            {
                float num;
                float num2;
                if (filtering == NormalFilter.Smooth)
                {
                    num = (At(j + 1, y - 1) + 2f * At(j + 1, y) + At(j + 1, y + 1) - At(j - 1, y - 1) - 2f * At(j - 1, y) - At(j - 1, y + 1)) / 4f;
                    num2 = (At(j - 1, y + 1) + 2f * At(j, y + 1) + At(j + 1, y + 1) - At(j - 1, y - 1) - 2f * At(j, y - 1) - At(j + 1, y - 1)) / 4f;
                }
                else
                {
                    num = At(j + 1, y) - At(j - 1, y);
                    num2 = At(j, y + 1) - At(j, y - 1);
                }
                Vector3 normalized = new Vector3((0f - num) * k, (0f - num2) * k, 1f).normalized;
                int num3 = (y * w + j) * 4;
                p[num3] = (byte)(normalized.x * 127.5f + 128f);
                p[num3 + 1] = (byte)(normalized.y * 127.5f + 128f);
                p[num3 + 2] = (byte)(normalized.z * 127.5f + 128f);
                p[num3 + 3] = byte.MaxValue;
            }
        });
        float At(int x, int y)
        {
            if (wrap)
            {
                x = (x % w + w) % w;
                y = (y % h + h) % h;
            }
            else
            {
                x = Math.Clamp(x, 0, w - 1);
                y = Math.Clamp(y, 0, h - 1);
            }
            return g[y * w + x];
        }
    }

    private static void Bleed(byte[] p, int w, int h)
    {
        int num = w * h;
        Queue<int> q = new Queue<int>();
        bool[] done = new bool[num];
        for (int i = 0; i < num; i++)
        {
            if (p[i * 4 + 3] > 0)
            {
                done[i] = true;
            }
        }
        for (int j = 0; j < num; j++)
        {
            if (done[j])
            {
                int num2 = j % w;
                int num3 = j / w;
                if ((num2 > 0 && !done[j - 1]) || (num2 < w - 1 && !done[j + 1]) || (num3 > 0 && !done[j - w]) || (num3 < h - 1 && !done[j + w]))
                {
                    q.Enqueue(j);
                }
            }
        }
        if (q.Count == 0)
        {
            return;
        }
        while (true)
        {
            if (q.TryDequeue(out var i2))
            {
                int num4 = i2 % w;
                int num5 = i2 / w;
                if (num4 > 0)
                {
                    To(i2 - 1);
                }
                if (num4 < w - 1)
                {
                    To(i2 + 1);
                }
                if (num5 > 0)
                {
                    To(i2 - w);
                }
                if (num5 < h - 1)
                {
                    To(i2 + w);
                }
                continue;
            }
            break;
            void To(int num6)
            {
                if (!done[num6])
                {
                    done[num6] = true;
                    p[num6 * 4] = p[i2 * 4];
                    p[num6 * 4 + 1] = p[i2 * 4 + 1];
                    p[num6 * 4 + 2] = p[i2 * 4 + 2];
                    q.Enqueue(num6);
                }
            }
        }
    }

    public static byte[][] Mips(byte[] p, int w, int h, bool srgb, float cover = -1f, int fade0 = -1, int fade1 = 0)
    {
        List<byte[]> list = new List<byte[]> { p };
        int num = w;
        int num2 = h;
        float num3 = ((cover >= 0f) ? Part(p, cover, 1f) : 0f);
        while (num > 1 || num2 > 1)
        {
            int a = Math.Max(1, num / 2);
            int num4 = Math.Max(1, num2 / 2);
            byte[] s = list[list.Count - 1];
            byte[] o = new byte[a * num4 * 4];
            int w2 = num;
            int h2 = num2;
            Parallel.For(0, num4, (int y) =>
            {
                for (int i = 0; i < a; i++)
                {
                    int num15 = Math.Min(i * 2, w2 - 1);
                    int num16 = Math.Min(num15 + 1, w2 - 1);
                    int num17 = Math.Min(y * 2, h2 - 1);
                    int num18 = Math.Min(num17 + 1, h2 - 1);
                    int num19 = (num17 * w2 + num15) * 4;
                    int num20 = (num17 * w2 + num16) * 4;
                    int num21 = (num18 * w2 + num15) * 4;
                    int num22 = (num18 * w2 + num16) * 4;
                    int num23 = (y * a + i) * 4;
                    for (int j = 0; j < 3; j++)
                    {
                        o[num23 + j] = (srgb ? toS[(int)((toL[s[num19 + j]] + toL[s[num20 + j]] + toL[s[num21 + j]] + toL[s[num22 + j]]) * 1024f + 0.5f)] : ((byte)((s[num19 + j] + s[num20 + j] + s[num21 + j] + s[num22 + j] + 2) / 4)));
                    }
                    o[num23 + 3] = (byte)((s[num19 + 3] + s[num20 + 3] + s[num21 + 3] + s[num22 + 3] + 2) / 4);
                }
            });
            list.Add(o);
            num = a;
            num2 = num4;
        }
        if (cover >= 0f)
        {
            for (int num5 = 1; num5 < list.Count; num5++)
            {
                float num6 = 0f;
                float num7 = 4f;
                for (int num8 = 0; num8 < 10; num8++)
                {
                    float num9 = (num6 + num7) / 2f;
                    if (Part(list[num5], cover, num9) < num3)
                    {
                        num6 = num9;
                    }
                    else
                    {
                        num7 = num9;
                    }
                }
                float num10 = num7;
                byte[] array = list[num5];
                for (int num11 = 3; num11 < array.Length; num11 += 4)
                {
                    array[num11] = (byte)Math.Min(255f, (float)(int)array[num11] * num10);
                }
            }
        }
        if (fade0 >= 0)
        {
            for (int num12 = 1; num12 < list.Count; num12++)
            {
                float num13 = Mathf.InverseLerp(fade0, Math.Max(fade0 + 1, fade1), num12);
                if (num13 <= 0f)
                {
                    continue;
                }
                byte[] array2 = list[num12];
                for (int num14 = 0; num14 < array2.Length; num14++)
                {
                    if (num14 % 4 != 3)
                    {
                        array2[num14] = (byte)Mathf.Lerp((int)array2[num14], 128f, num13);
                    }
                }
            }
        }
        return list.ToArray();
    }

    private static float Part(byte[] p, float cut, float k)
    {
        int num = 0;
        for (int i = 3; i < p.Length; i += 4)
        {
            if ((float)(int)p[i] * k > cut * 255f)
            {
                num++;
            }
        }
        return (float)num * 4f / (float)p.Length;
    }

    private Cubemap Cube(Texture2D t)
    {
        int width = t.width;
        int height = t.height;
        bool flag = width == height * 6;
        bool flag2 = height == width * 6;
        bool flag3 = width * 3 == height * 4;
        int num;
        if (flag)
        {
            num = height;
        }
        else if (flag2)
        {
            num = width;
        }
        else
        {
            num = (flag3 ? (width / 4) : Mathf.Clamp(height / 2, 16, 1024));
        }
        Cubemap cubemap = new Cubemap(num, t.isHdr ? TextureFormat.RGBAHalf : TextureFormat.RGBA32)
        {
            name = t.name,
            filterMode = filterMode
        };
        for (int i = 0; i < 6; i++)
        {
            Color[] array = new Color[num * num];
            (int, int) tuple = i switch
            {
                0 => (2, 1), 
                1 => (0, 1), 
                2 => (1, 2), 
                3 => (1, 0), 
                4 => (1, 1), 
                _ => (3, 1), 
            };
            int item = tuple.Item1;
            int item2 = tuple.Item2;
            for (int j = 0; j < num; j++)
            {
                for (int k = 0; k < num; k++)
                {
                    Color color;
                    if (flag)
                    {
                        color = t.GetPixel(i * num + k, j);
                    }
                    else if (flag2)
                    {
                        color = t.GetPixel(k, (5 - i) * num + j);
                    }
                    else if (flag3)
                    {
                        color = t.GetPixel(item * num + k, item2 * num + j);
                    }
                    else
                    {
                        float num2 = ((float)k + 0.5f) / (float)num * 2f - 1f;
                        float num3 = ((float)j + 0.5f) / (float)num * 2f - 1f;
                        Vector3 normalized = (i switch
                        {
                            0 => new Vector3(1f, num3, 0f - num2), 
                            1 => new Vector3(-1f, num3, num2), 
                            2 => new Vector3(num2, 1f, 0f - num3), 
                            3 => new Vector3(num2, -1f, num3), 
                            4 => new Vector3(num2, num3, 1f), 
                            _ => new Vector3(0f - num2, num3, -1f), 
                        }).normalized;
                        color = t.GetPixelBilinear(MathF.Atan2(normalized.x, normalized.z) / ((float)Math.PI * 2f) + 0.5f, MathF.Asin(Mathf.Clamp(normalized.y, -1f, 1f)) / (float)Math.PI + 0.5f);
                    }
                    array[j * num + k] = color;
                }
            }
            cubemap.SetPixels(array, (CubemapFace)i);
        }
        cubemap.Apply();
        return cubemap;
    }

    private (int w, int h, List<Color[]> l) Cut(Texture2D t)
    {
        int num = Math.Max(1, columns);
        int num2 = Math.Max(1, rows);
        int num3 = Math.Max(1, t.width / num);
        int num4 = Math.Max(1, t.height / num2);
        List<Color[]> list = new List<Color[]>();
        for (int num5 = num2 - 1; num5 >= 0; num5--)
        {
            for (int i = 0; i < num; i++)
            {
                list.Add(t.GetPixels(i * num3, num5 * num4, num3, num4));
            }
        }
        return (w: num3, h: num4, l: list);
    }

    private Texture2DArray Layers(Texture2D t)
    {
        (int w, int h, List<Color[]> l) tuple = Cut(t);
        int item = tuple.w;
        int item2 = tuple.h;
        List<Color[]> item3 = tuple.l;
        Texture2DArray texture2DArray = new Texture2DArray(item, item2, item3.Count)
        {
            name = t.name,
            filterMode = filterMode,
            wrapMode = t.wrapMode
        };
        for (int i = 0; i < item3.Count; i++)
        {
            texture2DArray.SetPixels(item3[i], i);
        }
        texture2DArray.Apply();
        return texture2DArray;
    }

    private Texture3D Solid(Texture2D t)
    {
        (int w, int h, List<Color[]> l) tuple = Cut(t);
        int item = tuple.w;
        int item2 = tuple.h;
        List<Color[]> item3 = tuple.l;
        Texture3D texture3D = new Texture3D(item, item2, item3.Count);
        texture3D.name = t.name;
        texture3D.filterMode = filterMode;
        texture3D.wrapMode = t.wrapMode;
        texture3D.SetPixels(item3.SelectMany((Color[] x) => x).ToArray());
        texture3D.Apply();
        return texture3D;
    }
}

public enum TransparencySortMode
{
    Default,
    Perspective,
    Orthographic,
    CustomAxis
}

[AttributeUsage(AttributeTargets.Field)]
public sealed class NonReorderableAttribute : PropertyAttribute
{
}

public enum TextureSwizzle
{
    R,
    G,
    B,
    A,
    OneMinusR,
    OneMinusG,
    OneMinusB,
    OneMinusA,
    Zero,
    One
}

internal sealed class GameSync : SynchronizationContext
{
    internal static readonly GameSync one = new GameSync();

    public override void Post(SendOrPostCallback d, object s)
    {
        Host.Post(() =>
        {
            if (Runtime.isPlaying)
            {
                d(s);
            }
        });
    }

    public override void Send(SendOrPostCallback d, object s)
    {
        d(s);
    }
}

public class AsyncInstantiateOperation<T> : AsyncOperation where T : Object
{
    public T[] Result { get; internal set; } = Array.Empty<T>();

    public void WaitForCompletion()
    {
    }
}

public static class HumanTrait
{
    internal readonly record struct Muscle(string name, HumanBodyBones bone, Vector3 axis, float min, float max, bool twist);

    internal static readonly Muscle[] all = Make();

    private static readonly Dictionary<HumanBodyBones, int[]> of = (from x in all.Select((Muscle m, int i) => (bone: m.bone, i: i))
        group x by x.bone).ToDictionary((IGrouping<HumanBodyBones, (HumanBodyBones bone, int i)> g) => g.Key, (IGrouping<HumanBodyBones, (HumanBodyBones bone, int i)> g) => g.Select(((HumanBodyBones bone, int i) x) => x.i).ToArray());

    public static int MuscleCount => all.Length;

    public static string[] MuscleName => all.Select((Muscle m) => m.name).ToArray();

    public static int BoneCount => 55;

    public static string[] BoneName => Enum.GetNames<HumanBodyBones>().Take(BoneCount).ToArray();

    public static int RequiredBoneCount => Avatar.Needed.Length;

    private static Muscle[] Make()
    {
        List<Muscle> l = new List<Muscle>();
        Vector3 vector = new Vector3(1f, 0f, 0f);
        Vector3 vector2 = new Vector3(0f, 1f, 0f);
        Vector3 vector3 = new Vector3(0f, 0f, 1f);
        (string, HumanBodyBones, float)[] array = new (string, HumanBodyBones, float)[3]
        {
            ("Spine", HumanBodyBones.Spine, 40f),
            ("Chest", HumanBodyBones.Chest, 40f),
            ("UpperChest", HumanBodyBones.UpperChest, 20f)
        };
        for (int i = 0; i < array.Length; i++)
        {
            var (text, b, num) = array[i];
            M(text + " Front-Back", b, -vector, 0f - num, num);
            M(text + " Left-Right", b, -vector3, 0f - num, num);
            M(text + " Twist Left-Right", b, vector2, 0f - num, num, tw: true);
        }
        (string, HumanBodyBones)[] array2 = new (string, HumanBodyBones)[2]
        {
            ("Neck", HumanBodyBones.Neck),
            ("Head", HumanBodyBones.Head)
        };
        for (int i = 0; i < array2.Length; i++)
        {
            var (text2, b2) = array2[i];
            M(text2 + " Nod Down-Up", b2, -vector, -40f, 40f);
            M(text2 + " Tilt Left-Right", b2, -vector3, -40f, 40f);
            M(text2 + " Turn Left-Right", b2, vector2, -40f, 40f, tw: true);
        }
        string[] array3 = new string[2] { "Left", "Right" };
        foreach (string text3 in array3)
        {
            HumanBodyBones b3 = ((text3 == "Left") ? HumanBodyBones.LeftEye : HumanBodyBones.RightEye);
            M(text3 + " Eye Down-Up", b3, -vector, -10f, 15f);
            M(text3 + " Eye In-Out", b3, (text3 == "Left") ? (-vector2) : vector2, -20f, 20f);
        }
        M("Jaw Close", HumanBodyBones.Jaw, -vector, -10f, 10f);
        M("Jaw Left-Right", HumanBodyBones.Jaw, vector2, -10f, 10f);
        array3 = new string[2] { "Left", "Right" };
        foreach (string text4 in array3)
        {
            float num2 = ((!(text4 == "Left")) ? 1 : (-1));
            M(text4 + " Upper Leg Front-Back", B(text4 + "UpperLeg"), vector, -90f, 50f);
            M(text4 + " Upper Leg In-Out", B(text4 + "UpperLeg"), vector3 * num2, -60f, 60f);
            M(text4 + " Upper Leg Twist In-Out", B(text4 + "UpperLeg"), vector2 * num2, -60f, 60f, tw: true);
            M(text4 + " Lower Leg Stretch", B(text4 + "LowerLeg"), -vector, -80f, 80f);
            M(text4 + " Lower Leg Twist In-Out", B(text4 + "LowerLeg"), vector2 * num2, -90f, 90f, tw: true);
            M(text4 + " Foot Up-Down", B(text4 + "Foot"), vector, -50f, 50f);
            M(text4 + " Foot Twist In-Out", B(text4 + "Foot"), vector2 * num2, -30f, 30f);
            M(text4 + " Toes Up-Down", B(text4 + "Toes"), vector, -50f, 50f);
        }
        array3 = new string[2] { "Left", "Right" };
        foreach (string text5 in array3)
        {
            float num3 = ((!(text5 == "Left")) ? 1 : (-1));
            M(text5 + " Shoulder Down-Up", B(text5 + "Shoulder"), vector3 * num3, -15f, 30f);
            M(text5 + " Shoulder Front-Back", B(text5 + "Shoulder"), vector2 * num3, -15f, 15f);
            M(text5 + " Arm Down-Up", B(text5 + "UpperArm"), vector3 * num3, -60f, 100f);
            M(text5 + " Arm Front-Back", B(text5 + "UpperArm"), vector2 * num3, -100f, 100f);
            M(text5 + " Arm Twist In-Out", B(text5 + "UpperArm"), vector, -90f, 90f, tw: true);
            M(text5 + " Forearm Stretch", B(text5 + "LowerArm"), vector2 * num3, -80f, 80f);
            M(text5 + " Forearm Twist In-Out", B(text5 + "LowerArm"), vector, -90f, 90f, tw: true);
            M(text5 + " Hand Down-Up", B(text5 + "Hand"), vector3 * num3, -80f, 80f);
            M(text5 + " Hand In-Out", B(text5 + "Hand"), vector2 * num3, -40f, 40f);
        }
        array3 = new string[2] { "Left", "Right" };
        foreach (string text6 in array3)
        {
            float num4 = ((!(text6 == "Left")) ? 1 : (-1));
            (string, float, float, float)[] array4 = new (string, float, float, float)[5]
            {
                ("Thumb", 20f, 35f, 25f),
                ("Index", 50f, 45f, 20f),
                ("Middle", 50f, 45f, 7.5f),
                ("Ring", 50f, 45f, 7.5f),
                ("Little", 50f, 45f, 20f)
            };
            for (int j = 0; j < array4.Length; j++)
            {
                (string, float, float, float) tuple3 = array4[j];
                string item = tuple3.Item1;
                float item2 = tuple3.Item2;
                float item3 = tuple3.Item3;
                float item4 = tuple3.Item4;
                bool flag = item == "Thumb";
                Vector3 a = (flag ? (vector2 * num4) : (vector3 * num4));
                M(text6 + " " + item + " 1 Stretched", B(text6 + item + "Proximal"), a, 0f - item2, item2);
                string n = text6 + " " + item + " Spread";
                HumanBodyBones b4 = B(text6 + item + "Proximal");
                Vector3 a2;
                if (flag)
                {
                    a2 = vector3 * num4;
                }
                else
                {
                    a2 = ((item == "Index") ? (-vector2 * num4) : (vector2 * num4));
                }
                M(n, b4, a2, 0f - item4, item4);
                M(text6 + " " + item + " 2 Stretched", B(text6 + item + "Intermediate"), a, flag ? (-40f) : (0f - item3), item3);
                M(text6 + " " + item + " 3 Stretched", B(text6 + item + "Distal"), a, flag ? (-40f) : (0f - item3), item3);
            }
        }
        return l.ToArray();
        static HumanBodyBones B(string value)
        {
            return Enum.Parse<HumanBodyBones>(value);
        }
        void M(string name, HumanBodyBones bone, Vector3 axis, float lo, float hi, bool tw = false)
        {
            l.Add(new Muscle(name, bone, axis, lo, hi, tw));
        }
    }

    public static float GetMuscleDefaultMin(int i)
    {
        return all[i].min;
    }

    public static float GetMuscleDefaultMax(int i)
    {
        return all[i].max;
    }

    public static int BoneFromMuscle(int i)
    {
        return (int)all[i].bone;
    }

    public static bool RequiredBone(int i)
    {
        return Avatar.Needed.Contains((HumanBodyBones)i, null);
    }

    public static int GetParentBone(int i)
    {
        HumanBodyBones humanBodyBones = Avatar.ParentOf((HumanBodyBones)i);
        if (humanBodyBones != HumanBodyBones.LastBone)
        {
            return (int)humanBodyBones;
        }
        return -1;
    }

    public static int MuscleFromBone(int i, int dofIndex)
    {
        if (!of.TryGetValue((HumanBodyBones)i, out var value))
        {
            return -1;
        }
        int num = ((dofIndex != 0) ? dofIndex : 0);
        int[] array = value;
        foreach (int num2 in array)
        {
            Vector3 axis = all[num2].axis;
            if (((!(MathF.Abs(axis.x) > 0.5f)) ? ((MathF.Abs(axis.y) > 0.5f) ? 1 : 2) : 0) == num)
            {
                return num2;
            }
        }
        return -1;
    }

    internal static int[] Of(HumanBodyBones b)
    {
        return of.GetValueOrDefault(b) ?? Array.Empty<int>();
    }

    internal static Vector3 Vec(Quaternion q)
    {
        if (q.w < 0f)
        {
            q = new Quaternion(0f - q.x, 0f - q.y, 0f - q.z, 0f - q.w);
        }
        float num = MathF.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z);
        if (num < 1E-07f)
        {
            return default;
        }
        float num2 = 2f * MathF.Atan2(num, q.w) * (180f / (float)Math.PI);
        return new Vector3(q.x, q.y, q.z) * (num2 / num);
    }

    internal static Quaternion Rot(Vector3 v)
    {
        float magnitude = v.magnitude;
        if (!(magnitude < 1E-05f))
        {
            return Quaternion.AngleAxis(magnitude, v / magnitude);
        }
        return Quaternion.identity;
    }

    internal static Quaternion Twist(Quaternion q, Vector3 ax)
    {
        float num = q.x * ax.x + q.y * ax.y + q.z * ax.z;
        Quaternion quaternion = new Quaternion(ax.x * num, ax.y * num, ax.z * num, q.w);
        float num2 = MathF.Sqrt(num * num + q.w * q.w);
        if (!(num2 < 1E-06f))
        {
            return new Quaternion(quaternion.x / num2, quaternion.y / num2, quaternion.z / num2, quaternion.w / num2);
        }
        return Quaternion.identity;
    }

    internal static void Angles(HumanBodyBones b, Quaternion q, Span<float> deg)
    {
        int[] array = Of(b);
        Vector3 vector = default;
        int[] array2 = array;
        foreach (int num in array2)
        {
            if (all[num].twist)
            {
                vector = all[num].axis;
            }
        }
        Quaternion q2 = ((vector == default(Vector3)) ? Quaternion.identity : Twist(q, vector));
        Vector3 vector2 = Vec(Quaternion.Inverse(q2) * q);
        Vector3 vector3 = Vec(q2);
        for (int j = 0; j < array.Length; j++)
        {
            deg[j] = Vector3.Dot(all[array[j]].twist ? vector3 : vector2, all[array[j]].axis);
        }
    }

    internal static Quaternion Change(HumanBodyBones b, Quaternion q, Func<int, float, float> f)
    {
        int[] array = Of(b);
        if (array.Length == 0)
        {
            return q;
        }
        Vector3 vector = default;
        int[] array2 = array;
        foreach (int num in array2)
        {
            if (all[num].twist)
            {
                vector = all[num].axis;
            }
        }
        Quaternion q2 = ((vector == default(Vector3)) ? Quaternion.identity : Twist(q, vector));
        Vector3 v = Vec(Quaternion.Inverse(q2) * q);
        Vector3 v2 = Vec(q2);
        array2 = array;
        foreach (int num2 in array2)
        {
            Muscle muscle = all[num2];
            ref Vector3 reference = ref v;
            if (muscle.twist)
            {
                reference = ref v2;
            }
            float num3 = Vector3.Dot(reference, muscle.axis);
            reference += muscle.axis * (f(num2, num3) - num3);
        }
        return (Rot(v2) * Rot(v)).normalized;
    }
}

public struct LocationInfo
{
    public float latitude;

    public float longitude;

    public float altitude;

    public float horizontalAccuracy;

    public float verticalAccuracy;

    public double timestamp;
}

public enum MaskSource
{
    None,
    CreateFromThisModel,
    CopyFromOtherMask
}

public static partial class GUILayout
{
    public partial class HorizontalScope : GUI.Scope
    {
        public HorizontalScope(params GUILayoutOption[] options)
            : base(EndHorizontal)
        {
            BeginHorizontal(options);
        }

        public HorizontalScope(GUIStyle style, params GUILayoutOption[] options)
            : base(EndHorizontal)
        {
            BeginHorizontal(style, options);
        }
    }

    public partial class VerticalScope : GUI.Scope
    {
        public VerticalScope(params GUILayoutOption[] options)
            : base(EndVertical)
        {
            BeginVertical(options);
        }

        public VerticalScope(GUIStyle style, params GUILayoutOption[] options)
            : base(EndVertical)
        {
            BeginVertical(style, options);
        }
    }

    public partial class AreaScope : GUI.Scope
    {
        public AreaScope(Rect screenRect)
            : base(EndArea)
        {
            BeginArea(screenRect);
        }

        public AreaScope(Rect screenRect, string text, GUIStyle style)
            : base(EndArea)
        {
            BeginArea(screenRect, text, style);
        }
    }

    public partial class ScrollViewScope : GUI.Scope
    {
        public Vector2 scrollPosition;

        public ScrollViewScope(Vector2 p, params GUILayoutOption[] options)
            : base(EndScrollView)
        {
            scrollPosition = BeginScrollView(p, options);
        }
    }

    private static readonly GUILayoutUtility.Node none_ = new GUILayoutUtility.Node();

    private static GUISkin K => GUI.skin;

    private static GUILayoutUtility.Node Open_(bool tall, GUIContent c, GUIStyle s, GUILayoutOption[] o)
    {
        if (!Form.On)
        {
            return GUILayoutUtility.Open(tall, c, s, o);
        }
        int num;
        if (s != null)
        {
            string name = s.name;
            num = ((name == "box" || name == "helpBox" || s == GUI.skin.box) ? 1 : 0);
        }
        else
        {
            num = 0;
        }
        bool flag = (byte)num != 0;
        Form now = Form.Now;
        string kind;
        if (tall)
        {
            kind = (flag ? "box" : "v");
        }
        else
        {
            kind = (flag ? "hbox" : "h");
        }
        now.Open(kind, c?.text ?? "", o);
        return none_;
    }

    private static void Shut_()
    {
        if (Form.On)
        {
            Form.Now.Shut();
        }
        else
        {
            GUILayoutUtility.Shut();
        }
    }

    private static GUILayoutOption O(int k, float v)
    {
        return new GUILayoutOption
        {
            kind = k,
            v = v
        };
    }

    public static GUILayoutOption Width(float width)
    {
        return O(0, width);
    }

    public static GUILayoutOption Height(float height)
    {
        return O(1, height);
    }

    public static GUILayoutOption MinWidth(float minWidth)
    {
        return O(2, minWidth);
    }

    public static GUILayoutOption MaxWidth(float maxWidth)
    {
        return O(3, maxWidth);
    }

    public static GUILayoutOption MinHeight(float minHeight)
    {
        return O(4, minHeight);
    }

    public static GUILayoutOption MaxHeight(float maxHeight)
    {
        return O(5, maxHeight);
    }

    public static GUILayoutOption ExpandWidth(bool expand)
    {
        return O(6, expand ? 1 : 0);
    }

    public static GUILayoutOption ExpandHeight(bool expand)
    {
        return O(7, expand ? 1 : 0);
    }

    private static Rect R(GUIContent c, GUIStyle s, GUILayoutOption[] o)
    {
        return GUILayoutUtility.Rect_(c, s, o);
    }

    public static void Label(GUIContent content, GUIStyle style, params GUILayoutOption[] options)
    {
        if (Form.On)
        {
            Form.Now.Label(content, style, options);
        }
        else
        {
            GUI.Label(R(content, style, options), content, style);
        }
    }

    public static void Label(GUIContent content, params GUILayoutOption[] options)
    {
        Label(content, K.label, options);
    }

    public static void Label(string text, params GUILayoutOption[] options)
    {
        Label((GUIContent)text, K.label, options);
    }

    public static void Label(string text, GUIStyle style, params GUILayoutOption[] options)
    {
        Label((GUIContent)text, style, options);
    }

    public static void Label(Texture image, params GUILayoutOption[] options)
    {
        Label(image, K.label, options);
    }

    public static void Box(GUIContent content, GUIStyle style, params GUILayoutOption[] options)
    {
        if (Form.On)
        {
            if (content.image != null)
            {
                Form.Cell cell = Form.Now.Add("image", content.text, null, null, options);
                cell.image = content.image;
                cell.max = 128f;
            }
            else
            {
                Form.Now.Open("box");
                Form.Now.Label(content, null, options);
                Form.Now.Shut();
            }
        }
        else
        {
            GUI.Box(R(content, style, options), content, style);
        }
    }

    public static void Box(string text, params GUILayoutOption[] options)
    {
        Box((GUIContent)text, K.box, options);
    }

    public static void Box(string text, GUIStyle style, params GUILayoutOption[] options)
    {
        Box((GUIContent)text, style, options);
    }

    public static void Box(Texture image, params GUILayoutOption[] options)
    {
        Box(image, K.box, options);
    }

    public static bool Button(GUIContent content, GUIStyle style, params GUILayoutOption[] options)
    {
        if (!Form.On)
        {
            return GUI.Button(R(content, style, options), content, style);
        }
        return Form.Now.Hit(content.text, options, (Form.Cell x) =>
        {
            x.image = content.image;
            x.tip = content.tooltip;
        });
    }

    public static bool Button(GUIContent content, params GUILayoutOption[] options)
    {
        return Button(content, K.button, options);
    }

    public static bool Button(string text, params GUILayoutOption[] options)
    {
        return Button((GUIContent)text, K.button, options);
    }

    public static bool Button(string text, GUIStyle style, params GUILayoutOption[] options)
    {
        return Button((GUIContent)text, style, options);
    }

    public static bool Button(Texture image, params GUILayoutOption[] options)
    {
        return Button(image, K.button, options);
    }

    public static bool RepeatButton(string text, params GUILayoutOption[] options)
    {
        if (!Form.On)
        {
            return GUI.RepeatButton(R(text, K.button, options), text);
        }
        return Form.Now.Hit(text, options);
    }

    public static bool Toggle(bool value, GUIContent content, GUIStyle style, params GUILayoutOption[] options)
    {
        if (!Form.On)
        {
            return GUI.Toggle(R(content, style, options), value, content, style);
        }
        return Form.Now.Take("toggle", content.text, value, typeof(bool), options, (Form.Cell x) =>
        {
            x.text = style?.name;
        });
    }

    public static bool Toggle(bool value, string text, params GUILayoutOption[] options)
    {
        return Toggle(value, (GUIContent)text, K.toggle, options);
    }

    public static bool Toggle(bool value, string text, GUIStyle style, params GUILayoutOption[] options)
    {
        return Toggle(value, (GUIContent)text, style, options);
    }

    private static Rect F(string t, GUIStyle s, GUILayoutOption[] o)
    {
        return R(string.IsNullOrEmpty(t) ? " " : t, s, o);
    }

    public static string TextField(string text, params GUILayoutOption[] options)
    {
        if (!Form.On)
        {
            return GUI.TextField(F(text, K.textField, options), text);
        }
        return EditorGUILayout.TextField(text, options);
    }

    public static string TextField(string text, int maxLength, params GUILayoutOption[] options)
    {
        if (!Form.On)
        {
            return GUI.TextField(F(text, K.textField, options), text, maxLength);
        }
        return EditorGUILayout.TextField(text, options);
    }

    public static string TextField(string text, GUIStyle style, params GUILayoutOption[] options)
    {
        if (!Form.On)
        {
            return GUI.TextField(F(text, style, options), text, style);
        }
        return EditorGUILayout.TextField(text, options);
    }

    public static string TextArea(string text, params GUILayoutOption[] options)
    {
        if (!Form.On)
        {
            return GUI.TextArea(F(text, K.textArea, options), text);
        }
        return EditorGUILayout.TextArea(text, options);
    }

    public static string TextArea(string text, int maxLength, params GUILayoutOption[] options)
    {
        if (!Form.On)
        {
            return GUI.TextArea(F(text, K.textArea, options), text, maxLength);
        }
        return EditorGUILayout.TextArea(text, options);
    }

    public static string PasswordField(string password, char maskChar, params GUILayoutOption[] options)
    {
        return GUI.PasswordField(F(password, K.textField, options), password, maskChar);
    }

    private static Rect Bar(GUIStyle s, GUILayoutOption[] o)
    {
        return GUILayoutUtility.Next(() =>
        {
            GUILayoutUtility.Node node = new GUILayoutUtility.Node
            {
                s = s,
                c = GUIContent.none,
                minW = ((s.fixedWidth > 0f) ? s.fixedWidth : 40f),
                w = ((s.fixedWidth > 0f) ? s.fixedWidth : 80f),
                h = ((s.fixedHeight > 0f) ? s.fixedHeight : 80f),
                minH = ((s.fixedHeight > 0f) ? s.fixedHeight : 40f),
                growW = (s.fixedWidth <= 0f),
                growH = (s.fixedHeight <= 0f)
            };
            GUILayoutUtility.Opt(node, o);
            return node;
        }).r;
    }

    public static float HorizontalSlider(float value, float leftValue, float rightValue, params GUILayoutOption[] options)
    {
        if (!Form.On)
        {
            return GUI.HorizontalSlider(Bar(K.horizontalSlider, options), value, leftValue, rightValue);
        }
        return EditorGUILayout.Slider(value, leftValue, rightValue, options);
    }

    public static float VerticalSlider(float value, float leftValue, float rightValue, params GUILayoutOption[] options)
    {
        if (!Form.On)
        {
            return GUI.VerticalSlider(Bar(K.verticalSlider, options), value, leftValue, rightValue);
        }
        return EditorGUILayout.Slider(value, leftValue, rightValue, options);
    }

    public static float HorizontalScrollbar(float value, float size, float leftValue, float rightValue, params GUILayoutOption[] options)
    {
        return GUI.HorizontalScrollbar(Bar(K.horizontalScrollbar, options), value, size, leftValue, rightValue);
    }

    public static float VerticalScrollbar(float value, float size, float topValue, float bottomValue, params GUILayoutOption[] options)
    {
        return GUI.VerticalScrollbar(Bar(K.verticalScrollbar, options), value, size, topValue, bottomValue);
    }

    public static int Toolbar(int selected, string[] texts, params GUILayoutOption[] options)
    {
        return SelectionGrid(selected, texts, texts.Length, options);
    }

    public static int SelectionGrid(int selected, string[] texts, int xCount, params GUILayoutOption[] o)
    {
        xCount = Math.Max(1, xCount);
        if (Form.On)
        {
            return Form.Now.Take("tabs", "", selected, typeof(int), o, (Form.Cell c) =>
            {
                c.options = texts;
                c.max = xCount;
            });
        }
        return GUI.SelectionGrid(GUILayoutUtility.Next(() =>
        {
            float num = texts.Select((string x) => K.button.CalcSize(x).x).DefaultIfEmpty(0f).Max();
            float y = K.button.CalcSize("A").y;
            int num2 = (texts.Length + xCount - 1) / xCount;
            GUILayoutUtility.Node node = new GUILayoutUtility.Node
            {
                s = K.button,
                c = GUIContent.none,
                w = num * (float)xCount + (float)(3 * (xCount - 1)),
                minW = 40f,
                h = y * (float)num2 + (float)(3 * (num2 - 1)),
                growW = true,
                growH = false
            };
            node.minH = node.h;
            GUILayoutUtility.Opt(node, o);
            return node;
        }).r, selected, texts, xCount);
    }

    public static void Space(float pixels)
    {
        if (Form.On)
        {
            Form.Now.Add("space", "", pixels);
        }
        else
        {
            Space_(pixels);
        }
    }

    private static void Space_(float v)
    {
        GUILayoutUtility.Next(() => new GUILayoutUtility.Node
        {
            space = true,
            w = v
        });
    }

    public static void FlexibleSpace()
    {
        if (Form.On)
        {
            Form.Now.Add("flex", "");
        }
        else
        {
            Flex_();
        }
    }

    private static void Flex_()
    {
        GUILayoutUtility.Next(() => new GUILayoutUtility.Node
        {
            space = true,
            flex = 1f
        });
    }

    public static void BeginHorizontal(params GUILayoutOption[] options)
    {
        Open_(tall: false, GUIContent.none, GUIStyle.none, options);
    }

    public static void BeginHorizontal(GUIStyle style, params GUILayoutOption[] options)
    {
        Open_(tall: false, GUIContent.none, style, options);
    }

    public static void BeginHorizontal(string text, GUIStyle style, params GUILayoutOption[] options)
    {
        Open_(tall: false, text, style, options);
    }

    public static void EndHorizontal()
    {
        Shut_();
    }

    public static void BeginVertical(params GUILayoutOption[] options)
    {
        Open_(tall: true, GUIContent.none, GUIStyle.none, options);
    }

    public static void BeginVertical(GUIStyle style, params GUILayoutOption[] options)
    {
        Open_(tall: true, GUIContent.none, style, options);
    }

    public static void BeginVertical(string text, GUIStyle style, params GUILayoutOption[] options)
    {
        Open_(tall: true, text, style, options);
    }

    public static void EndVertical()
    {
        Shut_();
    }

    public static void BeginArea(Rect screenRect)
    {
        BeginArea(screenRect, GUIContent.none, GUIStyle.none);
    }

    public static void BeginArea(Rect screenRect, GUIStyle style)
    {
        BeginArea(screenRect, GUIContent.none, style);
    }

    public static void BeginArea(Rect screenRect, string text)
    {
        BeginArea(screenRect, text, K.box);
    }

    public static void BeginArea(Rect screenRect, string text, GUIStyle style)
    {
        BeginArea(screenRect, (GUIContent)text, style);
    }

    public static void BeginArea(Rect screenRect, GUIContent content, GUIStyle style)
    {
        GUILayoutUtility.Area(screenRect, style);
        style.Draw(screenRect, content, isHover: false, isActive: false, on: false, hasKeyboardFocus: false);
        GUI.BeginGroup(screenRect);
    }

    public static void EndArea()
    {
        GUI.EndGroup();
        GUILayoutUtility.EndArea();
    }

    public static Vector2 BeginScrollView(Vector2 scrollPosition, params GUILayoutOption[] options)
    {
        if (Form.On)
        {
            Form.Now.Open("v", "", options);
            return scrollPosition;
        }
        GUILayoutUtility.Node node = Open_(tall: true, GUIContent.none, GUIStyle.none, options);
        node.view.x = 60f;
        if (GUILayoutUtility.layout)
        {
            GUIUtility.GetControlID(FocusType.Passive);
            return scrollPosition;
        }
        bool flag = node.view.y > node.r.height;
        return GUI.BeginScrollView(node.r, scrollPosition, new Rect(0f, 0f, node.r.width - (float)(flag ? 16 : 0), node.view.y));
    }

    public static void EndScrollView()
    {
        if (Form.On)
        {
            Form.Now.Shut();
            return;
        }
        if (!GUILayoutUtility.layout)
        {
            GUI.EndScrollView();
        }
        Shut_();
    }

    public static Rect Window(int id, Rect screenRect, GUI.WindowFunction func, string text, params GUILayoutOption[] options)
    {
        return GUI.Win_(id, screenRect, func, text, K.window, lay: true);
    }

    public static Rect Window(int id, Rect screenRect, GUI.WindowFunction func, string text, GUIStyle style, params GUILayoutOption[] options)
    {
        return GUI.Win_(id, screenRect, func, text, style, lay: true);
    }
}

public struct CombineInstance
{
    public Mesh mesh;

    public int subMeshIndex;

    public Matrix4x4 transform;

    public Vector4 lightmapScaleOffset;

    public Vector4 realtimeLightmapScaleOffset;
}

public static class Etc2
{
    private static readonly int[] T = new int[16]
    {
        2, 8, 5, 17, 9, 29, 13, 42, 18, 60,
        24, 80, 33, 106, 47, 183
    };

    private static readonly sbyte[] A = new sbyte[128]
    {
        -3, -6, -9, -15, 2, 5, 8, 14, -3, -7,
        -10, -13, 2, 6, 9, 12, -2, -5, -8, -13,
        1, 4, 7, 12, -2, -4, -6, -13, 1, 3,
        5, 12, -3, -6, -8, -12, 2, 5, 7, 11,
        -3, -7, -9, -11, 2, 6, 8, 10, -4, -7,
        -8, -11, 3, 6, 7, 10, -3, -5, -8, -11,
        2, 4, 7, 10, -2, -6, -8, -10, 1, 5,
        7, 9, -2, -5, -8, -10, 1, 4, 7, 9,
        -2, -4, -8, -10, 1, 3, 7, 9, -2, -5,
        -7, -10, 1, 4, 6, 9, -3, -4, -7, -10,
        2, 3, 6, 9, -1, -2, -3, -10, 0, 1,
        2, 9, -4, -6, -8, -9, 3, 5, 7, 8,
        -3, -5, -7, -9, 2, 4, 6, 8
    };

    public static byte[] Encode(byte[] p, int w, int h, bool alpha, bool high = false)
    {
        int bw = (w + 3) / 4;
        int num = (h + 3) / 4;
        int sz = (alpha ? 16 : 8);
        byte[] o = new byte[bw * num * sz];
        Parallel.For(0, num, (int by) =>
        {
            Span<int> span = stackalloc int[48];
            Span<byte> span2 = stackalloc byte[16];
            for (int i = 0; i < bw; i++)
            {
                for (int j = 0; j < 4; j++)
                {
                    for (int k = 0; k < 4; k++)
                    {
                        int num2 = (Math.Min(by * 4 + k, h - 1) * w + Math.Min(i * 4 + j, w - 1)) * 4;
                        int num3 = j * 4 + k;
                        span[num3 * 3] = p[num2];
                        span[num3 * 3 + 1] = p[num2 + 1];
                        span[num3 * 3 + 2] = p[num2 + 2];
                        span2[num3] = p[num2 + 3];
                    }
                }
                int num4 = (by * bw + i) * sz;
                if (alpha)
                {
                    BinaryPrimitives.WriteUInt64BigEndian(o.AsSpan(num4), Eac(span2, high));
                    num4 += 8;
                }
                BinaryPrimitives.WriteUInt64BigEndian(o.AsSpan(num4), Block(span, high));
            }
        });
        return o;
    }

    private static int Sq(int v)
    {
        return v * v;
    }

    private static int Cl(int v)
    {
        if (v >= 0)
        {
            if (v <= 255)
            {
                return v;
            }
            return 255;
        }
        return 0;
    }

    private static int Half_(ReadOnlySpan<int> c, bool flip, int side, int r, int g, int b, out int tab, out uint bits, int stop)
    {
        int num = int.MaxValue;
        tab = 0;
        bits = 0u;
        for (int i = 0; i < 8; i++)
        {
            int num2 = T[i * 2];
            int num3 = T[i * 2 + 1];
            int num4 = 0;
            uint num5 = 0u;
            for (int j = 0; j < 16; j++)
            {
                if (num4 >= num)
                {
                    break;
                }
                if ((flip ? ((j & 3) >> 1) : (j >> 3)) != side)
                {
                    continue;
                }
                int num6 = c[j * 3];
                int num7 = c[j * 3 + 1];
                int num8 = c[j * 3 + 2];
                int num9 = int.MaxValue;
                int num10 = 0;
                for (int k = 0; k < 4; k++)
                {
                    int num11 = k switch
                    {
                        0 => num2, 
                        1 => num3, 
                        2 => -num2, 
                        _ => -num3, 
                    };
                    int num12 = Sq(num6 - Cl(r + num11)) * 3 + Sq(num7 - Cl(g + num11)) * 6 + Sq(num8 - Cl(b + num11));
                    if (num12 < num9)
                    {
                        num9 = num12;
                        num10 = k;
                    }
                }
                num4 += num9;
                num5 |= (uint)((num10 >> 1 << 16 + j) | ((num10 & 1) << j));
            }
            if (num4 < num)
            {
                num = num4;
                tab = i;
                bits = num5;
            }
            if (num == 0)
            {
                break;
            }
        }
        return num;
    }

    private static ulong Block(ReadOnlySpan<int> c, bool high)
    {
        ulong num = 0uL;
        long err = long.MaxValue;
        Span<int> span = stackalloc int[6];
        for (int i = 0; i < 2; i++)
        {
            bool flag = i == 1;
            span.Clear();
            for (int j = 0; j < 16; j++)
            {
                int num2 = (flag ? ((j & 3) >> 1) : (j >> 3));
                for (int k = 0; k < 3; k++)
                {
                    span[num2 * 3 + k] += c[j * 3 + k];
                }
            }
            Span<int> span2 = stackalloc int[6];
            for (int l = 0; l < 6; l++)
            {
                span2[l] = (span[l] * 31 + 1020) / 2040;
            }
            bool flag2 = true;
            for (int m = 0; m < 3; m++)
            {
                int num3 = span2[3 + m] - span2[m];
                if (num3 < -4 || num3 > 3)
                {
                    flag2 = false;
                }
            }
            int num4 = ((!high) ? 1 : 27);
            int mode;
            for (mode = 0; mode < 2; mode++)
            {
                if ((mode == 0 && !flag2) || (((mode == 1) & flag2) && !high))
                {
                    continue;
                }
                long num5 = 0L;
                Span<int> span3 = stackalloc int[6];
                Span<int> span4 = stackalloc int[6];
                uint num6 = 0u;
                Span<int> span5 = stackalloc int[2];
                bool flag3 = true;
                for (int n = 0; (n < 2) & flag3; n++)
                {
                    int num7 = int.MaxValue;
                    for (int num8 = 0; num8 < num4; num8++)
                    {
                        int num9 = ((mode == 0) ? 31 : 15);
                        int num10 = ((mode == 0) ? span2[n * 3] : ((span[n * 3] * 15 + 1020) / 2040)) + ((num8 != 0) ? (num8 % 3 - 1) : 0);
                        int num11 = ((mode == 0) ? span2[n * 3 + 1] : ((span[n * 3 + 1] * 15 + 1020) / 2040)) + ((num8 != 0) ? (num8 / 3 % 3 - 1) : 0);
                        int num12 = ((mode == 0) ? span2[n * 3 + 2] : ((span[n * 3 + 2] * 15 + 1020) / 2040)) + ((num8 != 0) ? (num8 / 9 - 1) : 0);
                        if (num10 < 0 || num11 < 0 || num12 < 0 || num10 > num9 || num11 > num9 || num12 > num9)
                        {
                            continue;
                        }
                        if (mode == 0 && n == 1)
                        {
                            int num3 = num10 - span4[0];
                            if (num3 < -4 || num3 > 3)
                            {
                                continue;
                            }
                            num3 = num11 - span4[1];
                            if (num3 < -4 || num3 > 3)
                            {
                                continue;
                            }
                            num3 = num12 - span4[2];
                            if (num3 < -4 || num3 > 3)
                            {
                                continue;
                            }
                        }
                        int num13 = Half_(c, flag, n, X(num10), X(num11), X(num12), out var tab, out var bits, num7);
                        if (num13 < num7)
                        {
                            num7 = num13;
                            span4[n * 3] = num10;
                            span4[n * 3 + 1] = num11;
                            span4[n * 3 + 2] = num12;
                            span5[n] = tab;
                            span3[n] = (int)bits;
                        }
                    }
                    if (num7 == int.MaxValue)
                    {
                        flag3 = false;
                        break;
                    }
                    num5 += num7;
                    num6 |= (uint)span3[n];
                }
                if (flag3 && num5 < err)
                {
                    err = num5;
                    num = ((ulong)(uint)(((mode == 0) ? ((span4[0] << 27) | (((span4[3] - span4[0]) & 7) << 24) | (span4[1] << 19) | (((span4[4] - span4[1]) & 7) << 16) | (span4[2] << 11) | (((span4[5] - span4[2]) & 7) << 8)) : ((span4[0] << 28) | (span4[3] << 24) | (span4[1] << 20) | (span4[4] << 16) | (span4[2] << 12) | (span4[5] << 8))) | ((span5[0] << 5) | (span5[1] << 2) | ((mode == 0) ? 2 : 0) | i)) << 32) | num6;
                    if (err == 0L)
                    {
                        return num;
                    }
                }
            }
            int X(int v)
            {
                if (mode != 0)
                {
                    return v * 17;
                }
                return (v << 3) | (v >> 2);
            }
        }
        return Plane(c, ref err, num);
    }

    private static ulong Plane(ReadOnlySpan<int> c, ref long err, ulong best)
    {
        Span<int> span = stackalloc int[3];
        Span<int> span2 = stackalloc int[3];
        Span<int> span3 = stackalloc int[3];
        for (int i = 0; i < 3; i++)
        {
            float num = 0f;
            float num2 = 0f;
            float num3 = 0f;
            for (int j = 0; j < 16; j++)
            {
                int num4 = j >> 2;
                int num5 = j & 3;
                float num6 = c[j * 3 + i];
                num += num6;
                num2 += num6 * ((float)num4 - 1.5f);
                num3 += num6 * ((float)num5 - 1.5f);
            }
            float num7 = num2 / 20f;
            float num8 = num3 / 20f;
            float num9 = num / 16f - 1.5f * (num7 + num8);
            int n = ((i == 1) ? 127 : 63);
            span[i] = Q(num9);
            span2[i] = Q(num9 + 4f * num7);
            span3[i] = Q(num9 + 4f * num8);
            int Q(float v)
            {
                return Math.Clamp((int)MathF.Round(v * (float)n / 255f), 0, n);
            }
        }
        long num10 = 0L;
        int k;
        for (k = 0; k < 3; k++)
        {
            int num11 = X(span[k]);
            int num12 = X(span2[k]);
            int num13 = X(span3[k]);
            int num14 = ((k == 0) ? 3 : ((k != 1) ? 1 : 6));
            for (int l = 0; l < 16; l++)
            {
                num10 += Sq(c[l * 3 + k] - Cl((l >> 2) * (num12 - num11) + (l & 3) * (num13 - num11) + 4 * num11 + 2 >> 2)) * num14;
            }
        }
        if (num10 >= err)
        {
            return best;
        }
        err = num10;
        ulong q = 0uL;
        P(span[0], 57);
        P(span[1] >> 6, 56);
        P(span[1] & 0x3F, 49);
        P(span[2] >> 5, 48);
        P((span[2] >> 3) & 3, 43);
        P(span[2] & 7, 39);
        P(span2[0] >> 1, 34);
        P(1, 33);
        P(span2[0] & 1, 32);
        P(span2[1], 25);
        P(span2[2], 19);
        P(span3[0], 13);
        P(span3[1], 6);
        P(span3[2], 0);
        if (Over(q, 56))
        {
            q |= 9223372036854775808uL;
        }
        if (Over(q, 48))
        {
            q |= 36028797018963968uL;
        }
        for (int m = 0; m < 16; m++)
        {
            ulong num15 = q | (ulong)((long)(m & 7) << 45) | (ulong)((long)(m >> 3) << 42);
            if (Over(num15, 40))
            {
                return num15;
            }
        }
        return best;
        static bool Over(ulong num17, int at)
        {
            int num16 = (int)((num17 >> at + 3) & 0x1F);
            int num18 = (int)((num17 >> at) & 7);
            if (num18 > 3)
            {
                num18 -= 8;
            }
            int num19 = num16 + num18;
            return num19 < 0 || num19 > 31;
        }
        void P(int v, int at)
        {
            q |= (ulong)(uint)v << at;
        }
        int X(int v)
        {
            if (k != 1)
            {
                return (v << 2) | (v >> 4);
            }
            return (v << 1) | (v >> 6);
        }
    }

    private static ulong Eac(ReadOnlySpan<byte> a, bool high)
    {
        int num = 255;
        int num2 = 0;
        ReadOnlySpan<byte> readOnlySpan = a;
        for (int i = 0; i < readOnlySpan.Length; i++)
        {
            byte val = readOnlySpan[i];
            num = Math.Min(num, val);
            num2 = Math.Max(num2, val);
        }
        if (num == num2)
        {
            return (ulong)(((long)num << 56) | 0x10000000000000L | 0xD000000000000L | 0x924924924924L);
        }
        int num3 = int.MaxValue;
        ulong result = 0uL;
        for (int j = 0; j < 16; j++)
        {
            int num4 = A[j * 8 + 7] - A[j * 8 + 3];
            int num5 = Math.Clamp((num2 - num + num4 / 2) / num4, 1, 15);
            for (int k = Math.Max(1, num5 - (high ? 1 : 0)); k <= Math.Min(15, num5 + 1); k++)
            {
                int num6 = Math.Clamp(num - A[j * 8 + 3] * k, 0, 255);
                for (int l = (high ? (-2) : 0); l <= (high ? 2 : 0); l++)
                {
                    int num7 = Math.Clamp(num6 + l, 0, 255);
                    int num8 = 0;
                    ulong num9 = 0uL;
                    for (int m = 0; m < 16; m++)
                    {
                        if (num8 >= num3)
                        {
                            break;
                        }
                        int num10 = int.MaxValue;
                        int num11 = 0;
                        for (int n = 0; n < 8; n++)
                        {
                            int num12 = Sq(a[m] - Cl(num7 + A[j * 8 + n] * k));
                            if (num12 < num10)
                            {
                                num10 = num12;
                                num11 = n;
                            }
                        }
                        num8 += num10;
                        num9 |= (ulong)((long)num11 << 45 - m * 3);
                    }
                    if (num8 < num3)
                    {
                        num3 = num8;
                        result = (ulong)(((long)num7 << 56) | ((long)k << 52) | ((long)j << 48)) | num9;
                        if (num8 == 0)
                        {
                            return result;
                        }
                    }
                }
            }
        }
        return result;
    }
}

public static class GeometryUtility
{
    public static Plane[] CalculateFrustumPlanes(Camera camera)
    {
        return CalculateFrustumPlanes(camera.projectionMatrix * camera.worldToCameraMatrix);
    }

    public static Plane[] CalculateFrustumPlanes(Matrix4x4 worldToProjectionMatrix)
    {
        Plane[] array = new Plane[6];
        CalculateFrustumPlanes(worldToProjectionMatrix, array);
        return array;
    }

    public static void CalculateFrustumPlanes(Camera camera, Plane[] planes)
    {
        CalculateFrustumPlanes(camera.projectionMatrix * camera.worldToCameraMatrix, planes);
    }

    public static void CalculateFrustumPlanes(Matrix4x4 worldToProjectionMatrix, Plane[] planes)
    {
        Vector4 row = worldToProjectionMatrix.GetRow(3);
        for (int i = 0; i < 6; i++)
        {
            Vector4 row2 = worldToProjectionMatrix.GetRow(i / 2);
            Vector4 vector = (((i & 1) == 0) ? (row + row2) : (row - row2));
            Vector3 vector2 = vector;
            float magnitude = vector2.magnitude;
            planes[i] = new Plane
            {
                normal = vector2 / magnitude,
                distance = vector.w / magnitude
            };
        }
    }

    public static bool TestPlanesAABB(Plane[] planes, Bounds bounds)
    {
        for (int i = 0; i < planes.Length; i++)
        {
            Plane plane = planes[i];
            Vector3 normal = plane.normal;
            if (Vector3.Dot(normal, bounds.center) + plane.distance + MathF.Abs(normal.x) * bounds.extents.x + MathF.Abs(normal.y) * bounds.extents.y + MathF.Abs(normal.z) * bounds.extents.z < 0f)
            {
                return false;
            }
        }
        return true;
    }

    public static Bounds CalculateBounds(Vector3[] positions, Matrix4x4 transform)
    {
        if (positions.Length == 0)
        {
            return default;
        }
        Vector3 vector = Vector3.one * float.MaxValue;
        Vector3 vector2 = -vector;
        foreach (Vector3 v in positions)
        {
            Vector3 b = transform.MultiplyPoint(v);
            vector = Vector3.Min(vector, b);
            vector2 = Vector3.Max(vector2, b);
        }
        Bounds result = default;
        result.SetMinMax(vector, vector2);
        return result;
    }

    public static bool TryCreatePlaneFromPolygon(Vector3[] vertices, out Plane plane)
    {
        Vector3 zero = Vector3.zero;
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 vector = vertices[i];
            Vector3 vector2 = vertices[(i + 1) % vertices.Length];
            zero += new Vector3((vector.y - vector2.y) * (vector.z + vector2.z), (vector.z - vector2.z) * (vector.x + vector2.x), (vector.x - vector2.x) * (vector.y + vector2.y));
        }
        plane = default;
        if (vertices.Length < 3 || zero.sqrMagnitude < 1E-12f)
        {
            return false;
        }
        zero = zero.normalized;
        plane = new Plane
        {
            normal = zero,
            distance = 0f - Vector3.Dot(zero, vertices[0])
        };
        return true;
    }
}

public sealed partial class MaterialPropertyBlock
{
    internal readonly Dictionary<string, object> v = new Dictionary<string, object>();

    internal int stamp;

    public bool isEmpty => v.Count == 0 && (stores == null || stores.Count == 0);

    /// A colour in one number that goes with each copy, so that copies of different colours are drawn together.
    internal static float Pack(Vector4 c)
    {
        var t = packed;
        return Math.Max(1, (t[(int)(Mathf.Clamp01(c.x) * 4095f + .5f)] << 16) | (t[(int)(Mathf.Clamp01(c.y) * 4095f + .5f)] << 8) | t[(int)(Mathf.Clamp01(c.z) * 4095f + .5f)]);
    }

    /// The steps from a colour as people write it to the one that travels with a copy.
    static readonly byte[] packed = Enumerable.Range(0, 4096).Select(i => (byte)Mathf.RoundToInt(Mathf.Sqrt(Mathf.Clamp01(new Color(i / 4095f, 0f, 0f, 1f).linear.r)) * 255f)).ToArray();

    internal bool Tint(Material m, out float tint)
    {
        tint = 0f;
        if (m.customShader != null)
        {
            return false;
        }
        Vector4? c = null;
        foreach (var (key, value) in v)
        {
            if (key is not ("_BaseColor" or "_Color"))
            {
                return false;
            }
            if (value is Color q)
            {
                c = new Vector4(q.r, q.g, q.b, q.a);
            }
            else if (value is Vector4 w)
            {
                c = w;
            }
            else
            {
                return v.Count == 1;
            }
        }
        if (c is not { } x || Mathf.Abs(x.w - m.color.a) > 0.002f || Mathf.Max(x.x, Mathf.Max(x.y, x.z)) > 1f)
        {
            return false;
        }
        tint = Pack(x);
        return true;
    }

    internal Vector4[] Colours()
    {
        if (!v.TryGetValue("_BaseColor", out var o))
        {
            v.TryGetValue("_Color", out o);
        }
        if (o is not float[] f || f.Length % 4 != 0)
        {
            return null;
        }
        var r = new Vector4[f.Length / 4];
        for (int i = 0; i < r.Length; i++)
        {
            r[i] = new Vector4(f[i * 4], f[i * 4 + 1], f[i * 4 + 2], f[i * 4 + 3]);
        }
        return r;
    }

    public void Clear()
    {
        v.Clear();
        stamp++;
    }

    private void S(string n, object o)
    {
        v[n] = o;
        stamp++;
    }

    public void SetFloatArray(string n, IReadOnlyList<float> x) => S(n, Shader.Row(x)); public void SetVectorArray(string n, IReadOnlyList<Vector4> x) => S(n, Shader.Row(x)); public void SetMatrixArray(string n, IReadOnlyList<Matrix4x4> x) => S(n, Shader.Row(x)); public void SetMatrix(string name, Matrix4x4 value) => S(name, Shader.Row([value]));
    public void SetFloatArray(int n, IReadOnlyList<float> x) => SetFloatArray(Shader.NameOf(n), x); public void SetVectorArray(int n, IReadOnlyList<Vector4> x) => SetVectorArray(Shader.NameOf(n), x); public void SetMatrixArray(int n, IReadOnlyList<Matrix4x4> x) => SetMatrixArray(Shader.NameOf(n), x); public void SetMatrix(int nameID, Matrix4x4 value) => SetMatrix(Shader.NameOf(nameID), value);

    public void SetFloat(string name, float value)
    {
        S(name, value);
    }

    public void SetInt(string name, int value)
    {
        S(name, (float)value);
    }

    public void SetInteger(string name, int value)
    {
        S(name, (float)value);
    }

    public void SetColor(string name, Color value)
    {
        S(name, value);
    }

    public void SetVector(string name, Vector4 value)
    {
        S(name, value);
    }

    public void SetTexture(string name, Texture value)
    {
        S(name, value);
    }

    public void SetFloat(int nameID, float value)
    {
        S(Shader.NameOf(nameID), value);
    }

    public void SetInt(int nameID, int value)
    {
        S(Shader.NameOf(nameID), (float)value);
    }

    public void SetColor(int nameID, Color value)
    {
        S(Shader.NameOf(nameID), value);
    }

    public void SetVector(int nameID, Vector4 value)
    {
        S(Shader.NameOf(nameID), value);
    }

    public void SetTexture(int nameID, Texture value)
    {
        S(Shader.NameOf(nameID), value);
    }

    public float GetFloat(string name)
    {
        object valueOrDefault = v.GetValueOrDefault(name);
        if (valueOrDefault is float)
        {
            return (float)valueOrDefault;
        }
        return 0f;
    }

    public int GetInt(string name)
    {
        return (int)GetFloat(name);
    }

    public Color GetColor(string name)
    {
        object valueOrDefault = v.GetValueOrDefault(name);
        if (valueOrDefault is Color)
        {
            return (Color)valueOrDefault;
        }
        return default;
    }

    public Vector4 GetVector(string name)
    {
        object valueOrDefault = v.GetValueOrDefault(name);
        if (!(valueOrDefault is Vector4 result))
        {
            if (valueOrDefault is Color color)
            {
                return new Vector4(color.r, color.g, color.b, color.a);
            }
            return default;
        }
        return result;
    }

    public Texture GetTexture(string name)
    {
        return v.GetValueOrDefault(name) as Texture;
    }

    public bool HasProperty(string name)
    {
        return v.ContainsKey(name);
    }

    public bool HasFloat(string name)
    {
        return v.GetValueOrDefault(name) is float;
    }

    public bool HasColor(string name)
    {
        return v.GetValueOrDefault(name) is Color;
    }

    public float GetFloat(int nameID)
    {
        return GetFloat(Shader.NameOf(nameID));
    }

    public Color GetColor(int nameID)
    {
        return GetColor(Shader.NameOf(nameID));
    }

    internal MaterialPropertyBlock Copy()
    {
        MaterialPropertyBlock materialPropertyBlock = new MaterialPropertyBlock();
        foreach (var (key, value) in v)
        {
            materialPropertyBlock.v[key] = value;
        }
        if (stores != null) materialPropertyBlock.stores = new(stores);
        return materialPropertyBlock;
    }

    internal void On(Material m)
    {
        if (stores != null) foreach (var (k, b) in stores) m.SetBuffer(k, b);
        foreach (KeyValuePair<string, object> item in v)
        {
            item.Deconstruct(out var key, out var value);
            string text = key;
            object obj = value;
            if (obj is float[] row)
            {
                (m.rows ??= new())[text] = row;
                continue;
            }
            if (!(obj is float num))
            {
                if (!(obj is Color c))
                {
                    if (!(obj is Vector4 vector))
                    {
                        if (obj is Texture t)
                        {
                            m.SetTexture(text, t);
                        }
                    }
                    else if (text.EndsWith("_ST"))
                    {
                        key = text;
                        m.SetTextureScale(key.Substring(0, key.Length - 3), new Vector2(vector.x, vector.y));
                        key = text;
                        m.SetTextureOffset(key.Substring(0, key.Length - 3), new Vector2(vector.z, vector.w));
                    }
                    else
                    {
                        m.SetVector(text, vector);
                    }
                }
                else
                {
                    m.SetColor(text, c);
                }
            }
            else
            {
                m.SetFloat(text, num);
            }
        }
    }
}

public static class PictureFiles
{
    public static (int w, int h, byte[] rgba, Half[] hdr)? Read(byte[] d)
    {
        if (d.Length < 18)
        {
            return null;
        }
        if (d[0] == 56 && d[1] == 66 && d[2] == 80 && d[3] == 83)
        {
            return Psd(d);
        }
        if ((d[0] == 73 && d[1] == 73 && d[2] == 42) || (d[0] == 77 && d[1] == 77 && d[3] == 42))
        {
            return Tiff(d);
        }
        if (d[0] == 118 && d[1] == 47 && d[2] == 49 && d[3] == 1)
        {
            return Exr(d);
        }
        bool flag = d[1] <= 1;
        if (flag)
        {
            byte b = d[2];
            bool flag2 = (((uint)(b - 1) <= 2u || (uint)(b - 9) <= 2u) ? true : false);
            flag = flag2;
        }
        bool flag3 = flag;
        if (flag3)
        {
            bool flag2;
            switch (d[16])
            {
            case 8:
            case 15:
            case 16:
            case 24:
            case 32:
                flag2 = true;
                break;
            default:
                flag2 = false;
                break;
            }
            flag3 = flag2;
        }
        if (flag3 && (d[12] | (d[13] << 8)) > 0)
        {
            return Tga(d);
        }
        return null;
    }

    private static (int, int, byte[], Half[]) Tga(byte[] d)
    {
        int num = d[5] | (d[6] << 8);
        int cb = d[7];
        int w = d[12] | (d[13] << 8);
        int h = d[14] | (d[15] << 8);
        int bpp = d[16];
        int kind = d[2] & 7;
        int num2 = 18 + d[0];
        bool flag = d[2] > 8;
        bool top = (d[17] & 0x20) != 0;
        bool right = (d[17] & 0x10) != 0;
        int pal = num2;
        num2 += ((d[1] == 1) ? (num * ((cb + 7) / 8)) : 0);
        int n = (bpp + 7) / 8;
        byte[] o = new byte[w * h * 4];
        bool any = false;
        int num3 = 0;
        while (num3 < w * h)
        {
            if (!flag)
            {
                One(num2, num3++);
                num2 += n;
                continue;
            }
            byte b = d[num2++];
            int num4 = (b & 0x7F) + 1;
            if (b > 127)
            {
                for (int i = 0; i < num4; i++)
                {
                    if (num3 >= w * h)
                    {
                        break;
                    }
                    One(num2, num3++);
                }
                num2 += n;
                continue;
            }
            for (int j = 0; j < num4; j++)
            {
                if (num3 >= w * h)
                {
                    break;
                }
                One(num2, num3++);
                num2 += n;
            }
        }
        if (!any)
        {
            for (int k = 3; k < o.Length; k += 4)
            {
                o[k] = byte.MaxValue;
            }
        }
        return (w, h, o, null);
        void One(int s, int i2)
        {
            if (kind == 1)
            {
                int num5 = ((n == 2) ? (d[s] | (d[s + 1] << 8)) : d[s]);
                num5 -= d[3] | (d[4] << 8);
                Px(pal + num5 * ((cb + 7) / 8), cb, Place(i2));
            }
            else
            {
                Px(s, bpp, Place(i2));
            }
        }
        int Place(int num6)
        {
            int num5 = num6 % w;
            int num7 = num6 / w;
            if (right)
            {
                num5 = w - 1 - num5;
            }
            if (top)
            {
                num7 = h - 1 - num7;
            }
            return (num7 * w + num5) * 4;
        }
        void Px(int s, int num5, int num6)
        {
            switch (num5)
            {
            case 8:
                o[num6] = (o[num6 + 1] = (o[num6 + 2] = d[s]));
                o[num6 + 3] = byte.MaxValue;
                break;
            case 15:
            case 16:
            {
                int num7 = d[s] | (d[s + 1] << 8);
                o[num6] = (byte)(((num7 >> 10) & 0x1F) * 255 / 31);
                o[num6 + 1] = (byte)(((num7 >> 5) & 0x1F) * 255 / 31);
                o[num6 + 2] = (byte)((num7 & 0x1F) * 255 / 31);
                o[num6 + 3] = byte.MaxValue;
                break;
            }
            default:
                o[num6] = d[s + 2];
                o[num6 + 1] = d[s + 1];
                o[num6 + 2] = d[s];
                o[num6 + 3] = ((num5 == 32) ? d[s + 3] : byte.MaxValue);
                break;
            }
            any |= o[num6 + 3] != 0;
        }
    }

    private static int B2(byte[] d, int i)
    {
        return BinaryPrimitives.ReadUInt16BigEndian(d.AsSpan(i));
    }

    private static int B4(byte[] d, int i)
    {
        return BinaryPrimitives.ReadInt32BigEndian(d.AsSpan(i));
    }

    private static (int, int, byte[], Half[]) Psd(byte[] d)
    {
        if (B2(d, 4) != 1)
        {
            throw new InvalidDataException("Very large Photoshop files (PSB) are not read");
        }
        int num = B2(d, 12);
        int num2 = B4(d, 14);
        int num3 = B4(d, 18);
        int num4 = B2(d, 22);
        int num5 = B2(d, 24);
        int num6 = 26;
        int num7 = B4(d, num6);
        int num8 = num6 + 4;
        num6 += 4 + num7;
        num6 += 4 + B4(d, num6);
        num6 += 4 + B4(d, num6);
        int num9 = B2(d, num6);
        num6 += 2;
        bool flag = num4 != 8 && num4 != 16;
        if (!flag)
        {
            bool flag2 = (uint)(num5 - 1) <= 3u;
            flag = !flag2;
        }
        if (flag)
        {
            throw new InvalidDataException("Only gray, indexed, RGB and CMYK Photoshop files of 8 or 16 bits are read");
        }
        int num10 = num4 / 8;
        byte[][] array = new byte[Math.Min(num, 5)][];
        int num11 = num6;
        switch (num9)
        {
        case 1:
            num6 += num * num2 * 2;
            break;
        default:
            throw new InvalidDataException("This Photoshop file is packed in an unusual way. Save it with 'Maximize compatibility'");
        case 0:
            break;
        }
        for (int i = 0; i < array.Length; i++)
        {
            byte[] array2 = (array[i] = new byte[num3 * num2]);
            for (int j = 0; j < num2; j++)
            {
                if (num9 == 0)
                {
                    for (int k = 0; k < num3; k++)
                    {
                        array2[j * num3 + k] = d[num6 + k * num10];
                    }
                    num6 += num3 * num10;
                    continue;
                }
                int num12 = num6 + B2(d, num11 + (i * num2 + j) * 2);
                int num13 = 0;
                while (num6 < num12)
                {
                    int num14 = (sbyte)d[num6++];
                    if (num14 >= 0)
                    {
                        for (num14++; num14 > 0; num14--)
                        {
                            if (num13 % num10 == 0 && num13 / num10 < num3)
                            {
                                array2[j * num3 + num13 / num10] = d[num6];
                            }
                            num6++;
                            num13++;
                        }
                    }
                    else
                    {
                        if (num14 <= -128)
                        {
                            continue;
                        }
                        for (num14 = 1 - num14; num14 > 0; num14--)
                        {
                            if (num13 % num10 == 0 && num13 / num10 < num3)
                            {
                                array2[j * num3 + num13 / num10] = d[num6];
                            }
                            num13++;
                        }
                        num6++;
                    }
                }
                num6 = num12;
            }
        }
        byte[] array3 = new byte[num3 * num2 * 4];
        for (int l = 0; l < num2; l++)
        {
            for (int m = 0; m < num3; m++)
            {
                int num15 = l * num3 + m;
                int num16 = ((num2 - 1 - l) * num3 + m) * 4;
                array3[num16 + 3] = byte.MaxValue;
                switch (num5)
                {
                case 1:
                    array3[num16] = (array3[num16 + 1] = (array3[num16 + 2] = array[0][num15]));
                    if (num > 1)
                    {
                        array3[num16 + 3] = array[1][num15];
                    }
                    break;
                case 2:
                    array3[num16] = d[num8 + array[0][num15]];
                    array3[num16 + 1] = d[num8 + 256 + array[0][num15]];
                    array3[num16 + 2] = d[num8 + 512 + array[0][num15]];
                    break;
                case 3:
                {
                    array3[num16] = array[0][num15];
                    array3[num16 + 1] = array[1][num15];
                    array3[num16 + 2] = array[2][num15];
                    if (num <= 3)
                    {
                        break;
                    }
                    int num17 = array[3][num15];
                    array3[num16 + 3] = (byte)num17;
                    if (num17 > 0 && num17 < 255)
                    {
                        for (int num18 = 0; num18 < 3; num18++)
                        {
                            array3[num16 + num18] = (byte)Math.Clamp((array3[num16 + num18] + num17 - 255) * 255 / num17, 0, 255);
                        }
                    }
                    break;
                }
                default:
                {
                    for (int n = 0; n < 3; n++)
                    {
                        array3[num16 + n] = (byte)(array[n][num15] * array[3][num15] / 255);
                    }
                    if (num > 4)
                    {
                        array3[num16 + 3] = array[4][num15];
                    }
                    break;
                }
                }
            }
        }
        return (num3, num2, array3, null);
    }

    private static (int, int, byte[], Half[]) Tiff(byte[] d)
    {
        bool le = d[0] == 73;
        int num = U(4);
        int num2 = U2(num);
        Dictionary<int, int[]> tag = new Dictionary<int, int[]>();
        for (int i = 0; i < num2; i++)
        {
            int num3 = num + 2 + i * 12;
            int num4 = U2(num3 + 2);
            int num5 = U(num3 + 4);
            int num6;
            switch (num4)
            {
            case 1:
            case 2:
            case 6:
            case 7:
                num6 = 1;
                break;
            case 3:
            case 8:
                num6 = 2;
                break;
            case 5:
            case 10:
            case 12:
                num6 = 8;
                break;
            default:
                num6 = 4;
                break;
            }
            int z = num6;
            if (num5 > 4194304)
            {
                continue;
            }
            int s = ((z * num5 <= 4) ? (num3 + 8) : U(num3 + 8));
            if (z != 8)
            {
                tag[U2(num3)] = (from k in Enumerable.Range(0, num5)
                    select (z != 1) ? ((z != 2) ? U(s + k * 4) : U2(s + k * 2)) : d[s + k]).ToArray();
            }
        }
        int num7 = G(256, 0);
        int num8 = G(257, 0);
        int bits = G(258, 1);
        int num9 = G(259, 1);
        int num10 = G(262, 1);
        int spp = G(277, 1);
        int num11 = G(317, 1);
        int num12 = G(284, 1);
        int num13 = G(339, 1);
        bool flag = tag.ContainsKey(322);
        int num14 = (flag ? G(322, num7) : num7);
        int num15 = (flag ? G(323, num8) : Math.Min(G(278, num8), num8));
        int[] array = tag[flag ? 324 : 273];
        int[] array2 = tag.GetValueOrDefault(flag ? 325 : 279) ?? new int[1] { d.Length - array[0] };
        bool flag2;
        switch (bits)
        {
        case 1:
        case 8:
        case 16:
        case 32:
            flag2 = true;
            break;
        default:
            flag2 = false;
            break;
        }
        if (!flag2 || num12 != 1)
        {
            throw new InvalidDataException("This kind of TIFF file is not read");
        }
        if (num15 <= 0)
        {
            num15 = num8;
        }
        byte[] array3 = new byte[num7 * num8 * 4];
        Half[] array4 = ((bits == 32 && num13 == 3) ? new Half[num7 * num8 * 4] : null);
        int row = (num14 * spp * bits + 7) / 8;
        int num16 = (num7 + num14 - 1) / num14;
        int[] valueOrDefault = tag.GetValueOrDefault(320);
        for (int num17 = 0; num17 < array.Length; num17++)
        {
            Span<byte> span = d.AsSpan(array[num17], Math.Min(array2[num17], d.Length - array[num17]));
            int num18 = (flag ? num15 : Math.Min(num15, num8 - num17 * num15));
            if (num18 <= 0)
            {
                break;
            }
            byte[] array5;
            switch (num9)
            {
            case 1:
                array5 = span.ToArray();
                break;
            case 5:
                array5 = Lzw(span, row * num18);
                break;
            case 8:
            case 32946:
                array5 = Unzip(span.ToArray(), row * num18);
                break;
            case 32773:
                array5 = Bits_(span, row * num18);
                break;
            default:
                throw new InvalidDataException("This TIFF file is packed in a way that is not read");
            }
            byte[] p = array5;
            if (p.Length < row * num18)
            {
                Array.Resize(ref p, row * num18);
            }
            if (num11 == 2 && (bits == 8 || bits == 16) && num11 == 2)
            {
                for (int num19 = 0; num19 < num18; num19++)
                {
                    for (int num20 = spp; num20 < num14 * spp; num20++)
                    {
                        int num21 = num19 * row;
                        if (bits == 8)
                        {
                            p[num21 + num20] += p[num21 + num20 - spp];
                            continue;
                        }
                        int num22 = num21 + num20 * 2;
                        int num23 = num22 - spp * 2;
                        int num24 = (le ? (p[num22] | (p[num22 + 1] << 8)) : ((p[num22] << 8) | p[num22 + 1])) + (le ? (p[num23] | (p[num23 + 1] << 8)) : ((p[num23] << 8) | p[num23 + 1]));
                        if (le)
                        {
                            p[num22] = (byte)num24;
                            p[num22 + 1] = (byte)(num24 >> 8);
                        }
                        else
                        {
                            p[num22] = (byte)(num24 >> 8);
                            p[num22 + 1] = (byte)num24;
                        }
                    }
                }
            }
            int num25 = (flag ? (num17 % num16 * num14) : 0);
            int num26 = (flag ? (num17 / num16 * num15) : (num17 * num15));
            int y;
            for (y = 0; y < num18 && num26 + y < num8; y++)
            {
                int x;
                for (x = 0; x < num14 && num25 + x < num7; x++)
                {
                    int num27 = ((num8 - 1 - num26 - y) * num7 + num25 + x) * 4;
                    if (array4 != null)
                    {
                        for (int num28 = 0; num28 < 3; num28++)
                        {
                            array4[num27 + num28] = (Half)V((spp >= 3) ? num28 : 0);
                        }
                        array4[num27 + 3] = (Half)((spp > 3) ? V(3) : 1f);
                        continue;
                    }
                    array3[num27 + 3] = byte.MaxValue;
                    if (num10 == 3 && valueOrDefault != null)
                    {
                        int num29 = S(0);
                        int num30 = valueOrDefault.Length / 3;
                        array3[num27] = (byte)(valueOrDefault[num29] >> 8);
                        array3[num27 + 1] = (byte)(valueOrDefault[num30 + num29] >> 8);
                        array3[num27 + 2] = (byte)(valueOrDefault[2 * num30 + num29] >> 8);
                        continue;
                    }
                    if (num10 == 5 && spp >= 4)
                    {
                        for (int num31 = 0; num31 < 3; num31++)
                        {
                            array3[num27 + num31] = (byte)((255 - S(num31)) * (255 - S(3)) / 255);
                        }
                        continue;
                    }
                    if (spp >= 3)
                    {
                        for (int num32 = 0; num32 < 3; num32++)
                        {
                            array3[num27 + num32] = (byte)S(num32);
                        }
                        if (spp > 3)
                        {
                            array3[num27 + 3] = (byte)S(3);
                        }
                        continue;
                    }
                    int num33 = S(0);
                    if (num10 == 0)
                    {
                        num33 = 255 - num33;
                    }
                    array3[num27] = (array3[num27 + 1] = (array3[num27 + 2] = (byte)num33));
                    if (spp == 2)
                    {
                        array3[num27 + 3] = (byte)S(1);
                    }
                }
                int S(int c)
                {
                    if (bits != 1)
                    {
                        if (bits != 8)
                        {
                            return p[y * row + (x * spp + c) * 2 + (le ? 1 : 0)];
                        }
                        return p[y * row + x * spp + c];
                    }
                    return ((p[y * row + (x >> 3)] >> 7 - (x & 7)) & 1) * 255;
                }
                float V(int c)
                {
                    int start = y * row + (x * spp + c) * 4;
                    return BitConverter.Int32BitsToSingle(le ? BinaryPrimitives.ReadInt32LittleEndian(p.AsSpan(start)) : BinaryPrimitives.ReadInt32BigEndian(p.AsSpan(start)));
                }
            }
        }
        return (num7, num8, array3, array4);
        int G(int k, int def)
        {
            if (!tag.TryGetValue(k, out var value) || value.Length == 0)
            {
                return def;
            }
            return value[0];
        }
        int U(int num34)
        {
            if (!le)
            {
                return (U2(num34) << 16) | U2(num34 + 2);
            }
            return U2(num34) | (U2(num34 + 2) << 16);
        }
        int U2(int num34)
        {
            if (!le)
            {
                return (d[num34] << 8) | d[num34 + 1];
            }
            return d[num34] | (d[num34 + 1] << 8);
        }
    }

    private static byte[] Unzip(byte[] s, int n)
    {
        using ZLibStream zLibStream = new ZLibStream(new MemoryStream(s), CompressionMode.Decompress);
        byte[] array = new byte[n];
        int num;
        for (int i = 0; i < n; i += num)
        {
            if ((num = zLibStream.Read(array, i, n - i)) <= 0)
            {
                break;
            }
        }
        return array;
    }

    private static byte[] Bits_(ReadOnlySpan<byte> s, int n)
    {
        byte[] array = new byte[n];
        int num = 0;
        int num2 = 0;
        while (num < s.Length && num2 < n)
        {
            int num3 = (sbyte)s[num++];
            if (num3 >= 0)
            {
                num3++;
                while (num3 > 0 && num2 < n && num < s.Length)
                {
                    array[num2++] = s[num++];
                    num3--;
                }
            }
            else if (num3 > -128)
            {
                num3 = 1 - num3;
                while (num3 > 0 && num2 < n)
                {
                    array[num2++] = s[num];
                    num3--;
                }
                num++;
            }
        }
        return array;
    }

    private static byte[] Lzw(ReadOnlySpan<byte> s, int n)
    {
        byte[] array = new byte[n];
        int num = 0;
        int num2 = 0;
        int num3 = 9;
        int num4 = 258;
        int[] array2 = new int[4097];
        byte[] array3 = new byte[4097];
        int[] array4 = new int[4097];
        for (int i = 0; i < 256; i++)
        {
            array3[i] = (byte)i;
            array4[i] = 1;
            array2[i] = -1;
        }
        int num5 = -1;
        while (num < n)
        {
            int num6 = num2 >> 3;
            if (num6 + 2 >= s.Length + 1)
            {
                break;
            }
            int num7 = 0;
            for (int j = 0; j < 4; j++)
            {
                num7 = (num7 << 8) | ((num6 + j < s.Length) ? s[num6 + j] : 0);
            }
            int num8 = num7 << (num2 & 7) >>> 32 - num3;
            num2 += num3;
            switch (num8)
            {
            case 256:
                num3 = 9;
                num4 = 258;
                num5 = -1;
                continue;
            default:
            {
                if (num5 < 0)
                {
                    array[num++] = array3[num8];
                    num5 = num8;
                    continue;
                }
                int num9 = ((num8 < num4) ? num8 : num5);
                int num10 = array4[num9];
                int num11 = num + num10 - 1;
                for (int num12 = num9; num12 >= 0; num12 = array2[num12])
                {
                    if (num11 < n)
                    {
                        array[num11] = array3[num12];
                    }
                    num11--;
                }
                byte b = array[num];
                num += num10;
                if (num8 >= num4 && num < n)
                {
                    array[num++] = b;
                }
                if (num4 < 4096)
                {
                    array2[num4] = num5;
                    array3[num4] = b;
                    array4[num4] = array4[num5] + 1;
                    num4++;
                }
                if (num4 >= (1 << num3) - 1 && num3 < 12)
                {
                    num3++;
                }
                num5 = num8;
                continue;
            }
            case 257:
                break;
            }
            break;
        }
        return array;
    }

    private static (int, int, byte[], Half[]) Exr(byte[] d)
    {
        int i = 4;
        if ((I() & 0x1A00) != 0)
        {
            throw new InvalidDataException("Only simple EXR files are read, not deep, tiled or many-part ones");
        }
        List<(string, int)> list = new List<(string, int)>(); var logs = new List<bool>();
        int num = 0;
        int num2 = 0;
        int num3 = 0;
        int num4 = 0;
        int num5 = 0;
        while (d[i] != 0)
        {
            string text = Z();
            Z();
            int num6 = I();
            int num7 = i + num6;
            switch (text)
            {
            case "channels":
                while (d[i] != 0)
                {
                    string item = Z();
                    int item2 = I();
                    logs.Add(d[i] != 0); i += 12;
                    list.Add((item, item2));
                }
                break;
            case "compression":
                num = d[i];
                break;
            case "dataWindow":
                num2 = I();
                num3 = I();
                num4 = I();
                num5 = I();
                break;
            }
            i = num7;
        }
        i++;
        int num8 = num4 - num2 + 1;
        int num9 = num5 - num3 + 1;
        int num10;
        switch (num)
        {
        case 0:
        case 1:
        case 2:
            num10 = 1;
            break;
        case 3:
            num10 = 16;
            break;
        case 4: case 5: case 6: case 7: num10 = ExrPacks.Lines(num); break;
        default:
            throw new InvalidDataException("This EXR file is packed in a way that is not read. Save it with ZIP or without packing");
        }
        int num11 = num10;
        if (num8 <= 0 || num9 <= 0 || (long)num8 * (long)num9 > 67108864)
        {
            throw new InvalidDataException("This EXR file has a wrong size");
        }
        int num12 = list.Sum(((string n, int t) c) => (c.t != 1) ? 4 : 2) * num8;
        int num13 = (num9 + num11 - 1) / num11;
        long[] array = new long[num13];
        for (int num14 = 0; num14 < num13; num14++)
        {
            array[num14] = BitConverter.ToInt64(d, i);
            i += 8;
        }
        Half[] array2 = new Half[num8 * num9 * 4];
        for (int num15 = 3; num15 < array2.Length; num15 += 4)
        {
            array2[num15] = (Half)1f;
        }
        bool flag = list.Exists(((string n, int t) c) => c.n == "Y") && !list.Exists(((string n, int t) c) => c.n == "R");
        for (int num16 = 0; num16 < num13; num16++)
        {
            i = (int)array[num16];
            int num17 = I() - num3;
            int num18 = I();
            int num19 = Math.Min(num11, num9 - num17);
            int num20 = num12 * num19;
            byte[] array3;
            if (num == 0 || num18 == num20)
            {
                array3 = d[i..(i + num18)];
            }
            else if (num >= 4) array3 = ExrPacks.Open(num, d.AsSpan(i, num18), list, logs.ToArray(), num8, num19, num20);
            else
            {
                byte[] array4 = ((num == 1) ? Rle(d.AsSpan(i, num18), num20) : Unzip(d[i..(i + num18)], num20));
                for (int num21 = 1; num21 < array4.Length; num21++)
                {
                    array4[num21] = (byte)(array4[num21 - 1] + array4[num21] - 128);
                }
                array3 = new byte[num20];
                int num22 = (num20 + 1) / 2;
                for (int num23 = 0; num23 < num20; num23++)
                {
                    array3[num23] = array4[((num23 & 1) == 0) ? (num23 / 2) : (num22 + num23 / 2)];
                }
            }
            int num24 = 0;
            for (int num25 = 0; num25 < num19; num25++)
            {
                foreach (var item5 in list)
                {
                    string item3 = item5.Item1;
                    int item4 = item5.Item2;
                    int num26 = item3 switch
                    {
                        "R" => 0, 
                        "G" => 1, 
                        "B" => 2, 
                        "A" => 3, 
                        "Y" => 0, 
                        _ => -1, 
                    };
                    for (int num27 = 0; num27 < num8; num27++)
                    {
                        float value = item4 switch
                        {
                            2 => BitConverter.ToSingle(array3, num24), 
                            1 => (float)BitConverter.ToHalf(array3, num24), 
                            _ => BitConverter.ToUInt32(array3, num24), 
                        };
                        num24 += ((item4 == 1) ? 2 : 4);
                        if (num26 >= 0)
                        {
                            int num28 = ((num9 - 1 - num17 - num25) * num8 + num27) * 4;
                            Half half = (Half)Math.Clamp(value, -65000f, 65000f);
                            if (flag && num26 == 0)
                            {
                                array2[num28] = (array2[num28 + 1] = (array2[num28 + 2] = half));
                            }
                            else
                            {
                                array2[num28 + num26] = half;
                            }
                        }
                    }
                }
            }
        }
        return (num8, num9, null, array2);
        int I()
        {
            int result = BitConverter.ToInt32(d, i);
            i += 4;
            return result;
        }
        string Z()
        {
            int num29 = i;
            for (; d[i] != 0; i++)
            {
            }
            return Encoding.ASCII.GetString(d, num29, i++ - num29);
        }
    }

    private static byte[] Rle(ReadOnlySpan<byte> s, int n)
    {
        byte[] array = new byte[n];
        int num = 0;
        int num2 = 0;
        while (num < s.Length && num2 < n)
        {
            int num3 = (sbyte)s[num++];
            if (num3 < 0)
            {
                num3 = -num3;
                while (num3 > 0 && num2 < n)
                {
                    array[num2++] = s[num++];
                    num3--;
                }
                continue;
            }
            num3++;
            while (num3 > 0 && num2 < n)
            {
                array[num2++] = s[num];
                num3--;
            }
            num++;
        }
        return array;
    }
}

[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
public sealed class InspectorNameAttribute(string displayName) : PropertyAttribute
{
    public readonly string displayName = displayName;
}

public sealed partial class Texture2DArray : Texture
{
    private readonly byte[][] px;

    private int id;

    private int epoch;

    private int stamp = 1;

    private int sent;

    public int depth { get; }

    public Texture2DArray(int w, int h, int n, TextureFormat textureFormat = TextureFormat.RGBA32, bool mipChain = true)
    {
        width = w;
        height = h;
        depth = n;
        px = (from _ in Enumerable.Range(0, n)
            select new byte[w * h * 4]).ToArray();
    }

    public void SetPixels(Color[] colors, int arrayElement)
    {
        byte[] array = px[arrayElement];
        for (int i = 0; i < colors.Length && i * 4 < array.Length; i++)
        {
            Color32 color = colors[i];
            array[i * 4] = color.r;
            array[i * 4 + 1] = color.g;
            array[i * 4 + 2] = color.b;
            array[i * 4 + 3] = color.a;
        }
    }

    public Color[] GetPixels(int arrayElement)
    {
        byte[] array = px[arrayElement];
        Color[] array2 = new Color[array.Length / 4];
        for (int i = 0; i < array2.Length; i++)
        {
            array2[i] = new Color32(array[i * 4], array[i * 4 + 1], array[i * 4 + 2], array[i * 4 + 3]);
        }
        return array2;
    }

    public void SetLayer(int layer, Texture2D t)
    {
        px[layer] = t.Scaled(width, height);
    }

    public void Apply(bool updateMipmaps = true)
    {
        stamp++;
    }

    internal override int Handle()
    {
        return 0;
    }

    GL.Owned own;

    internal int Stack()
    {
        if (epoch == GL.epoch && sent == stamp)
        {
            return id;
        }
        if (epoch != GL.epoch)
        {
            id = GL.NewTexture(ref own);
        }
        epoch = GL.epoch;
        sent = stamp;
        GL.BindTex(20, 35866, id);
        GL.TexVolume(35866, width, height, depth, px.SelectMany((byte[] p) => p).ToArray(), 35907);
        GL.MipmapOf(35866);
        GL.Param(35866, 10241, 9987);
        GL.Param(35866, 10240, 9729);
        int v = ((wrapMode == TextureWrapMode.Clamp) ? 33071 : 10497);
        GL.Param(35866, 10242, v);
        GL.Param(35866, 10243, v);
        GL.BindTex(20, 35866, 0);
        return id;
    }
}

public partial struct WebCamDevice
{
    public string name { get; set; }

    public bool isFrontFacing { get; set; }

    public Resolution[] availableResolutions { get; set; }

    public WebCamKind kind => WebCamKind.WideAngle;
}

public enum CustomRenderTextureInitializationSource
{
    TextureAndColor,
    Material
}

public partial struct RenderParams
{
    public Material material;

    public MaterialPropertyBlock matProps;

    public int layer;

    public Camera camera;

    public ShadowCastingMode shadowCastingMode;

    public bool receiveShadows;

    public Bounds worldBounds;

    public RenderParams(Material mat)
    {
        this = default;
        material = mat;
        receiveShadows = false;
    }
}

public enum ScaleMode
{
    StretchToFill,
    ScaleAndCrop,
    ScaleToFit
}

public delegate void AndroidJavaRunnable();

public struct Ray2D
{
    public Vector2 origin;

    private Vector2 d;

    public Vector2 direction
    {
        readonly get
        {
            return d;
        }
        set
        {
            d = value.normalized;
        }
    }

    public Ray2D(Vector2 o, Vector2 direction)
    {
        origin = o;
        d = direction.normalized;
    }

    public readonly Vector2 GetPoint(float distance)
    {
        return origin + d * distance;
    }
}

[AttributeUsage(AttributeTargets.Class)]
public sealed class SelectionBaseAttribute : Attribute
{
}

[Serializable]
public sealed partial class GUIStyle
{
    public string name = "";

    public GUIStyleState normal = new GUIStyleState();

    public GUIStyleState hover = new GUIStyleState();

    public GUIStyleState active = new GUIStyleState();

    public GUIStyleState focused = new GUIStyleState();

    public GUIStyleState onNormal = new GUIStyleState();

    public GUIStyleState onActive = new GUIStyleState();

    public RectOffset border = new RectOffset(6, 6, 6, 6);

    public RectOffset padding = new RectOffset();

    public RectOffset margin = new RectOffset();

    public Font font;

    public int fontSize;

    public FontStyle fontStyle;

    public TextAnchor alignment;

    public bool wordWrap;

    public bool richText = true;

    public bool stretchWidth = true;

    public bool stretchHeight;

    public float fixedWidth;

    public float fixedHeight;

    public TextClipping clipping = TextClipping.Clip;

    public ImagePosition imagePosition;

    public Vector2 contentOffset;

    public static readonly GUIStyle none = new GUIStyle();

    internal int Size
    {
        get
        {
            if (fontSize <= 0)
            {
                return 13;
            }
            return fontSize;
        }
    }

    public float lineHeight => (float)Size * 1.3f;

    public GUIStyle()
    {
    }

    public GUIStyle(GUIStyle other)
    {
        foreach (FieldInfo item in from f in typeof(GUIStyle).GetFields()
            where !f.IsStatic
            select f)
        {
            FieldInfo current;
            object value = (current = item).GetValue(other);
            object value2 = ((value is GUIStyleState gUIStyleState) ? gUIStyleState.Copy() : ((!(value is RectOffset rectOffset)) ? value : new RectOffset(rectOffset.left, rectOffset.right, rectOffset.top, rectOffset.bottom)));
            current.SetValue(this, value2);
        }
    }

    public static implicit operator GUIStyle(string n)
    {
        return GUI.skin.GetStyle(n);
    }

    public Vector2 CalcSize(GUIContent content)
    {
        float num = 0f;
        float a = 0f;
        if (content.text != "")
        {
            (num, a) = GuiPaint.Measure(content.text, this, 0f);
        }
        if (content.image != null)
        {
            num += (float)content.image.width;
            a = Mathf.Max(a, content.image.height);
        }
        num = ((fixedWidth > 0f) ? fixedWidth : (num + (float)padding.horizontal));
        a = ((fixedHeight > 0f) ? fixedHeight : (Mathf.Max(a, (content.image == null) ? lineHeight : 0f) + (float)padding.vertical));
        return new Vector2(MathF.Ceiling(num), MathF.Ceiling(a));
    }

    public float CalcHeight(GUIContent content, float width)
    {
        if (!(fixedHeight > 0f))
        {
            return MathF.Ceiling(Mathf.Max(lineHeight, Mathf.Max(GuiPaint.Measure(content.text, this, wordWrap ? (width - (float)padding.horizontal) : 0f).h, (content.image != null) ? content.image.height : 0)) + (float)padding.vertical);
        }
        return fixedHeight;
    }

    public void Draw(Rect position, GUIContent content, bool isHover, bool isActive, bool on, bool hasKeyboardFocus)
    {
        GUIStyleState st;
        if (on)
        {
            st = (isActive ? onActive : onNormal);
        }
        else if (isActive)
        {
            st = this.active;
        }
        else if (hasKeyboardFocus)
        {
            st = focused;
        }
        else
        {
            st = (isHover ? this.hover : normal);
        }
        GuiPaint.Styled(position, content, this, st);
    }

    public void Draw(Rect position, GUIContent content, int controlID)
    {
        Draw(position, content, isHover: false, GUIUtility.hotControl == controlID, on: false, GUIUtility.keyboardControl == controlID);
    }
}



public enum FullScreenMode
{
    ExclusiveFullScreen,
    FullScreenWindow,
    MaximizedWindow,
    Windowed
}

public sealed class ExitGUIException : Exception
{
}

public enum AudioSpeakerMode
{
    Mono = 1,
    Stereo,
    Quad,
    Surround,
    Mode5point1,
    Mode7point1,
    Prologic
}

public enum ParticleSystemTriggerEventType
{
    Inside,
    Outside,
    Enter,
    Exit
}

[RequireComponent(typeof(Camera), null, null)]
[DisallowMultipleComponent]
public sealed partial class Skybox : Behaviour
{
    private readonly SceneRender rs = new SceneRender();

    [Show]
    public SkyType sky { get; set; } = SkyType.Panorama;

    [Show]
    public Texture2D panorama { get; set; }

    [Show]
    public Texture2D front { get; set; }

    [Show]
    public Texture2D back { get; set; }

    [Show]
    public Texture2D left { get; set; }

    [Show]
    public Texture2D right { get; set; }

    [Show]
    public Texture2D up { get; set; }

    [Show]
    public Texture2D down { get; set; }

    [Show]
    public Color tint { get; set; } = Color.white;

    [Show]
    [Min(0f)]
    public float exposure { get; set; } = 1f;

    [Show]
    [Range(0f, 360f)]
    public float rotation { get; set; }

    [Show]
    public Color skyColor { get; set; } = new Color(0.3f, 0.5f, 0.8f);

    [Show]
    public Color horizonColor { get; set; } = new Color(0.7f, 0.8f, 0.9f);

    [Show]
    public Color groundColor { get; set; } = new Color(0.35f, 0.33f, 0.3f);

    internal SceneRender Over(SceneRender b)
    {
        if (!enabled)
        {
            return b;
        }
        rs.sky = sky;
        rs.skyTexture = panorama;
        rs.skyFront = front;
        rs.skyBack = back;
        rs.skyLeft = left;
        rs.skyRight = right;
        rs.skyUp = up;
        rs.skyDown = down;
        rs.skyTint = tint;
        rs.skyExposure = exposure;
        rs.skyRotation = rotation;
        rs.skyColor = skyColor;
        rs.horizonColor = horizonColor;
        rs.groundColor = groundColor;
        rs.exposure = b.exposure;
        return rs;
    }
}

public enum TextClipping
{
    Overflow,
    Clip
}

public static class ScreenCapture
{
    public static Texture2D CaptureScreenshotAsTexture(int superSize = 1)
    {
        superSize = Mathf.Clamp(superSize, 1, 8);
        int w = Screen.width * superSize;
        int h = Screen.height * superSize;
        return new Texture2D(w, h, RenderPipeline.Shoot(w, h))
        {
            name = "Screenshot"
        };
    }

    public static void CaptureScreenshot(string filename, int superSize = 1)
    {
        string full = (Path.IsPathRooted(filename) ? filename : Path.Combine(Application.persistentDataPath, filename));
        RenderPipeline.afterFrame = (Action)Delegate.Combine(RenderPipeline.afterFrame, (Action)(() =>
        {
            Texture2D t = CaptureScreenshotAsTexture(superSize);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllBytes(full, t.EncodeToPNG());
        }));
    }

    public static void CaptureScreenshotIntoRenderTexture(RenderTexture renderTexture)
    {
        byte[] rgba = RenderPipeline.Shoot(renderTexture.width, renderTexture.height);
        Graphics.Blit(new Texture2D(renderTexture.width, renderTexture.height, rgba, linear: true)
        {
            mipmaps = false
        }, renderTexture);
    }
}

public enum CursorLockMode
{
    None,
    Locked,
    Confined
}

public sealed partial class CustomCollider2D : Collider2D
{
    private readonly List<Piece> own = new List<Piece>();

    public int customShapeCount => own.Count;

    public void SetCustomShapes(PhysicsShapeGroup2D physicsShapeGroup)
    {
        own.Clear();
        own.AddRange(physicsShapeGroup.l);
        Rebuild();
    }

    public void ClearCustomShapes()
    {
        own.Clear();
        Rebuild();
    }

    public void ClearCustomShapes(int shapeIndex, int shapeCount)
    {
        own.RemoveRange(shapeIndex, shapeCount);
        Rebuild();
    }

    public int GetCustomShapes(PhysicsShapeGroup2D physicsShapeGroup)
    {
        physicsShapeGroup.Clear();
        physicsShapeGroup.l.AddRange(own);
        return own.Count;
    }

    internal override IEnumerable<Piece> Pieces()
    {
        return own;
    }

    internal override void Added()
    {
    }
}

public enum ParticleSystemForceFieldShape
{
    Sphere,
    Hemisphere,
    Cylinder,
    Box
}

public static class JsonUtility
{
    private static readonly JsonSerializerOptions Tight = new JsonSerializerOptions
    {
        TypeInfoResolver = JsonSerializerOptions.Default.TypeInfoResolver,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string ToJson(object obj, bool prettyPrint = false)
    {
        if (obj == null)
        {
            return "";
        }
        JsonNode jsonNode = W(obj, obj.GetType(), 0, top: true);
        if (!prettyPrint)
        {
            return jsonNode.ToJsonString(Tight);
        }
        return jsonNode.ToJsonString(new JsonSerializerOptions(Json.Pretty)
        {
            IndentSize = 4
        });
    }

    public static T FromJson<T>(string json)
    {
        return (T)FromJson(json, typeof(T));
    }

    public static object FromJson(string json, Type type)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }
        JsonNode n = Parse(json);
        if (typeof(Object).IsAssignableFrom(type) && !typeof(ScriptableObject).IsAssignableFrom(type))
        {
            throw new ArgumentException("Cannot make a " + type.Name + " from JSON. Use FromJsonOverwrite on one that exists.");
        }
        return R(n, type, null, 0);
    }

    public static void FromJsonOverwrite(string json, object objectToOverwrite)
    {
        if (objectToOverwrite == null)
        {
            throw new ArgumentNullException("into");
        }
        if (Parse(json) is JsonObject o)
        {
            Fill(objectToOverwrite, o, 0);
        }
    }

    private static JsonNode Parse(string s)
    {
        try
        {
            return JsonNode.Parse(s, null, new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip
            });
        }
        catch (JsonException ex)
        {
            throw new ArgumentException("JSON parse error: " + ex.Message);
        }
    }

    private static JsonNode N(double d, bool single)
    {
        if (!double.IsFinite(d))
        {
            return JsonValue.Create(0);
        }
        if (!single)
        {
            return JsonValue.Create(d);
        }
        return JsonValue.Create((float)d);
    }

    private static JsonObject P(params (string, float)[] p)
    {
        JsonObject jsonObject = new JsonObject();
        for (int i = 0; i < p.Length; i++)
        {
            (string, float) tuple = p[i];
            string item = tuple.Item1;
            float item2 = tuple.Item2;
            jsonObject[item] = N(item2, single: true);
        }
        return jsonObject;
    }

    private static JsonNode W(object v, Type t, int deep, bool top = false)
    {
        if (deep > 10)
        {
            return null;
        }
        if (!top && typeof(Object).IsAssignableFrom(t))
        {
            return new JsonObject { ["instanceID"] = ((v is Object obj && obj != null) ? obj.GetInstanceID() : 0) };
        }
        Type type = Field.Element(t);
        if ((object)type != null)
        {
            JsonArray jsonArray = new JsonArray();
            if (v is IList list)
            {
                foreach (object item in list)
                {
                    jsonArray.Add(W(item, type, deep + 1));
                }
            }
            return jsonArray;
        }
        if (t == typeof(string))
        {
            return ((string)v) ?? "";
        }
        if (v == null)
        {
            v = Field.New(t);
        }
        if (v == null)
        {
            return null;
        }
        if (!(v is float num))
        {
            if (!(v is double d))
            {
                if (!(v is bool flag))
                {
                    if (!(v is char c))
                    {
                        if (!(v is ulong value))
                        {
                            if (!(v is Enum value2))
                            {
                                if (!(v is Vector2 vector))
                                {
                                    if (!(v is Vector3 vector2))
                                    {
                                        if (!(v is Vector4 vector3))
                                        {
                                            if (!(v is Quaternion quaternion))
                                            {
                                                if (!(v is Color color))
                                                {
                                                    if (!(v is Color32 color2))
                                                    {
                                                        if (!(v is Vector2Int vector2Int))
                                                        {
                                                            if (!(v is Vector3Int vector3Int))
                                                            {
                                                                if (!(v is Rect rect))
                                                                {
                                                                    if (!(v is Bounds bounds))
                                                                    {
                                                                        if (v is LayerMask layerMask)
                                                                        {
                                                                            return new JsonObject { ["m_Bits"] = layerMask.value };
                                                                        }
                                                                        if (t.IsPrimitive)
                                                                        {
                                                                            return Convert.ToInt64(v);
                                                                        }
                                                                        JsonObject jsonObject = new JsonObject();
                                                                        Field[] array = Field.Of(v.GetType());
                                                                        foreach (Field field in array)
                                                                        {
                                                                            jsonObject[field.Name] = W(field.Read(v), field.Type, deep + 1);
                                                                        }
                                                                        return jsonObject;
                                                                    }
                                                                    return new JsonObject
                                                                    {
                                                                        ["m_Center"] = W(bounds.center, typeof(Vector3), 0),
                                                                        ["m_Extent"] = W(bounds.extents, typeof(Vector3), 0)
                                                                    };
                                                                }
                                                                return P(("x", rect.x), ("y", rect.y), ("width", rect.width), ("height", rect.height));
                                                            }
                                                            return new JsonObject
                                                            {
                                                                ["x"] = vector3Int.x,
                                                                ["y"] = vector3Int.y,
                                                                ["z"] = vector3Int.z
                                                            };
                                                        }
                                                        return new JsonObject
                                                        {
                                                            ["x"] = vector2Int.x,
                                                            ["y"] = vector2Int.y
                                                        };
                                                    }
                                                    return new JsonObject
                                                    {
                                                        ["r"] = color2.r,
                                                        ["g"] = color2.g,
                                                        ["b"] = color2.b,
                                                        ["a"] = color2.a
                                                    };
                                                }
                                                return P(("r", color.r), ("g", color.g), ("b", color.b), ("a", color.a));
                                            }
                                            return P(("x", quaternion.x), ("y", quaternion.y), ("z", quaternion.z), ("w", quaternion.w));
                                        }
                                        return P(("x", vector3.x), ("y", vector3.y), ("z", vector3.z), ("w", vector3.w));
                                    }
                                    return P(("x", vector2.x), ("y", vector2.y), ("z", vector2.z));
                                }
                                return P(("x", vector.x), ("y", vector.y));
                            }
                            return Convert.ToInt64(value2);
                        }
                        return JsonValue.Create(value);
                    }
                    return (int)c;
                }
                return flag;
            }
            return N(d, single: false);
        }
        return N(num, single: true);
    }

    private static float F(JsonNode n, string k, int i)
    {
        if (!(n is JsonObject jsonObject))
        {
            if (!(n is JsonArray jsonArray) || i >= jsonArray.Count)
            {
                return 0f;
            }
            return (float)D(jsonArray[i]);
        }
        return (float)D(jsonObject[k]);
    }

    private static double D(JsonNode n)
    {
        if (!(n is JsonValue jsonValue))
        {
            return 0.0;
        }
        if (!jsonValue.TryGetValue<double>(out var value))
        {
            if (!jsonValue.TryGetValue<bool>(out var value2))
            {
                if (!jsonValue.TryGetValue<string>(out string value3) || !double.TryParse(value3, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                {
                    return 0.0;
                }
                return value;
            }
            return value2 ? 1 : 0;
        }
        return value;
    }

    private static void Fill(object into, JsonObject o, int deep)
    {
        Field[] array = Field.Of(into.GetType());
        foreach (Field field in array)
        {
            if (o.TryGetPropertyValue(field.Name, out JsonNode jsonNode) && jsonNode != null)
            {
                try
                {
                    field.Write(into, R(jsonNode, field.Type, field.Read(into), deep + 1));
                }
                catch (Exception ex) when (!(ex is StackOverflowException))
                {
                    Debug.LogWarning(field.Name + " was not read: " + ex.Message);
                }
            }
        }
    }

    private static object R(JsonNode n, Type t, object old, int deep)
    {
        if (typeof(Object).IsAssignableFrom(t) && deep > 0)
        {
            return old;
        }
        Type type = Field.Element(t);
        if ((object)type != null)
        {
            JsonArray jsonArray = (n as JsonArray) ?? new JsonArray();
            IList list;
            if (!t.IsArray)
            {
                list = (IList)Activator.CreateInstance(t);
            }
            else
            {
                IList list2 = Array.CreateInstance(type, jsonArray.Count);
                list = list2;
            }
            IList list3 = list;
            for (int i = 0; i < jsonArray.Count; i++)
            {
                object value = R(jsonArray[i], type, null, deep + 1);
                if (t.IsArray)
                {
                    list3[i] = value;
                }
                else
                {
                    list3.Add(value);
                }
            }
            return list3;
        }
        if (t == typeof(string))
        {
            string text;
            if (!(n is JsonValue jsonValue) || !jsonValue.TryGetValue<string>(out string value2))
            {
                text = n?.ToString();
                if (text == null)
                {
                    return "";
                }
            }
            else
            {
                text = value2;
            }
            return text;
        }
        if (t == typeof(bool))
        {
            return D(n) != 0.0;
        }
        if (t.IsEnum)
        {
            if (!(n is JsonValue jsonValue2) || !jsonValue2.TryGetValue<string>(out string value3) || !Enum.TryParse(t, value3, out object result))
            {
                return Enum.ToObject(t, (long)D(n));
            }
            return result;
        }
        string value4;
        if (t == typeof(char))
        {
            return (n is JsonValue jsonValue3 && jsonValue3.TryGetValue<string>(out value4) && value4.Length > 0) ? value4[0] : ((char)(int)D(n));
        }
        if (t == typeof(long) && n is JsonValue jsonValue4 && jsonValue4.TryGetValue<long>(out var value5))
        {
            return value5;
        }
        if (t == typeof(ulong) && n is JsonValue jsonValue5 && jsonValue5.TryGetValue<ulong>(out var value6))
        {
            return value6;
        }
        if (t.IsPrimitive)
        {
            return Convert.ChangeType((t == typeof(float) || t == typeof(double)) ? D(n) : Math.Truncate(D(n)), t, CultureInfo.InvariantCulture);
        }
        if (t == typeof(Vector2))
        {
            return new Vector2(F(n, "x", 0), F(n, "y", 1));
        }
        if (t == typeof(Vector3))
        {
            return new Vector3(F(n, "x", 0), F(n, "y", 1), F(n, "z", 2));
        }
        if (t == typeof(Vector4))
        {
            return new Vector4(F(n, "x", 0), F(n, "y", 1), F(n, "z", 2), F(n, "w", 3));
        }
        if (t == typeof(Quaternion))
        {
            return new Quaternion(F(n, "x", 0), F(n, "y", 1), F(n, "z", 2), F(n, "w", 3));
        }
        if (t == typeof(Color))
        {
            return new Color(F(n, "r", 0), F(n, "g", 1), F(n, "b", 2), F(n, "a", 3));
        }
        if (t == typeof(Color32))
        {
            return new Color32((byte)F(n, "r", 0), (byte)F(n, "g", 1), (byte)F(n, "b", 2), (byte)F(n, "a", 3));
        }
        if (t == typeof(Vector2Int))
        {
            return new Vector2Int((int)F(n, "x", 0), (int)F(n, "y", 1));
        }
        if (t == typeof(Vector3Int))
        {
            return new Vector3Int((int)F(n, "x", 0), (int)F(n, "y", 1), (int)F(n, "z", 2));
        }
        if (t == typeof(Rect))
        {
            return new Rect(F(n, "x", 0), F(n, "y", 1), F(n, "width", 2), F(n, "height", 3));
        }
        if (t == typeof(Bounds))
        {
            return (n is JsonObject jsonObject) ? new Bounds
            {
                center = (Vector3)R(jsonObject["m_Center"], typeof(Vector3), null, 1),
                extents = (Vector3)R(jsonObject["m_Extent"], typeof(Vector3), null, 1)
            } : default(Bounds);
        }
        if (t == typeof(LayerMask))
        {
            return new LayerMask
            {
                value = ((n is JsonObject jsonObject2) ? ((int)D(jsonObject2["m_Bits"])) : ((int)D(n)))
            };
        }
        object obj = (typeof(ScriptableObject).IsAssignableFrom(t) ? ScriptableObject.CreateInstance(t) : (old ?? Field.New(t) ?? Activator.CreateInstance(t)));
        if (n is JsonObject o)
        {
            Fill(obj, o, deep);
        }
        return obj;
    }
}

public struct AccelerationEvent
{
    public Vector3 acceleration;

    public float deltaTime;
}

public enum ApplicationInstallMode
{
    Unknown,
    Store,
    DeveloperBuild,
    Adhoc,
    Enterprise,
    Editor
}

public sealed class WindZone : Behaviour
{
    internal static readonly List<WindZone> all = new List<WindZone>();

    [Show]
    public WindZoneMode mode { get; set; }

    [Show]
    [Min(0f)]
    public float radius { get; set; } = 20f;

    [Show]
    [Min(0f)]
    [Tooltip("Steady strength")]
    public float windMain { get; set; } = 1f;

    [Show]
    [Min(0f)]
    [Tooltip("How much the wind changes from place to place")]
    public float windTurbulence { get; set; } = 1f;

    [Show]
    [Min(0f)]
    [Tooltip("Strength of the gusts")]
    public float windPulseMagnitude { get; set; } = 0.5f;

    [Show]
    [Min(0f)]
    [Tooltip("How often gusts come")]
    public float windPulseFrequency { get; set; } = 0.01f;

    internal override void Enter()
    {
        all.Add(this);
    }

    internal override void Leave()
    {
        all.Remove(this);
    }

    public static Vector3 At(Vector3 p)
    {
        if (all.Count == 0)
        {
            return default;
        }
        Vector3 zero = Vector3.zero;
        float num = (Runtime.isPlaying ? Time.time : Time.realtimeSinceStartup);
        foreach (WindZone item in all)
        {
            if (!item.enabled)
            {
                continue;
            }
            float num2 = 1f;
            Vector3 vector;
            if (item.mode == WindZoneMode.Directional)
            {
                vector = item.transform.forward;
            }
            else
            {
                vector = p - item.transform.position;
                float magnitude = vector.magnitude;
                if (magnitude > item.radius || item.radius <= 0f)
                {
                    continue;
                }
                num2 = 1f - magnitude / item.radius;
                vector = ((magnitude > 0.0001f) ? (vector / magnitude) : Vector3.up);
            }
            float num3 = Vector3.Dot(p, item.transform.forward);
            float num4 = 1f + MathF.Cos(num * item.windPulseFrequency * 100f - num3 * 0.1f) * item.windPulseMagnitude * 0.5f + MathF.Cos(num * item.windPulseFrequency * 37.5f - num3 * 0.04f) * item.windPulseMagnitude * 0.5f;
            Vector3 vector2 = vector * (item.windMain * num4);
            if (item.windTurbulence > 0f)
            {
                Vector3 vector3 = p * 0.23f;
                vector2 += new Vector3(Mathf.PerlinNoise(vector3.x + num * 0.7f, vector3.z) - 0.5f, (Mathf.PerlinNoise(vector3.z + 31f, vector3.y + num * 0.6f) - 0.5f) * 0.4f, Mathf.PerlinNoise(vector3.z + 57f, vector3.x - num * 0.7f) - 0.5f) * (item.windTurbulence * 0.6f * MathF.Max(0.2f, item.windMain));
            }
            zero += vector2 * num2;
        }
        return zero;
    }
}

public enum TextureNpot
{
    None,
    ToNearest,
    ToLarger,
    ToSmaller
}

public enum TextureShape
{
    Texture2D,
    Cube,
    Texture2DArray,
    Texture3D
}

public enum SimulationMode2D
{
    FixedUpdate,
    Update,
    Script
}

public enum MaterialSearch
{
    LocalMaterialsFolder,
    RecursiveUp,
    ProjectWide
}

public static class ColorUtility
{
    private static readonly Dictionary<string, string> names = new Dictionary<string, string>
    {
        ["red"] = "#FF0000",
        ["cyan"] = "#00FFFF",
        ["blue"] = "#0000FF",
        ["darkblue"] = "#00008B",
        ["lightblue"] = "#ADD8E6",
        ["purple"] = "#800080",
        ["yellow"] = "#FFFF00",
        ["lime"] = "#00FF00",
        ["fuchsia"] = "#FF00FF",
        ["magenta"] = "#FF00FF",
        ["white"] = "#FFFFFF",
        ["silver"] = "#C0C0C0",
        ["grey"] = "#808080",
        ["gray"] = "#808080",
        ["black"] = "#000000",
        ["orange"] = "#FFA500",
        ["brown"] = "#A52A2A",
        ["maroon"] = "#800000",
        ["green"] = "#008000",
        ["olive"] = "#808000",
        ["navy"] = "#000080",
        ["teal"] = "#008080",
        ["aqua"] = "#00FFFF"
    };

    public static bool TryParseHtmlString(string htmlString, out Color color)
    {
        color = Color.white;
        if (string.IsNullOrEmpty(htmlString))
        {
            return false;
        }
        if (names.TryGetValue(htmlString.ToLowerInvariant(), out var value))
        {
            htmlString = value;
        }
        if (htmlString[0] != '#')
        {
            return false;
        }
        htmlString = htmlString.Substring(1);
        int length = htmlString.Length;
        if (length == 3 || length == 4)
        {
            htmlString = string.Concat(htmlString.Select((char x) => $"{x}{x}"));
        }
        length = htmlString.Length;
        if ((length != 6 && length != 8) || !uint.TryParse(htmlString, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var result))
        {
            return false;
        }
        if (htmlString.Length == 6)
        {
            result = (result << 8) | 0xFF;
        }
        color = new Color((float)(result >> 24) / 255f, (float)((result >> 16) & 0xFF) / 255f, (float)((result >> 8) & 0xFF) / 255f, (float)(result & 0xFF) / 255f);
        return true;
    }

    private static int B(float f)
    {
        return Mathf.Clamp(Mathf.RoundToInt(f * 255f), 0, 255);
    }

    public static string ToHtmlStringRGB(Color color)
    {
        return $"{B(color.r):X2}{B(color.g):X2}{B(color.b):X2}";
    }

    public static string ToHtmlStringRGBA(Color color)
    {
        return ToHtmlStringRGB(color) + $"{B(color.a):X2}";
    }
}

public enum WebCamKind
{
    WideAngle = 1,
    Telephoto,
    ColorAndDepth,
    UltraWideAngle
}

public sealed partial class GraphicsBuffer(GraphicsBuffer.Target t, int count, int stride) : ComputeBuffer(count, stride)
{
    [Flags]
    public enum Target
    {
        Vertex = 1,
        Index = 2,
        Structured = 0x10,
        Raw = 0x20, CopySource = 4, CopyDestination = 8, Append = 64, Counter = 128, IndirectArguments = 256, Constant = 512 }

    public Target target => t;
}

public enum PlaneBasis
{
    Original,
    CenterOfMass
}

public enum FogMode
{
    Linear = 1,
    Exponential,
    ExponentialSquared
}

public enum TextureCompression
{
    None,
    Normal,
    High
}

public sealed class OcclusionPortal : Behaviour
{
    internal static readonly List<OcclusionPortal> all = new List<OcclusionPortal>();

    [Show]
    public bool open { get; set; }

    [Show]
    public Vector3 center { get; set; }

    [Show]
    public Vector3 size { get; set; } = Vector3.one;

    internal Matrix4x4 Room => transform.localToWorldMatrix * Matrix4x4.TRS(center, Quaternion.identity, size);

    internal override void Enter()
    {
        all.Add(this);
    }

    internal override void Leave()
    {
        all.Remove(this);
    }
}

public enum ArticulationDriveAxis
{
    X,
    Y,
    Z
}

public sealed partial class ComputeShader : Asset
{
    private sealed class Kernel
    {
        public string name;

        public string code;

        public Vector3Int size;

        public int id;

        public int epoch;

        public string error;

        public Dictionary<string, int> at = new Dictionary<string, int>();

        /// What is bound where, for kernels in the language of Unity.
        public List<(string name, string kind)> own;
    }

    private readonly List<Kernel> kernels = new List<Kernel>();

    private readonly Dictionary<string, object> values = new Dictionary<string, object>();

    private readonly Dictionary<(int, string), object> bound = new Dictionary<(int, string), object>();

    private readonly List<(string name, string kind)> slots = new List<(string, string)>();

    private string text = "";

    private static readonly (string from, string to)[] words = new (string, string)[5]
    {
        ("float", "vec"),
        ("half", "vec"),
        ("int", "ivec"),
        ("uint", "uvec"),
        ("bool", "bvec")
    };

    private const string Help = "float s3mod(float a, float b) { return a - b * trunc(a / b); } vec2 s3mod(vec2 a, vec2 b) { return a - b * trunc(a / b); } vec3 s3mod(vec3 a, vec3 b) { return a - b * trunc(a / b); } float s3sat(float v) { return clamp(v, 0.0, 1.0); } vec2 s3sat(vec2 v) { return clamp(v, 0.0, 1.0); } vec3 s3sat(vec3 v) { return clamp(v, 0.0, 1.0); } vec4 s3sat(vec4 v) { return clamp(v, 0.0, 1.0); } vec4 s3v4(float v) { return vec4(v, 0.0, 0.0, 1.0); } vec4 s3v4(vec2 v) { return vec4(v, 0.0, 1.0); } vec4 s3v4(vec3 v) { return vec4(v, 1.0); } vec4 s3v4(vec4 v) { return v; }\n";

    public string Problem { get; private set; }

    public string source
    {
        get
        {
            return text;
        }
        set
        {
            text = value;
            Read();
        }
    }

    public static ComputeShader Parse(string t, string name = "Compute")
    {
        return new ComputeShader
        {
            name = name,
            source = t
        };
    }

    private static string Port(string s)
    {
        (string, string)[] array = words;
        for (int i = 0; i < array.Length; i++)
        {
            (string, string) tuple = array[i];
            string item = tuple.Item1;
            string item2 = tuple.Item2;
            s = Regex.Replace(s, "\\b" + item + "([234])\\b", item2 + "$1");
        }
        s = Regex.Replace(s, "\\b(?:float|half)([234])x\\1\\b", "mat$1");
        s = Regex.Replace(s, "\\bhalf\\b|\\bfixed\\b", "float");
        (string, string)[] array2 = new (string, string)[17]
        {
            ("lerp", "mix"),
            ("frac", "fract"),
            ("ddx", "dFdx"),
            ("ddy", "dFdy"),
            ("rsqrt", "inversesqrt"),
            ("fmod", "s3mod"),
            ("saturate", "s3sat"),
            ("mad", "fma"),
            ("atan2", "atan"),
            ("asuint", "floatBitsToUint"),
            ("asfloat", "uintBitsToFloat"),
            ("asint", "floatBitsToInt"),
            ("InterlockedAdd", "atomicAdd"),
            ("InterlockedMax", "atomicMax"),
            ("InterlockedMin", "atomicMin"),
            ("GroupMemoryBarrierWithGroupSync", "barrier"),
            ("countbits", "bitCount")
        };
        for (int i = 0; i < array2.Length; i++)
        {
            (string, string) tuple2 = array2[i];
            string item3 = tuple2.Item1;
            string item4 = tuple2.Item2;
            s = Regex.Replace(s, "\\b" + item3 + "\\b", item4);
        }
        s = Mul(s);
        s = Regex.Replace(s, "(?<![\\w.])(\\d+\\.\\d*|\\.\\d+|\\d+)[fh]\\b", (Match m) => (!m.Groups[1].Value.Contains('.')) ? (m.Groups[1].Value + ".0") : m.Groups[1].Value);
        return Regex.Replace(s, "\\bgroupshared\\b", "shared");
    }

    private static string Mul(string s)
    {
        for (int i = 0; i < 200; i++)
        {
            Match match = Regex.Match(s, "\\bmul\\s*\\(");
            if (!match.Success)
            {
                return s;
            }
            int num = 0;
            int j = match.Index + match.Length;
            int num2 = -1;
            for (; j < s.Length; j++)
            {
                if (s[j] == '(')
                {
                    num++;
                }
                else if (s[j] == ')')
                {
                    if (num-- == 0)
                    {
                        break;
                    }
                }
                else if (s[j] == ',' && num == 0 && num2 < 0)
                {
                    num2 = j;
                }
            }
            if (num2 < 0 || j >= s.Length)
            {
                return s;
            }
            string[] array = new string[7]
            {
                s.Substring(0, match.Index),
                "((",
                null,
                null,
                null,
                null,
                null
            };
            string text = s;
            int num3 = match.Index + match.Length;
            array[2] = text.Substring(num3, num2 - num3);
            array[3] = ") * (";
            string text2 = s;
            num3 = num2 + 1;
            array[4] = text2.Substring(num3, j - num3);
            array[5] = "))";
            array[6] = s.Substring(j + 1);
            s = string.Concat(array);
        }
        return s;
    }

    private static (string body, int end) Block(string s, int at)
    {
        int num = 0;
        int i = s.IndexOf('{', at);
        int num2 = i;
        if (i < 0)
        {
            throw new FormatException("A kernel has no body");
        }
        for (; i < s.Length; i++)
        {
            if (s[i] == '{')
            {
                num++;
            }
            else if (s[i] == '}' && --num == 0)
            {
                int num3 = num2 + 1;
                return (body: s.Substring(num3, i - num3), end: i + 1);
            }
        }
        throw new FormatException("A bracket is not closed");
    }

    private void Read()
    {
        kernels.Clear();
        slots.Clear();
        Problem = null; string first = null;
        try { foreach (var k in Lab.LabCompute.Read(this.text, name, Lab.LabShader.include)) kernels.Add(new Kernel { name = k.Name, size = new(k.Size.x, k.Size.y, k.Size.z), code = k.Code, own = k.Slots }); if (kernels.Count > 0) return; }
        catch (Exception e) when (e is Lab.LabError or FormatException or InvalidOperationException or ArgumentException or IndexOutOfRangeException) { first = e.ToString().Split('\n')[0]; kernels.Clear(); }
        try
        {
            string input = Regex.Replace(Regex.Replace(this.text, "/\\*.*?\\*/", "", RegexOptions.Singleline), "//[^\\n]*", "");
            List<string> names = (from m in Regex.Matches(input, "#pragma\\s+kernel\\s+(\\w+)")
                select m.Groups[1].Value).ToList();
            input = Regex.Replace(input, "#pragma[^\\n]*", "");
            input = Regex.Replace(input, "#include[^\\n]*", "");
            input = Regex.Replace(input, "cbuffer\\s+\\w+[^{]*\\{(.*?)\\}\\s*;?", "$1", RegexOptions.Singleline);
            input = Regex.Replace(input, "CBUFFER_START\\s*\\([^)]*\\)|CBUFFER_END", "");
            input = Port(input);
            new StringBuilder();
            int slot = 0;
            input = Regex.Replace(input, "\\b(globallycoherent\\s+)?(RW|Append|Consume)?(StructuredBuffer|ByteAddressBuffer)\\s*(?:<\\s*(\\w+)\\s*>)?\\s*(\\w+)\\s*(?::\\s*register\\s*\\([^)]*\\))?\\s*;", (Match m) =>
            {
                slots.Add((m.Groups[5].Value, "buffer"));
                return $"layout(std430, binding = {slot++}) {((m.Groups[2].Value == "") ? "readonly " : "")}buffer s3B{m.Groups[5].Value} {{ {((m.Groups[4].Value == "") ? "uint" : m.Groups[4].Value)} {m.Groups[5].Value}[]; }};";
            });
            int image = 0;
            HashSet<string> images = new HashSet<string>();
            input = Regex.Replace(input, "\\bRWTexture2D\\s*<\\s*(\\w+)\\s*>\\s*(\\w+)\\s*;", (Match m) =>
            {
                slots.Add((m.Groups[2].Value, "image"));
                images.Add(m.Groups[2].Value);
                return $"layout(S3FMT_{m.Groups[2].Value}, binding = {image++}) uniform writeonly highp image2D {m.Groups[2].Value};";
            });
            input = Regex.Replace(input, "\\bTexture2D\\s*(?:<\\s*\\w+\\s*>)?\\s*(\\w+)\\s*;", (Match m) =>
            {
                slots.Add((m.Groups[1].Value, "texture"));
                return "uniform highp sampler2D " + m.Groups[1].Value + ";";
            });
            input = Regex.Replace(input, "\\bSamplerState\\s+\\w+\\s*;", "");
            input = Regex.Replace(input, "\\b(\\w+)\\.SampleLevel\\s*\\(\\s*\\w+\\s*,", "textureLod($1,");
            input = Regex.Replace(input, "\\b(\\w+)\\.Load\\s*\\(([^;]*?)\\)\\s*(?=[;.,)*+/-])", "texelFetch($1, ivec2(($2).xy), 0)");
            foreach (var item3 in slots.Where(((string name, string kind) x) => x.kind == "texture"))
            {
                input = Regex.Replace(input, "\\b" + item3.name + "\\s*\\[([^\\]]+)\\]", "texelFetch(" + item3.name + ", ivec2($1), 0)");
            }
            foreach (string item4 in images)
            {
                input = Regex.Replace(input, "\\b" + item4 + "\\s*\\[([^\\]]+)\\]\\s*=\\s*([^;]+);", "imageStore(" + item4 + ", ivec2($1), s3v4($2));");
            }
            List<(string, Vector3Int, string, string)> list = new List<(string, Vector3Int, string, string)>();
            while (true)
            {
                Match match = Regex.Match(input, "\\[\\s*numthreads\\s*\\(\\s*(\\w+)\\s*,\\s*(\\w+)\\s*,\\s*(\\w+)\\s*\\)\\s*\\]\\s*void\\s+(\\w+)\\s*\\(([^)]*(?:\\([^)]*\\)[^)]*)*)\\)");
                if (match == null || !match.Success)
                {
                    break;
                }
                var (item, startIndex) = Block(input, match.Index + match.Length);
                list.Add((match.Groups[4].Value, new Vector3Int(N(match.Groups[1].Value), N(match.Groups[2].Value), N(match.Groups[3].Value)), match.Groups[5].Value, item));
                input = input.Substring(0, match.Index) + input.Substring(startIndex);
            }
            int num = 0;
            StringBuilder stringBuilder = new StringBuilder();
            string text = input;
            foreach (char c in text)
            {
                stringBuilder.Append(c);
                switch (c)
                {
                case '{':
                    num++;
                    break;
                case '}':
                    num--;
                    if (num == 0)
                    {
                        stringBuilder.Append(' ');
                    }
                    break;
                case ';':
                    if (num == 0)
                    {
                        stringBuilder.Append('\n');
                    }
                    break;
                }
            }
            input = stringBuilder.ToString();
            int num3 = 0;
            StringBuilder stringBuilder2 = new StringBuilder();
            string[] array = input.Split('\n');
            for (int num2 = 0; num2 < array.Length; num2++)
            {
                string input2 = array[num2];
                if (num3 == 0)
                {
                    Match match2 = Regex.Match(input2, "^\\s*(?:uniform\\s+)?((?:float|int|uint|bool|[iub]?vec[234]|mat[234])\\s+\\w+(?:\\s*\\[\\w+\\])?(?:\\s*,\\s*\\w+)*\\s*;)\\s*$");
                    if (match2 != null && match2.Success)
                    {
                        input2 = "uniform " + match2.Groups[1].Value;
                    }
                }
                input2 = Regex.Replace(input2, "^\\s*static\\s+const\\b", "const");
                num3 += input2.Count((char c2) => c2 == '{') - input2.Count((char c2) => c2 == '}');
                stringBuilder2.Append(input2).Append('\n');
            }
            foreach (var (item2, size, input3, text2) in list)
            {
                if (names.Count > 0 && !names.Contains(item2))
                {
                    continue;
                }
                StringBuilder stringBuilder3 = new StringBuilder();
                foreach (Match item5 in Regex.Matches(input3, "(\\w+)\\s+(\\w+)\\s*:\\s*(\\w+)"))
                {
                    string text3 = item5.Groups[3].Value.ToUpperInvariant();
                    string text4 = text3 switch
                    {
                        "SV_DISPATCHTHREADID" => "gl_GlobalInvocationID", 
                        "SV_GROUPTHREADID" => "gl_LocalInvocationID", 
                        "SV_GROUPID" => "gl_WorkGroupID", 
                        "SV_GROUPINDEX" => "gl_LocalInvocationIndex", 
                        _ => throw new FormatException("'" + text3 + "' is not known"), 
                    };
                    string value = item5.Groups[1].Value;
                    StringBuilder stringBuilder4 = stringBuilder3;
                    StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(8, 5, stringBuilder4);
                    handler.AppendFormatted(value);
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(item5.Groups[2].Value);
                    handler.AppendLiteral(" = ");
                    handler.AppendFormatted(value);
                    handler.AppendLiteral("(");
                    handler.AppendFormatted(text4);
                    string value2;
                    if (value.EndsWith("vec2"))
                    {
                        value2 = ".xy";
                    }
                    else
                    {
                        value2 = (((value == "uint" || value == "int") && !text4.EndsWith("Index")) ? ".x" : "");
                    }
                    handler.AppendFormatted(value2);
                    handler.AppendLiteral("); ");
                    stringBuilder4.Append(ref handler);
                }
                kernels.Add(new Kernel
                {
                    name = item2,
                    size = size,
                    code = $"layout(local_size_x = {size.x}, local_size_y = {size.y}, local_size_z = {size.z}) in;\n" + stringBuilder2?.ToString() + "\nvoid main() { " + stringBuilder3?.ToString() + text2 + "\n}\n"
                });
            }
            if (names.Count > 0)
            {
                kernels.Sort((Kernel a, Kernel b) => names.IndexOf(a.name).CompareTo(names.IndexOf(b.name)));
            }
            if (kernels.Count == 0)
            {
                throw new FormatException("There is no kernel. It looks like: #pragma kernel Main, then [numthreads(8,8,1)] void Main(uint3 id : SV_DispatchThreadID) { }");
            }
        }
        catch (FormatException ex)
        {
            Problem = first ?? ex.Message;
        }
        int N(string q)
        {
            if (!int.TryParse(q, out var result))
            {
                Match match4 = Regex.Match(this.text, "#define\\s+" + q + "\\s+(\\d+)");
                if (match4 == null || !match4.Success)
                {
                    throw new FormatException("numthreads: '" + q + "' is not a number");
                }
                return int.Parse(match4.Groups[1].Value);
            }
            return result;
        }
    }

    public int FindKernel(string n)
    {
        int num = kernels.FindIndex((Kernel k) => k.name == n);
        if (num < 0)
        {
            throw new ArgumentException("Kernel '" + n + "' was not found in " + name);
        }
        return num;
    }

    public bool HasKernel(string n)
    {
        return kernels.Exists((Kernel k) => k.name == n);
    }

    public void GetKernelThreadGroupSizes(int kernelIndex, out uint x, out uint y, out uint z)
    {
        Vector3Int size = kernels[kernelIndex].size;
        x = (uint)size.x;
        y = (uint)size.y;
        z = (uint)size.z;
    }

    public bool IsSupported(int kernelIndex)
    {
        if (GL.CanCompute)
        {
            return Build(kernels[kernelIndex]);
        }
        return false;
    }

    public void SetFloat(string name, float val)
    {
        values[name] = val;
    }

    public void SetInt(string name, int val)
    {
        values[name] = val;
    }

    public void SetBool(string name, bool val)
    {
        values[name] = (val ? 1 : 0);
    }

    public void SetVector(string name, Vector4 val)
    {
        values[name] = val;
    }

    public void SetFloats(string name, params float[] v)
    {
        values[name] = v.Length > 4 ? v.ToArray() : new Vector4(v.ElementAtOrDefault(0), v.ElementAtOrDefault(1), v.ElementAtOrDefault(2), v.ElementAtOrDefault(3));
    }

    public void SetInts(string name, params int[] v)
    {
        values[name] = v;
    }

    public void SetMatrix(string name, Matrix4x4 val)
    {
        values[name] = val;
    }

    public void SetFloat(int nameID, float val)
    {
        SetFloat(Shader.NameOf(nameID), val);
    }

    public void SetInt(int nameID, int val)
    {
        SetInt(Shader.NameOf(nameID), val);
    }

    public void SetVector(int nameID, Vector4 val)
    {
        SetVector(Shader.NameOf(nameID), val);
    }

    public void SetTexture(int kernelIndex, string name, Texture texture)
    {
        bound[(kernelIndex, name)] = texture;
    }

    public void SetTexture(int kernelIndex, int nameID, Texture texture)
    {
        SetTexture(kernelIndex, Shader.NameOf(nameID), texture);
    }

    public void SetBuffer(int kernelIndex, string name, ComputeBuffer buffer)
    {
        bound[(kernelIndex, name)] = buffer;
    }

    public void SetBuffer(int kernelIndex, int nameID, ComputeBuffer buffer)
    {
        SetBuffer(kernelIndex, Shader.NameOf(nameID), buffer);
    }

    private bool Build(Kernel k)
    {
        if (k.epoch == GL.epoch)
        {
            return k.id != 0;
        }
        k.epoch = GL.epoch;
        k.id = 0;
        k.at.Clear();
        try
        {
            string text = k.code;
            foreach (var slot in k.own ?? slots)
            {
                var (n, _) = slot;
                if (slot.kind == "image")
                {
                    text = text.Replace("S3FMT_" + n, (bound.FirstOrDefault((KeyValuePair<(int, string), object> b) => b.Key.Item2 == n).Value is RenderTexture { Deep: not false }) ? "rgba16f" : "rgba8");
                }
            }
            k.id = GL.ComputeProgram((GL.es ? "#version 310 es\n#extension GL_EXT_shader_implicit_conversions : enable\nprecision highp float; precision highp int; precision highp image2D;\n" : "#version 430 core\n") + "float s3mod(float a, float b) { return a - b * trunc(a / b); } vec2 s3mod(vec2 a, vec2 b) { return a - b * trunc(a / b); } vec3 s3mod(vec3 a, vec3 b) { return a - b * trunc(a / b); } float s3sat(float v) { return clamp(v, 0.0, 1.0); } vec2 s3sat(vec2 v) { return clamp(v, 0.0, 1.0); } vec3 s3sat(vec3 v) { return clamp(v, 0.0, 1.0); } vec4 s3sat(vec4 v) { return clamp(v, 0.0, 1.0); } vec4 s3v4(float v) { return vec4(v, 0.0, 0.0, 1.0); } vec4 s3v4(vec2 v) { return vec4(v, 0.0, 1.0); } vec4 s3v4(vec3 v) { return vec4(v, 1.0); } vec4 s3v4(vec4 v) { return v; }\n" + text, name + "." + k.name);
        }
        catch (Exception ex)
        {
            Problem = (k.error = ex.Message);
            Debug.LogError(ex.Message);
        }
        return k.id != 0;
    }

    public void Dispatch(int kernelIndex, int threadGroupsX, int threadGroupsY, int threadGroupsZ)
    {
        if (Problem != null && kernels.Count == 0)
        {
            Debug.LogError(name + ": " + Problem);
            return;
        }
        if (!GL.CanCompute)
        {
            Debug.LogError("This device has no compute shaders. They need OpenGL ES 3.1.");
            return;
        }
        Kernel k = kernels[kernelIndex];
        if (!Build(k))
        {
            return;
        }
        var places = k.own ?? slots;
        foreach (var slot in places)
        {
            var (item, _) = slot;
            if (slot.kind == "buffer" && bound.GetValueOrDefault((kernelIndex, item)) is ComputeBuffer computeBuffer)
            {
                computeBuffer.Handle();
            }
        }
        GL.Use(k.id);
        foreach (var (n, obj2) in values)
        {
            if (!(obj2 is float v))
            {
                if (!(obj2 is int v2))
                {
                    if (!(obj2 is Vector4 v3))
                    {
                        if (!(obj2 is Matrix4x4 m))
                        {
                            if (obj2 is float[] row) { int at = U(n); if (k.code.Contains($"uniform mat4 {Lab.Hlsl.Under(n)}[")) GL.Set(at, MemoryMarshal.Cast<float, Matrix4x4>(row)); else if (Regex.Match(k.code, $@"uniform float {Lab.Hlsl.Under(n)}\[(\d+)\]") is { Success: true } mt) { int len = int.Parse(mt.Groups[1].Value); GL.SetMany(at, len > 1 && row.Length > (len - 1) * 4 ? Enumerable.Range(0, len).Select(i => row[i * 4]).ToArray() : row.Length > len ? row[..len] : row, 1); /* four to a place, as the memory of a graphics chip has it, or close together */ } else GL.SetMany(at, row, 4); }
                            else if (obj2 is int[] array)
                            {
                                if (array.Length == 2)
                                {
                                    GL.SetI(U(n), array[0], array[1]);
                                }
                                else
                                {
                                    GL.SetI(U(n), array[0], array.ElementAtOrDefault(1), array.ElementAtOrDefault(2), array.ElementAtOrDefault(3));
                                }
                            }
                        }
                        else
                        {
                            GL.Set(U(n), in m);
                        }
                    }
                    else
                    {
                        if (k.own != null && k.code.Contains($"uniform float {Lab.Hlsl.Under(n)}[")) { int len = int.Parse(Regex.Match(k.code, $@"uniform float {Lab.Hlsl.Under(n)}\[(\d+)\]").Groups[1].Value); GL.SetMany(U(n), new[] { v3.x, v3.y, v3.z, v3.w }[..Math.Min(4, len)], 1); } else if (k.own != null) GL.Set(U(n), k.code.Contains($"uniform float {Lab.Hlsl.Under(n)};") ? new Vector4(v3.x, 0, 0, 0) : v3, k.code.Contains($"uniform float {Lab.Hlsl.Under(n)};")); else GL.SetSized(k.id, U(n), n, v3);
                    }
                }
                else
                {
                    GL.Set(U(n), v2);
                }
            }
            else
            {
                GL.Set(U(n), v);
            }
        }
        int num = 0;
        int num2 = 0;
        int unit = 0;
        foreach (var slot2 in places)
        {
            string item2 = slot2.name;
            string item3 = slot2.kind;
            object valueOrDefault = bound.GetValueOrDefault((kernelIndex, item2));
            if (item3 == "buffer")
            {
                GL.BindStore(num++, (valueOrDefault as ComputeBuffer)?.Handle() ?? 0);
            }
            else if (item3 == "counter")
            {
                GL.BindStore(num++, (valueOrDefault as ComputeBuffer)?.Counter() ?? 0);
            }
            else if (item3 == "image")
            {
                if (valueOrDefault is RenderTexture renderTexture)
                {
                    renderTexture.enableRandomWrite = true;
                    GL.BindImage(num2, renderTexture.Handle(), renderTexture.Deep);
                    GL.Use(k.id);
                }
                num2++;
            }
            else
            {
                RenderPipeline.Texture(unit, valueOrDefault as Texture, Texture2D.blackTexture);
                GL.Set(U(item2), unit++);
            }
        }
        GL.Dispatch(threadGroupsX, threadGroupsY, threadGroupsZ);
        GL.Use(0);
        int U(string text2)
        {
            if (!k.at.TryGetValue(text2, out var value))
            {
                return k.at[text2] = GL.Uniform(k.id, k.own != null ? Lab.Hlsl.Under(text2) : text2);
            }
            return value;
        }
    }
}

public sealed class Ragdoll
{
    public Transform pelvis;

    public Transform leftHips;

    public Transform leftKnee;

    public Transform leftFoot;

    public Transform rightHips;

    public Transform rightKnee;

    public Transform rightFoot;

    public Transform leftArm;

    public Transform leftElbow;

    public Transform rightArm;

    public Transform rightElbow;

    public Transform middleSpine;

    public Transform head;

    public float totalMass = 20f;

    public string Problem
    {
        get
        {
            (string, Transform)[] array = Bones().ToArray();
            (string, Transform)[] array2 = array;
            for (int i = 0; i < array2.Length; i++)
            {
                (string, Transform) tuple = array2[i];
                var (text, _) = tuple;
                if (tuple.Item2 == null)
                {
                    return text + " is not chosen";
                }
            }
            for (int j = 0; j < array.Length; j++)
            {
                for (int k = j + 1; k < array.Length; k++)
                {
                    if (array[j].Item2 == array[k].Item2)
                    {
                        return array[j].Item1 + " and " + array[k].Item1 + " are the same bone";
                    }
                }
            }
            (Transform, Transform)[] array3 = new (Transform, Transform)[10]
            {
                (leftHips, leftKnee),
                (leftKnee, leftFoot),
                (rightHips, rightKnee),
                (rightKnee, rightFoot),
                (leftArm, leftElbow),
                (rightArm, rightElbow),
                (pelvis, leftHips),
                (pelvis, rightHips),
                (pelvis, middleSpine),
                (middleSpine, head)
            };
            for (int i = 0; i < array3.Length; i++)
            {
                var (transform, transform2) = array3[i];
                if (!transform2.IsChildOf(transform))
                {
                    return transform2.name + " has to be under " + transform.name;
                }
            }
            return null;
        }
    }

    public static Ragdoll From(Animator a)
    {
        Ragdoll ragdoll = new Ragdoll();
        if (a == null || !a.isHuman)
        {
            return ragdoll;
        }
        ragdoll.pelvis = B(HumanBodyBones.Hips);
        ragdoll.leftHips = B(HumanBodyBones.LeftUpperLeg);
        ragdoll.rightHips = B(HumanBodyBones.RightUpperLeg);
        ragdoll.leftKnee = B(HumanBodyBones.LeftLowerLeg);
        ragdoll.rightKnee = B(HumanBodyBones.RightLowerLeg);
        ragdoll.leftFoot = B(HumanBodyBones.LeftFoot);
        ragdoll.rightFoot = B(HumanBodyBones.RightFoot);
        ragdoll.leftArm = B(HumanBodyBones.LeftUpperArm);
        ragdoll.rightArm = B(HumanBodyBones.RightUpperArm);
        ragdoll.leftElbow = B(HumanBodyBones.LeftLowerArm);
        ragdoll.rightElbow = B(HumanBodyBones.RightLowerArm);
        ragdoll.middleSpine = B(HumanBodyBones.Chest) ?? B(HumanBodyBones.Spine);
        ragdoll.head = B(HumanBodyBones.Head);
        return ragdoll;
        Transform B(HumanBodyBones b)
        {
            return a.GetBoneTransform(b);
        }
    }

    public IEnumerable<(string name, Transform t)> Bones()
    {
        yield return (name: "Pelvis", t: pelvis);
        yield return (name: "Left Hips", t: leftHips);
        yield return (name: "Left Knee", t: leftKnee);
        yield return (name: "Left Foot", t: leftFoot);
        yield return (name: "Right Hips", t: rightHips);
        yield return (name: "Right Knee", t: rightKnee);
        yield return (name: "Right Foot", t: rightFoot);
        yield return (name: "Left Arm", t: leftArm);
        yield return (name: "Left Elbow", t: leftElbow);
        yield return (name: "Right Arm", t: rightArm);
        yield return (name: "Right Elbow", t: rightElbow);
        yield return (name: "Middle Spine", t: middleSpine);
        yield return (name: "Head", t: head);
    }

    private static Vector3 Main(Vector3 v)
    {
        int i = ((!(MathF.Abs(v.x) >= MathF.Abs(v.y)) || !(MathF.Abs(v.x) >= MathF.Abs(v.z))) ? ((MathF.Abs(v.y) >= MathF.Abs(v.z)) ? 1 : 2) : 0);
        Vector3 zero = Vector3.zero;
        zero[i] = ((!(v[i] < 0f)) ? 1 : (-1));
        return zero;
    }

    private static float Len(Transform t, Vector3 axis)
    {
        Vector3 lossyScale = t.lossyScale;
        float num = MathF.Abs(Vector3.Dot(Main(axis), lossyScale));
        if (!(num > 1E-06f))
        {
            return 1f;
        }
        return num;
    }

    public void Build()
    {
        string problem = Problem;
        if (problem != null)
        {
            throw new InvalidOperationException(problem);
        }
        foreach (var item8 in Bones())
        {
            Transform item = item8.t;
            if (!(item == leftFoot) && !(item == rightFoot))
            {
                Joint[] components = item.GetComponents<Joint>();
                for (int i = 0; i < components.Length; i++)
                {
                    Object.DestroyImmediate(components[i]);
                }
                Rigidbody[] components2 = item.GetComponents<Rigidbody>();
                for (int i = 0; i < components2.Length; i++)
                {
                    Object.DestroyImmediate(components2[i]);
                }
                Collider[] components3 = item.GetComponents<Collider>();
                for (int i = 0; i < components3.Length; i++)
                {
                    Object.DestroyImmediate(components3[i]);
                }
            }
        }
        Vector3 up = (head.position - pelvis.position).normalized;
        Vector3 right = (rightHips.position - leftHips.position).normalized;
        right = (right - up * Vector3.Dot(right, up)).normalized;
        Vector3 ahead = Vector3.Cross(right, up);
        List<(Rigidbody b, float part)> made = new List<(Rigidbody, float)>();
        float num = Vector3.Distance(leftArm.position, rightArm.position);
        float num2 = Vector3.Distance(leftHips.position, rightHips.position);
        Vector3 vector = (leftHips.position + rightHips.position) / 2f;
        Vector3 vector2 = (leftArm.position + rightArm.position) / 2f;
        Body(pelvis, 2.5f);
        Trunk(pelvis, vector - up * num2 * 0.15f, middleSpine.position, Mathf.Max(num2 * 1.5f, num * 0.7f));
        Body(middleSpine, 2.5f);
        Trunk(middleSpine, middleSpine.position, vector2 + up * num * 0.08f, num * 0.8f);
        Tie(middleSpine, pelvis, right, ahead, -20f, 20f, 10f);
        Body(head, 1f);
        SphereCollider sphereCollider = head.gameObject.AddComponent<SphereCollider>();
        float num3 = num / 4f;
        Vector3 lossyScale = head.lossyScale;
        sphereCollider.radius = num3 / Mathf.Max(1E-06f, Mathf.Max(MathF.Abs(lossyScale.x), MathF.Abs(lossyScale.y), MathF.Abs(lossyScale.z)));
        sphereCollider.center = head.InverseTransformPoint(head.position + up * num3);
        Tie(head, middleSpine, right, ahead, -40f, 25f, 25f);
        (Transform, Transform, Transform)[] array = new (Transform, Transform, Transform)[2]
        {
            (leftHips, leftKnee, leftFoot),
            (rightHips, rightKnee, rightFoot)
        };
        for (int i = 0; i < array.Length; i++)
        {
            var (transform, transform2, transform3) = array[i];
            Body(transform, 1.5f);
            Limb(transform, transform2.position, 0.3f);
            Tie(transform, pelvis, right, ahead, -20f, 70f, 30f);
            Body(transform2, 1.5f);
            Limb(transform2, transform3.position, 0.25f);
            Tie(transform2, transform, right, ahead, -80f, 0f, 0f);
        }
        (Transform, Transform, float)[] array2 = new (Transform, Transform, float)[2]
        {
            (leftArm, leftElbow, 1f),
            (rightArm, rightElbow, -1f)
        };
        for (int i = 0; i < array2.Length; i++)
        {
            (Transform, Transform, float) tuple2 = array2[i];
            Transform item2 = tuple2.Item1;
            Transform item3 = tuple2.Item2;
            float item4 = tuple2.Item3;
            Vector3 end = ((item3.childCount > 0) ? item3.GetChild(0).position : (item3.position + (item3.position - item2.position) * 0.9f));
            Body(item2, 1f);
            Limb(item2, item3.position, 0.25f);
            Tie(item2, middleSpine, up * item4, ahead, -70f, 10f, 50f);
            Body(item3, 1f);
            Limb(item3, end, 0.2f);
            Tie(item3, item2, ahead * item4, up, -90f, 0f, 0f);
        }
        float num4 = made.Sum(((Rigidbody b, float part) x) => x.part);
        foreach (var item9 in made)
        {
            Rigidbody item5 = item9.b;
            float item6 = item9.part;
            item5.mass = Mathf.Max(0.01f, totalMass * item6 / num4);
        }
        void Body(Transform t, float part)
        {
            Rigidbody item7 = t.gameObject.AddComponent<Rigidbody>();
            made.Add((item7, part));
        }
        static void Limb(Transform t, Vector3 p, float thin)
        {
            Vector3 v = t.InverseTransformPoint(p);
            Vector3 vector3 = Main(v);
            int num5 = ((vector3.x == 0f) ? ((vector3.y != 0f) ? 1 : 2) : 0);
            float num6 = MathF.Abs(v[num5]);
            CapsuleCollider capsuleCollider = t.gameObject.AddComponent<CapsuleCollider>();
            capsuleCollider.direction = num5;
            Vector3 zero = Vector3.zero;
            zero[num5] = v[num5] / 2f;
            capsuleCollider.center = zero;
            capsuleCollider.height = num6;
            Vector3 lossyScale2 = t.lossyScale;
            float num7 = MathF.Abs(lossyScale2[num5]);
            float b = Mathf.Max(MathF.Abs(lossyScale2[(num5 + 1) % 3]), MathF.Abs(lossyScale2[(num5 + 2) % 3]));
            capsuleCollider.radius = num6 * thin * num7 / Mathf.Max(1E-06f, b);
        }
        static void Tie(Transform t, Transform to, Vector3 axis, Vector3 swing, float lo, float hi, float sw)
        {
            CharacterJoint characterJoint = t.gameObject.AddComponent<CharacterJoint>();
            characterJoint.connectedBody = to.GetComponent<Rigidbody>();
            characterJoint.anchor = Vector3.zero;
            characterJoint.axis = Main(t.InverseTransformDirection(axis));
            characterJoint.swingAxis = Main(t.InverseTransformDirection(swing));
            characterJoint.enablePreprocessing = false;
            characterJoint.lowTwistLimit = new SoftJointLimit
            {
                limit = lo
            };
            characterJoint.highTwistLimit = new SoftJointLimit
            {
                limit = hi
            };
            characterJoint.swing1Limit = new SoftJointLimit
            {
                limit = sw
            };
            characterJoint.swing2Limit = new SoftJointLimit
            {
                limit = 0f
            };
        }
        void Trunk(Transform t, Vector3 from, Vector3 to, float w)
        {
            BoxCollider boxCollider = t.gameObject.AddComponent<BoxCollider>();
            boxCollider.center = t.InverseTransformPoint((from + to) / 2f);
            Vector3 d = t.InverseTransformDirection(up);
            Vector3 d2 = t.InverseTransformDirection(right);
            Vector3 d3 = t.InverseTransformDirection(ahead);
            Vector3 o = Vector3.zero;
            Put(d3, w * 0.55f);
            Put(d2, w);
            Put(d, MathF.Abs(Vector3.Dot(to - from, up)));
            boxCollider.size = o;
            void Put(Vector3 v, float size)
            {
                Vector3 vector3 = Main(v);
                for (int j = 0; j < 3; j++)
                {
                    if (vector3[j] != 0f)
                    {
                        o[j] = size / Mathf.Max(1E-06f, MathF.Abs(t.lossyScale[j]));
                    }
                }
            }
        }
    }
}



public enum ArticulationDofLock
{
    LockedMotion,
    LimitedMotion,
    FreeMotion
}

public enum ArticulationDriveType
{
    Force,
    Acceleration,
    Target,
    Velocity
}

internal static partial class GuiPaint
{
    private sealed class Clip
    {
        public Vector2 at;

        public Rect see;

        public Transform t;
    }

    private static readonly Stack<Clip> clips = new Stack<Clip>();

    private static GameObject root;

    private static Canvas cv;

    private static readonly List<Image> boxes = new List<Image>();

    private static readonly List<RawImage> pics = new List<RawImage>();

    private static readonly List<Text> texts = new List<Text>();

    private static readonly List<RectMask2D> masks = new List<RectMask2D>();

    private static int nb;

    private static int np;

    private static int nt;

    private static int nm;

    private static Text ruler;

    private static readonly Dictionary<Transform, int> order = new Dictionary<Transform, int>(ReferenceEqualityComparer.Instance);

    private static readonly Dictionary<(Texture2D, int, int, int, int), Sprite> cut = new Dictionary<(Texture2D, int, int, int, int), Sprite>();

    internal static Vector2 raw;

    private static bool wasDown;

    private static float lastClick;

    private static int clicks;

    private static Vector2 last;

    private static readonly KeyCode[] keys;

    internal static bool Any => root != null;

    internal static bool Painting => Event.current.type == EventType.Repaint;

    private static Color Fade
    {
        get
        {
            if (!GUI.enabled)
            {
                return new Color(1f, 1f, 1f, 0.5f);
            }
            return Color.white;
        }
    }

    private static void Make()
    {
        if (!(root != null))
        {
            Drop();
            root = new GameObject("OnGUI")
            {
                layer = 5
            };
            root.hideFlags = HideFlags.HideAndDontSave;
            Object.DontDestroyOnLoad(root);
            cv = root.AddComponent<Canvas>();
            cv.sortingOrder = 32000;
        }
    }

    internal static void Drop()
    {
        if (root != null)
        {
            Object.DestroyImmediate(root);
        }
        root = null;
        ruler = null;
        boxes.Clear();
        pics.Clear();
        texts.Clear();
        masks.Clear();
    }

    internal static void Open()
    {
        Make();
        nb = (np = (nt = (nm = 0)));
        order.Clear();
        Reset();
    }

    internal static void Reset()
    {
        clips.Clear();
        clips.Push(new Clip
        {
            see = new Rect(0f, 0f, Screen.width, Screen.height),
            t = root?.transform
        });
        GUI.Fresh();
    }

    internal static void Close()
    {
        for (int i = nb; i < boxes.Count; i++)
        {
            boxes[i].gameObject.SetActive(value: false);
        }
        for (int j = np; j < pics.Count; j++)
        {
            pics[j].gameObject.SetActive(value: false);
        }
        for (int k = nt; k < texts.Count; k++)
        {
            texts[k].gameObject.SetActive(value: false);
        }
        for (int l = nm; l < masks.Count; l++)
        {
            masks[l].gameObject.SetActive(value: false);
        }
    }

    private static T Next<T>(List<T> l, ref int n) where T : Component
    {
        T val;
        if (n < l.Count)
        {
            val = l[n];
        }
        else
        {
            GameObject gameObject = new GameObject(typeof(T).Name, typeof(RectTransform));
            gameObject.layer = 5;
            gameObject.transform.SetParent(root.transform, worldPositionStays: false);
            val = gameObject.AddComponent<T>();
            if (val is Graphic graphic)
            {
                graphic.raycastTarget = false;
            }
            l.Add(val);
        }
        n++;
        if (!val.gameObject.activeSelf)
        {
            val.gameObject.SetActive(value: true);
        }
        return val;
    }

    private static void Put(Component c, Rect r)
    {
        RectTransform rectTransform = (RectTransform)c.transform;
        Transform t = clips.Peek().t;
        if ((object)rectTransform.parent != t)
        {
            rectTransform.SetParent(t, worldPositionStays: false);
        }
        int valueOrDefault = order.GetValueOrDefault(t);
        order[t] = valueOrDefault + 1;
        if (rectTransform.GetSiblingIndex() != valueOrDefault)
        {
            rectTransform.SetSiblingIndex(valueOrDefault);
        }
        Matrix4x4 matrix = GUI.matrix;
        bool isIdentity = matrix.isIdentity;
        Vector3 vector = (isIdentity ? new Vector3(r.x, r.y, 0f) : matrix.MultiplyPoint3x4(new Vector3(r.x, r.y, 0f)));
        Vector3 vector2 = (isIdentity ? Vector3.right : matrix.MultiplyVector(Vector3.right));
        Vector3 vector3 = (isIdentity ? Vector3.up : matrix.MultiplyVector(Vector3.up));
        if (rectTransform.pivot != new Vector2(0f, 1f))
        {
            rectTransform.pivot = new Vector2(0f, 1f);
        }
        if (rectTransform.anchorMin != new Vector2(0f, 1f) || rectTransform.anchorMax != new Vector2(0f, 1f))
        {
            Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0f, 1f));
            rectTransform.anchorMin = anchorMin;
        }
        Vector2 vector5 = new Vector2(vector.x, 0f - vector.y);
        if (rectTransform.anchoredPosition != vector5)
        {
            rectTransform.anchoredPosition = vector5;
        }
        Vector2 vector6 = new Vector2(r.width, r.height);
        if (rectTransform.sizeDelta != vector6)
        {
            rectTransform.sizeDelta = vector6;
        }
        Quaternion quaternion = (isIdentity ? Quaternion.identity : Quaternion.Euler(0f, 0f, (0f - MathF.Atan2(vector2.y, vector2.x)) * (180f / (float)Math.PI)));
        if (rectTransform.localRotation != quaternion)
        {
            rectTransform.localRotation = quaternion;
        }
        Vector3 vector7 = new Vector3(vector2.magnitude, vector3.magnitude, 1f);
        if (rectTransform.localScale != vector7)
        {
            rectTransform.localScale = vector7;
        }
    }

    internal static void Back(Rect r, GUIStyleState s, RectOffset border)
    {
        if (Asks) return;
        if (pen != null) { if (Painting && r.width > 0f && r.height > 0f) { if (s.background != null) pen.Image(s.background, r, new Rect(0, 0, 1, 1), border, GUI.color * GUI.backgroundColor * Fade, Here, See); else if (s.back.a > 0f) pen.Fill(r, s.back * GUI.color * GUI.backgroundColor * Fade, 4, Here, See); } return; }
        if (Painting && !(r.width <= 0f) && !(r.height <= 0f))
        {
            if (s.background != null)
            {
                Image image = Next(boxes, ref nb);
                image.sprite = Cut(s.background, border);
                image.type = Image.Type.Sliced;
                image.color = GUI.color * GUI.backgroundColor * Fade;
                Put(image, r);
            }
            else if (!(s.back.a <= 0f))
            {
                Image image2 = Next(boxes, ref nb);
                image2.sprite = Skin.Get("UISprite");
                image2.type = Image.Type.Sliced;
                image2.pixelsPerUnitMultiplier = 2f;
                image2.color = s.back * GUI.color * GUI.backgroundColor * Fade;
                Put(image2, r);
            }
        }
    }

    private static Sprite Cut(Texture2D t, RectOffset b)
    {
        (Texture2D, int, int, int, int) key = (t, b.left, b.right, b.top, b.bottom);
        if (cut.TryGetValue(key, out var value) && value != null)
        {
            return value;
        }
        return cut[key] = Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(Math.Min(b.left, t.width / 2), Math.Min(b.bottom, t.height / 2), Math.Min(b.right, t.width / 2), Math.Min(b.top, t.height / 2)));
    }

    internal static void Picture(Rect r, Texture t, Color c, ScaleMode m = ScaleMode.StretchToFill, float aspect = 0f, Rect? uv = null)
    {
        if (Asks || !Painting || t == null)
        {
            return;
        }
        Rect uvRect = uv ?? new Rect(0f, 0f, 1f, 1f);
        if (m != ScaleMode.StretchToFill && r.height > 0f)
        {
            float num = ((aspect > 0f) ? aspect : ((float)t.width / (float)t.height));
            float num2 = r.width / r.height;
            if (m == ScaleMode.ScaleToFit)
            {
                if (num > num2)
                {
                    float num3 = r.width / num;
                    r = new Rect(r.x, r.y + (r.height - num3) / 2f, r.width, num3);
                }
                else
                {
                    float num4 = r.height * num;
                    r = new Rect(r.x + (r.width - num4) / 2f, r.y, num4, r.height);
                }
            }
            else if (num > num2)
            {
                float num5 = num2 / num;
                uvRect = new Rect((1f - num5) / 2f, 0f, num5, 1f);
            }
            else
            {
                float num6 = num / num2;
                uvRect = new Rect(0f, (1f - num6) / 2f, 1f, num6);
            }
        }
        if (pen != null) { pen.Image(t, r, uvRect, null, c, Here, See); return; }
        RawImage rawImage = Next(pics, ref np);
        rawImage.texture = t;
        rawImage.uvRect = uvRect;
        rawImage.color = c;
        Put(rawImage, r);
    }

    private static void Dress(Text t, GUIStyle s)
    {
        t.font = ((s.font != null) ? s.font : GUI.skin.font);
        t.fontSize = s.Size;
        t.fontStyle = s.fontStyle;
        t.supportRichText = s.richText;
        t.horizontalOverflow = ((!s.wordWrap) ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap);
        t.verticalOverflow = VerticalWrapMode.Overflow;
    }

    internal static (float w, float h) Measure(string s, GUIStyle st, float width)
    {
        if (string.IsNullOrEmpty(s))
        {
            return (w: 0f, h: 0f);
        }
        if (pen != null) return pen.Measure(s, st, width);
        if (Form.Now != null) return (w: s.Length * st.Size * .55f, h: st.Size * 1.2f);
        Make();
        if (ruler == null)
        {
            GameObject gameObject = new GameObject("Ruler", typeof(RectTransform));
            gameObject.transform.SetParent(root.transform, worldPositionStays: false);
            ruler = gameObject.AddComponent<Text>();
            ruler.raycastTarget = false;
            gameObject.SetActive(value: false);
        }
        Dress(ruler, st);
        ruler.text = s;
        ruler.rectTransform.sizeDelta = new Vector2((width > 0f) ? width : 10000f, 100f);
        if (width <= 0f)
        {
            ruler.horizontalOverflow = HorizontalWrapMode.Overflow;
        }
        return (w: ruler.preferredWidth, h: ruler.preferredHeight);
    }

    internal static void Letters(Rect r, string s, GUIStyle st, Color c)
    {
        if (Asks) return;
        if (pen != null) { if (Painting && !string.IsNullOrEmpty(s)) pen.Text(s, r, st, c * GUI.color * GUI.contentColor * Fade, Here, See); return; }
        if (Painting && !string.IsNullOrEmpty(s))
        {
            Text text = Next(texts, ref nt);
            Dress(text, st);
            text.text = s;
            text.alignment = st.alignment;
            text.color = c * GUI.color * GUI.contentColor * Fade;
            Put(text, r);
        }
    }

    internal static void Styled(Rect r, GUIContent c, GUIStyle s, GUIStyleState st)
    {
        if (st.background == null && st.back.a <= 0f && s.normal.background != null)
        {
            st = s.normal;
        }
        Back(r, st, s.border);
        Rect r2 = new Rect(r.x + (float)s.padding.left + s.contentOffset.x, r.y + (float)s.padding.top + s.contentOffset.y, Mathf.Max(0f, r.width - (float)s.padding.horizontal), Mathf.Max(0f, r.height - (float)s.padding.vertical));
        if (c.image != null)
        {
            float num = Mathf.Min(r2.width, c.image.width);
            float num2 = Mathf.Min(r2.height, c.image.height);
            float num3 = Mathf.Min(num / (float)c.image.width, num2 / (float)c.image.height);
            num = (float)c.image.width * num3;
            num2 = (float)c.image.height * num3;
            Picture((c.text == "") ? new Rect(r2.x + (r2.width - num) / 2f, r2.y + (r2.height - num2) / 2f, num, num2) : new Rect(r2.x, r2.y + (r2.height - num2) / 2f, num, num2), c.image, GUI.color * GUI.contentColor);
            if (c.text != "")
            {
                r2.x += num + 4f;
                r2.width -= num + 4f;
            }
        }
        Letters(r2, c.text, s, st.textColor);
        if (c.tooltip != "" && r.Contains(Event.current.mousePosition))
        {
            GUI.tooltip = c.tooltip;
        }
    }

    internal static void Push(Rect r, Vector2 scroll)
    {
        if (Asks) return;
        Clip clip = clips.Peek();
        Vector2 vector = new Vector2(clip.at.x + r.x, clip.at.y + r.y);
        if (pen != null) { Rect whole = Whole(r); clips.Push(new Clip { at = whole.position - scroll, see = Meet(clip.see, whole) }); Event.current.mousePosition = Mouse(); return; }
        Rect see = Meet(clip.see, new Rect(vector.x, vector.y, r.width, r.height));
        Transform transform = clip.t;
        if (Painting)
        {
            RectMask2D rectMask2D = Next(masks, ref nm);
            Put(rectMask2D, r);
            transform = rectMask2D.transform;
            order[transform] = 0;
            if (scroll != default(Vector2))
            {
                RectMask2D rectMask2D2 = Next(masks, ref nm);
                clips.Push(new Clip
                {
                    t = transform
                });
                Matrix4x4 matrix = GUI.matrix;
                GUI.matrix = Matrix4x4.identity;
                Put(rectMask2D2, new Rect(0f - scroll.x, 0f - scroll.y, 100000f, 100000f));
                GUI.matrix = matrix;
                clips.Pop();
                transform = rectMask2D2.transform;
                order[transform] = 0;
            }
        }
        clips.Push(new Clip
        {
            at = vector - scroll,
            see = see,
            t = transform
        });
        Event.current.mousePosition = Mouse();
    }

    internal static void Pop()
    {
        if (Asks) return;
        if (clips.Count > 1)
        {
            clips.Pop();
        }
        Event.current.mousePosition = Mouse();
    }

    private static Rect Meet(Rect a, Rect b)
    {
        float num = Mathf.Max(a.x, b.x);
        float num2 = Mathf.Max(a.y, b.y);
        float num3 = Mathf.Min(a.xMax, b.xMax);
        float num4 = Mathf.Min(a.yMax, b.yMax);
        return new Rect(num, num2, Mathf.Max(0f, num3 - num), Mathf.Max(0f, num4 - num2));
    }

    private static Vector2 Mouse()
    {
        if (!clips.Peek().see.Contains(raw) && GUIUtility.hotControl == 0)
        {
            return new Vector2(-1000000f, -1000000f);
        }
        return FromScreen(raw);
    }

    internal static Vector2 ToScreen(Vector2 p)
    {
        Vector3 vector = GUI.matrix.MultiplyPoint3x4(p);
        return clips.Peek().at + new Vector2(vector.x, vector.y);
    }

    internal static Vector2 FromScreen(Vector2 p)
    {
        p -= clips.Peek().at;
        if (GUI.matrix.isIdentity)
        {
            return p;
        }
        Vector3 vector = GUI.matrix.inverse.MultiplyPoint3x4(p);
        return new Vector2(vector.x, vector.y);
    }

    internal static void Moved()
    {
        Event.current.mousePosition = Mouse();
    }

    internal static void Run(List<MonoBehaviour> who, Action<MonoBehaviour> call)
    {
        if (who.Count == 0)
        {
            if (root != null)
            {
                Drop();
            }
            return;
        }
        raw = new Vector2(Input.mousePosition.x, (float)Screen.height - Input.mousePosition.y);
        bool mouseButton = Input.GetMouseButton(0);
        KeyCode[] array = keys;
        foreach (KeyCode k in array)
        {
            if (Input.GetKeyDown(k))
            {
                Pass(EventType.KeyDown, (Event e) =>
                {
                    e.keyCode = k;
                });
            }
        }
        string text = Input.inputString ?? "";
        foreach (char ch in text)
        {
            if (ch >= ' ' || ch == '\n')
            {
                Pass(EventType.KeyDown, (Event e) =>
                {
                    e.character = ch;
                });
            }
        }
        if (mouseButton && !wasDown)
        {
            clicks = ((!(Time.unscaledTime - lastClick < 0.35f)) ? 1 : (clicks + 1));
            lastClick = Time.unscaledTime;
            last = raw;
            Pass(EventType.MouseDown, (Event e) =>
            {
                e.clickCount = clicks;
            });
        }
        else if (mouseButton && raw != last)
        {
            Pass(EventType.MouseDrag);
        }
        else if (!mouseButton && wasDown)
        {
            Pass(EventType.MouseUp);
            GUIUtility.hotControl = 0;
        }
        Vector2 sc = Input.mouseScrollDelta;
        if (sc.y != 0f)
        {
            Pass(EventType.ScrollWheel, (Event e) =>
            {
                e.delta = new Vector2(sc.x, (0f - sc.y) * 3f);
            });
        }
        wasDown = mouseButton;
        Pass(EventType.Repaint);
        last = raw;
        void Pass(EventType t, Action<Event> set = null)
        {
            bool[] array2 = new bool[2] { true, false };
            foreach (bool flag in array2)
            {
                GUILayoutUtility.layout = flag;
                GUIUtility.next = 0;
                Event.current = new Event
                {
                    type = (flag ? EventType.Layout : t),
                    delta = raw - last
                };
                if (!flag)
                {
                    set?.Invoke(Event.current);
                }
                if (!flag && t == EventType.Repaint)
                {
                    Open();
                }
                else
                {
                    Make();
                    Reset();
                }
                Moved();
                foreach (MonoBehaviour item in who)
                {
                    if (!(item == null) && item.isActiveAndEnabled)
                    {
                        GUILayoutUtility.Begin(item);
                        GUI.Fresh();
                        try
                        {
                            call(item);
                        }
                        catch (TargetInvocationException ex) when (ex.InnerException is ExitGUIException)
                        {
                        }
                        catch (ExitGUIException)
                        {
                        }
                        GUILayoutUtility.End();
                        while (clips.Count > 1)
                        {
                            clips.Pop();
                        }
                        GUIUtility.next = GUIUtility.next / 10000 * 10000 + 10000;
                    }
                }
                GUI.Windows(flag);
                if (!flag && t == EventType.Repaint)
                {
                    Close();
                }
            }
        }
    }

    static GuiPaint()
    {
        List<KeyCode> list = new List<KeyCode>();
        list.Add(KeyCode.Backspace);
        list.Add(KeyCode.Delete);
        list.Add(KeyCode.Return);
        list.Add(KeyCode.KeypadEnter);
        list.Add(KeyCode.Escape);
        list.Add(KeyCode.Tab);
        list.Add(KeyCode.LeftArrow);
        list.Add(KeyCode.RightArrow);
        list.Add(KeyCode.UpArrow);
        list.Add(KeyCode.DownArrow);
        list.Add(KeyCode.Home);
        list.Add(KeyCode.End);
        list.Add(KeyCode.Space);
        list.AddRange(from c in Enumerable.Range(97, 26)
            select (KeyCode)c);
        list.AddRange(from c in Enumerable.Range(48, 10)
            select (KeyCode)c);
        list.AddRange(from c in Enumerable.Range(282, 12)
            select (KeyCode)c);
        keys = list.ToArray();
    }
}

public enum ModelTangents
{
    Import,
    CalculateMikktspace,
    None
}

[AsyncMethodBuilder(typeof(AwaitableBuilder))]
public class Awaitable : IEnumerator
{
    public readonly struct Awaiter(Awaitable a) : INotifyCompletion
    {
        public bool IsCompleted => a.IsCompleted;

        public void GetResult()
        {
            if (a.wrong != null)
            {
                ExceptionDispatchInfo.Capture(a.wrong).Throw();
            }
        }

        public void OnCompleted(Action c)
        {
            if (a.IsCompleted)
            {
                c();
                return;
            }
            Awaitable awaitable = a;
            awaitable.then = (Action)Delegate.Combine(awaitable.then, c);
        }
    }

    [StructLayout(LayoutKind.Sequential, Size = 1)]
    public readonly struct MainThread : INotifyCompletion
    {
        public bool IsCompleted => SynchronizationContext.Current is GameSync;

        public MainThread GetAwaiter()
        {
            return this;
        }

        public void GetResult()
        {
        }

        public void OnCompleted(Action a)
        {
            Host.Post(a);
        }
    }

    [StructLayout(LayoutKind.Sequential, Size = 1)]
    public readonly struct Background : INotifyCompletion
    {
        public bool IsCompleted => !(SynchronizationContext.Current is GameSync);

        public Background GetAwaiter()
        {
            return this;
        }

        public void GetResult()
        {
        }

        public void OnCompleted(Action a)
        {
            Task.Run(() =>
            {
                SynchronizationContext.SetSynchronizationContext(null);
                a();
            });
        }
    }

    internal TaskCompletionSource t = new TaskCompletionSource();

    internal Action then;

    internal Exception wrong;

    internal static readonly List<(Awaitable a, Func<bool> ready, int phase, CancellationToken stop)> waiting = new List<(Awaitable, Func<bool>, int, CancellationToken)>();

    public bool IsCompleted { get; private set; }

    object IEnumerator.Current => null;

    internal void Done(Exception e = null)
    {
        if (!IsCompleted)
        {
            IsCompleted = true;
            wrong = e;
            Action action = then;
            then = null;
            action?.Invoke();
        }
    }

    public Awaiter GetAwaiter()
    {
        return new Awaiter(this);
    }

    bool IEnumerator.MoveNext()
    {
        return !IsCompleted;
    }

    void IEnumerator.Reset()
    {
    }

    public void Cancel()
    {
        Done(new OperationCanceledException());
    }

    private static Awaitable Wait(Func<bool> f, int phase, CancellationToken c)
    {
        Awaitable awaitable = new Awaitable();
        lock (waiting)
        {
            waiting.Add((awaitable, f, phase, c));
            return awaitable;
        }
    }

    internal static void Tick(int phase)
    {
        if (waiting.Count == 0)
        {
            return;
        }
        (Awaitable, Func<bool>, int, CancellationToken)[] array;
        lock (waiting)
        {
            array = waiting.Where(((Awaitable a, Func<bool> ready, int phase, CancellationToken stop) w) => w.phase == phase && (w.stop.IsCancellationRequested || w.ready())).ToArray();
        }
        (Awaitable, Func<bool>, int, CancellationToken)[] array2 = array;
        for (int num = 0; num < array2.Length; num++)
        {
            (Awaitable, Func<bool>, int, CancellationToken) item = array2[num];
            lock (waiting)
            {
                waiting.Remove(item);
            }
            item.Item1.Done(item.Item4.IsCancellationRequested ? new OperationCanceledException(item.Item4) : null);
        }
    }

    public static Awaitable NextFrameAsync(CancellationToken c = default(CancellationToken))
    {
        int f = Time.frameCount;
        return Wait(() => Time.frameCount > f, 0, c);
    }

    public static Awaitable WaitForSecondsAsync(float s, CancellationToken c = default(CancellationToken))
    {
        float at = Time.time + s;
        return Wait(() => Time.time >= at, 0, c);
    }

    public static Awaitable EndOfFrameAsync(CancellationToken c = default(CancellationToken))
    {
        return Wait(() => true, 2, c);
    }

    public static Awaitable FixedUpdateAsync(CancellationToken c = default(CancellationToken))
    {
        return Wait(() => true, 1, c);
    }

    public static MainThread MainThreadAsync()
    {
        return default;
    }

    public static Background BackgroundThreadAsync()
    {
        return default;
    }

    public static Awaitable FromAsyncOperation(AsyncOperation o, CancellationToken c = default(CancellationToken))
    {
        return Wait(() => o.isDone, 0, c);
    }
}

public partial interface ILogger
{
    bool logEnabled { get; set; }

    void Log(object message);

    void Log(string tag, object message);

    void Log(LogType logType, object message);

    void LogWarning(string tag, object message);

    void LogError(string tag, object message);

    void LogException(Exception exception);

    void LogFormat(LogType logType, string format, params object[] args);
}

public enum RenderTextureFormat
{
    ARGB32,
    Depth,
    ARGBHalf,
    Shadowmap,
    RGB565,
    ARGB4444,
    ARGB1555,
    Default,
    ARGB2101010,
    DefaultHDR,
    ARGB64,
    ARGBFloat,
    RGFloat,
    RGHalf,
    RFloat,
    RHalf,
    R8, ARGBInt = 17, RGInt = 18, RInt = 19, BGRA32 = 20, RGB111110Float = 22, RG32 = 23, RGBAUShort = 24, RG16 = 25, BGRA10101010_XR = 26, BGR101010_XR = 27, R16 = 28 }

public enum NormalFilter
{
    Sharp,
    Smooth
}

public enum MaterialNaming
{
    ByBaseTextureName,
    FromModelsMaterial,
    ModelNameAndModelsMaterial
}



public sealed class Form
{
    public sealed class Cell
    {
        public string kind;

        public string id;

        public string label = "";

        public string tip = "";

        public string text = "";

        public string field;

        public object value;

        public object target;

        public Type type;

        public float min;

        public float max;

        public float width;

        public string[] options;

        public bool on = true;

        public bool wide = true;

        public Color tint = Color.white;

        public Texture image;

        public Rect? rect;

        public List<Cell> kids;

        public int depth;
    }

    [ThreadStatic]
    private static Form now;

    private readonly Stack<Cell> open = new Stack<Cell>();

    private string pend;

    private object pendV;

    public bool changed;

    public bool Repaint;

    private readonly Dictionary<string, int> seen = new Dictionary<string, int>();

    public static Form Now => now;

    public static bool On => now != null && !now.Free;

    /// Set while the code places everything itself. Its fields then keep the place that they were given.
    internal bool Free;

    /// Set when the code used something that only free drawing has.
    internal bool Wants;

    /// Stops the code here, so that it runs again with free drawing.
    internal void Ask() { Wants = true; throw new ExitGUIException(); }

    private Rect? at;

    private readonly Stack<string> kinds = new Stack<string>();

    /// How tall each control is that says so itself, by its id.
    internal readonly Dictionary<string, float> talls = new Dictionary<string, float>();

    /// The windows inside the window, each with how many controls were placed before it.
    internal readonly List<(int n, Rect r)> covers = new List<(int, Rect)>();

    /// The controls whose place the code chose itself.
    internal readonly HashSet<string> asked = new HashSet<string>();

    /// The controls of a free pass, with the part of the window where they may be seen.
    internal readonly List<(Cell c, Rect see)> placed = new List<(Cell, Rect)>();

    private void PlaceCell(Cell c, GUILayoutOption[] o)
    {
        float h = talls.TryGetValue(c.id, out var t) ? t : c.kind is "area" ? 76f : 34f;
        Rect r = at ?? GUILayoutUtility.GetRect(c.width > 0f ? c.width : 60f, h, [GUILayout.ExpandWidth(c.width <= 0f && c.wide), .. (o ?? [])]);
        if (at == null && c.depth > 0) { r.xMin += c.depth * 15; c.depth = 0; }
        if (GUILayoutUtility.layout) return;
        c.rect = GuiPaint.Whole(r);
        if (at != null) asked.Add(c.id);
        placed.Add((c, GuiPaint.See));
    }

    public Cell Root { get; private set; }

    public void Run(Action gui, string id = null, object value = null)
    {
        Form form = now;
        now = this;
        pend = id;
        pendV = value;
        Root = new Cell
        {
            kind = "v",
            id = "",
            kids = new List<Cell>()
        };
        open.Clear();
        open.Push(Root);
        seen.Clear();
        placed.Clear();
        covers.Clear();
        asked.Clear();
        kinds.Clear();
        at = null;
        Wants = false;
        bool flag = GUI.changed;
        bool enabled = GUI.enabled;
        Color color = GUI.color;
        Color backgroundColor = GUI.backgroundColor;
        GUI.changed = false;
        GUI.enabled = true;
        GUI.color = (GUI.backgroundColor = Color.white);
        EditorGUI.indentLevel = 0;
        try
        {
            gui();
        }
        catch (ExitGUIException)
        {
        }
        catch (TargetInvocationException e) when (e.InnerException is ExitGUIException)
        {
        }
        finally
        {
            changed = GUI.changed;
            GUI.changed = flag;
            GUI.enabled = enabled;
            GUI.color = color;
            GUI.backgroundColor = backgroundColor;
            now = form;
            pend = null;
        }
    }

    private bool native;

    /// The tooltip of the next control.
    internal string tip;

    public Cell Add(string kind, string label, object value = null, Type type = null, GUILayoutOption[] o = null)
    {
        Cell cell = open.Peek();
        string text = cell.id + "/" + kind + ":" + ((kind == "label" || kind == "help") ? "" : label);
        int valueOrDefault = seen.GetValueOrDefault(text);
        seen[text] = valueOrDefault + 1;
        Cell cell2 = new Cell
        {
            kind = kind,
            label = (label ?? ""),
            value = value,
            type = (type ?? value?.GetType()),
            id = text + "#" + valueOrDefault,
            on = GUI.enabled,
            tint = ((GUI.backgroundColor != Color.white) ? GUI.backgroundColor : GUI.color),
            depth = EditorGUI.indentLevel,
            tip = tip ?? ""
        };
        tip = null;
        if (o != null)
        {
            foreach (GUILayoutOption gUILayoutOption in o)
            {
                int kind2 = gUILayoutOption.kind;
                if (kind2 == 0 || kind2 == 3)
                {
                    cell2.width = gUILayoutOption.v;
                }
                else if (gUILayoutOption.kind == 6 && gUILayoutOption.v == 0f)
                {
                    cell2.wide = false;
                }
            }
        }
        cell.kids.Add(cell2);
        if (pend == cell2.id)
        {
            cell2.value = pendV;
            pend = null;
            GUI.changed = true;
        }
        if (Free && kind == "space") GUILayout.Space(Convert.ToSingle(value ?? 6f));
        else if (Free && kind == "flex") GUILayout.FlexibleSpace();
        else if (Free && !native) PlaceCell(cell2, o);
        native = false;
        return cell2;
    }

    public T Take<T>(string kind, string label, T v, Type t = null, GUILayoutOption[] o = null, Action<Cell> set = null)
    {
        Cell cell = Add(kind, label, v, t ?? typeof(T), o);
        set?.Invoke(cell);
        object value = cell.value;
        if (value is T)
        {
            return (T)value;
        }
        if (cell.value != null)
        {
            return v;
        }
        return default;
    }

    public bool Hit(string label, GUILayoutOption[] o = null, Action<Cell> set = null, string kind = "button")
    {
        native = Free;
        Cell cell = Add(kind, label, null, typeof(bool), o);
        set?.Invoke(cell);
        if (Free) { var gc = new GUIContent(label ?? "", cell.image, cell.tip); return at is { } r ? GUI.Button(r, gc) : GUILayout.Button(gc, o ?? []); }
        object value = cell.value;
        bool result = value is bool && (bool)value;
        cell.value = null;
        return result;
    }

    public Cell Open(string kind, string label = "", GUILayoutOption[] o = null)
    {
        if (Free)
        {
            kinds.Push(kind);
            GUIStyle st = kind is "box" or "hbox" ? EditorStyles.helpBox : GUIStyle.none;
            if (kind is "h" or "hbox") GUILayout.BeginHorizontal(st, o ?? []); else GUILayout.BeginVertical(st, o ?? []);
            native = true;
            Cell c = Add(kind, label, null, null, o);
            c.kids = new List<Cell>();
            open.Push(c);
            return c;
        }
        Cell cell = Add(kind, label, null, null, o);
        cell.kids = new List<Cell>();
        open.Push(cell);
        return cell;
    }

    public void Shut()
    {
        if (Free && kinds.Count > 0)
        {
            if (kinds.Pop() is "h" or "hbox") GUILayout.EndHorizontal(); else GUILayout.EndVertical();
        }
        if (open.Count > 1)
        {
            open.Pop();
        }
    }

    public void Label(GUIContent c, GUIStyle s, GUILayoutOption[] o = null)
    {
        if (Free) { s ??= GUI.skin.label; if (at is { } r) GUI.Label(r, c, s); else GUILayout.Label(c, s, o ?? []); return; }
        Cell cell = Add("label", c.text, null, null, o);
        cell.tip = c.tooltip;
        cell.image = c.image;
        string text2;
        if (s != null)
        {
            string name = s.name;
            FontStyle fontStyle = s.fontStyle;
            string text = ((fontStyle == FontStyle.Bold || fontStyle == FontStyle.BoldAndItalic) ? " bold" : "");
            string obj = ((s.fontSize > 0) ? (" size" + s.fontSize) : "");
            TextAnchor alignment = s.alignment;
            text2 = name + text + obj + ((alignment == TextAnchor.UpperCenter || alignment == TextAnchor.MiddleCenter) ? " center" : "");
        }
        else
        {
            text2 = "";
        }
        cell.text = text2;
    }

    public T At<T>(Rect r, Func<T> f)
    {
        if (Free) { var was = at; at = r; try { return f(); } finally { at = was; } }
        Cell cell = open.Peek();
        int count = cell.kids.Count;
        T result = f();
        for (int i = count; i < cell.kids.Count; i++)
        {
            cell.kids[i].rect = r;
        }
        return result;
    }

    public static string Shape(Cell c)
    {
        StringBuilder b = new StringBuilder();
        Go(c);
        return b.ToString();
        void Go(Cell x)
        {
            StringBuilder stringBuilder = b.Append(x.kind).Append('|').Append(x.id)
                .Append('|')
                .Append(x.type?.Name)
                .Append(x.on ? 1 : 0)
                .Append(x.width)
                .Append(x.depth);
            string kind = x.kind;
            StringBuilder stringBuilder2 = stringBuilder.Append((kind == "label" || kind == "help") ? (x.label + x.text) : x.tip).Append(x.tint);
            kind = x.kind;
            stringBuilder2.Append((kind == "field" || kind == "default") ? (x.target?.GetHashCode() + x.field) : "");
            if (x.options != null)
            {
                b.Append(string.Join(",", x.options));
            }
            if (x.kind == "foldout" && x.value is bool value)
            {
                b.Append(value);
            }
            if (x.kids != null)
            {
                b.Append('{');
                foreach (Cell kid in x.kids)
                {
                    Go(kid);
                }
                b.Append('}');
            }
            b.Append('\n');
        }
    }
}

[Flags]
public enum HideFlags
{
    None = 0,
    HideInHierarchy = 1,
    HideInInspector = 2,
    DontSaveInEditor = 4,
    NotEditable = 8,
    DontSaveInBuild = 0x10,
    DontUnloadUnusedAsset = 0x20,
    DontSave = DontSaveInEditor | DontSaveInBuild | DontUnloadUnusedAsset,
    HideAndDontSave = DontSave | HideInHierarchy | NotEditable
}

public enum CameraType
{
    Game = 1,
    SceneView = 2,
    Preview = 4,
    VR = 8,
    Reflection = 0x10
}

public partial class AndroidJavaProxy
{
    public readonly string javaInterface;

    private object raw;

    internal object Raw => raw ?? (raw = AndroidJavaObject.B.Proxy(javaInterface, (string n, object[] a) => AndroidJavaObject.Down(Invoke(n, a))));

    public AndroidJavaProxy(string javaInterface)
    {
        this.javaInterface = javaInterface.Replace('/', '.');
    }

    public AndroidJavaProxy(AndroidJavaClass c)
    {
        javaInterface = c.cls;
    }

    public virtual object Invoke(string methodName, object[] args)
    {
        foreach (MethodInfo item in from m in GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            where m.Name == methodName && m.GetParameters().Length == args.Length
            select m)
        {
            ParameterInfo[] parameters = item.GetParameters();
            object[] array = new object[args.Length];
            bool flag = true;
            for (int num = 0; (num < array.Length) & flag; num++)
            {
                Type parameterType = parameters[num].ParameterType;
                object obj = args[num];
                if (obj == null)
                {
                    flag = !parameterType.IsValueType;
                }
                else if (parameterType.IsInstanceOfType(obj))
                {
                    array[num] = obj;
                }
                else if (parameterType == typeof(AndroidJavaObject))
                {
                    array[num] = AndroidJavaObject.Wrap(obj);
                }
                else if (obj is IConvertible && parameterType.IsPrimitive)
                {
                    try
                    {
                        array[num] = Convert.ChangeType(obj, parameterType, CultureInfo.InvariantCulture);
                    }
                    catch (Exception)
                    {
                        flag = false;
                    }
                }
                else
                {
                    flag = false;
                }
            }
            if (flag)
            {
                try
                {
                    return item.Invoke(this, array);
                }
                catch (TargetInvocationException ex2)
                {
                    Debug.LogException(ex2.InnerException ?? ex2);
                    return null;
                }
            }
        }
        return methodName switch
        {
            "equals" => args.Length == 1 && args[0] == raw, 
            "hashCode" => GetHashCode(), 
            "toString" => javaInterface + " in a script", 
            _ => Missing(methodName, args.Length), 
        };
    }

    private object Missing(string n, int c)
    {
        Debug.LogWarning($"Java called {javaInterface}.{n} with {c} values, and {GetType().Name} has no such method");
        return null;
    }
}

public enum TouchType
{
    Direct,
    Indirect,
    Stylus
}

[AttributeUsage(AttributeTargets.Class)]
public sealed class HelpURLAttribute(string url) : Attribute
{
    public readonly string URL = url;
}

[DisallowMultipleComponent]
public sealed partial class ArticulationBody : Behaviour
{
    internal nint ptr;

    internal nint art;

    internal readonly List<Collider> cols = new List<Collider>();

    internal bool massDirty = true;

    private bool props = true;

    private bool joint = true;

    private int seen = -1;

    private readonly List<ArticulationBody> tree = new List<ArticulationBody>();

    private ArticulationBody root;

    private ArticulationBody up;

    private ArticulationReducedSpace keepP;

    private ArticulationReducedSpace keepV;

    private Vector3 rootV;

    private Vector3 rootW;

    private bool kept;

    private float m = 1f;

    private float ld = 0.05f;

    private float ad = 0.05f;

    private float fr = 0.05f;

    private float maxW = 7f;

    private float maxJ = 100f;

    private float maxDep = 10f;

    private float sleepT = -1f;

    private bool grav = true;

    private bool still;

    private bool match = true;

    private ArticulationJointType type;

    private Vector3 ap;

    private Vector3 pp;

    private Quaternion ar = Quaternion.identity;

    private Quaternion pr = Quaternion.identity;

    private ArticulationDrive dx = Fresh();

    private ArticulationDrive dy = Fresh();

    private ArticulationDrive dz = Fresh();

    private ArticulationDofLock lx;

    private ArticulationDofLock ly;

    private ArticulationDofLock lz;

    private ArticulationDofLock tw = ArticulationDofLock.FreeMotion;

    private ArticulationDofLock sy = ArticulationDofLock.FreeMotion;

    private ArticulationDofLock sz = ArticulationDofLock.FreeMotion;

    private int it;

    private int vit;

    private bool autoCom = true;

    private bool autoIn = true;

    private Vector3 com;

    private Vector3 tensor = Vector3.one;

    private Quaternion tensorRot = Quaternion.identity;

    private CollisionDetectionMode mode;

    private bool matched;

    [Show]
    [Min(1E-07f)]
    public float mass
    {
        get
        {
            return m;
        }
        set
        {
            m = Mathf.Max(1E-07f, value);
            massDirty = true;
        }
    }

    [Show]
    public bool useGravity
    {
        get
        {
            return grav;
        }
        set
        {
            grav = value;
            P();
        }
    }

    [Show]
    [Tooltip("Holds the first part of the tree in place")]
    public bool immovable
    {
        get
        {
            return still;
        }
        set
        {
            still = value;
            P();
        }
    }

    [Show]
    [Min(0f)]
    public float linearDamping
    {
        get
        {
            return ld;
        }
        set
        {
            ld = value;
            P();
        }
    }

    [Show]
    [Min(0f)]
    public float angularDamping
    {
        get
        {
            return ad;
        }
        set
        {
            ad = value;
            P();
        }
    }

    [Show]
    [Min(0f)]
    public float jointFriction
    {
        get
        {
            return fr;
        }
        set
        {
            fr = value;
            J();
        }
    }

    [Show]
    public CollisionDetectionMode collisionDetectionMode
    {
        get
        {
            return mode;
        }
        set
        {
            mode = value;
            P();
        }
    }

    [Show]
    public ArticulationJointType jointType
    {
        get
        {
            return type;
        }
        set
        {
            if (type != value)
            {
                type = value;
                kept = false;
                Tree();
            }
        }
    }

    [Show]
    [Tooltip("Takes the parent's side from where the two parts are when the game starts")]
    public bool matchAnchors
    {
        get
        {
            return match;
        }
        set
        {
            match = value;
            Tree();
        }
    }

    [Show]
    public Vector3 anchorPosition
    {
        get
        {
            return ap;
        }
        set
        {
            ap = value;
            Tree();
        }
    }

    [Show]
    public Quaternion anchorRotation
    {
        get
        {
            return ar;
        }
        set
        {
            ar = value;
            Tree();
        }
    }

    [Show]
    public Vector3 parentAnchorPosition
    {
        get
        {
            return pp;
        }
        set
        {
            pp = value;
            if (!match)
            {
                Tree();
            }
        }
    }

    [Show]
    public Quaternion parentAnchorRotation
    {
        get
        {
            return pr;
        }
        set
        {
            pr = value;
            if (!match)
            {
                Tree();
            }
        }
    }

    [Show]
    public ArticulationDofLock linearLockX
    {
        get
        {
            return lx;
        }
        set
        {
            lx = value;
            Tree();
        }
    }

    [Show]
    public ArticulationDofLock linearLockY
    {
        get
        {
            return ly;
        }
        set
        {
            ly = value;
            Tree();
        }
    }

    [Show]
    public ArticulationDofLock linearLockZ
    {
        get
        {
            return lz;
        }
        set
        {
            lz = value;
            Tree();
        }
    }

    [Show]
    public ArticulationDofLock twistLock
    {
        get
        {
            return tw;
        }
        set
        {
            tw = value;
            Tree();
        }
    }

    [Show]
    public ArticulationDofLock swingYLock
    {
        get
        {
            return sy;
        }
        set
        {
            sy = value;
            Tree();
        }
    }

    [Show]
    public ArticulationDofLock swingZLock
    {
        get
        {
            return sz;
        }
        set
        {
            sz = value;
            Tree();
        }
    }

    [Show]
    public ArticulationDrive xDrive
    {
        get
        {
            return dx;
        }
        set
        {
            dx = value;
            J();
        }
    }

    [Show]
    public ArticulationDrive yDrive
    {
        get
        {
            return dy;
        }
        set
        {
            dy = value;
            J();
        }
    }

    [Show]
    public ArticulationDrive zDrive
    {
        get
        {
            return dz;
        }
        set
        {
            dz = value;
            J();
        }
    }

    public float maxAngularVelocity
    {
        get
        {
            return maxW;
        }
        set
        {
            maxW = value;
            P();
        }
    }

    public float maxJointVelocity
    {
        get
        {
            return maxJ;
        }
        set
        {
            maxJ = value;
            J();
        }
    }

    public float maxDepenetrationVelocity
    {
        get
        {
            return maxDep;
        }
        set
        {
            maxDep = value;
            P();
        }
    }

    public float sleepThreshold
    {
        get
        {
            if (!(sleepT < 0f))
            {
                return sleepT;
            }
            return Physics.sleepThreshold;
        }
        set
        {
            sleepT = value;
            P();
        }
    }

    public int solverIterations
    {
        get
        {
            if (it <= 0)
            {
                return Physics.defaultSolverIterations;
            }
            return it;
        }
        set
        {
            it = value;
            P();
        }
    }

    public int solverVelocityIterations
    {
        get
        {
            if (vit <= 0)
            {
                return Physics.defaultSolverVelocityIterations;
            }
            return vit;
        }
        set
        {
            vit = value;
            P();
        }
    }

    public bool automaticCenterOfMass
    {
        get
        {
            return autoCom;
        }
        set
        {
            autoCom = value;
            massDirty = true;
        }
    }

    public bool automaticInertiaTensor
    {
        get
        {
            return autoIn;
        }
        set
        {
            autoIn = value;
            massDirty = true;
        }
    }

    public Vector3 centerOfMass
    {
        get
        {
            if (!Live)
            {
                return com;
            }
            Px.px_mass_get(ptr, out var result, out var _, out var _);
            return result;
        }
        set
        {
            com = value;
            autoCom = false;
            massDirty = true;
        }
    }

    public Vector3 inertiaTensor
    {
        get
        {
            if (!Live)
            {
                return tensor;
            }
            Px.px_mass_get(ptr, out var _, out var inertia, out var _);
            return inertia;
        }
        set
        {
            tensor = value;
            autoIn = false;
            massDirty = true;
        }
    }

    public Quaternion inertiaTensorRotation
    {
        get
        {
            return tensorRot;
        }
        set
        {
            tensorRot = value;
            autoIn = false;
            massDirty = true;
        }
    }

    public Vector3 worldCenterOfMass => transform.position + transform.rotation * centerOfMass;

    public bool isRoot => (object)Above() == null;

    internal bool isRootNow
    {
        get
        {
            Transform parentRaw = transform.parentRaw;
            while ((object)parentRaw != null)
            {
                if (parentRaw.gameObject.GetComponent<ArticulationBody>() != null)
                {
                    return false;
                }
                parentRaw = parentRaw.parentRaw;
            }
            return true;
        }
    }

    public int index => root?.tree.IndexOf(this) ?? (-1);

    public int dofCount
    {
        get
        {
            if (!Live)
            {
                return 0;
            }
            return jointPosition.dofCount;
        }
    }

    private bool Live
    {
        get
        {
            if (ptr == 0 && World.open && entered)
            {
                Build();
            }
            if (ptr != 0)
            {
                Fresh_();
            }
            return ptr != 0;
        }
    }

    private Px.Body Def => new Px.Body
    {
        mass = m,
        drag = ld,
        angularDrag = ad,
        maxAngular = maxW,
        maxDepen = maxDep,
        sleep = sleepThreshold,
        gravity = (grav ? 1 : 0),
        ccd = (int)mode,
        iterations = Math.Clamp(solverIterations, 1, 255),
        velIterations = Math.Clamp(solverVelocityIterations, 1, 255),
        autoCom = (autoCom ? 1 : 0),
        autoInertia = (autoIn ? 1 : 0),
        com = com,
        inertia = tensor,
        inertiaRot = tensorRot
    };

    public ArticulationReducedSpace jointPosition
    {
        get
        {
            if (!Live)
            {
                return default;
            }
            return Get(0);
        }
        set
        {
            if (Live)
            {
                Set(0, value);
            }
        }
    }

    public ArticulationReducedSpace jointVelocity
    {
        get
        {
            if (!Live)
            {
                return default;
            }
            return Get(1);
        }
        set
        {
            if (Live)
            {
                Set(1, value);
            }
        }
    }

    public ArticulationReducedSpace jointAcceleration
    {
        get
        {
            if (!Live)
            {
                return default;
            }
            return Get(2);
        }
    }

    public ArticulationReducedSpace jointForce
    {
        get
        {
            if (!Live)
            {
                return default;
            }
            return Get(3);
        }
        set
        {
            if (Live)
            {
                Set(3, value);
            }
        }
    }

    public Vector3 linearVelocity
    {
        get
        {
            if (!Live)
            {
                return default;
            }
            Px.px_velocity(ptr, out var l, out var _);
            return l;
        }
        set
        {
            if (Live && (object)root == this)
            {
                Px.px_art_speed(art, in value, angularVelocity);
            }
        }
    }

    public Vector3 velocity
    {
        get
        {
            return linearVelocity;
        }
        set
        {
            linearVelocity = value;
        }
    }

    public Vector3 angularVelocity
    {
        get
        {
            if (!Live)
            {
                return default;
            }
            Px.px_velocity(ptr, out var _, out var w);
            return w;
        }
        set
        {
            if (Live && (object)root == this)
            {
                Px.px_art_speed(art, linearVelocity, in value);
            }
        }
    }

    private static ArticulationDrive Fresh()
    {
        return new ArticulationDrive
        {
            forceLimit = float.MaxValue
        };
    }

    private void P()
    {
        props = true;
    }

    private void J()
    {
        joint = true;
    }

    private void Tree()
    {
        root?.Unmake();
    }

    public ArticulationDrive GetDrive(ArticulationDriveAxis a)
    {
        return a switch
        {
            ArticulationDriveAxis.X => dx, 
            ArticulationDriveAxis.Y => dy, 
            _ => dz, 
        };
    }

    public void SetDrive(ArticulationDriveAxis a, ArticulationDrive d)
    {
        switch (a)
        {
        case ArticulationDriveAxis.X:
            xDrive = d;
            break;
        case ArticulationDriveAxis.Y:
            yDrive = d;
            break;
        default:
            zDrive = d;
            break;
        }
    }

    public void SetDriveTarget(ArticulationDriveAxis a, float v)
    {
        ArticulationDrive drive = GetDrive(a);
        drive.target = v;
        SetDrive(a, drive);
    }

    public void SetDriveTargetVelocity(ArticulationDriveAxis a, float v)
    {
        ArticulationDrive drive = GetDrive(a);
        drive.targetVelocity = v;
        SetDrive(a, drive);
    }

    public void SetDriveLimits(ArticulationDriveAxis a, float lo, float hi)
    {
        ArticulationDrive drive = GetDrive(a);
        drive.lowerLimit = lo;
        drive.upperLimit = hi;
        SetDrive(a, drive);
    }

    public void SetDriveStiffness(ArticulationDriveAxis a, float v)
    {
        ArticulationDrive drive = GetDrive(a);
        drive.stiffness = v;
        SetDrive(a, drive);
    }

    public void SetDriveDamping(ArticulationDriveAxis a, float v)
    {
        ArticulationDrive drive = GetDrive(a);
        drive.damping = v;
        SetDrive(a, drive);
    }

    public void SetDriveForceLimit(ArticulationDriveAxis a, float v)
    {
        ArticulationDrive drive = GetDrive(a);
        drive.forceLimit = v;
        SetDrive(a, drive);
    }

    public void ResetCenterOfMass()
    {
        autoCom = true;
        massDirty = true;
    }

    public void ResetInertiaTensor()
    {
        autoIn = true;
        massDirty = true;
    }

    private ArticulationBody Above()
    {
        Transform parentRaw = transform.parentRaw;
        while ((object)parentRaw != null)
        {
            foreach (Component part in parentRaw.gameObject.parts)
            {
                if (part is ArticulationBody articulationBody && !part.destroyed && articulationBody.enabled && part.entered)
                {
                    return articulationBody;
                }
            }
            parentRaw = parentRaw.parentRaw;
        }
        return null;
    }

    private void Fresh_()
    {
        if (massDirty)
        {
            massDirty = false;
            Px.px_mass(ptr, Def);
        }
    }

    internal override void Enter()
    {
        if (!World.open || World.links.ContainsKey(GetInstanceID()))
        {
            return;
        }
        World.links[GetInstanceID()] = this;
        seen = transform.version;
        (Above()?.root)?.Unmake();
        ArticulationBody[] componentsInChildren = GetComponentsInChildren<ArticulationBody>();
        foreach (ArticulationBody articulationBody in componentsInChildren)
        {
            if (articulationBody != this)
            {
                articulationBody.root?.Unmake();
            }
        }
        Collider[] componentsInChildren2 = GetComponentsInChildren<Collider>();
        foreach (Collider collider in componentsInChildren2)
        {
            if (collider.entered && (object)collider.FindArt() == this)
            {
                collider.Reattach();
            }
        }
    }

    internal override void Leave()
    {
        if (!World.links.Remove(GetInstanceID()))
        {
            return;
        }
        Tree();
        Lost();
        kept = false;
        Collider[] componentsInChildren = GetComponentsInChildren<Collider>(includeInactive: true);
        foreach (Collider collider in componentsInChildren)
        {
            if (collider.entered)
            {
                collider.Reattach();
            }
        }
    }

    internal void Lost()
    {
        ptr = (art = 0);
        root = null;
        tree.Clear();
        cols.Clear();
        if (!World.open)
        {
            kept = false;
            matched = false;
        }
    }

    internal override void Changed()
    {
        P();
        J();
        massDirty = true;
        Tree();
    }

    private void Unmake()
    {
        if (art == 0)
        {
            return;
        }
        nint a = art;
        Px.px_velocity(ptr, out rootV, out rootW);
        foreach (ArticulationBody item2 in tree)
        {
            item2.keepP = item2.Get(0);
            item2.keepV = item2.Get(1);
            item2.kept = true;
        }
        ArticulationBody[] array = tree.ToArray();
        ArticulationBody[] array2 = array;
        foreach (ArticulationBody articulationBody in array2)
        {
            Collider[] array3 = articulationBody.cols.ToArray();
            for (int j = 0; j < array3.Length; j++)
            {
                array3[j].Drop();
            }
            articulationBody.cols.Clear();
        }
        array2 = array;
        foreach (ArticulationBody obj in array2)
        {
            obj.ptr = (obj.art = 0);
            obj.root = null;
        }
        tree.Clear();
        Px.px_art_free(a);
        array2 = array;
        foreach (ArticulationBody item in array2)
        {
            World.waiting.Add(item);
        }
    }

    internal void Build()
    {
        if (!World.open || ptr != 0)
        {
            return;
        }
        ArticulationBody articulationBody = this;
        while (true)
        {
            ArticulationBody articulationBody2 = articulationBody.Above();
            if ((object)articulationBody2 == null)
            {
                break;
            }
            articulationBody = articulationBody2;
        }
        if (articulationBody.ptr != 0)
        {
            articulationBody.Unmake();
        }
        articulationBody.Make();
    }

    private void Make()
    {
        art = Px.px_art();
        if (art == 0)
        {
            return;
        }
        tree.Clear();
        Add(base.transform, null);
        Px.px_art_set(art, still ? 1 : 0, Math.Clamp(solverIterations, 1, 255), Math.Clamp(solverVelocityIterations, 1, 255), sleepThreshold);
        if (tree.Count > 64)
        {
            Debug.LogWarning($"'{name}': an articulation can hold 64 parts, and this one has {tree.Count}", this);
        }
        ArticulationBody[] array = tree.ToArray();
        foreach (ArticulationBody articulationBody in array)
        {
            articulationBody.art = art;
            articulationBody.root = this;
            Transform transform = articulationBody.transform;
            articulationBody.ptr = Px.px_link(art, articulationBody.up?.ptr ?? 0, transform.position, transform.rotation, (ulong)articulationBody.GetInstanceID());
            articulationBody.seen = transform.version;
            if (articulationBody.ptr == 0)
            {
                continue;
            }
            Px.px_link_set(articulationBody.ptr, articulationBody.Def);
            ArticulationBody articulationBody2 = articulationBody.up;
            if ((object)articulationBody2 != null)
            {
                if (articulationBody.match && !articulationBody.matched)
                {
                    Vector3 vector = transform.position + transform.rotation * Vector3.Scale(articulationBody.ap, transform.lossyScale);
                    Quaternion quaternion = Quaternion.Inverse(articulationBody2.transform.rotation);
                    Vector3 vector2 = quaternion * (vector - articulationBody2.transform.position);
                    Vector3 lossyScale = articulationBody2.transform.lossyScale;
                    articulationBody.pp = new Vector3(vector2.x / Nz(lossyScale.x), vector2.y / Nz(lossyScale.y), vector2.z / Nz(lossyScale.z));
                    articulationBody.pr = quaternion * transform.rotation * articulationBody.ar;
                    articulationBody.matched = true;
                }
                Px.px_ajoint(articulationBody.ptr, (int)articulationBody.type, Vector3.Scale(articulationBody.pp, articulationBody2.transform.lossyScale), in articulationBody.pr, Vector3.Scale(articulationBody.ap, transform.lossyScale), in articulationBody.ar, articulationBody.fr, articulationBody.maxJ);
                articulationBody.Axes();
            }
        }
        array = tree.ToArray();
        foreach (ArticulationBody articulationBody3 in array)
        {
            World.waiting.Remove(articulationBody3);
            Collider[] componentsInChildren = articulationBody3.GetComponentsInChildren<Collider>();
            foreach (Collider collider in componentsInChildren)
            {
                if (collider.entered && collider.shape == 0 && (object)collider.FindArt() == articulationBody3)
                {
                    collider.Enter();
                }
            }
            articulationBody3.massDirty = false;
            Px.px_mass(articulationBody3.ptr, articulationBody3.Def);
            articulationBody3.props = (articulationBody3.joint = false);
        }
        Px.px_art_enter(art);
        foreach (ArticulationBody item in tree)
        {
            if (item.kept)
            {
                item.Set(0, item.keepP);
                item.Set(1, item.keepV);
            }
        }
        if (kept && !still)
        {
            Px.px_art_speed(art, in rootV, in rootW);
        }
        void Add(Transform t, ArticulationBody over)
        {
            foreach (Component part in t.gameObject.parts)
            {
                if (part is ArticulationBody articulationBody4 && !part.destroyed && articulationBody4.enabled && part.entered)
                {
                    articulationBody4.up = over;
                    tree.Add(articulationBody4);
                    over = articulationBody4;
                    break;
                }
            }
            foreach (Transform kid in t.kids)
            {
                if (kid.gameObject.activeInHierarchy)
                {
                    Add(kid, over);
                }
            }
        }
    }

    private static float Nz(float v)
    {
        if (!(MathF.Abs(v) < 1E-06f))
        {
            return v;
        }
        return 1f;
    }

    private void Axes()
    {
        switch (type)
        {
        case ArticulationJointType.PrismaticJoint:
        {
            bool flag = lx != ArticulationDofLock.LockedMotion || ly != ArticulationDofLock.LockedMotion || lz != ArticulationDofLock.LockedMotion;
            A(3, flag ? lx : ArticulationDofLock.FreeMotion, in dx);
            A(4, (lx == ArticulationDofLock.LockedMotion && flag) ? ly : ArticulationDofLock.LockedMotion, in dy);
            A(5, (lx == ArticulationDofLock.LockedMotion && ly == ArticulationDofLock.LockedMotion) ? lz : ArticulationDofLock.LockedMotion, in dz);
            break;
        }
        case ArticulationJointType.RevoluteJoint:
            A(0, (tw == ArticulationDofLock.LockedMotion) ? ArticulationDofLock.FreeMotion : tw, in dx);
            break;
        case ArticulationJointType.SphericalJoint:
            A(0, tw, in dx);
            A(1, sy, in dy);
            A(2, sz, in dz);
            break;
        }
        void A(int axis, ArticulationDofLock l, in ArticulationDrive d)
        {
            float num = ((axis < 3) ? ((float)Math.PI / 180f) : 1f);
            int motion = l switch
            {
                ArticulationDofLock.LockedMotion => 0, 
                ArticulationDofLock.LimitedMotion => 1, 
                _ => 2, 
            };
            ArticulationDriveType driveType = d.driveType;
            bool flag2 = driveType == ArticulationDriveType.Target;
            bool flag3 = driveType == ArticulationDriveType.Velocity;
            nint l2 = ptr;
            float lo = d.lowerLimit * num;
            float hi = d.upperLimit * num;
            float num2;
            if (flag3)
            {
                num2 = 0f;
            }
            else
            {
                num2 = (flag2 ? 10000000f : d.stiffness);
            }
            float k = num2;
            float damp;
            if (flag2)
            {
                damp = 100000f;
            }
            else
            {
                damp = (flag3 ? 1000000f : d.damping);
            }
            Px.px_axis(l2, axis, motion, lo, hi, k, damp, d.forceLimit, (driveType == ArticulationDriveType.Acceleration) ? 1 : 0, d.target * num, d.targetVelocity * num);
        }
    }

    internal void Pull()
    {
        if (ptr == 0)
        {
            Build();
            return;
        }
        Transform transform = base.transform;
        if ((object)up == null && transform.version != seen && (object)root == this)
        {
            seen = transform.version;
            Px.px_art_root(art, transform.position, transform.rotation);
        }
    }

    internal void Before()
    {
        if (ptr == 0)
        {
            return;
        }
        Fresh_();
        if (props)
        {
            props = false;
            Px.px_link_set(ptr, Def);
            if ((object)root == this)
            {
                Px.px_art_set(art, still ? 1 : 0, Math.Clamp(solverIterations, 1, 255), Math.Clamp(solverVelocityIterations, 1, 255), sleepThreshold);
            }
            WakeUp();
        }
        if (joint)
        {
            joint = false;
            if ((object)up != null)
            {
                Px.px_ajoint(ptr, (int)type, Vector3.Scale(pp, up.transform.lossyScale), in pr, Vector3.Scale(ap, transform.lossyScale), in ar, fr, maxJ);
                Axes();
                WakeUp();
            }
        }
    }

    internal void Push(Vector3 p, Quaternion q)
    {
        Transform transform = base.transform;
        transform.SetPositionAndRotation(p, q);
        seen = transform.version;
    }

    private unsafe ArticulationReducedSpace Get(int what)
    {
        if (this.ptr == 0)
        {
            return default;
        }
        float* ptr = stackalloc float[3];
        int num = Px.px_dof_get(art, this.ptr, what, ptr);
        ArticulationReducedSpace result = new ArticulationReducedSpace(*ptr, (num > 1) ? ptr[1] : 0f, (num > 2) ? ptr[2] : 0f);
        result.dofCount = num;
        return result;
    }

    private unsafe void Set(int what, ArticulationReducedSpace v, int add = 0)
    {
        if (this.ptr != 0 && v.dofCount >= 1)
        {
            float* ptr = stackalloc float[3];
            for (int i = 0; i < 3; i++)
            {
                ptr[i] = v[i];
            }
            Px.px_dof_set(art, this.ptr, what, ptr, add);
        }
    }

    public void AddJointForce(ArticulationReducedSpace f)
    {
        if (Live)
        {
            Set(3, f, 1);
        }
    }

    public Vector3 GetPointVelocity(Vector3 worldPoint)
    {
        return linearVelocity + Vector3.Cross(angularVelocity, worldPoint - worldCenterOfMass);
    }

    public Vector3 GetRelativePointVelocity(Vector3 relativePoint)
    {
        return GetPointVelocity(transform.TransformPoint(relativePoint));
    }

    public void AddForce(Vector3 force, ForceMode mode = ForceMode.Force)
    {
        if (Live)
        {
            Px.px_force(ptr, in force, (int)mode);
        }
    }

    public void AddRelativeForce(Vector3 force, ForceMode mode = ForceMode.Force)
    {
        AddForce(transform.rotation * force, mode);
    }

    public void AddTorque(Vector3 torque, ForceMode mode = ForceMode.Force)
    {
        if (Live)
        {
            Px.px_torque(ptr, in torque, (int)mode);
        }
    }

    public void AddRelativeTorque(Vector3 torque, ForceMode mode = ForceMode.Force)
    {
        AddTorque(transform.rotation * torque, mode);
    }

    public void AddForceAtPosition(Vector3 force, Vector3 position, ForceMode mode = ForceMode.Force)
    {
        if (Live)
        {
            Px.px_force_at(ptr, in force, in position, (int)mode);
        }
    }

    public void TeleportRoot(Vector3 position, Quaternion rotation)
    {
        if (Live && (object)root == this)
        {
            Px.px_art_root(art, in position, in rotation);
            Push(position, rotation);
        }
    }

    public void Sleep()
    {
        if (Live)
        {
            Px.px_art_sleep(art, 1);
        }
    }

    public void WakeUp()
    {
        if (ptr != 0)
        {
            Px.px_art_sleep(art, 0);
        }
    }

    public bool IsSleeping()
    {
        if (Live)
        {
            return Px.px_art_sleeping(art) == 1;
        }
        return false;
    }

    public void SnapAnchorToClosestContact()
    {
        ArticulationBody articulationBody = Above();
        if ((object)articulationBody == null)
        {
            return;
        }
        Vector3 p = transform.position;
        Collider[] componentsInChildren = articulationBody.GetComponentsInChildren<Collider>();
        foreach (Collider collider in componentsInChildren)
        {
            if ((object)collider.FindArt() == articulationBody)
            {
                p = collider.ClosestPoint(p);
                break;
            }
        }
        anchorPosition = transform.InverseTransformPoint(p);
    }

    internal void Draw()
    {
        Transform transform = base.transform;
        if ((object)Above() == null)
        {
            return;
        }
        Vector3 c = transform.TransformPoint(ap);
        Quaternion quaternion = transform.rotation * ar;
        float s = 0.3f;
        Vector3 vector = quaternion * Vector3.right;
        Vector3 vector2 = quaternion * Vector3.up;
        Vector3 vector3 = quaternion * Vector3.forward;
        if (type == ArticulationJointType.PrismaticJoint)
        {
            Vector3 d;
            if (lx != ArticulationDofLock.LockedMotion || (ly == ArticulationDofLock.LockedMotion && lz == ArticulationDofLock.LockedMotion))
            {
                d = vector;
            }
            else
            {
                d = ((ly != ArticulationDofLock.LockedMotion) ? vector2 : vector3);
            }
            Line(d, new Color(0.4f, 1f, 0.5f));
        }
        else if (type == ArticulationJointType.RevoluteJoint)
        {
            Line(vector, new Color(1f, 0.6f, 0.2f));
            Gizmos.DrawCircle(c, vector, s * 0.8f, 32);
        }
        else if (type == ArticulationJointType.SphericalJoint)
        {
            Line(vector, Color.red);
            Line(vector2, Color.green);
            Line(vector3, new Color(0.3f, 0.5f, 1f));
            Gizmos.color = new Color(1f, 0.6f, 0.2f);
            Gizmos.DrawWireSphere(c, s * 0.5f);
        }
        else
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f);
            Gizmos.DrawWireCube(c, Vector3.one * s * 0.4f);
        }
        void Line(Vector3 vector4, Color k)
        {
            Gizmos.color = k;
            Gizmos.DrawLine(c - vector4 * s, c + vector4 * s);
        }
    }
}

public enum AnisotropicFiltering
{
    Disable,
    Enable,
    ForceEnable
}

[Serializable]
public sealed partial class GUISkin : ScriptableObject
{
    public Font font;

    public GUIStyle label;

    public GUIStyle box;

    public GUIStyle button;

    public GUIStyle toggle;

    public GUIStyle textField;

    public GUIStyle textArea;

    public GUIStyle window;

    public GUIStyle horizontalSlider;

    public GUIStyle horizontalSliderThumb;

    public GUIStyle verticalSlider;

    public GUIStyle verticalSliderThumb;

    public GUIStyle horizontalScrollbar;

    public GUIStyle verticalScrollbar;

    public GUIStyle scrollView;

    public GUIStyle[] customStyles = Array.Empty<GUIStyle>();

    public GUIStyle GetStyle(string styleName)
    {
        return FindStyle(styleName) ?? GUIStyle.none;
    }

    public GUIStyle FindStyle(string styleName)
    {
        return customStyles.FirstOrDefault((GUIStyle s) => s.name == styleName) ?? new GUIStyle[14]
        {
            label, box, button, toggle, textField, textArea, window, horizontalSlider, horizontalSliderThumb, verticalSlider,
            verticalSliderThumb, horizontalScrollbar, verticalScrollbar, scrollView
        }.FirstOrDefault((GUIStyle s) => string.Equals(s?.name, styleName, StringComparison.OrdinalIgnoreCase));
    }

    internal static GUISkin Plain()
    {
        GUISkin gUISkin = ScriptableObject.CreateInstance<GUISkin>();
        gUISkin.label = S("label", default, default, default, 2, TextAnchor.UpperLeft);
        gUISkin.label.wordWrap = true;
        gUISkin.box = S("box", g(0.1f, 0.6f), g(0.1f, 0.6f), g(0.1f, 0.6f), 6, TextAnchor.UpperCenter);
        gUISkin.button = S("button", g(0.22f, 0.92f), g(0.3f, 0.95f), g(0.42f), 8, TextAnchor.MiddleCenter);
        gUISkin.button.onNormal.back = new Color(0.16f, 0.42f, 0.7f);
        gUISkin.toggle = S("toggle", default, default, default, 2, TextAnchor.MiddleLeft);
        gUISkin.toggle.padding.left = 20;
        gUISkin.textField = S("textfield", g(0.07f, 0.9f), g(0.1f, 0.9f), g(0.07f, 0.9f), 5, TextAnchor.MiddleLeft);
        gUISkin.textField.focused.back = new Color(0.08f, 0.15f, 0.25f, 0.95f);
        gUISkin.textArea = new GUIStyle(gUISkin.textField)
        {
            name = "textarea",
            alignment = TextAnchor.UpperLeft,
            wordWrap = true
        };
        gUISkin.window = S("window", g(0.13f, 0.94f), g(0.13f, 0.94f), g(0.13f, 0.94f), 8, TextAnchor.UpperCenter);
        gUISkin.window.padding.top = 22;
        gUISkin.window.contentOffset = new Vector2(0f, -18f);
        gUISkin.horizontalSlider = S("horizontalslider", g(0.08f, 0.9f), g(0.08f, 0.9f), g(0.08f, 0.9f), 0, TextAnchor.UpperLeft);
        gUISkin.horizontalSlider.fixedHeight = 12f;
        gUISkin.horizontalSliderThumb = S("horizontalsliderthumb", g(0.7f), g(0.85f), Color.white, 0, TextAnchor.UpperLeft);
        gUISkin.horizontalSliderThumb.fixedWidth = 12f;
        gUISkin.verticalSlider = new GUIStyle(gUISkin.horizontalSlider)
        {
            name = "verticalslider",
            fixedHeight = 0f,
            fixedWidth = 12f,
            stretchHeight = true
        };
        gUISkin.verticalSliderThumb = new GUIStyle(gUISkin.horizontalSliderThumb)
        {
            name = "verticalsliderthumb",
            fixedWidth = 0f,
            fixedHeight = 12f
        };
        gUISkin.horizontalScrollbar = new GUIStyle(gUISkin.horizontalSlider)
        {
            name = "horizontalscrollbar",
            fixedHeight = 15f
        };
        gUISkin.verticalScrollbar = new GUIStyle(gUISkin.verticalSlider)
        {
            name = "verticalscrollbar",
            fixedWidth = 15f
        };
        gUISkin.scrollView = S("scrollview", default, default, default, 0, TextAnchor.UpperLeft);
        return gUISkin;
        static GUIStyle S(string n, Color back, Color hot, Color down, int pad, TextAnchor a, int margin = 4)
        {
            GUIStyle gUIStyle = new GUIStyle
            {
                name = n,
                alignment = a,
                padding = new RectOffset(pad, pad, Math.Max(2, pad / 2), Math.Max(2, pad / 2)),
                margin = new RectOffset(margin, margin, margin, margin)
            };
            gUIStyle.normal.back = (gUIStyle.focused.back = (gUIStyle.onNormal.back = back));
            gUIStyle.hover.back = hot;
            gUIStyle.active.back = (gUIStyle.onActive.back = down);
            return gUIStyle;
        }
        static Color g(float v, float a = 1f)
        {
            return new Color(v, v, v, a);
        }
    }
}

public abstract class PropertyAttribute : Attribute
{
    public int order { get; set; }

    public bool applyToCollection { get; }

    protected PropertyAttribute()
    {
    }

    protected PropertyAttribute(bool applyToCollection)
    {
        this.applyToCollection = applyToCollection;
    }
}
