Shader "The Last Minute/Receiver"
{
    Properties
    {
        _Programme("Video", 2D) = "black" {}
        _StationLogo("Network", 2D) = "white" {}
        _HasLogo("Station bug", Float) = 0
        _Power("Power", Float) = 0
        _Collapse("Afterglow", Float) = 0
        _Clock("Receiver clock", Float) = 0
        _Signal("Interference", Float) = .43
        _Tuning("Snow", Range(0,1)) = 1
        _Volume("On-screen level", Float) = -1
        _Aspect("Source aspect / CRT aspect", Float) = 1
        _Controls("Grain lines glass split", Vector) = (1,1,1,1)
        _Glitches("Tear roll ripple sync", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Stillness.hlsl"
            TEXTURE2D(_Programme); SAMPLER(sampler_Programme);
            TEXTURE2D(_StationLogo); SAMPLER(sampler_StationLogo);
            CBUFFER_START(UnityPerMaterial)
                float4 _Controls, _Glitches;
                float _Clock, _Signal, _Tuning, _Power, _Collapse, _HasLogo, _Volume, _Aspect;
            CBUFFER_END
            struct V { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; };
            V Vert(float3 p:POSITION,float2 uv:TEXCOORD0)
            {
                V v;
                v.clip = TransformObjectToHClip(p);
                v.uv = uv;
                return v;
            }
            float hash(float2 p)
            {
                float3 n = frac(float3(p.xyx)*float3(.1031,.11369,.13787));
                n += dot(n,n.yzx + 19.19);
                return frac((n.x+n.y)*n.z);
            }
            half4 Frag(V i):SV_Target
            {
                float2 d = i.uv*2-1;
                float r = dot(d,d);
                float2 uv = d * (.483 + .012*r*_Controls.z) + .5;
                float2 frame = abs(d) - float2(.875,.835);
                float inset = length(max(frame,0)) + min(max(frame.x,frame.y),0);
                float edge = 1-smoothstep(.121,.15,inset);
                half3 glass = half3(.012,.021,.022) * (1.14-.35*r);
                float reflection = 1-smoothstep(.03,.13,abs(dot(uv,float2(.94,-.38))+.09));
                glass += half3(.054,.066,.071)*reflection*smoothstep(.25,1,uv.y);
                if (_Power < .5)
                {
                    float phosphorLine = exp(-abs(d.y)*lerp(240,25,_Collapse));
                    float beam = saturate((_Collapse*2-abs(d.x))*8)*phosphorLine*_Collapse*4;
                    return half4(Stillness((glass+beam)*edge,GetNormalizedScreenSpaceUV(i.clip)),1);
                }

                // A fixed input clock also freezes snow, line sync and vertical roll.
                float tick = floor(_Clock*25);
                float band = floor(uv.y*217);
                float fuzz = hash(floor(uv*float2(458,333))+float2(40,63)*tick);
                float wobble = hash(float2(tick,band))-.5;
                float tear = hash(float2(floor(tick*.5),14));
                float lost = step(1-(.0007+.045*_Signal*_Signal)*_Glitches.w,tear);
                float sync = (1-smoothstep(.01,.12,abs(uv.y-frac(_Clock*.57))));
                float lineRoll = smoothstep(.7,1,cos(6.283*(uv.y+_Clock*.23))) * _Glitches.y;
                float wob = _Signal * _Glitches.x;
                uv.x += (.0017*sin(uv.y*23+_Clock*7.7) + .009*wobble +
                        .033*sync*sync*sin(_Clock*9.3) + .087*lost*wobble) * wob;
                uv.y = frac(uv.y + .0013*sin(tick*1.7)*wob + .123*lost*_Signal);
                float aspect = max(.01,_Aspect);
                uv = (uv-.5)*float2(max(1,1/aspect),max(1,aspect))+.5;
                float2 chroma = float2((.0007+.0055*_Signal)*_Controls.w*(1+.38*r),0);
                half3 rgb = half3(SAMPLE_TEXTURE2D(_Programme,sampler_Programme,uv+chroma).r,
                                  SAMPLE_TEXTURE2D(_Programme,sampler_Programme,uv).g,
                                  SAMPLE_TEXTURE2D(_Programme,sampler_Programme,uv-chroma).b);
                rgb *= step(max(abs(uv.x-.5),abs(uv.y-.5)),.5);
                if (_HasLogo > .5)
                {
                    float2 p = (i.uv-float2(.762,.75)) / float2(.163,.19);
                    half4 logo = SAMPLE_TEXTURE2D(_StationLogo,sampler_StationLogo,p);
                    rgb = lerp(rgb,logo.rgb,logo.a*step(max(abs(p.x-.5),abs(p.y-.5)),.5));
                }
                float grain = saturate(_Tuning+lost*.68+(.014+.125*_Signal*_Signal)*_Controls.x);
                half3 col = lerp(rgb*1.08,half3(.85,.96,1.05)*fuzz*fuzz*.83,grain);
                float ripple = sin(6.283*i.uv.y*126)*.065*_Controls.y;
                col *= 1 + ripple - _Signal*.27*lineRoll + .076*_Glitches.z*_Signal*(hash(float2(tick,72))-.5);
                col *= 1-.22*r;
                if (_Volume >= 0 && abs(i.uv.y-.143)<.069 && abs(i.uv.x-.5)<.398)
                {
                    float bars = (i.uv.x-.14)/.72;
                    bool lit = bars > 0 && bars < 1 && frac(bars*18) < .75 && abs(i.uv.y-.143)<.036;
                    col = lit ? (bars < _Volume ? half3(.36,1,.48) : half3(.064,.168,.08)) : col*.18;
                }
                return half4(Stillness((max(.0,col)+glass)*edge,GetNormalizedScreenSpaceUV(i.clip)),1);
            }
            ENDHLSL
        }
    }
}
