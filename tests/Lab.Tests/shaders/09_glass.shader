Shader "T/Glass" { Properties { _Power ("Bend", Range(0,1)) = .3 } SubShader { Tags { "Queue"="Transparent" } GrabPass { "_Behind" }
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _Behind; float _Power; struct v2f { float4 pos : SV_POSITION; float4 grab : TEXCOORD0; float3 n : TEXCOORD1; };
 v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.grab = ComputeGrabScreenPos(o.pos); o.n = mul((float3x3)UNITY_MATRIX_IT_MV, v.normal); return o; }
 half4 frag(v2f i) : SV_Target { i.grab.xy += normalize(i.n).xy * _Power * i.grab.w * .3; half4 c = tex2Dproj(_Behind, UNITY_PROJ_COORD(i.grab)); return c * half4(.8, 1, .9, 1); }
 ENDCG } } }