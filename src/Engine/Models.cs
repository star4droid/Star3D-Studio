using System.Buffers.Binary; using System.Runtime.InteropServices; using System.Text; using System.Text.Json; using System.Text.Json.Nodes; using System; using System.Collections.Generic; using System.IO; using System.Linq;
namespace Star3D;
/// What a model file holds, whatever its format, in the engine's axes: x right, y up, z forward, metres, clockwise triangles.
public sealed class ModelData { /// The colours of the points came from a kind of file that often keeps other things in them.
    public bool numbers; /// The name of the scene inside a glTF file. Null for other kinds of files.
    public string scene;
    public sealed class Tex { public string name = "", file; /* its place in the project, when it lies outside the model */ public string rel; public byte[] data; public bool linear; public TextureWrapMode wrap; public FilterMode filter = FilterMode.Trilinear; }
    public sealed class Mat { public string name = ""; public Color color = Color.white; public float metallic, roughness = .7f, cutoff = .5f, normalScale = 1; public Color emission = Color.black; public float emissionStrength = 1; public bool twoSided, unlit; public SurfaceType surface; public int baseTex = -1, normalTex = -1, emissionTex = -1, occlusionTex = -1, metalTex = -1, roughTex = -1, opacityTex = -1; public bool packed; public Vector2 tiling = Vector2.one, offset; }
    public sealed class Shape { public string name; public Vector3[] dv, dn; public int id; public float weight; } public sealed class Skin { public int[] bones; public Matrix4x4[] bind; }
    public sealed class Geo { public string name = ""; public Vector3[] v, n; public Vector4[] tan; public Vector2[] uv, uv2; public Color[] col; public List<(int mat, int[] tri)> parts = new(); public BoneWeight[] w; public Skin skin; public List<Shape> shapes = new(); }
    public sealed class Node { public string name = ""; public int parent = -1, mesh = -1; public Vector3 t, s = Vector3.one; public Quaternion r = Quaternion.identity; public int[] mats; public bool hidden, bone; public Skin skin; public float[] weights; public (int kind, int type, Color color, float intensity, float a, float b, float c)? extra; public string path; }
    public enum Path { Move, Turn, Scale, Shape, Visible } public sealed class Channel { public int node, shape = -1; public Path path; public float[] times, values; public float[] tangents; public bool step; } public sealed class Anim { public string name = ""; public float length, rate = 30; public List<Channel> channels = new(); }
    public List<Tex> textures = new(); public List<Mat> materials = new(); public List<Geo> meshes = new(); public List<Node> nodes = new(); public List<Anim> anims = new();
    /// Gives every node a path that is unique, the way animations look nodes up.
    /// Laid out as Unity does it.
    internal bool like; internal int[] tops; internal void Paths() { var used = new Dictionary<int, HashSet<string>>(); string Go(int i) { var n = nodes[i]; if (n.path != null) return n.path; var p = n.parent < 0 ? "" : Go(n.parent); if (!used.TryGetValue(n.parent, out var h)) used[n.parent] = h = new(); if (like && scene != null) { /* the names that glTFast gives in Unity */ var u = !string.IsNullOrEmpty(n.name) ? n.name : n.mesh >= 0 && n.mesh < meshes.Count && meshes[n.mesh].name != "" && meshes[n.mesh].name != "Mesh " + n.mesh ? meshes[n.mesh].name : "Node-" + i; var one = u; for (int k = 0; !h.Add(one); k++) one = u + "_" + k; n.name = one; return n.path = p == "" ? one.Replace('/', '_') : p + "/" + one.Replace('/', '_'); } var nm = string.IsNullOrWhiteSpace(n.name) ? "Node" : n.name.Replace('/', '_'); var m = nm; for (int k = 1; !h.Add(m); k++) m = nm + " " + k; n.name = m; return n.path = p == "" ? m : p + "/" + m; } for (int i = 0; i < nodes.Count; i++) Go(i); }
    
    public static bool Is(string f) => System.IO.Path.GetExtension(f).ToLowerInvariant() is ".glb" or ".gltf" or ".fbx" or ".obj";

    public float unit = 1; public static ModelData Load(byte[] d, string file, Func<string, byte[]> beside, bool metres = true, bool like = false)
    {
        string text = System.IO.Path.GetExtension(file).ToLowerInvariant();
        if (text == ".glb" || text == ".gltf")
        {
            var g = Gltf.Read(d, beside); g.like = like; if (like && g.tops != null) { /* only what the scene names is in it, even when it hangs on something else in the file */ foreach (int i in g.tops) if (i >= 0 && i < g.nodes.Count) g.nodes[i].parent = -1; for (int i = 0; i < g.nodes.Count; i++) if (g.nodes[i].parent < 0 && !g.tops.Contains(i) && !g.nodes[i].bone) g.nodes[i].hidden = true; } return g;
        }
        var r = Fbx.Read(d, file, beside, metres, like); r.unit = like ? Fbx.unit : 1; return r;
    }
}
/// glTF 2.0, text or binary.
static class Gltf {
    static Vector3 P(ReadOnlySpan<float> f, int i = 0) => new(-f[i], f[i + 1], f[i + 2]); static Quaternion Q(ReadOnlySpan<float> f, int i = 0) => new(f[i], -f[i + 1], -f[i + 2], f[i + 3]); static float N(JsonNode n, float d) => n is JsonValue v && v.TryGetValue(out double x) ? (float)x : d; static int I(JsonNode n, int d = -1) => n is JsonValue v ? v.TryGetValue(out int x) ? x : v.TryGetValue(out double y) ? (int)y : d : d; static float[] Fs(JsonNode n) => n is JsonArray a ? a.Select(x => N(x, 0)).ToArray() : null;
    public static ModelData Read(byte[] d, Func<string, byte[]> beside) {
        JsonObject j; byte[] bin = null; if (d.Length > 12 && BinaryPrimitives.ReadUInt32LittleEndian(d) == 0x46546C67) { int at = 12; j = null; /* some files have more behind their end */ if (BinaryPrimitives.ReadUInt32LittleEndian(d.AsSpan(8)) is > 12 and var full && full < d.Length) d = d[..(int)full]; while (at + 8 <= d.Length) { int len = BinaryPrimitives.ReadInt32LittleEndian(d.AsSpan(at)); uint type = BinaryPrimitives.ReadUInt32LittleEndian(d.AsSpan(at + 4)); if (len < 0 || at + 8 + len > d.Length) throw new InvalidDataException("The file is cut short"); if (type == 0x4E4F534A) j = JsonNode.Parse(d.AsSpan(at + 8, len)).AsObject(); else if (type == 0x004E4942 && bin == null) bin = d.AsSpan(at + 8, len).ToArray(); at += 8 + len; } if (j == null) throw new InvalidDataException("There is no scene in the file"); } else j = JsonNode.Parse(d).AsObject();
        foreach (var x in j["extensionsRequired"] as JsonArray ?? new()) if ((string)x is not ("KHR_materials_unlit" or "KHR_texture_transform" or "KHR_mesh_quantization" or "KHR_lights_punctual" or "KHR_materials_emissive_strength" or "KHR_materials_pbrSpecularGlossiness" or "EXT_texture_webp" or "KHR_materials_clearcoat" or "KHR_materials_transmission" or "KHR_materials_ior" or "KHR_materials_sheen" or "KHR_materials_specular" or "KHR_materials_volume")) throw new NotSupportedException($"The model needs {x}, which is not supported yet");
        var m = new ModelData(); var bufs = new List<byte[]>(); foreach (var b in j["buffers"] as JsonArray ?? new()) bufs.Add((string)b["uri"] is { } u ? Uri_(u, beside) : bin ?? throw new InvalidDataException("The model's data is missing")); var views = j["bufferViews"] as JsonArray ?? new(); var acc = j["accessors"] as JsonArray ?? new(); ReadOnlySpan<byte> View(int i) { var v = views[i]; return bufs[I(v["buffer"], 0)].AsSpan(I(v["byteOffset"], 0), I(v["byteLength"], 0)); }
        static int Size(int c) => c switch { 5120 or 5121 => 1, 5122 or 5123 => 2, _ => 4 }; static int Comps(string t) => t switch { "SCALAR" => 1, "VEC2" => 2, "VEC3" => 3, "VEC4" or "MAT2" => 4, "MAT3" => 9, _ => 16 };
        float[] Floats(int i, out int comps) { var a = acc[i]; int n = I(a["count"], 0), ct = I(a["componentType"], 5126); comps = Comps((string)a["type"]); var o = new float[n * comps]; bool norm = (bool?)a["normalized"] ?? false; int cs = Size(ct); if (ct == 5126 && BitConverter.IsLittleEndian && a["bufferView"] is { } fv && a["sparse"] == null) { int step = I(views[I(fv)]["byteStride"], 0); if (step == 0 || step == comps * 4) { View(I(fv)).Slice(I(a["byteOffset"], 0), o.Length * 4).CopyTo(System.Runtime.InteropServices.MemoryMarshal.AsBytes(o.AsSpan())); return o; } } float One(ReadOnlySpan<byte> s, int p) => ct switch { 5126 => BinaryPrimitives.ReadSingleLittleEndian(s[p..]), 5120 => norm ? MathF.Max((sbyte)s[p] / 127f, -1) : (sbyte)s[p], 5121 => norm ? s[p] / 255f : s[p], 5122 => norm ? MathF.Max(BinaryPrimitives.ReadInt16LittleEndian(s[p..]) / 32767f, -1) : BinaryPrimitives.ReadInt16LittleEndian(s[p..]), 5123 => norm ? BinaryPrimitives.ReadUInt16LittleEndian(s[p..]) / 65535f : BinaryPrimitives.ReadUInt16LittleEndian(s[p..]), _ => BinaryPrimitives.ReadUInt32LittleEndian(s[p..]) }; if (a["bufferView"] is { } bv) { var s = View(I(bv)); int off = I(a["byteOffset"], 0), stride = I(views[I(bv)]["byteStride"], cs * comps); if (stride == 0) stride = cs * comps; for (int k = 0; k < n; k++) for (int c = 0; c < comps; c++) o[k * comps + c] = One(s, off + k * stride + c * cs); } if (a["sparse"] is { } sp) { int sn = I(sp["count"], 0); var ix = sp["indices"]; var vs = sp["values"]; var si = View(I(ix["bufferView"])); var sv = View(I(vs["bufferView"])); int it = I(ix["componentType"]), io = I(ix["byteOffset"], 0), vo = I(vs["byteOffset"], 0); for (int k = 0; k < sn; k++) { int p = io + k * Size(it); int e = it == 5121 ? si[p] : it == 5123 ? BinaryPrimitives.ReadUInt16LittleEndian(si[p..]) : (int)BinaryPrimitives.ReadUInt32LittleEndian(si[p..]); for (int c = 0; c < comps; c++) o[e * comps + c] = One(sv, vo + (k * comps + c) * cs); } } return o; }
        int[] Ints(int i) { var a = acc[i]; int n = I(a["count"], 0), ct = I(a["componentType"], 5123), cs = Size(ct); var o = new int[n]; var s = View(I(a["bufferView"])); int off = I(a["byteOffset"], 0), stride = I(views[I(a["bufferView"])]["byteStride"], cs); for (int k = 0; k < n; k++) { int p = off + k * stride; o[k] = ct == 5121 ? s[p] : ct == 5123 ? BinaryPrimitives.ReadUInt16LittleEndian(s[p..]) : (int)BinaryPrimitives.ReadUInt32LittleEndian(s[p..]); } return o; }
        var images = j["images"] as JsonArray ?? new(); var samplers = j["samplers"] as JsonArray ?? new(); foreach (var t in j["textures"] as JsonArray ?? new()) { int src = I(t["extensions"]?["EXT_texture_webp"]?["source"], I(t["source"])); var x = new ModelData.Tex(); if (src >= 0) { var im = images[src]; x.name = (string)im["name"] ?? ""; if ((string)im["uri"] is { } u) { x.file = u.StartsWith("data:") ? null : Uri.UnescapeDataString(u); x.data = Uri_(u, beside, false); if (x.name == "" && x.file != null) x.name = System.IO.Path.GetFileNameWithoutExtension(x.file); } else if (im["bufferView"] is { } bv) x.data = View(I(bv)).ToArray(); } if (x.name == "") x.name = "Image " + Math.Max(0, src); if (t["sampler"] is { } sm) { var s = samplers[I(sm)]; x.wrap = I(s["wrapS"], 10497) switch { 33071 => TextureWrapMode.Clamp, 33648 => TextureWrapMode.Mirror, _ => TextureWrapMode.Repeat }; if (I(s["magFilter"], 9729) == 9728) x.filter = FilterMode.Point; } m.textures.Add(x); }
        foreach (var t in j["materials"] as JsonArray ?? new()) { var x = new ModelData.Mat { name = (string)t["name"] ?? "Material " + m.materials.Count, packed = true, metallic = 1, roughness = 1 }; var p = t["pbrMetallicRoughness"]; var ext = t["extensions"]; void Uv(JsonNode n) { if (n?["extensions"]?["KHR_texture_transform"] is { } tr) { var s = Fs(tr["scale"]) ?? [1, 1]; var o = Fs(tr["offset"]) ?? [0, 0]; x.tiling = new(s[0], s[1]); x.offset = new(o[0], 1 - o[1] - s[1]); } } if (ext?["KHR_materials_pbrSpecularGlossiness"] is { } sg) { var c = Fs(sg["diffuseFactor"]) ?? [1, 1, 1, 1]; x.color = new Color(c[0], c[1], c[2], c[3]).gamma; x.baseTex = I(sg["diffuseTexture"]?["index"]); x.metallic = 0; x.roughness = 1 - N(sg["glossinessFactor"], 1); x.packed = false; Uv(sg["diffuseTexture"]); } else { var c = Fs(p?["baseColorFactor"]) ?? [1, 1, 1, 1]; x.color = new Color(c[0], c[1], c[2], c[3]).gamma; x.baseTex = I(p?["baseColorTexture"]?["index"]); x.metallic = N(p?["metallicFactor"], 1); x.roughness = N(p?["roughnessFactor"], 1); x.metalTex = x.roughTex = I(p?["metallicRoughnessTexture"]?["index"]); Uv(p?["baseColorTexture"]); } var e = Fs(t["emissiveFactor"]) ?? [0, 0, 0]; x.emission = new Color(e[0], e[1], e[2]).gamma; x.emissionStrength = N(ext?["KHR_materials_emissive_strength"]?["emissiveStrength"], 1); x.emissionTex = I(t["emissiveTexture"]?["index"]); x.normalTex = I(t["normalTexture"]?["index"]); x.normalScale = N(t["normalTexture"]?["scale"], 1); x.occlusionTex = I(t["occlusionTexture"]?["index"]); x.twoSided = (bool?)t["doubleSided"] ?? false; x.unlit = ext?["KHR_materials_unlit"] != null; x.surface = (string)t["alphaMode"] switch { "MASK" => SurfaceType.Cutout, "BLEND" => SurfaceType.Transparent, _ => SurfaceType.Opaque }; x.cutoff = N(t["alphaCutoff"], .5f); m.materials.Add(x); }
        var skins = new List<ModelData.Skin>(); foreach (var s in j["skins"] as JsonArray ?? new()) { var b = (s["joints"] as JsonArray).Select(x => I(x)).ToArray(); var bind = new Matrix4x4[b.Length]; float[] f = s["inverseBindMatrices"] is { } ib ? Floats(I(ib), out _) : null; for (int i = 0; i < b.Length; i++) { if (f == null) { bind[i] = Matrix4x4.identity; continue; } var k = f.AsSpan(i * 16, 16); bind[i] = new() { m00 = k[0], m10 = -k[1], m20 = -k[2], m01 = -k[4], m11 = k[5], m21 = k[6], m02 = -k[8], m12 = k[9], m22 = k[10], m03 = -k[12], m13 = k[13], m23 = k[14], m33 = 1 }; } skins.Add(new() { bones = b, bind = bind }); }
        var meshes = j["meshes"] as JsonArray ?? new(); foreach (var g in meshes) { var o = new ModelData.Geo { name = (string)g["name"] ?? "Mesh " + m.meshes.Count }; var v = new List<Vector3>(); var n = new List<Vector3>(); var tan = new List<Vector4>(); var uv = new List<Vector2>(); var uv2 = new List<Vector2>(); var col = new List<Color>(); var w = new List<BoneWeight>(); bool hn = true, ht = true, hu = false, hu2 = false, hc = false, hw = false; var names = (g["extras"]?["targetNames"] as JsonArray)?.Select(x => (string)x).ToArray(); var seen = new Dictionary<string, int>(); var defw = Fs(g["weights"]);
            foreach (var p in g["primitives"] as JsonArray ?? new()) { int mode = I(p["mode"], 4); if (mode is not (4 or 5 or 6)) continue; if (p["extensions"]?["KHR_draco_mesh_compression"] != null) throw new NotSupportedException("The model is compressed with Draco. Save it without compression"); var a = p["attributes"]; if (a["POSITION"] == null) continue; var key = a.ToJsonString() + p["targets"]?.ToJsonString(); if (!seen.TryGetValue(key, out int bas)) { bas = seen[key] = v.Count; var f = Floats(I(a["POSITION"]), out _); int c = f.Length / 3; for (int i = 0; i < c; i++) v.Add(P(f, i * 3)); if (a["NORMAL"] is { } an) { f = Floats(I(an), out _); for (int i = 0; i < c; i++) n.Add(P(f, i * 3)); } else { hn = false; for (int i = 0; i < c; i++) n.Add(default); } if (a["TANGENT"] is { } at) { f = Floats(I(at), out _); for (int i = 0; i < c; i++) tan.Add(new(-f[i * 4], f[i * 4 + 1], f[i * 4 + 2], -f[i * 4 + 3])); } else { ht = false; for (int i = 0; i < c; i++) tan.Add(new(1, 0, 0, 1)); } void Uv(string s, List<Vector2> l, ref bool has) { if (a[s] is { } u) { has = true; var q = Floats(I(u), out _); for (int i = 0; i < c; i++) l.Add(new(q[i * 2], 1 - q[i * 2 + 1])); } else for (int i = 0; i < c; i++) l.Add(default); } Uv("TEXCOORD_0", uv, ref hu); Uv("TEXCOORD_1", uv2, ref hu2); if (a["COLOR_0"] is { } ac) { hc = true; f = Floats(I(ac), out int k); for (int i = 0; i < c; i++) col.Add(new(f[i * k], f[i * k + 1], f[i * k + 2], k > 3 ? f[i * k + 3] : 1)); } else for (int i = 0; i < c; i++) col.Add(Color.white); if (a["JOINTS_0"] is { } aj && a["WEIGHTS_0"] is { } aw) { hw = true; var q = Floats(I(aj), out _); f = Floats(I(aw), out _); float[] q1 = null, f1 = null; if (a["JOINTS_1"] is { } aj1 && a["WEIGHTS_1"] is { } aw1) { q1 = Floats(I(aj1), out _); f1 = Floats(I(aw1), out _); } var all = new (float w, int b)[8]; for (int i = 0; i < c; i++) { for (int k = 0; k < 4; k++) { all[k] = (f[i * 4 + k], (int)q[i * 4 + k]); all[k + 4] = f1 == null ? (0, 0) : (f1[i * 4 + k], (int)q1[i * 4 + k]); } if (f1 != null) Array.Sort(all, (x, y) => y.w.CompareTo(x.w)); float s = all[0].w + all[1].w + all[2].w + all[3].w; s = s > 0 ? 1 / s : 1; w.Add(new() { b0 = all[0].b, b1 = all[1].b, b2 = all[2].b, b3 = all[3].b, weight0 = all[0].w * s, weight1 = all[1].w * s, weight2 = all[2].w * s, weight3 = all[3].w * s }); } } else for (int i = 0; i < c; i++) w.Add(new() { weight0 = 1 });
                    var tg = p["targets"] as JsonArray; if (tg != null) for (int s = 0; s < tg.Count; s++) { while (o.shapes.Count <= s) o.shapes.Add(new() { name = names != null && o.shapes.Count < names.Length ? names[o.shapes.Count] : "Shape " + o.shapes.Count, id = o.shapes.Count, weight = defw != null && o.shapes.Count < defw.Length ? defw[o.shapes.Count] * 100 : 0, dv = [], dn = [] }); var sh = o.shapes[s]; Array.Resize(ref sh.dv, v.Count); Array.Resize(ref sh.dn, v.Count); if (tg[s]["POSITION"] is { } dp) { f = Floats(I(dp), out _); for (int i = 0; i < c; i++) sh.dv[bas + i] = P(f, i * 3); } if (tg[s]["NORMAL"] is { } dn) { f = Floats(I(dn), out _); for (int i = 0; i < c; i++) sh.dn[bas + i] = P(f, i * 3); } } }
                int cnt = v.Count - bas; var ix = p["indices"] is { } pi ? Ints(I(pi)) : Enumerable.Range(0, I(acc[I(a["POSITION"])]["count"], cnt)).ToArray(); var tr = new List<int>(); void T(int x, int y, int z) { if (x == y || y == z || x == z) return; tr.Add(bas + x); tr.Add(bas + z); tr.Add(bas + y); } if (mode == 4) for (int i = 0; i + 2 < ix.Length; i += 3) T(ix[i], ix[i + 1], ix[i + 2]); else if (mode == 5) for (int i = 0; i + 2 < ix.Length; i++) { if ((i & 1) == 0) T(ix[i], ix[i + 1], ix[i + 2]); else T(ix[i + 1], ix[i], ix[i + 2]); } else for (int i = 1; i + 1 < ix.Length; i++) T(ix[0], ix[i], ix[i + 1]); o.parts.Add((I(p["material"]), tr.ToArray())); }
            foreach (var s in o.shapes) { Array.Resize(ref s.dv, v.Count); Array.Resize(ref s.dn, v.Count); } o.v = v.ToArray(); if (hn) o.n = n.ToArray(); if (ht && hn) o.tan = tan.ToArray(); if (hu) o.uv = uv.ToArray(); if (hu2) o.uv2 = uv2.ToArray(); if (hc) o.col = col.ToArray(); if (hw) o.w = w.ToArray(); m.meshes.Add(o); }
        var ns = j["nodes"] as JsonArray ?? new(); var lights = j["extensions"]?["KHR_lights_punctual"]?["lights"] as JsonArray; var cams = j["cameras"] as JsonArray; foreach (var n in ns) { var o = new ModelData.Node { name = (string)n["name"] ?? "", mesh = I(n["mesh"]), weights = Fs(n["weights"])?.Select(x => x * 100).ToArray() }; if (n["skin"] is { } sk) o.skin = skins[I(sk)]; if (Fs(n["matrix"]) is { Length: 16 } k) { var x = new Matrix4x4 { m00 = k[0], m10 = -k[1], m20 = -k[2], m01 = -k[4], m11 = k[5], m21 = k[6], m02 = -k[8], m12 = k[9], m22 = k[10], m03 = -k[12], m13 = k[13], m23 = k[14], m33 = 1 }; Split(x, out o.t, out o.r, out o.s); } else { if (Fs(n["translation"]) is { } t) o.t = P(t); if (Fs(n["rotation"]) is { } r) o.r = Q(r); if (Fs(n["scale"]) is { } s) o.s = new(s[0], s[1], s[2]); } if (n["extensions"]?["KHR_lights_punctual"]?["light"] is { } li && lights != null) { var l = lights[I(li)]; var c = Fs(l["color"]) ?? [1, 1, 1]; o.extra = (1, (string)l["type"] switch { "directional" => 1, "spot" => 2, _ => 0 }, new Color(c[0], c[1], c[2]).gamma, N(l["intensity"], 1), N(l["spot"]?["outerConeAngle"], .7854f) * Mathf.Rad2Deg * 2, N(l["range"], 0), 1); } else if (n["camera"] is { } cm && cams != null) { var c = cams[I(cm)]; var pr = c["perspective"]; var or = c["orthographic"]; o.extra = (2, or != null ? 1 : 0, default, N(or?["ymag"], 5), N(pr?["yfov"], 1) * Mathf.Rad2Deg, N((pr ?? or)?["znear"], .1f), N((pr ?? or)?["zfar"], 1000)); } m.nodes.Add(o); }
        for (int i = 0; i < ns.Count; i++) foreach (var c in ns[i]["children"] as JsonArray ?? new()) { int k = I(c); if (k >= 0 && k < m.nodes.Count && k != i) m.nodes[k].parent = i; } foreach (var s in skins) foreach (var b in s.bones) m.nodes[b].bone = true;
        m.tops = ((j["scenes"] as JsonArray)?.ElementAtOrDefault(I(j["scene"], 0))?["nodes"] as JsonArray)?.Select(x => I(x)).ToArray(); m.scene = (string)(j["scenes"] as JsonArray)?.ElementAtOrDefault(I(j["scene"], 0))?["name"] ?? "";
        // keep only the default scene
        if ((j["scenes"] as JsonArray)?[I(j["scene"], 0)]?["nodes"] is JsonArray tops && j["scenes"].AsArray().Count > 1) { var keep = tops.Select(x => I(x)).ToHashSet(); foreach (var x in m.nodes.Select((n, i) => (n, i)).Where(x => x.n.parent < 0 && !keep.Contains(x.i))) x.n.hidden = true; }
        var times = new Dictionary<int, float[]>(); foreach (var a in j["animations"] as JsonArray ?? new()) { var o = new ModelData.Anim { name = (string)a["name"] ?? "Animation " + m.anims.Count }; var ss = a["samplers"] as JsonArray; foreach (var c in a["channels"] as JsonArray ?? new()) { var tg = c["target"]; int node = I(tg["node"]); if (node < 0) continue; var s = ss[I(c["sampler"])]; var path = (string)tg["path"]; int ti = I(s["input"]); if (!times.TryGetValue(ti, out var t)) times[ti] = t = Floats(ti, out _); var v = Floats(I(s["output"]), out _); var ip = (string)s["interpolation"] ?? "LINEAR"; if (t.Length == 0) continue; o.length = Mathf.Max(o.length, t[^1]); int comps = path switch { "rotation" => 4, "weights" => v.Length / t.Length / (ip == "CUBICSPLINE" ? 3 : 1), _ => 3 }; if (comps == 0) continue; void Fix(float[] f) { if (path == "translation") for (int i = 0; i + 2 < f.Length; i += 3) f[i] = -f[i]; else if (path == "rotation") for (int i = 0; i + 3 < f.Length; i += 4) { f[i + 1] = -f[i + 1]; f[i + 2] = -f[i + 2]; } else if (path == "weights") for (int i = 0; i < f.Length; i++) f[i] *= 100; } Fix(v); float[] val = v, tn = null; if (ip == "CUBICSPLINE") { val = new float[t.Length * comps]; tn = new float[t.Length * comps * 2]; for (int i = 0; i < t.Length; i++) { Array.Copy(v, i * comps * 3, tn, i * comps * 2, comps); Array.Copy(v, i * comps * 3 + comps, val, i * comps, comps); Array.Copy(v, i * comps * 3 + comps * 2, tn, i * comps * 2 + comps, comps); } } if (path == "weights") for (int k = 0; k < comps; k++) o.channels.Add(new() { node = node, path = ModelData.Path.Shape, shape = k, times = t, step = ip == "STEP", values = Enumerable.Range(0, t.Length).Select(i => val[i * comps + k]).ToArray(), tangents = tn == null ? null : Enumerable.Range(0, t.Length * 2).Select(i => tn[i * comps + k]).ToArray() }); else o.channels.Add(new() { node = node, path = path switch { "translation" => ModelData.Path.Move, "rotation" => ModelData.Path.Turn, _ => ModelData.Path.Scale }, times = t, values = val, tangents = tn, step = ip == "STEP" }); } if (o.channels.Count > 0) m.anims.Add(o); }
        return m; }
    static byte[] Uri_(string u, Func<string, byte[]> beside, bool need = true) { if (u.StartsWith("data:")) { int i = u.IndexOf(','); return Convert.FromBase64String(u[(i + 1)..]); } var f = Uri.UnescapeDataString(u); var r = beside?.Invoke(f); return r ?? (need ? throw new FileNotFoundException($"The model needs the file '{f}' beside it") : null); }
    internal static void Split(Matrix4x4 m, out Vector3 t, out Quaternion r, out Vector3 s) { t = new(m.m03, m.m13, m.m23); Vector3 x = new(m.m00, m.m10, m.m20), y = new(m.m01, m.m11, m.m21), z = new(m.m02, m.m12, m.m22); s = new(x.magnitude, y.magnitude, z.magnitude); if (Vector3.Dot(Vector3.Cross(x, y), z) < 0) { s.x = -s.x; x = -x; } r = s.y > 1e-9f && s.z > 1e-9f ? Quaternion.LookRotation(z / s.z, y / s.y) : Quaternion.identity; }
}
/// FBX and OBJ, read by native/model.cpp.
static unsafe class Fbx {
    /// The material files an OBJ names, one after the other. They come from the project or the packed game, which has no folder on the disk.
    static byte[] Mtl(byte[] d, string path, Func<string, byte[]> beside)
    {
        if (beside == null || !path.EndsWith(".obj", StringComparison.OrdinalIgnoreCase)) return [];
        var all = new MemoryStream(); var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Add(string f) { if (f != "" && seen.Add(f) && beside(f) is { } b) { all.Write(b); all.WriteByte((byte)'\n'); } }
        var left = d.AsSpan(); var word = "mtllib"u8;
        while (left.Length > 0)
        {
            int n = left.IndexOf((byte)'\n'); var line = (n < 0 ? left : left[..n]).Trim(" \t\r"u8); left = n < 0 ? default : left[(n + 1)..];
            if (line.Length <= 7 || !line.StartsWith(word) || line[6] is not ((byte)' ' or (byte)'\t')) continue;
            string s = Encoding.UTF8.GetString(line[7..]).Trim().Trim('"'); long was = all.Length; Add(s);
            if (all.Length == was) foreach (var one in s.Split(' ', '\t')) Add(one); // several files on one line
        }
        if (all.Length == 0) Add(System.IO.Path.GetFileNameWithoutExtension(path) + ".mtl");
        return all.ToArray();
    }
    [ThreadStatic] internal static float unit; [DllImport("star3dphys")] static extern void px_model_like(int v); [DllImport("star3dphys")] static extern void px_model_mtl(byte* d, int n); [DllImport("star3dphys")] static extern float px_model_unit(); [DllImport("star3dphys")] static extern int px_model_read(byte* d, int n, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, float scale, int rate); [DllImport("star3dphys")] static extern byte* px_model_data(); [DllImport("star3dphys")] static extern void px_model_done(); [DllImport("star3dphys")] static extern byte* px_model_error(); static readonly object gate = new();
    

    public unsafe static ModelData Read(byte[] d, string path, Func<string, byte[]> beside, bool metres = true, bool like = false)
    {
        byte[] b;
        int at;
        lock (gate)
        {
            int num;
            fixed (byte* d2 = d)
            {
                px_model_like(like ? 1 : 0); var mtl = Mtl(d, path, beside); fixed (byte* m = mtl) px_model_mtl(m, mtl.Length); num = px_model_read(d2, d.Length, path, metres ? 1 : 0, 30);
            }
            if (num == 0)
            {
                string? text = Marshal.PtrToStringUTF8((nint)px_model_error());
                throw new InvalidDataException(((text != null) ? text.Split('\n')[0] : null) ?? "Unknown format");
            }
            unit = px_model_unit(); b = new Span<byte>(px_model_data(), num).ToArray();
            px_model_done();
        }
            unsafe T[] A<T>(int n) where T : unmanaged
            {
                T[] array5 = new T[n];
                int num21 = n * sizeof(T);
                MemoryMarshal.Cast<byte, T>(b.AsSpan(at, num21)).CopyTo(array5);
                at += num21;
                return array5;
            }
            float F()
            {
                float num21 = BinaryPrimitives.ReadSingleLittleEndian(b.AsSpan(at));
                at += 4;
                if (!float.IsFinite(num21))
                {
                    return 0f;
                }
                return num21;
            }
            int I()
            {
                int result = BinaryPrimitives.ReadInt32LittleEndian(b.AsSpan(at));
                at += 4;
                return result;
            }
            Quaternion Q()
            {
                return new Quaternion(F(), F(), F(), F());
            }
            string S()
            {
                int num21 = I();
                string result = Encoding.UTF8.GetString(b, at, num21);
                at += num21;
                return result;
            }
            Vector3 V()
            {
                return new Vector3(F(), F(), F());
            }
        at = 0;
        ModelData modelData = new ModelData { numbers = true };
        I();
        I();
        for (int num2 = I(); num2 > 0; num2--)
        {
            ModelData.Tex tex = new ModelData.Tex
            {
                name = S(),
                file = S().Replace('\\', '/')
            };
            tex.wrap = ((I() == 1) ? TextureWrapMode.Clamp : TextureWrapMode.Repeat);
            int num3 = I();
            if (num3 > 0)
            {
                tex.data = b.AsSpan(at, num3).ToArray();
                at += num3;
            }
            string fileName = Path.GetFileName(tex.file);
            if (fileName != "")
            {
                tex.name = Path.GetFileNameWithoutExtension(fileName);
            }
            if (tex.data == null && beside != null)
            {
                tex.data = beside(tex.file) ?? beside(fileName) ?? beside("textures/" + fileName) ?? beside("Textures/" + fileName);
            }
            modelData.textures.Add(tex);
        }
        for (int num4 = I(); num4 > 0; num4--)
        {
            ModelData.Mat mat = new ModelData.Mat
            {
                name = S()
            };
            mat.color = new Color(F(), F(), F(), F());
            mat.metallic = F();
            mat.roughness = F();
            mat.emission = new Color(F(), F(), F());
            mat.twoSided = I() != 0;
            mat.baseTex = I();
            mat.normalTex = I();
            mat.emissionTex = I();
            mat.occlusionTex = I();
            mat.metalTex = I();
            mat.roughTex = I();
            mat.opacityTex = I();
            mat.tiling = new Vector2(F(), F());
            mat.offset = new Vector2(F(), F());
            if (mat.tiling == Vector2.zero)
            {
                mat.tiling = Vector2.one;
            }
            if (mat.color.a < 0.999f)
            {
                mat.surface = SurfaceType.Transparent;
            }
            else if (mat.opacityTex >= 0 && mat.opacityTex == mat.baseTex)
            {
                mat.surface = SurfaceType.Cutout;
            }
            modelData.materials.Add(mat);
        }
        for (int num5 = I(); num5 > 0; num5--)
        {
            ModelData.Node node = new ModelData.Node
            {
                name = S(),
                parent = I(),
                t = V(),
                r = Q(),
                s = V()
            };
            int num6 = I();
            node.hidden = (num6 & 1) == 0 && (num6 & 2) == 0;
            node.bone = (num6 & 4) != 0;
            node.mesh = I();
            node.mats = A<int>(I());
            switch (I())
            {
            case 1:
            {
                int num7 = I();
                Color item5 = new Color(F(), F(), F());
                float item6 = F();
                float item7 = F();
                ModelData.Node node2 = node;
                node2.extra = (1, num7 switch
                {
                    1 => 1, 
                    2 => 2, 
                    _ => 0, 
                }, item5, item6, item7, 0f, 100f);
                break;
            }
            case 2:
            {
                int item = I();
                float item2 = F();
                float item3 = F();
                float item4 = F();
                node.extra = (2, item, default, 5f, item2, item3, item4);
                break;
            }
            }
            modelData.nodes.Add(node);
        }
        for (int num8 = I(); num8 > 0; num8--)
        {
            ModelData.Geo geo = new ModelData.Geo
            {
                name = S()
            };
            int num9 = I();
            int num10 = I();
            geo.v = A<Vector3>(num9);
            geo.n = A<Vector3>(num9);
            if ((num10 & 8) != 0)
            {
                geo.tan = A<Vector4>(num9);
            }
            if ((num10 & 1) != 0)
            {
                geo.uv = A<Vector2>(num9);
            }
            if ((num10 & 2) != 0)
            {
                geo.uv2 = A<Vector2>(num9);
            }
            if ((num10 & 4) != 0)
            {
                geo.col = A<Color>(num9);
            }
            for (int num11 = I(); num11 > 0; num11--)
            {
                int item8 = I();
                geo.parts.Add((item8, A<int>(I())));
            }
            int num12 = I();
            if (num12 > 0)
            {
                ModelData.Skin skin = new ModelData.Skin
                {
                    bones = new int[num12],
                    bind = new Matrix4x4[num12]
                };
                for (int i = 0; i < num12; i++)
                {
                    skin.bones[i] = I();
                    skin.bind[i] = new Matrix4x4
                    {
                        m00 = F(),
                        m10 = F(),
                        m20 = F(),
                        m01 = F(),
                        m11 = F(),
                        m21 = F(),
                        m02 = F(),
                        m12 = F(),
                        m22 = F(),
                        m03 = F(),
                        m13 = F(),
                        m23 = F(),
                        m33 = 1f
                    };
                }
                geo.skin = skin;
                geo.w = new BoneWeight[num9];
                for (int j = 0; j < num9; j++)
                {
                    geo.w[j] = new BoneWeight
                    {
                        b0 = I(),
                        b1 = I(),
                        b2 = I(),
                        b3 = I(),
                        weight0 = F(),
                        weight1 = F(),
                        weight2 = F(),
                        weight3 = F()
                    };
                }
            }
            for (int num13 = I(); num13 > 0; num13--)
            {
                ModelData.Shape shape = new ModelData.Shape
                {
                    name = S(),
                    id = I(),
                    weight = F()
                };
                bool flag = I() != 0;
                shape.dv = A<Vector3>(num9);
                if (flag)
                {
                    shape.dn = A<Vector3>(num9);
                }
                geo.shapes.Add(shape);
            }
            modelData.meshes.Add(geo);
        }
        List<(ModelData.Anim, List<(int, int, float[], float[])>)> list = new List<(ModelData.Anim, List<(int, int, float[], float[])>)>();
        for (int num14 = I(); num14 > 0; num14--)
        {
            ModelData.Anim a = new ModelData.Anim
            {
                name = S(),
                length = F(),
                rate = F()
            };
            int num15 = I();
            while (num15 > 0)
            {
                int node3 = I();
                C(ModelData.Path.Move, 3);
                C(ModelData.Path.Turn, 4);
                C(ModelData.Path.Scale, 3);
                num15--;
                void C(ModelData.Path p, int w)
                {
                    int num21 = I();
                    if (num21 != 0)
                    {
                        float[] array5 = new float[num21];
                        float[] array6 = new float[num21 * w];
                        for (int m = 0; m < num21; m++)
                        {
                            array5[m] = F();
                            for (int n = 0; n < w; n++)
                            {
                                array6[m * w + n] = F();
                            }
                        }
                        a.channels.Add(new ModelData.Channel
                        {
                            node = node3,
                            path = p,
                            times = array5,
                            values = array6
                        });
                    }
                }
            }
            List<(int, int, float[], float[])> list2 = new List<(int, int, float[], float[])>();
            for (int num16 = I(); num16 > 0; num16--)
            {
                int item9 = I();
                int item10 = I();
                int num17 = I();
                float[] array = new float[num17];
                float[] array2 = new float[num17];
                for (int k = 0; k < num17; k++)
                {
                    array[k] = F();
                    array2[k] = F();
                }
                list2.Add((item9, item10, array, array2));
            }
            list.Add((a, list2));
            modelData.anims.Add(a);
        }
        int[] array3 = A<int>(I());
        foreach (var item11 in list)
        {
            var (anim, _) = item11;
            foreach (var item12 in item11.Item2)
            {
                var (el, num18, array4, values) = item12;
                if (array4.Length == 0)
                {
                    continue;
                }
                if (num18 == 1 && el < array3.Length && array3[el] >= 0)
                {
                    anim.channels.Add(new ModelData.Channel
                    {
                        node = array3[el],
                        path = ModelData.Path.Visible,
                        times = array4,
                        values = values,
                        step = true
                    });
                }
                else
                {
                    if (num18 != 0)
                    {
                        continue;
                    }
                    for (int l = 0; l < modelData.meshes.Count; l++)
                    {
                        int num19 = modelData.meshes[l].shapes.FindIndex((ModelData.Shape x) => x.id == el);
                        if (num19 < 0)
                        {
                            continue;
                        }
                        for (int num20 = 0; num20 < modelData.nodes.Count; num20++)
                        {
                            if (modelData.nodes[num20].mesh == l)
                            {
                                anim.channels.Add(new ModelData.Channel
                                {
                                    node = num20,
                                    path = ModelData.Path.Shape,
                                    shape = num19,
                                    times = array4,
                                    values = values
                                });
                            }
                        }
                    }
                }
            }
        }
        return modelData;
    }
}
public enum ModelRig
{
    None,
    Generic,
    Humanoid,
    Legacy
} public enum ModelMaterials
{
    None,
    FromFile,
    Standard
}
/// How a model file is read. Kept in its .meta file.
[Serializable] public sealed class ModelSettings { [Min(.0001f)] public float scale = 1; public bool importBlendShapes = true, importVisibility = true, importCameras = true, importLights = true, generateColliders; [HideInInspector]
public bool calculateNormals; public ModelMaterials materials = ModelMaterials.FromFile; public ModelRig rig = ModelRig.Generic; public bool importAnimation = true; public string rootBone = ""; public List<ClipSettings> clips = new(); public List<BonePick> human = new(); public List<MaterialSwap> swaps = new(); 
    [Tooltip("Turns the units written in the file, such as centimetres, into metres")]
    public bool convertUnits = true;

    public bool importDeformPercent = true;

    public bool preserveHierarchy; [Tooltip("Lays the objects out as Unity does: a single top object becomes the model itself, and turned axes stay on the top objects")] public bool unityLayout;

    public bool sortHierarchyByName;

    public MeshOptimizationFlags optimizeMesh;

    [Tooltip("Makes lighter copies that are drawn from far away")]
    public bool generateMeshLods;

    [Tooltip("Makes lighter copies that are drawn from far away")]
    public bool discardOddLevels;

    [Tooltip("Makes lighter copies that are drawn from far away")]
    public bool limitLods;

    [Range(1f, 8f)]
    public int maximumLevels = 4;

    public bool weldVertices = true;

    public ModelNormals normals;

    public ModelNormals blendShapeNormals;

    public NormalsMode normalsMode = NormalsMode.AreaAndAngleWeighted;

    public SmoothnessSource smoothnessSource = SmoothnessSource.FromAngle;

    [Range(0f, 180f)]
    public float smoothingAngle = 60f;

    public ModelTangents tangents = ModelTangents.CalculateMikktspace;

    public bool swapUVs;

    public bool generateLightmapUVs;

    [Range(0f, 180f)]
    [Tooltip("Faces that meet at more than this angle are cut apart")]
    public float hardAngle = 88f;

    [Range(1f, 64f)]
    public int packMargin = 4;

    [Tooltip("Reads plain colors as they look on a screen")]
    public bool sRGBAlbedoColors = true;

    public MaterialNaming naming = MaterialNaming.FromModelsMaterial;

    public MaterialSearch search = MaterialSearch.RecursiveUp;

    public bool resampleCurves = true;

    public AnimationCompression animationCompression;

    [Min(0f)]
    public float rotationError = 0.5f;

    [Min(0f)]
    public float positionError = 0.5f;

    [Min(0f)]
    public float scaleError = 0.5f;

    public bool removeConstantScaleCurves;

    [HideInInspector]
    public HumanSettings humanSettings = new HumanSettings();

    public AvatarSource avatarFrom;

    public Avatar sourceAvatar;

    [Range(1f, 4f)]
    public int maxBones = 4;

    [Range(0f, 0.5f)]
    public float minBoneWeight = 0.001f;

    public bool stripBones;
}
[Serializable] public sealed class ClipSettings { public string name = "", take = ""; public float start, end; public bool loop, loopPose, mirror; public bool bakeRotation, bakeY, bakeXZ; public float cycleOffset; public List<AnimationEvent> events = new(); 
    /// Start and end count pictures and events count from 0 to 1, the way Unity writes them, until the file is read.
    [HideInInspector] public bool frames; internal void Seconds(float rate, float whole) { if (!frames && !(end > whole + .5f && end == MathF.Floor(end))) return; frames = false; start /= rate; end /= rate; additivePoseTime /= rate; float l = (end > start ? end : whole) - start; foreach (var e in events) e.time *= l; if (l > 0) foreach (var c in curves) if (c.curve is { length: > 0 }) c.curve = new AnimationCurve(c.curve.keys.Select(k => { k.time *= l; k.inTangent /= l; k.outTangent /= l; return k; }).ToArray()) { preWrapMode = c.curve.preWrapMode, postWrapMode = c.curve.postWrapMode }; }
    internal ClipSettings Counted(float rate, float whole) { var c = (ClipSettings)MemberwiseClone(); c.events = events.Select(e => e.Copy()).ToList(); if (frames) return c; c.frames = true; float l = Mathf.Max(1e-5f, (end > start ? end : whole) - start); foreach (var e in c.events) e.time /= l; c.start *= rate; c.end *= rate; c.additivePoseTime *= rate; return c; }
    public RootBasis rotationBasis;

    public float rotationOffset;

    public HeightBasis heightBasis;

    public float heightOffset;

    public PlaneBasis planeBasis;

    public bool additiveReferencePose;

    [Min(0f)]
    public float additivePoseTime;

    public MaskSource maskFrom;

    public AvatarMask mask;

    [HideInInspector]
    public List<string> masked = new List<string>();

    public List<ClipCurve> curves = new List<ClipCurve>();

    public static readonly string[] Parts = new string[9] { "Root", "Body", "Head", "LeftArm", "RightArm", "LeftFingers", "RightFingers", "LeftLeg", "RightLeg" };

    internal AvatarMask Mask()
    {
        if (maskFrom == MaskSource.CopyFromOtherMask)
        {
            return mask;
        }
        if (maskFrom != MaskSource.CreateFromThisModel || masked.Count == 0)
        {
            return null;
        }
        return new AvatarMask
        {
            root = Y("Root"),
            body = Y("Body"),
            head = Y("Head"),
            leftArm = Y("LeftArm"),
            rightArm = Y("RightArm"),
            leftFingers = Y("LeftFingers"),
            rightFingers = Y("RightFingers"),
            leftLeg = Y("LeftLeg"),
            rightLeg = Y("RightLeg")
        };
        bool Y(string n)
        {
            return !masked.Contains("#" + n);
        }
    }
} [Serializable] public sealed class BonePick { public string human = "", bone = ""; } [Serializable] public sealed class MaterialSwap { public string name = ""; public Material material; }
/// An imported model: a prefab whose objects come from the file, plus the meshes, materials, pictures and clips inside it.
public sealed class ModelAsset : PrefabAsset {
    public ModelSettings settings = new(); readonly Dictionary<string, Asset> parts = new(); public IReadOnlyDictionary<string, Asset> Parts { get { _ = Root; return parts; } } public ModelData source; public Avatar avatar; public string problem;
    Dictionary<string, Asset> before; /// Takes the settings that point to other files. When one of those asked for a part of this model meanwhile, the model is put together again around the pictures it already gave away.
    internal void Wear(ModelSettings full) { settings = full; if (!Built) return; before = new(parts); Unbuild(); _ = Root; before = null; }
    public Asset Part(string key) { _ = Root; return parts.GetValueOrDefault(key) ?? (key.StartsWith("texture/") && source?.textures.FirstOrDefault(t => t.rel != null && t.name == key[8..]) is { } o && GameFiles.Current?.GuidOf(o.rel) is { } g ? Assets.Get(g, typeof(Texture2D)) : null); } static long Id(string s) { ulong h = 14695981039346656037; foreach (var c in s) h = (h ^ c) * 1099511628211; return (long)(h >> 14) + 1; }
    T Add<T>(string kind, string name, T a) where T : Asset { var k = kind + "/" + name; for (int i = 1; parts.ContainsKey(k); i++) k = $"{kind}/{name} {i}"; if (a is Texture2D && before != null && before.TryGetValue(k, out var had) && had is T given) { parts[k] = had; return given; } a.name = k[(kind.Length + 1)..]; a.guid = guid + "#" + k; a.assetPath = assetPath; parts[k] = a; return a; }
    /// What import scripts of the project changed.
    internal byte[] after; protected override GameObject Load() { try { var made = Build(); return after == null ? made : ModelChanges.Put(this, made, after); } catch (Exception e) { problem = e.Message; Debug.LogError($"{assetPath}: {e.Message}"); parts.Clear(); return new GameObject(name, (Scene)null) { assetGuid = guid }; } }
    private GameObject Build()
{
    Animation animation = null;
    parts.Clear();
    ModelData d = source;
    d.Paths();
    ModelSettings st = settings;
    float k = st.scale * (st.unityLayout && st.convertUnits ? d.unit : 1);
    Dictionary<(int, bool), Texture2D> tex = new Dictionary<(int, bool), Texture2D>();
    Material[] mats = new Material[d.materials.Count];
    for (int i = 0; i < mats.Length; i++)
    {
        ModelData.Mat mat = d.materials[i];
        if (st.materials == ModelMaterials.None)
        {
            mats[i] = Material.Default;
            continue;
        }
        Color color;
        if (!st.sRGBAlbedoColors)
        {
            Color gamma = mat.color.gamma;
            gamma.a = mat.color.a;
            color = gamma;
        }
        else
        {
            color = mat.color;
        }
        Color color2 = color;
        if (st.materials == ModelMaterials.Standard)
        {
            mats[i] = Add("material", NameOf(mat, i), new Material
            {
                color = color2,
                surface = mat.surface,
                cutoff = mat.cutoff,
                doubleSided = mat.twoSided,
                mainTexture = Tex(mat.baseTex, lin: false),
                tiling = mat.tiling,
                offset = mat.offset
            });
            foreach (MaterialSwap swap in st.swaps)
            {
                if (swap.name == mats[i].name && swap.material != null)
                {
                    mats[i] = swap.material;
                }
            }
            continue;
        }
        Material material = new Material
        {
            color = color2,
            metallic = mat.metallic,
            smoothness = 1f - mat.roughness,
            cutoff = mat.cutoff,
            doubleSided = mat.twoSided,
            surface = mat.surface,
            shading = (mat.unlit ? MaterialShader.Unlit : MaterialShader.Lit),
            normalScale = mat.normalScale,
            emission = mat.emission,
            emissionIntensity = mat.emissionStrength,
            tiling = mat.tiling,
            offset = mat.offset,
            mainTexture = Tex(mat.baseTex, lin: false),
            normalMap = Tex(mat.normalTex, lin: true),
            emissionMap = Tex(mat.emissionTex, lin: false),
            occlusionMap = Tex(mat.occlusionTex, lin: true)
        };
        if (mat.packed && mat.metalTex >= 0)
        {
            material.maskMap = Tex(mat.metalTex, lin: true);
        }
        mats[i] = Add("material", NameOf(mat, i), material);
        foreach (MaterialSwap swap2 in st.swaps)
        {
            if (swap2.name == mats[i].name && swap2.material != null)
            {
                mats[i] = swap2.material;
            }
        }
    }
    ModelData.Geo[] ready = new ModelData.Geo[d.meshes.Count];
    Mesh[] meshes = new Mesh[d.meshes.Count];
    Dictionary<(int, ModelData.Skin), Mesh> skinned = new Dictionary<(int, ModelData.Skin), Mesh>();
    (ModelData.Node n, int i)[] tops = (from x in d.nodes.Select((ModelData.Node item, int item2) => (n: item, i: item2))
        where x.n.parent < 0 && !x.n.hidden
        select x).ToArray();
    int single = ((tops.Length == 1) ? tops[0].i : (-1));
    bool fileRoot = !(st.unityLayout && d.scene != null) && !st.preserveHierarchy && single >= 0 && d.nodes[single].mesh < 0 && !d.nodes[single].bone && d.nodes[single].name == "Node" && d.nodes[single].t == Vector3.zero && Quaternion.Angle(d.nodes[single].r, Quaternion.identity) < 0.01f && d.nodes[single].s == Vector3.one; int only = -1; if (st.unityLayout && d.scene != null) only = d.anims.Count == 0 ? single : -1 /* movements need an object above them */; else if (st.unityLayout && !st.preserveHierarchy && single >= 0 && !d.nodes[single].bone) { /* a skeleton stays below the model itself */ if (!fileRoot) only = single; else { var under = Enumerable.Range(0, d.nodes.Count).Where(i => d.nodes[i].parent == single && !d.nodes[i].hidden).Take(2).ToArray(); if (under.Length == 1 && !d.nodes[under[0]].bone) only = under[0]; } }
    GameObject root = new GameObject(name ?? "Model", (Scene)null, (Type)null)
    {
        fileId = 1L,
        assetGuid = guid
    };
    root.transform.fileId = 2L;
    GameObject[] go = new GameObject[d.nodes.Count];
    string[] paths = new string[d.nodes.Count];
    for (int num = 0; num < go.Length; num++)
    {
        if (!Dead(num))
        {
            Make(num);
        }
    }
    if (st.sortHierarchyByName)
    {
        Sort(root.transform);
    }
    for (int num2 = 0; num2 < go.Length; num2++)
    {
        ModelData.Node n = d.nodes[num2];
        GameObject gameObject = go[num2];
        if (gameObject == null)
        {
            continue;
        }
        if (n.hidden && st.importVisibility && n.parent >= 0)
        {
            gameObject.ActiveRaw = false;
        }
        if (n.mesh >= 0 && n.mesh < d.meshes.Count && d.meshes[n.mesh].v.Length != 0)
        {
            ModelData.Geo geo = d.meshes[n.mesh];
            ModelData.Skin skin = n.skin ?? geo.skin;
            if (geo.w == null)
            {
                skin = null;
            }
            Mesh mesh = MeshOf(n.mesh, skin);
            Renderer renderer;
            if (skin != null || mesh.blendShapeCount > 0)
            {
                SkinnedMeshRenderer skinnedMeshRenderer = Comp<SkinnedMeshRenderer>(gameObject, num2, "SMR");
                skinnedMeshRenderer.sharedMesh = mesh;
                if (skin != null)
                {
                    skinnedMeshRenderer.bones = skin.bones.Select((int b) => (b >= go.Length) ? null : go[b]?.transform).ToArray();
                    skinnedMeshRenderer.rootBone = skinnedMeshRenderer.bones.FirstOrDefault((Transform b) => (object)b != null);
                }
                float[] blendShapeWeights = ((!st.importDeformPercent) ? Array.Empty<float>() : (n.weights ?? geo.shapes.Select((ModelData.Shape x) => x.weight).ToArray()));
                if (st.importBlendShapes && blendShapeWeights.Any((float x) => x != 0f))
                {
                    skinnedMeshRenderer.blendShapeWeights = blendShapeWeights;
                }
                renderer = skinnedMeshRenderer;
            }
            else
            {
                Comp<MeshFilter>(gameObject, num2, "MF").sharedMesh = mesh;
                renderer = Comp<MeshRenderer>(gameObject, num2, "MR");
            }
            renderer.sharedMaterials = geo.parts.Select(((int mat, int[] tri) p, int x) =>
            {
                int[] mats2 = n.mats;
                int num5;
                if (mats2 == null || mats2.Length <= 0)
                {
                    if (n.mats == null)
                    {
                        (num5, _) = p;
                    }
                    else
                    {
                        num5 = -1;
                    }
                }
                else
                {
                    num5 = ((p.mat >= 0 && p.mat < mats2.Length) ? mats2[p.mat] : mats2[0]);
                }
                int num6 = num5;
                return (num6 < 0 || num6 >= mats.Length) ? Material.Default : mats[num6];
            }).DefaultIfEmpty(Material.Default).ToArray();
            if (st.generateColliders && skin == null)
            {
                Comp<MeshCollider>(gameObject, num2, "MC").sharedMesh = mesh;
            }
        }
        (int, int, Color, float, float, float, float)? extra = n.extra;
        if (!extra.HasValue)
        {
            continue;
        }
        (int, int, Color, float, float, float, float) valueOrDefault = extra.GetValueOrDefault();
        if (valueOrDefault.Item1 == 1 && st.importLights)
        {
            Light light = Comp<Light>(gameObject, num2, "L");
            Light light2 = light;
            light2.type = valueOrDefault.Item2 switch
            {
                1 => LightType.Directional, 
                2 => LightType.Spot, 
                _ => LightType.Point, 
            };
            light.color = valueOrDefault.Item3;
            light.intensity = ((light.type == LightType.Directional) ? Mathf.Clamp(valueOrDefault.Item4, 0f, 8f) : Mathf.Clamp((valueOrDefault.Item4 > 100f) ? (valueOrDefault.Item4 / 100f) : valueOrDefault.Item4, 0.01f, 100f));
            if (valueOrDefault.Item5 > 0f)
            {
                light.spotAngle = Mathf.Clamp(valueOrDefault.Item5, 1f, 179f);
            }
            light.range = ((valueOrDefault.Item6 > 0f) ? (valueOrDefault.Item6 * k) : 10f);
        }
        else if (valueOrDefault.Item1 == 2 && st.importCameras)
        {
            Camera camera = Comp<Camera>(gameObject, num2, "C");
            camera.orthographic = valueOrDefault.Item2 == 1;
            camera.orthographicSize = valueOrDefault.Item4;
            if (valueOrDefault.Item5 > 0f)
            {
                camera.fieldOfView = Mathf.Clamp(valueOrDefault.Item5, 1f, 179f);
            }
            camera.nearClipPlane = Mathf.Max(0.01f, valueOrDefault.Item6);
            camera.farClipPlane = ((valueOrDefault.Item7 > valueOrDefault.Item6) ? valueOrDefault.Item7 : 1000f);
        }
    }
    if (st.rig == ModelRig.Legacy && d.anims.Count > 0)
    {
        animation = new Animation
        {
            fileId = 3L
        };
        root.Attach(animation);
    }
    HashSet<Transform> keep;
    HashSet<Transform> anim;
    if (st.stripBones)
    {
        keep = new HashSet<Transform>(ReferenceEqualityComparer.Instance);
        SkinnedMeshRenderer[] componentsInChildren = root.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
        foreach (SkinnedMeshRenderer skinnedMeshRenderer2 in componentsInChildren)
        {
            HashSet<int> hashSet = skinnedMeshRenderer2.sharedMesh?.rawBoneWeights?.SelectMany((BoneWeight q) => new int[4]
            {
                (q.weight0 > 0f) ? q.boneIndex0 : (-1),
                (q.weight1 > 0f) ? q.boneIndex1 : (-1),
                (q.weight2 > 0f) ? q.boneIndex2 : (-1),
                (q.weight3 > 0f) ? q.boneIndex3 : (-1)
            }).ToHashSet() ?? new HashSet<int>();
            for (int num4 = 0; num4 < skinnedMeshRenderer2.bones.Length; num4++)
            {
                if (hashSet.Contains(num4))
                {
                    Transform transform = skinnedMeshRenderer2.bones[num4];
                    if ((object)transform != null)
                    {
                        keep.Add(transform);
                    }
                }
            }
        }
        anim = (from channel in d.anims.SelectMany((ModelData.Anim a) => a.channels)
            where channel.node < go.Length && go[channel.node] != null
            select go[channel.node].transform).ToHashSet((IEqualityComparer<Transform>?)ReferenceEqualityComparer.Instance);
        Transform[] array = root.transform.kids.ToArray();
        foreach (Transform t in array)
        {
            Drop(t);
        }
    }
    ModelRig rig = st.rig;
    if ((rig == ModelRig.Generic || rig == ModelRig.Humanoid) && (d.anims.Count > 0 || d.nodes.Any((ModelData.Node node) => node.bone) || skinned.Count > 0))
    {
        avatar = new Avatar
        {
            root = st.rootBone
        };
        Add("avatar", (name ?? "Model") + "Avatar", avatar);
        avatar.Learn(root.transform, true);
        if (st.avatarFrom == AvatarSource.CopyFromOtherAvatar)
        {
            Avatar sourceAvatar = st.sourceAvatar;
            if ((object)sourceAvatar != null && sourceAvatar != null && (object)sourceAvatar != avatar)
            {
                avatar.root = sourceAvatar.root;
                if (st.rig == ModelRig.Humanoid)
                {
                    Dictionary<string, string> tail = (from b in avatar.bones
                        group b by b.path.Substring(b.path.LastIndexOf('/') + 1)).ToDictionary((IGrouping<string, Avatar.Bone> g) => g.Key, (IGrouping<string, Avatar.Bone> g) => g.First().path);
                    avatar.MakeHuman(root.transform, (from x in sourceAvatar.human
                        select (Key: x.Key, avatar.index.ContainsKey(x.Value) ? x.Value : tail.GetValueOrDefault(x.Value.Substring(x.Value.LastIndexOf('/') + 1))) into x
                        where x.Item2 != null
                        select x).ToDictionary(((string Key, string) x) => x.Key, ((string Key, string) x) => x.Item2), sourceAvatar.set);
                    if (!avatar.isHuman)
                    {
                        problem = avatar.problem;
                    }
                }
                goto IL_106f;
            }
        }
        if (st.rig == ModelRig.Humanoid)
        {
            avatar.MakeHuman(root.transform, (st.human.Count > 0) ? st.human.GroupBy((BonePick b) => b.human).ToDictionary(g => g.Key, g => avatar.Whole(g.Last().bone)) : null, avatar.Whole(st.humanSettings));
            if (!avatar.isHuman)
            {
                problem = avatar.problem;
            }
        }
        goto IL_106f;
    }
    goto IL_10ba;
    IL_10ba:
    remake = (ModelSettings q, ClipSettings clipSettings) =>
    {
        List<ClipSettings> clips = q.clips;
        int num5 = 1;
        List<ClipSettings> list = new List<ClipSettings>(num5);
        CollectionsMarshal.SetCount(list, num5);
        CollectionsMarshal.AsSpan(list)[0] = clipSettings;
        q.clips = list;
        try
        {
            return Clips(d, q, paths, go, k, root).FirstOrDefault();
        }
        finally
        {
            q.clips = clips;
        }
    };
    if (st.importAnimation)
    {
        foreach (AnimationClip item in Clips(d, st, paths, go, k, root))
        {
            Add("clip", item.name, item);
            if (animation != null)
            {
                animation.AddClip(item, item.name);
                Animation animation2 = animation;
                if ((object)animation2.clip == null)
                {
                    AnimationClip animationClip = (animation2.clip = item);
                }
            }
        }
    }
    return root;
    IL_106f:
    if (st.rig == ModelRig.Generic && st.avatarFrom == AvatarSource.NoAvatar)
    {
        avatar = null;
    }
    Animator c = new Animator
    {
        fileId = 3L,
        avatar = avatar
    };
    root.Attach(c);
    goto IL_10ba;
    T Comp<T>(GameObject g, int num5, string id) where T : Component, new()
    {
        T val = new T
        {
            fileId = Id(paths[num5] + "|" + id)
        };
        g.Attach(val);
        return val;
    }
    bool Dead(int parent)
    {
        while (parent >= 0)
        {
            if (d.nodes[parent].parent < 0 && d.nodes[parent].hidden && single < 0 && tops.Length != 0 && !tops.Any(((ModelData.Node n, int i) tuple) => tuple.i == parent))
            {
                return true;
            }
            parent = d.nodes[parent].parent;
        }
        return false;
    }
    bool Drop(Transform transform2)
    {
        Transform[] array2 = transform2.kids.ToArray();
        foreach (Transform t2 in array2)
        {
            Drop(t2);
        }
        if (transform2.kids.Count > 0 || transform2.gameObject.parts.Count > 1 || keep.Contains(transform2) || anim.Contains(transform2) || !Array.Exists(d.nodes.ToArray(), (ModelData.Node node) => node.bone && node.name == transform2.name))
        {
            return false;
        }
        transform2.parentRaw.kids.Remove(transform2);
        for (int num5 = 0; num5 < go.Length; num5++)
        {
            Transform transform3 = go[num5]?.transform;
            if ((object)transform3 != null && (object)transform3 == transform2)
            {
                go[num5] = null;
            }
        }
        return true;
    }
    static void Lods(Mesh m, ModelSettings q)
    {
        ModelData.Geo geo2 = new ModelData.Geo
        {
            v = m.rawVertices,
            n = m.rawNormals,
            uv = ((m.rawUv.Length != 0) ? m.rawUv : null),
            uv2 = ((m.rawUv2.Length != 0) ? m.rawUv2 : null),
            col = ((m.rawColors.Length != 0) ? m.rawColors : null),
            w = ((m.rawBoneWeights.Length != 0) ? m.rawBoneWeights : null)
        };
        for (int j = 0; j < m.subMeshCount; j++)
        {
            geo2.parts.Add((j, m.RawTriangles(j)));
        }
        List<(int, int[])> list = geo2.parts;
        int num5 = list.Sum(((int mat, int[] tri) p) => p.tri.Length);
        List<Mesh> list2 = new List<Mesh>();
        int num6 = (q.limitLods ? q.maximumLevels : 8);
        for (int num7 = 1; num7 <= num6; num7++)
        {
            list = MeshTools.Simplify(geo2, list, 0.5f);
            int num8 = list.Sum(((int mat, int[] tri) p) => p.tri.Length);
            if ((float)num8 > (float)num5 * 0.85f || num8 < 60)
            {
                break;
            }
            num5 = num8;
            if (!q.discardOddLevels || num7 % 2 != 1)
            {
                ModelData.Geo geo3 = MeshTools.Only(geo2, list);
                Mesh mesh2 = new Mesh
                {
                    name = $"{m.name} LOD{num7}",
                    rawVertices = geo3.v,
                    rawNormals = geo3.n,
                    rawBindposes = m.rawBindposes
                };
                if (geo3.uv != null)
                {
                    mesh2.rawUv = geo3.uv;
                }
                if (geo3.uv2 != null)
                {
                    mesh2.rawUv2 = geo3.uv2;
                }
                if (geo3.col != null)
                {
                    mesh2.rawColors = geo3.col; mesh2.numbers = m.numbers;
                }
                if (geo3.w != null)
                {
                    mesh2.rawBoneWeights = geo3.w;
                }
                mesh2.subMeshCount = m.subMeshCount;
                for (int num9 = 0; num9 < geo3.parts.Count; num9++)
                {
                    mesh2.SetTriangles(geo3.parts[num9].tri, num9);
                }
                mesh2.bounds = m.bounds;
                list2.Add(mesh2);
            }
        }
        m.lods = list2.ToArray();
    }
    GameObject Make(int num5)
    {
        if (go[num5] != null)
        {
            return go[num5];
        }
        ModelData.Node node = d.nodes[num5];
        if (fileRoot && num5 == single)
        {
            paths[num5] = "";
            return go[num5] = root;
        }
        if (num5 == only) { if (node.parent >= 0) Make(node.parent); paths[num5] = ""; root.transform.localPosition = node.t * k; root.transform.localRotation = node.r; root.transform.localScale = node.s; return go[num5] = root; }
        GameObject gameObject2 = ((node.parent < 0) ? root : Make(node.parent));
        string[] array2 = paths;
        string text = ((node.parent < 0) ? "" : paths[node.parent]);
        array2[num5] = ((text != null && text.Length > 0) ? (text + "/" + node.name) : node.name);
        GameObject gameObject3 = new GameObject(node.name, (Scene)null, (Type)null)
        {
            fileId = Id(paths[num5])
        };
        gameObject3.transform.fileId = Id(paths[num5] + "|T");
        gameObject3.transform.parentRaw = gameObject2.transform;
        gameObject2.transform.kids.Add(gameObject3.transform);
        gameObject3.transform.localPosition = node.t * k;
        gameObject3.transform.localRotation = node.r;
        gameObject3.transform.localScale = node.s;
        return go[num5] = gameObject3;
    }
    Mesh MeshOf(int num5, ModelData.Skin sk)
    {
        if (sk == null && meshes[num5] != null)
        {
            return meshes[num5];
        }
        if (sk != null && skinned.TryGetValue((num5, sk), out var value))
        {
            return value;
        }
        ModelData.Geo geo2 = Ready(num5);
        Mesh mesh2 = new Mesh
        {
            rawVertices = ((k == 1f) ? geo2.v : geo2.v.Select((Vector3 v) => v * k).ToArray()),
            subMeshCount = Math.Max(1, geo2.parts.Count)
        };
        for (int num6 = 0; num6 < geo2.parts.Count; num6++)
        {
            mesh2.SetTriangles(geo2.parts[num6].tri, num6);
        }
        if (geo2.n != null)
        {
            mesh2.rawNormals = geo2.n;
        }
        else
        {
            mesh2.RecalculateNormals();
        }
        if (geo2.uv != null)
        {
            mesh2.rawUv = geo2.uv;
        }
        if (geo2.uv2 != null)
        {
            mesh2.rawUv2 = geo2.uv2;
        }
        if (geo2.col != null)
        {
            mesh2.rawColors = geo2.col; mesh2.numbers = source is { numbers: true };
        }
        if (st.tangents == ModelTangents.None)
        {
            mesh2.rawTangents = Enumerable.Repeat(new Vector4(1f, 0f, 0f, 1f), geo2.v.Length).ToArray();
        }
        else if (geo2.tan != null && st.tangents == ModelTangents.Import)
        {
            mesh2.rawTangents = geo2.tan;
        }
        if (st.importBlendShapes)
        {
            foreach (ModelData.Shape shape in geo2.shapes)
            {
                mesh2.AddBlendShapeFrame(shape.name, 100f, (k == 1f) ? shape.dv : shape.dv.Select((Vector3 v) => v * k).ToArray(), shape.dn, null);
            }
        }
        if (sk != null && geo2.w != null)
        {
            mesh2.rawBoneWeights = Weights(geo2.w, st);
            mesh2.rawBindposes = sk.bind.Select((Matrix4x4 b) =>
            {
                b.m03 *= k;
                b.m13 *= k;
                b.m23 *= k;
                return b;
            }).ToArray();
        }
        if (st.generateLightmapUVs && sk == null && geo2.uv2 == null)
        {
            (Vector3[], Vector3[], Vector2[], Vector2[], int[][])? tuple = Layout2.Flat(mesh2, st.hardAngle, st.packMargin);
            if (tuple.HasValue)
            {
                (Vector3[], Vector3[], Vector2[], Vector2[], int[][]) valueOrDefault2 = tuple.GetValueOrDefault();
                mesh2.rawVertices = valueOrDefault2.Item1;
                mesh2.rawNormals = valueOrDefault2.Item2;
                mesh2.rawUv = valueOrDefault2.Item3;
                mesh2.rawUv2 = valueOrDefault2.Item4;
                mesh2.rawTangents = Array.Empty<Vector4>();
                mesh2.rawColors = Array.Empty<Color>();
                mesh2.subMeshCount = valueOrDefault2.Item5.Length;
                for (int num7 = 0; num7 < valueOrDefault2.Item5.Length; num7++)
                {
                    mesh2.SetTriangles(valueOrDefault2.Item5[num7], num7);
                }
            }
        }
        if (st.generateMeshLods && geo2.parts.Sum(((int mat, int[] tri) p) => p.tri.Length) > 600)
        {
            Lods(mesh2, st);
        }
        Add("mesh", (geo2.name == "") ? "Mesh" : geo2.name, mesh2);
        if (sk == null)
        {
            meshes[num5] = mesh2;
        }
        else
        {
            skinned[(num5, sk)] = mesh2;
        }
        return mesh2;
    }
    string NameOf(ModelData.Mat s, int num5)
    {
        string text = ((s.name == "") ? "Material" : s.name);
        switch (st.naming)
        {
        case MaterialNaming.ByBaseTextureName:
            if (s.baseTex >= 0 && s.baseTex < d.textures.Count && d.textures[s.baseTex].name != "")
            {
                return Path.GetFileNameWithoutExtension(d.textures[s.baseTex].name);
            }
            break;
        case MaterialNaming.ModelNameAndModelsMaterial:
            return name + "-" + text;
        }
        return text;
    }
    ModelData.Geo Ready(int num5)
    {
        ref ModelData.Geo reference = ref ready[num5];
        return reference ?? (reference = MeshTools.Prepare(d.meshes[num5], st));
    }
    static void Sort(Transform transform2)
    {
        transform2.kids.Sort((Transform a, Transform b) => NaturalOrder(a.name, b.name));
        foreach (Transform kid in transform2.kids)
        {
            Sort(kid);
        }
    }
    Texture2D Tex(int num5, bool lin)
    {
        if (num5 < 0 || num5 >= d.textures.Count)
        {
            return null;
        }
        if (tex.TryGetValue((num5, lin), out var value))
        {
            return value;
        }
        ModelData.Tex tex2 = d.textures[num5];
        if (tex2.data == null)
        {
            Debug.LogWarning(assetPath + ": the picture '" + (tex2.file ?? tex2.name) + "' was not found");
            return tex[(num5, lin)] = null;
        }
        /* a picture of the project is worn as it is there, with the settings it has; only one that is read the other way (a normal map that nobody marked as one) is read again */
        if (tex2.rel != null && GameFiles.Current?.GuidOf(tex2.rel) is { } its && Assets.Get(its, typeof(Texture2D)) is Texture2D own && (own.Linear == lin || Texture2D.IsStub(tex2.data)))
        {
            return tex[(num5, lin)] = own;
        }
        value = new Texture2D(1, 1, lin)
        {
            wrapMode = tex2.wrap,
            filterMode = tex2.filter
        };
        if (value.LoadLater(tex2.data)) return tex[(num5, lin)] = Add("texture", tex2.name, value);
        if (!value.LoadImage(tex2.data))
        {
            Debug.LogWarning(assetPath + ": the picture '" + tex2.name + "' could not be read");
            return tex[(num5, lin)] = null;
        }
        var packed = tex2.data; value.FromFile(() => { var n = new Texture2D(1, 1, lin); return n.LoadImage(packed) ? n.Dots : null; });
        return tex[(num5, lin)] = Add("texture", tex2.name, value);
    }
}
    private IEnumerable<AnimationClip> Clips(ModelData d, ModelSettings st, string[] paths, GameObject[] go, float k, GameObject root)
{
    Dictionary<string, AnimationClip> takes = new Dictionary<string, AnimationClip>();
    foreach (ModelData.Anim anim in d.anims)
    {
        if (st.clips.Count > 0 && !st.clips.Any(c => c.take.StartsWith(anim.name == "" ? "Take" : anim.name))) continue; // files often bring dozens of movements that the project left out
        AnimationClip animationClip = new AnimationClip
        {
            name = ((anim.name == "") ? "Take" : anim.name),
            frameRate = ((anim.rate > 0f) ? anim.rate : 30f),
            length = anim.length
        };
        foreach (ModelData.Channel h in anim.channels)
        {
            if (h.node >= go.Length || go[h.node] == null)
            {
                continue;
            }
            string path = paths[h.node];
            if (h.path == ModelData.Path.Shape)
            {
                int mesh = d.nodes[h.node].mesh;
                ModelData.Geo geo = ((mesh >= 0) ? d.meshes[mesh] : null);
                if (geo != null && h.shape < geo.shapes.Count && st.importBlendShapes)
                {
                    animationClip.tracks.Add(new Track
                    {
                        path = path,
                        type = "SkinnedMeshRenderer",
                        property = "blendShape." + geo.shapes[h.shape].name,
                        kind = TrackKind.Float,
                        times = h.times,
                        values = h.values,
                        tangents = h.tangents,
                        step = h.step
                    });
                }
                continue;
            }
            if (h.path == ModelData.Path.Visible)
            {
                if (st.importVisibility && !h.values.All((float v) => v == h.values[0]))
                {
                    animationClip.tracks.Add(new Track
                    {
                        path = path,
                        type = "GameObject",
                        property = "m_IsActive",
                        kind = TrackKind.Float,
                        times = h.times,
                        values = h.values,
                        step = true
                    });
                }
                continue;
            }
            float[] array = h.values;
            float[] array2 = h.tangents;
            if (h.path == ModelData.Path.Move && k != 1f)
            {
                array = array.Select((float x) => x * k).ToArray();
                array2 = array2?.Select((float x) => x * k).ToArray();
            }
            if (h.path == ModelData.Path.Turn)
            {
                Smooth(array);
            }
            List<Track> tracks = animationClip.tracks;
            Track track = new Track();
            track.path = path;
            Track track2 = track;
            track2.kind = h.path switch
            {
                ModelData.Path.Move => TrackKind.Position, 
                ModelData.Path.Turn => TrackKind.Rotation, 
                _ => TrackKind.Scale, 
            };
            track.times = h.times;
            track.values = array;
            track.tangents = array2;
            track.step = h.step;
            tracks.Add(track);
        }
        string key = animationClip.name;
        int num = 1;
        while (takes.ContainsKey(key))
        {
            key = $"{animationClip.name} {num}";
            num++;
        }
        animationClip.name = key;
        takes[key] = animationClip;
    }
    List<(AnimationClip, ClipSettings)> list = ((st.clips.Count > 0) ? (from s in st.clips
        where takes.ContainsKey(s.take)
        select (takes[s.take], s: s)).ToList() : takes.Values.Select((AnimationClip t) => (t: t, new ClipSettings
    {
        name = t.name,
        take = t.name,
        end = t.length
    })).ToList());
    if (this.avatar is { isHuman: true } him) him.Rig();
    /* every movement is worked out on its own, so several go at once */
    return list.AsParallel().AsOrdered().Select(Ready).ToList();
    AnimationClip Ready((AnimationClip, ClipSettings) item3)
    {
        AnimationClip item = item3.Item1;
        ClipSettings item2 = item3.Item2;
        item2.Seconds(item.frameRate, item.length);
        AnimationClip animationClip2 = item.Cut(item2.start, (item2.end > item2.start) ? item2.end : item.length);
        animationClip2.name = ((item2.name == "") ? item.name : item2.name);
        animationClip2.loopTime = item2.loop;
        animationClip2.loopPose = item2.loopPose;
        animationClip2.mirror = item2.mirror;
        animationClip2.cycleOffset = item2.cycleOffset;
        animationClip2.lockRotation = item2.bakeRotation;
        animationClip2.lockY = item2.bakeY;
        animationClip2.lockXZ = item2.bakeXZ;
        animationClip2.events = item2.events.ToArray();
        if (st.resampleCurves)
        {
            foreach (Track track4 in animationClip2.tracks)
            {
                float[] tangents = track4.tangents;
                if (tangents != null && tangents.Length > 0 && track4.kind != TrackKind.Float)
                {
                    Track track3 = track4.Cut(-1f, animationClip2.length + 0.001f);
                    track4.times = track3.times;
                    track4.values = track3.values;
                    track4.tangents = null;
                }
            }
        }
        if (st.removeConstantScaleCurves)
        {
            animationClip2.tracks.RemoveAll((Track q) => q.kind == TrackKind.Scale && q.Still());
        }
        Avatar avatar = this.avatar;
        if ((object)avatar != null && avatar.isHuman)
        {
            animationClip2 = animationClip2.ToHuman(this.avatar, root);
        }
        animationClip2.Settle(item2, this.avatar, root);
        if (st.animationCompression != AnimationCompression.Off)
        {
            foreach (Track track5 in animationClip2.tracks)
            {
                float err;
                if (track5.kind == TrackKind.Rotation)
                {
                    err = st.rotationError;
                }
                else
                {
                    err = ((track5.kind == TrackKind.Position) ? st.positionError : st.scaleError);
                }
                track5.Reduce(err);
            }
        }
        return animationClip2;
    }
}
    /// Makes each rotation key take the short way from the one before it.
    static void Smooth(float[] v) { for (int i = 4; i + 3 < v.Length; i += 4) if (v[i] * v[i - 4] + v[i + 1] * v[i - 3] + v[i + 2] * v[i - 2] + v[i + 3] * v[i - 1] < 0) for (int c = 0; c < 4; c++) v[i + c] = -v[i + c]; }

    private Func<ModelSettings, ClipSettings, AnimationClip> remake;

    private static BoneWeight[] Weights(BoneWeight[] w, ModelSettings st)
    {
        int n = Math.Clamp(st.maxBones, 1, 4);
        if (n == 4 && st.minBoneWeight <= 0.0011f)
        {
            return w;
        }
        BoneWeight[] array = new BoneWeight[w.Length];
        for (int i = 0; i < w.Length; i++)
        {
            BoneWeight boneWeight = w[i];
            (int, float)[] array2 = new (int, float)[4]
            {
                (boneWeight.boneIndex0, boneWeight.weight0),
                (boneWeight.boneIndex1, boneWeight.weight1),
                (boneWeight.boneIndex2, boneWeight.weight2),
                (boneWeight.boneIndex3, boneWeight.weight3)
            }.OrderByDescending(((int, float) q) => q.Item2).Select(((int, float) q, int k) => (k != 0 && (k >= n || !(q.Item2 >= st.minBoneWeight))) ? (0, 0f) : q).ToArray();
            float num = array2.Sum(((int, float) q) => q.Item2);
            if (num <= 0f)
            {
                array[i] = boneWeight;
                continue;
            }
            array[i] = new BoneWeight
            {
                boneIndex0 = array2[0].Item1,
                weight0 = array2[0].Item2 / num,
                boneIndex1 = array2[1].Item1,
                weight1 = array2[1].Item2 / num,
                boneIndex2 = array2[2].Item1,
                weight2 = array2[2].Item2 / num,
                boneIndex3 = array2[3].Item1,
                weight3 = array2[3].Item2 / num
            };
        }
        return array;
    }

    private static int NaturalOrder(string a, string b)
    {
        int num = 0;
        int num2 = 0;
        while (num < a.Length && num2 < b.Length)
        {
            if (char.IsDigit(a[num]) && char.IsDigit(b[num2]))
            {
                long num3 = 0L;
                long num4 = 0L;
                while (num < a.Length && char.IsDigit(a[num]))
                {
                    num3 = num3 * 10 + a[num++] - 48;
                }
                while (num2 < b.Length && char.IsDigit(b[num2]))
                {
                    num4 = num4 * 10 + b[num2++] - 48;
                }
                if (num3 != num4)
                {
                    return num3.CompareTo(num4);
                }
            }
            else
            {
                int num5 = char.ToLowerInvariant(a[num]).CompareTo(char.ToLowerInvariant(b[num2]));
                if (num5 != 0)
                {
                    return num5;
                }
                num++;
                num2++;
            }
        }
        return (a.Length - num).CompareTo(b.Length - num2);
    }

    public AnimationClip Try(ModelSettings q, ClipSettings c)
    {
        _ = Root;
        return remake?.Invoke(q, c);
    }
}
