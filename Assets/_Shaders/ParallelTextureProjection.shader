Shader "Custom/ParallelTextureProjection"
{
    Properties
    {
        _SourceTex ("Source Texture", 2D) = "white" {}
        _Color ("Tint Color", Color) = (1, 1, 1, 1)
        _Intensity ("Intensity", Float) = 1.0
        _DepthBias ("Depth Bias", Float) = 0.005
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "ParallelProjection"
            Tags { "LightMode" = "UniversalForward" }

            // Additive: vùng sáng cộng lên tường, nhiều nguồn chiếu chồng nhau tự cộng sáng
            // Blend SrcAlpha One
            Blend DstColor One
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "SeeThroughCommon.hlsl"

            TEXTURE2D(_SourceTex);
            SAMPLER(sampler_SourceTex);

            TEXTURE2D(_ShadowDepthTex);
            SAMPLER(sampler_ShadowDepthTex);

            float4x4 _WorldToProjector;
            float3 _ProjForward;
            float2 _ProjSize;     // (Width, Height)
            float _ProjMaxDist;
            float4 _SpriteUVRect; // (scaleX, scaleY, offsetX, offsetY)
            float4 _Color;
            float _Intensity;
            float _DepthBias;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 posWS      : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(OUT.posWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                ApplySeeThroughClip(IN.posWS, IN.positionCS, 1.0);

                // Chỉ chiếu lên mặt hướng về phía nguồn sáng
                float ndotl = dot(normalize(IN.normalWS), -_ProjForward);
                if (ndotl <= 0.001) discard;

                // Đổi vị trí world sang không gian cục bộ của mặt phẳng nguồn
                float3 localP = mul(_WorldToProjector, float4(IN.posWS, 1.0)).xyz;
                float2 uv = localP.xy / _ProjSize + 0.5;
                float depth01 = localP.z / max(_ProjMaxDist, 0.0001);

                // Giới hạn đúng trong hình hộp chiếu (như Range của đèn)
                if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0 || depth01 < 0.0 || depth01 > 1.0)
                    discard;

                // Kiểm tra vật cản sáng trong ShadowDepthTex
                float blockerDepth = SAMPLE_TEXTURE2D(_ShadowDepthTex, sampler_ShadowDepthTex, uv).r;
                if (depth01 - _DepthBias > blockerDepth)
                    discard; // Bị vật cản che -> thành vùng bóng (không cộng sáng)

                float2 spriteUV = uv * _SpriteUVRect.xy + _SpriteUVRect.zw;
                half4 texCol = SAMPLE_TEXTURE2D(_SourceTex, sampler_SourceTex, spriteUV);

                // Tính cường độ theo góc chiếu (mặt nghiêng sẽ tối dần tự nhiên như đèn thật)
                // và giữ đúng độ trong suốt của Sprite + Alpha của _Color
                half lightMask = texCol.a * _Color.a * saturate(ndotl);
                half3 lightRGB = texCol.rgb * _Color.rgb * (_Intensity * lightMask);

                return half4(lightRGB, 1.0);
            }
            ENDHLSL
        }
    }
}