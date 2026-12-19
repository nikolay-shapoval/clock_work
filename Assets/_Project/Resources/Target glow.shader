Shader "The Last Minute/Target Glow"
{
    Properties
    {
        _Tint("Glow", Color) = (1,.74,.15,1)
        _Width("Feather",Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+35" "RenderType"="Transparent" }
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
                float _Width;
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
                float distance = abs(length(i.disk)-.72)/max(.1,_Width);
                float soft = exp(-distance*distance*49);
                float core = exp(-distance*distance*570);
                float pulse = .85+.15*sin(_Time.y*4.2);
                float alpha = (soft*.21+core*.64)*pulse*_Tint.a;
                return half4(lerp(_Tint.rgb,half3(1,.92,.57),core*.5),alpha);
            }
            ENDHLSL
        }
    }
}
