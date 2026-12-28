// A remembered soldier (War Front): light in the shape of a person. Two tones from the painted vertex shade, a bright rim
// where the surface turns away, and _Fade to bring it in and out. The first pass writes depth only, so the far side of the
// body never shows through the near one. Unlit, and it casts no shadow.
Shader "Echo/Memory"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.85, 0.5, 0.12, 1)
        _Bright ("Bright", Color) = (1, 0.88, 0.55, 1)
        _Rim ("Rim", Color) = (1, 0.95, 0.75, 1)
        _RimStrength ("Rim Strength", Range(0, 4)) = 1.4
        _Alpha ("Alpha", Range(0, 1)) = 0.62
        _Fade ("Fade", Range(0, 1)) = 1
        _EchoFade ("Camera Occlusion Alpha", Range(0, 1)) = 1
        // Only some slices of it are there (EchoTorn.hlsl), set by property block. All 0: all of it.
        [HideInInspector] _Torn ("Torn", Vector) = (0, 0, 0, 0)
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
            half _RimStrength;
            half _Alpha;
            half _Fade;
            half _EchoFade;
            float4 _Torn;
        CBUFFER_END
        #include "EchoTorn.hlsl"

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
        ENDHLSL

        Pass
        {
            Name "MemoryDepth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                clip(_Fade - 0.02);
                ClipEchoFade(input.positionCS.xy, _EchoFade);
                ClipTorn(input.positionWS, _Torn);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "MemoryLight"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
                half shade : TEXCOORD2;
                half fog : TEXCOORD3;
                float3 positionWS : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewWS = GetWorldSpaceViewDir(position.positionWS);
                output.shade = input.color.g;
                output.positionWS = position.positionWS;
                output.fog = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                ClipEchoFade(input.positionCS.xy, _EchoFade);
                ClipTorn(input.positionWS, _Torn);
                half facing = saturate(dot(normalize(input.normalWS), normalize(input.viewWS)));
                half rim = pow(1 - facing, 2.5);
                // Lit a little from above, so the shape still reads from the high camera.
                half shade = input.shade * lerp(0.55, 1.1, saturate(normalize(input.normalWS).y * 0.5 + 0.5));
                half3 color = lerp(_Deep.rgb, _Bright.rgb, smoothstep(0.12, 0.9, shade));
                color += _Rim.rgb * rim * _RimStrength;
                half alpha = saturate(_Alpha + rim * 0.5) * _Fade;
                return half4(MixFog(color, input.fog), alpha);
            }
            ENDHLSL
        }
    }
}
