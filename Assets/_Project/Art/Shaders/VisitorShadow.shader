Shader "The Last Minute/Visitor shadow"
{
    Properties { _StreetPlane ("Outside face of the wall", Float) = 5.94 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Stillness.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _StreetPlane;
            CBUFFER_END
            struct V { float4 position : SV_POSITION; float3 world : TEXCOORD0; };
            V Vert(float3 p : POSITION)
            {
                V o;
                float3 w = TransformObjectToWorld(p);
                o.position = TransformWorldToHClip(w);
                o.world = w;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                // Keep the entire figure nearly black against the snowy exterior.
                // A faint height gradient adds colour without revealing facial features.
                clip(i.world.z-_StreetPlane);
                half f = smoothstep(3.35,7.2,i.world.y);
                half3 ink = lerp(half3(.00035,.00055,.0009),half3(.0008,.0012,.0019), f);
                return half4(Stillness(ink,GetNormalizedScreenSpaceUV(i.position)),1);
            }
            ENDHLSL
        }
    }
}
