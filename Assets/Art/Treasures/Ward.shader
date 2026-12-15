Shader "Mondstadt/Ward"
{
    Properties { _Burst ("破裂进度", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Back ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Burst;
            CBUFFER_END
            struct Input { float3 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct Output { float4 clip : SV_POSITION; float3 p : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
            Output Vert(Input v)
            {
                Output o;
                o.p = TransformObjectToWorld(v.p * (1 + _Burst * .39));
                o.clip = TransformWorldToHClip(o.p);
                o.n = TransformObjectToWorldNormal(v.n);
                o.uv = v.uv;
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                float rim = pow(1 - saturate(dot(normalize(i.n),GetWorldSpaceNormalizeViewDir(i.p))),2.55);
                // 沿球面转动的菱纹和掠光。中心保持通透，方便判断前方障碍。
                float2 v = float2(i.uv.x * 14 + _Time.y * .59, (i.uv.y - .5) * 6);
                float2 cell = abs(frac(v + .5) - .5);
                float d = abs(cell.x + cell.y - .5);
                float lattice = (1 - smoothstep(.017,.044,d)) * (1-smoothstep(.67,1.87,abs(v.y)));
                float band = 1 - smoothstep(.004,.12,abs(i.uv.y-frac(_Time.y*.52)));
                float pulse = .92 + .08 * sin(5*_Time.y);
                // 护盾正面只留细微流光，边缘仍清楚标出保护范围。
                float gleam=lerp(.45,1.,smoothstep(.03,.36,rim));
                half alpha = (.017 + rim*.98 + band*.053*gleam + lattice*(.09*gleam + _Burst*.64)) * (1-_Burst) * pulse;
                half3 base = lerp(half3(.018,.54,1),half3(.66,1,1),saturate(2*rim+_Burst));
                return half4(base,alpha);
            }
            ENDHLSL
        }
    }
}
