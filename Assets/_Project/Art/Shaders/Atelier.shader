Shader "The Last Minute/Atelier"
{
    Properties
    {
        [HideInInspector]_ContactOrigin("Contact origin",Vector) = (0,0,0,0)
        [HideInInspector]_ContactSweep("Reflection",Vector) = (0,0,0,0)
        _BaseColor("Substrate", Color) = (1,1,1,1)
        _SurfaceMap("Wear, roughness and relief", 2D) = "gray" {}
        _Scale("Grain scale", Float) = 1
        _Wear("Colour variation", Float) = .3
        _Relief("Relief", Float) = .18
        _Metallic("Metal", Range(0,1)) = 0
        _Smoothness("Polish", Range(0,1)) = .3
        _Highlight("Handling", Float) = 0
        [HDR]_EmissionColor("Luminous paint", Color) = (0,0,0,0)
        [HideInInspector]_BaseMap("Albedo", 2D) = "white" {}
        [HideInInspector]_Cull("Cull", Float) = 2
        [HideInInspector]_ZWrite("Write depth", Float) = 1
        [HideInInspector]_Cutoff("Cutoff", Float) = .5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Workshop"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Stillness.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_SurfaceMap);
            SAMPLER(sampler_SurfaceMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _EmissionColor;
                float _Metallic, _Smoothness, _Highlight, _Relief;
                float _Scale, _Wear;
                float4 _ContactOrigin, _ContactSweep;
            CBUFFER_END
            #include "ContactLight.hlsl"
            float _TLMDeskLampDim;
            static const float3 DeskLampPosition = float3(3.046,1.60,2.076);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 grain : TEXCOORD2;
                half3 tangent : TEXCOORD3;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings o;
                o.world = TransformObjectToWorld(input.positionOS.xyz);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(input.normalOS);
                float3 normal = abs(input.normalOS);
                float3 p = input.positionOS.xyz;
                float3 horizontal = normal.x > .72 ? float3(0,0,1) : float3(1,0,0);
                o.grain = float2(dot(horizontal,p),normal.y > .6 ? p.z : p.y) * _Scale;
                o.tangent = TransformObjectToWorldDir(horizontal);
                return o;
            }

            // The two broad windows and the lamp give moving metal edges distinct
            // reflections without a reflection probe or a second scene render.
            half3 ReflectedRoom(float3 r, float3 p, half polish)
            {
                half3 room = half3(.058,.040,.033);
                room += half3(.31,.262,.196)*saturate(r.y*.93+.21);
                float2 panes = float2(r.x + .25 - .06*p.x, r.z - .36 + .056*p.z);
                float edge = .036 + .25*(1-polish);
                float window = (1-smoothstep(.21-edge,.21+edge,abs(panes.x)))
                    * (1-smoothstep(.42-edge,.42+edge,abs(panes.y))) * saturate(r.y*5);
                float mullion = smoothstep(0,.012+edge, abs(panes.x+.02));
                room += half3(1.24,1.31,1.40)*window*(mullion*.8+.2);
                float3 bulb = normalize(DeskLampPosition-p);
                float rim = saturate(dot(r,bulb));
                room += half3(5.1,3.8,2.15)*pow(rim,14+78*polish)*(1-saturate(_TLMDeskLampDim));
                float streak = 1-smoothstep(0,.045+edge,abs(r.x-.52+.18*r.z));
                room += half3(1.24,.96,.68)*streak*saturate(r.y+.33);
                room += half3(.25,.11,.045)*saturate(-r.y);
                return room;
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                half4 map = SAMPLE_TEXTURE2D(_SurfaceMap,sampler_SurfaceMap,i.grain);
                float3 view = SafeNormalize(GetCameraPositionWS()-i.world);
                half3 tangent = normalize(i.tangent);
                half3 n = normalize(i.normal + _Relief * ((map.b-.5)*tangent + (map.a-.5)*cross(tangent,i.normal)));
                half3 base = _BaseColor.rgb * max(.1,1+(map.r-.5)*_Wear);
                half metal = _Metallic;
                half polish = saturate(_Smoothness + (map.g-.5)*.48);
                float3 p = i.world;
                Light sun = GetMainLight(TransformWorldToShadowCoord(p));
                half shadow = sun.shadowAttenuation;
                float stripe = p.x - .765*p.z + p.y*.89;
                float lightCut = 1.23 - 1.09*smoothstep(1.04,3.48,abs(stripe+1.71));
                lightCut *= .29+.71*smoothstep(.087,.413,abs(stripe+2.92));
                lightCut *= .41+.59*smoothstep(.12,.42,abs(p.z+.26*p.x-2.38));
                lightCut *= 1-.81*smoothstep(2.52,4.18,p.z);
                lightCut *= .43+.57*smoothstep(.04,.33,abs(stripe+.911));
                float2 uv = GetNormalizedScreenSpaceUV(i.clip);
                half occ = GetScreenSpaceAmbientOcclusion(uv).indirectAmbientOcclusion;
                half diffuse = saturate(dot(n,sun.direction));
                float3 lampVector = DeskLampPosition-p;
                float3 lamp = normalize(lampVector);
                // Broad shaded beam aimed at the work mat and retaining tray.
                half beam = smoothstep(.24,.91,dot(-lamp,normalize(float3(-.72,-.72,-.46))));
                half falloff = (24.0 / (3.6+dot(lampVector,lampVector))) * (.16+.84*beam);
                half shade = shadow*lightCut;
                half3 ambient = lerp(half3(.14,.081,.061),half3(.224,.216,.239),n.y*.5+.5);
                half3 lampColour = half3(1,.72,.42)*falloff*(1-saturate(_TLMDeskLampDim));
                half3 lighting = ambient*occ + sun.color*diffuse*shade
                                + lampColour*saturate(dot(n,lamp))*(.38+.62*shadow);
                half3 colour = base*lighting*(1-metal*.73);
                half3 reflection = reflect(-view,n);
                half gloss = pow(saturate(dot(reflection,sun.direction)),16+245*polish*polish);
                half lampSpec = pow(saturate(dot(reflection,lamp)),8+126*polish*polish);
                half facing = saturate(dot(view,n));
                half grazing = pow(1-facing,4);
                half3 tint = lerp(half3(.038,.038,.038),base,metal);
                tint = lerp(tint,half3(1,.89,.7),grazing*.58);
                half3 environment = ReflectedRoom(reflection,p,polish);
                half3 specular = environment*(.2+.88*polish)*(.58+.42*shadow);
                specular += sun.color * shade * gloss * (1+polish*6);
                specular += lampColour * lampSpec * 2.2;
                colour += tint * specular * occ * (.12+polish*1.08);
                colour *= lerp(.42,1.,occ);
                float3 lights = float3(.022,.019,.011)*lightCut*saturate(.39+p.y*.3);
                colour += lights + _EmissionColor.rgb;
                colour += half3(1,.79,.51)*ContactLight(i.world)*(.55+.45*polish);
                colour += _Highlight * (half3(.12,.07,.013) + half3(.7,.41,.07)*grazing);
                // Gentle fall-off towards the corners of the bench.
                float2 d = uv*2-1;
                colour *= 1 - .41*smoothstep(.22,1.72,dot(d,d));
                colour = max(0,colour);
                if (_TLMStillness <= 0) return half4(colour,1);
                half glow = .18*_TLMCatchBeat.y+.28*_TLMCatchBeat.z;
                half3 lit = colour*(1.71+glow)+base*(.073+.046*glow);
                lit += half3(1,.54,.11)*grazing*(.17+.28*glow);
                return half4(lerp(Stillness(colour,uv),lit,CaseLight(i.world)),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
