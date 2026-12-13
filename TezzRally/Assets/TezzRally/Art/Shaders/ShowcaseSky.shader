Shader "TezzRally/Showcase Sky"
{
    Properties
    {
        _SkyTop ("Sky Top", Color) = (0.45, 0.55, 0.7, 1)
        _SkyHorizon ("Sky Horizon", Color) = (0.92, 0.77, 0.7, 1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _SkyTop;
            half4 _SkyHorizon;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float4 position : POSITION)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position.xyz);
                output.direction = position.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half height = smoothstep(-0.08, 0.72, normalize(input.direction).y);
                return half4(lerp(_SkyHorizon.rgb, _SkyTop.rgb, height), 1);
            }
            ENDHLSL
        }
    }
}
