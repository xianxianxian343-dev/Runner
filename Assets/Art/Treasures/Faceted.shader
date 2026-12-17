Shader "Mondstadt/Faceted"
{
    Properties { [PerRendererData] _Dye("羽翼染色",Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Input
            {
                float3 position : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output
            {
                float4 clip : SV_POSITION;
                half3 color : COLOR;
                half2 phase : TEXCOORD0;
                half fog : TEXCOORD1;
            };
            CBUFFER_START(UnityPerMaterial)
                half _Dye;
            CBUFFER_END

            // 把原有青色调的切面作为染色遮罩。保留金色翼弓、白色高光与各羽片的明暗。
            half3 Feathers(half3 c)
            {
                if (_Dye<.5h || c.r>=min(c.g,c.b)) return c;
                half deep = max(c.g,c.b);
                half tip = smoothstep(.19h,.89h,c.r);
                half3 body = _Dye<1.5h ? half3(1,.29h,.19h) :
                             _Dye<2.5h ? half3(.66h,.45h,1) : half3(.21h,.64h,1);
                half3 edge = _Dye<1.5h ? half3(1,.87h,.50h) :
                             _Dye<2.5h ? half3(.46h,1,.94h) : half3(.95h,1,1);
                half3 tint = lerp(body,edge,tip);
                return saturate(lerp(c,tint*deep+.064h*tip,smoothstep(.015h,.17h,deep-c.r)));
            }

            // 「九章花冠」只在奖励翼上启用。由原网格的切面深浅分出石榴红釉、蔷薇薄片、
            // 珠母白羽尖和金色镶条。保留原顶点法线，转弯时前缘与羽片会分别受光。
            half3 RoseGlass(half3 c,half span,half light)
            {
                half value=.61h*max(c.g,c.b)+.39h*c.r+.044h*span;
                half3 red=lerp(half3(.24h,.075h,.186h),half3(.72h,.174h,.323h),
                               smoothstep(.19h,.56h,value));
                red=lerp(red,half3(1,.564h,.62h),smoothstep(.50h,.79h,value));
                red=lerp(red,half3(1,.973h,.863h),smoothstep(.77h,.99h,value));
                half3 gilding=lerp(half3(.60h,.29h,.17h),half3(1,.774h,.446h),
                                   smoothstep(.31h,.77h,c.g));
                gilding=lerp(gilding,half3(1,.992h,.888h),smoothstep(.77h,.985h,c.g));
                half3 ink=c.r>=min(c.g,c.b) ? gilding : red;
                return SRGBToLinear(ink)*(.74h+.35h*smoothstep(-.34h,.59h,light));
            }

            // 以羽片坐标刻入九瓣风花。三倍角给出三片稍长的主瓣，再取三倍角排开九瓣。
            // 用连续多项式代替极角和扇区取模，花纹穿过轴线时不会出现接缝。
            half3 Laureate(half3 ink,float2 p)
            {
                const half3 gold=half3(.97h,.635h,.221h);
                const half3 pearl=half3(1,.966h,.792h);
                const half3 garnet=half3(.206h,.014h,.056h);
                float edge=max(.001,length(fwidth(p))*.48);
                float2 q=p-float2(.755,.045);
                float radius=length(q);
                float u=q.y/max(.0001,radius);
                float three=u*(4*u*u-3);
                float nine=three*(4*three*three-3);
                float radial=(radius-.107-.010*three)/(.073+.010*three);
                float leaf=1-radial*radial-.69*(1-nine);
                float soft=max(.065,edge*35);
                half mask=smoothstep(-soft,soft,leaf);
                half inner=smoothstep(.34-soft,.34+soft,leaf);

                // 金线沿翼弓向外扬起，两侧花瓣从深红底釉里浮出，星蕊压在瓣尖之上。
                float thread=.045+.225*q.x+.308*q.x*q.x;
                float separation=abs(p.y-thread);
                half silk=(1-smoothstep(.004-edge,.004+edge,separation))*smoothstep(.20,.42,p.x);
                ink=lerp(ink,gold,silk*.87h);
                ink=lerp(ink,garnet,(1-smoothstep(.165,.228,radius))*.77h);
                half ring=1-smoothstep(.004-edge,.004+edge,abs(radius-.204));
                ink=lerp(ink,gold,ring*.89h);
                ink=lerp(ink,gold,mask);
                ink=lerp(ink,lerp(half3(.87h,.151h,.229h),pearl,smoothstep(.046,.139,radius)),inner);
                float2 star=abs(q)*float2(1.35,1);
                float cut=star.x+star.y+25*star.x*star.y;
                ink=lerp(ink,pearl,1-smoothstep(.068-edge,.068+edge,cut));

                // 丝光跟随翼面，从翼根扫向翼梢。三个小菱星随同一束光依次点亮。
                half wave=.5h+.5h*cos(4.28*p.x-2.55*p.y-2.42*_Time.y);
                half beam=wave*wave;
                beam*=beam;
                beam*=beam;
                float sparkle=p.x<.75 ? .406 : p.x<1.19 ? 1.073 : 1.291;
                float2 glintDelta=abs(float2(p.x-sparkle,p.y-thread))*float2(1.54,1);
                float size=.047+.034*beam;
                half dust=1-smoothstep(size-edge,size+edge,glintDelta.x+glintDelta.y+31*glintDelta.x*glintDelta.y);
                ink=lerp(ink,pearl,dust);
                return ink+beam*(.083h*pearl+.17h*ink)+dust*beam*.24h;
            }

            Output Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;
                o.clip = TransformObjectToHClip(v.position);
                float3 n = TransformObjectToWorldNormal(v.normal);
                half light = dot(n, half3(-.46h,.58h,-.66h));
                // Blender 写出的 FBX 顶点颜色采用 sRGB，进线性管线后保留切面的原色。
                o.color = SRGBToLinear(Feathers(v.color.rgb)) * (.77h + .34h * smoothstep(-.22h,.52h,light));
                o.phase = half2(v.position.x*.9h+v.position.y*1.18h, GetObjectToWorldMatrix()._m23 * .059);
                UNITY_BRANCH if (_Dye>3.5h)
                {
                    // 左右翼共用镜像绘制坐标。局部深度补偿羽片的叠层与后掠，随翼骨一起折叠。
                    o.phase=half2(abs(v.position.x),v.position.y-.32h*v.position.z);
                    o.color=RoseGlass(v.color.rgb,o.phase.x,light);
                }
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                UNITY_BRANCH if (_Dye>3.5h)
                    return half4(MixFog(Laureate(i.color,i.phase),i.fog),1);
                half stripe = abs(frac(_Time.y * .63 + i.phase.y) * 3 - 1.5 - i.phase.x);
                half gleam = (1 - smoothstep(0,.11,stripe)) * .32;
                return half4(MixFog(i.color + gleam, i.fog),1);
            }
            ENDHLSL
        }
    }
}
