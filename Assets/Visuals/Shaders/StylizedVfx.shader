Shader "Grid3D/StylizedVfx"
{
    Properties
    {
        [HDR] _CoreColor("Core Color", Color) = (2.2, 2.1, 1.8, 1)
        [HDR] _MidColor("Mid Color", Color) = (1.6, 0.75, 0.15, 1)
        [HDR] _EdgeColor("Edge Color", Color) = (0.9, 0.2, 0.05, 1)
        _MaskTex("Mask Texture", 2D) = "white" {}
        _UseMask("Use Mask", Range(0, 1)) = 0
        _ScrollSpeed("Scroll Speed", Vector) = (0, 1.2, 0, 0)
        _Alpha("Alpha", Range(0, 1)) = 0.92
        _FresnelPower("Fresnel Power", Range(0.5, 6)) = 2.0
        _DepthShade("3D Shade Strength", Range(0, 1)) = 0.55
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Dst Blend", Float) = 1
        [Enum(Off, 0, On, 1)] _ZWrite("ZWrite", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        Blend [_SrcBlend] [_DstBlend]
        ZWrite [_ZWrite]

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MaskTex);
            SAMPLER(sampler_MaskTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _CoreColor;
                float4 _MidColor;
                float4 _EdgeColor;
                float4 _MaskTex_ST;
                float4 _ScrollSpeed;
                float _UseMask;
                float _Alpha;
                float _FresnelPower;
                float _DepthShade;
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
                float3 normalWS : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceNormalizeViewDir(positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _MaskTex);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 n = normalize(input.normalWS);
                float3 v = normalize(input.viewDirWS);
                float ndotv = saturate(abs(dot(n, v)));
                float fresnel = pow(1.0 - ndotv, _FresnelPower);

                Light light = GetMainLight();
                float ndotl = dot(n, light.direction) * 0.5 + 0.5;
                float celLight = lerp(0.55, 1.0, smoothstep(0.28, 0.72, ndotl));
                float shade = lerp(1.0, celLight, _DepthShade);

                float2 scrolledUv = input.uv + _ScrollSpeed.xy * _Time.y;
                float4 maskSample = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, scrolledUv);
                float maskValue = lerp(1.0, saturate(maskSample.r * 0.7 + 0.35), _UseMask);

                float coreFactor = smoothstep(0.45, 0.92, ndotv * maskValue);
                float edgeFactor = smoothstep(0.18, 0.85, fresnel);

                float3 color = lerp(_MidColor.rgb, _CoreColor.rgb, coreFactor);
                color = lerp(color, _EdgeColor.rgb, edgeFactor * 0.65);
                color *= shade;

                float alpha = saturate(_Alpha * lerp(0.75, 1.0, ndotv) * maskValue);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
