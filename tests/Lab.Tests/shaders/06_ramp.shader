Shader "T/Ramp" { Properties { _MainTex ("Texture", 2D) = "white" {} _Tooniness ("Steps", Range(0.1,20)) = 4 }
 SubShader { Tags { "RenderType"="Opaque" } CGPROGRAM
 #pragma surface surf Toon
 sampler2D _MainTex; float _Tooniness; struct Input { float2 uv_MainTex; };
 half4 LightingToon(SurfaceOutput s, half3 lightDir, half atten) { half4 c; half NdotL = dot(s.Normal, lightDir); NdotL = floor(NdotL * _Tooniness) / _Tooniness; c.rgb = s.Albedo * _LightColor0.rgb * max(0, NdotL) * atten; c.a = s.Alpha; return c; }
 void surf(Input IN, inout SurfaceOutput o) { o.Albedo = tex2D(_MainTex, IN.uv_MainTex).rgb; }
 ENDCG } Fallback "Diffuse" }