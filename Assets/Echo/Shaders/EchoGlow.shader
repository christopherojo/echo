// Unlit echo light (D27): eye glow, cracks in the sword, drifting fragments. _BaseColor is the echo colour, which
// PlayerController sets per player through a property block, so each player's echoes glow in their own colour.
// Translucent glows (alpha < 1) use alpha blending without depth writes.
Shader "Echo/Glow"
{
    Properties
    {
        _BaseColor ("Echo Colour", Color) = (0.89, 0.53, 0.07, 1)
        _Strength ("Strength", Range(0, 4)) = 2
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Shade ("Shade (below 1: a dark edge in the same colour)", Range(0, 1)) = 1
        // The light inside a boss and the ring along its shield (EchoOpenings.hlsl); BossHitZones sets them by property block. All 0: neither.
        [HideInInspector] _OpenA ("OpenA", Vector) = (0, 0, 0, 0)
        [HideInInspector] _OpenB ("OpenB", Vector) = (0, 0, 0, 0)
        [HideInInspector] _OpenTurnA ("OpenTurnA", Vector) = (0, 0, 0, 0)
        [HideInInspector] _OpenTurnB ("OpenTurnB", Vector) = (0, 0, 0, 0)
        [HideInInspector] _OpenShare ("OpenShare", Vector) = (0, 0, 0, 0)
        [HideInInspector] _OpenLight ("OpenLight", Vector) = (0, 0, 0, 0)
        [HideInInspector] _OpenCracks ("OpenCracks", Vector) = (0, 0, 0, 0)
        [HideInInspector] _RingA ("RingA", Vector) = (0, 0, 0, 0)
        [HideInInspector] _RingB ("RingB", Vector) = (0, 0, 0, 0)
        [HideInInspector] _RingShare ("RingShare", Vector) = (0, 0, 0, 0)
        [HideInInspector] _RingLight ("RingLight", Vector) = (0, 0, 0, 0)
        _EchoFade ("Camera Occlusion Alpha", Range(0, 1)) = 1
        [HideInInspector] _SrcBlend ("Src Blend", Float) = 1
        [HideInInspector] _DstBlend ("Dst Blend", Float) = 0
        [HideInInspector] _ZWrite ("Z Write", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardGlow"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Strength;
                half _Alpha;
                half _Shade;
                float4 _OpenA, _OpenB, _OpenTurnA, _OpenTurnB, _RingA, _RingB;
                half4 _OpenShare, _OpenLight, _OpenCracks, _RingShare, _RingLight;
                half _EchoFade;
            CBUFFER_END
            #include "EchoOpenings.hlsl"

            void ClipEchoFade(float2 screenPos, half fade)
            {
                UNITY_BRANCH
                if (fade < 0.995h)
                {
                    static const half bayer[16] = {
                        0.0625h, 0.5625h, 0.1875h, 0.6875h,
                        0.8125h, 0.3125h, 0.9375h, 0.4375h,
                        0.2500h, 0.7500h, 0.1250h, 0.6250h,
                        1.0000h, 0.5000h, 0.8750h, 0.3750h
                    };
                    uint2 p = uint2(screenPos) & 3u;
                    clip(fade - bayer[(p.y << 2) | p.x]);
                }
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half fog : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                ClipEchoFade(input.positionCS.xy, _EchoFade);
                // Brighter than the palette, but kept short of white so the colour still reads without bloom.
                half3 color = _BaseColor.rgb * lerp(1.0h, _Strength, 0.25h) * _Shade;
                color = EchoCore(color, input.positionWS);
                return half4(MixFog(color, input.fog), _Alpha);
            }
            ENDHLSL
        }
    }
}
