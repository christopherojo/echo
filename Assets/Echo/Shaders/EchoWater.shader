// Painted water: three flat tones (deep, bright, foam) in streaks that run along the flow. UVs are metres, x across and
// y downstream. Vertex red is how foamy it is, vertex green how fast it runs (0-1 of _Speed).
Shader "Echo/Water"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.16, 0.4, 0.46, 1)
        _Bright ("Bright", Color) = (0.38, 0.66, 0.69, 1)
        _Foam ("Foam", Color) = (0.92, 0.96, 0.98, 1)
        _Speed ("Speed (m/s)", Float) = 2.4
        _ShadowTint ("Shadow Brightness", Range(0, 1)) = 0.66
        [Toggle] _Painted ("Colours painted on the model (a sea: no foam, streaks by world position)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Deep;
            half4 _Bright;
            half4 _Foam;
            float _Speed;
            half _ShadowTint;
            half _Painted;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardWater"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half fog : TEXCOORD2;
                half4 color : COLOR;
            };

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), f.x), f.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.uv = input.uv;
                output.color = input.color;
                output.fog = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float run = _Time.y * _Speed * lerp(input.color.g, 1, _Painted);
                float2 uv = lerp(input.uv, input.positionWS.xz * float2(0.34, 0.6), _Painted);
                // Long streaks with a finer, faster layer over them.
                float streaks = Noise(float2(uv.x * 3.2, (uv.y - run) * 0.7));
                float ripple = Noise(float2(uv.x * 8, (uv.y - run * 1.35) * 2.1) + 17);
                float pattern = streaks * 0.62 + ripple * 0.38;
                half3 deep = lerp(_Deep.rgb, input.color.rgb, _Painted);
                half3 bright = lerp(_Bright.rgb, input.color.rgb * 1.16 + 0.02, _Painted);
                half3 color = lerp(deep, bright, smoothstep(0.42, 0.5, pattern));
                half foam = smoothstep(0.02, 0.07, pattern - (1.02 - input.color.r)) * (1 - _Painted);
                color = lerp(color, _Foam.rgb, foam);

                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                color *= lerp(_ShadowTint, 1, step(0.5, light.shadowAttenuation));
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half Frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
