Shader "T/Depth" { Properties { _Color ("Color", Color) = (1,.2,.6,.4) _Fade ("Fade", Float) = .5 } SubShader { Tags { "Queue"="Transparent" } ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture); float _Fade; float4 _Color; struct v2f { float4 pos : SV_POSITION; float4 sp : TEXCOORD0; };
 v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex.xyz - float3(0, .3, 0)); o.sp = ComputeScreenPos(o.pos); o.sp.z = -UnityObjectToViewPos(v.vertex.xyz - float3(0, .3, 0)).z; return o; }
 half4 frag(v2f i) : SV_Target { float z = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.sp))); float f = 1 - saturate((z - i.sp.z) / _Fade); return lerp(_Color, float4(1, 1, 1, 1), f); }
 ENDCG } } }