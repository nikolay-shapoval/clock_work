Shader "The Last Minute/Contact accent"
{
    Properties
    {
        _Sheet("Hand-drawn strokes", 2D) = "black" {}
        _Drawn("Use sheet", Float) = 0
        _Life("Time since contact", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+26" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Sheet);
            SAMPLER(sampler_Sheet);
            CBUFFER_START(UnityPerMaterial)
                float _Life, _Drawn;
            CBUFFER_END
            struct V { float4 pos : SV_POSITION; float2 tip : TEXCOORD0; };
            V Vert(float3 v : POSITION)
            {
                V o;
                o.pos = TransformObjectToHClip(v);
                o.tip = v.xz;
                return o;
            }
            half Stroke(float2 p, float slope, float lengthScale)
            {
                float y = p.y / lengthScale;
                float start = _Life*_Life*.8;
                float end = min(.94,.15+_Life*2);
                float width = .032*saturate((end-y)*3);
                float x = abs(p.x-p.y*slope);
                return (1-smoothstep(width*.5,width+.013,x))*smoothstep(start-.02,start+.04,y)*
                       (1-smoothstep(end-.05,end,y));
            }
            half4 Frag(V i) : SV_Target
            {
                half mask;
                if (_Drawn > .5)
                {
                    float frame = min(5,floor(_Life*6));
                    float2 tile = float2(fmod(frame,2),2-floor(frame*.5));
                    float2 uv = clamp(i.tip+float2(.487,.049),.019,.981);
                    mask = SAMPLE_TEXTURE2D(_Sheet,sampler_Sheet,(uv+tile)/float2(2,3)).r;
                }
                else
                {
                    mask = Stroke(i.tip,-.12,1)+Stroke(i.tip,.28,.75)+Stroke(i.tip,-.44,.42);
                }
                float core = saturate(1-length(i.tip*float2(7,6)));
                float opacity = (mask + core*core*saturate(1-3*_Life))*(1-smoothstep(.57,1,_Life));
                return half4(1.35,1.08,.67,opacity);
            }
            ENDHLSL
        }
    }
}
