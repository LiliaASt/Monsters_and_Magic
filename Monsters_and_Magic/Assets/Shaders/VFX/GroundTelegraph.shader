Shader "Monsters and Magic/VFX/Ground Telegraph"
{
    Properties
    {
        [HDR] _FillColor ("Fill", Color) = (0.82, 0.13, 0.045, 0.23)
        [HDR] _StrokeColor ("Outline", Color) = (1.45, 0.32, 0.11, 0.78)
        [HDR] _SweepColor ("Sweep", Color) = (1.2, 0.53, 0.21, 0.69)
        [HideInInspector] _WarningShape ("Shape", Vector) = (1, 0.54, 0.84, 0)
        [HideInInspector] _WarningBounds ("Bounds", Vector) = (0.5, 0, 1.24, 1.32)
        [HideInInspector] _WarningProgress ("Progress", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Ground Telegraph"
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _FillColor;
                half4 _StrokeColor;
                half4 _SweepColor;
                float4 _WarningShape;
                float4 _WarningBounds;
                float _WarningProgress;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 ground : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.ground = input.positionOS.xy * _WarningBounds.zw + _WarningBounds.xy;
                output.positionCS = TransformObjectToHClip(float3(output.ground, 0.0));
                return output;
            }

            float StripDistance(float2 ground, float reach, float halfWidth)
            {
                float halfLength = reach * 0.5;
                float2 border = abs(ground - float2(halfLength, 0.0)) - float2(halfLength, halfWidth);
                return -length(max(border, 0.0)) - min(max(border.x, border.y), 0.0);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 ground = input.ground;
                float reach = _WarningShape.x;
                float depth;
                float distanceToEdge;
                if (_WarningShape.w > 0.5)
                {
                    depth = ground.x;
                    distanceToEdge = StripDistance(ground, reach, _WarningShape.y);
                }
                else
                {
                    depth = length(ground);
                    float distanceToSides = ground.x * _WarningShape.y - abs(ground.y) * _WarningShape.z;
                    distanceToEdge = min(reach - depth, distanceToSides);
                }

                // Keep the edge coverage close to one screen pixel at every camera zoom.
                float edgeAA = max(fwidth(distanceToEdge) * 0.56, 0.0001);
                float inside = smoothstep(-edgeAA, edgeAA, distanceToEdge);
                float strokeWidth = max(0.047, edgeAA * 0.95);
                float stroke = inside - smoothstep(strokeWidth - edgeAA, strokeWidth + edgeAA, distanceToEdge);

                float front = reach * _WarningProgress - depth;
                float frontAA = max(fwidth(depth) * 0.56, 0.0001);
                float filled = smoothstep(-frontAA, frontAA, front) * step(0.0001, _WarningProgress);
                float sweepMask = 1.0 - smoothstep(0.012, 0.028 + frontAA, abs(front));
                sweepMask *= smoothstep(0.0, 0.05, _WarningProgress) * (1.0 - smoothstep(0.95, 1.0, _WarningProgress));

                float fillAlpha = _FillColor.a * inside * lerp(0.43, 1.0, filled);
                float sweepAlpha = _SweepColor.a * inside * sweepMask * (1.0 - stroke);
                float strokeAlpha = _StrokeColor.a * stroke;
                half3 color = _FillColor.rgb * fillAlpha;
                color = color * (1.0 - sweepAlpha) + _SweepColor.rgb * sweepAlpha;
                color = color * (1.0 - strokeAlpha) + _StrokeColor.rgb * strokeAlpha;
                float alpha = 1.0 - (1.0 - fillAlpha) * (1.0 - sweepAlpha) * (1.0 - strokeAlpha);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
