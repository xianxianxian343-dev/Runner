Shader "Mondstadt/Wilds/Windbloom"
{
    Properties { _MainTex ("风花图集", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Pass
        {
            Name "Canopy"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            // 首屏可见的整片街道和植被等编辑器编完当前变体再绘制。
            #pragma editor_sync_compilation
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "WildsSurface.hlsl"

            Painted Vert(Brush v)
            {
                float t=_Time.y;
                int k=Kind(v.tint.a);
                float phase=v.p.x*.61+v.p.z*.77;
                if(k==CURRENT)
                {
                    // 蝶翅根部的权重为零，翼尖随同一只蝶的相位振动。
                    float beat=t*17+v.data.w;
                    v.p += float3(.27*sin(t+v.data.w),.13*sin(t*2.7+v.data.w),.14*cos(t*1.3+v.data.w));
                    v.p.y += sin(beat)*v.data.z*.79;
                    v.p.x -= (1-cos(beat))*.37*sign(v.n.x)*v.data.z;
                }
                else
                {
                    float gust=sin(phase+t*1.7)+.33*sin(phase*2.81+t*3.6);
                    v.p.x += v.data.z*(gust+.31);
                    v.p.z += v.data.z*.49*cos(phase*1.7+t*1.9);
                    v.p.y += v.data.z*.18*gust;
                }
                return ToWorld(v);
            }

            half4 Frag(Painted i) : SV_Target
            {
                half4 swatch=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.data.xy);
                clip(swatch.a-.46);
                int k=Kind(i.tint.a);
                half3 c=LinearToSRGB(swatch.rgb)*i.tint.rgb;
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half d=dot(normalize(i.n),sun.direction);
                half l=saturate(.42+.53*d+.22*smoothstep(.34,.41,d));
                l *= lerp(.21,1,sun.shadowAttenuation);
                if(k==LEAF) l=lerp(l,saturate(.50+i.n.y*.53),.52);
                if(k==GLOW || k==CURRENT) l=.96;
                half3 rgb=LitPigment(c,l);
                return half4(Atmosphere(rgb,i.world,i.fog),1);
            }
            ENDHLSL
        }
    }
}
