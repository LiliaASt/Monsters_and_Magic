Shader "Monsters and Magic/VFX/Summoned Ally Marker"
{
    Properties
    {
        _Tint ("Ally tint", Color) = (.28, .92, .74, .83)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Ground marker"
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 centeredUV : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS);
                output.centeredUV = 2.0 * input.uv - 1.0;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.centeredUV;
                float radius = length(p);
                float feather = max(.012, .7 * fwidth(radius));
                float rimDistance = abs(radius - .72);
                half outline = 1.0 - smoothstep(.105 - feather, .105 + feather, rimDistance);
                half rim = 1.0 - smoothstep(.052 - feather, .052 + feather, rimDistance);
                half fill = .17 * (1.0 - smoothstep(.07, .72, radius));
                half brightness = .92 + .08 * sin(_Time.y * 2.2);
                half3 tint = lerp(half3(.019, .070, .061), _Tint.rgb * brightness, rim);
                return half4(tint, saturate(_Tint.a * max(.68 * outline, rim) + fill));
            }
            ENDHLSL
        }
    }
}
