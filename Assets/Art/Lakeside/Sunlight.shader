Shader "Mondstadt/Lakeside/Sunlight"
{
    // 水面已为倒影申请了颜色缓冲。复用同一次拷贝，仅柔化远景，随后再绘制湖面和角色。
    SubShader
    {
        Tags { "Queue"="Transparent-120" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            float4 Vert(float3 positionOS : POSITION) : SV_POSITION
            {
                return float4(positionOS.xy * 2,UNITY_RAW_FAR_CLIP_VALUE,1);
            }

            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(positionCS.xy);
                half3 original=SampleSceneColor(uv);
                // 按高度设定笔触宽度。只让靠边的树梢和湖面散开，中央石缝与彩窗保留原始细节。
                float2 radius=float2(_ScaledScreenParams.y/_ScaledScreenParams.x,1)/1110.;
                float2 a=radius*float2(.94,.47);
                float2 b=radius*float2(-.47,.94);
                half3 glow=(SampleSceneColor(uv+a)+SampleSceneColor(uv-a)
                           +SampleSceneColor(uv+b)+SampleSceneColor(uv-b))*.25h;
                half edge=smoothstep(.155h,.419h,abs(uv.x-.5h));
                half strength=.074h+.339h*edge;
                half3 ink=lerp(original,glow,strength);
                half light=dot(ink,half3(.24h,.67h,.09h));
                ink=max(0,lerp(light.xxx,ink,1.19h));
                ink=ink*(1.09h-.125h*light);
                ink+=half3(.068h,.048h,.019h)*smoothstep(.51h,1.h,dot(glow,half3(.24h,.67h,.09h)));
                // 中央帆叶与木梁留一些硬边，画幅两侧的枝叶稍虚。
                half opacity=.59h+.4h*smoothstep(.105h,.35h,abs(uv.x-.46h));
                return half4(ink,opacity);
            }
            ENDHLSL
        }
    }
}
