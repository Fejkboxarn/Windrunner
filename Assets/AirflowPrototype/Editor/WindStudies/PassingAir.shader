Shader "Windrunner/Studies/Passing Air"
{
    Properties
    {
        [NoScaleOffset] _Field("Drift texture", 2D) = "gray" {}
        [NoScaleOffset] _Fibres("Flow detail", 2D) = "white" {}
        _Cut("Edge erosion", Range(0,1)) = .45
        _Vein("Edge emphasis", Range(0,1)) = .5
        _Spread("Veil density", Range(0,1)) = .35
    }
    SubShader
    {
        Tags { "Queue"="Transparent+4" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Air"
            Blend One OneMinusSrcAlpha
            ZWrite Off ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Cut, _Vein, _Spread;
            CBUFFER_END
            TEXTURE2D(_Field); SAMPLER(sampler_Field);
            TEXTURE2D(_Fibres); SAMPLER(sampler_Fibres);
            struct In { float3 pos:POSITION; float4 data:TEXCOORD0; float4 axis:TEXCOORD1; half4 color:COLOR; };
            struct Out { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; half4 tint:COLOR; };
            Out Vert(In i)
            {
                Out o;
                float3 p = TransformObjectToWorld(i.pos);
                float3 side = cross(i.axis.xyz, GetWorldSpaceNormalizeViewDir(p));
                p += side * rsqrt(max(dot(side,side),1e-10)) * i.axis.w;
                o.pos = TransformWorldToHClip(p);
                o.uv = i.data;
                o.tint = i.color;
                o.tint.a *= smoothstep(.12,.46,-TransformWorldToView(p).z);
                return o;
            }
            half4 Frag(Out i) : SV_Target
            {
                float x = i.uv.x;
                float y = i.uv.y;
                float phase = i.uv.z;
                // Two drifting scalar channels displace the fine mask along the brush stroke.
                float2 st = float2(x*.58-phase*.32, y*.31+phase*.06);
                half field = SAMPLE_TEXTURE2D(_Field,sampler_Field,st).r;
                float drift = (field-.28)*.21;
                half grain = SAMPLE_TEXTURE2D(_Fibres,sampler_Fibres,
                    float2(x*.82-phase+drift*.36,y*.63+drift+phase*.08)).r;
                half crossSection = saturate(y+drift*.28);
                half edge = 1-smoothstep(.03,.24,abs(crossSection-.32));
                half veil = smoothstep(0,.35,crossSection)*(1-smoothstep(.35,1,crossSection));
                half breakup = saturate(.5+grain*.65+field*.5);
                half contour = lerp(veil,edge,_Vein)*.72 + veil*_Spread*breakup;
                half taper = smoothstep(0,.16,x)*(1-smoothstep(.68,1,x));
                half erosion = smoothstep(.02,.7,breakup-_Cut*(.72-veil*.6)-i.uv.w);
                half a = saturate(contour*taper*erosion*i.tint.a);
                a *= smoothstep(0,.13,y)*(1-smoothstep(.78,1,y));
                return half4(i.tint.rgb*a*(.79+.31*edge),a*.91);
            }
            ENDHLSL
        }
    }
}
