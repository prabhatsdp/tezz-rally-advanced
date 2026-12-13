Shader "TezzRally/Vehicle Masked Paint"
{
    Properties
    {
        [MainTexture] _BaseMap ("Livery", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1,1,1,1)
        [NoScaleOffset] _PaintMaskA ("Paint Mask RGBA 1", 2D) = "black" {}
        [NoScaleOffset] _PaintMaskB ("Paint Mask RGBA 2", 2D) = "black" {}
        _Smoothness ("Smoothness", Range(0,1)) = .51
        _Metallic ("Metallic", Range(0,1)) = .08
        [HideInInspector] _Cutoff ("Cutoff", Range(0,1)) = .5
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _PaintDelta0 ("Paint 1 Offset", Vector) = (0,0,0,0)
        [HideInInspector] _PaintDelta1 ("Paint 2 Offset", Vector) = (0,0,0,0)
        [HideInInspector] _PaintDelta2 ("Paint 3 Offset", Vector) = (0,0,0,0)
        [HideInInspector] _PaintDelta3 ("Paint 4 Offset", Vector) = (0,0,0,0)
        [HideInInspector] _PaintDelta4 ("Paint 5 Offset", Vector) = (0,0,0,0)
        [HideInInspector] _PaintDelta5 ("Paint 6 Offset", Vector) = (0,0,0,0)
        [HideInInspector] _PaintDelta6 ("Paint 7 Offset", Vector) = (0,0,0,0)
        [HideInInspector] _PaintDelta7 ("Paint 8 Offset", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardPaint"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex PaintVertex
            #pragma fragment PaintFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_PaintMaskA); SAMPLER(sampler_PaintMaskA);
            TEXTURE2D(_PaintMaskB); SAMPLER(sampler_PaintMaskB);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Smoothness, _Metallic;
                half4 _PaintDelta0,_PaintDelta1,_PaintDelta2,_PaintDelta3;
                half4 _PaintDelta4,_PaintDelta5,_PaintDelta6,_PaintDelta7;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 fogAndVertexLight : TEXCOORD3;
                float4 screenShadow : TEXCOORD4;
            };

            Varyings PaintVertex(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogAndVertexLight = half4(ComputeFogFactor(position.positionCS.z),
                    VertexLighting(position.positionWS, output.normalWS));
                output.screenShadow = GetShadowCoord(position);
                return output;
            }

            half4 PaintFragment(Varyings input) : SV_Target
            {
                half4 a = SAMPLE_TEXTURE2D(_PaintMaskA, sampler_PaintMaskA, input.uv);
                half4 b = SAMPLE_TEXTURE2D(_PaintMaskB, sampler_PaintMaskB, input.uv);
                half3 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                half3 change = a.r*_PaintDelta0.rgb + a.g*_PaintDelta1.rgb +
                               a.b*_PaintDelta2.rgb + a.a*_PaintDelta3.rgb +
                               b.r*_PaintDelta4.rgb + b.g*_PaintDelta5.rgb +
                               b.b*_PaintDelta6.rgb + b.a*_PaintDelta7.rgb;
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = saturate(base + change);
                surface.normalTS = half3(0, 0, 1);
                surface.metallic = _Metallic;
                surface.smoothness = _Smoothness;
                surface.occlusion = 1;
                surface.alpha = 1;

                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.positionCS = input.positionCS;
                lighting.normalWS = NormalizeNormalPerPixel(input.normalWS);
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    lighting.shadowCoord = input.screenShadow;
                #else
                    lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif
                lighting.fogCoord = input.fogAndVertexLight.x;
                lighting.vertexLighting = input.fogAndVertexLight.yzw;
                lighting.bakedGI = SampleSH(lighting.normalWS);
                lighting.shadowMask = half4(1, 1, 1, 1);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                half4 result = UniversalFragmentPBR(lighting, surface);
                result.rgb = MixFog(result.rgb, lighting.fogCoord);
                return result;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
