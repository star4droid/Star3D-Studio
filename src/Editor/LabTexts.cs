namespace Star3D.Editor;
/// What new shader files in the language of Unity begin with.
static class LabTexts {
    public const string Surface = """
        Shader "Custom/NewSurfaceShader"
        {
            Properties
            {
                _Color ("Color", Color) = (1, 1, 1, 1)
                _MainTex ("Picture", 2D) = "white" {}
                _Glossiness ("Smoothness", Range(0, 1)) = 0.5
                _Metallic ("Metallic", Range(0, 1)) = 0
            }
            SubShader
            {
                Tags { "RenderType" = "Opaque" }

                CGPROGRAM
                #pragma surface surf Standard fullforwardshadows

                sampler2D _MainTex;
                fixed4 _Color;
                half _Glossiness, _Metallic;

                struct Input
                {
                    float2 uv_MainTex;
                };

                void surf(Input IN, inout SurfaceOutputStandard o)
                {
                    fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
                    o.Albedo = c.rgb;
                    o.Metallic = _Metallic;
                    o.Smoothness = _Glossiness;
                    o.Alpha = c.a;
                }
                ENDCG
            }
            Fallback "Diffuse"
        }
        """;
    public const string Unlit = """
        Shader "Unlit/NewUnlitShader"
        {
            Properties
            {
                _MainTex ("Picture", 2D) = "white" {}
            }
            SubShader
            {
                Tags { "RenderType" = "Opaque" }

                Pass
                {
                    CGPROGRAM
                    #pragma vertex vert
                    #pragma fragment frag
                    #include "UnityCG.cginc"

                    struct appdata
                    {
                        float4 vertex : POSITION;
                        float2 uv : TEXCOORD0;
                    };

                    struct v2f
                    {
                        float4 vertex : SV_POSITION;
                        float2 uv : TEXCOORD0;
                        UNITY_FOG_COORDS(1)
                    };

                    sampler2D _MainTex;
                    float4 _MainTex_ST;

                    v2f vert(appdata v)
                    {
                        v2f o;
                        o.vertex = UnityObjectToClipPos(v.vertex);
                        o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                        UNITY_TRANSFER_FOG(o, o.vertex);
                        return o;
                    }

                    fixed4 frag(v2f i) : SV_Target
                    {
                        fixed4 col = tex2D(_MainTex, i.uv);
                        UNITY_APPLY_FOG(i.fogCoord, col);
                        return col;
                    }
                    ENDCG
                }
            }
        }
        """;
    public const string Image = """
        Shader "Hidden/NewImageEffectShader"
        {
            Properties
            {
                _MainTex ("Picture", 2D) = "white" {}
            }
            SubShader
            {
                // For Graphics.Blit in OnRenderImage
                Cull Off ZWrite Off ZTest Always

                Pass
                {
                    CGPROGRAM
                    #pragma vertex vert_img
                    #pragma fragment frag
                    #include "UnityCG.cginc"

                    sampler2D _MainTex;

                    fixed4 frag(v2f_img i) : SV_Target
                    {
                        fixed4 col = tex2D(_MainTex, i.uv);
                        col.rgb = 1 - col.rgb;
                        return col;
                    }
                    ENDCG
                }
            }
        }
        """;
    public const string Universal = """
        Shader "Custom/NewUniversalShader"
        {
            Properties
            {
                [MainTexture] _BaseMap ("Base map", 2D) = "white" {}
                [MainColor] _BaseColor ("Base color", Color) = (1, 1, 1, 1)
                _Smoothness ("Smoothness", Range(0, 1)) = 0.5
                _Metallic ("Metallic", Range(0, 1)) = 0
            }
            SubShader
            {
                Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

                Pass
                {
                    Tags { "LightMode" = "UniversalForward" }

                    HLSLPROGRAM
                    #pragma vertex Vert
                    #pragma fragment Frag
                    #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
                    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
                    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

                    TEXTURE2D(_BaseMap);
                    SAMPLER(sampler_BaseMap);

                    CBUFFER_START(UnityPerMaterial)
                        float4 _BaseMap_ST;
                        half4 _BaseColor;
                        half _Smoothness;
                        half _Metallic;
                    CBUFFER_END

                    struct Attributes
                    {
                        float4 positionOS : POSITION;
                        float3 normalOS : NORMAL;
                        float2 uv : TEXCOORD0;
                    };

                    struct Varyings
                    {
                        float4 positionCS : SV_POSITION;
                        float2 uv : TEXCOORD0;
                        float3 positionWS : TEXCOORD1;
                        float3 normalWS : TEXCOORD2;
                    };

                    Varyings Vert(Attributes v)
                    {
                        Varyings o;
                        o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                        o.positionCS = TransformWorldToHClip(o.positionWS);
                        o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                        o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                        return o;
                    }

                    half4 Frag(Varyings i) : SV_Target
                    {
                        half4 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;

                        InputData input = (InputData)0;
                        input.positionWS = i.positionWS;
                        input.normalWS = normalize(i.normalWS);
                        input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                        input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);

                        SurfaceData surface = (SurfaceData)0;
                        surface.albedo = base.rgb;
                        surface.alpha = base.a;
                        surface.metallic = _Metallic;
                        surface.smoothness = _Smoothness;
                        surface.occlusion = 1;
                        return UniversalFragmentPBR(input, surface);
                    }
                    ENDHLSL
                }
            }
            Fallback "Universal Render Pipeline/Lit"
        }
        """;
}
