Shader "Windrise/GaleSilk"
{
    // 用顶点透明度控制丝带两端与星芒。暖白的边线在浅色路面上仍能读出青绿内层。
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+22" }
        Pass
        {
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Input { float3 pos : POSITION; half4 tint : COLOR; float2 uv : TEXCOORD0; };
            struct Varying { float4 clip : SV_POSITION; half4 tint : COLOR; float2 uv : TEXCOORD0; half fog : TEXCOORD1; };
            Varying Vert(Input v)
            {
                Varying o;
                o.clip=TransformObjectToHClip(v.pos);
                o.tint=v.tint;
                o.uv=v.uv;
                o.fog=ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 Frag(Varying i) : SV_Target
            {
                half across=abs(i.uv.y*2-1);
                half edge=smoothstep(.5h,.96h,across);
                half flash=smoothstep(.82h,.98h,cos(13*i.uv.x-8*_Time.y));
                half3 c=lerp(i.tint.rgb,half3(1.18h,1.14h,.9h),.6h*edge+.34h*flash);
                return half4(MixFog(c,i.fog),i.tint.a*(1-smoothstep(.8h,1.0h,across)));
            }
            ENDHLSL
        }
    }
}
