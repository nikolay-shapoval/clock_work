Shader "The Last Minute/Lamp Glow"
{
    Properties {_Tint("Colour",Color) = (1,.7,.22,.33)}
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+45" "RenderType"="Transparent"}
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct V {float4 pos : SV_POSITION; half2 disk : TEXCOORD0;};
            V Vert(float3 p : POSITION)
            {
                V o;
                o.pos = TransformObjectToHClip(p);
                o.disk = p.xz;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float d = saturate(1-length(i.disk));
                return half4(_Tint.rgb,d*d*_Tint.a);
            }
            ENDHLSL
        }
    }
}
