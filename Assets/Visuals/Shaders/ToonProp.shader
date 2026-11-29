Shader "Grid3D/ToonProp"
{
    Properties
    {
        _ColorA("Band A", Color) = (0.3, 0.22, 0.12, 1)
        _ColorB("Band B", Color) = (0.55, 0.45, 0.28, 1)
        _ColorC("Band C", Color) = (0.92, 0.86, 0.7, 1)
        _ColorD("Band D", Color) = (0.92, 0.86, 0.7, 1)
        _BandA("Band B Start", Range(0, 1)) = 0.6
        _BandB("Band C Start", Range(0, 1)) = 0.8
        _BandC("Band D Start", Range(0, 2)) = 2
        _Lit("Lit", Range(0, 1)) = 1
        _ShadowStrength("Shadow Strength", Range(0, 1)) = 0.6
        _LightThreshold("Light Threshold", Range(-1, 1)) = 0.1
        _Speed("Speed", Float) = 1.2
        _Sway("Sway", Range(0, 1)) = 0.03
        _Flicker("Flicker", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "DisableBatching" = "True" }
        Cull Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ColorA, _ColorB, _ColorC, _ColorD;
                float _BandA, _BandB, _BandC, _Lit, _ShadowStrength, _LightThreshold, _Speed, _Sway, _Flicker;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float band : TEXCOORD1; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 origin = TransformObjectToWorld(float3(0, 0, 0));
                float phase = frac(dot(origin, float3(12.9898, 78.233, 37.719))) * 17.0;
                float time = _Time.y * _Speed + phase;
                float3 position = input.positionOS.xyz;
                float wave = sin(time + dot(position.xz, float2(13.0, 17.0)));
                position.xz += wave * _Sway * position.y;
                position.y *= 1.0 + _Flicker * sin(time * 1.7 + dot(position.xz, float2(19.0, 7.0))) * input.uv.y;
                output.positionCS = TransformObjectToHClip(position);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.band = input.uv.y;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 color = _ColorA.rgb;
                color = lerp(color, _ColorB.rgb, step(_BandA, input.band));
                color = lerp(color, _ColorC.rgb, step(_BandB, input.band));
                color = lerp(color, _ColorD.rgb, step(_BandC, input.band));
                Light light = GetMainLight();
                float lit = step(_LightThreshold, dot(normalize(input.normalWS), light.direction));
                color *= lerp(1.0, lerp(_ShadowStrength, 1.0, lit), _Lit);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
