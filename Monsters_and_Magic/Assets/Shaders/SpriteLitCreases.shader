Shader "MonstersAndMagic/Sprite Lit with Crease Shadows"
{
    Properties
    {
        _MainTex("Diffuse", 2D) = "white" {}
        _MaskTex("Mask", 2D) = "white" {}
        _NormalMap("Normal Map", 2D) = "bump" {}
        _CreaseStrength("Crease Shadow Strength", Range(0, 0.4)) = 0.19
        _HighlightColor("Cool highlights", Color) = (0.48, 0.87, 0.9, 1)
        _HighlightStrength("Highlight strength", Range(0, 1)) = 0
        [MaterialToggle] _ZWrite("ZWrite", Float) = 0

        // Legacy properties. They're here so that materials using this shader can gracefully fallback to the legacy sprite shader.
        [HideInInspector] _Color("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite [_ZWrite]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half4 _HighlightColor;
            half _CreaseStrength;
            half _HighlightStrength;
        CBUFFER_END

        float4 _MainTex_TexelSize;

        half3 SpriteHighlight(float2 uv, TEXTURE2D_PARAM(diffuse, diffuseSampler))
        {
            if (_HighlightStrength <= 0)
                return 0;

            // Sample the upper left facing edge even when a sprite is mirrored.
            // Five texels keeps both taps within the padding around packed frames.
            const half3 luma = half3(0.2126, 0.7152, 0.0722);
            float2 offset = float2(ddx(uv.x) >= 0 ? -3 : 3, 4) * _MainTex_TexelSize.xy;
            half4 surface = SAMPLE_TEXTURE2D(diffuse, diffuseSampler, uv);
            half4 upper = SAMPLE_TEXTURE2D(diffuse, diffuseSampler, uv + offset);
            half4 lower = SAMPLE_TEXTURE2D(diffuse, diffuseSampler, uv - offset);
            half brightness = dot(surface.rgb, luma);
            half rim = smoothstep(0.10, 0.82, surface.a - upper.a);
            half painted = smoothstep(0.009, 0.075, brightness) * 0.22;
            half sheen = smoothstep(0.003, 0.032, brightness - dot(lower.rgb, luma))
                * smoothstep(0.65, 0.94, lower.a) * 0.30;

            // Leave warm eyes and already bright web threads outside the cool highlight.
            half shell = smoothstep(-0.055, 0.007, surface.b - surface.r)
                * (1 - smoothstep(0.15, 0.43, brightness))
                * smoothstep(0.36, 0.92, surface.a);

            return _HighlightColor.rgb * (_HighlightStrength * shell * max(rim * 0.8, painted + sheen));
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex LitVertex
            #pragma fragment LitFragment

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            // GPU Instancing
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color        : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color        : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            Varyings LitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonLitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;

                return o;
            }

            half CreaseShadow(float2 uv)
            {
                // Darken local color valleys inside the painted sprite. Requiring solid
                // neighbors keeps highlights, transparent edges and wisps unmodified.
                const half3 luma = half3(0.2126, 0.7152, 0.0722);
                float2 dx = float2(2.5 * _MainTex_TexelSize.x, 0);
                float2 dy = float2(0, 2.5 * _MainTex_TexelSize.y);
                half4 center = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                half4 left = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - dx);
                half4 right = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + dx);
                half4 below = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - dy);
                half4 above = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + dy);

                half horizontal = min(dot(left.rgb, luma), dot(right.rgb, luma))
                    * smoothstep(0.8, 0.97, min(left.a, right.a));
                half vertical = min(dot(below.rgb, luma), dot(above.rgb, luma))
                    * smoothstep(0.8, 0.97, min(below.a, above.a));
                half brightness = dot(center.rgb, luma);
                half cavity = smoothstep(0.005, 0.035, max(horizontal, vertical) - brightness);
                half interior = smoothstep(0.8, 0.98, center.a);
                half shadow = 1 - smoothstep(0.12, 0.33, brightness);
                return 1 - _CreaseStrength * cavity * interior * shadow;
            }

            half4 LitFragment(Varyings input) : SV_Target
            {
                if (_CreaseStrength > 0)
                    input.color.rgb *= CreaseShadow(input.uv);

                half4 result = CommonLitFragment(input, input.color);
                result.rgb += input.color.rgb * SpriteHighlight(input.uv, TEXTURE2D_ARGS(_MainTex, sampler_MainTex));
                return result;
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "NormalsRendering"}

            HLSLPROGRAM
            #pragma vertex NormalsRenderingVertex
            #pragma fragment NormalsRenderingFragment

            // GPU Instancing
            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_NORMALS_INPUTS
                float4 color        : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_NORMALS_OUTPUTS
                half4   color           : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Normals2DCommon.hlsl"

            Varyings NormalsRenderingVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonNormalsVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;

                return o;
            }

            half4 NormalsRenderingFragment(Varyings input) : SV_Target
            {
                return CommonNormalsFragment(input, input.color);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" "Queue"="Transparent" "RenderType"="Transparent"}

            HLSLPROGRAM
            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            // GPU Instancing
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color *_Color * unity_SpriteColor;
                return o;
            }

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                half4 result = CommonUnlitFragment(input, input.color);
                result.rgb += input.color.rgb * SpriteHighlight(input.uv, TEXTURE2D_ARGS(_MainTex, sampler_MainTex));
                return result;
            }
            ENDHLSL
        }
    }
}
