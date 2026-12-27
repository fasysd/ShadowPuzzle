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
        TEXTURE2D_X(_SelectiveBloomParamsTex);
        TEXTURE2D_X(_SelectiveSurfaceParamsTex);

        float4 _OverrideBloomFactor;
        float4 _OverrideSurfaceFactor;
        float _OverrideUseAlphaClip;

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

        // Pass 2: Draw per-object override factors into MRT (bloomParams, surfaceParams)
        Pass
        {
            Name "OverrideParams"
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend One Zero

            HLSLPROGRAM
            #pragma vertex VertOverride
            #pragma fragment FragOverride

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct OverrideAttributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct OverrideVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            struct OverrideMRT
            {
                half4 bloomFactor : SV_Target0;
                half4 surfaceFactor : SV_Target1;
            };

            OverrideVaryings VertOverride(OverrideAttributes IN)
            {
                OverrideVaryings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            OverrideMRT FragOverride(OverrideVaryings IN)
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                if (_OverrideUseAlphaClip > 0.5)
                {
                    half alpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv).a;
                    clip(alpha - 0.01h);
                }

                OverrideMRT o;
                o.bloomFactor = half4(_OverrideBloomFactor.rgb, 1.0h);
                o.surfaceFactor = half4(_OverrideSurfaceFactor.rgb, 1.0h);
                return o;
            }
            ENDHLSL
        }

        // Pass 3: First Kawase blur step weighted by per-pixel bloom factors
        Pass
        {
            Name "WeightedKawaseBlur"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragWeightedBlur

            half4 FragWeightedBlur(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                float2 uv = IN.texcoord;
                float2 offset = _BlitTexture_TexelSize.xy * _BlurOffset;

                float2 uv0 = uv + float2(-offset.x, -offset.y);
                float2 uv1 = uv + float2( offset.x, -offset.y);
                float2 uv2 = uv + float2(-offset.x,  offset.y);
                float2 uv3 = uv + float2( offset.x,  offset.y);

                half3 sum = 0;
                sum += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv0).rgb
                     * SAMPLE_TEXTURE2D_X(_SelectiveBloomParamsTex, sampler_LinearClamp, uv0).rgb;
                sum += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv1).rgb
                     * SAMPLE_TEXTURE2D_X(_SelectiveBloomParamsTex, sampler_LinearClamp, uv1).rgb;
                sum += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv2).rgb
                     * SAMPLE_TEXTURE2D_X(_SelectiveBloomParamsTex, sampler_LinearClamp, uv2).rgb;
                sum += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv3).rgb
                     * SAMPLE_TEXTURE2D_X(_SelectiveBloomParamsTex, sampler_LinearClamp, uv3).rgb;
                return half4(sum * 0.25h, 1.0h);
            }
            ENDHLSL
        }

        // Pass 4: Additive composite using per-pixel surface boost factors
        Pass
        {
            Name "CompositeAddPerPixel"
            Blend One One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragCompositePerPixel

            half4 FragCompositePerPixel(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                float2 uv = IN.texcoord;

                half3 blur = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
                half3 mask = SAMPLE_TEXTURE2D_X(_SelectiveMaskTex, sampler_LinearClamp, uv).rgb;
                half3 surfaceParams = SAMPLE_TEXTURE2D_X(_SelectiveSurfaceParamsTex, sampler_LinearClamp, uv).rgb;
                return half4(blur + mask * surfaceParams, 0.0h);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
