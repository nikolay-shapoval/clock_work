#ifndef TLM_CONTACT_LIGHT
#define TLM_CONTACT_LIGHT

// A passing reflection clipped by the actual metal or crystal. Positions and
// directions are in world space so the band is continuous across separate teeth.
half ContactLight(float3 world)
{
    half intensity = 0;
    UNITY_BRANCH if (_ContactOrigin.w > 0)
    {
        float x = dot(world - _ContactOrigin.xyz, _ContactSweep.xyz) - _ContactSweep.w;
        float glint = 1 - smoothstep(.014,.073,abs(x));
        float bounce = 1 - smoothstep(.014,.37,abs(x));
        float edge = 1 - smoothstep(.008,.04,abs(x+.19));
        intensity = (glint*.76 + bounce*.34 + edge*.25)*_ContactOrigin.w;
    }
    return intensity;
}
#endif
