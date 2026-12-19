Shader "The Last Minute/Squall"
{
    Properties
    {
        _Plane ("Snow field", Float) = 0
        _StormTime ("Time", Float) = 0
        _Opacity ("Visibility", Float) = 1
        _VisitorPresence ("Visitor behind pane", Float) = 0
        _VisitorHead ("Head on glass", Vector) = (0,0,1,1)
        _VisitorCoat ("Coat on glass", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Stillness.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Plane, _StormTime, _Opacity;
                float _VisitorPresence;
                float4 _VisitorHead, _VisitorCoat;
            CBUFFER_END
            struct V { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; };
            V Vert(float3 p : POSITION, float2 uv : TEXCOORD0)
            {
                V o;
                float3 w = TransformObjectToWorld(p);
                o.position = TransformWorldToHClip(w);
                o.uv = uv;
                o.world = w.xy;
                return o;
            }

            float3 RandomCell(float2 cell)
            {
                float3 r = frac(cell.xyx*float3(.1031,.1030,.0973));
                r += dot(r,r.yxz+33.33);
                return frac((r.xxy+r.yxx)*r.zyx);
            }

            float Flurries(float2 p, float travel, float density, float size, float stretch)
            {
                // Project the wind into the plane. Keep each soft streak inside
                // its cell, even at peak wind and on a low resolution display.
                float2 along = float2(.941,.337);
                float2 q = float2(dot(p,along),dot(p, float2(-along.y,along.x)));
                q.x += travel;
                q *= density;
                float3 rnd = RandomCell(floor(q));
                float radius = size*(.58+.51*rnd.x);
                float pad = min(.068,.48*fwidth(q.y));
                float width = radius+pad;
                float2 extent = min(float2(.37,.21),float2(radius*stretch+pad,width));
                float2 d = (frac(q)-.5-(rnd.xy-.5)*(.96-2*extent))/extent;
                float v = saturate(1-dot(d,d));
                return v*v*(.23+.77*rnd.z)*radius/width;
            }

            half4 Frag(V i) : SV_Target
            {
                bool closed = _Plane > 1.5;
                bool nearField = _Plane > .5 && !closed;
                float t = _StormTime;
                float2 p = closed ? (i.uv-.5)*float2(5.26,3.42) : i.world;
                // A shared wind front with slower eddies at street level.
                float gust = .5+.5*sin(t*1.04-.43*p.y+sin(p.x*.74+t*1.33));
                float drive = t*2.32+.52*sin(t*1.43)+.33*sin(t*.61);
                float ripple = sin(p.x*1.04+t*2.5);
                p.y += .12*ripple + .065*sin(p.y*2.72+p.x*.4+t*2.08);
                float mist = smoothstep(-.85,1.,sin(p.y*2.36-p.x*.86-t*1.42)+.47*sin(p.y*5.2+t*2.31));
                half3 colour = half3(.88,.965,1.);
                float a;
                if (nearField)
                {
                    float snow = Flurries(p,drive*1.46,1.94,.09,2.1+gust);
                    float2 eddy = float2(.13*p.y,.105*p.x+.13*ripple);
                    float closeSnow = Flurries(p+eddy+6.5,drive*1.86,1.12,.104,2.4+gust);
                    a = (.52*snow+.43*closeSnow+.016*mist*gust)*(.64+.36*gust);
                }
                else if (closed)
                {
                    // Soft streaks refracted by the original reeded pane.
                    float edge = smoothstep(.34,.51,max(abs(i.uv.x-.5),abs(i.uv.y-.5)));
                    float blur = Flurries(p+7.61,drive*.93,2.1,.145,2.);
                    a = .065+.15*gust+.074*mist+.10*edge+.36*blur;
                    colour = half3(.43,.64,.78);
                    // Reeded glass diffuses the person standing just outside.
                    float2 pane = i.uv-.5;
                    pane.x += .006*sin(pane.x*178);
                    float head = 1-smoothstep(.74,1.25,length((pane-_VisitorHead.xy)/_VisitorHead.zw));
                    float coat = 1-smoothstep(.69,1.18,length((pane-_VisitorCoat.xy)/_VisitorCoat.zw));
                    float visitor = max(head,coat)*_VisitorPresence;
                    colour = lerp(colour,half3(.12,.19,.23),visitor*.83);
                    a = lerp(a,.61,visitor);
                }
                else
                {
                    float snow = Flurries(p,drive*1.27,1.73,.095,2.5+gust);
                    float drift = Flurries(p+19.7,drive,3.37,.112,2.2+gust);
                    float dust = Flurries(p+35.5,drive*.63,5.84,.124,2.+gust);
                    float fog = .7+.13*gust+.087*mist;
                    colour = lerp(half3(.25,.404,.51),half3(.72,.854,.894),
                        saturate(.13+.47*gust+.19*mist+.21*smoothstep(3.3,7.3,i.world.y)));
                    float glint = saturate(snow+drift+dust*.75);
                    colour = lerp(colour,half3(1.,1.,1.),glint);
                    a = lerp(fog,1,glint);
                }
                return half4(Stillness(colour,GetNormalizedScreenSpaceUV(i.position)),saturate(a*_Opacity));
            }
            ENDHLSL
        }
    }
}
