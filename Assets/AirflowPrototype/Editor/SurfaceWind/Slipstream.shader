Shader "Windrunner/Studies/Slipstream"
{
    Properties
    {
        _Wash("Wash", Color)=(.13,.77,.94,1)
        _Tip("Crest", Color)=(.91,1,1,1)
        [NoScaleOffset] _Stroke("Split brush", 2D)="black"{}
        [NoScaleOffset] _Eddy("Shear", 2D)="grey"{}
        [NoScaleOffset] _Fibres("Fibres", 2D)="white"{}
    }
    SubShader
    {
        Tags { "Queue"="Transparent+4" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Slipstream"
            Blend One OneMinusSrcAlpha
            ZWrite Off ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Stroke); SAMPLER(sampler_Stroke);
            TEXTURE2D(_Eddy); SAMPLER(sampler_Eddy);
            TEXTURE2D(_Fibres); SAMPLER(sampler_Fibres);
            CBUFFER_START(UnityPerMaterial)
                half4 _Wash, _Tip;
            CBUFFER_END
            struct Input { float3 pos:POSITION; float4 data:TEXCOORD0; float4 axis:TEXCOORD1; half4 color:COLOR; };
            struct Output { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; float alpha:TEXCOORD1; };
            Output Vert(Input i)
            {
                Output o;
                float3 p=TransformObjectToWorld(i.pos);
                float3 crossAxis=cross(i.axis.xyz,GetWorldSpaceNormalizeViewDir(p));
                // Preserve fine split strokes at the wide gameplay FOV. The mesh
                // bounds already include the largest possible half-width.
                float span=-TransformWorldToView(p).z/max(.01,abs(UNITY_MATRIX_P[1][1]));
                float farView=smoothstep(1.75,3.55,span);
                p+=crossAxis*rsqrt(max(dot(crossAxis,crossAxis),1e-8))*i.axis.w*lerp(.72,1,farView);
                o.pos=TransformWorldToHClip(p);
                o.uv=i.data;
                o.alpha=i.color.a*(1+.54*farView)*smoothstep(.22,.85,-TransformWorldToView(p).z);
                return o;
            }

            half4 Frag(Output i):SV_Target
            {
                float t=i.uv.x, v=i.uv.y*2-1, time=i.uv.z, fine=i.uv.w;
                float u=1.65*t-time;
                float curl=SAMPLE_TEXTURE2D(_Eddy,sampler_Eddy,float2(.8*t-.25*time,.23+.12*v)).r;
                float grain=SAMPLE_TEXTURE2D(_Fibres,sampler_Fibres,float2(u,.5+.38*v)).r;
                float d=v+.15*sin(6.283*(t-.25*time))+.095*(curl-.5);
                float2 strokes=SAMPLE_TEXTURE2D(_Stroke,sampler_Stroke,float2(u,.5+d*.56)).rg;
                float feather=.48*fwidth(d);
                float ridge=1-smoothstep(.012,.14+feather,abs(d+.24-.16*sin(8*t)));
                float split=1-smoothstep(.01,.095+feather,abs(d-.34-.22*sin(6*t-time*3.14159)));
                float body=1-smoothstep(.12,.79,abs(d));
                float crest=.5+.5*cos(6.283*(u*.5+.14*d));
                float taper=smoothstep(0,.068,t)*(1-smoothstep(.43,1,t));
                float wash=body*(.07+.21*grain+.19*crest)+strokes.x*.74;
                float edge=ridge*(.16+.86*crest)+split*(.29+.58*strokes.x)+strokes.y*.74;
                float flick=1-smoothstep(.018,.083+feather,abs(d+.62-.46*crest));
                edge+=flick*.53*smoothstep(.08,.38,crest)*(1-crest*crest);
                float a=saturate(i.alpha*taper*(wash+edge)*(1-smoothstep(.76,1,abs(v))));
                half3 tint=lerp(_Wash.rgb,_Tip.rgb,saturate(edge*1.1+fine*.21));
                return half4(tint*a*(1.03+.19*edge),a*.82);
            }
            ENDHLSL
        }
    }
}
