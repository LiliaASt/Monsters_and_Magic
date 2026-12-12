Shader "Monsters and Magic/VFX/Fire Jet"
{
    Properties
    {
        _BurstAge ("Burst Progress", Range(0, 1)) = 0
        [HDR] _CoreColor ("Hot Core", Color) = (4.8, 2.45, .68, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Name "FireJetUnlit"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "VfxValueNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _BurstAge;
                half4 _CoreColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 polar : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 polar : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.polar = input.polar;
                return output;
            }

            float Hash(float2 p)
            {
                float3 n = frac(float3(p.xyx) * .1031);
                n += dot(n, n.yzx + 33.33);
                return frac((n.x + n.y) * n.z);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float4 corners = float4(Hash(cell), Hash(cell + float2(1, 0)),
                                        Hash(cell + float2(0, 1)), Hash(cell + 1));
                return VfxInterpolateValueNoise2D(frac(p), corners);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float depth = input.polar.x;
                float across = input.polar.y;
                float age = _BurstAge;

                float2 flow = float2(depth * 8.3 - age * 10, across * 5.6);
                float broad = Noise(flow);
                float filaments = Noise(flow * 2.15 + float2(broad * 1.5, 13.2));
                float turbulence = broad * .64 + filaments * .36;

                // Each tongue advances at a different rate, and the outer tongues break away first.
                float drift = (broad - .5) * depth * .35;
                float distanceFromCenter = abs(across + drift);
                float tongue = Noise(float2(across * 5.2 + 11.6, age * 2.9));
                float head = lerp(.13, .80, smoothstep(0, .43, age));
                head += (tongue - .5) * .31 + (filaments - .5) * .12 - distanceFromCenter * .13;
                float tail = smoothstep(.33, .95, age) * .72;
                float leadingEdge = 1 - smoothstep(head - .16, head + .075, depth);
                float trailingEdge = smoothstep(tail - .055, tail + .13, depth);
                float reach = .89 + (turbulence - .5) * .32;
                float sides = 1 - smoothstep(reach - .27, reach + .14, distanceFromCenter);

                // Leave a clear transparent margin at the mesh edges, even during the brightest frame.
                float margin = (1 - smoothstep(.88, 1.065, depth)) *
                               (1 - smoothstep(.97, 1.145, abs(across)));
                float ageFade = smoothstep(0, .115, age) * (1 - smoothstep(.58, 1, age));
                float visibility = leadingEdge * trailingEdge * sides * margin * ageFade;
                float density = visibility * lerp(.28, .90, turbulence);

                float center = 1 - saturate(distanceFromCenter);
                float heat = turbulence * .61 + center * .42 + (1 - saturate(depth)) * .26;
                half3 body = lerp(half3(.56, .055, .012), half3(2.35, .50, .052), smoothstep(.19, .76, heat));
                body = lerp(body, _CoreColor.rgb, smoothstep(.62, 1, heat) * (1 - saturate(depth) * .48));
                half3 softerEmission = half3(.39, .061, .016) * visibility * (1 - density);
                return half4(body * density + softerEmission, density);
            }
            ENDHLSL
        }
    }
}
