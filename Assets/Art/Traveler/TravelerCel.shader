Shader "Mondstadt/TravelerCel"
{
    Properties
    {
        [MainTexture] _BaseMap ("角色原色", 2D) = "white" {}
        _ShadeColor ("阴影色", Color) = (0.81,0.78,0.88,1)
        _Ink ("轮廓色", Color) = (0.245,0.16,0.235,1)
        _Width ("轮廓宽度", Range(0,0.006)) = 0.0025
        _Rim ("边缘光", Range(0,1)) = 0.30
        [HideInInspector] _PalmLight ("星核位置",Vector) = (0,0,0,0)
        [HideInInspector] _PalmColor ("星光色",Color) = (0,0,0,1)
        [HideInInspector] _PalmHeel ("掌根与强度",Vector) = (0,0,0,0)
        [HideInInspector] _PalmAxis ("腕到指根",Vector) = (0,0,0,0)
        [HideInInspector] _PalmSpan ("掌宽",Vector) = (0,0,0,0)
        _Fill ("面部补光", Range(0,1)) = 0
        _SkinWarmth ("肤色暖度", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _ShadeColor, _Ink;
            float4 _PalmLight;
            float4 _PalmHeel, _PalmAxis, _PalmSpan;
            half4 _PalmColor;
            half _Width, _Rim, _Fill, _SkinWarmth;
        CBUFFER_END
        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        struct VertexInput
        {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
            float2 uv : TEXCOORD0;
        };
        ENDHLSL

        Pass
        {
            Name "Traveler"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Interpolators
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half fog : TEXCOORD3;
            };
            Interpolators Vert(VertexInput v)
            {
                Interpolators o;
                o.positionWS = TransformObjectToWorld(v.vertex.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normal);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Frag(Interpolators i, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half3 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half3 n = normalize(i.normalWS) * IS_FRONT_VFACE(facing, 1.0h, -1.0h);
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                // 三档冷暖明暗保留手绘贴图。额外的脸部补光避免鼻翼和眼眶出现大块暗斑。
                Light sun = GetMainLight();
                half ndl = dot(n, sun.direction);
                half light = .77h * smoothstep(-.23h, -.13h, ndl) + .23h * smoothstep(.42h, .55h, ndl);
                half3 lit = baseColor * lerp(_ShadeColor.rgb, half3(1.02h,1.01h,.99h), lerp(light,1.0h,_Fill));
                // 初生之星的指尖、脸颊与肩部共用暖白底色。在线性空间筛去中性衣料、金饰和暗部。
                // 只让指定材质参与，头发和另一套衣装保持原画色彩。
                half skin = _SkinWarmth * smoothstep(.62h, .88h, baseColor.r)
                    * smoothstep(.03h, .084h, baseColor.r - baseColor.g)
                    * smoothstep(.02h, .089h, baseColor.g - baseColor.b)
                    * smoothstep(.28h, .51h, baseColor.b);
                half3 warmth = lerp(half3(1.0h, .74h, .71h), half3(.948h, .81h, .78h), saturate(.5h * ndl + .62h));
                lit *= lerp(half3(1,1,1), warmth, skin);
                half rim = smoothstep(.58h, .94h, 1.0h - saturate(dot(n, view)));
                lit += _Rim * rim * (1.0h - .65h * skin) * saturate(ndl + .32h) * half3(.94h,.83h,.58h);
                // 角色展示时星核给指尖和袖口一点反光，进跑道后强度为零。
                if (_PalmLight.w>0)
                {
                    float3 fromHand=_PalmLight.xyz-i.positionWS;
                    half nearGlow=saturate(1-dot(fromHand,fromHand)*38.);
                    if (_PalmHeel.w>0)
                    {
                        // 掌根轻压暖影，拇指球和小鱼际留出柔软的高光。四指节只压暗指缝和背光侧。
                        float3 arm=i.positionWS-_PalmHeel.xyz;
                        half h=dot(arm,_PalmAxis.xyz);
                        half x=dot(arm,_PalmSpan.xyz);
                        half peach=smoothstep(.61h,.846h,baseColor.r)*smoothstep(.035h,.128h,baseColor.r-baseColor.g)
                                *smoothstep(.285h,.495h,baseColor.b)*(1-smoothstep(.175,.226,length(arm)));
                        half pad=saturate(1.0h-length(half2((x-.35h)*2.32h,(h-.56h)*1.73h)));
                        half pink=saturate(.31h+.57h*smoothstep(.5h,.91h,h)+.21h*abs(x)-.3h*pad);
                        half socket=1.0h-smoothstep(.04h,.16h,abs(h-.96h+.23h*x*x));
                        half edge=1-smoothstep(.19h,.89h,saturate(dot(n,view)));
                        half3 shade=half3(.024h,.177h,.142h)*pink+
                                    half3(.065h,.105h,.094h)*(.64h*socket+edge)-half3(.048h,.045h,.01h)*pad;
                        lit*=1.0h-shade*peach*_PalmHeel.w;
                    }
                    // 星核最亮时也保留手指明暗和血色，袖口、饰边仍完整接收青色反射。
                    lit += _PalmColor.rgb * (.32h * nearGlow * nearGlow * _PalmLight.w * (1.0h - .88h * skin));
                }
                return half4(MixFog(lit, i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Ink"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            Offset 1,1
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(VertexInput v) : SV_POSITION
            {
                float3 ws = TransformObjectToWorld(v.vertex.xyz);
                // 特写下，指尖比脸离镜头更近。按视距限制墨线，避免遮住指甲和细小饰品。
                float width = min(_Width, .00142 * max(.01, -TransformWorldToView(ws).z));
                return TransformWorldToHClip(ws + TransformObjectToWorldNormal(v.normal) * width);
            }
            half4 Frag() : SV_Target { return _Ink; }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            Cull Off
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float3 _LightDirection;
            float4 Vert(VertexInput v) : SV_POSITION
            {
                float3 ws = TransformObjectToWorld(v.vertex.xyz);
                return TransformWorldToHClip(ApplyShadowBias(ws, TransformObjectToWorldNormal(v.normal), _LightDirection));
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
