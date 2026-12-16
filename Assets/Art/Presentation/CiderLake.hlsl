#ifndef MONDSTADT_CIDER_LAKE_INCLUDED
#define MONDSTADT_CIDER_LAKE_INCLUDED

// 桥旁是有限的水面网格，远处是天空盒。两处按同一条视线计算，避免高空看见矩形边界。
// 野外材质的 _MainTex 留给风花与岩石，远山纹理由城镇组件统一绑定。
#if defined(WIND_SHARED_SKY)
    TEXTURE2D(_WindHorizon);
    SAMPLER(sampler_WindHorizon);
    #define SKY_AT(uv) SAMPLE_TEXTURE2D_LOD(_WindHorizon,sampler_WindHorizon,uv,.51).rgb
#else
    TEXTURE2D(_MainTex);
    SAMPLER(sampler_MainTex);
    #define SKY_AT(uv) SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,uv,.51).rgb
#endif

// 横向约 180 度的远山手稿。地平线在画布第 120 行，两岸倒影绕第 84 行
// 折回同一幅画。角度投影避免边道靠近画面两端时山谷和树线被横向拉伸。
half3 Ridge(float3 ray)
{
    float y=ray.y;
    float water=smoothstep(.015,.022,-y);
    float bend=.31*sin(367*y+_Time.y*.74)+.69*sin(649*y-_Time.y*.92);
    float u=.5+atan2(ray.x,max(.001,ray.z))*.318309886;
    y=lerp(y,-.031-y*.84,water);
    float gust=smoothstep(.166,.252,y)*.009*sin(_Time.y*.047);
    float2 uv=float2(u+gust+water*.0024*bend,saturate(.1171875+2.34375*y));
    half3 sky=SKY_AT(uv);
    // 顶行在仰角约 22 度处。提前与天顶色融合，避免边缘像素被垂直拉成长条。
    sky=lerp(sky,half3(.021,.213,.645),smoothstep(.308,.374,y));
    return lerp(sky,half3(.039,.467,.704),water*.43);
}

half3 CiderLake(float3 ray,half3 pigment,half3 shore)
{
    // Track_Bridge_Road 的湖面比路面低 2.60 米。波纹锚定世界坐标，切换车道时不会跟着镜头滑动。
    float depth = (_WorldSpaceCameraPos.y + 2.6) / max(.05,-ray.y);
    float2 p = _WorldSpaceCameraPos.xz + ray.xz * depth;
    float t = _Time.y;
    float swell = sin(p.x * 1.85 + t * .82 + .46 * sin(p.y * 1.2));
    float crest = sin(p.y * 9.2 + p.x * .71 + t * 1.69 + sin(p.x * 2));
    float ripples = swell + crest;
    half3 aqua = lerp(pigment,half3(.025,.78,.89),.34 + .15 * ripples);
    float rays = smoothstep(1.72,1.94,ripples) + smoothstep(1.65,1.95,-ripples) * .38;
    float distanceFade = smoothstep(22,54,depth);
    aqua = lerp(aqua,half3(.87,1,1),rays * .84 * (1-distanceFade));
    aqua = lerp(aqua,half3(.043,.582,.803),.83 * distanceFade);
    // 在图像最后一排像素被拉长前完成过渡。近岸保留少量雾色，远山轮廓保持清晰。
    float farWater = smoothstep(-.215,-.067,ray.y);
    return lerp(aqua,lerp(shore,unity_FogColor.rgb,.13),farWater);
}

half3 HorizonFade(float3 ray,half3 view)
{
    // 跑道尽头与远山同色，隐藏循环铺路的接缝。
    float edge = (1-smoothstep(.032,.135,abs(ray.x))) * (1-smoothstep(.021,.086,abs(ray.y+.016)));
    return lerp(view,unity_FogColor.rgb,edge);
}

// 天空盒和远景路段走同一个函数。最远处山脊与云层的颜色逐像素一致，
// 高塔、树冠和桥墩移入视锥时不会先出现一块纯色的轮廓。
half3 DistantHills(float3 ray,half3 waterColor)
{
    float y=ray.y;
    half3 ridge=Ridge(ray);
    half3 air=lerp(ridge,unity_FogColor.rgb,.112*(1-smoothstep(.015,.068,abs(y))));
    half3 lake=CiderLake(ray,waterColor,ridge);
    return HorizonFade(ray,lerp(lake,air,smoothstep(-.068,-.031,y)));
}

half3 RoadAir(half3 pigment, float3 world, half fog)
{
    // 所有平台和雾变体都先给出近景色，线性雾只在远处追加山脊过渡。
    half3 result = MixFog(pigment,fog);
    #if defined(FOG_LINEAR)
        float3 offset = world-_WorldSpaceCameraPos;
        // 镜头俯仰会让塔尖比塔底更靠近相机。使用跑道方向上的进度让整座塔同时融入地平线。
        half clarity=saturate(offset.z*unity_FogParams.z+unity_FogParams.w);
        if (clarity < .42h)
        {
            half3 horizon=DistantHills(normalize(offset),half3(.037h,.462h,.638h));
            half weight=1-smoothstep(0,.42h,clarity);
            result = lerp(result,lerp(horizon,pigment,clarity),weight);
        }
    #endif
    return result;
}
#undef SKY_AT
#endif
