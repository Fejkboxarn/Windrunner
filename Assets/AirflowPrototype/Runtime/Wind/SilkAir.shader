Shader "Windrunner/Silk Air"
{
    Properties
    {
        [NoScaleOffset] _Stroke("Feathered stroke", 2D) = "white" {}
        [NoScaleOffset] _Flow("Whorls", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Currents"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ZWrite Off Cull Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Stroke); SAMPLER(sampler_Stroke);
            TEXTURE2D(_Flow); SAMPLER(sampler_Flow);
            struct Input { float3 pos:POSITION; float4 data:TEXCOORD0; float4 axis:TEXCOORD1; half4 color:COLOR; };
            struct Output { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; half4 color:COLOR; };
            Output Vert(Input i)
            {
                Output o;
                float3 p = TransformObjectToWorld(i.pos);
                float3 side = cross(i.axis.xyz, GetWorldSpaceNormalizeViewDir(p));
                p += side * rsqrt(max(dot(side,side),.0000001)) * i.axis.w;
                o.pos = TransformWorldToHClip(p);
                o.uv = i.data;
                o.color = i.color;
                o.color.a *= smoothstep(.08,.38, -TransformWorldToView(p).z);
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                float2 uv = i.uv.xy;
                half flow = SAMPLE_TEXTURE2D(_Flow,sampler_Flow,frac(uv*float2(.7,.29)-i.uv.z)).r;
                half brush = SAMPLE_TEXTURE2D(_Stroke,sampler_Stroke,float2(uv.x,uv.y)).r;
                half d = abs(uv.y*2-1 + (flow-.5h)*.22h);
                half ridge = 1-smoothstep(.02h,.36h,d);
                half falloff = 1-smoothstep(.06h,1.h,d);
                half a = saturate(i.color.a * (.78h*ridge + falloff*(.17h+brush*.42h)) *
                    smoothstep(.0h,.15h,uv.x) * (1-smoothstep(.79h,1.h,uv.x)) *
                    saturate(.63h+flow*.7h-i.uv.w));
                return half4(i.color.rgb * a * (.66h+.66h*ridge),a*.87h);
            }
            ENDHLSL
        }
    }
}
