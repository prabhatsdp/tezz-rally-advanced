Shader "TezzRally/Vehicle Mirror"
{
    Properties
    {
        _BaseColor ("Glass tint", Color) = (0.34, 0.40, 0.44, 1)
        [HideInInspector] _MirrorTex ("Reflected view", 2D) = "black" {}
        [HideInInspector] _ReflectionOn ("Live view", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MirrorTex);
            SAMPLER(sampler_MirrorTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _ReflectionOn;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 reflected = SAMPLE_TEXTURE2D(_MirrorTex, sampler_MirrorTex, float2(1 - i.uv.x, i.uv.y)).rgb;
                half edge = saturate(min(i.uv.y, 1 - i.uv.y) * 8);
                half3 restingGlass = _BaseColor.rgb * lerp(.54h, 1.02h, i.uv.y);
                return half4(lerp(restingGlass, reflected * lerp(.89h, .97h, edge), _ReflectionOn), 1);
            }
            ENDHLSL
        }
    }
}
