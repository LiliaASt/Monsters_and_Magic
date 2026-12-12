Shader "Monsters and Magic/VFX/Sword Slash"
{
    Properties
    {
        [HDR] _EdgeColor ("Edge Sheen", Color) = (1.38, 1.31, 1.12, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Blade Trail"
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _EdgeColor;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float across = input.uv.y;
                float feather = smoothstep(0.0, 0.52, across) * (1.0 - smoothstep(0.74, 1.0, across));
                float antiAlias = max(fwidth(across), 0.02);
                float bevel = 1.0 - smoothstep(0.015, 0.065 + antiAlias, abs(across - 0.69));
                float facet = lerp(0.76, 1.0, smoothstep(0.08, 0.94, input.uv.x));
                float opacity = saturate(input.color.a * feather * (0.32 + bevel * 0.40));
                half3 metal = input.color.rgb * facet + _EdgeColor.rgb * (bevel * 0.57);
                return half4(metal * opacity, opacity);
            }
            ENDHLSL
        }
    }
}
