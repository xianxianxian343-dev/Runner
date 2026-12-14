Shader "Mondstadt/Petals"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Output { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            Output Vert(float3 phase : POSITION, float2 corner : TEXCOORD0, float4 style : COLOR)
            {
                Output o;
                // 在前方 30 米内循环。花瓣从道路两侧掠过，减少对中间障碍的干扰。
                float t = _Time.y;
                float theta = 6.283 * style.z + t*(2.4+style.w);
                float x = frac(phase.x + t*.083)*16-8;
                float y = .17 + 5.55*frac(phase.y - t*.072) + .23*sin(theta);
                float z = 1 + frac(phase.z - (_WorldSpaceCameraPos.z+t*.44)/30)*30;
                float alpha = smoothstep(1.25,3.4,z)*(1-smoothstep(18,30,z)) * (.23+.77*smoothstep(.55,1.68,abs(x)));
                alpha *= smoothstep(.1,.66,y)*smoothstep(0,.84,8-abs(x));
                float a = sin(theta)*.72+style.y*4;
                float2 size = float2(.027+.055*style.x,.009+.014*style.z) * corner;
                size.y *= .58+.42*sin(theta*1.83);
                float2 delta = float2(size.x*cos(a)-size.y*sin(a),size.x*sin(a)+size.y*cos(a));
                o.clip = TransformWorldToHClip(float3(x+delta.x,y+delta.y,z+_WorldSpaceCameraPos.z));
                o.uv=corner;
                half3 c = style.x>.88 ? half3(.6,.93,.29) : (style.y>.69 ? half3(1,.85,.49) : half3(1,1,.965));
                o.color=half4(c,alpha*.87);
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                float d = abs(i.uv.x)*.48 + dot(i.uv,i.uv)*.68;
                return half4(i.color.rgb,i.color.a*(1-smoothstep(.56,.99,d)));
            }
            ENDHLSL
        }
    }
}
