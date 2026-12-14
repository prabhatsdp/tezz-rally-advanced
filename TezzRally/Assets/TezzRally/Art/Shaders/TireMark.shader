Shader "TezzRally/Tire Mark"
{
    Properties
    {
        [MainTexture] _BaseMap("Tread Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Material Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _MarkTime("Wheel Effects Time", Float) = 0
        [HideInInspector] _SourceBlend("Source Blend", Float) = 5
        [HideInInspector] _SurfaceBlend("Surface Blend", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Name "TireMark"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend [_SourceBlend] OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _MarkTime;
                float _SurfaceBlend;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 fade : TEXCOORD1;
                float4 finish : TEXCOORD2;
                float3 across : TEXCOORD3;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float2 fade : TEXCOORD2;
                half fog : TEXCOORD3;
                float4 finish : TEXCOORD4;
                half2 crossLighting : TEXCOORD5;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                float remaining = input.fade.y - max(0, _MarkTime - input.fade.x);
                output.fade = float2(saturate(remaining / max(.001, input.fade.z)), input.fade.w);
                output.color = input.color * _BaseColor;
                output.fog = ComputeFogFactor(position.positionCS.z);
                output.finish = input.finish;
                output.crossLighting = half2(input.uv.x * 2 - 1, dot(TransformObjectToWorldDir(input.across, false), GetMainLight().direction));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 tread = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                float vanish = input.fade.y;
                float fadeEnd = max(.01, vanish);
                float distanceFade = vanish <= 0 ? 1 : 1 - smoothstep(fadeEnd * .75, fadeEnd, distance(input.positionWS, GetCameraPositionWS()));
                half opacity = input.color.a * input.fade.x * distanceFade;
                if (_SurfaceBlend > .5)
                {
                    half across = input.crossLighting.x;
                    half width = input.finish.z;
                    half wall = smoothstep(width - .22, width - .06, abs(across)) * (1 - smoothstep(width + .04, width + .17, abs(across)));
                    half floor = 1 - smoothstep(width - .10, width + .06, abs(across));
                    half depth = saturate(input.finish.y / .05);
                    half ridge = wall * depth * input.finish.w;
                    half darken = input.finish.x * (.56 + .44 * tread.r);
                    half relief = depth * (.16 * floor - .62 * ridge * input.crossLighting.y * sign(across));
                    half factor = clamp(1 - darken - relief, .06, 1.25);
                    half mask = opacity * saturate(tread.a + ridge * .42);
                    clip(mask - .003);
                    return half4(factor.xxx * mask, mask);
                }

                half4 color = tread * input.color;
                color.a = tread.a * opacity;
                clip(color.a - .003);
                color.rgb = MixFog(color.rgb, input.fog);
                return color;
            }
            ENDHLSL
        }
    }
}
