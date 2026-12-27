Shader "ShadowPuzzle/URP/SelectiveBloom"
{
    Properties
    {
        _BlurOffset ("Blur Offset", Float) = 1.0
        _BloomIntensity ("Bloom Intensity", Float) = 1.4
        _SurfaceBoost ("Surface Boost", Float) = 0.35
        [HDR] _TintColor ("Tint Color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off
        ZTest Always

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        TEXTURE2D_X(_SelectiveMaskTex);

        CBUFFER_START(UnityPerMaterial)
            float _BlurOffset;
            float _BloomIntensity;
            float _SurfaceBoost;
            half4 _TintColor;
        CBUFFER_END
        ENDHLSL

        // Pass 0: Smooth 4-tap diagonal Kawase Blur
        Pass
        {
            Name "KawaseBlur"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragBlur

            half4 FragBlur(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                float2 uv = IN.texcoord;
                float2 offset = _BlitTexture_TexelSize.xy * _BlurOffset;

                half3 sum = 0;
                sum += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(-offset.x, -offset.y)).rgb;
                sum += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2( offset.x, -offset.y)).rgb;
                sum += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(-offset.x,  offset.y)).rgb;
                sum += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2( offset.x,  offset.y)).rgb;
                return half4(sum * 0.25h, 1.0h);
            }
            ENDHLSL
        }

        // Pass 1: Additive Composite (Blurred Halo + Sharp Surface Boost)
        Pass
        {
            Name "CompositeAdd"
            Blend One One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragComposite

            half4 FragComposite(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                float2 uv = IN.texcoord;

                half3 bloom = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb * _BloomIntensity;
                half3 mask = SAMPLE_TEXTURE2D_X(_SelectiveMaskTex, sampler_LinearClamp, uv).rgb * _SurfaceBoost;
                half3 result = (bloom + mask) * _TintColor.rgb;
                return half4(result, 0.0h);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
