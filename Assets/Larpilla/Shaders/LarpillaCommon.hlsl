#ifndef LARPILLA_COMMON_INCLUDED
#define LARPILLA_COMMON_INCLUDED
// Shared look: distance haze that glows toward the sun, one filmic curve, one light encoding.
// Set per map by MapAtmosphere. Everything here is cheap enough for Quest 2 at 72 Hz.

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"

half4 _LarpFog;        // rgb haze colour, a density per metre
half4 _LarpFogSun;     // rgb glow colour, a strength
float4 _LarpSun;       // xyz direction toward the sun
half4 _LarpSkyTop, _LarpSkyLow;
half4 _LarpDay;        // rgb what is left of the baked daylight: white at noon, blue at night

// Moving things shade the baked world where the hardware allows it. Off, this costs nothing.
#if defined(LARP_SHADOWS)
#define _MAIN_LIGHT_SHADOWS 1
#define _SHADOWS_SOFT 1
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
half _LarpShadow; // how dark a shadow may get in this map
half LarpShadow(float3 positionWS)
{
    half lit = MainLightRealtimeShadow(TransformWorldToShadowCoord(positionWS));
    return 1 - (1 - lerp(lit, 1, GetMainLightShadowFade(positionWS))) * _LarpShadow;
}
#else
half LarpShadow(float3 positionWS) { return 1; }
#endif

// Light and tints are stored square-rooted, which keeps dark corners smooth in 8 bits.
half3 LarpDecode(half3 c, half range) { return c * c * range; }

half3 LarpHaze(half3 colour, float3 positionWS)
{
    float3 v = positionWS - GetCameraPositionWS();
    float d = length(v);
    half glow = saturate(dot(v / max(d, 1e-3), _LarpSun.xyz) * 1.111 - 0.111);
    half3 haze = lerp(_LarpFog.rgb, _LarpFogSun.rgb, glow * glow * glow * _LarpFogSun.a);
    return lerp(haze, colour, exp(-d * _LarpFog.a));
}

// A soft shoulder and no toe: bright colours never clip and shadows stay readable. Runs in the shader so Quest needs no post-processing pass.
half3 LarpFilm(half3 x) { return 1 - exp(-1.7 * max(x, 0)); }

half4 LarpFinish(half3 colour, float3 positionWS) { return half4(LarpFilm(LarpHaze(colour, positionWS)), 1); }

// Light arriving at a moving object, sampled on the CPU from the map's light volume: one colour per axis direction.
half3 LarpAmbientCube(half4 cube[6], half3 n)
{
    half3 w = n * n;
    half3 x = n.x > 0 ? cube[0].rgb : cube[1].rgb;
    half3 y = n.y > 0 ? cube[2].rgb : cube[3].rgb;
    half3 z = n.z > 0 ? cube[4].rgb : cube[5].rgb;
    return x * w.x + y * w.y + z * w.z;
}

half3 LarpUnpackNormal(half2 xy, half3 t, half3 b, half3 n, half strength)
{
    half2 p = (xy * 2 - 1) * strength;
    return normalize(t * p.x + b * p.y + n * sqrt(saturate(1 - dot(p, p))));
}
#endif
