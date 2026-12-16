Shader "Mondstadt/Caravan/WanderGoods"
{
    // 只使用本地坐标与 Blender 烘焙的顶点色。物体池反复移到场景前端也不会改变木纹。
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

        struct Input
        {
            float3 p : POSITION;
            float3 n : NORMAL;
            float2 uv : TEXCOORD0;
            half4 pigment : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Output
        {
            float4 clip : SV_POSITION;
            float3 world : TEXCOORD0;
            float3 local : TEXCOORD1;
            half3 norm : TEXCOORD2;
            half fog : TEXCOORD3;
            half4 ink : COLOR;
            nointerpolation float finish : TEXCOORD4;
        };
        ENDHLSL

        Pass
        {
            Name "TravelDay"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma editor_sync_compilation
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            Output Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;
                o.local=v.p;
                o.world=TransformObjectToWorld(v.p);
                o.clip=TransformWorldToHClip(o.world);
                o.norm=TransformObjectToWorldNormal(v.n);
                o.fog=ComputeFogFactor(o.clip.z);
                o.ink=half4(SRGBToLinear(v.pigment.rgb),v.uv.y);
                o.finish=v.uv.x;
                return o;
            }

            float Dye(float2 uv)
            {
                float3 a=frac(uv.xyx*float3(.2123,.1087,.1778));
                a+=dot(a,a.zxy+19.61);
                return frac((a.x+a.y)*a.z);
            }

            float Brush(float2 uv)
            {
                float2 p=floor(uv),w=frac(uv);
                w=w*w*(3-2*w);
                return lerp(lerp(Dye(p),Dye(p+float2(1,0)),w.x),
                            lerp(Dye(p+float2(0,1)),Dye(p+1),w.x),w.y);
            }

            // 低频弯脊表现木瘤绕纹，细纤维在像素过小时渐隐。切换视距时不产生闪烁。
            half3 Timber(half3 hue,float2 uv,half detail)
            {
                float bow=Brush(uv*float2(2.1,5.8));
                float2 grain=float2(uv.x*3.7,uv.y*36.1+1.07*bow);
                float waves=Brush(grain);
                float stroke=smoothstep(.65,.76,waves);
                float cut=1-smoothstep(.16,.33,waves);
                half3 warm=hue*(.86+.28*bow);
                return warm*(1+detail*(.137*stroke-.227*cut+.182*(waves-.48)))+
                       half3(.026,.012,.005)*stroke*detail;
            }

            half4 Frag(Output i) : SV_Target
            {
                float3 p=i.local;
                half3 n=normalize(i.norm);
                half3 eye=normalize(_WorldSpaceCameraPos-i.world);
                int k=(int)round(i.finish);
                half3 c=i.ink.rgb;
                Light key=GetMainLight(TransformWorldToShadowCoord(i.world));
                half ndl=dot(n,key.direction);
                half sun=key.shadowAttenuation*(.69*smoothstep(-.145,.09,ndl)+.31*smoothstep(.24,.69,ndl));
                half sky=saturate(i.ink.a);
                half3 shade=lerp(half3(.56,.616,.804),half3(1.103,1.037,.946),sun);
                half detail=1-smoothstep(8.,22.,length(i.world-_WorldSpaceCameraPos));
                half rim=1-abs(dot(n,eye));
                // 板材按本地纹理方向取样，轴号对应 atelier.py 的 OAK_X / OAK_Z / OAK_Y。
                if(k>=1 && k<=3)
                {
                    float2 uv=k==1 ? float2(p.x,p.y+.719*p.z) : k==2 ?
                              float2(p.y,p.x-.662*p.z) : float2(p.z,p.y+.722*p.x);
                    c=Timber(c,uv,detail);
                }
                else if(k==4 || k==5)
                {
                    half sparkle=pow(saturate(dot(n,normalize(eye+key.direction))),19.);
                    half band=smoothstep(.615,.68,rim);
                    half3 metal=k==4 ? half3(.134,.172,.237) : half3(.44,.29,.104);
                    c+=metal*(.33*band+.63*sparkle)*(.68+.32*sun);
                    shade=lerp(shade,1.,k==4 ? .19 : .52);
                }
                else if(k==6 || k==10)
                {
                    float2 weave=float2(17*p.x+4*p.z,11*p.z-8*p.y);
                    c*=1+.17*(Brush(weave)-.5)*detail;
                    c+=half3(.059,.041,.019)*rim*rim;
                }
                else if(k==9)
                {
                    float2 uv=float2(p.x,p.y+.743*p.z);
                    float curl=Brush(uv*4);
                    float fiber=Brush(float2(p.x*9,uv.y*63+2.1*curl));
                    c*=.945+.151*curl+detail*(.395*(fiber-.5)-.163*(1-smoothstep(.149,.267,fiber)));
                    shade=lerp(shade,half3(1.041,.982,.879),.31);
                }
                else if(k==7 || k==8)
                {
                    // 珐琅指令在树荫里保持可读，避免金币和招牌都过曝成白片。
                    shade=lerp(shade,1.,k==8 ? .91 : .52);
                    if(k==8)c+=.084*c;
                }
                else if(k==11 || k==12)
                {
                    // 迎面商队的暖灯微闪，冲坡的风羽沿行进方向依次亮起。不产生额外灯光或批次。
                    half pulse=k==11 ? .58+.42*sin(_Time.y*4.24) :
                                          smoothstep(.41,.93,sin(_Time.y*4.57-p.z*4.13));
                    c=c*(1.08+.191*pulse)+(k==11 ? half3(.22,.116,.035) : half3(.013,.116,.086))*pulse;
                    shade=1.;
                }
                half3 rgb=c*shade*lerp(.34,1.,sky);
                return half4(MixFog(rgb,i.fog),1.);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Shadow
            #pragma fragment Inkless
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection;
            float3 _LightPosition;
            float4 Shadow(Input v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p=TransformObjectToWorld(v.p);
                float3 n=TransformObjectToWorldNormal(v.n);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDir=normalize(_LightPosition-p);
                #else
                    float3 lightDir=_LightDirection;
                #endif
                float4 h=TransformWorldToHClip(ApplyShadowBias(p,n,lightDir));
                #if UNITY_REVERSED_Z
                    h.z=min(h.z,UNITY_NEAR_CLIP_VALUE*h.w);
                #else
                    h.z=max(h.z,UNITY_NEAR_CLIP_VALUE*h.w);
                #endif
                return h;
            }
            half4 Inkless() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Depth
            #pragma fragment Inkless
            #pragma multi_compile_instancing
            float4 Depth(Input v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                return TransformObjectToHClip(v.p);
            }
            half4 Inkless() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
