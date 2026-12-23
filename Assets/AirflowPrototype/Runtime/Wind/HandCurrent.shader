Shader "Windrunner/Wind/Hand Current"
{
    Properties
    {
        [NoScaleOffset] _Stroke("Painted strokes",2D)="black"{}
        [NoScaleOffset] _Eddy("Shear",2D)="gray"{}
        _Wash("Wash", Color)=(.19,.78,.88,1)
        _Tip("Crest", Color)=(.9,.995,1,1)
        _Speed("Drift", Range(0,2))=.72
        _Strength("Opacity", Range(0,1))=.92
    }
    SubShader
    {
        Tags { "Queue"="Transparent+4" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Current"
            ZTest LEqual ZWrite Off Cull Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Stroke); SAMPLER(sampler_Stroke);
            TEXTURE2D(_Eddy); SAMPLER(sampler_Eddy);
            CBUFFER_START(UnityPerMaterial)
                half4 _Wash, _Tip;
                float _Speed, _Strength;
            CBUFFER_END

            struct Vertex { float4 position:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Interpolators { float4 position:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            Interpolators Vert(Vertex v)
            {
                Interpolators o;
                o.position=TransformObjectToHClip(v.position.xyz);
                o.uv=v.uv;
                o.color=v.color;
                return o;
            }

            half4 Frag(Interpolators i):SV_Target
            {
                // Stretch UVs keep the paint on the original bend, including around the hand.
                float u=i.uv.x, v=i.uv.y;
                float t=_Time.y*_Speed;
                float shear=SAMPLE_TEXTURE2D(_Eddy,sampler_Eddy,float2(u*3.4-t*.36,v*.17+t*.09)).r-.5;
                float arc=sin(6.28318*(u*3.1-t*.61));
                float crestPhase=sin(6.28318*(u*5.2-t*.86)+shear*2.7);
                float y=v-.5-.104*arc-.18*shear;
                float2 uv=float2(5.3*u-t+.11*shear,.20+.61*y);
                half3 paint=SAMPLE_TEXTURE2D(_Stroke,sampler_Stroke,uv).rgb;
                half3 split=SAMPLE_TEXTURE2D(_Stroke,sampler_Stroke,float2(uv.x*.67+.38,-uv.y+.94+.05*arc)).rgb;

                // A thin dry brush pulls away from the broad blue wash and rejoins it.
                float separation=.192+.136*arc;
                float strand=1-smoothstep(.022,.082,abs(y+separation));
                float edge=1-smoothstep(.35,.5,abs(v-.5));
                float soft=1-smoothstep(.07,.38,abs(y-.07));
                float crest=1-smoothstep(.046,.146,abs(y-.089-.067*crestPhase));
                float relief=saturate(.36+.52*crestPhase+paint.r+.57*split.r);
                float body=soft*(.32+.14*arc)+.42*crest+dot(paint,float3(.36,.48,.33))
                    +dot(split,float3(.54,.42,.25))+strand*(.56+.42*arc);
                // Keep the stroke legible at gameplay distance without making the whole strip white.
                float farMix=saturate(fwidth(v)*1.32);
                float opacity=lerp(saturate(body)*(.59+.41*relief),.76+.18*arc,farMix);
                float a=saturate(opacity)*edge*i.color.a*_Strength;
                float glint=saturate(crest*(.11+.53*relief)+paint.g+split.g*.83+strand*.46+farMix*.32);
                half3 ink=lerp(_Wash.rgb,_Tip.rgb,glint)*i.color.rgb;
                return half4(ink*a*(1.19+.44*glint+.37*relief+.31*farMix),a*.89);
            }
            ENDHLSL
        }
    }
}
