Shader "The Last Minute/Dust"
{
    Properties {_Strength("Light",Float) = 1}
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+80" "RenderType"="Transparent"}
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
                half _Strength;
            CBUFFER_END
            struct Attributes {float3 p : POSITION; float2 uv : TEXCOORD0; float4 tint : COLOR;};
            struct V {float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half energy : TEXCOORD1;};
            V Vert(Attributes input)
            {
                V o;
                float3 p = TransformObjectToWorld(input.p);
                o.pos = TransformWorldToHClip(p);
                o.uv = input.uv * 2 - 1;
                float bar = p.x-.56*p.z + 1.1*p.y;
                float d = length(p - GetCameraPositionWS());
                o.energy = input.tint.a * smoothstep(1.15,2.45,d) * (.13+.63*(1-smoothstep(0,2.3,abs(bar))));
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float r = saturate(1 - dot(i.uv,i.uv));
                return half4(1,.78,.4,i.energy*r*r*_Strength);
            }
            ENDHLSL
        }
    }
}
