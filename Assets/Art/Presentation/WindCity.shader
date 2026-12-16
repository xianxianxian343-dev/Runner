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
                float2 station : TEXCOORD4;
            };
            Output Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;
                o.world = TransformObjectToWorld(v.p);
                o.clip = TransformWorldToHClip(o.world);
                o.n = TransformObjectToWorldNormal(v.n);
                // 使用段内里程绘制砖缝，避免数千米后世界坐标的精度影响细线。
                o.station = float2(v.p.z,_Kind<0?v.lookup.y:0);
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

            // 五区石径沿用同一车道宽度，切换砖块长宽、矿物色和两侧的嵌边。
            // 亮缝与阴缝取自同一倒角，不给连续的障碍物路线增加高反差格线。
            half3 districtStone(float3 p,half3 c,int type,half area,half detail)
            {
                float x=abs(p.x), z=p.z;
                float2 q=float2(p.x,z);
                int id=(int)round(area);
                half3 dye=id==1?half3(.302,.576,.571):
                          id==2?half3(.333,.622,.569):
                          id==3?half3(.211,.526,.695):
                          id==4?half3(.63,.334,.232):half3(.243,.382,.549);
                float2 uv=q*float2(.67,1.15);
                if(id==2) uv=q*float2(1.17,1.32);
                if(id==3) uv=q*float2(.55,1.44);
                if(id==4) uv=q*float2(.95,1.71);
                if(id==5) uv=q*float2(.68,.90);
                if (type!=1) uv=float2(z*1.68, (x-4.5)*2.23);
                if (type==2) uv=float2(z*.92,.5);
                float aa=max(.002,max(fwidth(uv.x),fwidth(uv.y))*.52);
                uv.x+=frac(floor(uv.y)*.5);
                float2 grid=floor(uv);
                float blend=random21(grid);
                float2 a=frac(uv);
                float2 b=min(a,1-a);
                float edge=min(b.x,b.y);
                float bevel=min(a.x,a.y);
                float border=1-smoothstep(.009-aa,.017+aa,edge);
                float light=1-smoothstep(.018-aa,.034+aa,bevel);
                half strength=detail*(1-smoothstep(.036,.128,aa));
                float wash=random21(floor(q*.51))+random21(floor(q*.81+3.3));
                c *= (id==1 ? half3(1.03,.99,.923) : id==2 ? half3(1,.996,.968) :
                      id==3 ? half3(.875,.94,1.054) : id==4 ? half3(1.058,.909,.749) : half3(.92,.981,1.078));
                c *= 1 + ((blend-.5)*.248+(wash-1)*.061+light*.102-border*.345)*strength;
                c *= 1-.235*(1-smoothstep(.02,.69,abs(x-4)))*((type==1 || type==11)?1:0);
                if (type==1)
                {
                    float z0=abs(frac(z*.25)-.5)*4;
                    float d=abs(x-3.283);
                    float band=smoothstep(3.02,3.06,x)*(1-smoothstep(3.51,3.55,x));
                    half cell=stripe(d-.227,.029)+stripe(d-.175,.010);
                    float gleam=abs(d*2.7+z0-.286);
                    half pattern=saturate(cell+stripe(gleam,.036)+stripe(d,.016)*smoothstep(.38,.55,z0));
                    half3 metal=half3(.938,.712,.376);
                    c=lerp(c,c*dye*1.21,.65*band);
                    c=lerp(c,metal,pattern*strength*.64);
                    // 广场铺面与城门门槛在石板中镶入风向菱，色调偏浅，保留障碍与星币对比度。
                    if(id==2 || id==5)
                    {
                        float2 site=float2(x,abs(z-(id==2?14.7:22.8)));
                        float r=length(site);
                        half ring=stripe(r-2.443,.038)+stripe(r-2.321,.015)+stripe(r-1.982,.019);
                        float2 wing=float2(max(site.x,site.y),min(site.x,site.y));
                        float2 diagonal=abs(float2(wing.x+wing.y,wing.x-wing.y)*.707107);
                        float needle=max(wing.x+wing.y*5.7,(.714-wing.x)*3.0+wing.y*3.8);
                        float spoke=max(diagonal.x+diagonal.y*4.8,(.713-diagonal.x)*3.0+diagonal.y*3.6);
                        half emblem=max(1-smoothstep(2.02,2.14,needle),1-smoothstep(1.457,1.56,spoke));
                        c=lerp(c,c*dye*1.26,.228*strength*emblem);
                        c=lerp(c,metal,.49*strength*saturate(ring));
                    }
                    float joint=min(z,40-z);
                    c=lerp(c,half3(.412,.366,.281),1-smoothstep(.205,.245,joint));
                    c=lerp(c,metal,stripe(joint-.16,.026)*.67*detail);
                    c*=1-.35*stripe(joint-.222,.022)*detail;
                }
                return c;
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
                if(i.station.y>.75)
                {
                    if(k==1 || k==11 || k==2)
                    {
                        pigment=districtStone(float3(p.xy,i.station.x),pigment,k,i.station.y,nearDetail);
                        if (k==1) pigment=road(p,pigment);
                    }
                }
                else if(k==1 && n.y>.66) pigment=road(p,pigment);
                if(k==2 && i.station.y<.75 && abs(n.y)<.5)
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
                if(k==11 && i.station.y<.75 && n.y>.76) pigment=masonry(p.xz*.65,pigment,nearDetail);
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
