#ifndef MONDSTADT_CIDER_LAKE_INCLUDED
#define MONDSTADT_CIDER_LAKE_INCLUDED

// 桥旁是有限的水面网格，远处是天空盒。两处按同一条视线计算，避免高空看见矩形边界。
TEXTURE2D(_MainTex);
SAMPLER(sampler_MainTex);

half3 Ridge(float3 ray)
{
    float v = .395 + ray.y * .75;
    // 低于原画里的水线时让纹理折返，再用细小横波打断长反光。
    float shimmer = saturate((.324-v)*27);
    float2 uv = float2(.728 + ray.x*.313 + shimmer*.004*sin(ray.y*367 + _Time.y*.8),
                       min(.62,max(v,.31 + min(.037,(.31-v)*.44))));
    return SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb;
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
    float edge = (1-smoothstep(.104,.43,abs(ray.x))) * (1-smoothstep(.033,.148,abs(ray.y+.016)));
    return lerp(view,unity_FogColor.rgb,edge);
}
#endif
