#ifndef TLM_STILLNESS_INCLUDED
#define TLM_STILLNESS_INCLUDED
// Shared by the bench and the tube. No second colour buffer or URP volume
// variants are needed for the short pause, even on a stripped WebGL player.
float _TLMStillness;
float4 _TLMCatchFocus; // watch centre, world units per case radius
float4 _TLMCatchBeat;  // elapsed fraction, pulse, aim, entry
half3 Stillness(half3 colour, float2 uv)
{
    if (_TLMStillness <= 0) return colour;
    half light = dot(colour, half3(.213,.715,.072));
    float2 d = uv * 2 - 1;
    half urgency = _TLMCatchBeat.x;
    half beat = _TLMCatchBeat.y;
    half edge = 1 - (.57+.09*beat+.12*urgency)*smoothstep(.085,1.51,dot(d,d));
    half3 still = lerp(colour, light.xxx, .59) * half3(.59,.766,.894) * edge;
    still *= 1-.12*urgency-.064*beat;
    return lerp(colour, still, _TLMStillness);
}

// The suspended case stays warm in the cold room. This small volume contains
// just the flying watch, including its crown, so all of its materials agree.
half CaseLight(float3 world)
{
    float3 d = world - _TLMCatchFocus.xyz;
    float size = _TLMCatchFocus.w;
    return _TLMStillness * (1-smoothstep(2.7*size*size,3.3*size*size,dot(d,d)));
}
#endif
