Shader "T/Urp" { Properties { _BaseMap ("Base", 2D) = "white" {} _BaseColor ("Color", Color) = (1,1,1,1) _Smoothness ("Smooth", Range(0,1)) = .6 }
 SubShader { Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseMap_ST; half4 _BaseColor; half _Smoothness;
 CBUFFER_END
 ENDHLSL
 Pass { Name "ForwardLit" Tags { "LightMode"="UniversalForward" } HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
 struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; };
 Varyings Vert(Attributes IN) { Varyings OUT; VertexPositionInputs p = GetVertexPositionInputs(IN.positionOS.xyz); OUT.positionCS = p.positionCS; OUT.positionWS = p.positionWS; OUT.normalWS = GetVertexNormalInputs(IN.normalOS).normalWS; OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap); return OUT; }
 half4 Frag(Varyings IN) : SV_Target { half4 b = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor; InputData i = (InputData)0; i.positionWS = IN.positionWS; i.normalWS = normalize(IN.normalWS); i.viewDirectionWS = GetWorldSpaceNormalizeViewDir(IN.positionWS); i.shadowCoord = TransformWorldToShadowCoord(IN.positionWS); return UniversalFragmentPBR(i, b.rgb, 0, 0, _Smoothness, 1, 0, b.a); }
 ENDHLSL }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster" } }