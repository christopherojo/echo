// The layers and the ink of the story pages. Paint covers what is behind it, light adds to it; a panel can be wiped open by a
// brush whose edge is torn. Per corner in TEXCOORD1: along the brush's way, across it, how far it is (1 = open), and light or not.
Shader "Echo/UI/Story"
{
    Properties
    {
        [PerRendererData] _MainTex ("Picture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;

            struct Corner
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 ink : TEXCOORD1;
            };

            struct Point
            {
                float4 vertex : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 ink : TEXCOORD1;
            };

            Point vert(Corner v)
            {
                Point o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.uv = v.uv;
                o.ink = v.ink;
                return o;
            }

            float hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y);
            }

            float4 frag(Point i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv) * i.color;
                if (i.ink.z < 0.9995)
                {
                    // Long bristles along the way, broad ones across it.
                    float torn = noise(float2(i.ink.x * 2.5, i.ink.y * 14)) * 0.16 + noise(float2(i.ink.x * 5, i.ink.y * 2.2)) * 0.12;
                    float edge = i.ink.x + torn;
                    c.a *= smoothstep(0, 0.035, i.ink.z * 1.32 - edge);
                }

                // Light was painted to be added as the eye sees it; adding it linearly makes its middle tones too dark.
                float3 light = pow(saturate(c.rgb), 0.8) * c.a;
                float3 paint = c.rgb * c.a;
                return float4(lerp(paint, light, i.ink.w), c.a * (1 - i.ink.w));
            }
            ENDCG
        }
    }
}
