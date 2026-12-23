Shader "Custom/ParallelBlockerDepth"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }

        Pass
        {
            Name "BlockerDepth"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float3 _ProjOrigin;
            float3 _ProjForward;
            float _ProjMaxDist;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float linearDepth : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.linearDepth = dot(posWS - _ProjOrigin, _ProjForward) / max(_ProjMaxDist, 0.0001);
                return OUT;
            }

            float4 frag(Varyings IN) : SV_Target
            {
                float d = saturate(IN.linearDepth);
                return float4(d, d, d, 1.0);
            }
            ENDHLSL
        }
    }
}