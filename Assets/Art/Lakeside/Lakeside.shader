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
                else if (v.paint.y>0)
                {
                    float phase=p.z*1.2+p.x*1.37+.3*p.y;
                    float wind=sin(phase-1.7*t)+.41*sin(t*3.1-phase*2.16);
                    float strength=style==14 ? .08 : style==13 ? .18 : .079;
                    p+=strength*float3(wind,-.26*abs(wind),.43*cos(phase*.77-t*2.3))*v.paint.y;
                }
                o.pigment=half4(SRGBToLinear(v.col.rgb),v.col.a);
                o.normal=normal;
                o.ws=p;
                o.style=style;
                o.positionCS=TransformWorldToHClip(p*flip);
                return o;
            }

            // 沿着山墙分别选用 x/y 或 z/y 平面，避免圆塔背面与屋侧把砖块拉长。
            float3 Brick(float3 p, float3 n, bool shingles, float3 tint)
            {
                float2 uv=float2(abs(n.x)>abs(n.z) ? p.z : p.x,p.y);
                if (shingles)
                {
                    uv.x=(n.z*n.x<0 ? -1 : 1)*uv.x;
                    uv*=float2(2.76,4.4);
                }
                else uv*=float2(1.18,2.24);
                uv.x+=.50*floor(uv.y);
                float2 f=frac(uv);
                float seed=Dice(floor(uv));
                float2 edge=min(f,1-f);
                float2 dx=max(fwidth(uv),.004);
                float ink=min(edge.x/dx.x,edge.y/dx.y);
                float mask=1-smoothstep(.2,.79,ink);
                float fade=1-smoothstep(.17,.84,max(dx.x,dx.y));
                if(shingles)
                {
                    float edgeStroke=1-smoothstep(.0,.23+dx.y,f.y);
                    tint*=1.+(.29*(seed-.5)-.18*edgeStroke-.23*mask)*fade;
                    tint+=float3(.054,.029,.006)*smoothstep(.92,.99,f.y)*fade;
                }
                else
                {
                    tint*=1.+(.124*(seed-.53)-.118*mask)*fade;
                    tint+=float3(.026,.014,.005)*smoothstep(.85,.99,f.y)*fade;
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
                // 积云在 Blender 内已有明暗分区。细碎的高光沿实际云团表面移动。
                if (style==11)
                {
                    float q=Paper(float2(p.x+.27*p.z,p.y+.23*p.z)*.53+clock*.021);
                    float shadow=smoothstep(.33,.92,dye.r+q*.16);
                    float3 col=lerp(dye*float3(.91,.98,1.05),float3(1,.99,.98),shadow*.28);
                    float light=dot(n,key)+.24*q;
                    col+=.063*smoothstep(.67,.85,light)*float3(1,.85,.66);
                    col=lerp(col,float3(.6,.845,1),.52*(1.-smoothstep(1,61,p.y)));
                    return half4(col,1);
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
                    dye*=.92+.117*grain+.071*detail;
                }
                else if(style==5)
                {
                    dye=lerp(dye,float3(.47,.83,.97),.25*(1-sky)*(.5+.5*sin(p.y*.93+p.x*.44)));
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
