Shader "Custom/GridReveal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _LineColor ("Line Color", Color) = (1, 1, 1, 0.6)
        _FillColor ("Fill Color", Color) = (1, 1, 1, 0.08)
        _LineWidth ("Line Width (px)", Float) = 1.5
        _CellSize ("Cell Size", Float) = 1
        _GridOrigin ("Grid Origin", Vector) = (0, 0, 0, 0)
        _Center ("Center", Vector) = (0, 0, 0, 0)
        _Radius ("Radius", Float) = 3
        _Falloff ("Falloff", Range(0.2, 4)) = 1.5
        _FadeStart ("Fade Start", Float) = 1000000000
        _FadeDuration ("Fade Duration", Float) = 0.35
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _LineColor;
                half4 _FillColor;
                float _LineWidth;
                float _CellSize;
                float4 _GridOrigin;
                float4 _Center;
                float _Radius;
                float _Falloff;
                float _FadeStart;
                float _FadeDuration;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 positionWS : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS.xy;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 g = (input.positionWS - _GridOrigin.xy) / _CellSize;
                float2 w = max(fwidth(g), 1e-5);
                float2 d = abs(frac(g + 0.5) - 0.5) / w;
                float lineMask = saturate(_LineWidth * 0.5 + 0.5 - min(d.x, d.y));

                float dist = distance(input.positionWS, _Center.xy);
                float reveal = pow(saturate(1.0 - dist / _Radius), _Falloff);

                float progress = saturate((_Time.y - _FadeStart) / max(_FadeDuration, 1e-4));
                float dissolve = saturate(dist / _Radius + 1.0 - progress * 2.0);

                half4 color = lerp(_FillColor, _LineColor, lineMask);
                color.a *= reveal * dissolve;
                return color;
            }
            ENDHLSL
        }
    }
}
