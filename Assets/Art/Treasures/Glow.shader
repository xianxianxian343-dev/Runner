Shader "Mondstadt/Glow"
{
    Properties
    {
        _Tint ("光晕色", Color) = (1,.8,.2,.75)
        _Ring ("星环", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            half _Ring;
            CBUFFER_END
            struct Input { float3 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Output { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float opacity : TEXCOORD1; };
            Output Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;
                o.clip = TransformObjectToHClip(v.p);
                o.uv = 2*v.uv-1;
                float depth = -TransformWorldToView(TransformObjectToWorld(v.p)).z;
                o.opacity = 1 - smoothstep(30,56,depth);
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                half r = length(i.uv);
                half glow = pow(saturate(1-r),2) * 1.75;
                half ring = 1 - smoothstep(.005,.022,abs(r - .63 - .026*sin(_Time.y*4)));
                float2 axis = float2(sin(_Time.y*1.6),cos(_Time.y*1.6));
                float2 d = abs(i.uv - axis*.654);
                half spark = max(0,1 - min(d.x*28+d.y*6,d.y*28+d.x*6));
                half power = saturate(glow + _Ring*(.63*ring + spark));
                return half4(_Tint.rgb + spark, power * _Tint.a * i.opacity);
            }
            ENDHLSL
        }
    }
}
