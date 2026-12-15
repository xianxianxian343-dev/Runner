Shader "Mondstadt/WindCity"
{
    Properties
    {
        [MainColor] _BaseColor ("基色", Color) = (1,1,1,1)
        [HideInInspector] _MainTex ("湖岸远景",2D) = "white" {}
        _Kind ("表面类型",Float) = 0
        [HideInInspector] _Pigments ("街道调色板",2D) = "white" {}
        [HideInInspector] _Cull ("Cull",Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        // 让三个通道的 UnityPerMaterial 常量布局完全一致。复用其他着色器的通道
        // 会令编辑器首次编译时短暂借用相邻材质的颜色和表面编号。
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float _Kind;
        CBUFFER_END
        TEXTURE2D(_Pigments);
        SAMPLER(sampler_Pigments);
        struct Input
        {
            float3 p : POSITION;
            float3 n : NORMAL;
            float2 lookup : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        ENDHLSL
        Pass
        {
            Name "SunlitCity"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            // 首屏可见的整片街道和植被等编辑器编完当前变体再绘制。
            #pragma editor_sync_compilation
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "CiderLake.hlsl"
            struct Output
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 n : TEXCOORD1;
                half fog : TEXCOORD2;
                nointerpolation half4 pigment : TEXCOORD3;
            };
            Output Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;
                o.world = TransformObjectToWorld(v.p);
                o.clip = TransformWorldToHClip(o.world);
                o.n = TransformObjectToWorldNormal(v.n);
                o.fog = ComputeFogFactor(o.clip.z);
                // 旧城静态网格按三角面取色。独立转动的帆叶和玩法物体保持各自的材质。
                o.pigment = _Kind < 0 ? SAMPLE_TEXTURE2D_LOD(_Pigments,sampler_Pigments,v.lookup,0)
                                       : half4(_BaseColor.rgb,_Kind);
                return o;
            }

            float random21(float2 id)
            {
                float3 p = frac(float3(id.xyx)*.1031);
                p += dot(p,p.yzx+33.33);
                return frac((p.x+p.y)*p.z);
            }

            // 细线按像素足迹抗锯齿，远处的石缝和车道纹饰逐渐隐去。
            half stripe(float d,float width)
            {
                float aa = max(.0005,fwidth(d)*.61);
                return 1-smoothstep(width-aa,width+aa,abs(d));
            }
            half3 road(float3 p,half3 pigment)
            {
                float x=abs(p.x);
                float d=abs(frac(p.z/4)-.5)*4;
                float draw=1-smoothstep(13,30,p.z-_WorldSpaceCameraPos.z);
                half3 ochre=half3(.71,.47,.23);
                half3 porcelain=half3(1,.907,.646);
                float edging = stripe(x-2.85,.057);
                pigment = lerp(pigment,ochre,.58*edging);
                float fillet = stripe(x-2.85,.026);
                float decorative = stripe(abs(x-2.85)*1.55 + d - .30,.035);
                pigment = lerp(pigment,porcelain,.82*saturate(fillet+decorative)*draw);
                // 车道仅用短白色嵌线和小菱形标示，留出视野给星币路线。
                float jewel = 1-smoothstep(.102,.128,abs(x-1)*1.65+d);
                float seam = stripe(x-1,.013)*smoothstep(.32,.56,d)*(1-smoothstep(1.6,1.86,d));
                return lerp(pigment,porcelain,draw*(.61*jewel+.33*seam));
            }
            half3 masonry(float2 uv,half3 pigment,float benefit)
            {
                float2 scaled = uv*float2(1.07,2.55);
                scaled.x += frac(floor(scaled.y)*.5);
                float2 tile = floor(scaled);
                float noise = random21(tile)-.5;
                float2 edge = .5-abs(frac(scaled)-.5);
                float groove = 1 - smoothstep(.009,.048,min(edge.x*2.4,edge.y));
                return pigment * (1+benefit*(.15*noise-.105*groove));
            }

            half4 Frag(Output i) : SV_Target
            {
                float3 p=i.world;
                half3 n=normalize(i.n);
                Light sun = GetMainLight(TransformWorldToShadowCoord(p));
                half ndl = dot(n,sun.direction);
                half s = smoothstep(-.14,.12,ndl)*.76 + smoothstep(.42,.48,ndl)*.24;
                // 明暗分阶，保留投影本身的软边。阴影偏蓝紫，阳光偏金色。
                half3 pigment = i.pigment.rgb;
                float nearDetail=1-smoothstep(9,32,p.z-_WorldSpaceCameraPos.z);
                float2 wall = float2(abs(n.x)>.68 ? p.z : p.x,p.y);
                int k=(int)round(i.pigment.a);
                if(k==1 && n.y>.66) pigment=road(p,pigment);
                if(k==2 && abs(n.y)<.5)
                {
                    // 临湖堤岸的大块砌石、压顶和潮痕。避开路沿与桥上栏杆。
                    if(p.y<.24 && abs(p.x)>7.46)
                    {
                        float range=1-smoothstep(22,57,p.z-_WorldSpaceCameraPos.z);
                        pigment=masonry(wall*.72,pigment,range*2.05);
                        pigment*=lerp(half3(.44,.66,.91),half3(1,1,1),smoothstep(-2.36,-.1,p.y));
                        pigment*=1+.24*smoothstep(-.17,-.14,p.y)-.21*stripe(p.y+.22,.044);
                        float foot=p.y+2.60+.038*sin(wall.x*3.28+_Time.y);
                        pigment=lerp(pigment,half3(.46,.81,.91),1-smoothstep(.04,.19,foot));
                    }
                    else pigment=masonry(wall,pigment,nearDetail);
                }
                if(k==3)
                {
                    float grain=sin(p.y*71+p.x*3+sin(p.z*4+p.x)*2);
                    pigment *= .952 + .048*smoothstep(-.86,-.6,grain)*nearDetail;
                }
                if(k==4 || k==10)
                {
                    float flicker=sin(p.x*3.4+sin(p.z*3.9+_Time.y*.94)+sin(p.x*6)) + cos(p.z*1.6+p.y*2.3+_Time.y*.59);
                    half tips = saturate(.43 + n.y*.51+.13*flicker);
                    pigment = lerp(pigment*half3(.47,.74,.93),pigment*half3(1.53,1.26,.84),tips);
                    pigment += half3(.06,.084,.006)*smoothstep(1.36,1.44,flicker);
                }
                if(k==5)
                {
                    float3 ray = normalize(p - _WorldSpaceCameraPos);
                    return half4(HorizonFade(ray,CiderLake(ray,pigment,Ridge(ray))),1);
                }
                if(k==6) pigment *= .94 + .115*sin(4.1*(p.x+p.z)+1.3*p.y);
                if(k==8)
                {
                    float roof=frac((p.x+p.z)*1.61+floor(p.y*3)*.5);
                    pigment *= 1 - .11*nearDetail*(1-smoothstep(.016,.05,roof));
                }
                if(k==11 && n.y>.76) pigment=masonry(p.xz*.65,pigment,nearDetail);
                half3 open = pigment*half3(1.065,1.015,.943);
                half3 shade = pigment*half3(.397,.501,.733)+half3(.016,.026,.046);
                half occlusion = (.85 + .15*saturate(p.y*1.21));
                float exposure=saturate(s*sun.shadowAttenuation)*.975;
                if (k==1 || k==11)
                {
                    float margin = smoothstep(2.68,3.62,abs(p.x));
                    open *= lerp(1,.83,margin);
                }
                half3 col=lerp(shade,open,exposure);
                if(n.y<.45) col*=occlusion;
                if(k==7 || k==9) col=lerp(col,pigment*half3(1.11,1.06,.85),.75);
                if(k==3) col*=half3(1.05,.96,1.04);
                if(k==4) col+=half3(.012,.029,.011);
                return half4(RoadAir(col,p,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma vertex Shadow
            #pragma fragment Mask
            float3 _LightPosition;
            float3 _LightDirection;
            float4 Shadow(Input v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p=TransformObjectToWorld(v.p);
                float3 n=TransformObjectToWorldNormal(v.n);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 l=normalize(_LightPosition-p);
                #else
                    float3 l=_LightDirection;
                #endif
                float4 clip=TransformWorldToHClip(ApplyShadowBias(p,n,l));
                #if UNITY_REVERSED_Z
                    clip.z=min(clip.z,UNITY_NEAR_CLIP_VALUE*clip.w);
                #else
                    clip.z=max(clip.z,UNITY_NEAR_CLIP_VALUE*clip.w);
                #endif
                return clip;
            }
            half4 Mask() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma vertex Depth
            #pragma fragment Mask
            float4 Depth(Input v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                return TransformObjectToHClip(v.p);
            }
            half4 Mask() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
