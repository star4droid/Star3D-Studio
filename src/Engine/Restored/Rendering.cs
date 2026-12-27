using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Collections;

namespace Star3D.Rendering;

public enum BuiltinRenderTextureType
{
    CameraTarget = 2,
    CurrentActive = 1,
    None = 0
}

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

public sealed class CommandBuffer : IDisposable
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

    public void DrawMesh(Mesh mesh, Matrix4x4 m, Material mat, int sub = 0, int pass = -1, MaterialPropertyBlock b = null)
    {
        b = b?.Copy();
        todo.Add((Ctx c) =>
        {
            Material material = mat;
            if (b != null)
            {
                material = mat.Twin(null);
                b.On(material);
            }
            RenderPipeline.Do(c, mesh, sub, new Matrix4x4[1] { m }, material);
        });
    }

    public void DrawMeshInstanced(Mesh mesh, int sub, Material mat, int pass, Matrix4x4[] m, int count = -1)
    {
        m = m[..((count < 0) ? m.Length : count)];
        todo.Add((Ctx c) =>
        {
            RenderPipeline.Do(c, mesh, sub, m, mat);
        });
    }

    public void DrawRenderer(Renderer r, Material mat, int sub = 0, int pass = -1)
    {
        todo.Add((Ctx c) =>
        {
            if (r != null)
            {
                Mesh drawMesh = r.DrawMesh;
                if ((object)drawMesh != null)
                {
                    RenderPipeline.Do(c, drawMesh, sub, new Matrix4x4[1] { r.transform.localToWorldMatrix }, mat);
                }
            }
        });
    }

    public void GetTemporaryRT(int id, int w, int h, int depth = 0, FilterMode f = FilterMode.Point, RenderTextureFormat fm = RenderTextureFormat.ARGB32)
    {
        todo.Add((Ctx c) =>
        {
            if (c.temps.Remove(id, out var value))
            {
                RenderTexture.ReleaseTemporary(value);
            }
            RenderTexture temporary = RenderTexture.GetTemporary((w < 0) ? (c.home.Item4 / -w) : w, (h < 0) ? (c.home.Item5 / -h) : h, depth, fm);
            temporary.filterMode = f;
            c.temps[id] = temporary;
            Shader.SetGlobalTexture(Shader.NameOf(id), temporary);
        });
    }

    public void ReleaseTemporaryRT(int id)
    {
        todo.Add((Ctx c) =>
        {
            if (c.temps.Remove(id, out var value))
            {
                RenderTexture.ReleaseTemporary(value);
            }
        });
    }

    public void SetRenderTarget(RenderTargetIdentifier t)
    {
        todo.Add((Ctx c) =>
        {
            Aim(c, t);
        });
    }

    public void ClearRenderTarget(bool depth, bool color, Color back)
    {
        todo.Add((Ctx c) =>
        {
            GL.BindFbo(c.fbo);
            GL.Viewport(c.x, c.y, c.w, c.h);
            GL.Enable(3089);
            GL.Scissor(c.x, c.y, c.w, c.h);
            GL.DepthMask(on: true);
            GL.ClearSome(depth, color, back);
            GL.Enable(3089, on: false);
        });
    }

    public void Blit(RenderTargetIdentifier a, RenderTargetIdentifier b)
    {
        Blit(a, b, null);
    }

    public void Blit(RenderTargetIdentifier a, RenderTargetIdentifier b, Material mat, int pass = -1)
    {
        todo.Add((Ctx c) =>
        {
            RenderTexture renderTexture = null;
            Texture texture = Tex(c, a);
            if (texture == null)
            {
                renderTexture = RenderTexture.GetTemporary(c.home.Item4, c.home.Item5);
                GL.BindFbo(renderTexture.Fbo(), 36009);
                GL.BindFbo(c.home.Item1, 36008);
                GL.Enable(3089, on: false);
                GL.BlitFrom(c.home.Item2, c.home.Item3, c.home.Item4, c.home.Item5);
                texture = renderTexture;
            }
            if (Tex(c, b) is RenderTexture dst)
            {
                Graphics.Blit(texture, dst, mat);
            }
            else
            {
                RenderTexture temporary = RenderTexture.GetTemporary(c.home.Item4, c.home.Item5);
                Graphics.Blit(texture, temporary, mat);
                GL.BindFbo(temporary.Fbo(), 36008);
                GL.BindFbo(c.home.Item1, 36009);
                GL.Enable(3089, on: false);
                GL.BlitTo(c.home.Item4, c.home.Item5, c.home.Item2, c.home.Item3);
                RenderTexture.ReleaseTemporary(temporary);
            }
            if (renderTexture != null)
            {
                RenderTexture.ReleaseTemporary(renderTexture);
            }
            Aim(c, b);
        });
    }

    public void SetGlobalFloat(string n, float v)
    {
        todo.Add((Ctx _) =>
        {
            Shader.SetGlobalFloat(n, v);
        });
    }

    public void SetGlobalInt(string n, int v)
    {
        SetGlobalFloat(n, v);
    }

    public void SetGlobalColor(string n, Color v)
    {
        todo.Add((Ctx _) =>
        {
            Shader.SetGlobalColor(n, v);
        });
    }

    public void SetGlobalVector(string n, Vector4 v)
    {
        todo.Add((Ctx _) =>
        {
            Shader.SetGlobalVector(n, v);
        });
    }

    public void SetGlobalTexture(string n, RenderTargetIdentifier v)
    {
        todo.Add((Ctx c) =>
        {
            Shader.SetGlobalTexture(n, Tex(c, v));
        });
    }

    public void SetGlobalFloat(int n, float v)
    {
        SetGlobalFloat(Shader.NameOf(n), v);
    }

    public void SetGlobalColor(int n, Color v)
    {
        SetGlobalColor(Shader.NameOf(n), v);
    }

    public void SetGlobalVector(int n, Vector4 v)
    {
        SetGlobalVector(Shader.NameOf(n), v);
    }

    public void SetGlobalTexture(int n, RenderTargetIdentifier v)
    {
        SetGlobalTexture(Shader.NameOf(n), v);
    }

    public void SetViewport(Rect r)
    {
        todo.Add((Ctx c) =>
        {
            c.x = (int)r.x;
            c.y = (int)r.y;
            c.w = (int)r.width;
            c.h = (int)r.height;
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

    public void BeginSample(string n)
    {
        todo.Add((Ctx _) =>
        {
            Profiler.Begin(n);
        });
    }

    public void EndSample(string n)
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

[Serializable]
public sealed class ColorLookup : VolumeComponent
{
    [Tooltip("A strip of N tiles of N x N, such as 1024 x 32")]
    public Texture2D texture;

    [Range(0f, 1f)]
    public float contribution = 1f;

    internal override void Neutral()
    {
        contribution = 0f;
    }
}

public readonly struct RenderTargetIdentifier
{
    internal readonly int id;

    internal readonly Texture tex;

    public RenderTargetIdentifier(int i)
    {
        id = i;
        tex = null;
    }

    public RenderTargetIdentifier(Texture t)
    {
        tex = t;
        id = 0;
    }

    public RenderTargetIdentifier(BuiltinRenderTextureType b)
    {
        id = 0 - b;
        tex = null;
    }

    public RenderTargetIdentifier(string n)
        : this(Shader.PropertyToID(n))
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

public static class AsyncGPUReadback
{
    public static AsyncGPUReadbackRequest Request(Texture t, int mip = 0, Action<AsyncGPUReadbackRequest> done = null)
    {
        byte[] d = null;
        if (t is RenderTexture renderTexture)
        {
            RenderTexture active = RenderTexture.active;
            RenderTexture.active = renderTexture;
            d = RenderPipeline.Read(0, 0, renderTexture.width, renderTexture.height);
            RenderTexture.active = active;
        }
        else if (t is Texture2D texture2D)
        {
            d = (byte[])texture2D.Raw.Clone();
        }
        AsyncGPUReadbackRequest q = new AsyncGPUReadbackRequest
        {
            d = d,
            width = (t?.width ?? 0),
            height = (t?.height ?? 0)
        };
        if (done != null)
        {
            Host.later.Enqueue(() =>
            {
                done(q);
            });
        }
        return q;
    }
}

[Serializable]
public sealed class PaniniProjection : VolumeComponent
{
    [Range(0f, 1f)]
    public float distance = 0.5f;

    [Range(0f, 1f)]
    public float cropToFit = 1f;

    internal override void Neutral()
    {
        distance = 0f;
    }
}

public struct AsyncGPUReadbackRequest
{
    internal byte[] d;

    public readonly bool done => true;

    public readonly bool hasError => d == null;

    public int width { get; internal set; }

    public int height { get; internal set; }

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
