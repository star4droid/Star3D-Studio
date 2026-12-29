using System; using System.Collections.Generic; using System.IO; using System.Linq; using Star3D; using Star3D.Rendering; using UnityEditor.Build.Reporting; using Object = Star3D.Object;
namespace Star3D.Rendering {
/// A word that switches a part of a shader on.
public readonly struct ShaderKeyword : IEquatable<ShaderKeyword> { readonly string w; public ShaderKeyword(string keywordName) => w = keywordName; public ShaderKeyword(Shader shader, string keywordName) => w = keywordName; public ShaderKeyword(ComputeShader shader, string keywordName) => w = keywordName; public string name => w; public int index => string.IsNullOrEmpty(w) ? -1 : w.GetHashCode() & 0x7fffffff; public bool IsValid() => !string.IsNullOrEmpty(w); public bool IsValid(Shader shader) => IsValid(); public bool Equals(ShaderKeyword o) => w == o.w; public override bool Equals(object o) => o is ShaderKeyword k && Equals(k); public override int GetHashCode() => w?.GetHashCode() ?? 0; public override string ToString() => w; public static string GetKeywordName(ShaderKeyword k) => k.w; public static string GetGlobalKeywordName(ShaderKeyword k) => k.w; }
/// The words that are on in one form of a shader.
public struct ShaderKeywordSet { internal HashSet<string> on; public readonly bool IsEnabled(ShaderKeyword keyword) => on != null && keyword.name != null && on.Contains(keyword.name); public readonly bool IsEnabled(GlobalKeyword keyword) => on != null && on.Contains(keyword.name); public readonly bool IsEnabled(LocalKeyword keyword) => on != null && on.Contains(keyword.name); public void Enable(ShaderKeyword keyword) { on = on == null ? new() : new(on); on.Add(keyword.name); } public void Disable(ShaderKeyword keyword) { if (on == null) return; on = new(on); on.Remove(keyword.name); } public readonly ShaderKeyword[] GetShaderKeywords() => (on ?? []).Select(k => new ShaderKeyword(k)).ToArray(); }
}
namespace UnityEditor.Rendering {
public enum ShaderType { Vertex = 1, Fragment, Geometry, Hull, Domain, Surface, Count = 7, RayTracing = 7 }
public enum ShaderCompilerPlatform { None, D3D = 4, GLES20, GLES3x = 9, Metal = 14, OpenGLCore, Vulkan = 18 }
/// Which part of a shader is being made for the game.
public struct ShaderSnippetData { public ShaderType shaderType { get; internal set; } public PassType passType { get; internal set; } public string passName { get; internal set; } }
/// One form of a shader: the words that are on in it.
public struct ShaderCompilerData { public ShaderKeywordSet shaderKeywordSet { get; internal set; } public ShaderCompilerPlatform shaderCompilerPlatform { get; internal set; } public readonly BuildTarget buildTarget => BuildTarget.Android; }
}
namespace UnityEditor.Android {
/// Unity makes a Gradle project and calls this to change it. Star3D Studio writes the APK itself, with native code and files laid out as Android wants them, so there is no such project to change; the export says so.
public interface IPostGenerateGradleAndroidProject : UnityEditor.Build.IOrderedCallback { void OnPostGenerateGradleAndroidProject(string path); }
}
namespace UnityEditor.Build {
/// Hears of every form of every shader that goes into a game. Forms that are not needed are never made here, because shaders are built on the phone when something first uses them.
public interface IPreprocessShaders : IOrderedCallback { void OnProcessShader(Shader shader, UnityEditor.Rendering.ShaderSnippetData snippet, IList<UnityEditor.Rendering.ShaderCompilerData> data); }
public interface IPreprocessComputeShaders : IOrderedCallback { void OnProcessComputeShader(ComputeShader shader, string kernelName, IList<UnityEditor.Rendering.ShaderCompilerData> data); }
public static partial class BuildSteps {
    /// The shaders that go into the game, told to the scripts that listen.
    public static void Shaders(IEnumerable<string> guids) { var ears = Of<IPreprocessShaders>().ToList(); if (ears.Count == 0) return; foreach (var g in guids) if (Assets.Get(g) is Shader { Unity: { } lab } s) foreach (var (name, forms) in lab.Forms()) foreach (var type in new[] { UnityEditor.Rendering.ShaderType.Vertex, UnityEditor.Rendering.ShaderType.Fragment }) { var data = forms.Select(f => new UnityEditor.Rendering.ShaderCompilerData { shaderKeywordSet = new() { on = new(f) }, shaderCompilerPlatform = UnityEditor.Rendering.ShaderCompilerPlatform.GLES3x }).ToList(); foreach (var e in ears) e.OnProcessShader(s, new() { shaderType = type, passName = name, passType = name.Contains("Shadow") ? PassType.ShadowCaster : PassType.ScriptableRenderPipeline }, data); } }
    static void Gradle() { var l = Types.Every.Where(t => typeof(UnityEditor.Android.IPostGenerateGradleAndroidProject).IsAssignableFrom(t) && !t.IsAbstract).Select(t => t.Name).ToList(); if (l.Count > 0) Debug.Log($"{string.Join(", ", l)}: the APK is made here without a Gradle project, so there is nothing for it to change. Native code already lies in it unpacked."); }
}
}
namespace UnityEditor.Build.Reporting {
/// One file inside a game and what it takes there.
public struct PackedAssetInfo { public long id { get; internal set; } public ulong offset { get; internal set; } public ulong packedSize { get; internal set; } public GUID sourceAssetGUID { get; internal set; } public string sourceAssetPath { get; internal set; } public Type type { get; internal set; } }
public class PackedAssets : Object { public string shortPath { get; internal set; } public ulong overhead { get; internal set; } public PackedAssetInfo[] contents { get; internal set; } = []; }
}
namespace UnityEditor.U2D {
public static class SpriteAtlasUtility { public static void PackAllAtlases(BuildTarget target, bool canCancel = true) => PackAtlases(AssetDatabase.FindAssets("t:SpriteAtlas").Select(g => Assets.Get(g) as Star3D.U2D.SpriteAtlas).Where(a => a is not null).ToArray(), target, canCancel); /// Puts the sprites on their shared pictures again. The game itself packs them once more when it is exported.
    public static void PackAtlases(Star3D.U2D.SpriteAtlas[] atlases, BuildTarget target, bool canCancel = true) { foreach (var a in atlases) if (a != null) EditorUtility.SetDirty(a); } public static void CleanupAtlasPacking() { } }
public static class SpriteAtlasPlatforms {
    public static void SetPlatformSettings(this Star3D.U2D.SpriteAtlas a, TextureImporterPlatformSettings src) { if (src.name is not ("Android" or "DefaultTexturePlatform")) return; if (src.maxTextureSize > 0) a.maxTextureSize = Enum.GetValues<Star3D.U2D.AtlasSize>().OrderBy(v => Math.Abs((int)v - src.maxTextureSize)).First(); a.compression = TextureImporter.Pack(src, a.compression); EditorUtility.SetDirty(a); }
    public static TextureImporterPlatformSettings GetPlatformSettings(this Star3D.U2D.SpriteAtlas a, string buildTarget) => new() { name = buildTarget, overridden = buildTarget == "Android", maxTextureSize = (int)a.maxTextureSize }; }
}
