// Minimal URP unlit additive shader with vertex color support.
// Designed for LineRenderer lightning arcs and simple glow quads:
// requires only position/uv/color, so it works on meshes that particle
// shaders reject (e.g. LineRenderer without full lighting data).
Shader "Monsters and Magic/VFX/Additive Unlit"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _TintColor ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _VfxFrontHalfPlane ("Front Half Plane", Vector) = (0, 0, 0, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "PreviewType" = "Plane"
        }

        Pass
        {
            Name "Unlit"

            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _VFX_FRONT_HALF

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _TintColor;
                float4 _VfxFrontHalfPlane;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float4 color       : COLOR;
                #if defined(_VFX_FRONT_HALF)
                    float cameraSide   : TEXCOORD1;
                #endif
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color = IN.color;
                #if defined(_VFX_FRONT_HALF)
                    float3 world = TransformObjectToWorld(IN.positionOS.xyz);
                    OUT.cameraSide = dot(float4(world, 1), _VfxFrontHalfPlane);
                #endif
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                #if defined(_VFX_FRONT_HALF)
                    clip(IN.cameraSide);
                #endif
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv) * IN.color * _TintColor;
                #if defined(_VFX_FRONT_HALF)
                    color.a *= saturate(IN.cameraSide);
                #endif
                return color;
            }
            ENDHLSL
        }
    }
}
