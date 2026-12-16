Shader "Windrise/Signet"
{
    Properties { _MainTex("图章", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+16" }
        Pass
        {
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            struct Input { float3 p:POSITION; half4 ink:COLOR; float3 data:TEXCOORD0; };
            struct Output { float4 p:SV_POSITION; half4 ink:COLOR; float3 data:TEXCOORD0; half fog:TEXCOORD1; };
            Output Vert(Input v)
            {
                Output o;
                o.p=TransformObjectToHClip(v.p);
                o.ink=half4(SRGBToLinear(v.ink.rgb),v.ink.a);
                o.data=v.data;
                o.fog=ComputeFogFactor(o.p.z);
                return o;
            }

            // 0 为丝带或宝石切面，1 为独立图章，2 为圆形光晕，3 为有金边的环形刻度。
            half4 Frag(Output i):SV_Target
            {
                half4 c=i.ink;
                float2 radial=i.data.xy*2-1;
                float radius=length(radial);
                if (i.data.z>2.5)
                {
                    // 用屏幕导数控制远处的线宽，防止细边闪烁。菱形分针随环旋转。
                    float aa=max(fwidth(radius)*.77,.002);
                    float dial=abs(radius-.818);
                    float rim=1-smoothstep(.074-aa,.074+aa,dial);
                    float core=1-smoothstep(.032-aa,.032+aa,dial);
                    float rays=pow(saturate(max(abs(radial.x),abs(radial.y))/max(.03,radius)),55);
                    float star=1-smoothstep(.015-aa,.015+aa,dial-rays*.15);
                    half3 gold=half3(1,.71h,.21h);
                    c.rgb=lerp(half3(.029h,.20h,.245h),c.rgb,smoothstep(.10,.7,radius));
                    c.rgb=lerp(c.rgb,gold,rim*.83h);
                    c.rgb=lerp(c.rgb,half3(1.4h,1.3h,.94h),max(core,star));
                    c.a*=max(max(star,rim),.84h*(1-smoothstep(.73,.884,radius)));
                }
                else if (i.data.z>1.5)
                {
                    c.a*=pow(saturate(1-radius*radius),3);
                }
                else if (i.data.z>.5)
                {
                    c*=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.data.xy);
                }
                return half4(MixFog(c.rgb,i.fog),c.a);
            }
            ENDHLSL
        }
    }
}
