Shader "T/Wave" { Properties { _Color ("Color", Color) = (.2,.5,.9,.7) _Amp ("Height", Float) = .12 }
 SubShader { Tags { "Queue"="Transparent" }
 CGPROGRAM
 #pragma surface surf Standard alpha:fade vertex:vert
 struct Input { float3 worldPos; float3 viewDir; float h; };
 fixed4 _Color; float _Amp;
 void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); float h = sin(v.vertex.x * 12 + _Time.y * 2); v.vertex.xyz += v.normal * h * _Amp; o.h = h; }
 void surf(Input IN, inout SurfaceOutputStandard o) { o.Albedo = lerp(_Color.rgb, 1, saturate(IN.h)); o.Smoothness = .9; o.Alpha = _Color.a; }
 ENDCG } }