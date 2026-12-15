Shader "Mondstadt/Lakeside/Whitewater"
{
    SubShader
    {
        Tags { "Queue"="Transparent-99" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Morning.hlsl"

            struct Output { float4 clip : SV_POSITION; float3 positionWS : TEXCOORD0; };
            Output Vert(float3 vertex : POSITION)
            {
                Output o;
                o.positionWS=TransformObjectToWorld(vertex);
                o.clip=TransformWorldToHClip(o.positionWS);
                return o;
            }
            half4 Frag(Output input) : SV_Target
            {
                float t=_Time.y;
                float2 p=input.positionWS.xz;
                float d=distance(p,_WorldSpaceCameraPos.xz);
                float2 screen=GetNormalizedScreenSpaceUV(input.clip.xy);
                float2 uv=p*float2(1.1,3.12);
                float bank=Wash(p*.4+float2(.2,-.3)*t);
                float wave=sin(uv.y+.27*uv.x+bank*2.27-t*1.48);
                float brush=Wash(uv*float2(.85,2.14)+float2(t*.29,wave-t*.62));
                float furrow=Wash(p*float2(.91,6.16)+float2(-t*.36,wave+t));
                // 水下几何与岸上共用网格和角速度。只扭曲不透明颜色缓冲里的镜像，
                // 不用第二台摄像机，也不移动用户界面和水线以上的建筑。
                float amp=.32+.68*(1-smoothstep(18,60,d));
                float2 delta=float2(brush-.5,furrow-.5)*float2(.015,.028)*amp;
                float3 mirror=SampleSceneColor(saturate(screen+delta));
                float3 water=lerp(float3(.015,.731,.678),float3(.016,.401,.728),smoothstep(18,82,d));
                water+=float3(.002,.119,.09)*(bank-.33);
                float reflected=lerp(.38,.73,smoothstep(20,81,d));
                float3 color=lerp(water,mirror*float3(.69,.87,.90),reflected);
                color=lerp(color,water,.12*wave+.20*brush);
                float edgeStroke=smoothstep(.67,.83,furrow+.09*wave);
                float sun=smoothstep(.81,.98,.12*brush+.88*furrow+.06*wave);
                float patch=smoothstep(.53,.73,bank*.44+.65*brush);
                float shine=saturate(edgeStroke*(.18+.56*patch)+sun*.69);
                color=lerp(color,float3(.94,1,1),shine*(1-smoothstep(52,111,d)));
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
