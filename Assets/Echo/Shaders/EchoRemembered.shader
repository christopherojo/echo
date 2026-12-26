// Somebody out of a memory: one colour each, but shaded as the guards beside them are, with what is painted on them, a lit and
// a dark side and a shadow on the ground. What tells them apart is the edge, which goes soft like mist, and a slow light
// that climbs through them. _Fade brings them in and out; the first pass writes depth only, so that no far side shows through.
Shader "Echo/Remembered"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.62, 0.23, 0.04, 1)
        _Bright ("Bright", Color) = (1, 0.72, 0.24, 1)
        _Rim ("Toward The Edge", Color) = (0.13, 0.05, 0.09, 1)
        _RimStrength ("How Much Of It", Range(0, 1)) = 0.6
        _Tone ("Painted Shade That Is Deep (x) And Bright (y)", Vector) = (0.03, 0.36, 0, 0)
        _Paint ("How Much Of The Painted Hue", Range(0, 1)) = 0.2
        _ShadowTint ("Dark Side", Range(0, 1)) = 0.56
        _Shimmer ("Shimmer", Range(0, 1)) = 0.3
        _Shadow ("Shadow On The Ground", Range(0, 1)) = 0.5
        _Alpha ("Alpha", Range(0, 1)) = 0.95
        _Fade ("Fade", Range(0, 1)) = 1
        _EchoFade ("Camera Occlusion Alpha", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Deep;
            half4 _Bright;
            half4 _Rim;
            float4 _Tone;
            half _RimStrength;
            half _Paint;
            half _ShadowTint;
            half _Shimmer;
            half _Shadow;
            half _Alpha;
            half _Fade;
            half _EchoFade;
        CBUFFER_END

        // The same screen door as in Echo/Toon.
        void ClipShare(float2 screenPos, half share)
        {
            static const half bayer[16] = {
                0.0625h, 0.5625h, 0.1875h, 0.6875h,
                0.8125h, 0.3125h, 0.9375h, 0.4375h,
                0.2500h, 0.7500h, 0.1250h, 0.6250h,
                1.0000h, 0.5000h, 0.8750h, 0.3750h
            };
            uint2 p = uint2(screenPos) & 3u;
            clip(share - bayer[(p.y << 2) | p.x]);
        }

        void ClipEchoFade(float2 screenPos, half fade)
        {
            UNITY_BRANCH
            if (fade < 0.995h)
            {
                ClipShare(screenPos, fade);
            }
        }
        ENDHLSL

        Pass
        {
            Name "RememberedDepth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                clip(_Fade - 0.02);
                ClipEchoFade(positionCS.xy, _EchoFade);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "RememberedLight"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                half fog : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                output.fog = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                clip(_Fade - 0.02);
                ClipEchoFade(input.positionCS.xy, _EchoFade);
                float3 normal = normalize(input.normalWS);
                half facing = saturate(dot(normal, normalize(GetWorldSpaceViewDir(input.positionWS))));

                // The painted shade in this memory's own colour; a little of the painted hue keeps leather apart from steel.
                half painted = dot(input.color.rgb, half3(0.3, 0.6, 0.1));
                half3 color = lerp(_Deep.rgb, _Bright.rgb, smoothstep(sqrt(_Tone.x), sqrt(_Tone.y), sqrt(painted)));
                half3 hue = clamp(input.color.rgb / max(painted, 0.02h), 0.4h, 1.8h);
                color *= lerp(half3(1, 1, 1), hue, _Paint);

                // Lit and dark side as in Echo/Toon, the step between them a little softer.
                half lit = dot(normal, GetMainLight().direction);
                color *= lerp(_ShadowTint * half3(0.94, 0.86, 1.12), half3(1, 1, 1), smoothstep(0.17h, 0.33h, lit));

                // Light that climbs slowly through them, never twice the same.
                float sway = sin(input.positionWS.x * 2.3 + _Time.y * 0.5) + sin(input.positionWS.z * 1.9 - _Time.y * 0.37);
                half climbing = pow(saturate(sin(input.positionWS.y * 4.2 + sway * 0.7 - _Time.y * 1.4) * 0.5 + 0.5), 5);
                color += _Bright.rgb * (climbing * _Shimmer);

                // First a line of the edge's colour, then the edge itself goes out into the air.
                half inked = smoothstep(0.52h, 0.2h, facing) * _RimStrength;
                color = lerp(color, _Rim.rgb, inked);
                half soft = lerp(0.2h, 1.0h, smoothstep(0.02h, 0.3h, facing));
                return half4(MixFog(color, input.fog), saturate(_Alpha * soft) * _Fade);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            float4 Vert(Attributes input) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return positionCS;
            }

            // Only a share of its points: the soft shadows make a lighter shadow of it.
            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                ClipShare(positionCS.xy, _Shadow * _Fade * _Alpha);
                return 0;
            }
            ENDHLSL
        }
    }
}
