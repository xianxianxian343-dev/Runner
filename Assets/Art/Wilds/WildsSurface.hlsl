#ifndef MONDSTADT_WILDS_SURFACE
#define MONDSTADT_WILDS_SURFACE

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

#define WIND_SHARED_SKY
#include "../Presentation/CiderLake.hlsl"

// 与 WildShapes.cs 中的 Finish 同步。以顶点通道区分材质，整座遗迹共享一套渲染状态。
#define STONE 0
#define CLIFF 1
#define GRASS 2
#define BARK 3
#define LEAF 4
#define TIMBER 5
#define BRASS 6
#define GLOW 7
#define CLOTH 8
#define ROOF 9
#define CRYSTAL 10
#define PATH 11
#define PLANKS 12
#define MARBLE 13
#define POOL 14
#define CASCADE 15
#define DRIFTING 16
#define ROTOR 17
#define RIBBON 18
#define CURRENT 19
#define SWALLOW 20
#define SWING 21
#define ASTROLABE 22

TEXTURE2D(_MainTex);
SAMPLER(sampler_MainTex);

struct Brush
{
    float3 p : POSITION;
    float3 n : NORMAL;
    float4 data : TEXCOORD0;
    float4 tint : COLOR;
};
struct Painted
{
    float4 clip : SV_POSITION;
    float3 world : TEXCOORD0;
    half3 n : TEXCOORD1;
    half fog : TEXCOORD2;
    float4 data : TEXCOORD3;
    half4 tint : COLOR;
};

int Kind(float a) { return (int)round(a*255.0); }

float2 Turn(float2 v,float angle)
{
    float s,c;
    sincos(angle,s,c);
    return float2(c*v.x-s*v.y,s*v.x+c*v.y);
}

void SurfaceMotion(inout Brush v)
{
    int k=Kind(v.tint.a);
    float t=_Time.y;
    if(k==SWALLOW)
    {
        // 燕群绕各自的椭圆轨迹飞行。方向取轨迹切线，翅根固定，翼尖先上抬再收拢。
        float a=t*1.18+v.data.z;
        float wing=sin(t*23+v.data.z*2.77);
        float2 center=v.data.xy;
        float2 tangent=normalize(float2(-1.72*sin(a),3.36*cos(a)));
        float2 side=float2(tangent.y,-tangent.x);
        float2 local=v.p.xz-center;
        local.x *= 1-abs(wing)*v.data.w*.49;
        v.p.y += v.data.w*wing*.198+.29*sin(a*2)+.075*cos(a*4);
        v.p.xz=center+float2(1.72*cos(a),3.36*sin(a))+local.x*side+local.y*tangent;
        v.n.xz=v.n.x*side+v.n.z*tangent;
    }
    if(k==SWING)
    {
        float angle=sin(t*1.84+v.data.z)*.115;
        v.p.yz=v.data.xy+Turn(v.p.yz-v.data.xy,angle);
        v.n.yz=Turn(v.n.yz,angle);
    }
    if(k==ASTROLABE)
    {
        // 星盘先绕自己的轴旋转，再分内外环向相反方向偏转，形成可透视的错层。
        float spin=v.data.z*t+1.37;
        float tilt=sign(v.data.z)*(.356+.153*sin(t*.79));
        v.p.xy=v.data.xy+Turn(v.p.xy-v.data.xy,spin);
        v.p.xz=v.data.xw+Turn(v.p.xz-v.data.xw,tilt);
        v.n.xy=Turn(v.n.xy,spin);
        v.n.xz=Turn(v.n.xz,tilt);
    }
    if(k==ROTOR)
    {
        // 磨坊的轮毂坐标和角速度都烘进 UV，收放路段时仍连续旋转。
        float angle=v.data.z*t+v.data.w;
        v.p.xy=v.data.xy+Turn(v.p.xy-v.data.xy,angle);
        v.n.xy=Turn(v.n.xy,angle);
    }
    if(k==DRIFTING)
    {
        v.p.y += sin(t*v.data.w+v.data.x)*v.data.y;
        v.p.x += cos(t*v.data.w*.71+v.data.x)*v.data.z;
    }
    if(k==RIBBON)
    {
        v.p.x += v.data.z*sin(t*2.5+v.data.w+v.p.y*2.6);
        v.p.z += v.data.z*cos(t*3.1+v.data.w+v.p.y*1.7);
    }
    if(k==LEAF)
        v.p.x += (.047+.012*clamp(v.p.y,0,9))*sin(v.p.y*.61+v.p.z*.66+t*1.7);
}

Painted ToWorld(Brush v)
{
    Painted o;
    o.world=TransformObjectToWorld(v.p);
    o.clip=TransformWorldToHClip(o.world);
    o.n=TransformObjectToWorldNormal(v.n);
    o.fog=ComputeFogFactor(o.clip.z);
    o.data=v.data;
    o.tint=v.tint;
    return o;
}

half3 LitPigment(half3 c,half light)
{
    // 使用偏青紫的环境色与奶油黄的高光。色阶在绘画色域内计算，最终统一转入线性空间。
    half3 shadow=c*half3(.556,.679,.813)+half3(.038,.048,.093);
    half3 day=c*half3(1.034,1.011,.967)+half3(.018,.01,.006);
    return lerp(shadow,day,light);
}

half3 Atmosphere(half3 rgb, float3 p, half fog)
{
    // 在近中景间只给一点蓝色空气感，远端交给场景本身的雾距过渡。
    half3 sceneRGB=SRGBToLinear(saturate(rgb));
    half aerial=.085*smoothstep(19,78,distance(p,_WorldSpaceCameraPos));
    return RoadAir(lerp(sceneRGB,unity_FogColor.rgb,aerial),p,fog);
}
#endif
