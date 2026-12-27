Shader "T/Toon" { Properties { _Color ("Color", Color) = (.3,.8,.4,1) _Outline ("Outline", Range(0,.2)) = .06 _OutlineColor ("Outline color", Color) = (0,0,0,1) [Toggle(BANDS)] _Bands ("Bands", Float) = 0 }
 SubShader { Tags { "RenderType"="Opaque" }
 Pass { Name "OUTLINE" Cull Front CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Outline; float4 _OutlineColor;
 float4 vert(float4 p : POSITION, float3 n : NORMAL) : SV_POSITION { return UnityObjectToClipPos(p + float4(n * _Outline, 0)); }
 float4 frag() : COLOR { return _OutlineColor; }
 ENDCG }
 Pass { Tags { "LightMode"="ForwardBase" } CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fwdbase
 #pragma shader_feature BANDS
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 #include "AutoLight.cginc"
 struct v2f { float4 pos : SV_POSITION; float3 n : NORMAL; float3 w : TEXCOORD0; SHADOW_COORDS(1) };
 fixed4 _Color;
 v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.n = UnityObjectToWorldNormal(v.normal); o.w = mul(unity_ObjectToWorld, v.vertex); TRANSFER_SHADOW(o) return o; }
 fixed4 frag(v2f i) : SV_Target { float d = dot(normalize(i.n), _WorldSpaceLightPos0.xyz) * SHADOW_ATTENUATION(i); 
 #if defined(BANDS)
   d = floor(d * 4) / 4;
 #else
   d = d > 0 ? 1 : .35;
 #endif
   return fixed4(_Color.rgb * d * _LightColor0.rgb, 1); }
 ENDCG } }  Fallback "VertexLit" }