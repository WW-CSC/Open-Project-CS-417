Shader "Custom/LocalFog"
{
    Properties
    {
        _FogColor ("Fog Color", Color) = (0.7, 0.8, 0.85, 1)
        _Density ("Fog Density", Range(0, 5)) = 1.5
        _Softness ("Edge Softness", Range(0.1, 10)) = 2.0
        _NoiseTex ("Noise Texture", 2D) = "white" {}
        _ScrollSpeed ("Scroll Speed", Vector) = (0.05, 0.02, 0, 0)
        _LiftProgress ("Lift Progress (0=Full, 1=Gone)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
            };

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _FogColor;
                float _Density;
                float _Softness;
                float4 _NoiseTex_ST;
                float4 _ScrollSpeed;
                float _LiftProgress;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionOS = IN.positionOS.xyz;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _NoiseTex);
                OUT.screenPos = ComputeScreenPos(OUT.positionHCS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // 1. Depth-based soft intersection with world geometry
                float2 screenUV = IN.screenPos.xy / IN.screenPos.w;
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                float surfaceEyeDepth = IN.screenPos.w;
                float depthDiff = saturate((sceneEyeDepth - surfaceEyeDepth) / _Softness);

                // 2. Animated scrolling noise
                float2 uv1 = IN.uv + _Time.y * _ScrollSpeed.xy;
                float2 uv2 = IN.uv * 1.5 - _Time.y * _ScrollSpeed.xy * 0.7;
                float noise = (SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv1).r + 
                               SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv2).r) * 0.5;

                // 3. Vertical lift mask (assumes standard Unity Cube where local Y is -0.5 to 0.5)
                float normalizedY = IN.positionOS.y + 0.5; // 0 at bottom, 1 at top
                float liftMask = smoothstep(_LiftProgress - 0.2, _LiftProgress + 0.2, normalizedY);

                // 4. Combine alpha
                float alpha = depthDiff * noise * _Density * liftMask * (1.0 - _LiftProgress);
                return half4(_FogColor.rgb, saturate(alpha) * _FogColor.a);
            }
            ENDHLSL
        }
    }
}