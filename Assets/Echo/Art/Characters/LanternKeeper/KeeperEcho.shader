// The Lantern Keeper on his way to being an echo, and the echoes that look on. _Share says how much of him is one: at 0 he is painted as he always
// is, at 1 only light in his shape is left: seen through, glowing from within, its edges fraying off upward. The first pass writes depth, so that
// he never shows his own far side; the last one is the light that comes off him. Light doesn't throw a shadow: his own goes with his body.
Shader "Echo/KeeperEcho"
{
    Properties
    {
        _Albedo ("His own colour", Color) = (1, 1, 1, 1)
        [Toggle] _UseShade ("Use Vertex Colour Shading", Float) = 1
        _ShadowTint ("Shadow Brightness", Range(0, 1)) = 0.6
        _Share ("How much of him is echo", Range(0, 1)) = 1
        _Deep ("Deep", Color) = (0.2, 0.06, 0.52, 1)
        [HDR] _Bright ("Bright", Color) = (0.68, 0.36, 1.35, 1)
        [HDR] _Rim ("Edge", Color) = (1.25, 0.95, 1.9, 1)
        [HDR] _Veins ("Light within", Color) = (1.5, 1.05, 2.3, 1)
        _Clear ("How much of him is seen of an echo", Range(0, 1)) = 0.5
        _Fray ("How far the edges fray", Range(0, 1)) = 0.6
        _Off ("How far the light comes off him (m, at a man's size)", Range(0, 0.3)) = 0.11
        _Grain ("Size of the fraying (per m, at a man's size)", Range(1, 20)) = 5.5
        _Fade ("There", Range(0, 1)) = 1
        _Flares ("White", Range(0, 1)) = 0
        _Floor ("Height of the floor (m)", Float) = 0
        _Size ("How large he is", Float) = 1
        _FlashColor ("Flash Colour", Color) = (1, 1, 1, 0)
        _EchoFade ("Camera Occlusion Alpha", Range(0, 1)) = 1
        // The light where a blow counts (EchoOpenings.hlsl); BossHitZones sets it by property block.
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
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Albedo;
            half _UseShade;
            half _ShadowTint;
            half _Share;
            half4 _Deep;
            half4 _Bright;
            half4 _Rim;
            half4 _Veins;
            half _Clear;
            half _Fray;
            float _Off;
            float _Grain;
            half _Fade;
            half _Flares;
            float _Floor;
            float _Size;
            half4 _FlashColor;
            half _EchoFade;
            float4 _OpenA, _OpenB, _OpenTurnA, _OpenTurnB, _RingA, _RingB;
            half4 _OpenShare, _OpenLight, _OpenCracks, _RingShare, _RingLight;
        CBUFFER_END
        #include "Assets/Echo/Shaders/EchoOpenings.hlsl"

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

        void ClipDither(float2 screenPos, half shown)
        {
            static const half bayer[16] = {
                0.0625h, 0.5625h, 0.1875h, 0.6875h,
                0.8125h, 0.3125h, 0.9375h, 0.4375h,
                0.2500h, 0.7500h, 0.1250h, 0.6250h,
                1.0000h, 0.5000h, 0.8750h, 0.3750h
            };
            uint2 p = uint2(screenPos) & 3u;
            clip(shown - bayer[(p.y << 2) | p.x] + 0.001h);
        }

        float Hash(float3 p)
        {
            p = frac(p * 0.3183099 + 0.1);
            p *= 17.0;
            return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
        }

        float Noise(float3 x)
        {
            float3 i = floor(x), f = frac(x);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }

        // As fine on a giant as on a man, always on its way up.
        float Drifts(float3 positionWS, float grain, float speed)
        {
            float3 at = positionWS / max(_Size, 0.01) * grain;
            at.y -= _Time.y * speed;
            return Noise(at) * 0.68 + Noise(at * 2.3 + 11.0) * 0.32;
        }

        half Facing(float3 positionWS, float3 normalWS)
        {
            return saturate(dot(normalize(normalWS), normalize(GetWorldSpaceViewDir(positionWS))));
        }

        // Bites taken out of him where he turns away from the eye, and more of them toward his feet.
        half Frayed(float3 positionWS, half facing)
        {
            half low = 1.0h - smoothstep(0.0h, 0.55h, (positionWS.y - _Floor) / max(_Size, 0.01));
            half bites = _Share * _Share * _Fray * (0.55h + 0.45h * low);
            return facing - bites * smoothstep(0.42h, 0.85h, Drifts(positionWS, _Grain, 1.5));
        }

        Varyings Vert(Attributes input)
        {
            Varyings output;
            output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.color = input.color;
            output.fog = ComputeFogFactor(output.positionCS.z);
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "KeeperEchoDepth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                clip(_Fade - 0.02h);
                ClipDither(input.positionCS.xy, _EchoFade);
                clip(Frayed(input.positionWS, Facing(input.positionWS, input.normalWS)));
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "KeeperEcho"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            half4 Frag(Varyings input) : SV_Target
            {
                ClipDither(input.positionCS.xy, _EchoFade);
                float3 normal = normalize(input.normalWS);
                half facing = Facing(input.positionWS, normal);
                clip(Frayed(input.positionWS, facing));

                // Himself, in two tones like everybody else.
                half3 paint = _Albedo.rgb * lerp(half3(1, 1, 1), input.color.rgb, _UseShade);
                half3 own = paint * lerp(_ShadowTint, 1.0h, step(0.25h, dot(normal, GetMainLight().direction)));

                // The light in his shape: his own painting still tells face from cloak, a little lit from above, and threads of light rise within.
                half rim = pow(1.0h - facing, 2.2h);
                half shade = dot(paint, half3(0.3h, 0.59h, 0.11h)) * 0.75h + 0.3h * saturate(normal.y * 0.5h + 0.5h);
                half rises = Drifts(input.positionWS, 2.4, 0.55);
                half veins = smoothstep(0.075h, 0.0h, abs(rises - 0.5h)) * (0.35h + 0.65h * facing);
                half3 light = lerp(_Deep.rgb, _Bright.rgb, smoothstep(0.1h, 0.8h, shade));
                light += _Veins.rgb * veins * 0.55h + _Rim.rgb * rim * 0.9h;

                half3 color = lerp(own + _Rim.rgb * rim * _Share * 0.5h, light, saturate(_Share * 1.1h));
                half alpha = lerp(1.0h, saturate(_Clear + rim * 0.6h + veins * 0.35h), _Share);
                color = EchoOpened(color, input.positionWS);
                color = lerp(color, _FlashColor.rgb, _FlashColor.a);
                color = lerp(color, half3(1.5h, 1.4h, 1.7h), _Flares);
                alpha = saturate(alpha + _Flares * 0.4h + _FlashColor.a * 0.3h) * _Fade;
                return half4(MixFog(color, input.fog), alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "KeeperEchoComesOff"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex VertOff
            #pragma fragment Frag
            #pragma multi_compile_fog

            // A skin of light round him, drawn off upward in tongues.
            Varyings VertOff(Attributes input)
            {
                Varyings output;
                float3 at = TransformObjectToWorld(input.positionOS.xyz), normal = TransformObjectToWorldNormal(input.normalOS);
                float far = Drifts(at, _Grain * 0.45, 1.1);
                at += (normal * (0.35 + far) + float3(0, 0.9 * far, 0)) * (_Off * _Size * _Share);
                output.positionWS = at;
                output.positionCS = TransformWorldToHClip(at);
                output.normalWS = normal;
                output.color = input.color;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                clip(_Share - 0.05h);
                ClipDither(input.positionCS.xy, _EchoFade);
                half edge = pow(1.0h - Facing(input.positionWS, input.normalWS), 1.6h);
                half tongues = smoothstep(0.4h, 0.62h, Drifts(input.positionWS, _Grain, 1.5) + 0.25h * edge);
                half3 color = lerp(_Bright.rgb, _Rim.rgb, edge * tongues);
                color = lerp(color, half3(1.5h, 1.4h, 1.7h), _Flares);
                return half4(MixFog(color, input.fog), saturate(edge * tongues * (0.75h + _Flares)) * _Share * _Fade);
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
            #pragma vertex VertShadow
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            float4 VertShadow(Attributes input) : SV_POSITION
            {
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(input.positionOS.xyz), TransformObjectToWorldNormal(input.normalOS), _LightDirection));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return positionCS;
            }

            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                clip(0.99h - _Share);
                ClipDither(positionCS.xy, (1.0h - _Share) * _Fade);
                return 0;
            }
            ENDHLSL
        }
    }
}
