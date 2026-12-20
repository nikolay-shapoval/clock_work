Shader "The Last Minute/Suspended seconds"
{
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../Art/Shaders/Stillness.hlsl"

            struct V { float4 clip : SV_POSITION; float2 dial : TEXCOORD0; };
            V Vert(float3 v : POSITION)
            {
                V o;
                o.clip = TransformObjectToHClip(v);
                o.dial = v.xz;
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                float t = _TLMCatchBeat.x;
                float beat = _TLMCatchBeat.y;
                float held = _TLMCatchBeat.z;
                float arrive = _TLMCatchBeat.w;
                float radius = 1.115 + .076*(1-arrive) - .036*held + .016*beat;
                float r = length(i.dial);
                float x = r-radius;
                float aa = max(.002,fwidth(r)*.66);
                clip(.31-abs(x));

                // A gold hairline drains clockwise. The moving point and the
                // engraved minute divisions sit parallel to the dial itself.
                float angle = atan2(i.dial.x,i.dial.y);
                float turn = frac(angle / TWO_PI + 1);
                // Leave room for the crown so it never hides the final beat.
                float sweep = lerp(.031,.969,t);
                float2 tip = float2(sin(sweep*TWO_PI),cos(sweep*TWO_PI))*radius;
                float head = length(i.dial-tip);
                float trail = frac(sweep-turn);
                float full = smoothstep(-aa*.21,aa*.21,turn-sweep);
                float reveal = 1-smoothstep(.467,.475,abs(turn-.5));
                float mark = abs(frac(turn*60+.5)-.5)*.117;
                float major = 1-smoothstep(.04,.09,abs(frac(turn*12+.5)-.5));
                float hairline = 1-smoothstep(.009-aa,.009+aa,abs(x));
                float cut = 1-smoothstep(.005+.003*major-aa,.005+.003*major+aa,mark);
                float ticks = cut*smoothstep(.021-aa,.021+aa,x)*(1-smoothstep(.056+.038*major-aa,.056+.038*major+aa,x));
                float glint = 1-smoothstep(.019,.034+aa,head);
                float wake = (1-smoothstep(0,.067,trail))*(1-smoothstep(.008,.025,abs(x)));
                float fire = saturate(.62*beat+.66*smoothstep(.53,1,t));
                half3 gold = lerp(half3(1,.75,.32),half3(1,.38,.085),fire);
                gold = lerp(gold,half3(1,.91,.60),held*.72);
                float shine = .38*(1-smoothstep(0,.126,head)) + .22*(1-smoothstep(.0,.064,abs(x)))*full;
                float rim = max(hairline*(.17+.83*full),ticks*(.14+.72*full)*(.77+.23*major));
                float backing = .36*(1-smoothstep(.012,.036,abs(x)));
                float aura = (.065+.12*beat+.055*held)*(1-smoothstep(.0,.23,abs(x)));
                float light = saturate(rim+shine+aura+wake+glint);
                half3 colour = lerp(half3(.057,.025,.01),gold,saturate(light*1.48));
                colour = lerp(colour,half3(1,.98,.85),saturate(glint+.65*wake));
                return half4(colour,max(backing,light)*max(reveal,glint)*(.31+.69*arrive));
            }
            ENDHLSL
        }
    }
}
