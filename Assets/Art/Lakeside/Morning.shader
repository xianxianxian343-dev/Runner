Shader "Mondstadt/Lakeside/Morning"
{
    SubShader
    {
        Tags { "RenderType"="Background" "Queue"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Morning.hlsl"
            struct Varyings { float4 positionCS : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION)
            {
                Varyings o;
                o.positionCS=TransformObjectToHClip(p);
                o.ray=p;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                return half4(SkyPigment(normalize(i.ray),_Time.y),1);
            }
            ENDHLSL
        }
    }
}
