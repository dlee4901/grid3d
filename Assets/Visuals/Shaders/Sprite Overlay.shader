Shader "Grid3D/Sprite Overlay"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite Texture", 2D) = "white" {}
        _Color("Tint", Color) = (1, 1, 1, 1)
        _OutlineColor("Outline Color", Color) = (0, 0, 0, 1)
        _OutlineWidth("Outline Width", Range(0, 16)) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Overlay"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "SpriteOverlay"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _OutlineColor;
                float _OutlineWidth;
                float4 _MainTex_TexelSize;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color * _Color;
                return output;
            }

            half SampleAlpha(float2 uv)
            {
                half inside = step(0.0, uv.x) * step(uv.x, 1.0) * step(0.0, uv.y) * step(uv.y, 1.0);
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a * inside;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 fill = tex * input.color;
                if (_OutlineWidth <= 0.001) return fill;
                float2 stepUV = _MainTex_TexelSize.xy * _OutlineWidth;
                float2 diag = stepUV * 0.70710678;
                half maxAlpha = tex.a;
                maxAlpha = max(maxAlpha, SampleAlpha(input.uv + float2(stepUV.x, 0.0)));
                maxAlpha = max(maxAlpha, SampleAlpha(input.uv + float2(-stepUV.x, 0.0)));
                maxAlpha = max(maxAlpha, SampleAlpha(input.uv + float2(0.0, stepUV.y)));
                maxAlpha = max(maxAlpha, SampleAlpha(input.uv + float2(0.0, -stepUV.y)));
                maxAlpha = max(maxAlpha, SampleAlpha(input.uv + float2(diag.x, diag.y)));
                maxAlpha = max(maxAlpha, SampleAlpha(input.uv + float2(-diag.x, diag.y)));
                maxAlpha = max(maxAlpha, SampleAlpha(input.uv + float2(diag.x, -diag.y)));
                maxAlpha = max(maxAlpha, SampleAlpha(input.uv + float2(-diag.x, -diag.y)));
                half outlineAlpha = saturate(maxAlpha - tex.a) * _OutlineColor.a * input.color.a;
                half3 rgb = lerp(_OutlineColor.rgb, fill.rgb, tex.a);
                half alpha = saturate(fill.a + outlineAlpha);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
