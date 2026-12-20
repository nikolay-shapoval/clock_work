#ifndef TLM_STILLNESS_INCLUDED
#define TLM_STILLNESS_INCLUDED
// Shared by the bench and the tube. No second colour buffer or URP volume
// variants are needed for the short pause, even on a stripped WebGL player.
float _TLMStillness;
half3 Stillness(half3 colour, float2 uv)
{
    if (_TLMStillness <= 0) return colour;
    half light = dot(colour, half3(.213,.715,.072));
    float2 d = uv * 2 - 1;
    half edge = 1 - .52 * smoothstep(.18,1.58,dot(d,d));
    half3 still = lerp(colour, light.xxx, .48) * half3(.81,.928,1.04) * edge;
    return lerp(colour, still, _TLMStillness);
}
#endif
