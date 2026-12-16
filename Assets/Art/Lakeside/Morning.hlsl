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
    float2 cloud=float2(dir.x+.0019*clock,dir.y-.125*dir.x+.045*sin(dir.x*5.45));
    float2 p=cloud*float2(5.4,91);
    float stroke=Paper(p*.34+.36*Wash(p*.38));
    float silky=.224*smoothstep(.53,.816,stroke)+.435*smoothstep(.685,.90,Paper(p+stroke));
    sky=lerp(sky,float3(.867,.943,1),silky*smoothstep(.128,.334,y));
    float sun=saturate(dot(dir,normalize(float3(.37,.6,1))));
    sky+=float3(.49,.38,.17)*pow(sun,28);
    return sky;
}
#endif
