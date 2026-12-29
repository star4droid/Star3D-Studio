using System.Runtime.InteropServices; using System.Text; using System; using System.Collections.Generic;
namespace Star3D;
/// The OpenGL ES 3.0 calls the renderer uses, loaded from whatever context is current.
public static unsafe partial class GL {
    public const int TRIANGLES = 4, LINES = 1, FLOAT = 0x1406, UBYTE = 0x1401, UINT = 0x1405, USHORT = 0x1403, ARRAY = 0x8892, ELEMENT = 0x8893, UNIFORM = 0x8A11, STATIC = 0x88E4, STREAM = 0x88E0, DEPTH_TEST = 0xB71, BLEND = 0xBE2, CULL = 0xB44, SCISSOR = 0xC11, POLY_OFFSET = 0x8037, TEX2D = 0xDE1, TEX0 = 0x84C0, FBO = 0x8D40, RBO = 0x8D41, COLOR0 = 0x8CE0, DEPTH_ATT = 0x8D00, RGBA = 0x1908, RGBA8 = 0x8058, SRGB8A8 = 0x8C43, DEPTH24 = 0x81A6, DEPTH_COMP = 0x1902, READ_FBO = 0x8CA8, DRAW_FBO = 0x8CA9;
    static delegate* unmanaged<int, void> enable, disable, depthFunc, cullFace, activeTexture, bindVao, useProgram, compileShader, linkProgram, deleteProgram, deleteShader, genMip, blendEq; static delegate* unmanaged<void> finish; public static void Finish() { if (finish != null) finish(); } static delegate* unmanaged<byte, void> depthMask; static delegate* unmanaged<int, int, int, int, int, int, int, int, void*, void> texSub; static delegate* unmanaged<int, int, void> blendFunc, bindBuffer, bindTexture, attachShader, bindFbo, bindRbo, attribDivisor; static delegate* unmanaged<int, int, int, int, void> viewport, scissor, blendSep; static delegate* unmanaged<int, void> clear; static delegate* unmanaged<float, float, float, float, void> clearColor; static delegate* unmanaged<int, int*, void> genBuffers, genVaos, genTextures, genFbos, genRbos, delBuffers, delVaos, delTextures, delFbos, delRbos, getInteger; static delegate* unmanaged<int, nint, void*, int, void> bufferData; static delegate* unmanaged<int, nint, nint, void*, void> bufferSub; static delegate* unmanaged<int, void> enableAttrib, disableAttrib; static delegate* unmanaged<int, int, int, byte, int, nint, void> attribPtr; static delegate* unmanaged<int, int, int, int, nint, void> attribIPtr; static delegate* unmanaged<int, int> createShader; static delegate* unmanaged<int> createProgram, getError; static delegate* unmanaged<int, int, byte**, int*, void> shaderSource; static delegate* unmanaged<int, int, int*, void> getShaderiv, getProgramiv; static delegate* unmanaged<int, int, int*, byte*, void> shaderLog, programLog; static delegate* unmanaged<int, byte*, int> uniformLoc, attribLoc; static delegate* unmanaged<int, int, void> uniform1i; static delegate* unmanaged<int, float, void> uniform1f; static delegate* unmanaged<int, int, float*, void> uniform2fv, uniform3fv, uniform4fv, uniform1fv; static delegate* unmanaged<int, int, byte, float*, void> uniformM4; static delegate* unmanaged<int, int, int, nint, void> drawElements; static delegate* unmanaged<int, int, int, nint, int, void> drawElementsInst; static delegate* unmanaged<int, int, int, void> drawArrays, texParam; static delegate* unmanaged<int, int, int, int, int, int, int, int, void*, void> texImage; static delegate* unmanaged<int, int, int, int, int, void> fboTex; static delegate* unmanaged<int, int, int, int, void> fboRb, rbStorage; static delegate* unmanaged<int, int, int, int, int, void> rbStorageMs; static delegate* unmanaged<int, int> checkFbo; static delegate* unmanaged<float, float, void> polyOffset; static delegate* unmanaged<int, int, int, int, int, int, int, int, int, int, void> blit; static delegate* unmanaged<int, int, int, int, int, int, void*, void> readPixels; static delegate* unmanaged<int, byte*> getString; static delegate* unmanaged<int, int*, void> drawBuffers; static delegate* unmanaged<int, int, int*, void> invalidate;
    /// Goes up with every new context. Anything created under an older number no longer exists on the GPU.
    public static int epoch { get; private set; } public static string renderer { get; private set; } = ""; public static string version { get; private set; } = ""; public static int maxSamples; public static bool es;
    public static void TexPart(int x, int y, int w, int h, int fmt, int type, ReadOnlySpan<byte> d) { fixed (byte* p = d) texSub(TEX2D, 0, x, y, w, h, fmt, type, p); }
    static delegate* unmanaged<int, int, int, int, int, int, int, int, int, void*, void> tex3; static delegate* unmanaged<int, int, int, int, int, int, int, int, int, int, void*, void> texSub3; static delegate* unmanaged<int, int, int, int, int, int, int, int, void*, void> pack3; /// Packed layers of one size.
    public static void LayersPacked(int level, int fmt, int w, int h, int n, ReadOnlySpan<byte> d) { fixed (byte* p = d) pack3(ARRAY2D, level, fmt, w, h, n, 0, d.Length, p); } public const int ARRAY2D = 0x8C1A; public static void TexArray(int w, int h, int n, int ifmt) => tex3(ARRAY2D, 0, ifmt, w, h, n, 0, RGBA, UBYTE, null); public static void TexLayer(int i, int w, int h, ReadOnlySpan<byte> d) { fixed (byte* p = d) texSub3(ARRAY2D, 0, 0, 0, i, w, h, 1, RGBA, UBYTE, p); }
    public unsafe static void Load(Func<string, nint> get)
{
    finder = get;
    LoadMore(get);
    pack3 = (delegate* unmanaged<int, int, int, int, int, int, int, int, void*, void>)G("CompressedTexImage3D");
    packTex = (delegate* unmanaged<int, int, int, int, int, int, int, void*, void>)G("CompressedTexImage2D");
    tex3 = (delegate* unmanaged<int, int, int, int, int, int, int, int, int, void*, void>)G("TexImage3D");
    texSub3 = (delegate* unmanaged<int, int, int, int, int, int, int, int, int, int, void*, void>)G("TexSubImage3D");
    enable = (delegate* unmanaged<int, void>)G("Enable");
    disable = (delegate* unmanaged<int, void>)G("Disable");
    depthFunc = (delegate* unmanaged<int, void>)G("DepthFunc");
    depthRange = (delegate* unmanaged<float, float, void>)G("DepthRangef");
    cullFace = (delegate* unmanaged<int, void>)G("CullFace");
    activeTexture = (delegate* unmanaged<int, void>)G("ActiveTexture");
    bindVao = (delegate* unmanaged<int, void>)G("BindVertexArray");
    useProgram = (delegate* unmanaged<int, void>)G("UseProgram");
    compileShader = (delegate* unmanaged<int, void>)G("CompileShader");
    linkProgram = (delegate* unmanaged<int, void>)G("LinkProgram");
    deleteProgram = (delegate* unmanaged<int, void>)G("DeleteProgram");
    deleteShader = (delegate* unmanaged<int, void>)G("DeleteShader");
    genMip = (delegate* unmanaged<int, void>)G("GenerateMipmap");
    blendEq = (delegate* unmanaged<int, void>)G("BlendEquation");
    depthMask = (delegate* unmanaged<byte, void>)G("DepthMask");
    blendFunc = (delegate* unmanaged<int, int, void>)G("BlendFunc");
    bindBuffer = (delegate* unmanaged<int, int, void>)G("BindBuffer");
    bindTexture = (delegate* unmanaged<int, int, void>)G("BindTexture");
    attachShader = (delegate* unmanaged<int, int, void>)G("AttachShader");
    bindFbo = (delegate* unmanaged<int, int, void>)G("BindFramebuffer");
    bindRbo = (delegate* unmanaged<int, int, void>)G("BindRenderbuffer");
    attribDivisor = (delegate* unmanaged<int, int, void>)G("VertexAttribDivisor");
    viewport = (delegate* unmanaged<int, int, int, int, void>)G("Viewport");
    scissor = (delegate* unmanaged<int, int, int, int, void>)G("Scissor");
    try { blendEqSep = (delegate* unmanaged<int, int, void>)G("BlendEquationSeparate"); stencilMask = (delegate* unmanaged<int, void>)G("StencilMask"); } catch (Exception) { }
    blendSep = (delegate* unmanaged<int, int, int, int, void>)G("BlendFuncSeparate");
    clear = (delegate* unmanaged<int, void>)G("Clear");
    clearColor = (delegate* unmanaged<float, float, float, float, void>)G("ClearColor");
    genBuffers = (delegate* unmanaged<int, int*, void>)G("GenBuffers");
    genVaos = (delegate* unmanaged<int, int*, void>)G("GenVertexArrays");
    genTextures = (delegate* unmanaged<int, int*, void>)G("GenTextures");
    genFbos = (delegate* unmanaged<int, int*, void>)G("GenFramebuffers");
    genRbos = (delegate* unmanaged<int, int*, void>)G("GenRenderbuffers");
    delBuffers = (delegate* unmanaged<int, int*, void>)G("DeleteBuffers");
    delVaos = (delegate* unmanaged<int, int*, void>)G("DeleteVertexArrays");
    delTextures = (delegate* unmanaged<int, int*, void>)G("DeleteTextures");
    delFbos = (delegate* unmanaged<int, int*, void>)G("DeleteFramebuffers");
    delRbos = (delegate* unmanaged<int, int*, void>)G("DeleteRenderbuffers");
    getInteger = (delegate* unmanaged<int, int*, void>)G("GetIntegerv");
    bufferData = (delegate* unmanaged<int, nint, void*, int, void>)G("BufferData");
    bufferSub = (delegate* unmanaged<int, nint, nint, void*, void>)G("BufferSubData");
    enableAttrib = (delegate* unmanaged<int, void>)G("EnableVertexAttribArray");
    disableAttrib = (delegate* unmanaged<int, void>)G("DisableVertexAttribArray");
    attribPtr = (delegate* unmanaged<int, int, int, byte, int, nint, void>)G("VertexAttribPointer");
    attribIPtr = (delegate* unmanaged<int, int, int, int, nint, void>)G("VertexAttribIPointer");
    createShader = (delegate* unmanaged<int, int>)G("CreateShader");
    createProgram = (delegate* unmanaged<int>)G("CreateProgram");
    getError = (delegate* unmanaged<int>)G("GetError");
    shaderSource = (delegate* unmanaged<int, int, byte**, int*, void>)G("ShaderSource");
    getShaderiv = (delegate* unmanaged<int, int, int*, void>)G("GetShaderiv");
    getProgramiv = (delegate* unmanaged<int, int, int*, void>)G("GetProgramiv");
    shaderLog = (delegate* unmanaged<int, int, int*, byte*, void>)G("GetShaderInfoLog");
    programLog = (delegate* unmanaged<int, int, int*, byte*, void>)G("GetProgramInfoLog");
    uniformLoc = (delegate* unmanaged<int, byte*, int>)G("GetUniformLocation");
    attribLoc = (delegate* unmanaged<int, byte*, int>)G("GetAttribLocation");
    uniform1i = (delegate* unmanaged<int, int, void>)G("Uniform1i");
    uniform1f = (delegate* unmanaged<int, float, void>)G("Uniform1f");
    uniform1fv = (delegate* unmanaged<int, int, float*, void>)G("Uniform1fv");
    uniform2fv = (delegate* unmanaged<int, int, float*, void>)G("Uniform2fv");
    uniform3fv = (delegate* unmanaged<int, int, float*, void>)G("Uniform3fv");
    uniform4fv = (delegate* unmanaged<int, int, float*, void>)G("Uniform4fv");
    uniformM4 = (delegate* unmanaged<int, int, byte, float*, void>)G("UniformMatrix4fv");
    drawElements = (delegate* unmanaged<int, int, int, nint, void>)G("DrawElements");
    drawElementsInst = (delegate* unmanaged<int, int, int, nint, int, void>)G("DrawElementsInstanced");
    drawArrays = (delegate* unmanaged<int, int, int, void>)G("DrawArrays");
    texParam = (delegate* unmanaged<int, int, int, void>)G("TexParameteri");
    texImage = (delegate* unmanaged<int, int, int, int, int, int, int, int, void*, void>)G("TexImage2D");
    fboTex = (delegate* unmanaged<int, int, int, int, int, void>)G("FramebufferTexture2D");
    fboRb = (delegate* unmanaged<int, int, int, int, void>)G("FramebufferRenderbuffer");
    rbStorage = (delegate* unmanaged<int, int, int, int, void>)G("RenderbufferStorage");
    rbStorageMs = (delegate* unmanaged<int, int, int, int, int, void>)G("RenderbufferStorageMultisample");
    checkFbo = (delegate* unmanaged<int, int>)G("CheckFramebufferStatus");
    polyOffset = (delegate* unmanaged<float, float, void>)G("PolygonOffset");
    blit = (delegate* unmanaged<int, int, int, int, int, int, int, int, int, int, void>)G("BlitFramebuffer");
    readPixels = (delegate* unmanaged<int, int, int, int, int, int, void*, void>)G("ReadPixels");
    getString = (delegate* unmanaged<int, byte*>)G("GetString");
    drawBuffers = (delegate* unmanaged<int, int*, void>)G("DrawBuffers");
    invalidate = (delegate* unmanaged<int, int, int*, void>)get("glInvalidateFramebuffer");
    finish = (delegate* unmanaged<void>)get("glFinish");
    texSub = (delegate* unmanaged<int, int, int, int, int, int, int, int, void*, void>)G("TexSubImage2D");
    stencilFunc = (delegate* unmanaged<int, int, int, void>)G("StencilFunc");
    stencilOp = (delegate* unmanaged<int, int, int, void>)G("StencilOp");
    colorMask = (delegate* unmanaged<byte, byte, byte, byte, void>)G("ColorMask");
    tfVaryings = (delegate* unmanaged<int, int, byte**, int, void>)G("TransformFeedbackVaryings");
    tfBegin = (delegate* unmanaged<int, void>)G("BeginTransformFeedback");
    tfEnd = (delegate* unmanaged<void>)G("EndTransformFeedback");
    bindBase = (delegate* unmanaged<int, int, int, void>)G("BindBufferBase");
    drawArraysInst = (delegate* unmanaged<int, int, int, int, void>)G("DrawArraysInstanced");
    uniform4i = (delegate* unmanaged<int, int, int, int, int, void>)G("Uniform4i");
    uniform2i = (delegate* unmanaged<int, int, int, void>)G("Uniform2i");
    epoch++; LoadStore();
    renderer = Marshal.PtrToStringUTF8((nint)getString(7937)) ?? "";
    version = Marshal.PtrToStringUTF8((nint)getString(7938)) ?? "";
    es = version.Contains("ES");
    maxSamples = Int(36183);
    vendor = Marshal.PtrToStringUTF8((nint)getString(7936)) ?? "";
    while (getError() != 0)
    {
    }
    anisotropic = Int(34047) > 1;
    while (getError() != 0)
    {
    }
    nint G(string n)
    {
        nint num = get("gl" + n);
        if (num == 0)
        {
            throw new NotSupportedException("The graphics driver has no gl" + n);
        }
        return num;
    }
}
    public static int Int(int n) { int v = 0; getInteger(n, &v); return v; } public static void Enable(int c, bool on = true) { if (on) enable(c); else disable(c); } public static void DepthMask(bool on) => depthMask(on ? (byte)1 : (byte)0); static delegate* unmanaged<float, float, void> depthRange; public static void DepthRange(float a, float b) { if (depthRange != null) depthRange(a, b); } public static void DepthFunc(int f) => depthFunc(f); public static void CullFace(int f) => cullFace(f); public static void BlendAlpha() => blendSep(0x302, 0x303, 1, 0x303); public static void BlendAdd() => blendFunc(0x302, 1); public static void BlendPremul() => blendFunc(1, 0x303); public static void Viewport(int x, int y, int w, int h) => viewport(x, y, w, h); public static void Scissor(int x, int y, int w, int h) => scissor(x, y, w, h); public static void Clear(Color c, bool color = true, bool depth = true) { clearColor(c.r, c.g, c.b, c.a); clear((color ? 0x4000 : 0) | (depth ? 0x500 : 0)); } public static void PolygonOffset(float a, float b) => polyOffset(a, b); public static int Error() => getError();
    /// Everything made in one context. A context shares its objects with the app's own, so they outlive it unless they are deleted by hand.
    sealed class Made { public readonly HashSet<int> Buffer = new(), Vao = new(), Texture = new(), Fbo = new(), Rbo = new(), Program = new(); } static readonly Dictionary<int, Made> made = new(); internal static string Kept() => $"{Live.Texture.Count} textures {Live.Buffer.Count} buffers {Live.Vao.Count} meshes {Live.Fbo.Count} targets {Live.Rbo.Count} rbo {Live.Program.Count} programs"; static Made Live => made.TryGetValue(epoch, out var m) ? m : made[epoch] = new();
    /// Deletes all objects of a context that is about to go. Call it while that context is current.
    public static void Free(int of) { if (!made.Remove(of, out var m)) return; Lost(of); bindFbo(FBO, 0); foreach (var i in m.Vao) { int v = i; delVaos(1, &v); } foreach (var i in m.Fbo) { int v = i; delFbos(1, &v); } foreach (var i in m.Rbo) { int v = i; delRbos(1, &v); } foreach (var i in m.Buffer) { int v = i; delBuffers(1, &v); } foreach (var i in m.Texture) { int v = i; delTextures(1, &v); } useProgram(0); foreach (var i in m.Program) deleteProgram(i); }
    public static int NewBuffer() { int v; genBuffers(1, &v); Live.Buffer.Add(v); return v; } public static int NewVao() { int v; genVaos(1, &v); Live.Vao.Add(v); return v; } public static int NewTexture() { int v; genTextures(1, &v); Live.Texture.Add(v); return v; } public static int NewFbo() { int v; genFbos(1, &v); Live.Fbo.Add(v); return v; } public static int NewRbo() { int v; genRbos(1, &v); Live.Rbo.Add(v); return v; } public static void DelBuffer(int v) { Died(0, v); streams.Remove((epoch, v)); Live.Buffer.Remove(v); delBuffers(1, &v); } public static void DelVao(int v) { Died(1, v); Live.Vao.Remove(v); delVaos(1, &v); } public static void DelTexture(int v) { Died(2, v); Live.Texture.Remove(v); delTextures(1, &v); } public static void DelFbo(int v) { Died(3, v); Gone(v); Live.Fbo.Remove(v); delFbos(1, &v); } public static void DelRbo(int v) { Died(4, v); Live.Rbo.Remove(v); delRbos(1, &v); }
    public static void BindVao(int v) => bindVao(v); public static void BindBuffer(int t, int b) => bindBuffer(t, b); public static void Data<T>(int t, ReadOnlySpan<T> d, int use) where T : unmanaged { fixed (T* p = d) bufferData(t, d.Length * sizeof(T), p, use); } public static void AttribOff(int i) => disableAttrib(i); public static void Attrib(int i, int n, int type, bool norm, int stride, int off, int div = 0) { enableAttrib(i); attribPtr(i, n, type, norm ? (byte)1 : (byte)0, stride, off); attribDivisor(i, div); } public static void AttribI(int i, int n, int type, int stride, int off) { enableAttrib(i); attribIPtr(i, n, type, stride, off); }
    public static void BindTexture(int unit, int t) { activeTexture(TEX0 + unit); bindTexture(TEX2D, t); } public static void TexImage(int level, int ifmt, int w, int h, int fmt, int type, ReadOnlySpan<byte> d) { fixed (byte* p = d) texImage(TEX2D, level, ifmt, w, h, 0, fmt, type, d.IsEmpty ? null : p); } public static void TexParamOf(int target, int n, int v) => texParam(target, n, v); public static void TexParam(int n, int v) => texParam(TEX2D, n, v); public static void Mipmap() => genMip(TEX2D);
    public static void BindFbo(int f, int t = FBO) => bindFbo(t, Bound(f, t)); public static void FboTexture(int att, int tex) => fboTex(FBO, att, TEX2D, tex, 0); public static void Rbo(int att, int rb, int fmt, int w, int h, int samples) { if (att == COLOR0) Many(samples > 1); bindRbo(RBO, rb); if (samples > 1) rbStorageMs(RBO, samples, fmt, w, h); else rbStorage(RBO, fmt, w, h); fboRb(FBO, att, RBO, rb); } public static bool FboOk() => checkFbo(FBO) == 0x8CD5; internal static void Stretch(int w, int h, int x, int y, int tw, int th, bool soft = true) => Copy_(0, 0, w, h, x, y, x + tw, y + th, 0x4000, soft ? 0x2601 : 0x2600); /// Depth, and colour when it was already copied, need not be kept, which saves much of a phone's memory traffic.
    internal static void Done(bool colour) { if (invalidate == null) return; var a = stackalloc int[2] { DS_ATT, COLOR0 }; invalidate(FBO, colour ? 2 : 1, a); } internal static void ClearDepth() { depthMask(1); clear(0x100 | 0x400); } public static void Blit(int w, int h) => Copy_(0, 0, w, h, 0, 0, w, h, 0x4000, 0x2600); public static void BlitTo(int w, int h, int x, int y) => Copy_(0, 0, w, h, x, y, x + w, y + h, 0x4000, 0x2600); internal static void Attach(int att, int rb) => fboRb(FBO, att, RBO, rb); internal static void DrawInto(int n) { var l = stackalloc int[8]; for (int i = 0; i < n; i++) l[i] = COLOR0 + i; drawBuffers(n, l); } public static void NoColor() { int z = 0; drawBuffers(1, &z); } public static void Discard(int target, int att) { if (invalidate != null) invalidate(target, 1, &att); }
    public const int STENCIL = 0xB90, DS = 0x88F0, DS_ATT = 0x821A; static delegate* unmanaged<int, int, int, void> stencilFunc, stencilOp; static delegate* unmanaged<byte, byte, byte, byte, void> colorMask; public static void StencilFunc(int f, int r, uint m) => stencilFunc(f, r, (int)m); public static void StencilOp(int pass) => stencilOp(0x1E00, 0x1E00, pass); public static void StencilOps(int a, int b, int c) => stencilOp(a, b, c); public static void ClearStencil() => clear(0x400); public static void ColorMask(bool on) { byte b = on ? (byte)1 : (byte)0; colorMask(b, b, b, b); }
    /// Sends some rows of a one channel picture.
    public static void TexRows(int y, int w, int h, ReadOnlySpan<byte> d) { fixed (byte* p = d) texSub(TEX2D, 0, 0, y, w, h, 0x1903, UBYTE, p); }
    public const int CUBE = 0x8513, RGBA16F = 0x881A, SLIM = 0x8C3A, HALF = 0x140B;
    /// A picture made by the phone's video chip, which has a target of its own.
    public static void BindOutside(int unit, int t) { activeTexture(TEX0 + unit); bindTexture(0x8D65, t); }
    public static void BindTex(int unit, int target, int t) { activeTexture(TEX0 + unit); bindTexture(target, t); } public static void TexRaw(int target, int level, int ifmt, int w, int h, int fmt, int type) => texImage(target, level, ifmt, w, h, 0, fmt, type, null); public static void TexHalf(int w, int h, ReadOnlySpan<Half> d) { fixed (Half* p = d) texImage(TEX2D, 0, RGBA16F, w, h, 0, RGBA, HALF, p); } public static void Param(int target, int n, int v) => texParam(target, n, v); public static void MipmapOf(int target) => genMip(target); public static void FboPart(int att, int target, int tex, int level) => fboTex(FBO, att, target, tex, level); public static void BlitDepth(int w, int h) => Copy_(0, 0, w, h, 0, 0, w, h, 0x100, 0x2600); public static void BlendMultiply() => blendFunc(0, 0x300);
    static int halfOk = -1, halfEpoch;
    /// Whether this phone can draw into half float pictures.
    static int mirrorEpoch = -1; static bool mirrorOk; public static bool MirrorOnce { get { if (mirrorEpoch != epoch) { mirrorEpoch = epoch; mirrorOk = (Marshal.PtrToStringUTF8((nint)getString(7939)) ?? "").Contains("texture_mirror_clamp_to_edge"); Error(); } return mirrorOk; } }
    /// Whether a shader may read four neighbours at once (OpenGL ES 3.1).
    internal static bool Gathers => !es || System.Text.RegularExpressions.Regex.Match(version ?? "", @"(\d)\.(\d)") is { Success: true } m && (m.Groups[1].Value[0] - '0') * 10 + (m.Groups[2].Value[0] - '0') >= 31;
    public static bool HalfTargets { get { if (halfEpoch == epoch && halfOk >= 0) return halfOk == 1; halfEpoch = epoch; int t = NewTexture(), f = NewFbo(); BindTexture(0, t); TexRaw(TEX2D, 0, RGBA16F, 4, 4, RGBA, HALF); TexParam(0x2801, 0x2601); BindFbo(f); FboTexture(COLOR0, t); halfOk = FboOk() ? 1 : 0; DelFbo(f); DelTexture(t); Error(); return halfOk == 1; } }
    public static float[] ReadFloats(int x, int y, int w, int h) { var d = new float[w * h * 4]; fixed (float* p = d) readPixels(x, y, w, h, RGBA, FLOAT, p); return d; }
    public static byte[] ReadPixels(int x, int y, int w, int h) { var d = new byte[w * h * 4]; fixed (byte* p = d) readPixels(x, y, w, h, RGBA, UBYTE, p); return d; }
    public static void DrawElements(int mode, int n, int off = 0) => drawElements(mode, n, UINT, off);  public static void DrawArrays(int mode, int first, int n) => drawArrays(mode, first, n);
    static delegate* unmanaged<int, int, byte**, int, void> tfVaryings; static delegate* unmanaged<int, void> tfBegin; static delegate* unmanaged<void> tfEnd; static delegate* unmanaged<int, int, int, void> bindBase; static delegate* unmanaged<int, int, int, int, void> drawArraysInst; static delegate* unmanaged<int, int, int, int, int, void> uniform4i; static delegate* unmanaged<int, int, int, void> uniform2i; public static void DrawArraysInstanced(int mode, int first, int n, int count) => drawArraysInst(mode, first, n, count); public static void SetI(int l, int x, int y, int z, int w) { if (l >= 0) uniform4i(l, x, y, z, w); } public static void SetI(int l, int x, int y) { if (l >= 0) uniform2i(l, x, y); }
    /// Runs the current program over points and keeps what its vertex step gives, drawing nothing.
    public static void Feedback(int into, int n) { enable(0x8C89); bindBase(0x8C8E, 0, into); tfBegin(0); drawArrays(0, 0, n); tfEnd(); bindBase(0x8C8E, 0, 0); disable(0x8C89); }
    static int Compile(int type, string src, string name) { int s = createShader(type); var b = Encoding.UTF8.GetBytes(src); fixed (byte* p = b) { byte* q = p; int l = b.Length; shaderSource(s, 1, &q, &l); } compileShader(s); int ok; getShaderiv(s, 0x8B81, &ok); if (ok == 0) { var log = stackalloc byte[2048]; int n; shaderLog(s, 2047, &n, log); throw new Exception($"Shader {name}: {Marshal.PtrToStringUTF8((nint)log, n)}"); } return s; }
    /// Told of every text that goes to the driver.
    internal static Action<string, string, string> told; public static int Program(string vs, string fs, string name, string[] keep = null) { told?.Invoke(name, vs, fs); if (ShaderStore.Take(vs, fs, keep, out var key) is > 0 and var old) return old; int p = createProgram(); if (binaries && key != null) progSet(p, 0x8257, 1); Live.Program.Add(p); int v = Compile(0x8B31, vs, name), f = Compile(0x8B30, fs, name); attachShader(p, v); attachShader(p, f); if (keep != null) { var ptr = stackalloc byte*[keep.Length]; for (int i = 0; i < keep.Length; i++) ptr[i] = (byte*)Marshal.StringToCoTaskMemUTF8(keep[i]); tfVaryings(p, keep.Length, ptr, 0x8C8C); linkProgram(p); for (int i = 0; i < keep.Length; i++) Marshal.FreeCoTaskMem((nint)ptr[i]); } else linkProgram(p); deleteShader(v); deleteShader(f); int ok; getProgramiv(p, 0x8B82, &ok); if (ok == 0) { var log = stackalloc byte[2048]; int n; programLog(p, 2047, &n, log); throw new Exception($"Shader {name}: {Marshal.PtrToStringUTF8((nint)log, n)}"); } ShaderStore.Keep(p, key); return p; }
    /// Many numbers at once, one or four to a place.
    public static void SetMany(int l, float[] v, int each) { if (l < 0 || v.Length == 0) return; fixed (float* p = v) if (each == 1) uniform1fv(l, v.Length, p); else uniform4fv(l, v.Length / 4, p); } public static void Set(int l, Vector4 v, bool one) { if (one) Set(l, v.x); else Set(l, v); }
    public static void Use(int p) => useProgram(p); public static int Uniform(int p, string n) { var b = Encoding.UTF8.GetBytes(n + "\0"); fixed (byte* q = b) return uniformLoc(p, q); } public static void Set(int l, int v) { if (l >= 0) uniform1i(l, v); } public static void Set(int l, float v) { if (l >= 0) uniform1f(l, v); } public static void Set(int l, Vector2 v) { if (l >= 0) uniform2fv(l, 1, &v.x); } public static void Set(int l, Vector3 v) { if (l >= 0) uniform3fv(l, 1, &v.x); } public static void Set(int l, Vector4 v) { if (l >= 0) uniform4fv(l, 1, &v.x); } public static void Set(int l, Color v) { if (l >= 0) uniform4fv(l, 1, &v.r); } public static void Set(int l, in Matrix4x4 m) { if (l >= 0) fixed (float* p = &m.m00) uniformM4(l, 1, 0, p); } public static void Set(int l, ReadOnlySpan<Vector4> v) { if (l >= 0 && v.Length > 0) fixed (Vector4* p = v) uniform4fv(l, v.Length, (float*)p); } public static void Rows(int l, int size, int n, float[] v) { if (l < 0) return; fixed (float* p = v) if (size == 1) uniform1fv(l, n, p); else if (size == 4) uniform4fv(l, n, p); else uniformM4(l, n, 0, p); }
    public static void Set(int l, ReadOnlySpan<Matrix4x4> v) { if (l >= 0 && v.Length > 0) fixed (Matrix4x4* p = v) uniformM4(l, v.Length, 0, (float*)p); }

    private unsafe static delegate* unmanaged<int, int, int, void> dispatch;

    private unsafe static delegate* unmanaged<int, void> barrier;

    private unsafe static delegate* unmanaged<int, int, int, byte, int, int, int, void> bindImage;

    private unsafe static delegate* unmanaged<int, nint, nint, int, void*> mapRange;

    private unsafe static delegate* unmanaged<int, byte> unmap;

    private unsafe static delegate* unmanaged<int, int, int, int, int, void> texStorage;

    private unsafe static delegate* unmanaged<int, int, int, int*, int*, int*, byte*, void> activeUniform;

    private const int STORE = 37074;

    private static readonly Dictionary<(int, string), int> kinds = new Dictionary<(int, string), int>();

    public const int LINE_STRIP = 2;

    public const int TRIANGLE_STRIP = 5;

    public const int QUADS = 7;

    private static readonly Stack<(Matrix4x4 m, int flat)> kept = new Stack<(Matrix4x4, int)>();

    private static Matrix4x4 now = Matrix4x4.identity;

    private static int flat;

    private static int mode;

    private static Color ink = Star3D.Color.white;

    private static Vector2 at;

    private static readonly List<Vector3> vs = new List<Vector3>();

    private static readonly List<Color> cs = new List<Color>();

    private static readonly List<Vector2> us = new List<Vector2>();

    public static bool wireframe;

    public static bool sRGBWrite;

    public static bool invertCulling;

    private static Material plainInk;

    public const int TEX3D = 32879;

    private unsafe static delegate* unmanaged<int, int, int, int, int, int, int, void*, void> packTex;

    public static bool anisotropic;

    public static string vendor = "";

    public unsafe static bool CanCompute
    {
        get
        {
            if (dispatch != (delegate* unmanaged<int, int, int, void>)null && bindImage != (delegate* unmanaged<int, int, int, byte, int, int, int, void>)null && mapRange != (delegate* unmanaged<int, nint, nint, int, void*>)null)
            {
                if (es)
                {
                    string text = version;
                    if (text != null)
                    {
                        return !text.Contains("ES 3.0");
                    }
                    return false;
                }
                return true;
            }
            return false;
        }
    }

    public static Matrix4x4 modelview
    {
        get
        {
            return now;
        }
        set
        {
            now = value;
        }
    }

    private unsafe static void LoadMore(Func<string, nint> get)
    {
        LoadIndirect(get); dispatch = (delegate* unmanaged<int, int, int, void>)get("glDispatchCompute");
        barrier = (delegate* unmanaged<int, void>)get("glMemoryBarrier");
        bindImage = (delegate* unmanaged<int, int, int, byte, int, int, int, void>)get("glBindImageTexture");
        mapRange = (delegate* unmanaged<int, nint, nint, int, void*>)get("glMapBufferRange");
        unmap = (delegate* unmanaged<int, byte>)get("glUnmapBuffer");
        texStorage = (delegate* unmanaged<int, int, int, int, int, void>)get("glTexStorage2D");
        activeUniform = (delegate* unmanaged<int, int, int, int*, int*, int*, byte*, void>)get("glGetActiveUniform");
    }

    internal static void Store(int id, byte[] d)
    {
        BindBuffer(37074, id);
        Data(37074, d, 35050);
        BindBuffer(37074, 0);
    }

    internal unsafe static byte[] Fetch(int id, int n)
    {
        barrier(8704);
        BindBuffer(37074, id);
        byte[] array = new byte[n];
        void* ptr = mapRange(37074, 0, n, 1);
        if (ptr != null)
        {
            new ReadOnlySpan<byte>(ptr, n).CopyTo(array);
        }
        unmap(37074);
        BindBuffer(37074, 0);
        return array;
    }

    internal unsafe static void BindStore(int slot, int id)
    {
        bindBase(37074, slot, id);
    }

    internal unsafe static void BindImage(int slot, int tex, bool deep)
    {
        bindImage(slot, tex, 0, 0, 0, 35001, deep ? 34842 : 32856);
    }

    internal unsafe static void Dispatch(int x, int y, int z)
    {
        dispatch(x, y, z);
        barrier(-1);
    }

    internal unsafe static void TexStorage(int fmt, int w, int h)
    {
        texStorage(3553, 1, fmt, w, h);
    }

    internal unsafe static void SetSized(int prog, int loc, string n, Vector4 v)
    {
        if (!kinds.TryGetValue((prog, n), out var value))
        {
            int num = default;
            getProgramiv(prog, 35718, &num);
            byte* ptr = stackalloc byte[128];
            int byteCount = default;
            int num2 = default;
            int num3 = default;
            for (int i = 0; i < num; i++)
            {
                activeUniform(prog, i, 128, &byteCount, &num2, &num3, ptr);
                if (Encoding.ASCII.GetString(ptr, byteCount) == n)
                {
                    value = num3;
                }
            }
            kinds[(prog, n)] = value;
        }
        switch (value)
        {
        case 5126:
            Set(loc, v.x);
            break;
        case 35664:
            Set(loc, new Vector2(v.x, v.y));
            break;
        case 35665:
            Set(loc, new Vector3(v.x, v.y, v.z));
            break;
        default:
            Set(loc, v);
            break;
        }
    }

    internal unsafe static int ComputeProgram(string src, string name)
    {
        int num = createShader(37305);
        fixed (byte* bytes = Encoding.UTF8.GetBytes(src + "\0"))
        {
            byte* ptr = bytes;
            shaderSource(num, 1, &ptr, null);
        }
        compileShader(num);
        int num2 = default;
        getShaderiv(num, 35713, &num2);
        if (num2 == 0)
        {
            byte* ptr2 = stackalloc byte[4096];
            int byteCount = default;
            shaderLog(num, 4096, &byteCount, ptr2);
            throw new InvalidOperationException(name + ": " + Encoding.UTF8.GetString(ptr2, byteCount));
        }
        int num3 = createProgram();
        attachShader(num3, num);
        linkProgram(num3);
        deleteShader(num);
        getProgramiv(num3, 35714, &num2);
        if (num2 == 0)
        {
            throw new InvalidOperationException(name + " did not link");
        }
        return num3;
    }

    public static void PushMatrix()
    {
        kept.Push((now, flat));
    }

    public static void PopMatrix()
    {
        if (kept.TryPop(out (Matrix4x4, int) result))
        {
            (now, flat) = result;
        }
    }

    public static void LoadIdentity()
    {
        now = Matrix4x4.identity;
        flat = 0;
    }

    public static void LoadOrtho()
    {
        now = Matrix4x4.identity;
        flat = 1;
    }

    /// What the next points go through in place of the camera.
    static Matrix4x4 lens = Matrix4x4.identity;

    public static void LoadProjectionMatrix(Matrix4x4 mat)
    {
        lens = mat;
        flat = 3;
    }

    public static void LoadPixelMatrix()
    {
        now = Matrix4x4.identity;
        flat = 2;
    }

    public static void MultMatrix(Matrix4x4 m)
    {
        now *= m;
    }

    public static void Color(Color c)
    {
        ink = c;
    }

    public static void TexCoord2(float x, float y)
    {
        at = new Vector2(x, y);
    }

    public static void TexCoord(Vector3 v)
    {
        at = new Vector2(v.x, v.y);
    }

    public static void Vertex3(float x, float y, float z)
    {
        Vertex(new Vector3(x, y, z));
    }

    public static void Clear(bool clearDepth, bool clearColor, Color backgroundColor)
    {
        RenderTexture active = RenderTexture.active;
        if ((object)active != null)
        {
            BindFbo(active.Fbo());
            Viewport(0, 0, active.width, active.height);
            DepthMask(on: true);
            ClearSome(clearDepth, clearColor, backgroundColor);
            BindFbo(0);
        }
    }

    public static void Vertex(Vector3 v)
    {
        v = now.MultiplyPoint3x4(v);
        if (flat != 0)
        {
            Camera main = Camera.main;
            if ((object)main != null)
            {
                Vector2 vector = flat == 3 ? ((Vector2)lens.MultiplyPoint(v) + Vector2.one) * .5f : ((flat == 1) ? new Vector2(v.x, v.y) : new Vector2(v.x / (float)Math.Max(1, Screen.width), v.y / (float)Math.Max(1, Screen.height)));
                v = main.ViewportToWorldPoint(new Vector3(vector.x, vector.y, main.nearClipPlane * 1.05f));
            }
        }
        vs.Add(v);
        cs.Add(ink);
        us.Add(at);
    }

    public static void Begin(int m)
    {
        mode = m;
        vs.Clear();
        cs.Clear();
        us.Clear();
    }

    public static void End()
    {
        if (vs.Count < 2)
        {
            return;
        }
        List<int> list = new List<int>();
        Mesh mesh = new Mesh
        {
            name = "GL"
        };
        int num = mode;
        if (num == 1 || num == 2)
        {
            Camera c = Camera.main;
            List<Vector3> list2 = new List<Vector3>();
            List<Color> list3 = new List<Color>();
            for (int i = 0; i + 1 < vs.Count; i += ((mode != 1) ? 1 : 2))
            {
                Vector3 vector = vs[i];
                Vector3 vector2 = vs[i + 1];
                Vector3 f = ((c != null) ? c.transform.forward : Vector3.forward);
                Vector3 normalized = Vector3.Cross(vector2 - vector, f).normalized;
                int count = list2.Count;
                list2.Add(vector - normalized * W(vector));
                list2.Add(vector + normalized * W(vector));
                list2.Add(vector2 + normalized * W(vector2));
                list2.Add(vector2 - normalized * W(vector2));
                list3.AddRange(new Color[4]
                {
                    cs[i],
                    cs[i],
                    cs[i + 1],
                    cs[i + 1]
                });
                list.AddRange(new int[6]
                {
                    count,
                    count + 1,
                    count + 2,
                    count,
                    count + 2,
                    count + 3
                });
                float W(Vector3 p)
                {
                    if (!(c == null))
                    {
                        if (!c.orthographic)
                        {
                            return Mathf.Max(0.0001f, Vector3.Dot(p - c.transform.position, f)) * MathF.Tan(c.fieldOfView * 0.5f * ((float)Math.PI / 180f)) / (float)Math.Max(1, Screen.height);
                        }
                        return c.orthographicSize / (float)Math.Max(1, Screen.height);
                    }
                    return 0.005f;
                }
            }
            mesh.rawVertices = list2.ToArray();
            mesh.rawColors = list3.ToArray();
            mesh.rawUv = new Vector2[list2.Count];
        }
        else
        {
            int num2 = 0;
            while (num2 + 2 < vs.Count)
            {
                if (mode == 7)
                {
                    if (num2 + 3 >= vs.Count)
                    {
                        break;
                    }
                    list.AddRange(new int[6]
                    {
                        num2,
                        num2 + 1,
                        num2 + 2,
                        num2,
                        num2 + 2,
                        num2 + 3
                    });
                    num2 += 4;
                }
                else if (mode == 5)
                {
                    IEnumerable<int> collection;
                    if ((num2 & 1) != 0)
                    {
                        IEnumerable<int> enumerable = new int[3]
                        {
                            num2 + 1,
                            num2,
                            num2 + 2
                        };
                        collection = enumerable;
                    }
                    else
                    {
                        IEnumerable<int> enumerable = new int[3]
                        {
                            num2,
                            num2 + 1,
                            num2 + 2
                        };
                        collection = enumerable;
                    }
                    list.AddRange(collection);
                    num2++;
                }
                else
                {
                    list.AddRange(new int[3]
                    {
                        num2,
                        num2 + 1,
                        num2 + 2
                    });
                    num2 += 3;
                }
            }
            mesh.rawVertices = vs.ToArray();
            mesh.rawColors = cs.ToArray();
            mesh.rawUv = us.ToArray();
        }
        mesh.SetTriangles(list, 0);
        mesh.RecalculateNormals();
        if ((object)plainInk == null)
        {
            plainInk = new Material
            {
                name = "GL",
                shading = MaterialShader.Unlit,
                surface = SurfaceType.Transparent,
                doubleSided = true
            };
        }
        Graphics.DrawMesh(mesh, Matrix4x4.identity, Graphics.now ?? plainInk, 0, null, 0, null, castShadows: false, receiveShadows: false);
    }

    /// One side of a cube picture. The chip wants the top row first.
    internal unsafe static void CubeFace(int f, int level, Texture2D t, bool srgb)
    {
        int n = t.width;
        if (t.Halves is { } h)
        {
            var o = new Half[h.Length];
            for (int j = 0; j < n; j++) Array.Copy(h, (n - 1 - j) * n * 4, o, j * n * 4, n * 4);
            fixed (Half* p = o) texImage(34069 + f, level, RGBA16F, n, n, 0, RGBA, HALF, p);
            return;
        }
        var d = t.Raw;
        var b = new byte[n * n * 4];
        for (int j = 0; j < n; j++) Buffer.BlockCopy(d, (n - 1 - j) * n * 4, b, j * n * 4, n * 4);
        fixed (byte* p = b) texImage(34069 + f, level, srgb ? 35907 : 32856, n, n, 0, 6408, 5121, p);
    }

    internal unsafe static void TexVolume(int target, int w, int h, int d, byte[] px, int ifmt = 32856)
    {
        fixed (byte* ptr = px)
        {
            tex3(target, 0, ifmt, w, h, d, 0, 6408, 5121, ptr);
        }
    }

    internal unsafe static void BlitFrom(int x, int y, int w, int h)
    {
        Copy_(x, y, x + w, y + h, 0, 0, w, h, 16384, 9728);
    }

    internal unsafe static void ClearSome(bool dep, bool col, Color c)
    {
        clearColor(c.r, c.g, c.b, c.a);
        clear((col ? 16384 : 0) | (dep ? 1280 : 0));
    }

    static int srgbEpoch = -1; static bool srgbWrite;
    /// Pictures that are drawn can be kept with their colors encoded, and it can be chosen for each drawing whether the chip encodes.
    internal unsafe static bool SrgbTargets { get { if (srgbEpoch != epoch) { srgbEpoch = epoch; var all = es ? System.Runtime.InteropServices.Marshal.PtrToStringUTF8((nint)getString(0x1F03)) ?? "" : ""; srgbWrite = !es || all.Contains("sRGB_write_control"); if (srgbWrite) Enable(0x8DB9, false); } return srgbWrite; } }
    /// What is drawn next is light, and the target keeps it encoded.
    internal static void Encode(bool on) { if (SrgbTargets) Enable(0x8DB9, on); }
    static int astcEpoch = -1; static bool astc;
    /// The chip reads pictures of this kind by itself.
    internal unsafe static bool Astc { get { if (astcEpoch != epoch) { astcEpoch = epoch; var all = System.Runtime.InteropServices.Marshal.PtrToStringUTF8((nint)getString(0x1F03)) ?? ""; astc = all.Contains("texture_compression_astc_ldr") || all.Contains("GL_OES_texture_compression_astc"); } return astc; } }

    public unsafe static void TexPacked(int level, int fmt, int w, int h, ReadOnlySpan<byte> d)
    {
        fixed (byte* ptr = d)
        {
            packTex(3553, level, fmt, w, h, 0, d.Length, ptr);
        }
    }

    public unsafe static void DrawInstanced(int n, int off, int count, int mode = 4)
    {
        drawElementsInst(mode, n, 5125, off, count);
    }

    static delegate* unmanaged<int, int, void> blendEqSep; static delegate* unmanaged<int, void> stencilMask; internal static void BlendParts(int a, int b, int c, int d) => blendSep(a, b, c, d); internal static void BlendOps(int a, int b) { if (blendEqSep != null) blendEqSep(a, b); } internal static void StencilMask(int m) { if (stencilMask != null) stencilMask(m); } internal static void ColorMask(bool r, bool g, bool b, bool a) => colorMask(r ? (byte)1 : (byte)0, g ? (byte)1 : (byte)0, b ? (byte)1 : (byte)0, a ? (byte)1 : (byte)0);
    internal unsafe static void BlendOne()
    {
        blendSep(1, 1, 0, 1);
    }

    internal unsafe static void BlendDim()
    {
        blendSep(0, 771, 0, 771);
    }

    internal static void StencilMaskAll()
    {
    }
}
/// A linked program with cached uniform locations. Rebuilds itself when the context is replaced.
public sealed class ShaderProgram(string name, string vs, string fs) { /// How long shaders were being made so far, and how many.
    internal static double madeMs; internal static int madeCount; internal string VertexText => vs; internal string FragmentText => fs; internal int serial; public bool quiet; public string[] feedback; public string Error { get { Use(); return error; } } int id, epoch; Dictionary<string, int> u; string error; /// Drawing with the short form of the light, for phones that can't keep up with the full one.
    internal static bool simple; internal bool solo; internal Dictionary<long, ShaderProgram> variants; internal string Name => name; Dictionary<int, ShaderProgram> fixed_; /// The same program with one whole number filled in for good, so the parts that it turns off are left out.
    internal ShaderProgram With(string uniform, int value) { fixed_ ??= new(); if (fixed_.TryGetValue(value, out var p)) return p; return fixed_[value] = new ShaderProgram(name + " " + value, vs, fs.Replace("uniform int " + uniform + ";", $"const int {uniform} = {value};")) { solo = solo }; } ShaderProgram still; /// The same for things without bones, whose corners cost the chip a fifteenth part.
    internal ShaderProgram Still => still ??= vs.Contains("S3STILL") ? new(name + " still", "#define S3STILL\n" + vs, fs) { solo = solo, quiet = true, feedback = feedback } : this; internal bool Ready => epoch == GL.epoch && id != 0; internal bool Broken => epoch == GL.epoch && id == 0; readonly bool two = fs.Contains("#ifdef SIMPLE"); bool isSimple; (int, int, Dictionary<string, int>, string, int) other; public bool Use() { if (two && !solo && simple != isSimple) { isSimple = simple; var o = other; other = (id, epoch, u, error, serial); (id, epoch, u, error, serial) = o; } if (epoch != GL.epoch) { epoch = GL.epoch; id = 0; u = new(); error = null; var spent = System.Diagnostics.Stopwatch.StartNew(); try { var (tv, tf) = Whole(vs, fs, isSimple); id = GL.Program(tv, tf, name, feedback); } catch (Exception e) { error = e.Message; if (!quiet) Debug.LogError(error); } madeMs += spent.Elapsed.TotalMilliseconds; madeCount++; } if (id == 0) return false; if (seenAt != ShaderStore.turn && ShaderStore.turn != 0) { seenAt = ShaderStore.turn; ShaderStore.Note(this); } GL.Use(id); return true; } int seenAt;
    /// The texts as the driver gets them.
    internal static (string, string) Whole(string vs, string fs, bool simple) { bool st = vs.Contains("std430") || fs.Contains("std430") || fs.Contains("textureGather"); string h = GL.es ? "#version " + (st ? "310" : "300") + " es\nprecision highp float; precision highp int; precision highp sampler2DShadow;\n" : st ? "#version 430 core\n" : "#version 330 core\n"; return (h + vs, h + (simple ? "#define SIMPLE\n" : "") + fs); } public int this[string n] => u.TryGetValue(n, out var l) ? l : u[n] = GL.Uniform(id, n); }
