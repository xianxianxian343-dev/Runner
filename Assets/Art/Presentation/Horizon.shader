Shader "Mondstadt/Horizon"
{
    Properties { _MainTex ("风车城上空",2D) = "white" {} }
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
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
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
                float2 landUV = float2(.728+u*.313,clamp(.395+y*.75,.31,.62));
                half3 clouds = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,skyUV).rgb;
                half3 ridge = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,landUV).rgb;
                half3 air = lerp(ridge,clouds,smoothstep(.092,.155,y));
                half3 mist=unity_FogColor.rgb;
                air = lerp(air,mist,.48*(1-smoothstep(.015,.125,abs(y))));
                air = lerp(air,half3(.01,.26,.773),smoothstep(.25,.6,y));
                half3 lake = lerp(half3(.029,.51,.72),ridge,smoothstep(-.175,-.056,y)*.78);
                half3 view = lerp(lake,air,smoothstep(-.061,-.023,y));
                // 跑道尽头与远山同色，隐藏循环铺路的接缝。
                float horizon = (1-smoothstep(.104,.43,abs(u))) * (1-smoothstep(.033,.148,abs(y+.016)));
                return half4(lerp(view,mist,horizon),1);
            }
            ENDHLSL
        }
    }
}
