#ifndef WINDRISE_MORNING_INCLUDED
#define WINDRISE_MORNING_INCLUDED

// 连续二维噪声。瓦片、树荫和湖面的扰动都锚定在世界坐标，移动镜头不会带着笔触一起走。
float Dice(float2 p)
{
    float3 v = frac(p.xyx*float3(.1031,.1030,.0973));
    v += dot(v,v.yzx+33.33);
    return frac((v.x+v.y)*v.z);
}
float Wash(float2 q)
{
    float2 cell=floor(q), f=frac(q);
    f=f*f*(3.-2.*f);
    return lerp(lerp(Dice(cell),Dice(cell+float2(1,0)),f.x),
                lerp(Dice(cell+float2(0,1)),Dice(cell+1),f.x),f.y);
}
float Paper(float2 p)
{
    return .6*Wash(p) + .27*Wash(p*2.13+7.1) + .13*Wash(p*5.39+11.5);
}
float3 SkyPigment(float3 dir,float clock)
{
    float y=dir.y;
    float3 high=float3(.015,.193,.805), low=float3(.165,.625,1);
    float3 sky=lerp(low,high,smoothstep(.04,.43,y));
    // 越接近地平线，空气中的白色与青色越多。高空的纤细卷云从西向东掠过。
    sky=lerp(float3(.805,.946,1),sky,smoothstep(-.018,.18,y));
    // 高空卷云顺着同一股弯风抽丝。先定零散的云区，再让每束细丝在尾部渐薄，
    // 空白处留出蓝色，不让均匀的白条横穿画面。
    float x=dir.x+.0018*clock;
    float2 uv=float2(x,dir.y-.112*x+.038*sin(6.73*x+1.5)+.007*sin(13.8*x-.8));
    float2 p=uv*float2(7.5,61);
    float span=Wash(p*float2(.79,.292)+8.36);
    float plume=Paper(p*float2(1.,.74)+float2(.7,.49*span));
    float2 fibres=float2(p.x*2.65,3.8*p.y+1.78*plume+4.6*span);
    float thread=Paper(fibres);
    float haze=smoothstep(.56,.88,span*.46+plume*.54);
    float silky=haze*(.074+.266*smoothstep(.50,.875,thread+.115*plume))+
                .175*smoothstep(.709,.91,plume*.44+thread*.56);
    sky=lerp(sky,float3(.847,.943,1),silky*smoothstep(.146,.30,y));
    float sun=saturate(dot(dir,normalize(float3(.37,.6,1))));
    sky+=float3(.342,.302,.19)*pow(sun,29);
    return sky;
}
#endif
