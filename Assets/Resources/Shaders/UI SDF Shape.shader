Shader "Grid3D/UI SDF Shape"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "UISdfShape"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float4 texcoord : TEXCOORD0;
                float4 texcoord1 : TEXCOORD1;
                float4 texcoord2 : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float4 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
                fixed4 borderColor : TEXCOORD2;
                float4 worldPosition : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _Color;
            float4 _ClipRect;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.uv0 = v.texcoord;
                o.uv1 = v.texcoord1;
                o.borderColor = v.texcoord2;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv0.xy;
                float2 halfSize = max(i.uv0.zw, float2(0.001, 0.001));
                float radius = clamp(i.uv1.x, 0.0, min(halfSize.x, halfSize.y));
                float borderWidth = max(0.0, i.uv1.y);
                float shapeMode = i.uv1.z;
                float baseFillAlpha = i.uv1.w;

                float dist;
                if (shapeMode > 2.5)
                {
                    float s = min(halfSize.x, halfSize.y) * 2.0;
                    float2 q = float2(abs(p.x), p.y) / s;
                    float2 c = float2(0.2265625, 0.2265625);
                    float r = 0.2734375;
                    float2 tip = float2(0.0, -0.5);
                    float2 pt = float2(0.440928, 0.056811);
                    float2 cleft = float2(0.0, 0.379655);
                    float2 n = float2(0.7839642, -0.6208060);
                    float2 dir = float2(0.6208060, 0.7839642);
                    float dCircle = length(q - c) - r;
                    float dLine = dot(q - tip, n);
                    float2 seg = pt - tip;
                    float h = clamp(dot(q - tip, seg) / dot(seg, seg), 0.0, 1.0);
                    float dSeg = length(q - tip - seg * h);
                    float dInner = -min(length(q - cleft), dSeg);
                    if (dot(q - c, dir) <= 0.0 && q.y < cleft.y)
                    {
                        dist = dLine < 0.0 ? dInner : dSeg;
                    }
                    else if (dCircle > 0.0)
                    {
                        dist = dCircle;
                    }
                    else if (q.x < c.x && (q.y - c.y) * 0.2265625 < (c.x - q.x) * 0.153093)
                    {
                        dist = dInner;
                    }
                    else
                    {
                        dist = max(dCircle, -dSeg);
                    }
                    dist *= s;
                }
                else if (shapeMode > 0.5 && shapeMode < 1.5)
                {
                    float2 invHalf = 1.0 / halfSize;
                    dist = (abs(p.x) * invHalf.x + abs(p.y) * invHalf.y - 1.0) / length(invHalf);
                }
                else
                {
                    float2 q = abs(p) - (halfSize - radius);
                    dist = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
                }

                float aa = max(fwidth(dist), 0.0001);
                float outerAlpha = saturate(0.5 - dist / aa);
                float innerAlpha = borderWidth > 0.001 ? saturate(0.5 - (dist + borderWidth) / aa) : 1.0;

                fixed4 col;
                if (shapeMode > 1.5 && shapeMode < 2.5)
                {
                    col = i.color;
                    col.a *= outerAlpha * (1.0 - innerAlpha);
                }
                else
                {
                    float groupAlpha = baseFillAlpha > 0.0001 ? saturate(i.color.a / baseFillAlpha) : i.color.a;
                    fixed4 fillCol = i.color;
                    fixed4 borderCol = i.borderColor;
                    borderCol.a *= groupAlpha;

                    col = lerp(borderCol, fillCol, innerAlpha);
                    col.a *= outerAlpha;
                }

                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(col.a - 0.001);
                #endif

                return col;
            }
            ENDCG
        }
    }
}
