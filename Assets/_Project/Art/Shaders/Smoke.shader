Shader "The Last Minute/Smoke"
{
    Properties
    {
        _Age("Drift", Float) = 0
        _Dissolve("Dissipation", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+50" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Stillness.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Age, _Dissolve;
            CBUFFER_END

            struct V { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            V Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                V o;
                o.clip = TransformObjectToHClip(positionOS);
                o.uv = uv;
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                // Both strands share a draft. The last curl rises off the cold tip.
                float h = i.uv.y;
                float air = h * 12 - _Age * 1.63;
                float x = i.uv.x - .5 + h * (.149 * sin(air) + .115 * sin(h*8-_Age*.79));
                float curl = h * (.092*sin(air*2.35) + .044*sin(h*28-_Age*3));
                float width = .013 + .081*h + .015*h*sin(air*2);
                float2 d = float2(x + curl, x - curl*.71) / float2(width,width*1.7);
                float2 threads = exp2(-d*d);
                float alpha = dot(threads,float2(.28,.155)) * (1-smoothstep(.04,1,h));
                alpha *= 1 + .21*sin(air*2.1) + .18*sin(air*1.4);
                alpha *= smoothstep(_Dissolve*1.2-.15,_Dissolve*1.2,h);
                return half4(Stillness(half3(.66,.65,.59),GetNormalizedScreenSpaceUV(i.clip)),alpha);
            }
            ENDHLSL
        }
    }
}
