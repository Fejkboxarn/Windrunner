#ifndef WR_FOLIAGE_REGIONS
#define WR_FOLIAGE_REGIONS
#define WR_FOLIAGE_MAX 8
int WR_FoliageCount;
float4x4 WR_FoliageMatrices[WR_FOLIAGE_MAX];
float4 WR_FoliageBounds[WR_FOLIAGE_MAX], WR_FoliageBlend[WR_FOLIAGE_MAX], WR_FoliageWind[WR_FOLIAGE_MAX];
float4 WR_FoliageClock[WR_FOLIAGE_MAX], WR_FoliageTint[WR_FOLIAGE_MAX], WR_FoliageExtra[WR_FOLIAGE_MAX];
struct WR_FoliageSample {float3 direction;float strength,time,turbulence;float3 tint;float4 nativeColor;};
float3 WR_LegacyDirection(float3 d) {return lerp(float3(0,0,1),d,(d.x==0?0:1)+(d.z==0?0:1));}
WR_FoliageSample WR_Evaluate(float3 world,float3 direction,float strength,float time,float turbulence)
{
    WR_FoliageSample s;s.direction=direction;s.strength=strength;s.time=time;s.turbulence=turbulence;s.tint=1;s.nativeColor=0;
    [loop] for(int i=0;i<min(WR_FoliageCount,WR_FOLIAGE_MAX);i++)
    {
        float3 p=mul(WR_FoliageMatrices[i],float4(world,1)).xyz;
        float3 q=abs(p)-WR_FoliageBounds[i].xyz;
        float distance=WR_FoliageBounds[i].w<.5?max(q.x,max(q.y,q.z)):length(p)-WR_FoliageBounds[i].x;
        float t=saturate(1-max(0,distance)/max(.01,WR_FoliageBlend[i].x));
        float w=pow(t*t*(3-2*t),max(.25,WR_FoliageBlend[i].z))*saturate(WR_FoliageBlend[i].y);
        if(w<=0)continue;
        uint flags=(uint)WR_FoliageBlend[i].w;
        if(flags&1u){float a=atan2(s.direction.x,s.direction.z),b=atan2(WR_FoliageWind[i].x,WR_FoliageWind[i].z);float d=frac((b-a+3.14159265359)/6.28318530718)*6.28318530718-3.14159265359;a+=d*w;s.direction=float3(sin(a),0,cos(a));}
        if(flags&2u)s.strength=lerp(s.strength,WR_FoliageWind[i].w,w);
        if(flags&4u)s.time=lerp(s.time,time+WR_FoliageClock[i].x,w);
        if(flags&8u){float variation=sin(dot(world.xz,float2(.031,.047)))*WR_FoliageClock[i].w;float gust=1+WR_FoliageClock[i].y*sin(WR_FoliageClock[i].z+variation);s.strength*=lerp(1,gust,w);}
        if(flags&16u)s.tint=lerp(s.tint,lerp(float3(1,1,1),WR_FoliageTint[i].rgb,saturate(WR_FoliageTint[i].w)),w);
        if(flags&32u)s.turbulence=lerp(s.turbulence,WR_FoliageExtra[i].x,w);
        if(flags&64u)s.nativeColor=lerp(s.nativeColor,float4(WR_FoliageExtra[i].yzw,1),w);
    }
    return s;
}
#endif
