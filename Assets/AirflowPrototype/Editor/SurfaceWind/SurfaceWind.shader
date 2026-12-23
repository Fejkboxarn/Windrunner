Shader "Windrunner/Studies/Surface Wind"
{
    Properties
    {
        [NoScaleOffset] _Stroke("Tapered wash, ridge, feather",2D)="black"{}
        [NoScaleOffset] _FlowMap("Direction RG",2D)="gray"{}
        [NoScaleOffset] _Noise("Low frequency breakup",2D)="white"{}
        [NoScaleOffset] _Eddy("Shear",2D)="gray"{}
        [NoScaleOffset] _Fibres("Brush texture",2D)="white"{}
        [NoScaleOffset] _Leather("Scarf dye reference",2D)="black"{}
        _Wash("Current",Color)=(.19,.78,.88,1)
        _Tip("Crest",Color)=(.90,.995,1,1)
        _Erosion("Dissolve",Range(0,1))=.34
        _FarContrast("Gameplay distance contrast",Range(0,1))=.71
        [HideInInspector] _Coordinates("Rest chart",2D)="black"{}
        [HideInInspector] _PaintMask("Region paint",2D)="white"{}
    }
    SubShader
    {
        Tags { "Queue"="Transparent+3" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Surface"
            ZTest Equal ZWrite Off Cull Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Coordinates);
            TEXTURE2D(_Stroke); SAMPLER(sampler_Stroke);
            TEXTURE2D(_FlowMap); SAMPLER(sampler_FlowMap);
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            TEXTURE2D(_Eddy); SAMPLER(sampler_Eddy);
            TEXTURE2D(_Fibres); SAMPLER(sampler_Fibres);
            TEXTURE2D(_Leather); SAMPLER(sampler_Leather);
            TEXTURE2D(_PaintMask); SAMPLER(sampler_PaintMask);
            CBUFFER_START(UnityPerMaterial)
                float4 _Weights, _Controls, _Map, _Travel, _Wash, _Tip;
                float _Erosion, _FarContrast;
            CBUFFER_END
            struct Varyings
            {
                float4 pos:SV_POSITION;
                float4 rest:TEXCOORD0;
                float4 arm:TEXCOORD1;
                float2 uv:TEXCOORD2;
            };
            Varyings Vert(float3 position:POSITION,float2 uv:TEXCOORD0,uint id:SV_VertexID)
            {
                Varyings o;
                o.pos=GetVertexPositionInputs(position).positionCS;
                uint2 texel=uint2((id&127u)*2u,id>>7);
                o.rest=LOAD_TEXTURE2D(_Coordinates,texel);
                o.arm=LOAD_TEXTURE2D(_Coordinates,texel+uint2(1,0));
                o.uv=uv;
                return o;
            }

            // Evaluate in the bind-space chart. A steady current plus two spatially
            // varying advection phases give the stroke travel without a visible reset.
            float3 Ink(float2 chart,float travel,float lod)
            {
                float2 f=SAMPLE_TEXTURE2D_LOD(_FlowMap,sampler_FlowMap,chart,lod).rg*2-1;
                float t=frac(travel);
                float t2=frac(t+.5);
                float2 uv=chart-float2(travel,0);
                float2 shear=float2(f.x-.44,f.y)*_Map.y*.49;
                float curl=SAMPLE_TEXTURE2D_LOD(_Eddy,sampler_Eddy,uv+float2(.35*travel,.06*travel),lod+1.25).r;
                float detail=SAMPLE_TEXTURE2D_LOD(_Noise,sampler_Noise,uv+float2(.2,-.12)*travel,lod+.7).r;
                uv.y+=_Map.y*(.023*(curl-.42)+.012*(detail-.5));
                // Tug a travelling tip back into the wash, with a much quieter return strand.
                float2 bow=frac(uv-float2(.71,.18)+.5)-.5;
                float bend=2.2*saturate(1-length(bow*float2(6.7,6.1)));
                float sn,cs;
                sincos(bend*bend*.68,sn,cs);
                uv+=float2(cs*bow.x+sn*bow.y,-sn*bow.x+cs*bow.y)-bow;
                float3 brush=lerp(
                    SAMPLE_TEXTURE2D_LOD(_Stroke,sampler_Stroke,uv-shear*(t-.5),lod).rgb,
                    SAMPLE_TEXTURE2D_LOD(_Stroke,sampler_Stroke,uv-shear*(t2-.5),lod).rgb,
                    abs(t*2-1));
                float grain=SAMPLE_TEXTURE2D_LOD(_Fibres,sampler_Fibres,uv+float2(0,.15*curl),lod).r;
                float presence=.16+.28*curl+.29*detail+.15*grain+.31*brush.r;
                float threshold=(1-_Controls.x)*.59+_Erosion*.35;
                return brush*smoothstep(threshold-.12,threshold+.29,presence)*(.75+.25*grain);
            }
            float Angle(float a,float b){return atan2(a,b+1e-6)*.15915494;}
            half4 Frag(Varyings i):SV_Target
            {
                float3 p=i.rest.xyz;
                float4 paint=SAMPLE_TEXTURE2D(_PaintMask,sampler_PaintMask,i.uv);
                float arm=smoothstep(.04,.87,i.rest.w)*smoothstep(-.085,.024,i.arm.x);
                float top=smoothstep(.99,1.19,p.y);
                float3 dye=SAMPLE_TEXTURE2D(_Leather,sampler_Leather,i.uv).rgb;
                float red=smoothstep(.08,.52,(dye.r-2.9*dye.g)/(.02+dye.r));
                float scarf=smoothstep(1.13,1.28,p.y)*red;
                float shoulder=smoothstep(1.16,1.32,p.y)*smoothstep(.043,.185,abs(p.x));
                float4 areas=float4(arm,(1-arm)*shoulder*(1-scarf),(1-arm)*(1-shoulder)*(1-scarf)*top,(1-arm)*scarf);
                if(_Map.x>3.5)areas=float4(arm,0,0,0);
                else if(_Map.x>.5)areas=float4(0,0,0,1);
                areas*=paint*_Weights;
                float mask=dot(areas,float4(1,1,1,1));
                // Preserve fine crests as a bracer shrinks to a handful of pixels.
                float distanceFade=smoothstep(3.5,6.0,rcp(i.pos.w))*_FarContrast;
                float lod=clamp(log2(max(.001,length(fwidth(p))*610*_Map.z))-distanceFade*.85,0,5);
                if(mask<.001)discard;
                if(_Controls.w>.5)
                {
                    float3 colors=areas.x*float3(.025,.75,.93)+areas.y*float3(.98,.57,.06)+
                        areas.z*float3(.4,.14,.95)+areas.w*float3(.95,.12,.32);
                    return half4(colors,.78);
                }
                float circle=Angle(p.x,.032-p.z);
                float sleeve=Angle(i.arm.y,i.arm.z);
                float vertical=(p.y-1.15)*_Map.z;
                float across=smoothstep(-.05,.05,p.x);
                float3 ink=0;
                if(areas.x+areas.y>.001)
                {
                    float u=i.arm.x*_Map.z*2.56;
                    float2 uv=float2(u+.058*sin(6.283*sleeve+u*3)+across*.42,
                        sleeve+.61*u+.072*sin(u*6+across));
                    // Offset the thin returning filament, so a bracer never reads as one
                    // painted stripe rotating around the entire arm.
                    float3 armInk=Ink(uv,_Travel.x,lod);
                    float2 filament=uv+float2(-.34*_Travel.x,.24+.049*sin(u*4.3-_Travel.x));
                    float3 accent=SAMPLE_TEXTURE2D_LOD(_Stroke,sampler_Stroke,filament,lod).rgb;
                    armInk+=accent*accent.y*.83*smoothstep(.26,.9,_Controls.x);
                    ink+=armInk*(areas.x+areas.y);
                }
                if(areas.z>.001)
                {
                    float2 uv=float2(circle*2+vertical*.9,vertical*2.97+.19*cos(circle*6.283)+.28*sin(circle*6.283));
                    ink+=Ink(uv,_Travel.z,lod)*areas.z*.76;
                }
                if(areas.w>.001)
                {
                    float2 uv=float2(circle*2-.5*vertical,vertical*3.47+.19*cos(circle*6.283));
                    if(_Map.x>2.5)ink+=Ink(float2(-vertical*2.4,p.x*5+p.z*6),_Travel.w,lod)*areas.w;
                    else ink+=Ink(uv,_Travel.y,lod)*areas.w;
                }
                half a=saturate((ink.r*.89+ink.b*.28+ink.g*.39)*_Controls.y*(1+distanceFade*.69));
                half3 tint=lerp(_Wash.rgb,_Tip.rgb,saturate(ink.g*1.42+ink.r*.23+distanceFade*ink.r*.87));
                return half4(tint*_Controls.z*a,a*.83);
            }
            ENDHLSL
        }
    }
}
