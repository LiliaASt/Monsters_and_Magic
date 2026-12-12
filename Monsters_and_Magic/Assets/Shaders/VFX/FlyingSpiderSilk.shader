Shader "Monsters and Magic/VFX/Flying Spider Silk"
{
    Properties
    {
        [HDR] _TintColor ("Silk Tint", Color) = (0.82, 0.96, 1.16, 1)
        [HideInInspector] _CastAge ("Age", Float) = 0
        [HideInInspector] _TravelDirection ("Travel Direction", Vector) = (1, 0, 0, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Silk"
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex SilkVertex
            #pragma fragment SilkFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TintColor;
                float _CastAge;
                float4 _TravelDirection;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 silkUV : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 silkUV : TEXCOORD0;
                half2 light : TEXCOORD1;
                half4 color : COLOR;
            };

            float2 RotateSilk(float2 silkPosition, float angle)
            {
                float sine, cosine;
                sincos(angle, sine, cosine);
                return float2(cosine * silkPosition.x - sine * silkPosition.y, sine * silkPosition.x + cosine * silkPosition.y);
            }

            Varyings SilkVertex(Attributes input)
            {
                float age = _CastAge;
                float2 hub = float2(-0.06, 0.02);
                float2 spoke = input.positionOS.xy - hub;
                float radius = saturate(length(spoke) * 1.58);
                float tail = input.silkUV.y;

                // The center opens first. Ripples catch up to the curling tips as they are pulled taut.
                float open = smoothstep(-0.044, 0.132, age - 0.035 * radius - 0.026 * tail);
                float billow = sin(age * 19.0 - spoke.x * 7.0 + spoke.y * 5.2 - tail * 2.4);
                float ripple = sin(age * 28.0 + spoke.x * 5.4 - spoke.y * 8.0);
                float2 spread = spoke * lerp(float2(0.43, 0.35), float2(1.05, 0.96), open);
                spread += float2(billow, ripple) * (0.046 * radius * open);
                spread = RotateSilk(spread, (1.0 - open) * (0.95 * radius - 0.53) + 0.18 * ripple * radius);

                float3 folded = float3(spread, input.positionOS.z * lerp(0.42, 1.0, open));
                folded.z -= lerp(0.33, 0.14, open) * (1.0 - radius * radius);
                folded.z += (0.19 * billow + 0.072 * ripple) * radius * lerp(0.55, 1.0, open);

                // Independent folds and a slow tumble expose depth without holding the web edge-on.
                folded.yz = RotateSilk(folded.yz, lerp(0.70, -0.18, open) + 0.40 * sin(age * 14.0));
                folded.xz = RotateSilk(folded.xz, lerp(-0.56, 0.21, open) + 0.42 * sin(age * 17.0 + 0.3));
                folded.xy = RotateSilk(folded.xy, 0.26 + 2.0 * age + 0.18 * sin(age * 11.0));
                folded.xy += hub;
                folded -= _TravelDirection.xyz * (0.31 * tail * lerp(0.54, 1.0, open));

                Varyings output;
                output.positionCS = TransformObjectToHClip(folded);
                output.silkUV = input.silkUV;
                output.color = input.color;
                output.light.x = saturate(0.48 - folded.z * 1.08 + 0.14 * billow);
                output.light.y = smoothstep(0.59, 0.99, sin(age * 24.0 - radius * 9.0 - tail * 3.0));
                return output;
            }

            half4 SilkFragment(Varyings input) : SV_Target
            {
                half core = 1.0 - smoothstep(0.20, 1.0, abs(input.silkUV.x));
                half depth = input.light.x;
                half glint = input.light.y * depth;
                half3 silk = lerp(half3(0.54, 0.72, 0.91), half3(1.30, 1.23, 1.10), depth);
                half3 color = silk * input.color.rgb * _TintColor.rgb + half3(0.33, 0.36, 0.40) * glint;
                half alpha = core * input.color.a * _TintColor.a * lerp(0.62, 1.02, depth);
                alpha *= 1.0 - smoothstep(0.12, 1.0, input.silkUV.y) * 0.70;
                return half4(color, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
