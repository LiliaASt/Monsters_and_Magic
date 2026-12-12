Shader "Monsters and Magic/VFX/Spider Snare"
{
    Properties
    {
        [HDR] _SilkColor ("Silk color", Color) = (.73, .86, 1, .9)
        [HideInInspector] _Age ("Age", Float) = .25
        [HideInInspector] _FootBinding ("Foot binding", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Silk"
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _SilkColor;
                float _Age;
                float _FootBinding;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 plane : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 vertex = input.positionOS;
                float tighten = smoothstep(0.0, .22, _Age);
                vertex.x *= lerp(1.0, lerp(1.12, .95, tighten), _FootBinding);
                output.positionHCS = TransformObjectToHClip(vertex);
                output.plane = input.uv * 2.0 - 1.0;
                return output;
            }

            float Thread(float distance, float width)
            {
                return 1.0 - smoothstep(width, width + max(fwidth(distance), .004), distance);
            }

            float GroundSilk(float2 silkPosition)
            {
                float spread = lerp(.38, 1.0, smoothstep(0.0, .23, _Age));
                float2 p = silkPosition / spread;
                p.x += .07 * p.y;
                float radius = length(p);
                float angle = atan2(p.y + .0001, p.x);
                float ripple = sin(radius * 15.0 - _Age * 16.0 + angle * 2.0);
                float reach = .82 + .11 * sin(angle * 3.0 + .6) + .05 * sin(angle * 7.0);
                float footprint = (1.0 - smoothstep(reach - .14, reach, radius))
                    * smoothstep(.10, .25, radius);
                float bearing = angle * 4.0 + .32 * sin(angle * 3.0) + .24 * sin(radius * 8.0) + .09 * ripple;
                float spokes = Thread(abs(sin(bearing)) * radius * .25, .011);
                float inner = Thread(abs(radius - .37 - .05 * sin(angle * 4.0 + .5)), .012);
                float outer = Thread(abs(radius - .65 - .058 * sin(angle * 5.0 + .14 * ripple)), .010)
                    * smoothstep(-.4, .45, sin(angle * 3.0 + 1.4));
                return saturate(.64 * spokes + .52 * inner + .36 * outer)
                    * footprint * (.90 + .10 * ripple);
            }

            float FootSilk(float2 silkPosition)
            {
                float x = silkPosition.x;
                float y = silkPosition.y;
                float tremble = .035 * sin(x * 9.0 - _Age * 18.0);
                float droop = .22 * x * x;
                float lower = Thread(abs(y + .36 - droop + tremble), .025);
                float crossed = Thread(abs(y - (.05 + .49 * x - droop + tremble)), .025);
                float sweep = Thread(abs(y - (.35 - .47 * x + droop - tremble)), .021);
                float loose = Thread(abs(y - (.18 + .19 * sin(x * 5.0 + _Age * 6.0))), .013);
                float edges = (1.0 - smoothstep(.64, 1.0, abs(x)))
                    * (1.0 - smoothstep(.65, 1.0, abs(y)));
                float tighten = smoothstep(0.0, .22, _Age);
                return saturate(.88 * lower + .90 * crossed + .83 * sweep + .44 * loose)
                    * edges * (.7 + .30 * tighten);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 silkPosition = input.plane;
                float opacity = _FootBinding > .5 ? FootSilk(silkPosition) : GroundSilk(silkPosition);
                float appears = smoothstep(0.0, .09, _Age);
                half shine = .9 + .2 * sin(silkPosition.x * 7.0 + silkPosition.y * 4.0 - _Age * 10.0);
                return half4(_SilkColor.rgb * shine, _SilkColor.a * opacity * appears);
            }

            ENDHLSL
        }
    }
}
