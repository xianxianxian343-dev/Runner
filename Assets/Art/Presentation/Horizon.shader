Shader "Mondstadt/Horizon"
{
    Properties
    {
        _MainTex ("风车城上空",2D) = "white" {}
        _BaseColor ("湖水",Color) = (.21176471,.70980394,.81960785,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CiderLake.hlsl"
            half4 _BaseColor;
            struct Output { float4 p : SV_POSITION; float3 direction : TEXCOORD0; };
            Output Vert(float3 p : POSITION)
            {
                Output o;
                o.p = TransformObjectToHClip(p);
                o.direction = p;
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                return half4(DistantHills(normalize(i.direction),_BaseColor.rgb),1);
            }
            ENDHLSL
        }
    }
}
