// What shaders written for Unity expect to find. Own code of this engine; the names are the ones that shaders call.
#define SHADER_API_GLES3 1
#define SHADER_API_MOBILE 1
#define SHADER_TARGET 35
#define UNITY_VERSION 60000000
#define UNITY_NO_SCREENSPACE_SHADOWS 1
#define UNITY_COLORSPACE_LINEAR 1
#define UNITY_NEAR_CLIP_VALUE -1.0
#define UNITY_RAW_FAR_CLIP_VALUE 1.0
#define UNITY_SHOULD_SAMPLE_SH 1
#define UNITY_BRANCH
#define UNITY_FLATTEN
#define UNITY_UNROLL
#define UNITY_LOOP
#define UNITY_FASTCOORDCOUNT
#define UNITY_INSTANCED_SH
#define UNITY_POSITION(p) float4 p : SV_POSITION
#define UNITY_VPOS_TYPE float4
#define PI 3.14159265359
#define TWO_PI 6.28318530718
#define FOUR_PI 12.5663706144
#define HALF_PI 1.57079632679
#define INV_PI 0.31830988618
#define INV_TWO_PI 0.15915494309
#define FLT_EPSILON 1.192092896e-07
#define FLT_MIN 1.175494351e-38
#define FLT_MAX 3.402823466e+38
#define HALF_MIN 6.103515625e-5
#define HALF_MAX 65504.0
#define UNITY_PI 3.14159265359f
#define UNITY_TWO_PI 6.28318530718f
#define UNITY_FOUR_PI 12.5663706144f
#define UNITY_HALF_PI 1.57079632679f
#define UNITY_INV_PI 0.31830988618f
#define UNITY_INV_TWO_PI 0.15915494309f
#define unity_ColorSpaceGrey fixed4(0.214, 0.214, 0.214, 0.5)
#define unity_ColorSpaceDouble fixed4(4.5948, 4.5948, 4.5948, 2.0)
#define unity_ColorSpaceDielectricSpec half4(0.04, 0.04, 0.04, 0.96)
#define unity_ColorSpaceLuminance half4(0.0396819152, 0.458021790, 0.00609653955, 1.0)
#define kDielectricSpec half4(0.04, 0.04, 0.04, 0.96)
__glsl float4x4 unity_ObjectToWorld = "s3O2W" "o2w";
__glsl float4x4 unity_WorldToObject = "s3W2O" "w2o";
__glsl int unity_InstanceID = "s3Id" "iid";
__glsl bool s3Proc = "s3Pr" "proc";
__glsl float4x4 unity_MatrixVP = "s3VP" "vp";
__glsl float4x4 unity_MatrixV = "s3V" "v";
__glsl float4x4 unity_MatrixInvV = "s3IV" "iv";
__glsl float4x4 unity_MatrixInvVP = "s3IVP" "ivp";
__glsl float4x4 glstate_matrix_projection = "s3P" "p";
__glsl float4x4 unity_CameraProjection = "s3P" "p";
__glsl float4x4 unity_CameraInvProjection = "s3IP" "ip";
__glsl float4x4 unity_CameraToWorld = "s3C2W" "c2w";
__glsl float4x4 unity_WorldToCamera = "s3W2C" "w2c";
__glsl float4 unity_WorldTransformParams = "vec4(1.0)";
__glsl float4 unity_LODFade = "vec4(1.0)";
__glsl float3 _WorldSpaceCameraPos = "uEye" "eye";
__glsl float4 _ProjectionParams = "s3PP" "pp";
__glsl float4 _ScreenParams = "s3SP" "sp";
__glsl float4 _ScaledScreenParams = "s3SP" "sp";
__glsl float4 _ZBufferParams = "s3ZB" "zb";
__glsl float4 unity_OrthoParams = "s3OP" "op";
__glsl float4 _Time = "vec4(uTime.x * 0.05, uTime.x, uTime.x * 2.0, uTime.x * 3.0)" "time";
__glsl float4 _TimeParameters = "vec4(uTime.xyz, 0.0)" "time";
__glsl float4 _SinTime = "sin(uTime.x * vec4(0.125, 0.25, 0.5, 1.0))" "time";
__glsl float4 _CosTime = "cos(uTime.x * vec4(0.125, 0.25, 0.5, 1.0))" "time";
__glsl float4 unity_DeltaTime = "vec4(uTime.w, 1.0 / max(uTime.w, 1e-4), uTime.w, 1.0 / max(uTime.w, 1e-4))" "time";
__glsl float4 _WorldSpaceLightPos0 = "s3LP" "light";
__glsl float4 _LightColor0 = "s3LC" "light";
__glsl float4 _MainLightPosition = "s3LP" "light";
__glsl float4 _MainLightColor = "s3LC" "light";
__glsl float s3Atten = "s3At" "atten";
__glsl float s3ShadowAt(float3 at) = "s3ShadeAt" "shadeat";
__glsl float4 unity_FogColor = "vec4(uFog.rgb, 1.0)" "env";
__glsl fixed4 unity_AmbientSky = "vec4(s3Amb(vec3(0.0, 1.0, 0.0)), 1.0)" "amb";
__glsl fixed4 unity_AmbientEquator = "vec4(s3Amb(vec3(1.0, 0.0, 0.0)), 1.0)" "amb";
__glsl fixed4 unity_AmbientGround = "vec4(s3Amb(vec3(0.0, -1.0, 0.0)), 1.0)" "amb";
__glsl sampler2D _CameraDepthTexture = "uSceneDepth" "scene";
__glsl sampler2D _CameraOpaqueTexture = "uSceneColor" "scene";
__glsl sampler2D _GrabTexture = "uSceneColor" "scene";
__glsl float4 _GrabTexture_TexelSize = "vec4(1.0 / s3SP.xy, s3SP.xy)" "sp";
__glsl float4 _CameraDepthTexture_TexelSize = "vec4(1.0 / s3SP.xy, s3SP.xy)" "sp";
__glsl float4 _CameraOpaqueTexture_TexelSize = "vec4(1.0 / s3SP.xy, s3SP.xy)" "sp";
__glsl float3 s3Ambient(float3 n) = "s3Amb" "amb";
__glsl float3 s3Fog(float3 c, float d) = "fog" "env";
__glsl float3 s3Mirror(float3 dir, float mip) = "s3Mir" "mirror";
__glsl int s3LightCount() = "s3Lamps" "lamps";
__glsl void s3Light(int i, float3 at, out float3 dir, out float3 color, out float atten) = "s3Lamp" "lamps";
__glsl float3 s3Pbr(float3 albedo, float metallic, float3 specular, float smoothness, float occlusion, float3 emission, float3 normal, float3 at) = "s3Pbr" "pbr";
#define _Object2World unity_ObjectToWorld
#define _World2Object unity_WorldToObject
#define UNITY_MATRIX_M unity_ObjectToWorld
#define UNITY_MATRIX_I_M unity_WorldToObject
#define UNITY_MATRIX_VP unity_MatrixVP
#define UNITY_MATRIX_V unity_MatrixV
#define UNITY_MATRIX_I_V unity_MatrixInvV
#define UNITY_MATRIX_I_VP unity_MatrixInvVP
#define UNITY_MATRIX_P glstate_matrix_projection
#define UNITY_MATRIX_MVP mul(unity_MatrixVP, unity_ObjectToWorld)
#define UNITY_MATRIX_MV mul(unity_MatrixV, unity_ObjectToWorld)
#define UNITY_MATRIX_T_MV transpose(UNITY_MATRIX_MV)
#define UNITY_MATRIX_IT_MV transpose(mul(unity_WorldToObject, unity_MatrixInvV))
#define UNITY_LIGHTMODEL_AMBIENT unity_AmbientSky
#define glstate_lightmodel_ambient unity_AmbientSky
#define unity_4LightPosX0 float4(0, 0, 0, 0)
// pictures
#define UNITY_SAMPLE_TEX2D(t, uv) tex2D(t, uv)
#define UNITY_SAMPLE_TEX2D_SAMPLER(t, s, uv) tex2D(t, uv)
#define UNITY_SAMPLE_TEX2D_LOD(t, uv, l) tex2Dlod(t, float4(uv, 0, l))
#define UNITY_SAMPLE_TEXCUBE(t, d) texCUBE(t, d)
#define UNITY_SAMPLE_TEXCUBE_LOD(t, d, l) texCUBElod(t, float4(d, l))
#define UNITY_SAMPLE_TEX2DARRAY(t, c) t.Sample(s3State, c)
#define UNITY_DECLARE_TEX2D(t) sampler2D t
#define UNITY_DECLARE_TEX2D_NOSAMPLER(t) sampler2D t
#define UNITY_DECLARE_TEXCUBE(t) samplerCUBE t
#define UNITY_DECLARE_TEX2DARRAY(t) Texture2DArray t
#define UNITY_DECLARE_DEPTH_TEXTURE(t) sampler2D_float t
#define UNITY_DECLARE_SCREENSPACE_TEXTURE(t) sampler2D t
#define UNITY_SAMPLE_SCREENSPACE_TEXTURE(t, uv) tex2D(t, uv)
#define UNITY_ARGS_TEX2D(t) t
#define UNITY_PASS_TEX2D(t) t
#define UNITY_SAMPLE_DEPTH(v) (v).r
#define SAMPLE_DEPTH_TEXTURE(t, uv) (tex2D(t, uv).r)
#define SAMPLE_DEPTH_TEXTURE_PROJ(t, uv) (tex2Dproj(t, uv).r)
#define SAMPLE_DEPTH_TEXTURE_LOD(t, uv) (tex2Dlod(t, uv).r)
#define UNITY_PROJ_COORD(a) a
#define SCREENSPACE_TEXTURE sampler2D
SamplerState s3State;
#define TEXTURE2D(t) Texture2D t
#define TEXTURE2D_FLOAT(t) Texture2D_float t
#define TEXTURE2D_HALF(t) Texture2D t
#define TEXTURE2D_X(t) Texture2D t
#define TEXTURE2D_X_FLOAT(t) Texture2D_float t
#define TEXTURE2D_ARRAY(t) Texture2DArray t
#define TEXTURECUBE(t) TextureCube t
#define TEXTURE3D(t) Texture3D t
#define SAMPLER(s) SamplerState s
#define TEXTURE2D_PARAM(t, s) Texture2D t, SamplerState s
#define TEXTURE2D_ARGS(t, s) t, s
#define TEXTURE2D_X_PARAM(t, s) Texture2D t, SamplerState s
#define TEXTURE2D_X_ARGS(t, s) t, s
#define TEXTURECUBE_PARAM(t, s) TextureCube t, SamplerState s
#define TEXTURECUBE_ARGS(t, s) t, s
#define SAMPLE_TEXTURE2D(t, s, uv) t.Sample(s, uv)
#define SAMPLE_TEXTURE2D_LOD(t, s, uv, l) t.SampleLevel(s, uv, l)
#define SAMPLE_TEXTURE2D_BIAS(t, s, uv, l) t.SampleBias(s, uv, l)
#define SAMPLE_TEXTURE2D_GRAD(t, s, uv, x, y) t.SampleGrad(s, uv, x, y)
#define SAMPLE_TEXTURE2D_X(t, s, uv) t.Sample(s, uv)
#define SAMPLE_TEXTURE2D_X_LOD(t, s, uv, l) t.SampleLevel(s, uv, l)
#define SAMPLE_TEXTURE2D_ARRAY(t, s, uv, i) t.Sample(s, float3(uv, i))
#define SAMPLE_TEXTURE2D_ARRAY_LOD(t, s, uv, i, l) t.SampleLevel(s, float3(uv, i), l)
#define SAMPLE_TEXTURE2D_ARRAY_BIAS(t, s, uv, i, b) t.SampleBias(s, float3(uv, i), b)
#define SAMPLE_TEXTURE2D_ARRAY_GRAD(t, s, uv, i, x, y) t.SampleGrad(s, float3(uv, i), x, y)
#define SAMPLE_TEXTURECUBE_BIAS(t, s, d, b) t.SampleBias(s, d, b)
#define SAMPLE_TEXTURE3D_LOD(t, s, d, l) t.SampleLevel(s, d, l)
#define LOAD_TEXTURE2D_LOD(t, uv, l) t.Load(int3(uv, l))
#define LOAD_TEXTURE2D_ARRAY(t, uv, i) t.Load(int4(uv, i, 0))
#define FRONT_FACE_TYPE bool
#define FRONT_FACE_SEMANTIC SV_IsFrontFace
#define IS_FRONT_VFACE(v, a, b) ((v) ? (a) : (b))
#define SAMPLE_TEXTURECUBE(t, s, d) t.Sample(s, d)
#define SAMPLE_TEXTURECUBE_LOD(t, s, d, l) t.SampleLevel(s, d, l)
#define SAMPLE_TEXTURE3D(t, s, d) t.Sample(s, d)
#define SAMPLE_DEPTH_TEXTURE_X(t, s, uv) t.Sample(s, uv).r
#define LOAD_TEXTURE2D(t, uv) t.Load(int3(uv, 0))
#define TRANSFORM_TEX(tex, name) (tex.xy * name##_ST.xy + name##_ST.zw)
#define TRANSFORM_UV(i) v.texcoord.xy
#define UnityStereoTransformScreenSpaceTex(uv) uv
#define UnityStereoScreenSpaceUVAdjust(uv, st) uv
#define UNITY_TRANSFER_DEPTH(o)
#define UNITY_OUTPUT_DEPTH(i) return 0
#define COMPUTE_EYEDEPTH(o) o = -UnityObjectToViewPos(v.vertex).z
#define COMPUTE_DEPTH_01 (-UnityObjectToViewPos(v.vertex).z * _ProjectionParams.w)
#define COMPUTE_VIEW_NORMAL normalize(mul((float3x3)UNITY_MATRIX_IT_MV, v.normal))
// many of one kind, and two eyes
#define UNITY_VERTEX_INPUT_INSTANCE_ID
#define UNITY_VERTEX_OUTPUT_STEREO
#define UNITY_VERTEX_OUTPUT_STEREO_EYE_INDEX
#define UNITY_SETUP_INSTANCE_ID(v)
#define UNITY_TRANSFER_INSTANCE_ID(a, b)
#define UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o)
#define UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i)
#define UNITY_TRANSFER_VERTEX_OUTPUT_STEREO(a, b)
#define UNITY_INSTANCING_BUFFER_START(n)
#define UNITY_INSTANCING_BUFFER_END(n)
#define UNITY_INSTANCING_CBUFFER_START(n)
#define UNITY_INSTANCING_CBUFFER_END
#define UNITY_DEFINE_INSTANCED_PROP(ty, n) ty n;
#define UNITY_ACCESS_INSTANCED_PROP(a, n) n
#define UNITY_GET_INSTANCE_ID(v) 0
#define CBUFFER_START(n) cbuffer n {
#define CBUFFER_END };
#define UNITY_CBUFFER_START(n) cbuffer n {
#define UNITY_CBUFFER_END };
#define UNITY_INITIALIZE_OUTPUT(ty, n) n = (ty)0
// fog
#define UNITY_FOG_COORDS(i) float fogCoord : TEXCOORD##i;
#define UNITY_FOG_COORDS_PACKED(i, ty) ty fogCoord : TEXCOORD##i;
#define UNITY_TRANSFER_FOG(o, p) o.fogCoord = (p).w
#define UNITY_TRANSFER_FOG_COMBINED_WITH_TSPACE(o, p)
#define UNITY_TRANSFER_FOG_COMBINED_WITH_WORLD_POS(o, p)
#define UNITY_EXTRACT_FOG(i)
#define UNITY_EXTRACT_FOG_FROM_TSPACE(i)
#define UNITY_APPLY_FOG(c, col) (col).rgb = s3Fog((col).rgb, (c).x)
#define UNITY_APPLY_FOG_COLOR(c, col, fc) (col).rgb = lerp((fc).rgb, (col).rgb, s3FogPart((c).x))
#define UNITY_CALC_FOG_FACTOR_RAW(c) float unityFogFactor = s3FogPart(c)
float s3FogPart(float d) { return s3Fog(float3(1, 1, 1), d).r - s3Fog(float3(0, 0, 0), d).r; }
// light and shadow
#define SHADOW_COORDS(i)
#define UNITY_SHADOW_COORDS(i)
#define UNITY_LIGHTING_COORDS(a, b)
#define LIGHTING_COORDS(a, b)
#define TRANSFER_SHADOW(o)
#define TRANSFER_SHADOW_WPOS(o, p)
#define UNITY_TRANSFER_SHADOW(o, uv)
#define UNITY_TRANSFER_LIGHTING(o, uv)
#define TRANSFER_VERTEX_TO_FRAGMENT(o)
#define SHADOW_ATTENUATION(i) s3Atten
#define UNITY_SHADOW_ATTENUATION(i, p) s3Atten
#define LIGHT_ATTENUATION(i) s3Atten
#define UNITY_LIGHT_ATTENUATION(d, i, p) half d = s3Atten
#define UNITY_SHADOW_W(w)
#define V2F_SHADOW_CASTER float4 pos : SV_POSITION
#define V2F_SHADOW_CASTER_NOPOS
#define V2F_SHADOW_CASTER_NOPOS_IS_EMPTY 1
#define TRANSFER_SHADOW_CASTER(o) o.pos = UnityObjectToClipPos(v.vertex);
#define TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) o.pos = UnityObjectToClipPos(v.vertex);
#define TRANSFER_SHADOW_CASTER_NOPOS(o, p) p = UnityObjectToClipPos(v.vertex);
#define TRANSFER_SHADOW_CASTER_NOPOS_LEGACY(o, p) p = UnityObjectToClipPos(v.vertex);
#define SHADOW_CASTER_FRAGMENT(i) return 0;
#define UNITY_APPLY_DITHER_CROSSFADE(p)
#define DIRECTIONAL_LIGHT 1
struct appdata_base { float4 vertex : POSITION; float3 normal : NORMAL; float4 texcoord : TEXCOORD0; };
struct appdata_tan { float4 vertex : POSITION; float4 tangent : TANGENT; float3 normal : NORMAL; float4 texcoord : TEXCOORD0; };
struct appdata_full { float4 vertex : POSITION; float4 tangent : TANGENT; float3 normal : NORMAL; float4 texcoord : TEXCOORD0; float4 texcoord1 : TEXCOORD1; float4 texcoord2 : TEXCOORD2; float4 texcoord3 : TEXCOORD3; fixed4 color : COLOR; };
struct appdata_particles { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 texcoord : TEXCOORD0; };
struct appdata_img { float4 vertex : POSITION; half2 texcoord : TEXCOORD0; };
struct v2f_img { float4 pos : SV_POSITION; half2 uv : TEXCOORD0; };
struct v2f_vertex_lit { float2 uv : TEXCOORD0; fixed4 diff : COLOR0; fixed4 spec : COLOR1; };
float4 UnityObjectToClipPos(float3 p) { return mul(unity_MatrixVP, mul(unity_ObjectToWorld, float4(p, 1.0))); }
float4 UnityObjectToClipPos(float4 p) { return UnityObjectToClipPos(p.xyz); }
float4 UnityWorldToClipPos(float3 p) { return mul(unity_MatrixVP, float4(p, 1.0)); }
float4 UnityViewToClipPos(float3 p) { return mul(glstate_matrix_projection, float4(p, 1.0)); }
float3 UnityObjectToViewPos(float3 p) { return mul(unity_MatrixV, mul(unity_ObjectToWorld, float4(p, 1.0))).xyz; }
float3 UnityObjectToViewPos(float4 p) { return UnityObjectToViewPos(p.xyz); }
float3 UnityWorldToViewPos(float3 p) { return mul(unity_MatrixV, float4(p, 1.0)).xyz; }
float4 UnityApplyLinearShadowBias(float4 p) { return p; }
float4 UnityClipSpaceShadowCasterPos(float4 v, float3 n) { return UnityObjectToClipPos(v); }
/* the shadow map moves its depths by itself, so these leave the place as it is */
float3 ApplyShadowBias(float3 positionWS, float3 normalWS, float3 lightDirection) { return positionWS; }
float4 ApplyShadowClamping(float4 positionCS) { positionCS.z = max(positionCS.z, -positionCS.w); return positionCS; }
float4 UnityPixelSnap(float4 p) { float2 h = _ScreenParams.xy * 0.5; p.xy = round(p.xy / p.w * h) / h * p.w; return p; }
float3 UnityObjectToWorldDir(float3 d) { return normalize(mul((float3x3)unity_ObjectToWorld, d)); }
float3 UnityWorldToObjectDir(float3 d) { return normalize(mul((float3x3)unity_WorldToObject, d)); }
float3 UnityObjectToWorldNormal(float3 n) { return normalize(mul(n, (float3x3)unity_WorldToObject)); }
float3 UnityWorldSpaceViewDir(float3 p) { return _WorldSpaceCameraPos.xyz - p; }
float3 UnityWorldSpaceLightDir(float3 p) { return _WorldSpaceLightPos0.xyz - p * _WorldSpaceLightPos0.w; }
float3 WorldSpaceViewDir(float4 v) { return UnityWorldSpaceViewDir(mul(unity_ObjectToWorld, v).xyz); }
float3 WorldSpaceLightDir(float4 v) { return UnityWorldSpaceLightDir(mul(unity_ObjectToWorld, v).xyz); }
float3 ObjSpaceViewDir(float4 v) { return mul(unity_WorldToObject, float4(_WorldSpaceCameraPos.xyz, 1)).xyz - v.xyz; }
float3 ObjSpaceLightDir(float4 v) { float3 o = mul(unity_WorldToObject, _WorldSpaceLightPos0).xyz; return o - v.xyz * _WorldSpaceLightPos0.w; }
#define TANGENT_SPACE_ROTATION float3 binormal = cross(normalize(v.normal), normalize(v.tangent.xyz)) * v.tangent.w; float3x3 rotation = float3x3(v.tangent.xyz, binormal, v.normal)
float4 ComputeScreenPos(float4 p) { return float4(p.xy * 0.5 + p.w * 0.5, p.zw); }
float4 ComputeNonStereoScreenPos(float4 p) { return ComputeScreenPos(p); }
float4 ComputeGrabScreenPos(float4 p) { return ComputeScreenPos(p); }
float LinearEyeDepth(float z) { return 1.0 / (_ZBufferParams.z * z + _ZBufferParams.w); }
float Linear01Depth(float z) { return 1.0 / (_ZBufferParams.x * z + _ZBufferParams.y); }
float LinearEyeDepth(float z, float4 b) { return 1.0 / (b.z * z + b.w); }
float Linear01Depth(float z, float4 b) { return 1.0 / (b.x * z + b.y); }
float SampleSceneDepth(float2 uv) { return tex2D(_CameraDepthTexture, uv).r; }
float3 SampleSceneColor(float2 uv) { return tex2D(_CameraOpaqueTexture, uv).rgb; }
float3 LoadSceneColor(uint2 p) { return tex2D(_CameraOpaqueTexture, p / _ScreenParams.xy).rgb; }
fixed3 UnpackNormal(fixed4 t) { return t.xyz * 2 - 1; }
half3 UnpackScaleNormal(half4 t, half s) { half3 n = t.xyz * 2 - 1; n.xy *= s; return n; }
half3 UnpackNormalWithScale(fixed4 t, float s) { return UnpackScaleNormal(t, s); }
half3 UnpackNormalScale(half4 t, half s) { return UnpackScaleNormal(t, s); }
half3 BlendNormals(half3 a, half3 b) { return normalize(half3(a.xy + b.xy, a.z * b.z)); }
half3 BlendNormal(half3 a, half3 b) { return BlendNormals(a, b); }
half LinearRgbToLuminance(half3 c) { return dot(c, half3(0.2126729, 0.7151522, 0.0721750)); }
half Luminance(half3 c) { return dot(c, half3(0.2126729, 0.7151522, 0.0721750)); }
half3 LinearToGammaSpace(half3 c) { return max(1.055 * pow(max(c, 0), 0.416666667) - 0.055, 0); }
half3 GammaToLinearSpace(half3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
float GammaToLinearSpaceExact(float v) { return v <= 0.04045 ? v / 12.92 : pow((v + 0.055) / 1.055, 2.4); }
float LinearToGammaSpaceExact(float v) { return v <= 0.0031308 ? v * 12.92 : 1.055 * pow(v, 0.416666667) - 0.055; }
bool IsGammaSpace() { return false; }
half3 DecodeHDR(half4 d, half4 k) { return d.rgb; }
half3 DecodeLightmap(fixed4 c) { return c.rgb; }
#define unity_Lightmap_HDR half4(1, 1, 0, 0)
#define unity_SpecCube0_HDR half4(1, 1, 0, 0)
#define UNITY_SPECCUBE_LOD_STEPS 6
float3 ShadeSH9(half4 n) { return s3Ambient(n.xyz); }
float3 ShadeSHPerPixel(half3 n, half3 a, float3 p) { return s3Ambient(n); }
float3 ShadeSHPerVertex(half3 n, half3 a) { return a; }
float3 Shade4PointLights(float4 x, float4 y, float4 z, float3 a, float3 b, float3 c, float3 d, float4 at, float3 p, float3 n) { return 0; }
float2 ParallaxOffset(half h, half height, half3 v) { h = h * height - height / 2.0; float3 w = normalize(v); w.z += 0.42; return h * (w.xy / w.z); }
fixed2 MultiplyUV(float4x4 m, float2 uv) { return mul(m, float4(uv, 0, 1)).xy; }
half2 TransformTriangleVertexToUV(float2 v) { return (v + 1.0) * 0.5; }
v2f_img vert_img(appdata_img v) { v2f_img o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
float4 EncodeFloatRGBA(float v) { float4 e = frac(float4(1.0, 255.0, 65025.0, 16581375.0) * v); return e - e.yzww * (1.0 / 255.0); }
float DecodeFloatRGBA(float4 e) { return dot(e, float4(1.0, 1 / 255.0, 1 / 65025.0, 1 / 16581375.0)); }
float2 EncodeFloatRG(float v) { float2 e = frac(float2(1.0, 255.0) * v); e.x -= e.y / 255.0; return e; }
float DecodeFloatRG(float2 e) { return dot(e, float2(1.0, 1 / 255.0)); }
float2 EncodeViewNormalStereo(float3 n) { float k = 1.7777; return n.xy / (n.z + 1) / k * 0.5 + 0.5; }
void DecodeDepthNormal(float4 e, out float d, out float3 n) { d = DecodeFloatRG(e.zw); n = float3(0, 0, 1); }
// the answers of surface functions
struct SurfaceOutput { fixed3 Albedo; fixed3 Normal; fixed3 Emission; half Specular; fixed Gloss; fixed Alpha; };
struct SurfaceOutputStandard { fixed3 Albedo; float3 Normal; half3 Emission; half Metallic; half Smoothness; half Occlusion; fixed Alpha; };
struct SurfaceOutputStandardSpecular { fixed3 Albedo; fixed3 Specular; float3 Normal; half3 Emission; half Smoothness; half Occlusion; fixed Alpha; };
struct UnityLight { half3 color; half3 dir; half ndotl; }; struct UnityIndirect { half3 diffuse; half3 specular; }; struct UnityGI { UnityLight light; UnityIndirect indirect; };
struct UnityGIInput { UnityLight light; float3 worldPos; half3 worldViewDir; half atten; half3 ambient; };
fixed4 _SpecColor;
fixed4 LightingLambert(SurfaceOutput s, half3 lightDir, half atten) { fixed4 c; c.rgb = s.Albedo * _LightColor0.rgb * (max(0, dot(s.Normal, lightDir)) * atten); c.a = s.Alpha; return c; }
fixed4 LightingBlinnPhong(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten) { half3 h = normalize(lightDir + viewDir); fixed diff = max(0, dot(s.Normal, lightDir)); float spec = pow(max(0, dot(s.Normal, h)), s.Specular * 128.0) * s.Gloss; fixed4 c; c.rgb = (s.Albedo * _LightColor0.rgb * diff + _LightColor0.rgb * _SpecColor.rgb * spec) * atten; c.a = s.Alpha; return c; }
void LightingStandard_GI(SurfaceOutputStandard s, UnityGIInput d, inout UnityGI gi) { gi.light = d.light; gi.light.color *= d.atten; gi.indirect.diffuse = s3Ambient(s.Normal) * s.Occlusion; gi.indirect.specular = s3Mirror(reflect(-d.worldViewDir, s.Normal), (1 - s.Smoothness) * 5) * s.Occlusion; }
// pictures drawn on a canvas and sprites
#define UNITY_UI_CLIP_RECT_OFF 1
__glsl float4 _ClipRect = "vec4(-1e9, -1e9, 1e9, 1e9)";
__glsl fixed4 _TextureSampleAdd = "vec4(0.0)";
__glsl float _UIMaskSoftnessX = "0.0";
__glsl float _UIMaskSoftnessY = "0.0";
__glsl float4 _RendererColor = "vec4(1.0)";
__glsl float4 _Flip = "vec4(1.0)";
__glsl float _EnableExternalAlpha = "0.0";
__glsl float4x4 UNITY_MATRIX_TEXTURE0 = "mat4(1.0)";
__glsl float4x4 UNITY_MATRIX_TEXTURE1 = "mat4(1.0)";
#define UNITY_Z_0_FAR_FROM_CLIPSPACE(c) max((c), 0)
#define UNITY_SAMPLE_1CHANNEL(t, uv) tex2D(t, uv).a
float2 TransformViewToProjection(float2 v) { return mul((float2x2)glstate_matrix_projection, v); }
float3 TransformViewToProjection(float3 v) { return mul((float3x3)glstate_matrix_projection, v); }
half OneMinusReflectivityFromMetallic(half m) { return 0.96 - m * 0.96; }
half3 DiffuseAndSpecularFromMetallic(half3 albedo, half metallic, out half3 specColor, out half oneMinusReflectivity) { specColor = lerp(half3(0.04, 0.04, 0.04), albedo, metallic); oneMinusReflectivity = OneMinusReflectivityFromMetallic(metallic); return albedo * oneMinusReflectivity; }
half3 PreMultiplyAlpha(half3 d, half a, half o, out half r) { r = 1 - o + a * o; return d * a; }
half SpecularStrength(half3 s) { return max(max(s.r, s.g), s.b); }
half3 EnergyConservationBetweenDiffuseAndSpecular(half3 albedo, half3 specColor, out half oneMinusReflectivity) { oneMinusReflectivity = 1 - SpecularStrength(specColor); return albedo * oneMinusReflectivity; }
half DotClamped(half3 a, half3 b) { return saturate(dot(a, b)); }
half SmoothnessToPerceptualRoughness(half s) { return 1 - s; }
half PerceptualRoughnessToRoughness(half r) { return r * r; }
half3 FresnelTerm(half3 f, half c) { half t = pow(saturate(1 - c), 5); return f + (1 - f) * t; }
half3 FresnelLerp(half3 a, half3 b, half c) { return lerp(a, b, pow(saturate(1 - c), 5)); }
float GGXTerm(float nh, float r) { float a2 = r * r; float d = (nh * a2 - nh) * nh + 1.0; return UNITY_INV_PI * a2 / (d * d + 1e-7); }
half4 BRDF1_Unity_PBS(half3 diffColor, half3 specColor, half oneMinusReflectivity, half smoothness, float3 normal, float3 viewDir, UnityLight light, UnityIndirect gi) { float3 h = normalize(light.dir + viewDir); half nl = saturate(dot(normal, light.dir)), nv = abs(dot(normal, viewDir)); float r = max((1 - smoothness) * (1 - smoothness), 0.002); float nh = saturate(dot(normal, h)); half lh = saturate(dot(light.dir, h)); half k = r * 0.5; half vis = 0.25 / max((nl * (1 - k) + k) * (nv * (1 - k) + k), 1e-4); half3 sp = max(0, vis * GGXTerm(nh, r) * UNITY_PI * nl) * FresnelTerm(specColor, lh); half3 c = diffColor * (gi.diffuse + light.color * nl) + sp * light.color + gi.specular * FresnelLerp(specColor, saturate(smoothness + 1 - oneMinusReflectivity), nv) / (r * r + 1); return half4(c, 1); }
#define BRDF2_Unity_PBS BRDF1_Unity_PBS
#define BRDF3_Unity_PBS BRDF1_Unity_PBS
#define UNITY_BRDF_PBS BRDF1_Unity_PBS
half4 LightingStandard(SurfaceOutputStandard s, float3 viewDir, UnityGI gi) { half o; half3 sp; half3 d = DiffuseAndSpecularFromMetallic(s.Albedo, s.Metallic, sp, o); half4 c = BRDF1_Unity_PBS(d, sp, o, s.Smoothness, s.Normal, viewDir, gi.light, gi.indirect); c.a = s.Alpha; return c; }
half4 LightingStandardSpecular(SurfaceOutputStandardSpecular s, float3 viewDir, UnityGI gi) { half o; half3 d = EnergyConservationBetweenDiffuseAndSpecular(s.Albedo, s.Specular, o); half4 c = BRDF1_Unity_PBS(d, s.Specular, o, s.Smoothness, s.Normal, viewDir, gi.light, gi.indirect); c.a = s.Alpha; return c; }
float UnityGet2DClipping(float2 p, float4 r) { float2 k = step(r.xy, p) * step(p, r.zw); return k.x * k.y; }
fixed4 UnityGetUIDiffuseColor(float2 p, sampler2D m, sampler2D a, fixed4 add) { return fixed4(tex2D(m, p).rgb + add.rgb, tex2D(a, p).r); }
half4 UnityFlipSprite(float3 p, half4 f) { return half4(p.xy * f.xy, p.z, 1); }
// the names of the universal pipeline
#define UNIVERSAL_LIGHTING_INCLUDED 1
#define REQUIRES_WORLD_SPACE_POS_INTERPOLATOR 1
struct VertexPositionInputs { float3 positionWS; float3 positionVS; float4 positionCS; float4 positionNDC; }; struct VertexNormalInputs { float3 tangentWS; float3 bitangentWS; float3 normalWS; };
struct Light { half3 direction; half3 color; float distanceAttenuation; half shadowAttenuation; uint layerMask; };
struct InputData { float3 positionWS; float4 positionCS; float3 normalWS; half3 viewDirectionWS; float4 shadowCoord; half fogCoord; half3 vertexLighting; half3 bakedGI; float2 normalizedScreenSpaceUV; half4 shadowMask; half3x3 tangentToWorld; };
struct SurfaceData { half3 albedo; half3 specular; half metallic; half smoothness; half3 normalTS; half3 emission; half occlusion; half alpha; half clearCoatMask; half clearCoatSmoothness; };
float4x4 GetObjectToWorldMatrix() { return unity_ObjectToWorld; } float4x4 GetWorldToObjectMatrix() { return unity_WorldToObject; } float4x4 GetWorldToHClipMatrix() { return unity_MatrixVP; } float4x4 GetWorldToViewMatrix() { return unity_MatrixV; }
float3 TransformObjectToWorld(float3 p) { return mul(unity_ObjectToWorld, float4(p, 1.0)).xyz; } float3 TransformWorldToObject(float3 p) { return mul(unity_WorldToObject, float4(p, 1.0)).xyz; }
float3 TransformWorldToView(float3 p) { return mul(unity_MatrixV, float4(p, 1.0)).xyz; } float4 TransformObjectToHClip(float3 p) { return UnityObjectToClipPos(p); } float4 TransformWorldToHClip(float3 p) { return UnityWorldToClipPos(p); } float4 TransformWViewToHClip(float3 p) { return UnityViewToClipPos(p); }
float3 TransformObjectToWorldDir(float3 d) { return UnityObjectToWorldDir(d); } float3 TransformObjectToWorldDir(float3 d, bool n) { float3 r = mul((float3x3)unity_ObjectToWorld, d); return n ? normalize(r) : r; } float3 TransformWorldToObjectDir(float3 d) { return UnityWorldToObjectDir(d); } float3 TransformWorldToObjectDir(float3 d, bool n) { float3 r = mul((float3x3)unity_WorldToObject, d); return n ? normalize(r) : r; } half3 UIGammaToLinear(half3 v) { half3 lo = 0.0849710 * v - 0.000163029, hi = v * (v * (v * 0.265885 + 0.736584) - 0.00980184) + 0.00319697; return lerp(hi, lo, step(v, 0.0725490)); } float3 TransformWorldToViewDir(float3 d) { return mul((float3x3)unity_MatrixV, d); }
float3 TransformObjectToWorldNormal(float3 n) { return UnityObjectToWorldNormal(n); } float3 TransformObjectToWorldNormal(float3 n, bool k) { return UnityObjectToWorldNormal(n); }
float3 TransformTangentToWorld(float3 d, float3x3 m) { return mul(d, m); } float3 TransformWorldToTangent(float3 d, float3x3 m) { return mul(m, d); } float3x3 CreateTangentToWorld(float3 n, float3 t, float s) { return float3x3(t, cross(n, t) * s, n); } float GetOddNegativeScale() { return 1; }
VertexPositionInputs GetVertexPositionInputs(float3 p) { VertexPositionInputs o; o.positionWS = TransformObjectToWorld(p); o.positionVS = TransformWorldToView(o.positionWS); o.positionCS = TransformWorldToHClip(o.positionWS); o.positionNDC = ComputeScreenPos(o.positionCS); return o; }
VertexNormalInputs GetVertexNormalInputs(float3 n) { VertexNormalInputs o; o.tangentWS = float3(1, 0, 0); o.bitangentWS = float3(0, 1, 0); o.normalWS = UnityObjectToWorldNormal(n); return o; }
VertexNormalInputs GetVertexNormalInputs(float3 n, float4 t) { VertexNormalInputs o; o.normalWS = UnityObjectToWorldNormal(n); o.tangentWS = UnityObjectToWorldDir(t.xyz); o.bitangentWS = cross(o.normalWS, o.tangentWS) * t.w; return o; }
float3 GetCameraPositionWS() { return _WorldSpaceCameraPos; } float3 GetWorldSpaceViewDir(float3 p) { return _WorldSpaceCameraPos - p; } float3 GetWorldSpaceNormalizeViewDir(float3 p) { return normalize(_WorldSpaceCameraPos - p); } float3 GetObjectSpaceNormalizeViewDir(float3 p) { return normalize(TransformWorldToObject(_WorldSpaceCameraPos) - p); } half3 NormalizeNormalPerPixel(half3 n) { return normalize(n); } float3 NormalizeNormalPerVertex(float3 n) { return n; }
float2 GetNormalizedScreenSpaceUV(float4 p) { return p.xy / _ScreenParams.xy; } float2 GetNormalizedScreenSpaceUV(float2 p) { return p / _ScreenParams.xy; }
float4 TransformWorldToShadowCoord(float3 p) { return float4(p, 1); } float4 GetShadowCoord(VertexPositionInputs v) { return float4(v.positionWS, 1); }
Light GetMainLight() { Light l; l.direction = _MainLightPosition.xyz; l.color = _MainLightColor.rgb; l.distanceAttenuation = 1; l.shadowAttenuation = 1; l.layerMask = 1; return l; }
Light GetMainLight(float4 c) { Light l = GetMainLight(); l.shadowAttenuation = s3ShadowAt(c.xyz); return l; } Light GetMainLight(float4 c, float3 p, half4 m) { return GetMainLight(c); }
int GetAdditionalLightsCount() { return s3LightCount(); } Light GetAdditionalLight(uint i, float3 p) { Light l; float3 d; float3 c; float a; s3Light((int)i, p, d, c, a); l.direction = d; l.color = c; l.distanceAttenuation = a; l.shadowAttenuation = 1; l.layerMask = 1; return l; } Light GetAdditionalLight(uint i, float3 p, half4 m) { return GetAdditionalLight(i, p); }
half MainLightRealtimeShadow(float4 c) { return s3ShadowAt(c.xyz); } /* the shadow above already grows weaker with the distance */ half GetMainLightShadowFade(float3 p) { return 0; } half GetAdditionalLightShadowFade(float3 p) { return 0; } half MainLightShadow(float4 c, float3 p, half4 m, half4 o) { return s3ShadowAt(c.xyz); } half AdditionalLightRealtimeShadow(int i, float3 p) { return 1; }
#define LIGHT_LOOP_BEGIN(n) for (uint lightIndex = 0u; lightIndex < (uint)(n); lightIndex++) {
#define LIGHT_LOOP_END }
half3 SampleSH(half3 n) { return s3Ambient(n); } half3 SampleSHVertex(half3 n) { return s3Ambient(n); } half3 SampleSHPixel(half3 s, half3 n) { return s3Ambient(n); } half3 GlossyEnvironmentReflection(half3 r, half rough, half occ) { return s3Mirror(r, rough * 5) * occ; }
#define DECLARE_LIGHTMAP_OR_SH(l, s, i) half3 s : TEXCOORD##i
#define OUTPUT_LIGHTMAP_UV(a, b, c)
#define OUTPUT_SH(n, o) o = s3Ambient(n)
#define SAMPLE_GI(l, s, n) s3Ambient(n)
#define SAMPLE_SHADOWMASK(uv) half4(1, 1, 1, 1)
half3 LightingLambert(half3 c, half3 d, half3 n) { return c * saturate(dot(n, d)); } half3 LightingSpecular(half3 c, half3 d, half3 n, half3 v, half4 s, half k) { return c * s.rgb * pow(saturate(dot(n, normalize(d + v))), k); } half3 VertexLighting(float3 p, half3 n) { return 0; }
real ComputeFogFactor(float z) { return z; } half InitializeInputDataFog(float4 p, half f) { return f; } half3 MixFog(half3 c, half f) { return s3Fog(c, f); } half3 MixFogColor(half3 c, half3 g, half f) { return lerp(g, c, s3FogPart(f)); }
half4 UniversalFragmentPBR(InputData i, SurfaceData s) { return half4(s3Pbr(s.albedo, s.metallic, s.specular, s.smoothness, s.occlusion, s.emission, i.normalWS, i.positionWS), s.alpha); }
half4 UniversalFragmentPBR(InputData i, half3 albedo, half metallic, half3 specular, half smoothness, half occlusion, half3 emission, half alpha) { return half4(s3Pbr(albedo, metallic, specular, smoothness, occlusion, emission, i.normalWS, i.positionWS), alpha); }
half4 UniversalFragmentBlinnPhong(InputData i, half3 diffuse, half4 gloss, half smoothness, half3 emission, half alpha, half3 normalTS) { Light m = GetMainLight(i.shadowCoord); half3 k = m.color * m.shadowAttenuation; half3 d = s3Ambient(i.normalWS) + LightingLambert(k, m.direction, i.normalWS); half3 sp = LightingSpecular(k, m.direction, i.normalWS, i.viewDirectionWS, gloss, smoothness); for (int q = 0; q < s3LightCount(); q++) { Light l = GetAdditionalLight((uint)q, i.positionWS); half3 a = l.color * l.distanceAttenuation; d += LightingLambert(a, l.direction, i.normalWS); sp += LightingSpecular(a, l.direction, i.normalWS, i.viewDirectionWS, gloss, smoothness); } return half4(d * diffuse + emission + sp, alpha); }
half4 UniversalFragmentBlinnPhong(InputData i, SurfaceData s) { return UniversalFragmentBlinnPhong(i, s.albedo, half4(s.specular, 1), exp2(10 * s.smoothness + 1), s.emission, s.alpha, s.normalTS); }
float2 TransformStereoScreenSpaceTex(float2 uv, float w) { return uv; }
#define AlphaDiscard(a, c) clip((a) - (c))
half Pow4(half x) { return x * x * x * x; } float Sq(float x) { return x * x; } float3 SafeNormalize(float3 v) { return v * rsqrt(max(0.001, dot(v, v))); } float InterleavedGradientNoise(float2 p, int f) { return frac(52.9829189 * frac(dot(p, float2(0.06711056, 0.00583715)))); }
float3 HsvToRgb(float3 c) { float3 p = abs(frac(c.xxx + float3(1.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0); return c.z * lerp(1.0, saturate(p - 1.0), c.y); }
float3 RgbToHsv(float3 c) { float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0); float4 p = lerp(float4(c.bg, K.wz), float4(c.gb, K.xy), step(c.b, c.g)); float4 q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r)); float d = q.x - min(q.w, q.y); return float3(abs(q.z + (q.w - q.y) / (6.0 * d + 1e-4)), d / (q.x + 1e-4), q.x); }
