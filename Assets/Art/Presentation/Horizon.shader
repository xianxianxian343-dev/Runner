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
                float3 ray = normalize(i.direction);
                float y=ray.y;
                float u=ray.x;
                // 远山与云层取自同一幅场景原画。少量水平飘动保留固定的地平线。
                float2 skyUV = float2(.603+u*.36 + .022*sin(_Time.y*.076),min(.997,.737+y*.93));
                half3 clouds = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,skyUV).rgb;
                half3 ridge = Ridge(ray);
                half3 air = lerp(ridge,clouds,smoothstep(.092,.155,y));
                half3 mist=unity_FogColor.rgb;
                air = lerp(air,mist,.48*(1-smoothstep(.015,.125,abs(y))));
                air = lerp(air,half3(.01,.26,.773),smoothstep(.25,.6,y));
                half3 lake = CiderLake(ray,_BaseColor.rgb,ridge);
                half3 view = lerp(lake,air,smoothstep(-.068,-.031,y));
                return half4(HorizonFade(ray,view),1);
            }
            ENDHLSL
        }
    }
}
