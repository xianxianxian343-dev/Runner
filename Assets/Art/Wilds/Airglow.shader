Shader "Mondstadt/Wilds/Airglow"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+3" }
        Pass
        {
            Name "Airglow"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "WildsSurface.hlsl"

            Painted Vert(Brush v)
            {
                if(Kind(v.tint.a)==DRIFTING)
                {
                    float t=v.data.w+_Time.y*1.2;
                    v.p += float3(.22*sin(t),.31*cos(t*.72),.17*cos(t));
                }
                return ToWorld(v);
            }

            half4 Frag(Painted i) : SV_Target
            {
                float2 q=i.data.xy;
                int k=Kind(i.tint.a);
                float time=_Time.y;
                float light=i.data.z;
                if(k==CURRENT)
                {
                    // 曲带顶点的 U 故意展开，跨越扇段时高光连续。
                    float crest=sin(q.x-time*1.6+i.data.w);
                    float width=saturate(1-q.y*q.y);
                    light *= width*(.37+.29*crest+.30*smoothstep(.78,1,crest));
                }
                else
                {
                    float v=saturate(1-dot(q,q));
                    float pulse=lerp(1,.75+.25*sin(time*2.8+i.data.w),step(.01,i.data.w));
                    light *= v*v*v*pulse;
                    if(k==DRIFTING)
                    {
                        float sparkle=saturate(1-abs(q.x*q.y)*102);
                        light *= .38+.72*sparkle+1.57*smoothstep(.97,1,v);
                    }
                }
                half3 rgb=SRGBToLinear(i.tint.rgb)*light;
                return half4(MixFogColor(rgb,0,i.fog),0);
            }
            ENDHLSL
        }
    }
}
