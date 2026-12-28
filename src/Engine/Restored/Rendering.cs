using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Collections;

namespace Star3D.Rendering;

public enum BuiltinRenderTextureType
{
    CameraTarget = 2,
    CurrentActive = 1,
    None = 0, PropertyName = -4, BufferPtr = -3, RenderTexture = -2, BindableTexture = -1, Depth = 3, DepthNormals = 4, ResolvedDepth = 5, PrepassNormalsSpec = 7, PrepassLight = 8, PrepassLightSpec = 9, GBuffer0 = 10, GBuffer1 = 11, GBuffer2 = 12, GBuffer3 = 13, Reflections = 14, MotionVectors = 15, GBuffer4 = 16, GBuffer5 = 17, GBuffer6 = 18, GBuffer7 = 19 }

[Serializable]
public sealed class ScreenSpaceReflection : VolumeComponent
{
    [Range(0f, 1f)]
    public float intensity = 1f;

    [Range(8f, 96f)]
    public int steps = 40;

    [Min(0.1f)]
    public float maxDistance = 30f;

    [Range(0.01f, 2f)]
    public float thickness = 0.3f;

    [Range(0f, 1f)]
    [Tooltip("Fades reflections near the edges of the screen")]
    public float edgeFade = 0.2f;

    internal override void Neutral()
    {
        intensity = 0f;
    }
}

public sealed partial class CommandBuffer : IDisposable
{
    internal sealed class Ctx
    {
        public Matrix4x4 vp;

        public int fbo;

        public int x;

        public int y;

        public int w;

        public int h;

        public (int, int, int, int, int) home;

        public readonly Dictionary<int, RenderTexture> temps = new Dictionary<int, RenderTexture>();

        public Matrix4x4 view = Matrix4x4.identity;

        public Matrix4x4 proj = Matrix4x4.identity;
    }

    internal readonly List<Action<Ctx>> todo = new List<Action<Ctx>>();

    public string name { get; set; } = "";

    public int sizeInBytes => todo.Count * 16;

    public void Clear()
    {
        todo.Clear();
    }

    public void Dispose()
    {
        Clear();
    }

    public void Release()
    {
        Clear();
    }

    private static void Aim(Ctx c, RenderTargetIdentifier t)
    {
        if (!(Tex(c, t) is RenderTexture renderTexture))
        {
            (c.fbo, c.x, c.y, c.w, c.h) = c.home;
        }
        else
        {
            c.fbo = renderTexture.Fbo();
            c.x = (c.y = 0);
            c.w = renderTexture.width;
            c.h = renderTexture.height;
        }
    }

    private static Texture Tex(Ctx c, RenderTargetIdentifier t)
    {
        if ((object)t.tex == null)
        {
            if (t.id <= 0)
            {
                return null;
            }
            return c.temps.GetValueOrDefault(t.id);
        }
        return t.tex;
    }

    public void DrawMesh(Mesh mesh, Matrix4x4 matrix, Material mat, int submeshIndex = 0, int shaderPass = -1, MaterialPropertyBlock properties = null)
    {
        properties = properties?.Copy();
        todo.Add((Ctx c) =>
        {
            Material material = mat;
            if (properties != null)
            {
                material = mat.Twin(null);
                properties.On(material);
            }
            RenderPipeline.Do(c, mesh, submeshIndex, new Matrix4x4[1] { matrix }, material);
        });
    }

    public void DrawMeshInstanced(Mesh mesh, int submeshIndex, Material material, int shaderPass, Matrix4x4[] matrices, int count = -1)
    {
        matrices = matrices[..((count < 0) ? matrices.Length : count)];
        todo.Add((Ctx c) =>
        {
            RenderPipeline.Do(c, mesh, submeshIndex, matrices, material);
        });
    }

    public void DrawRenderer(Renderer renderer, Material material, int submeshIndex = 0, int shaderPass = -1)
    {
        todo.Add((Ctx c) =>
        {
            if (renderer != null)
            {
                Mesh drawMesh = renderer.DrawMesh;
                if ((object)drawMesh != null)
                {
                    RenderPipeline.Do(c, drawMesh, submeshIndex, new Matrix4x4[1] { renderer.transform.localToWorldMatrix }, material);
                }
            }
        });
    }

    public void GetTemporaryRT(int nameID, int width, int height, int depthBuffer = 0, FilterMode filter = FilterMode.Point, RenderTextureFormat format = RenderTextureFormat.ARGB32)
    {
        todo.Add((Ctx c) =>
        {
            if (c.temps.Remove(nameID, out var value))
            {
                RenderTexture.ReleaseTemporary(value);
            }
            RenderTexture temporary = RenderTexture.GetTemporary((width < 0) ? (c.home.Item4 / -width) : width, (height < 0) ? (c.home.Item5 / -height) : height, depthBuffer, format);
            temporary.filterMode = filter;
            c.temps[nameID] = temporary;
            Shader.SetGlobalTexture(Shader.NameOf(nameID), temporary);
        });
    }

    public void ReleaseTemporaryRT(int nameID)
    {
        todo.Add((Ctx c) =>
        {
            if (c.temps.Remove(nameID, out var value))
            {
                RenderTexture.ReleaseTemporary(value);
            }
        });
    }

    public void SetRenderTarget(RenderTargetIdentifier rt)
    {
        todo.Add((Ctx c) =>
        {
            Aim(c, rt);
        });
    }

    public void ClearRenderTarget(bool clearDepth, bool clearColor, Color backgroundColor)
    {
        todo.Add((Ctx c) =>
        {
            GL.BindFbo(c.fbo);
            GL.Viewport(c.x, c.y, c.w, c.h);
            GL.Enable(3089);
            GL.Scissor(c.x, c.y, c.w, c.h);
            GL.DepthMask(on: true);
            GL.ClearSome(clearDepth, clearColor, backgroundColor);
            GL.Enable(3089, on: false);
        });
    }

    public void Blit(RenderTargetIdentifier source, RenderTargetIdentifier dest)
    {
        Blit(source, dest, null);
    }

    public void Blit(RenderTargetIdentifier source, RenderTargetIdentifier dest, Material mat, int pass = -1)
    {
        todo.Add((Ctx c) =>
        {
            RenderTexture renderTexture = null;
            Texture texture = Tex(c, source);
            if (texture == null)
            {
                texture = renderTexture = Home(c);
            }
            if (Tex(c, dest) is RenderTexture dst)
            {
                Graphics.Blit(texture, dst, mat);
            }
            else
            {
                if (mat != null) RenderPipeline.Cover(mat, texture, c.home.Item1, c.home.Item2, c.home.Item3, c.home.Item4, c.home.Item5);
                else RenderPipeline.Paint(texture, c.home.Item1, c.home.Item2, c.home.Item3, c.home.Item4, c.home.Item5);
            }
            if (renderTexture != null)
            {
                RenderTexture.ReleaseTemporary(renderTexture);
            }
            Aim(c, dest);
        });
    }

    public void SetGlobalFloat(string name, float value)
    {
        todo.Add((Ctx _) =>
        {
            Shader.SetGlobalFloat(name, value);
        });
    }

    public void SetGlobalInt(string name, int value)
    {
        SetGlobalFloat(name, value);
    }

    public void SetGlobalColor(string name, Color value)
    {
        todo.Add((Ctx _) =>
        {
            Shader.SetGlobalColor(name, value);
        });
    }

    public void SetGlobalVector(string name, Vector4 value)
    {
        todo.Add((Ctx _) =>
        {
            Shader.SetGlobalVector(name, value);
        });
    }

    public void SetGlobalTexture(string name, RenderTargetIdentifier value)
    {
        todo.Add((Ctx c) =>
        {
            Shader.SetGlobalTexture(name, Tex(c, value));
        });
    }

    public void SetGlobalFloat(int nameID, float value)
    {
        SetGlobalFloat(Shader.NameOf(nameID), value);
    }

    public void SetGlobalColor(int nameID, Color value)
    {
        SetGlobalColor(Shader.NameOf(nameID), value);
    }

    public void SetGlobalVector(int nameID, Vector4 value)
    {
        SetGlobalVector(Shader.NameOf(nameID), value);
    }

    public void SetGlobalTexture(int nameID, RenderTargetIdentifier value)
    {
        SetGlobalTexture(Shader.NameOf(nameID), value);
    }

    public void SetViewport(Rect pixelRect)
    {
        todo.Add((Ctx c) =>
        {
            c.x = (int)pixelRect.x;
            c.y = (int)pixelRect.y;
            c.w = (int)pixelRect.width;
            c.h = (int)pixelRect.height;
        });
    }

    public void SetViewProjectionMatrices(Matrix4x4 v, Matrix4x4 p)
    {
        todo.Add((Ctx c) =>
        {
            c.view = v;
            c.proj = p;
            c.vp = p * v;
        });
    }

    public void SetViewMatrix(Matrix4x4 v)
    {
        todo.Add((Ctx c) =>
        {
            c.view = v;
            c.vp = c.proj * v;
        });
    }

    public void SetProjectionMatrix(Matrix4x4 p)
    {
        todo.Add((Ctx c) =>
        {
            c.proj = p;
            c.vp = p * c.view;
        });
    }

    public void BeginSample(string name)
    {
        todo.Add((Ctx _) =>
        {
            Profiler.Begin(name);
        });
    }

    public void EndSample(string name)
    {
        todo.Add((Ctx _) =>
        {
            Profiler.End();
        });
    }

    public void IssueAction(Action a)
    {
        todo.Add((Ctx _) =>
        {
            a();
        });
    }
}



public readonly struct RenderTargetIdentifier
{
    internal readonly int id;

    internal readonly Texture tex;

    public RenderTargetIdentifier(int nameID)
    {
        id = nameID;
        tex = null;
    }

    public RenderTargetIdentifier(Texture t)
    {
        tex = t;
        id = 0;
    }

    public RenderTargetIdentifier(BuiltinRenderTextureType type)
    {
        id = 0 - type;
        tex = null;
    }

    public RenderTargetIdentifier(string name)
        : this(Shader.PropertyToID(name))
    {
    }

    public static implicit operator RenderTargetIdentifier(int i)
    {
        return new RenderTargetIdentifier(i);
    }

    public static implicit operator RenderTargetIdentifier(Texture t)
    {
        return new RenderTargetIdentifier(t);
    }

    public static implicit operator RenderTargetIdentifier(BuiltinRenderTextureType b)
    {
        return new RenderTargetIdentifier(b);
    }

    public static implicit operator RenderTargetIdentifier(string n)
    {
        return new RenderTargetIdentifier(n);
    }
}

public enum CameraEvent
{
    BeforeDepthTexture,
    AfterDepthTexture,
    BeforeForwardOpaque,
    AfterForwardOpaque,
    BeforeSkybox,
    AfterSkybox,
    BeforeForwardAlpha,
    AfterForwardAlpha,
    BeforeImageEffects,
    AfterImageEffects,
    AfterEverything
}

public static partial class AsyncGPUReadback
{
    public static AsyncGPUReadbackRequest Request(Texture src, int mipIndex = 0, Action<AsyncGPUReadbackRequest> callback = null)
    {
        byte[] d = null;
        if (src is RenderTexture renderTexture)
        {
            RenderTexture active = RenderTexture.active;
            RenderTexture.active = renderTexture;
            d = RenderPipeline.Read(0, 0, renderTexture.width, renderTexture.height);
            RenderTexture.active = active;
        }
        else if (src is Texture2D texture2D)
        {
            d = (byte[])texture2D.Raw.Clone();
        }
        AsyncGPUReadbackRequest q = new AsyncGPUReadbackRequest
        {
            d = d,
            width = (src?.width ?? 0),
            height = (src?.height ?? 0)
        };
        if (callback != null)
        {
            Host.later.Enqueue(() =>
            {
                callback(q);
            });
        }
        return q;
    }
}



public struct AsyncGPUReadbackRequest
{
    internal byte[] d;

    public readonly bool done => true;

    public readonly bool hasError => d == null;

    public int width { get; internal set; }

    public int height { get; internal set; }

    public readonly int layerCount => 1; public readonly int layerDataSize => d?.Length ?? 0; public readonly int depth => 1; public bool forcePlayerLoopUpdate { get; set; }

    public readonly NativeArray<T> GetData<T>(int layer = 0) where T : struct
    {
        return new NativeArray<T>(MemoryMarshal.Cast<byte, T>((Span<byte>)d).ToArray(), Allocator.Temp);
    }

    public readonly void WaitForCompletion()
    {
    }

    public readonly void Update()
    {
    }
}
