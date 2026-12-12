#ifndef MONSTERS_AND_MAGIC_VFX_VALUE_NOISE_INCLUDED
#define MONSTERS_AND_MAGIC_VFX_VALUE_NOISE_INCLUDED

// Corners are ordered as (0,0), (1,0), (0,1), (1,1).
float VfxInterpolateValueNoise2D(float2 f, float4 corners)
{
    float2 weight = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(corners.x, corners.y, weight.x), lerp(corners.z, corners.w, weight.x), weight.y);
}

#endif
