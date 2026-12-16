Shader "Mondstadt/Wilds/Windland"
{
    Properties
    {
        _MainTex ("地貌笔触", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "WildsSurface.hlsl"
        ENDHLSL
        Pass
        {
            Name "Daylight"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            // 首屏可见的整片街道和植被等编辑器编完当前变体再绘制。
            #pragma editor_sync_compilation
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            Painted Vert(Brush v)
            {
                SurfaceMotion(v);
                return ToWorld(v);
            }

            half4 Wash(float2 v) { return SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,v); }

            half Line(float d,float r)
            {
                float aa=max(.0005,.58*fwidth(d));
                return 1-smoothstep(r-aa,r+aa,abs(d));
            }

            half Ashlar(float2 p)
            {
                float2 tile=p*float2(.71,1.21);
                tile.x += frac(floor(tile.y)*.5);
                float2 edge=.5-abs(frac(tile)-.5);
                return 1-smoothstep(.004,.028,min(edge.x*1.6,edge.y));
            }

            // 古路上的八叶风纹刻盘只在两排障碍物的间隙出现，降低对星币路线的干扰。
            half Dial(float2 p)
            {
                float2 a=float2(abs(p.x),abs(frac(p.y*.1)-.5)*10);
                float r=length(a);
                float2 b=float2(max(a.x,a.y),min(a.x,a.y));
                float2 v=b.y>.4142*b.x ? float2(b.x+b.y,b.x-b.y)*.7071 : b;
                float petals=Line(abs(v.x-.65)+v.y*2.25-.47,.023);
                float rings=Line(r-1.41,.017)+Line(r-1.29,.032)+Line(r-.25,.025);
                float dots=1-smoothstep(.08,.12,abs(v.x-1.36)+v.y*1.1);
                return saturate(petals+rings+dots);
            }

            half3 Trail(half3 c,float2 p,int k,half nearDetail,half4 wash)
            {
                float x=abs(p.x);
                half4 ink=Wash(p*float2(.21,.18));
                half3 brass=half3(.86,.683,.415);
                half3 chalk=half3(1,.944,.746);
                half border=smoothstep(2.76,3.95,x);
                if(k==PATH)
                {
                    // 不规则碎石用底纹的蓝、透明通道分开控制轮廓与明度，交界处长出苔草。
                    half gravel=smoothstep(.12,.27,ink.b)*smoothstep(.50,.59,wash.r+.19*ink.g);
                    c += (wash.r-.52)*half3(.19,.22,.24)+(wash.g-.5)*.045;
                    c += gravel*(ink.a-.30)*.134*nearDetail;
                    c *= 1-.048*nearDetail*(1-smoothstep(.042,.30,ink.b));
                    half verge=smoothstep(3.01,3.35,x+.63*(wash.g-.5));
                    c=lerp(c,half3(.612,.717,.323)+(wash.r-.5)*.35,verge);
                    c *= .99+.035*smoothstep(.62,.65,ink.g);
                }
                if(k==PLANKS)
                {
                    float z=frac(p.y*3);
                    float seam=min(z,1-z);
                    float plank=floor(p.y*3);
                    float grain=sin(z*25+sin(p.x*1.5+plank)*2.3+wash.r*17+wash.g*3);
                    float nail=length(float2(x-2.66,(z-.5)*.31));
                    c *= .98+.051*sin(plank*61.7)+(.031*grain+.22*(wash.r-.49))*nearDetail;
                    c *= 1-.34*(1-smoothstep(.015,.058,seam))*nearDetail;
                    c += .091*Line(z-.063,.018)*nearDetail;
                    c *= 1-.44*Line(nail,.039)*nearDetail;
                    c += .14*Line(nail,.026)*nearDetail;
                }
                if(k==MARBLE)
                {
                    half pattern=Ashlar(p*.85);
                    c += .12*(wash.r-.41)+.072*(ink.g-.5);
                    c *= 1-.14*pattern*nearDetail;
                    c *= 1-.16*smoothstep(2.87,3.63,x);
                    c += ((ink.a-.5)*.033+smoothstep(.61,.66,ink.g)*.027)*nearDetail;
                    c=lerp(c,half3(.302,.530,.584),.26*Dial(p)*nearDetail);
                    c=lerp(c,half3(.401,.555,.438),smoothstep(.58,.67,ink.g)*.37*border);
                    c *= 1-.12*Line(x-3.06,.235);
                    c += .11*Line(x-3.24,.026)*nearDetail;
                }
                // 保持与城内跑道相同的三条车道。远景逐渐淡出细线，抑制像素级闪烁。
                float station=abs(frac(p.y*.25)-.5)*4;
                // 在每段首尾留一条横向收口，避免相邻铺装和色温在一条直线上生硬切换。
                float joint=abs(frac(p.y/40+.5)-.5)*40;
                half lip=Line(joint,.23);
                c=lerp(c,half3(.68,.642,.56)+.11*(wash.g-.5),lip);
                c=lerp(c,half3(.961,.806,.53),.77*Line(joint-.16,.023));
                c=lerp(c,half3(.446,.397,.322),.33*Line(joint-.24,.031));
                half hem=Line(x-2.85,k==PATH ? .043 : .061);
                half diamond=Line(abs(x-2.85)*1.55+station-.30,.029);
                c=lerp(c,brass,.81*hem);
                c=lerp(c,chalk,nearDetail*.74*saturate(Line(x-2.85,.022)+diamond));
                half mark=1-smoothstep(.086,.122,abs(x-1)*1.65+station);
                half guide=Line(x-1,.014)*smoothstep(.32,.56,station)*(1-smoothstep(1.6,1.86,station));
                return lerp(c,chalk,nearDetail*(.69*mark+.39*guide));
            }

            half3 Water(Painted i,int k,half shadow)
            {
                float t=_Time.y;
                float3 p=i.world;
                float2 uv=i.data.xy;
                half3 c=i.tint.rgb;
                if(k==CASCADE)
                {
                    half splash=Wash(float2(uv.x*.23,uv.y*.06+t*.29)).g;
                    half jet=Wash(float2(uv.x*.63-t*.016,uv.y*.04+t*.37)).r;
                    half laces=smoothstep(.44,.49,min(splash,jet));
                    half foam=saturate(laces*.65+i.data.z+smoothstep(.62,.68,jet)*.41);
                    c=lerp(c,half3(.917,.996,1),foam);
                }
                else
                {
                    float2 a=p.xz*float2(.108,.29);
                    half4 ripples=Wash(a+float2(.024*t,.042*t));
                    half wave=Wash(a*.53+float2(-.072*t,.037*t)).g;
                    half foam=smoothstep(.65,.82,ripples.g*.53+wave*.47);
                    half glint=1-smoothstep(.00,.11,ripples.b);
                    half shine=glint*smoothstep(.52,.66,wave);
                    c += (wave+ripples.r-.96)*half3(.24,.26,.18);
                    c *= lerp(half3(.52,.76,.92),1,shadow);
                    float3 ray=normalize(_WorldSpaceCameraPos-p);
                    half edge=smoothstep(.25,.99,1-ray.y);
                    c=lerp(c,half3(.49,.808,.921),.59*edge);
                    c=lerp(c,half3(.907,1,1),saturate(foam+.76*shine+.52*i.data.z));
                }
                return c;
            }

            // 静态街区把未使用的 UV.w 设为 -1。砌块与陶瓦在物体表面投影，
            // 覆盖的像素过少时按足迹淡出砖线，远处按石块平均色呈现。
            half3 CityBrush(half3 c,float2 brick,float aa,int k,half detail,half4 wash)
            {
                brick.x+=.5*frac(floor(brick.y)*.5)*2;
                float2 id=floor(brick);
                float2 h=frac(id*float2(.1631,.1175));
                h+=dot(h,h.yx+17.91);
                half hash=frac(h.x*h.y*11.6);
                float2 edges=frac(brick);
                float2 d=min(edges,1-edges);
                float t=min(d.x*1.6,d.y);
                float facing=min((1-edges.x)*1.6,edges.y);
                half mask=(1-smoothstep(.06,.24,aa))*(.41+.59*detail);
                half cut=1-smoothstep(.013-aa,.043+aa,t);
                half lip=1-smoothstep(.04-aa,.069+aa,facing);
                half contrast=k==ROOF?.225:.186;
                c*=1+mask*(.083*lip-contrast*cut+(hash-.5)*.095);
                c+=mask*.071*(wash.g-.5);
                return c;
            }

            half4 Frag(Painted i) : SV_Target
            {
                float3 p=i.world;
                half3 n=normalize(i.n);
                int k=Kind(i.tint.a);
                Light sun=GetMainLight(TransformWorldToShadowCoord(p));
                half ndl=dot(n,sun.direction);
                half sunlight=(.78*smoothstep(-.13,.06,ndl)+.22*smoothstep(.49,.55,ndl))*sun.shadowAttenuation;
                half3 c=i.tint.rgb;
                // 导数需要同一像素组的邻点。先统一算足迹，再进入材质分支，
                // 避免 DX11 在木梁、瓦片交界读到未初始化的相邻像素。
                float2 wall=abs(n.x)>.7 ? p.zy : p.xy;
                float2 plane=abs(n.y)>.61 ? p.xz : wall;
                float2 surfaceUV=k==ROOF ? float2(abs(n.x)>abs(n.z) ? p.z:p.x,p.y) : plane;
                float2 brick=surfaceUV*(k==ROOF ? float2(2.82,3.60) : float2(1.315,2.50));
                float2 footprint=fwidth(brick);
                float brickAA=max(.001,.59*max(footprint.x,footprint.y));
                if(k==POOL || k==CASCADE)
                    return half4(Atmosphere(Water(i,k,sun.shadowAttenuation),p,i.fog),1);
                half detail=1-smoothstep(14,46,distance(p,_WorldSpaceCameraPos));
                half4 wash=Wash(plane*.071);
                if(k==PATH || k==PLANKS || k==MARBLE)
                {
                    c=Trail(c,p.xz,k,detail,wash);
                    sunlight=lerp(sunlight,1,.12);
                    if (k==PATH)
                    {
                        half fleck=Wash(p.xz*.097+_Time.y*.008).g;
                        sunlight += (1-sunlight)*smoothstep(.53,.66,fleck)*.41;
                    }
                }
                if(k==STONE || k==CLIFF || k==DRIFTING)
                {
                    c += .133*(wash.r-.53)+.067*(wash.g-.47);
                    c *= .991+.029*smoothstep(.60,.65,wash.g);
                    if(k==CLIFF)
                    {
                        half moss=smoothstep(.65,.74,n.y*.70+wash.r*.44+wash.g*.19);
                        c=lerp(c,lerp(half3(.286,.477,.314),half3(.702,.771,.337),wash.r),moss);
                        c *= 1-.15*(1-smoothstep(.037,.14,wash.b))*smoothstep(.46,.64,wash.g)*detail;
                    }
                    if(k==STONE && abs(n.y)<.46 && i.data.w>=0)
                    {
                        c *= 1-.112*Ashlar(wall)*detail;
                        half moss=smoothstep(.59,.71,.56*wash.r+.44*wash.g+.17*saturate(1-p.y));
                        c=lerp(c,half3(.381,.539,.363),moss*.57);
                        c *= 1-.079*(1-smoothstep(.031,.119,wash.b))*step(.51,wash.g)*detail;
                        c *= lerp(half3(.72,.79,.85),1,smoothstep(0,.71,p.y));
                    }
                    if(k==DRIFTING)
                    {
                        c += .16*(wash.g-.47);
                        c *= lerp(half3(.67,.74,.89),1,saturate(n.y+.56));
                    }
                }
                if(k==GRASS)
                {
                    half4 splatter=Wash(p.xz*.146);
                    c += .21*(wash.r-.51)+.079*(wash.g-.5);
                    c=lerp(c,c*half3(1.23,1.07,.79),smoothstep(.55,.61,splatter.r));
                    c *= 1+.081*detail*smoothstep(.58,.64,splatter.g);
                    c += .035*detail*step(.81,splatter.g);
                    c *= 1-i.data.z*half3(.91,.69,.38);
                    if(p.y < -.08)
                    {
                        half deep=smoothstep(.11,2.97,-p.y);
                        c=lerp(c,half3(.29,.462,.572)+(wash.r-.46)*.17,deep*.87);
                    }
                }
                if(k==LEAF)
                {
                    half splotch=Wash(p.xz*.12+p.y*.065+_Time.y*.003).g;
                    c *= half3(.90,.942,.966)+smoothstep(.49,.54,splotch)*half3(.18,.16,.032);
                    sunlight=lerp(sunlight,saturate(.39+n.y*.61),.45);
                }
                if(k==TIMBER || k==BARK)
                {
                    float2 uv=wall;
                    if(k==TIMBER) uv=plane.yx;
                    half grain=Wash(uv*float2(.27,.026)).g-.5;
                    c *= 1+detail*(.241*grain-.079*step(grain,-.17));
                    if(k==BARK && c.r>.71)
                    {
                        half4 birch=Wash(wall*float2(.199,.698));
                        half flecks=smoothstep(.58,.63,birch.g*.82+birch.r*.18);
                        c=lerp(c,half3(.241,.253,.241),flecks*.67);
                    }
                    if(k==BARK)
                    {
                        half moss=smoothstep(.45,.55,wash.g)*(1-smoothstep(.18,1.57,p.y));
                        c=lerp(c,half3(.367,.502,.228),moss*.68);
                    }
                }
                if(k==BRASS)
                {
                    c += .13*smoothstep(.45,.62,ndl);
                    sunlight=lerp(sunlight,.85,.39);
                }
                if(k==RIBBON || k==CLOTH)
                    c *= .98+.064*sin(p.x*7+p.z*3+p.y*5);
                if(k==ROOF && i.data.w>=0)
                {
                    float2 shingles=float2((p.x+p.z)*2,p.y*4);
                    c *= 1-.121*Ashlar(shingles)*detail;
                }
                if(i.data.w<-.5 && (k==STONE || k==ROOF || k==TIMBER))
                {
                    if(k==TIMBER)
                    {
                        half grain=Wash(plane*float2(.024,.522)+.17).g;
                        c*=1+(grain-.51)*.21*detail;
                    }
                    else c=CityBrush(c,brick,brickAA,k,detail,wash);
                }
                half3 rgb=LitPigment(c,sunlight);
                if(k==GLOW)
                {
                    rgb=c;
                    if(c.r>.81 && c.g>.55 && c.b<.72)
                        rgb.g += .046*sin(_Time.y*4.2+p.z)+.023*sin(_Time.y*8.36+p.x);
                }
                if(k==CRYSTAL)
                {
                    half rim=1-abs(dot(n,normalize(_WorldSpaceCameraPos-p)));
                    half inner=smoothstep(.6,.97,rim);
                    half vein=smoothstep(.67,.72,wash.g);
                    rgb=lerp(rgb,c,.37)+half3(.037,.099,.125)+.26*inner+vein*.22;
                    rgb *= lerp(half3(.53,.69,.93),1,smoothstep(.16,1.78,p.y));
                }
                return half4(Atmosphere(rgb,p,i.fog),1);
            }
            ENDHLSL
        }

        // 主光源和深度通道复用相同位移函数，风车转动时投影跟着帆布走。
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Shadow
            #pragma fragment Mask
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection;
            float3 _LightPosition;
            float4 Shadow(Brush v) : SV_POSITION
            {
                SurfaceMotion(v);
                float3 p=TransformObjectToWorld(v.p);
                float3 n=TransformObjectToWorldNormal(v.n);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 l=normalize(_LightPosition-p);
                #else
                    float3 l=_LightDirection;
                #endif
                float4 h=TransformWorldToHClip(ApplyShadowBias(p,n,l));
                #if UNITY_REVERSED_Z
                    h.z=min(h.z,UNITY_NEAR_CLIP_VALUE*h.w);
                #else
                    h.z=max(h.z,UNITY_NEAR_CLIP_VALUE*h.w);
                #endif
                return h;
            }
            half4 Mask() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Depth
            #pragma fragment Mask
            float4 Depth(Brush v) : SV_POSITION
            {
                SurfaceMotion(v);
                return TransformObjectToHClip(v.p);
            }
            half4 Mask() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
