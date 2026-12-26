#ifndef SEE_THROUGH_COMMON_INCLUDED
#define SEE_THROUGH_COMMON_INCLUDED

// Global uniforms driven by WallSeeThroughController via Shader.SetGlobal*
// Kept outside UnityPerMaterial so SRP Batcher compatibility is preserved.
float _SeeThroughEnabled;
float _SeeThroughMainCamOnly;
float3 _SeeThroughCamPos;
float3 _SeeThroughCamForward;
float4 _SeeThroughScreenCenter; // xy = viewport center (0.5, 0.5), z = unused, w = maxFadeDepth
float4 _SeeThroughParams;       // x = innerRadius, y = outerRadius, z = depthFadeWidth, w = minOpacity
float _SeeThroughDitherScale;

// Interleaved Gradient Noise (IGN) for stable, visually smooth dithered cutout
float SeeThroughIGN(float2 pixelPos)
{
    float2 scaled = floor(pixelPos / max(_SeeThroughDitherScale, 1.0));
    return frac(52.9829189 * frac(dot(scaled, float2(0.06711056, 0.00583715))));
}

float ComputeSeeThroughOpacity(float3 posWS, float4 positionCS, float materialFactor)
{
    if (_SeeThroughEnabled <= 0.001 || materialFactor <= 0.5)
        return 1.0;

    if (_SeeThroughMainCamOnly > 0.5)
    {
        float3 camDelta = _WorldSpaceCameraPos - _SeeThroughCamPos;
        if (dot(camDelta, camDelta) > 0.01)
            return 1.0;
    }

    float viewDepth = dot(posWS - _SeeThroughCamPos, _SeeThroughCamForward);
    if (viewDepth <= 0.0)
        return 1.0;

    float maxFadeDepth = _SeeThroughScreenCenter.w;
    float depthFadeWidth = max(_SeeThroughParams.z, 0.001);
    float depthMask = 1.0 - smoothstep(maxFadeDepth - depthFadeWidth, maxFadeDepth, viewDepth);
    if (depthMask <= 0.001)
        return 1.0;

    float2 screenUV = positionCS.xy / max(_ScaledScreenParams.xy, float2(1.0, 1.0));
    float2 delta = screenUV - _SeeThroughScreenCenter.xy;
    delta.x *= (_ScaledScreenParams.x / max(_ScaledScreenParams.y, 1.0));
    float dist = length(delta);

    float innerR = _SeeThroughParams.x;
    float outerR = max(_SeeThroughParams.y, innerR + 0.001);
    float radialFade = 1.0 - smoothstep(innerR, outerR, dist);

    return lerp(1.0, _SeeThroughParams.w, radialFade * depthMask * _SeeThroughEnabled);
}

void ApplySeeThroughClip(float3 posWS, float4 positionCS, float materialFactor)
{
    float opacity = ComputeSeeThroughOpacity(posWS, positionCS, materialFactor);
    if (opacity >= 0.999)
        return;

    if (opacity <= 0.001)
        clip(-1.0);
    else
        clip(opacity - SeeThroughIGN(positionCS.xy));
}

#endif // SEE_THROUGH_COMMON_INCLUDED
