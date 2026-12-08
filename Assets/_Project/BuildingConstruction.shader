Shader "Custom/BuildingConstruction"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _CutoffY ("Build Height World Y", Float) = 0.0
        _ScanlineWidth ("Scanline Width", Float) = 0.18
        _ScanlineColor ("Scanline Color", Color) = (0.1, 0.9, 1.0, 1.0)
        _HoloColor ("Hologram Color", Color) = (0.05, 0.65, 1.0, 0.28)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        LOD 100

        Pass
        {
            Name "ForwardUnlit"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float2 uv          : TEXCOORD2;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _CutoffY;
                float _ScanlineWidth;
                float4 _ScanlineColor;
                float4 _HoloColor;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.positionWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 lightDir = normalize(float3(0.4, 0.85, -0.35));
                float ndotl = saturate(dot(normalize(IN.normalWS), lightDir)) * 0.55 + 0.45;

                half4 texColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                half3 solidRGB = texColor.rgb * ndotl;

                float dist = IN.positionWS.y - _CutoffY;

                // 1. Ph?n ?ã xây xong (d??i m?c _CutoffY): Hi?n th? màu g?c ??c
                if (dist < 0.0)
                {
                    return half4(solidRGB, 1.0);
                }

                // 2. V?t laser quét ngang ngay ranh gi?i ?ang v?t ch?t hóa
                if (dist < _ScanlineWidth)
                {
                    float t = 1.0 - (dist / max(0.001, _ScanlineWidth));
                    half3 edgeGlow = lerp(_HoloColor.rgb, _ScanlineColor.rgb * 2.2, t);
                    return half4(edgeGlow, lerp(_HoloColor.a, 0.95, t));
                }

                // 3. Ph?n ch?a xây (trên m?c _CutoffY): Hologram xanh bán trong su?t + vi?n Fresnel
                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float fresnel = pow(1.0 - saturate(dot(normalize(IN.normalWS), viewDir)), 2.0);
                half3 holoRGB = _HoloColor.rgb + _ScanlineColor.rgb * fresnel * 0.85;
                half holoAlpha = saturate(_HoloColor.a + fresnel * 0.35);

                return half4(holoRGB, holoAlpha);
            }
            ENDHLSL
        }
    }
}