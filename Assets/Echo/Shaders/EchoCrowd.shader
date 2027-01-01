// The people on the stands of the Muster Ground: figures of light like Echo/Memory, all in one mesh. Whatever they do is done here, from a few
// numbers that DrumCrowd.cs sets for all of them (property block); who a point belongs to is written into the mesh
// (Art/Blender/Claude/MusterGroundLand/crowd.py, which has the same movement in Python to look at in Blender):
//   TEXCOORD0  x and z of the figure's feet (world, m)       TEXCOORD1  how high they stand (m), and how big it is (share of a grown-up)
//   TEXCOORD2  a number of its own (0 to 1); -1, 0 or 1 for the left arm, the body, the right arm
//   COLOR      r: how late it goes over to the players (0 to 1); g: light and shade
Shader "Echo/Crowd"
{
    Properties
    {
        [Header(Hers)]
        _Deep ("Deep", Color) = (0.66, 0.42, 0.2, 1)
        _Bright ("Bright", Color) = (1, 0.86, 0.56, 1)
        _Rim ("Rim", Color) = (1, 0.93, 0.74, 1)
        [Header(The players)]
        _DeepOther ("Deep", Color) = (0.3, 0.42, 0.66, 1)
        _BrightOther ("Bright", Color) = (0.74, 0.87, 1, 1)
        _RimOther ("Rim", Color) = (0.92, 0.97, 1, 1)
        [Space]
        _RimStrength ("Rim Strength", Range(0, 4)) = 0.8
        _Alpha ("Alpha", Range(0, 1)) = 0.86

        // Set by DrumCrowd.cs.
        [HideInInspector] _Hers ("Clap, hop, arms up, gasp", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Theirs ("Clap, hop, arms up, gasp", Vector) = (0, 0, 0, 0)
        [HideInInspector] _All ("Sway, stamp, bow, sit", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Wave ("Where, half width, strength", Vector) = (0, 0.1, 0, 0)
        [HideInInspector] _Throw ("Where, half width, strength, swing", Vector) = (0, 0.1, 0, 0)
        [HideInInspector] _There ("Shown, in any order, support, beat", Vector) = (1, 0, 0, 0)
        [HideInInspector] _Look ("At x, z, how much, glow", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        // Before all other glass and light: whatever is nearer lies over them.
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Deep;
            half4 _Bright;
            half4 _Rim;
            half4 _DeepOther;
            half4 _BrightOther;
            half4 _RimOther;
            half _RimStrength;
            half _Alpha;
            float4 _Hers;
            float4 _Theirs;
            float4 _All;
            float4 _Wave;
            float4 _Throw;
            float4 _There;
            float4 _Look;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            float2 feet : TEXCOORD0;
            float2 stands : TEXCOORD1;
            float2 who : TEXCOORD2;
        };

        // The middle of each shoulder: to the side, and up (m).
        static const float2 Shoulder = float2(0.2, 1.3);

        void Turn(inout float a, inout float b, float angle)
        {
            float s, c;
            sincos(angle, s, c);
            float was = a;
            a = was * c + b * s;
            b = b * c - was * s;
        }

        float Crest(float ring, float4 at)
        {
            return at.z * smoothstep(at.y, at.y * 0.35, abs(frac(ring - at.x + 0.5) - 0.5));
        }

        // Where a point is now (world), its normal, on whose side its figure is (1: the players'), and how much of it is there.
        void Live(Attributes input, out float3 positionWS, out float3 normalWS, out half side, out half there)
        {
            float3 feet = float3(input.feet.x, input.stands.x, input.feet.y);
            float size = input.stands.y, seed = input.who.x, arm = input.who.y;
            float two = frac(seed * 61.7), three = frac(seed * 313.3);
            float2 middle = -normalize(input.feet);
            float3 ahead = float3(middle.x, 0, middle.y), right = float3(ahead.z, 0, -ahead.x);

            // Standing still it faces the middle: x to its right, y up, z ahead, as big as a grown-up.
            float3 off = (TransformObjectToWorld(input.positionOS.xyz) - feet) / size;
            float3 p = float3(dot(off, right), off.y, dot(off, ahead));
            float3 lit = TransformObjectToWorldNormal(input.normalOS);
            float3 n = float3(dot(lit, right), lit.y, dot(lit, ahead));

            float ring = frac(atan2(input.feet.x, input.feet.y) / TWO_PI);
            float order = lerp((1 - abs(ring - 0.5) * 2) * 0.8 + 0.2 * three, three, _There.y) * 0.85;
            there = smoothstep(order, order + 0.15, _There.x);
            side = smoothstep(input.color.r - 0.03, input.color.r + 0.03, _There.z * 1.06 - 0.03);

            // Not everybody does it: the share of them grows, and each keeps its place in that row.
            float4 does = smoothstep(seed * 0.85, seed * 0.85 + 0.15, lerp(_Hers, _Theirs, side));
            float clap = does.x, hop = does.y, arms = does.z, gasp = does.w;
            float wave = Crest(ring, _Wave), throws = two < 0.6 ? Crest(ring, _Throw) : 0;
            float beat = _There.w + (two - 0.5) * 0.12;
            float apart = abs(sin(PI * beat));

            UNITY_BRANCH
            if (abs(arm) > 0.5)
            {
                float up = max(arms, wave);
                float raised = lerp(0.18 + 0.12 * two, 1.3, clap), spread = lerp(0.1, lerp(-0.4, 0.42, apart), clap), reach = 1;
                raised = lerp(raised, 2.45, gasp);
                spread = lerp(spread, -0.2, gasp);
                reach = lerp(reach, 0.62, gasp);
                raised = lerp(raised, 2.75 + 0.2 * three, up);
                spread = lerp(spread, 0.3 + 0.22 * sin(PI * beat + 6 * two), up);
                reach = lerp(reach, 1, up);
                if (arm > 0)
                {
                    // Back over the shoulder, and forward.
                    raised = lerp(raised, lerp(3.7, 0.9, _Throw.w), throws);
                    spread = lerp(spread, 0.1, throws);
                }

                float down = (Shoulder.y - p.y) * reach, across = p.x - Shoulder.x * arm, thick = p.z;
                float s, c, so, co;
                sincos(raised, s, c);
                sincos(spread, so, co);
                p = float3(Shoulder.x * arm + across * co + arm * so * down, Shoulder.y - c * co * down + thick * s, s * co * down + thick * c);
                n = float3(n.x, n.y * c + n.z * s, n.z * c - n.y * s);
            }

            p.y *= lerp(1, 0.7, _All.w * (1 - max(max(hop, arms), wave)));
            float bow = _All.z * smoothstep(0.6, 1, p.y) * (two < 0.6 ? 1 : 0.25);
            if (bow > 0)
            {
                float bent = p.y - 0.8;
                Turn(p.z, bent, bow);
                Turn(n.z, n.y, bow);
                p.y = bent + 0.8;
            }

            p.z -= 0.16 * gasp * p.y;
            p.x += p.y * (0.13 * _All.x * sin(HALF_PI * beat) + 0.1 * _All.y * sin(PI * beat));
            p.y += (hop * (0.1 + 0.2 * two) + 0.06 * _All.y) * apart + 0.22 * wave;

            // They look after whoever they came to see.
            float2 to = normalize(_Look.xy - input.feet + 0.001);
            float turn = clamp(atan2(dot(to, right.xz), dot(to, ahead.xz)), -0.8, 0.8) * _Look.z;
            Turn(p.x, p.z, turn);
            Turn(n.x, n.z, turn);

            // It comes up out of the snow, and is nothing before.
            p *= float3(1, lerp(0.35, 1, there), 1) * step(0.01, there);
            positionWS = feet + (right * p.x + float3(0, p.y, 0) + ahead * p.z) * size;
            normalWS = right * n.x + float3(0, n.y, 0) + ahead * n.z;
        }
        ENDHLSL

        Pass
        {
            Name "CrowdDepth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Vert(Attributes input) : SV_POSITION
            {
                float3 position, normal;
                half side, there;
                Live(input, position, normal, side, there);
                return TransformWorldToHClip(position);
            }

            half4 Frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "CrowdLight"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
                // Light and shade, side, how much of it is there, fog.
                half4 kept : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 position;
                half side, there;
                Live(input, position, output.normalWS, side, there);
                output.positionCS = TransformWorldToHClip(position);
                output.viewWS = GetWorldSpaceViewDir(position);
                output.kept = half4(input.color.g, side, there, ComputeFogFactor(output.positionCS.z));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half rim = pow(1 - saturate(dot(normal, normalize(input.viewWS))), 2.5);
                half shade = input.kept.x * lerp(0.55, 1.1, saturate(normal.y * 0.5 + 0.5));
                half3 hers = lerp(_Deep.rgb, _Bright.rgb, smoothstep(0.12, 0.9, shade)) + _Rim.rgb * rim * _RimStrength;
                half3 theirs = lerp(_DeepOther.rgb, _BrightOther.rgb, smoothstep(0.12, 0.9, shade)) + _RimOther.rgb * rim * _RimStrength;
                half3 color = lerp(hers, theirs, input.kept.y) * (1 + _Look.w);
                half alpha = saturate(_Alpha + rim * 0.4) * input.kept.z;
                return half4(MixFog(color, input.kept.w), alpha);
            }
            ENDHLSL
        }
    }
}
