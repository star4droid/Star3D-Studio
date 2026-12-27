Shader "T/Rim" { Properties { _RimColor ("Rim", Color) = (0.2,0.6,1,0) _RimPower ("Power", Range(0.5,8)) = 2 }
 SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" } Blend SrcAlpha One ZWrite Off
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct v2f { float4 pos : SV_POSITION; half3 rim : COLOR; };
 fixed4 _RimColor; float _RimPower;
 v2f vert(appdata_full v) { v2f o = (v2f)0; o.pos = mul(UNITY_MATRIX_MVP, v.vertex); float3 view = normalize(ObjSpaceViewDir(v.vertex)); float r = 1 - saturate(dot(view, v.normal)); o.rim = pow(r, _RimPower) * _RimColor.rgb * 3; return o; }
 fixed4 frag(v2f i) : SV_Target { return fixed4(i.rim, 1); }
 ENDCG } } }