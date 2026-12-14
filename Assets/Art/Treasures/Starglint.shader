Shader "Mondstadt/Starglint"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            // 相加混合只增亮背景。四角星用距离函数绘制，不依赖粒子贴图的透明边缘。
            ZWrite Off
            Cull Off
            Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Input { float3 p : POSITION; half4 tint : COLOR; float2 uv : TEXCOORD0; };
            struct Output { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; half4 tint : COLOR; };
            Output Vert(Input v)
            {
                Output o;
                o.clip = TransformObjectToHClip(v.p);
                o.uv = v.uv * 2 - 1;
                o.tint = v.tint;
                return o;
            }

            half4 Frag(Output i) : SV_Target
            {
                float2 d = abs(i.uv);
                float r = length(d);
                float crossShape = d.x * 1.29 + d.y + d.x * d.y * 9;
                float aa = max(.032,fwidth(crossShape)*.55);
                half star = 1 - smoothstep(.88-aa,.88+aa,crossShape);
                half aura = saturate(1-r);
                half3 amber = half3(1,.39,.046);
                half3 color = lerp(amber,i.tint.rgb,star);
                return half4(color,i.tint.a*saturate(star+.67*aura*aura));
            }
            ENDHLSL
        }
    }
}
