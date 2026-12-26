// The crown on its stand, in the comic's gold: two flat tones outside, dark inside, a bright line along every edge, a violet stone in every point.
// It draws in the crown's own space (metres; its middle is 0, up is up): a band of 0 to 0.3 m, on it points up to 1.05 m, nine evenly round it.
// LanternKeeperBuilder.Gild tells how the mesh lies in that space. It shines by itself: no haze of the dead city takes its colour.
Shader "Echo/KeeperGold"
{
    Properties
    {
        _Light ("Gold In The Light", Color) = (1, 0.76, 0.24, 1)
        _Shade ("Gold In The Shade", Color) = (0.8, 0.46, 0.1, 1)
        _Inside ("Inside, Light", Color) = (0.62, 0.34, 0.1, 1)
        _Deep ("Inside, Shade", Color) = (0.4, 0.19, 0.07, 1)
        [HDR] _Edge ("Edges", Color) = (1.5, 1.28, 0.72, 1)
        _Stone ("Stones", Color) = (0.72, 0.42, 0.95, 1)
        [HDR] _StoneLight ("Stones, Lit Half", Color) = (1.25, 0.95, 1.4, 1)
        _Ink ("Lines", Color) = (0.24, 0.1, 0.07, 1)
        _OutlineWidth ("Outline Width (m)", Range(0, 0.05)) = 0.014
        _Threshold ("Light Threshold", Range(0, 1)) = 0.35
        [HideInInspector] _Right ("Right", Vector) = (1, 0, 0, 0)
        [HideInInspector] _Up ("Up", Vector) = (0, 1, 0, 0)
        [HideInInspector] _Ahead ("Ahead", Vector) = (0, 0, 1, 0)
        [HideInInspector] _Turn ("Where a point stands (radians)", Float) = 0
        _EchoFade ("Camera Occlusion Alpha", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Light, _Shade, _Inside, _Deep, _Edge, _Stone, _StoneLight, _Ink;
            float4 _Right, _Up, _Ahead;
            float _OutlineWidth;
            float _Turn;
            half _Threshold;
            half _EchoFade;
        CBUFFER_END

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

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
        };
        ENDHLSL

        Pass
        {
            Name "Gold"
            Tags { "LightMode" = "UniversalForward" }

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
                float3 at : TEXCOORD2;
                float3 faces : TEXCOORD3;
                half fog : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                float4 at = float4(input.positionOS.xyz, 1);
                output.at = float3(dot(_Right, at), dot(_Up, at), dot(_Ahead, at));
                output.faces = float3(dot(_Right.xyz, input.normalOS), dot(_Up.xyz, input.normalOS), dot(_Ahead.xyz, input.normalOS));
                output.fog = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            // Within so much of a line: 1. As soft as one pixel.
            half Within(float off, float wide)
            {
                float pixel = max(fwidth(off), 0.0001);
                return saturate((wide - off) / pixel + 0.5);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                ClipEchoFade(input.positionCS.xy, _EchoFade);
                float3 normal = normalize(input.normalWS), faces = normalize(input.faces);
                float2 out_ = input.at.xz / max(length(input.at.xz), 0.001);
                float high = input.at.y, outward = dot(faces.xz, out_);

                // From the middle line of the nearest point, along the band (m).
                const float each = TWO_PI / 9;
                float turn = atan2(input.at.z, input.at.x) - _Turn;
                float aside = (turn - each * round(turn / each)) * 0.92;

                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half lit = saturate(dot(normal, light.direction) * 0.6 + 0.4) * lerp(0.55h, 1.0h, light.shadowAttenuation);
                // The lower it is, the sooner it lies in the shade: a second, painted step of light.
                half band = step(_Threshold + 0.22 * (1 - smoothstep(0, 0.75, high)), lit);
                half inside = step(outward, -0.35);
                half3 color = lerp(lerp(_Shade.rgb, _Light.rgb, band), lerp(_Deep.rgb, _Inside.rgb, smoothstep(0.1, 0.85, high)), inside);

                half front = step(0.35, outward);
                // The band: a ledge above and below, drawn with one dark line each.
                half lines = max(Within(abs(high - 0.055), 0.008), Within(abs(high - 0.245), 0.008)) * front;
                half ledges = max(Within(high, 0.045), Within(abs(high - 0.278), 0.024)) * front;
                // A point: its two edges run together to its tip.
                float half_ = 0.25 * saturate((1.05 - high) / 0.75);
                half edges = step(0.3, high) * step(high, 1.02) * (1 - Within(abs(aside), half_ - 0.032)) * front;
                color = lerp(color, _Edge.rgb, max(ledges, edges) * lerp(0.55h, 1.0h, band));
                color = lerp(color, _Ink.rgb, lines * 0.8h);
                // The ledge that looks up, and the ball on the tip.
                color = lerp(color, _Edge.rgb, step(0.8, faces.y) * 0.75h);
                color = lerp(color, lerp(_Light.rgb, _Edge.rgb, band), step(1.03, high));

                // The stones: a tall one in every point, a small one under it in the band.
                float tall = abs(aside) / 0.062 + abs(high - 0.5) / 0.125, small = abs(aside) / 0.052 + abs(high - 0.15) / 0.06;
                float stone = min(tall, small);
                half up = step(aside * 1.6 + (tall < small ? high - 0.5 : high - 0.15), 0.0);
                color = lerp(color, _Ink.rgb, Within(stone, 1.32) * front);
                color = lerp(color, lerp(_StoneLight.rgb, _Stone.rgb, up), Within(stone, 1.0) * front);

                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                color += _Edge.rgb * (0.2h * step(0.8, 1 - saturate(dot(normal, view))) * (1 - inside));
                color += _Edge.rgb * (0.5h * step(0.965, saturate(dot(normal, normalize(light.direction + view)))) * (1 - inside));
                // Hardly any haze: it is what everybody looks at.
                return half4(lerp(color, MixFog(color, input.fog), 0.35h), 1);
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

            float4 Vert(Attributes input) : SV_POSITION
            {
                return TransformWorldToHClip(TransformObjectToWorld(input.positionOS.xyz) + TransformObjectToWorldNormal(input.normalOS) * _OutlineWidth);
            }

            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                ClipEchoFade(positionCS.xy, _EchoFade * 0.8h);
                return half4(_Ink.rgb, 1);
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
            Cull Back
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Vert(Attributes input) : SV_POSITION
            {
                return TransformObjectToHClip(input.positionOS.xyz);
            }

            half Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                ClipEchoFade(positionCS.xy, _EchoFade);
                return 0;
            }
            ENDHLSL
        }
    }
}
