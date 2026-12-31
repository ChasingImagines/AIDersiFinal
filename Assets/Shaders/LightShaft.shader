// Havadaki tozda görünen ışık huzmesi: açık uçlu koniye toplamalı (additive) çizilir.
// Yukarıdan aşağı söner, koninin kenarına doğru yumuşar, bir nesneye değdiği yerde kesik çizgi bırakmaz.
Shader "LastShift/LightShaft"
{
    Properties { [HDR] _Color ("Renk", Color) = (1, 0.9, 0.7, 0.15) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend One One  ZWrite Off  Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Color; CBUFFER_END
            struct Input { float4 pos : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Output { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float height : TEXCOORD2; };

            Output Vert(Input v)
            {
                Output o;
                o.world = TransformObjectToWorld(v.pos.xyz);
                o.pos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.height = v.uv.y;                          // 0 yerde, 1 lambada
                return o;
            }

            half4 Frag(Output i) : SV_Target
            {
                float3 view = normalize(GetWorldSpaceViewDir(i.world));
                float rim = pow(abs(dot(normalize(i.normal), view)), 2.0);
                float fade = smoothstep(0.0, 0.35, i.height) * smoothstep(1.0, 0.75, i.height);
                float scene = LinearEyeDepth(SampleSceneDepth(i.pos.xy / _ScaledScreenParams.xy), _ZBufferParams);
                float soft = saturate((scene - i.pos.w) / 1.5);
                return half4(_Color.rgb * _Color.a * rim * fade * soft, 0);
            }
            ENDHLSL
        }
    }
}
