Shader "Mondstadt/Lakeside/Footing"
{
    Properties
    {
        _Strength ("阴影",Float)=1
        _Pattern ("风纹",Float)=1
    }
    SubShader
    {
        Tags { "Queue"="Transparent-86" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Strength;
                float _Pattern;
            CBUFFER_END
            struct Output { float4 pos:SV_POSITION; float2 st:TEXCOORD0; };
            Output Vert(float3 p:POSITION)
            {
                Output o;
                o.pos=TransformObjectToHClip(p);
                o.st=p.xy*2;
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                float2 q=i.st;
                float r=length(q);
                float shade=pow(saturate(1-r*r),2.7)*_Strength;
                // 风痕只沿背光的半边断续亮起，内侧的深影由两只鞋单独叠加。
                float phase=dot(q,float2(cos(_Time.y*.55),sin(_Time.y*.55)));
                float thickness=max(.009,fwidth(r));
                float loop=1-smoothstep(0,thickness*1.25,abs(r-.775));
                float inner=1-smoothstep(0,thickness,abs(r-.70));
                float light=loop*smoothstep(.08,.65,abs(phase)) + inner*.5*smoothstep(.43,.56,phase);
                light*=.50*_Pattern;
                return half4(half3(.017,.042,.066)*shade+half3(1,.81,.35)*light,saturate(shade+light));
            }
            ENDHLSL
        }
    }
}
