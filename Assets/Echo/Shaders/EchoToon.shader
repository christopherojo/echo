// Cel shading for the characters (D27): the main light (with shadows) splits the colour into a lit and a shadow band,
// optionally multiplied by the mesh's vertex colour (painted seams and folds), plus an inverted-hull ink outline.
// It has no _BaseColor on purpose: PlayerController tints _BaseColor per player, which only the echo glow picks up.
Shader "Echo/Toon"
{
    Properties
    {
        _Albedo ("Albedo", Color) = (1, 1, 1, 1)
        _ShadowTint ("Shadow Brightness", Range(0, 1)) = 0.42
        _ShadowHue ("Shadow Hue", Color) = (1, 1, 1, 1)
        _Threshold ("Light Threshold", Range(0, 1)) = 0.25
        [Toggle] _UseShade ("Use Vertex Colour Shading", Float) = 0
        _OutlineWidth ("Outline Width (m)", Range(0, 0.02)) = 0.005
        _OutlineColor ("Outline Colour", Color) = (0.06, 0.05, 0.07, 1)
        // Off shows both sides, for thin open sheets (the tide's wave). Turn their outline pass off too.
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Hide Faces", Float) = 2
        // 0 for what is painted with its own distance on it: a far country, the sky.
        [Toggle] _Haze ("Fades Into The Haze", Float) = 1
        // 0 for what shines by itself.
        _Gloom ("Goes dark in a cave (less than 1: keeps some of its own light)", Range(0, 1)) = 1
        // How much of the Lost Valley's haze lies on it: its land, but nobody who walks there.
        _Tangled ("Loses its colours in the valley's haze", Range(0, 1)) = 0
        _Faded ("Has lost its colours for good: cold and pale", Range(0, 1)) = 0
        _Living ("But not around here (xyz), as far as this (w)", Vector) = (0, 0, 0, 0)
        // Hit flashes and tints set through a property block: rgb is the colour, alpha how much of it.
        _FlashColor ("Flash Colour", Color) = (1, 1, 1, 0)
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
        // Subtle Fresnel rim so silhouettes separate cleanly from lilac haze and dusk backgrounds.
        [HDR] _RimColor ("Rim Colour", Color) = (0.88, 0.84, 1, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.08
        // Smooth camera-occlusion dither transparency set via MaterialPropertyBlock (1 = opaque, ~0.28 = semi-transparent).
        _EchoFade ("Camera Occlusion Alpha", Range(0, 1)) = 1
        // Slices of it are missing (EchoTorn.hlsl), set by property block. All 0: it is whole.
        [HideInInspector] _Torn ("Torn", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Albedo;
            half _ShadowTint;
            half4 _ShadowHue;
            half _Threshold;
            half _UseShade;
            float _OutlineWidth;
            half4 _OutlineColor;
            half _Cull;
            half4 _FlashColor;
            float4 _OpenA, _OpenB, _OpenTurnA, _OpenTurnB, _RingA, _RingB;
            half4 _OpenShare, _OpenLight, _OpenCracks, _RingShare, _RingLight;
            half _Haze;
            half _Gloom;
            half4 _RimColor;
            half _RimStrength;
            half _Tangled;
            half _Faded;
            float4 _Living;
            half _EchoFade;
            float4 _Torn;
        CBUFFER_END
        #include "EchoTorn.hlsl"
        #include "EchoTangle.hlsl"
        #include "EchoOpenings.hlsl"

        // Crisp 4x4 Bayer screen-door dither for smooth semi-transparent camera occlusion without sorting artifacts.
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

        // Mist that fills a gorge (GorgeMist sets it): x is the height of its top, y how deep it takes to hide everything. No depth, no mist.
        half4 _EchoMistColor;
        float2 _EchoMist;

        // The dark of a cave (CavePassage sets it): rgb is the light left in it, alpha how much it holds. Lamps push it back: where
        // each hangs and how far it reaches, and its light. Everywhere else alpha is 0.
        #define ECHO_LAMPS 24
        half4 _EchoGloom;
        float _EchoLampCount;
        float4 _EchoLamps[ECHO_LAMPS];
        half4 _EchoLampLight[ECHO_LAMPS];

        half3 Lamplit(half3 color, half3 albedo, float3 positionWS, float3 normalWS)
        {
            half3 result = color;
            half gloomShare = _EchoGloom.a * _Gloom;
            int lampCount = min(ECHO_LAMPS, (int)_EchoLampCount);
            UNITY_BRANCH
            if (gloomShare > 0 || (lampCount > 0 && _Gloom > 0))
            {
                half3 lampSum = half3(0, 0, 0);
                for (int i = 0; i < lampCount; i++)
                {
                    float3 to = _EchoLamps[i].xyz - positionWS;
                    float far = dot(to, to);
                    half near = saturate(1 - far / (_EchoLamps[i].w * _EchoLamps[i].w));
                    half faced = saturate(dot(normalWS, to) * rsqrt(max(far, 0.0001)) * 0.6 + 0.4);
                    lampSum += _EchoLampLight[i].rgb * (near * near * faced);
                }

                if (gloomShare > 0)
                {
                    result = color * lerp(half3(1, 1, 1), _EchoGloom.rgb + lampSum, gloomShare);
                }
                else
                {
                    // Daytime / non-dusk scenes: local SmallLights cast a warm or violet toon glow onto nearby surfaces.
                    result = color + albedo * lampSum * (0.28h * _Gloom);
                }
            }
            return result;
        }

        half3 Aired(half3 color, half fog, float3 positionWS)
        {
            // The Old Capital, where the haze never drew back: bone where the sun finds it, cold grey violet in the shade.
            half grey = dot(color, half3(0.3, 0.59, 0.11));
            half living = smoothstep(_Living.w, _Living.w * 0.55 - 0.001, distance(positionWS, _Living.xyz));
            color = lerp(color, grey * lerp(half3(0.9, 0.88, 1.14), half3(0.99, 0.99, 1.05), smoothstep(0.15, 0.7, grey)), _Faded * (1 - living));
            color = Tangle(color, positionWS, _Tangled);
            color = lerp(color, MixFog(color, fog), _Haze);
            float swell = sin(positionWS.x * 0.21 + _Time.y * 0.24) * sin(positionWS.z * 0.17 - _Time.y * 0.19);
            float depth = _EchoMist.y > 0 ? saturate((_EchoMist.x + swell * 0.7 - positionWS.y) / _EchoMist.y) : 0;
            return lerp(color, _EchoMistColor.rgb, depth * depth * (3 - 2 * depth));
        }

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
        };
        ENDHLSL

        Pass
        {
            Name "ForwardToon"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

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

            half4 Frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                ClipEchoFade(input.positionCS.xy, _EchoFade);
                ClipTorn(input.positionWS, _Torn);
                float3 normal = normalize(input.normalWS);
                if (_Cull < 0.5)
                {
                    normal = IS_FRONT_VFACE(face, normal, -normal);
                }

                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half lit = saturate(dot(normal, light.direction)) * light.shadowAttenuation;
                half band = step(_Threshold, lit);
                half3 albedo = _Albedo.rgb * lerp(half3(1, 1, 1), input.color.rgb, _UseShade);
                half3 color = albedo * lerp(_ShadowTint * _ShadowHue.rgb, half3(1, 1, 1), band);
                color = Lamplit(color, albedo, input.positionWS, normal);
                if (_RimStrength > 0.001h)
                {
                    float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                    half rim = pow(1.0h - saturate(dot(normal, viewDir)), 3.2h) * _RimStrength;
                    color += _RimColor.rgb * rim;
                }

                color = EchoOpened(color, input.positionWS);
                color = lerp(color, _FlashColor.rgb, _FlashColor.a);
                return half4(Aired(color, input.fog, input.positionWS), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half fog : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                positionWS += TransformObjectToWorldNormal(input.normalOS) * _OutlineWidth;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                output.positionWS = positionWS;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                ClipEchoFade(input.positionCS.xy, _EchoFade * 0.8h);
                ClipTorn(input.positionWS, _Torn);
                return half4(Aired(_OutlineColor.rgb, input.fog, input.positionWS), 1);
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
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            float4 Vert(Attributes input) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirection = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirection = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return positionCS;
            }

            half4 Frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            Cull [_Cull]
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half Frag(Varyings input) : SV_Target
            {
                ClipEchoFade(input.positionCS.xy, _EchoFade);
                ClipTorn(input.positionWS, _Torn);
                return 0;
            }
            ENDHLSL
        }
    }
}
