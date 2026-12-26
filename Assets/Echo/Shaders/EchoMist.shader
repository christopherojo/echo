// Mist that shuts a way (MistGate): a few standing sheets of it behind each other. It drifts, is thickest at the ground, frays at the
// top and to the sides, and goes soft where it meets the land. _Fade dissolves it: it tears open where it is thinnest first.
Shader "Echo/Mist"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.47, 0.33, 0.72, 1)
        _Bright ("Bright", Color) = (0.95, 0.88, 1, 1)
        _Thread ("Threads Of Light", Color) = (1, 0.86, 0.94, 1)
        _Alpha ("Alpha", Range(0, 1)) = 0.66
        _Top ("How High It Is Whole (share)", Range(0, 1)) = 0.6
        _Side ("How Far The Sides Fray (m)", Range(0.01, 3)) = 0.9
        _Ground ("How Softly It Meets The Land (m)", Range(0.01, 2)) = 0.45
        _Drift ("Drift (m/s)", Range(0, 2)) = 0.35
        _Fade ("Fade", Range(0, 1)) = 1
        _EchoFade ("Camera Occlusion Alpha", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "Mist"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Deep;
                half4 _Bright;
                half4 _Thread;
                half _Alpha;
                half _Top;
                float _Side;
                float _Ground;
                float _Drift;
                half _Fade;
                half _EchoFade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 sheet : TEXCOORD1; // metres along and up it, and a number of its own
                float2 size : TEXCOORD2;
                half fog : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.uv = input.uv;
                output.size = float2(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21));
                float3 stands = unity_ObjectToWorld._m03_m13_m23;
                output.sheet = float3(input.uv * output.size, frac(stands.x * 0.37 + stands.z * 1.73) * 40);
                output.fog = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            float Speck(float2 cell)
            {
                float3 p = frac(float3(cell.xyx) * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise(float2 at)
            {
                float2 cell = floor(at), f = frac(at);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Speck(cell), Speck(cell + float2(1, 0)), f.x), lerp(Speck(cell + float2(0, 1)), Speck(cell + 1), f.x), f.y);
            }

            float Cloud(float2 at)
            {
                return Noise(at) * 0.55 + Noise(at * 2.1 + 7.3) * 0.3 + Noise(at * 4.3 + 19.1) * 0.15;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 at = float2(input.sheet.x, input.sheet.y * 1.25) + input.sheet.z;
                float drift = _Time.y * _Drift;
                float slow = Cloud(at * 0.55 + float2(drift * 0.5, -drift * 0.35));
                float fine = Cloud(at * 1.1 + slow * 1.9 + float2(-drift * 0.8, -drift * 1.1));

                float side = min(input.uv.x, 1 - input.uv.x) * input.size.x;
                float whole = smoothstep(0, _Side, side - (fine - 0.35) * _Side * 0.7);
                whole *= 1 - smoothstep(_Top, 1, input.uv.y + (slow - 0.5) * 0.5);

                // Its foot, and wherever it runs into something. Nothing is ever nearer than the mist before it: if it says so, there is no depth to read.
                float mine = LinearEyeDepth(input.positionCS.z, _ZBufferParams);
                float there = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS)), _ZBufferParams);
                float soft = there < mine - 0.05 ? smoothstep(0, _Ground, input.sheet.y) : smoothstep(0, _Ground, there - mine);

                float thick = lerp(1.15, 0.8, input.uv.y) * lerp(0.62, 1.12, fine);
                float torn = smoothstep(0, 0.4, fine + _Fade * 1.4 - 1);
                half thread = pow(saturate(1 - abs(fine - 0.52) * 7), 3);

                half3 color = lerp(_Deep.rgb, _Bright.rgb, smoothstep(0.25, 0.75, fine * 0.7 + slow * 0.35));
                color = lerp(color, _Thread.rgb, thread * 0.55);
                half alpha = saturate(_Alpha * thick + thread * 0.12) * whole * soft * torn * saturate(_Fade * 3) * _EchoFade;
                return half4(MixFog(color, input.fog), saturate(alpha));
            }
            ENDHLSL
        }
    }
}
