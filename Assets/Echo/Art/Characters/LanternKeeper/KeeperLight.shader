// The Lantern Keeper's light: arcs that hang in the air, threads, halos, the beams of the lighthouse with dust in them, and somebody's outline.
// Soft at every edge, with a pale heart. It covers a little as well as it adds, so that violet stays violet over a pale floor.
Shader "Echo/KeeperLight"
{
    Properties
    {
        [HDR] _Color ("Light", Color) = (0.55, 0.28, 1, 1)
        [HDR] _Core ("Heart", Color) = (1.5, 1.35, 1.8, 1)
        _Strength ("Strength", Range(0, 3)) = 1
        _Cover ("Covers what is behind it", Range(0, 1)) = 0.45
        // 0 a ribbon (uv: along, across), 1 round (uv), 2 a volume (dense in the middle), 3 an outline (dense at the edge)
        [Enum(Ribbon, 0, Round, 1, Volume, 2, Outline, 3)] _Shape ("Shape", Float) = 0
        _Heart ("How much of it is heart", Range(0, 1)) = 0.35
        _Dust ("Dust in it", Range(0, 1)) = 0.3
        _DustSize ("Dust grain (per m)", Range(0.2, 12)) = 3
        _Ends ("Fades at the ends of a ribbon", Range(0, 0.5)) = 0.12
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Hide Faces", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "KeeperLight"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _Core;
                half _Strength;
                half _Cover;
                half _Shape;
                half _Heart;
                half _Dust;
                float _DustSize;
                half _Ends;
                half _Cull;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.color = input.color;
                return output;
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

            half4 Frag(Varyings input) : SV_Target
            {
                half body, heart;
                if (_Shape < 0.5h)
                {
                    half off = abs(input.uv.y * 2 - 1);
                    half ends = _Ends > 0 ? smoothstep(0, _Ends, input.uv.x) * smoothstep(0, _Ends, 1 - input.uv.x) : 1;
                    body = (1 - off) * (1 - off) * (1 + 0.6h * off) * ends;
                    heart = smoothstep(_Heart, 0, off) * ends;
                }
                else if (_Shape < 1.5h)
                {
                    half off = saturate(length(input.uv * 2 - 1));
                    body = pow(1 - off, 2.4h);
                    heart = smoothstep(_Heart, 0, off);
                }
                else
                {
                    float3 normal = normalize(input.normalWS), view = normalize(GetWorldSpaceViewDir(input.positionWS));
                    if (_Shape < 2.5h)
                    {
                        // Across its way (its own z) only, so that it is as bright when it points at the camera.
                        float3 way = normalize(TransformObjectToWorldDir(float3(0, 0, 1)));
                        view = normalize(view - way * dot(view, way) * 0.96);
                        normal = normalize(normal - way * dot(normal, way) * 0.96);
                    }

                    half facing = saturate(abs(dot(normal, view)));
                    if (_Shape < 2.5h)
                    {
                        // Seen from the side it is thick in the middle; along its way (uv.x) it thins out.
                        body = facing * facing * lerp(1, 0.5h, saturate(input.uv.x)) * smoothstep(1, 0.94, input.uv.x);
                        heart = smoothstep(1 - _Heart, 1, facing) * saturate(1 - input.uv.x * 1.6);
                    }
                    else
                    {
                        half rim = pow(1 - facing, 1.4h);
                        body = 0.16h + 1.1h * rim;
                        heart = smoothstep(1 - _Heart, 1, 1 - facing);
                    }
                }

                float3 drift = float3(_Time.y * 0.22, -_Time.y * 0.35, _Time.y * 0.17);
                half dust = Noise(input.positionWS * _DustSize + drift * _DustSize * 0.5) * 0.65 + Noise(input.positionWS * _DustSize * 2.7 - drift * 2) * 0.35;
                half through = lerp(1, saturate(dust * 1.9 - 0.25), _Dust);
                half share = saturate(_Strength) * input.color.a;
                half alpha = saturate(body * through * share + heart * share);
                half more = max(1, _Strength);
                half3 light = (_Color.rgb * body * through + _Core.rgb * heart) * input.color.rgb * share * more;
                return half4(light, alpha * _Cover);
            }
            ENDHLSL
        }
    }
}
