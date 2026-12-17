Shader "Mondstadt/Lakeside/Enamel"
{
    Properties
    {
        [Toggle] _Reflected ("湖中镜像", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Morning.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Reflected;
            CBUFFER_END

            struct Input
            {
                float3 pos : POSITION;
                float3 normal : NORMAL;
                float2 paint : TEXCOORD0;
                half4 col : COLOR;
            };
            struct Output
            {
                float4 positionCS : SV_POSITION;
                float3 ws : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 pigment : COLOR;
                nointerpolation float style : TEXCOORD2;
            };

            Output Vert(Input v)
            {
                Output o;
                float t=_Time.y;
                float3 flip=float3(1,1-2*_Reflected,1);
                float3 p=TransformObjectToWorld(v.pos)*flip;
                float3 normal=TransformObjectToWorldNormal(v.normal)*flip;
                int style=(int)round(v.paint.x);
                // 同一条阵风扫过树枝、草叶和帆布，扎根处权重为零。
                if (style==15)
                {
                    float beat=sin(t*16+UNITY_MATRIX_M._m03*6.2);
                    p.y+=beat*v.paint.y*.26;
                    p.z+=.12*v.paint.y*cos(t*16+UNITY_MATRIX_M._m03*6.2);
                }
                else if(style==11)
                {
                    // 积云沿山口缓慢鼓起；位移连续地跟随局部坐标，不会随镜头抖动。
                    float3 site=p-UNITY_MATRIX_M._m03_m13_m23;
                    float phase=dot(site,float3(.23,.19,-.047))+.177*t;
                    p.xy+=float2(sin(phase),cos(.18*site.x+.31*site.y+t*.081))*.238;
                }
                else if (v.paint.y>0)
                {
                    float phase=p.z*1.2+p.x*1.37+.3*p.y;
                    float wind=sin(phase-1.7*t)+.41*sin(t*3.1-phase*2.16);
                    float strength=style==14 ? .08 : style==13 ? .18 : .079;
                    p+=strength*float3(wind,-.26*abs(wind),.43*cos(phase*.77-t*2.3))*v.paint.y;
                }
                o.pigment=half4(SRGBToLinear(v.col.rgb),style==11?v.paint.y:v.col.a);
                o.normal=normal;
                o.ws=p;
                o.style=style;
                o.positionCS=TransformWorldToHClip(p*flip);
                return o;
            }

            // 灰缝的世界宽度与摄影机无关。先求屏幕微分，再逐层错缝，
            // 避免 floor 的跳变把整条横缝误判为亚像素纹理而滤掉。
            float3 Brick(float3 p,float3 n,bool shingles,float3 tint)
            {
                float2 uv=float2(abs(n.x)>abs(n.z) ? p.z : p.x,p.y);
                float2 size=shingles ? float2(.511,.286) : float2(1.067,.49);
                float2 aa=max(fwidth(uv),.002);
                float fade=1.-smoothstep(.29,.89,max(aa.x/size.x,aa.y/size.y));
                float row=floor(uv.y/size.y);
                uv.x+=size.x*(row*.5+.096*Dice(row.xx));
                float2 cell=floor(uv/size);
                float2 tile=uv-cell*size;
                float seed=Dice(cell);
                if(shingles)
                {
                    // 瓦檐略带弧度。竖缝比横向搭接浅，屋脊在远处仍留整块暖红色。
                    float wave=.013*(1.-abs(2*tile.x/size.x-1));
                    float lower=tile.y+wave;
                    float overlap=1.-smoothstep(.015,.055+aa.y,lower);
                    float seam=1.-smoothstep(.009,.022+aa.x*.61,min(tile.x,size.x-tile.x));
                    float glint=1.-smoothstep(.011,.023+aa.y*.53,abs(lower-.066));
                    tint*=1.+fade*(.271*(seed-.54)-.32*overlap-.171*seam);
                    tint+=float3(.071,.037,.017)*glint*fade;
                }
                else
                {
                    // 大小不同的石灰岩面会在雕角附近多吃一点阴影。外缘给日照留一线亮边。
                    float2 joint=max(aa*.555,float2(.020,.023));
                    float2 edge=min(tile,size-tile);
                    float2 seamMix=saturate(.5+(joint-edge)/aa);
                    float mortar=max(seamMix.x,seamMix.y);
                    float shadow=saturate(.5+(joint.y+.04-tile.y)/aa.y);
                    float top=saturate(.5+(tile.y+joint.y+.042-size.y)/aa.y);
                    float side=saturate(.5+(joint.x+.027-tile.x)/aa.x);
                    float wear=smoothstep(.46,.76,seed);
                    float3 rock=tint*(.981+.194*(seed-.48)-.16*shadow-.082*side);
                    rock+=float3(.101,.081,.056)*top;
                    rock*=lerp(float3(1.015,.991,.955),float3(.94,.98,1.046),wear);
                    float3 grout=tint*float3(.41,.409,.48)+float3(.046,.041,.044);
                    tint=lerp(tint,lerp(rock,grout,.866*mortar),fade);
                }
                return tint;
            }

            half4 Frag(Output i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float3 p=i.ws;
                float3 n=normalize(i.normal);
                float3 view=normalize(_WorldSpaceCameraPos-p);
                float3 key=normalize(float3(.56,.76,-.49));
                int style=(int)round(i.style);
                float3 dye=i.pigment.rgb;
                float distanceToEye=length(p-_WorldSpaceCameraPos);
                float2 stamp=p.xz+float2(p.y*.29,p.y*.49);
                float clock=_Time.y;
                if (style==11)
                {
                    // 明暗来自 Blender 云体的透射积分。只让边缘的薄絮透出同一方向的天空颜色。
                    float3 air=SkyPigment(-view,clock);
                    float3 site=p-UNITY_MATRIX_M._m03_m13_m23;
                    float2 uv=site.xy+float2(.075,.043)*site.z;
                    float broad=Paper(uv*float2(.093,.142)-float2(.009,.006)*clock)-.49;
                    float fine=Paper(uv*.538+1.26*broad-float2(.022,.011)*clock)-.5;
                    float mass=i.pigment.a;
                    if(mass<0)
                    {
                        float silk=saturate(-mass+.32*broad+.27*fine);
                        return half4(lerp(air,dye,.72*silk),1);
                    }
                    float contour=saturate(abs(dot(view,n))+.086*fine);
                    float vapour=saturate(mass+.12*broad+.071*fine);
                    float opacity=smoothstep(.4,.936,vapour+.112*contour);
                    // 薄边的一点湍动勾亮轮廓，云腹只留成片投影和透气的堇青色。
                    // 云层内弧略偏冷，受光的外缘留暖白。细小的缺口沿两级亮部边缘散开。
                    float curl=Wash(uv*1.34+float2(1.4*fine,.81*broad)-float2(.05,.02)*clock)-.5;
                    float w=saturate(dye.r*(.93+.061*abs(n.y))+.172*broad+.079*fine+.022*curl);
                    float3 shade=lerp(float3(.17,.318,.754),float3(.494,.637,.982),smoothstep(.10,.5,w));
                    float3 fade=lerp(float3(.648,.75,1),float3(.803,.856,.991),smoothstep(.57,.867,w));
                    float3 cloud=lerp(shade,fade,smoothstep(.47,.532,w));
                    float lit=smoothstep(.898,.986,w);
                    cloud=lerp(cloud,float3(.998,.965,.938),lit);
                    cloud=lerp(cloud,dye,.123);
                    float rim=(1.-smoothstep(.03,.46,contour+.126*curl))*smoothstep(.35,.82,w);
                    cloud=lerp(cloud,float3(1,.997,.979),rim*.86);
                    float lower=1.-smoothstep(25.,61.,p.y+3.1*broad);
                    cloud=lerp(cloud,float3(.54,.764,1),lower*.68);
                    return half4(lerp(air,cloud,opacity*(.78+.22*contour)),1);
                }
                if (style==15) return half4(dye,1);
                float ndl=dot(n,key);
                float grain=Wash(stamp*.91+p.yy);
                float detail=Wash(float2(p.x+p.z,p.y)*5.2);
                float sky=saturate(i.pigment.a);
                float3 sun=float3(1.10,1.046,.966);
                float3 cool=float3(.42,.50,.66);
                float value=.67*smoothstep(-.22,.08,ndl)+.33*smoothstep(.19,.71,ndl);
                float3 lit=lerp(cool,sun,value*(.29+.71*sky));
                if (style==1 || style==2)
                {
                    if(abs(n.y)<.985) dye=Brick(p,n,style==2,dye);
                    dye*=.928+grain*.12+detail*.044;
                    if(style==1)
                        dye=lerp(dye,float3(.28,.43,.37),.52*(1-smoothstep(0,2,p.y+grain*.32)));
                }
                else if(style==3 || style==4)
                {
                    float stripe=Wash(float2(p.x-p.z,p.y)*float2(.93,8.6));
                    if(style==3)
                        dye*=.78+.181*grain+.13*stripe+.124*detail;
                    else
                        dye*=.913+.106*grain+.065*detail;
                }
                else if(style==5)
                {
                    // 上层窗映天光，琥珀色窗格保留暖色。
                    float blue=smoothstep(.017,.33,dye.b-dye.r);
                    float streak=smoothstep(.46,.67,grain+.24*(detail-.5));
                    dye=lerp(dye,float3(.43,.79,1),blue*(.04+.17*streak)*(.75-.71*sky));
                    dye*=.92+.083*grain+.087*detail;
                    lit=lerp(lit,1,.75);
                }
                else if(style==6)
                {
                    dye+=float3(.68,.55,.27)*pow(saturate(dot(normalize(view+key),n)),18);
                    lit=lerp(lit,1,.57);
                }
                else if(style>=7 && style<=9)
                {
                    // 花叶正反面都带一点透光，树隙下的斑影由缓慢飘移的两层色块组成。
                    float shadow=Paper(stamp*(distanceToEye<15 ? 1.22 : .51)+float2(-clock*.109,clock*.041));
                    float fleck=Wash(stamp*8.21+p.yy*4);
                    float patch=smoothstep(.43,.59,shadow+.35*fleck-.15);
                    float direct=saturate(.40+ndl*.54+sky*.23+.11*(fleck-.5));
                    float sunlit=lerp(direct,1.,patch*.75);
                    if(style==8 && distanceToEye<15)
                    {
                        float stroke=Wash(p.xz*float2(4,14));
                        sunlit=saturate(sunlit*.73+.51*patch+.15*stroke);
                        dye*=.87+.2*stroke;
                    }
                    lit=lerp(float3(.28,.50,.74),float3(1.16,1.12,.86),sunlit);
                    dye+=float3(.091,.076,.004)*smoothstep(.76,.90,shadow*.7+.43*fleck)*saturate(sky+.26);
                    if(style==9) lit=lerp(lit,1.,.46);
                }
                else if(style==12)
                {
                    lit=lerp(float3(.53,.69,.87),sun,saturate(ndl*.49+.51));
                    dye*=.93+.17*grain;
                }
                else if(style>=13)
                {
                    lit=lerp(lit,1,.74);
                    dye*=.94+.125*detail;
                }
                float3 color=dye*lit*(.84+.16*sky);
                // 远处依次过渡到蓝绿山色，增加城镇的纵深，湖面镜像共用同一套距离。
                float veil=.112*smoothstep(21.,147.,distanceToEye)+.64*smoothstep(112.,325.,distanceToEye);
                float3 skyTone=lerp(float3(.36,.72,.92),float3(.61,.791,1.),saturate(p.y*.021));
                color=lerp(color,skyTone,veil);
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
