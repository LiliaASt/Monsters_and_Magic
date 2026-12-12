Shader "Monsters and Magic/VFX/Absorption Shield"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (0.32, 1.15, 1.45, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Tint;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(appdata_base input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord.xy;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 centeredUv = input.uv * 2.0 - 1.0;
                float radius = length(centeredUv);
                float body = (1.0 - smoothstep(0.82, 0.94, radius)) * (0.033 + 0.075 * radius * radius);
                float rim = smoothstep(0.82, 0.90, radius) * (1.0 - smoothstep(0.91, 0.985, radius));
                float glow = smoothstep(0.74, 0.9, radius) * (1.0 - smoothstep(0.90, 1.0, radius));
                float light = smoothstep(0.15, 0.90, dot(centeredUv, float2(-0.49, 0.87)));
                float ripple = (sin(15.0 * centeredUv.y - 2.3 * _Time.y) * 0.5 + 0.5) * glow;
                float opacity = body + rim * (0.29 + light * 0.39) + glow * 0.12 + ripple * 0.11;
                return half4(lerp(_Tint.rgb, half3(0.74, 1.30, 1.35), light), saturate(opacity * _Tint.a));
            }
            ENDCG
        }
    }
}
