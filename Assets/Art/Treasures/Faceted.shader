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
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                half stripe = abs(frac(_Time.y * .63 + i.phase.y) * 3 - 1.5 - i.phase.x);
                half gleam = (1 - smoothstep(0,.11,stripe)) * .32;
                return half4(MixFog(i.color + gleam, i.fog),1);
            }
            ENDHLSL
        }
    }
}
