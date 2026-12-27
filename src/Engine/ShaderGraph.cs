using System.Globalization; using System.Text; using System.Text.Json.Nodes;
namespace Star3D;
[Serializable] public sealed class GraphNode { public int id; public string type = ""; public Vector2 place; public List<Vector4> values = new(); public string text = ""; public int choice; [NonSerialized] internal NodeKind own; [NonSerialized] internal ShaderGraph sub; [NonSerialized] public string title = ""; }
/// A coloured frame with a title that holds boxes together.
[Serializable] public sealed class GraphNote { public string text = ""; public Vector2 place, size = new(320, 220); public int color; } [Serializable] public sealed class GraphOut { public string name = "Out"; public int size = 3; }
[Serializable] public struct GraphLink { public int from, to; public int output, input; }
/// One kind of node: what goes in, what comes out, and the line of code it stands for.
public sealed class NodeKind { public string Name, Group, Code, Note; public (string name, char type, Vector4 value)[] In; public (string name, char type)[] Out; public string[] Choices; public bool Property, Vertex = true, Surface = true;
    public static readonly Dictionary<string, NodeKind> All = new();
    // types: 1 2 3 4 = number of parts, D = as large as the largest input, T = texture
    const string List = """
        Input|Number||Out:1|{Out} = {v0}.x;
        Input|Vector 2||Out:2|{Out} = {v0}.xy;
        Input|Vector 3||Out:3|{Out} = {v0}.xyz;
        Input|Vector 4||Out:4|{Out} = {v0};
        Input|Color||Out:4,RGB:3|{Out} = vec4(s3Lin({v0}.rgb), {v0}.a); {RGB} = {Out}.rgb;
        Input|UV||Out:2|{Out} = uv;
        Input|UV Channels||UV0:4,UV1:4,UV2:4,UV3:4|{UV0} = uv0; {UV1} = uv1; {UV2} = uv2; {UV3} = uv3;
        Input|Time||Time:1,Sine:1,Cosine:1,Smooth Delta:1|{Time} = uTime.x; {Sine} = uTime.y; {Cosine} = uTime.z; {Smooth Delta} = uTime.w;
        Input|Position||World:3|{World} = GWORLD;
        Input|Object Position||Out:3|{Out} = GOBJECT;|v
        Input|Normal Vector||World:3|{World} = GNORMAL;
        Input|View Direction||World:3|{World} = normalize(GEYE - GWORLD);|s
        Input|View Distance||Out:1|{Out} = length(GEYE - GWORLD);|s
        Input|Camera Position||Out:3|{Out} = GEYE;|s
        Input|Vertex Color||Out:4|{Out} = GCOLOR;
        Input|Screen Position||Out:2|{Out} = screenUV;|s
        Input|Scene Depth|UV:2=screen|Out:1|{Out} = sceneDepth({UV});|s
        Input|Scene Color|UV:2=screen|Out:3|{Out} = sceneColor({UV});|s
        Input|Pixel Depth||Out:1|{Out} = pixelDepth();|s
        Input|Main Light Direction||Out:3|{Out} = uSunDir.xyz;|s
        Input|Main Light Color||Out:3|{Out} = uSunCol.rgb;|s
        Input|Ambient Color||Sky:3,Horizon:3,Ground:3|{Sky} = uSky; {Horizon} = uHorizon; {Ground} = uGround;|s
        Input|Is Front Face||Out:1|{Out} = gl_FrontFacing ? 1.0 : 0.0;|s
        Input|Constant||Out:1|{Out} = float[5](3.14159265, 6.2831853, 1.61803399, 2.71828183, 1.41421356)[{choice}];||PI,TAU,PHI,E,SQRT2
        Texture|Sample Texture|Texture:T,UV:2=uv|RGBA:4,RGB:3,R:1,G:1,B:1,A:1|{RGBA} = GTEX({Texture}, {UV} * {Texture}_ST.xy + {Texture}_ST.zw); {RGB} = {RGBA}.rgb; {R} = {RGBA}.r; {G} = {RGBA}.g; {B} = {RGBA}.b; {A} = {RGBA}.a;
        Texture|Sample Normal Map|Texture:T,UV:2=uv,Strength:1=1|Out:3|{Out} = unpackNormal(GTEX({Texture}, {UV} * {Texture}_ST.xy + {Texture}_ST.zw), {Strength});
        Texture|Texture Size|Texture:T|Width:1,Height:1|{Width} = float(textureSize({Texture}, 0).x); {Height} = float(textureSize({Texture}, 0).y);
        Texture|Triplanar|Texture:T,Position:3=world,Normal:3=normal,Tile:1=1,Blend:1=4|Out:4|{ vec3 gb = pow(abs({Normal}), vec3({Blend})); gb /= gb.x + gb.y + gb.z; vec3 gp = {Position} * {Tile}; {Out} = GTEX({Texture}, gp.zy) * gb.x + GTEX({Texture}, gp.xz) * gb.y + GTEX({Texture}, gp.xy) * gb.z; }
        UV|Tiling And Offset|UV:2=uv,Tiling:2=1,Offset:2=0|Out:2|{Out} = {UV} * {Tiling} + {Offset};
        UV|Rotate|UV:2=uv,Center:2=.5,Rotation:1=0|Out:2|{Out} = rotateUV({UV}, {Center}, {Rotation});
        UV|Polar Coordinates|UV:2=uv,Center:2=.5,Radial Scale:1=1,Length Scale:1=1|Out:2|{ vec2 gd = {UV} - {Center}; {Out} = vec2(length(gd) * 2.0 * {Radial Scale}, atan(gd.x, gd.y) * 0.15915494 * {Length Scale}); }
        UV|Twirl|UV:2=uv,Center:2=.5,Strength:1=10,Offset:2=0|Out:2|{ vec2 gd = {UV} - {Center}; {Out} = rotateUV(gd, vec2(0.0), {Strength} * length(gd)) + {Center} + {Offset}; }
        UV|Spherize|UV:2=uv,Center:2=.5,Strength:1=10,Offset:2=0|Out:2|{ vec2 gd = {UV} - {Center}; float gq = dot(gd, gd); {Out} = {UV} + gd * gq * gq * {Strength} + {Offset}; }
        UV|Radial Shear|UV:2=uv,Center:2=.5,Strength:2=10,Offset:2=0|Out:2|{ vec2 gd = {UV} - {Center}; {Out} = {UV} + vec2(gd.y, -gd.x) * dot(gd, gd) * {Strength} + {Offset}; }
        UV|Flipbook|UV:2=uv,Width:1=4,Height:1=4,Tile:1=0|Out:2|{ float gt = floor(mod({Tile}, {Width} * {Height})); vec2 gs = vec2(1.0) / vec2({Width}, {Height}); {Out} = ({UV} + vec2(mod(gt, {Width}), {Height} - 1.0 - floor(gt / {Width}))) * gs; }
        UV|Parallax Offset|Height:1=.5,Amplitude:1=.05,UV:2=uv|Out:2|{ vec3 gv = vec3(dot(viewDir, normalize(vTan)), dot(viewDir, normalize(vBit)), dot(viewDir, worldNormal)); {Out} = {UV} + gv.xy / max(gv.z, 0.2) * ({Height} * {Amplitude} - {Amplitude} * 0.5); }|s
        Procedural|Simple Noise|UV:2=uv,Scale:1=50|Out:1|{Out} = simpleNoise({UV}, {Scale});
        Procedural|Gradient Noise|UV:2=uv,Scale:1=10|Out:1|{Out} = gradientNoise({UV}, {Scale});
        Procedural|Voronoi|UV:2=uv,Angle Offset:1=2,Cell Density:1=5|Out:1,Cells:1|{ vec2 gv = voronoi({UV}, {Angle Offset}, {Cell Density}); {Out} = gv.x; {Cells} = gv.y; }
        Procedural|Random Range|Seed:2=0,Min:1=0,Max:1=1|Out:1|{Out} = mix({Min}, {Max}, s3Hash({Seed} * 91.7 + 0.5));
        Procedural|Checkerboard|UV:2=uv,Color A:3=.2,Color B:3=.7,Frequency:2=2|Out:3|{ vec2 gc = floor({UV} * {Frequency} * 2.0); {Out} = mod(gc.x + gc.y, 2.0) < 0.5 ? {Color A} : {Color B}; }
        Procedural|Stripes|UV:2=uv,Count:1=8,Width:1=.5|Out:1|{Out} = step(fract({UV}.x * {Count}), {Width});
        Procedural|Bricks|UV:2=uv,Count:2=8;4,Gap:1=.05|Out:1,Random:1|{ vec2 gp = {UV} * {Count}; gp.x += step(1.0, mod(gp.y, 2.0)) * 0.5; vec2 gf = fract(gp); vec2 ge = step(vec2({Gap}), gf) * step(gf, vec2(1.0 - {Gap})); {Out} = ge.x * ge.y; {Random} = s3Hash(floor(gp)); }
        Procedural|Ellipse|UV:2=uv,Width:1=.5,Height:1=.5|Out:1|{ float gd = length(({UV} * 2.0 - 1.0) / vec2({Width}, {Height})); {Out} = clamp((1.0 - gd) / max(GFW(gd), 1e-4), 0.0, 1.0); }
        Procedural|Rectangle|UV:2=uv,Width:1=.5,Height:1=.5|Out:1|{ vec2 gd = abs({UV} * 2.0 - 1.0) - vec2({Width}, {Height}); {Out} = step(max(gd.x, gd.y), 0.0); }
        Procedural|Rounded Rectangle|UV:2=uv,Width:1=.5,Height:1=.5,Radius:1=.1|Out:1|{ vec2 gs = vec2({Width}, {Height}); float gr = min({Radius} * 2.0, min(gs.x, gs.y)); vec2 gd = abs({UV} * 2.0 - 1.0) - gs + gr; float gl = length(max(gd, 0.0)) / max(gr, 1e-4); {Out} = clamp((1.0 - gl) / max(GFW(gl), 1e-4), 0.0, 1.0); }
        Procedural|Polygon|UV:2=uv,Sides:1=6,Width:1=.5,Height:1=.5|Out:1|{ vec2 gp = ({UV} * 2.0 - 1.0) / vec2({Width}, {Height}) / cos(3.14159265 / {Sides}); gp.y *= -1.0; float ga = atan(gp.x, gp.y), gr = 6.2831853 / {Sides}; float gd = cos(floor(0.5 + ga / gr) * gr - ga) * length(gp); {Out} = clamp((1.0 - gd) / max(GFW(gd), 1e-4), 0.0, 1.0); }
        Math|Add|A:D=0,B:D=0|Out:D|{Out} = {A} + {B};
        Math|Subtract|A:D=1,B:D=1|Out:D|{Out} = {A} - {B};
        Math|Multiply|A:D=1,B:D=1|Out:D|{Out} = {A} * {B};
        Math|Divide|A:D=1,B:D=2|Out:D|{Out} = {A} / {B};
        Math|Power|A:D=0,B:D=2|Out:D|{Out} = pow(max({A}, {D}(0.0)), {B});
        Math|Square Root|In:D=1|Out:D|{Out} = sqrt(max({In}, {D}(0.0)));
        Math|Absolute|In:D=0|Out:D|{Out} = abs({In});
        Math|Negate|In:D=1|Out:D|{Out} = -{In};
        Math|One Minus|In:D=1|Out:D|{Out} = {D}(1.0) - {In};
        Math|Reciprocal|In:D=1|Out:D|{Out} = {D}(1.0) / {In};
        Math|Exponential|In:D=0|Out:D|{Out} = exp({In});
        Math|Log|In:D=1|Out:D|{Out} = log(max({In}, {D}(1e-6)));
        Math|Modulo|A:D=0,B:D=1|Out:D|{Out} = mod({A}, {B});
        Math|Normalize|In:D=1|Out:D|{Out} = normalize({In} + {D}(1e-9));
        Math|Length|In:D=0|Out:1|{Out} = length({In});
        Math|Minimum|A:D=0,B:D=0|Out:D|{Out} = min({A}, {B});
        Math|Maximum|A:D=0,B:D=0|Out:D|{Out} = max({A}, {B});
        Math|Clamp|In:D=0,Min:D=0,Max:D=1|Out:D|{Out} = clamp({In}, {Min}, {Max});
        Math|Saturate|In:D=0|Out:D|{Out} = clamp({In}, {D}(0.0), {D}(1.0));
        Math|Fraction|In:D=0|Out:D|{Out} = fract({In});
        Math|Floor|In:D=0|Out:D|{Out} = floor({In});
        Math|Ceiling|In:D=0|Out:D|{Out} = ceil({In});
        Math|Round|In:D=0|Out:D|{Out} = floor({In} + 0.5);
        Math|Sign|In:D=0|Out:D|{Out} = sign({In});
        Math|Step|Edge:D=1,In:D=0|Out:D|{Out} = step({Edge}, {In});
        Math|Truncate|In:D=0|Out:D|{Out} = trunc({In});
        Math|Posterize|In:D=0,Steps:D=4|Out:D|{Out} = floor({In} * {Steps}) / {Steps};
        Math|Lerp|A:D=0,B:D=1,T:D=0|Out:D|{Out} = mix({A}, {B}, {T});
        Math|Inverse Lerp|A:D=0,B:D=1,T:D=0|Out:D|{Out} = ({T} - {A}) / ({B} - {A});
        Math|Smoothstep|Edge 1:D=0,Edge 2:D=1,In:D=0|Out:D|{Out} = smoothstep({Edge 1}, {Edge 2}, {In});
        Math|Remap|In:D=-1,In Range:2=-1;1,Out Range:2=0;1|Out:D|{Out} = {D}({Out Range}.x) + ({In} - {In Range}.x) * ({Out Range}.y - {Out Range}.x) / ({In Range}.y - {In Range}.x);
        Math|Sine|In:D=0|Out:D|{Out} = sin({In});
        Math|Cosine|In:D=0|Out:D|{Out} = cos({In});
        Math|Tangent|In:D=0|Out:D|{Out} = tan({In});
        Math|Arcsine|In:D=0|Out:D|{Out} = asin(clamp({In}, {D}(-1.0), {D}(1.0)));
        Math|Arccosine|In:D=0|Out:D|{Out} = acos(clamp({In}, {D}(-1.0), {D}(1.0)));
        Math|Arctangent|In:D=0|Out:D|{Out} = atan({In});
        Math|Arctangent 2|A:1=0,B:1=1|Out:1|{Out} = atan({A}, {B});
        Math|Degrees To Radians|In:D=0|Out:D|{Out} = radians({In});
        Math|Radians To Degrees|In:D=0|Out:D|{Out} = degrees({In});
        Math|DDX|In:D=0|Out:D|{Out} = dFdx({In});|s
        Math|DDY|In:D=0|Out:D|{Out} = dFdy({In});|s
        Math|DDXY|In:D=0|Out:D|{Out} = fwidth({In});|s
        Wave|Triangle Wave|In:D=0|Out:D|{Out} = 2.0 * abs(2.0 * ({In} - floor(0.5 + {In}))) - 1.0;
        Wave|Sawtooth Wave|In:D=0|Out:D|{Out} = 2.0 * ({In} - floor(0.5 + {In}));
        Wave|Square Wave|In:D=0|Out:D|{Out} = 1.0 - 2.0 * floor(0.5 + fract({In}));
        Wave|Noise Sine Wave|In:1=0,Min Max:2=-.5;.5|Out:1|{Out} = sin({In}) + mix({Min Max}.x, {Min Max}.y, s3Hash(vec2(floor({In} * 6.0), 1.0)));
        Vector|Dot Product|A:D=0,B:D=1|Out:1|{Out} = dot({A}, {B});
        Vector|Cross Product|A:3=0,B:3=0;1;0|Out:3|{Out} = cross({A}, {B});
        Vector|Distance|A:D=0,B:D=0|Out:1|{Out} = distance({A}, {B});
        Vector|Reflection|In:3=0,Normal:3=0;1;0|Out:3|{Out} = reflect({In}, {Normal});
        Vector|Projection|A:D=0,B:D=1|Out:D|{Out} = {B} * dot({A}, {B}) / max(dot({B}, {B}), 1e-6);
        Vector|Rejection|A:D=0,B:D=1|Out:D|{Out} = {A} - {B} * dot({A}, {B}) / max(dot({B}, {B}), 1e-6);
        Vector|Rotate About Axis|In:3=0,Axis:3=0;1;0,Rotation:1=0|Out:3|{ float gs = sin({Rotation}), gc = cos({Rotation}); vec3 ga = normalize({Axis}); {Out} = {In} * gc + cross(ga, {In}) * gs + ga * dot(ga, {In}) * (1.0 - gc); }
        Vector|Sphere Mask|Coords:3=0,Center:3=0,Radius:1=.5,Hardness:1=.8|Out:1|{Out} = 1.0 - clamp((distance({Coords}, {Center}) - {Radius}) / max(1.0 - {Hardness}, 1e-4), 0.0, 1.0);
        Vector|Fresnel Effect|Normal:3=normal,View Dir:3=view,Power:1=3|Out:1|{Out} = pow(1.0 - clamp(dot(normalize({Normal}), normalize({View Dir})), 0.0, 1.0), {Power});|s
        Channel|Split|In:4=0|R:1,G:1,B:1,A:1|{R} = {In}.r; {G} = {In}.g; {B} = {In}.b; {A} = {In}.a;
        Channel|Combine|R:1=0,G:1=0,B:1=0,A:1=0|RGBA:4,RGB:3,RG:2|{RGBA} = vec4({R}, {G}, {B}, {A}); {RGB} = {RGBA}.rgb; {RG} = {RGBA}.rg;
        Channel|Swizzle|In:4=0|Out:3|{Out} = {In}.{choicetext};||xyz,xzy,yxz,yzx,zxy,zyx,xxx,yyy,zzz,www
        Channel|Flip|In:D=0|Out:D|{Out} = {D}(1.0) - {In};
        Artistic|Saturation|In:3=0,Saturation:1=1|Out:3|{Out} = mix(vec3(dot({In}, vec3(0.2126, 0.7152, 0.0722))), {In}, {Saturation});
        Artistic|Contrast|In:3=0,Contrast:1=1|Out:3|{Out} = ({In} - 0.2176) * {Contrast} + 0.2176;
        Artistic|Hue|In:3=0,Offset:1=0|Out:3|{ vec3 gh = rgbToHsv(max({In}, vec3(0.0))); gh.x = fract(gh.x + {Offset}); {Out} = hsvToRgb(gh); }
        Artistic|Invert Colors|In:D=0|Out:D|{Out} = {D}(1.0) - {In};
        Artistic|Replace Color|In:3=0,From:3=0,To:3=1,Range:1=.1,Fuzziness:1=.1|Out:3|{Out} = mix({To}, {In}, clamp((distance({From}, {In}) - {Range}) / max({Fuzziness}, 1e-5), 0.0, 1.0));
        Artistic|Color Mask|In:3=0,Mask Color:3=0,Range:1=.1,Fuzziness:1=.1|Out:1|{Out} = clamp(1.0 - (distance({Mask Color}, {In}) - {Range}) / max({Fuzziness}, 1e-5), 0.0, 1.0);
        Artistic|HSV To RGB|In:3=0|Out:3|{Out} = hsvToRgb({In});
        Artistic|RGB To HSV|In:3=0|Out:3|{Out} = rgbToHsv(max({In}, vec3(0.0)));
        Artistic|Blend|Base:3=0,Blend:3=1,Opacity:1=1|Out:3|{ vec3 ga = {Base}, gb = {Blend}, gr; int gm = {choice}; if (gm == 0) gr = ga * gb; else if (gm == 1) gr = 1.0 - (1.0 - ga) * (1.0 - gb); else if (gm == 2) gr = mix(2.0 * ga * gb, 1.0 - 2.0 * (1.0 - ga) * (1.0 - gb), step(vec3(0.5), ga)); else if (gm == 3) gr = min(ga, gb); else if (gm == 4) gr = max(ga, gb); else if (gm == 5) gr = abs(ga - gb); else if (gm == 6) gr = ga + gb; else gr = mix(2.0 * ga * gb + ga * ga * (1.0 - 2.0 * gb), sqrt(max(ga, vec3(0.0))) * (2.0 * gb - 1.0) + 2.0 * ga * (1.0 - gb), step(vec3(0.5), gb)); {Out} = mix(ga, gr, {Opacity}); }||Multiply,Screen,Overlay,Darken,Lighten,Difference,Add,Soft Light
        Artistic|Dither|In:1=0|Out:1|{ ivec2 gp = ivec2(gl_FragCoord.xy) & 3; {Out} = {In} - float[16](1.0, 9.0, 3.0, 11.0, 13.0, 5.0, 15.0, 7.0, 4.0, 12.0, 2.0, 10.0, 16.0, 8.0, 14.0, 6.0)[gp.y * 4 + gp.x] / 17.0; }|s
        Artistic|Normal Strength|In:3=0;0;1,Strength:1=1|Out:3|{Out} = vec3({In}.xy * {Strength}, mix(1.0, {In}.z, clamp({Strength}, 0.0, 1.0)));
        Artistic|Normal Blend|A:3=0;0;1,B:3=0;0;1|Out:3|{Out} = blendNormals({A}, {B});
        Artistic|Normal From Height|In:1=0,Strength:1=.02|Out:3|{ vec3 gx = dFdx(vPos), gy = dFdy(vPos); vec3 gr = cross(gy, worldNormal), gq = cross(worldNormal, gx); float gd = dot(gx, gr); vec3 gs = sign(gd) * (dFdx({In}) * gr + dFdy({In}) * gq); vec3 gn2 = normalize(abs(gd) * worldNormal - gs * {Strength}); {Out} = vec3(dot(gn2, normalize(vTan)), dot(gn2, normalize(vBit)), dot(gn2, worldNormal)); }|s
        Logic|Comparison|A:1=0,B:1=0|Out:1|{Out} = {cmp} ? 1.0 : 0.0;||Equal,Not Equal,Less,Less Or Equal,Greater,Greater Or Equal
        Logic|Branch|Predicate:1=0,True:D=1,False:D=0|Out:D|{Out} = {Predicate} > 0.5 ? {True} : {False};
        Logic|And|A:1=0,B:1=0|Out:1|{Out} = {A} > 0.5 && {B} > 0.5 ? 1.0 : 0.0;
        Logic|Or|A:1=0,B:1=0|Out:1|{Out} = max({A}, {B}) > 0.5 ? 1.0 : 0.0;
        Logic|Not|In:1=0|Out:1|{Out} = {In} > 0.5 ? 0.0 : 1.0;
        Custom|Custom Code|A:4=0,B:4=0,C:4=0|Out:4|{ vec4 A = {A}, B = {B}, C = {C}, Out = vec4(0.0); {text} {Out} = Out; }
        """;
    static Vector4 V(string s) { var p = s.Split(';').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); return p.Length == 1 ? new(p[0], p[0], p[0], p[0]) : new(p[0], p[1], p.Length > 2 ? p[2] : 0, p.Length > 3 ? p[3] : 0); } public static readonly string[] Auto = ["uv", "screen", "world", "normal", "view"];
    static NodeKind() { foreach (var line in List.Split('\n', StringSplitOptions.RemoveEmptyEntries)) { var body = line.Trim(); var c = new List<string>(); int depth = 0, from = 0; for (int i = 0; i < body.Length; i++) { if (body[i] == '{') depth++; else if (body[i] == '}') depth--; else if (body[i] == '|' && depth == 0 && !(i + 1 < body.Length && c.Count == 4 && (body[i + 1] == '|' && false))) { c.Add(body[from..i]); from = i + 1; } } c.Add(body[from..]); var k = new NodeKind { Group = c[0], Name = c[1], Code = c[4], In = c[2] == "" ? [] : c[2].Split(',').Select(x => { var a = x.Split(':'); var t = a[1]; var d = t.Length > 2 ? t[2..] : ""; int auto = Array.IndexOf(Auto, d); return (a[0], t[0], auto >= 0 ? new Vector4(float.NaN, auto, 0, 0) : d == "" ? default : V(d)); }).ToArray(), Out = c[3].Split(',').Select(x => { var a = x.Split(':'); return (a[0], a[1][0]); }).ToArray() }; if (c.Count > 5) { if (c[5].Contains('s')) k.Vertex = false; if (c[5].Contains('v')) k.Surface = false; } if (c.Count > 6) k.Choices = c[6].Split(','); All[k.Name] = k; }
        All["Surface"] = new() { Name = "Surface", Group = "Output", Code = "", In = [("Position", '3', new(float.NaN, 9, 0, 0)), ("Color", '3', new(.7f, .7f, .7f, 1)), ("Alpha", '1', Vector4.one), ("Normal", '3', new(0, 0, 1, 0)), ("Metallic", '1', default), ("Smoothness", '1', new(.5f, 0, 0, 0)), ("Occlusion", '1', Vector4.one), ("Emission", '3', default), ("Cutoff", '1', new(.5f, 0, 0, 0))], Out = [] }; All["Sub Graph"] = new() { Name = "Sub Graph", Group = "Sub", Code = "", In = [], Out = [("Out", '3')] }; All["Sub Output"] = new() { Name = "Sub Output", Group = "Output", Code = "", In = [("Out", '3', default)], Out = [] }; All["Property"] = new() { Name = "Property", Group = "Property", Property = true, Code = "", In = [], Out = [("Out", 'P')] }; }
}
/// A shader made of joined boxes instead of text.
public sealed class ShaderGraph { public List<ShaderProperty> properties = new(); public List<GraphNode> nodes = new(); public List<GraphLink> links = new(); public SurfaceType kind; public bool unlit; public int next = 1; public List<GraphNote> notes = new(); public bool pictures = true; /// A graph for use inside others gives these instead of a surface.
    public List<GraphOut> outputs = new(); public bool IsSub => outputs.Count > 0; /// Finds a sub graph by its number.
    public static Func<string, ShaderGraph> finder = _ => null;
    public static ShaderGraph FreshSub() { var g = new ShaderGraph { unlit = true }; g.outputs.Add(new() { name = "Out", size = 3 }); g.properties.Add(new() { name = "_Input", display = "Input", type = ShaderPropertyType.Color, value = Vector4.one }); var o = g.Add("Sub Output", new(420, 60)); var c = g.Add("Property", new(190, 90)); c.text = "_Input"; g.Fresh_(); g.Link(c.id, 0, o.id, 0); return g; }
    /// Gives sub graphs and their output box the ports they have now.
    public void Fresh_(int deep = 0) { foreach (var n in nodes) { if (n.type == "Sub Output") n.own = new() { Name = "Sub Output", Group = "Output", Code = "", In = outputs.Select(o => (o.name, (char)('0' + Math.Clamp(o.size, 1, 4)), new Vector4(0, 0, 0, 1))).ToArray(), Out = [] }; else if (n.type == "Sub Graph") { var g = deep < 6 ? finder(n.text) : null; n.sub = g; n.own = g == null ? new() { Name = "Sub Graph", Group = "Sub", Code = "", In = [], Out = [("Out", '3')] } : new() { Name = n.title = g.name, Group = "Sub", Code = "", In = g.properties.Where(p => !p.hidden).Select(p => (p.display == "" ? p.name : p.display, p.type switch { ShaderPropertyType.Texture => 'T', ShaderPropertyType.Color or ShaderPropertyType.Vector => '4', _ => '1' }, p.value)).ToArray(), Out = g.outputs.Select(o => (o.name, (char)('0' + Math.Clamp(o.size, 1, 4)))).ToArray() }; } else continue; while (n.values.Count < n.own.In.Length) n.values.Add(n.own.In[n.values.Count].value); } foreach (var l in links.ToArray()) if (Node(l.from) is { } a && Node(l.to) is { } b && (l.output >= Kind(a).Out.Length || l.input >= Kind(b).In.Length)) links.Remove(l); }
    [NonSerialized] public string name = ""; public bool Uses(string guid, int deep = 0) => deep < 8 && nodes.Any(n => n.type == "Sub Graph" && (n.text == guid || finder(n.text)?.Uses(guid, deep + 1) == true));
    public static ShaderGraph Fresh() { var g = new ShaderGraph(); g.properties.Add(new() { name = "_Color", display = "Color", type = ShaderPropertyType.Color, value = new(.3f, .6f, 1, 1) }); var o = g.Add("Surface", new(420, 60)); var c = g.Add("Property", new(190, 90)); c.text = "_Color"; g.Link(c.id, 0, o.id, 1); return g; }
    public GraphNode Node(int id) => nodes.FirstOrDefault(n => n.id == id); public GraphNode Output => nodes.FirstOrDefault(n => n.type is "Surface" or "Sub Output"); public GraphNode Add(string type, Vector2 at) { var n = new GraphNode { id = next++, type = type, place = at }; var k = NodeKind.All[type]; foreach (var i in k.In) n.values.Add(i.value); if (k.In.Length == 0) n.values.Add(type == "Color" ? Vector4.one : default); nodes.Add(n); return n; } public GraphNode AddSub(string guid, Vector2 at) { var n = new GraphNode { id = next++, type = "Sub Graph", place = at, text = guid }; nodes.Add(n); Fresh_(); return n; }
    public void Remove(int id) { if (Node(id) is not { } n || n.type is "Surface" or "Sub Output") return; nodes.Remove(n); links.RemoveAll(l => l.from == id || l.to == id); }
    /// Joins an output to an input. Gives a reason when it cannot be done.
    public string Link(int from, int output, int to, int input) { if (from == to) return "A box cannot feed itself"; if (Node(from) is not { } a || Node(to) is not { } b) return "Missing"; char x = Kind(a).Out[output].type, y = Kind(b).In[input].type; bool tex = x == 'P' ? Property(a)?.type == ShaderPropertyType.Texture : x == 'T'; if (tex != (y == 'T')) return tex ? "A picture goes into a Texture input" : "This input needs a picture"; bool Loops(int n) => n == to || links.Where(l => l.to == n).Any(l => Loops(l.from)); if (Loops(from)) return "This would make a circle"; links.RemoveAll(l => l.to == to && l.input == input); links.Add(new() { from = from, output = output, to = to, input = input }); return null; }
    public static NodeKind Kind(GraphNode n) => n.own ?? NodeKind.All.GetValueOrDefault(n.type) ?? NodeKind.All["Number"]; public ShaderProperty Property(GraphNode n) => properties.FirstOrDefault(p => p.name == n.text);
    public string ToJson() => Json.Block(this, _ => null).ToJsonString(Json.Pretty); public static ShaderGraph FromJson(string s) { var g = Json.Read(JsonNode.Parse(s), new ShaderGraph(), (_, _) => null); foreach (var n in g.nodes) { var k = Kind(n); while (n.values.Count < Math.Max(1, k.In.Length)) n.values.Add(n.values.Count < k.In.Length ? k.In[n.values.Count].value : default); g.next = Math.Max(g.next, n.id + 1); } g.links.RemoveAll(l => g.Node(l.from) == null || g.Node(l.to) == null); g.Fresh_(); return g; }
    // --- into code
    static string F(float v) => float.IsFinite(v) ? v.ToString("0.0#######", CultureInfo.InvariantCulture) : "0.0"; static string Vec(Vector4 v, int n) => n switch { 1 => F(v.x), 2 => $"vec2({F(v.x)}, {F(v.y)})", 3 => $"vec3({F(v.x)}, {F(v.y)}, {F(v.z)})", _ => $"vec4({F(v.x)}, {F(v.y)}, {F(v.z)}, {F(v.w)})" }; static string T(int n) => n == 1 ? "float" : "vec" + n;
    static string Cast(string e, int from, int to) => from == to ? e : to == 1 ? $"({e}).x" : from == 1 ? $"vec{to}({e})" : from > to ? $"({e}).{"xyzw"[..to]}" : to == 4 ? from == 3 ? $"vec4({e}, 1.0)" : $"vec4({e}, 0.0, 1.0)" : $"vec3({e}, 0.0)";
    sealed class Writer { public string prefix = ""; public Dictionary<string, (string e, int n)> props; public StringBuilder b = new(); public Dictionary<int, (string name, int size)[]> done = new(); public bool vertex; public string problem; }
    int Size(ShaderProperty p) => p?.type switch { ShaderPropertyType.Color or ShaderPropertyType.Vector => 4, ShaderPropertyType.Texture => 0, _ => 1 };
    (string e, int n) Input(Writer w, GraphNode n, int i) { var l = links.FirstOrDefault(x => x.to == n.id && x.input == i); if (l.from != 0 && Node(l.from) is { } s) { var o = Emit(w, s); return l.output < o.Length ? o[l.output] : ("0.0", 1); } var k = Kind(n).In[i]; var v = i < n.values.Count ? n.values[i] : k.value; if (float.IsNaN(v.x) || float.IsNaN(k.value.x) && v.x == 0 && v.y == k.value.y && v.z == 0 && v.w == 0) return ((int)k.value.y) switch { 0 => ("uv", 2), 1 => (w.vertex ? "vec2(0.0)" : "screenUV", 2), 2 => ("GWORLD", 3), 3 => ("GNORMAL", 3), 4 => (w.vertex ? "vec3(0.0, 0.0, 1.0)" : "viewDir", 3), _ => ("", 3) }; int sz = k.type is 'D' or 'T' ? 0 : k.type - '0'; return sz == 0 ? (k.type == 'T' ? "" : Vec(v, 4), k.type == 'T' ? 0 : -1) : (Vec(v, sz), sz); }
    (string, int)[] Emit(Writer w, GraphNode n) { if (w.done.TryGetValue(n.id, out var d)) return d; var k = Kind(n); if (k.Property) { var p = Property(n); if (p != null && w.props != null) return w.done[n.id] = [w.props.GetValueOrDefault(p.name, ("0.0", 1))]; return w.done[n.id] = [(p?.name ?? "0.0", p == null ? 1 : Size(p))]; } if (w.vertex ? !k.Vertex : !k.Surface) { w.problem ??= w.vertex ? $"{k.Name} cannot be used for Position" : $"{k.Name} works only for Position"; return w.done[n.id] = k.Out.Select(o => ("0.0", 1)).ToArray(); }
        var got = k.In.Select((x, i) => Input(w, n, i)).ToArray(); if (n.type == "Sub Graph") { if (n.sub is not { } sg || sg.Output is not { } so) { w.problem ??= "A sub graph is missing"; return w.done[n.id] = k.Out.Select(o => (Vec(default, o.type - '0'), o.type - '0')).ToArray(); } var inner = new Writer { b = w.b, vertex = w.vertex, prefix = w.prefix + "g" + n.id + "_", props = new() }; int q = 0; foreach (var p in sg.properties.Where(p => !p.hidden)) { int sz = k.In[q].type == 'T' ? 0 : k.In[q].type - '0'; if (sz == 0) { if (got[q].e == "") { w.problem ??= $"{k.Name} needs a picture. Join a texture property to it."; return w.done[n.id] = k.Out.Select(o => (Vec(Vector4.one, o.type - '0'), o.type - '0')).ToArray(); } inner.props[p.name] = (got[q].e, 0); } else { string nm = $"{inner.prefix}in{q}"; w.b.Append($"{T(sz)} {nm} = {Cast(got[q].e, got[q].n, sz)}; "); inner.props[p.name] = (nm, sz); } q++; } var res = new (string, int)[k.Out.Length]; for (int i = 0; i < res.Length; i++) { var (e, en) = sg.Input(inner, so, i); int sz = k.Out[i].type - '0'; res[i] = ($"{w.prefix}n{n.id}_{i}", sz); w.b.Append($"{T(sz)} {res[i].Item1} = {Cast(en < 0 ? Vec(so.values[i], sz) : e, en < 0 ? sz : en, sz)};\n"); } w.problem ??= inner.problem; return w.done[n.id] = res; } int dyn = 1; for (int i = 0; i < got.Length; i++) if (k.In[i].type == 'D' && got[i].n > 0) dyn = Math.Max(dyn, got[i].n); var outs = k.Out.Select((o, i) => ($"{w.prefix}n{n.id}_{i}", o.type == 'D' ? dyn : o.type - '0')).ToArray(); var s = k.Code; for (int i = 0; i < got.Length; i++) { char t = k.In[i].type; string e; if (t == 'T') { e = got[i].e; if (e == "") { w.problem ??= $"{k.Name} needs a picture. Join a texture property to it."; e = "uTexNone"; return w.done[n.id] = k.Out.Select(o => (Vec(Vector4.one, Math.Max(1, o.type - '0')), Math.Max(1, o.type - '0'))).ToArray(); } } else { int sz = t == 'D' ? dyn : t - '0'; e = got[i].n < 0 ? Vec(n.values[i], sz) : Cast(got[i].e, got[i].n, sz); } s = s.Replace("{" + k.In[i].name + "}", t == 'T' ? e : "(" + e + ")"); }
        for (int i = 0; i < outs.Length; i++) { s = s.Replace("{" + k.Out[i].name + "}", outs[i].Item1); w.b.Append($"{T(outs[i].Item2)} {outs[i].Item1}; "); } string cmp = n.choice switch { 1 => "!=", 2 => "<", 3 => "<=", 4 => ">", 5 => ">=", _ => "==" }; if (s.Contains("{cmp}")) s = s.Replace("{cmp}", $"({Cast(got[0].n < 0 ? Vec(n.values[0], 1) : got[0].e, Math.Max(1, got[0].n), 1)}) {cmp} ({Cast(got[1].n < 0 ? Vec(n.values[1], 1) : got[1].e, Math.Max(1, got[1].n), 1)})"); s = s.Replace("{D}", T(dyn)).Replace("{choicetext}", k.Choices?[Math.Clamp(n.choice, 0, k.Choices.Length - 1)] ?? "xyz").Replace("{choice}", n.choice.ToString()).Replace("{v0}", Vec(n.values.Count > 0 ? n.values[0] : default, 4)).Replace("{text}", n.text); w.b.Append(s).Append('\n'); return w.done[n.id] = outs; }
    const string FsNames = "\n#define GWORLD vPos\n#define GNORMAL gn\n#define GEYE uEye\n#define GCOLOR vCol\n#define GTEX texture\n#define GFW fwidth\n", FsEnd = "\n#undef GWORLD\n#undef GNORMAL\n#undef GEYE\n#undef GCOLOR\n#undef GTEX\n#undef GFW\n", VsNames = "\n#define GWORLD ((objectToWorld * vec4(position, 1.0)).xyz)\n#define GOBJECT position0\n#define GNORMAL (mat3(objectToWorld) * normal)\n#define GCOLOR color\n#define GTEX(t, p) textureLod(t, p, 0.0)\n#define GFW(x) 0.001\nvec3 position0 = position;\n", VsEnd = "\n#undef GWORLD\n#undef GOBJECT\n#undef GNORMAL\n#undef GCOLOR\n#undef GTEX\n#undef GFW\n";
    /// One shader that can show what each box gives, chosen by the value _which. Tells which boxes it knows.
    public Shader Pictures(out List<int> ids) { ids = new(); var s = new Shader { properties = properties.Select(p => p.Clone()).ToList(), unlit = true, name = "pictures" }; s.properties.Add(new() { name = "_which", type = ShaderPropertyType.Float }); var w = new Writer(); var b = new StringBuilder(); foreach (var n in nodes) { var k = Kind(n); if (k.Out.Length == 0 || !k.Surface || k.Property && Property(n) == null || n.type is "Number" or "Color") continue; var r = Emit(w, n); if (r.Length == 0) continue; var (e, z) = r[0]; b.Append($"if (_which == {F(n.id)}) s.albedo = {(z == 0 ? $"texture({e}, uv).rgb" : Cast(e, z, 3))};\n"); ids.Add(n.id); } s.surface = FsNames + w.b + b + FsEnd; s.Changed(); return s; }
    /// Makes the shader. `show` draws only what one box gives, for looking at it.
    public Shader Build(Shader into = null, int show = 0) { var s = into ?? new Shader(); s.properties = properties.Select(p => p.Clone()).ToList(); s.kind = kind; s.unlit = unlit || show != 0; s.animated = false; s.vertex = ""; var o = Output; var w = new Writer(); var b = new StringBuilder();
        if (outputs.Count > 0 && show == 0 && o != null) { var (e, n) = Input(w, o, 0); int sz = Math.Clamp(outputs[0].size, 1, 4); b.Append($"s.albedo = {Cast(n < 0 ? Vec(o.values[0], sz) : Cast(e, n, sz), sz, 3)};"); s.unlit = true; s.surface = FsNames + w.b + b + FsEnd; s.Fail(w.problem); s.Changed(); return s; } if (show != 0 && Node(show) is { } look && look.type is not ("Surface" or "Sub Output")) { var r = Emit(w, look); var (e, n) = r.Length > 0 ? r[0] : ("0.0", 1); if (n == 0) b.Append($"s.albedo = texture({e}, uv).rgb;"); else b.Append($"s.albedo = {Cast(e, n, 3)};"); s.surface = FsNames + w.b + b + FsEnd; s.Fail(w.problem); s.Changed(); return s; }
        if (o != null) { string In(int i, int size) { var (e, n) = Input(w, o, i); return n < 0 ? Vec(o.values[i], size) : Cast(e, n, size); } bool Has(int i) => links.Any(l => l.to == o.id && l.input == i); string col = In(1, 3), al = In(2, 1); if (unlit) b.Append($"s.albedo = {col}; s.alpha = {al}; s.emission = {In(7, 3)};"); else { b.Append($"s.albedo = {col}; s.alpha = {al}; s.metallic = {In(4, 1)}; s.smoothness = {In(5, 1)}; s.occlusion = {In(6, 1)}; s.emission = {In(7, 3)};"); if (Has(3)) b.Append($" s.normal = {In(3, 3)}; s.bumped = true;"); } b.Append($" s.cutoff = {In(8, 1)};"); if (Has(0)) { var v = new Writer { vertex = true }; var l = links.First(q => q.to == o.id && q.input == 0); var r = Emit(v, Node(l.from)); s.vertex = VsNames + v.b + $"position = {Cast(r[l.output].Item1, r[l.output].Item2, 3)};" + VsEnd; w.problem ??= v.problem; } } s.surface = FsNames + w.b + b + FsEnd; s.Fail(w.problem); s.Changed(); return s; }
}
