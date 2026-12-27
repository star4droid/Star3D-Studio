Shader "T/Lamps" { Properties { _Color ("Color", Color) = (1,1,1,1) } SubShader {
 CGINCLUDE
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 #include "AutoLight.cginc"
 fixed4 _Color; struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; };
 v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.n = UnityObjectToWorldNormal(v.normal); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
 float3 lit(v2f i) { float3 l = normalize(UnityWorldSpaceLightDir(i.w)); float3 h = normalize(l + normalize(UnityWorldSpaceViewDir(i.w))); UNITY_LIGHT_ATTENUATION(atten, i, i.w); return (_Color.rgb * max(0, dot(normalize(i.n), l)) + pow(max(0, dot(normalize(i.n), h)), 40)) * _LightColor0.rgb * atten; }
 ENDCG
 Pass { Tags { "LightMode"="ForwardBase" } CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 float4 frag(v2f i) : SV_Target { return float4(lit(i) + ShadeSH9(half4(normalize(i.n), 1)) * _Color.rgb, 1); }
 ENDCG }
 Pass { Tags { "LightMode"="ForwardAdd" } Blend One One ZWrite Off CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fwdadd
 float4 frag(v2f i) : SV_Target { return float4(lit(i), 1); }
 ENDCG } } }