// Swing trail ribbon (SwordTrail): unlit, translucent, both sides. _BaseColor is the player's echo colour, set through
// the same property block as the echo glow; vertex alpha fades the ribbon along its age and toward the blade's base.
Shader "Echo/Trail"
{
    Properties
    {
        _BaseColor ("Echo Colour", Color) = (0.89, 0.53, 0.07, 1)
        _Strength ("Strength", Range(0, 4)) = 1.6
        _Alpha ("Alpha", Range(0, 1)) = 0.8
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "ForwardTrail"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Strength;
                half _Alpha;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                half fog : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // The fresh edge burns toward white, the old end keeps the echo colour.
                half3 color = lerp(_BaseColor.rgb * lerp(1.0h, _Strength, 0.25h), 1.0h, input.color.a * 0.45h);
                return half4(MixFog(color, input.fog), input.color.a * _Alpha);
            }
            ENDHLSL
        }
    }
}
