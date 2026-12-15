Shader "Mondstadt/Lakeside/Wisp"
{
    Properties
    {
        _Tone ("星芒",Color)=(.09,.96,.88,1)
        _Pulse ("凝聚",Float)=1
    }
    SubShader
    {
        Tags { "Queue"="Transparent+12" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tone;
                float _Pulse;
            CBUFFER_END
            struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half3 tint:COLOR; half facet:TEXCOORD1; };
            Output Vert(float3 p:POSITION,half4 tint:COLOR,float2 uv:TEXCOORD0)
            {
                Output o;
                o.pos=TransformObjectToHClip(p);
                o.uv=p.xy*2;
                o.tint=tint.rgb;
                // 水晶与光晕共享材质，UV 的负值留给实体切面。
                o.facet=step(uv.x,-.5);
                return o;
            }
            float Spark(float2 q)
            {
                float2 b=abs(q);
                return saturate(1-(b.x*1.33+b.y+b.x*b.y*10));
            }
            half4 Frag(Output i,FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float3 tone=_Tone.rgb;
                if (i.facet>.5)
                {
                    clip(IS_FRONT_VFACE(facing,1,-1));
                    float3 facet=lerp(tone*.5,1,i.tint.r);
                    return half4(facet*_Pulse,_Pulse);
                }
                float2 q=i.uv;
                float r=length(q);
                float t=_Time.y;
                float glow=exp2(-r*r*10)*.26 + exp2(-r*r*31)*.61;
                float2 drift=q*float2(.92,1);
                float band=0;
                float fleck=0;
                // 两条相互交叠的风弧沿不同方向掠过，领头的光点沿同一条椭圆移动。
                [unroll] for (int j=0; j<2; ++j)
                {
                    float rad=j==0 ? .58 : .48;
                    float rot=j==0 ? .41 : -.73;
                    float a=j==0 ? t*1.83 : 2.-t*1.29;
                    float2 b=float2(cos(rot),sin(rot));
                    float2 p=float2(dot(drift,b),dot(drift,float2(-b.y,b.x)));
                    float2 circle=float2(p.x,p.y*2.48);
                    float2 lead=float2(cos(a),sin(a));
                    float w=smoothstep(-.37,.59,dot(circle,lead));
                    float dist=abs(length(circle)-rad);
                    float aa=max(.006,fwidth(dist));
                    band+=w*(1-smoothstep(0,.011+aa,dist));
                    float2 spike=(circle-lead*rad)*float2(1,.403);
                    fleck+=Spark(spike*7.7)+.28*exp2(-115*dot(spike,spike));
                }
                float flare=pow(1-saturate(abs(q.y+q.x*.21)),52)*pow(saturate(1-abs(q.x)),2);
                float spark=Spark(q*2.4);
                float edge=saturate((1-r)*4);
                float power=(glow+flare*.29+band*.58)*edge;
                float3 color=tone*power+float3(.98,.96,.83)*(fleck+.44*spark);
                return half4(color*_Pulse,saturate(power*.7+fleck+.45*spark)*_Pulse);
            }
            ENDHLSL
        }
    }
}
