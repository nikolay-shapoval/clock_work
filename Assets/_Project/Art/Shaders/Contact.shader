Shader "The Last Minute/Contact"
{
    Properties
    {
        _Ink("Shadow",Color) = (.055,.018,.009,.68)
        _Width("Hardness",Range(0,.98)) = .38
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-90" "RenderType"="Transparent"}
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Ink;
                half _Width;
            CBUFFER_END
            struct V { float4 pos : SV_POSITION; float2 disk : TEXCOORD0; };
            V Vert(float3 p : POSITION)
            {
                V o;
                o.pos = TransformObjectToHClip(p);
                o.disk = p.xz;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float mask = 1 - smoothstep(_Width,1.,length(i.disk));
                return half4(_Ink.rgb,_Ink.a*mask);
            }
            ENDHLSL
        }
    }
}
