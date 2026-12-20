Shader "The Last Minute/Optical Glass"
{
    Properties
    {
        [HideInInspector]_ContactOrigin("Contact origin",Vector) = (0,0,0,0)
        [HideInInspector]_ContactSweep("Reflection",Vector) = (0,0,0,0)
        _Power("Magnification", Range(1,2)) = 1
        _Tint("Glass",Color) = (.62,.75,.77,1)
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent"}
        Pass
        {
            ZWrite Off
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Power;
                half4 _Tint;
                float4 _ContactOrigin, _ContactSweep;
            CBUFFER_END
            #include "ContactLight.hlsl"
            #include "Stillness.hlsl"
            struct V { float4 pos : SV_POSITION; float2 disk : TEXCOORD0; float2 middle : TEXCOORD1; float drift : TEXCOORD2; float3 world : TEXCOORD3; };
            V Vert(float3 v: POSITION)
            {
                V o;
                o.pos = TransformObjectToHClip(v);
                o.disk = v.xz;
                o.world = TransformObjectToWorld(v);
                float3 middle = TransformObjectToWorld(float3(0,0,0));
                float4 centre = ComputeScreenPos(TransformWorldToHClip(middle));
                o.middle = centre.xy/centre.w;
                float3 eye = normalize(GetCameraPositionWS()-middle);
                o.drift = eye.z + eye.x*.54;
                return o;
            }
            half4 Frag(V input) : SV_Target
            {
                float2 screen = GetNormalizedScreenSpaceUV(input.pos);
                float r = dot(input.disk,input.disk);
                float2 refracted = input.middle+(screen-input.middle)*(1./_Power + r*.019);
                // URP uses a point sampler for its full-resolution opaque copy.
                // Sample it linearly so the optical enlargement has smooth detail.
                float2 uv = ClampAndScaleUVForBilinear(UnityStereoTransformScreenSpaceTex(refracted),
                    _CameraOpaqueTexture_TexelSize.xy);
                half3 surface = SAMPLE_TEXTURE2D_X(_CameraOpaqueTexture,sampler_LinearClamp,uv).rgb;
                float streak = input.disk.x - .42*input.disk.y + .37*input.drift;
                float shine = .13*(1-smoothstep(.074,.26,abs(streak+.43)));
                shine += .18*(1-smoothstep(.012,.07,abs(streak+.68)));
                shine += .08*smoothstep(.64,1,r);
                float edge = 1.-.15*smoothstep(.76,.999,r);
                if (_Power < 1.01)
                {
                    half reflection = ContactLight(input.world);
                    UNITY_BRANCH if (_TLMStillness > 0)
                    {
                        // The reflected window travels across the curved glass
                        // as the viewer leans in. Keep the hands legible.
                        float t = _TLMCatchBeat.x;
                        float band = input.disk.x - .37*input.disk.y + 1.18
                            - 2.71*t - .19*_TLMCatchBeat.z;
                        float pane = 1-smoothstep(.03,.24,abs(band));
                        float edgeLight = 1-smoothstep(.0,.046,abs(band+.275));
                        float rim = smoothstep(.58,.98,r);
                        reflection += CaseLight(input.world)*(.36*pane+.44*edgeLight+
                            rim*(.20*_TLMCatchBeat.y+.29*_TLMCatchBeat.z));
                    }
                    return half4(_Tint.rgb*1.6 + reflection*half3(.94,.99,1), saturate(shine*.67+.013+reflection*.39));
                }
                return half4(surface*edge*half3(.97,.997,1.07)+_Tint.rgb*shine,1);
            }
            ENDHLSL
        }
    }
}
