Shader "Mondstadt/Meadow"
{
    Properties
    {
        [MainTexture] _MainTex ("风车城远景", 2D) = "white" {}
        _Spot ("脚下坐标", Vector) = (.73,.19,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Opaque" }
        Pass
        {
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _Spot;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float4 p : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(p.xyz);
                o.uv = uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 uv = i.uv;
                float2 pivot = float2(.5, .18);
                float2 frame = min(1.0, float2(aspect * .5625, 1.77778 / aspect));
                float2 imageUV = (uv - pivot) * frame + pivot;
                float2 local = (uv - _Spot.xy) * float2(aspect,1);
                // 景深仅作用于人物背后的远景，保留脚下草地和城市剪影的细节。
                half blur = (1 - smoothstep(.11, .52, abs(local.x))) * smoothstep(.00,.22,local.y);
                half shade = 1 - smoothstep(.163,.495,uv.x);
                half3 scene = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, imageUV, max(shade * 1.55,blur * 1.62)).rgb;
                half3 tint = lerp(half3(.006,.021,.056),half3(.008,.088,.129),uv.y);
                scene = lerp(scene, tint, .918 * shade);
                scene *= .43 + .57 * smoothstep(0,.193,uv.y);
                float2 foot = (local + float2(.008,0)) / float2(.221,.042);
                float2 cast = (local + float2(-.071,.003)) / float2(.305,.034);
                // 草地上的接触阴影随舞台定位，宽屏与 4:3 使用相同的比例。
                half penumbra = (1 - smoothstep(.24, 1, length(foot))) * .49
                              + (1 - smoothstep(.1, 1, length(cast))) * .31;
                scene = lerp(scene,half3(.009,.057,.066),penumbra);
                return half4(scene,1);
            }
            ENDHLSL
        }
    }
}
