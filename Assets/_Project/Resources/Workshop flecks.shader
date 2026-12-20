Shader "The Last Minute/Workshop flecks"
{
    Properties
    {
        _Sheet("Local dust flipbook",2D) = "white" {}
        _Drawn("Use flipbook",Float) = 0
        _Wood("Cut fibre",Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+30" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../Art/Shaders/Stillness.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Drawn, _Wood;
            CBUFFER_END
            TEXTURE2D(_Sheet);
            SAMPLER(sampler_Sheet);
            float _TLMDeskLampDim;
            struct V { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; half4 tint : COLOR; };
            V Vert(float3 p : POSITION, float2 uv : TEXCOORD0, half4 tint : COLOR)
            {
                V o;
                o.clip = TransformObjectToHClip(p);
                o.uv = uv;
                o.tint = tint;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half4 c = i.tint;
                float2 p = i.uv * 2 - 1;
                if (_Drawn > .5)
                    c.a *= SAMPLE_TEXTURE2D(_Sheet,sampler_Sheet,i.uv).a;
                else if (_Wood > .5)
                {
                    float edge = abs(p.y + .22*p.x*p.x) + .58*abs(p.x+.27);
                    c.a *= 1 - smoothstep(.47,.98,edge);
                    c.rgb *= (.86 - .34*p.y) * (1 - .39*_TLMDeskLampDim);
                }
                else
                {
                    half r = saturate(1 - dot(p,p));
                    c.a *= r*r;
                }
                return half4(Stillness(c.rgb,GetNormalizedScreenSpaceUV(i.clip)),c.a);
            }
            ENDHLSL
        }
    }
}
