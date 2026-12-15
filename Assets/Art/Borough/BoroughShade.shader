Shader "Mondstadt/BoroughShade"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-80" }
        Pass
        {
            Name "SoftContact"
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite Off ColorMask RGB
            // 叠乘保留原有的石板纹理。随远景淡出为白色，不给雾罩染色。
            Blend DstColor Zero
            Offset -1,-1
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Input
            {
                float3 p : POSITION;
                float4 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 clip : SV_POSITION;
                half4 uv : TEXCOORD0;
                half fog : TEXCOORD1;
            };

            Varyings Vert(Input v)
            {
                Varyings o;
                o.clip=TransformObjectToHClip(v.p);
                o.uv=v.uv;
                o.fog=ComputeFogFactor(o.clip.z);
                return o;
            }

            half4 Frag(Varyings v) : SV_Target
            {
                half2 d=abs(v.uv.xy);
                half radius=lerp(dot(d,d),max(d.x,d.y),v.uv.w);
                half falloff=1-smoothstep(.01,1,radius);
                half3 ao=lerp(half3(1,1,1),half3(.24,.30,.49),falloff*v.uv.z);
                return half4(MixFogColor(ao,half3(1,1,1),v.fog),1);
            }
            ENDHLSL
        }
    }
}
