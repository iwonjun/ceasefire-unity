Shader "Hidden/Ceasefire/Outline"
{
    // 깊이와 법선이 갑자기 바뀌는 곳에 얇은 어두운 선을 긋는다
    Properties { _Ink("Ink", Color) = (0.02,0.025,0.035,1) _Strength("Strength", Range(0,1)) = 0.6 _Far("Far", Float) = 85 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            Name "Outline"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            half4 _Ink; float _Strength, _Far;
            float Eye(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord; half4 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                float2 px = (_ScreenParams.y / 1080.0) * 0.9 / _ScreenParams.xy; float d = Eye(uv);
                if (d > _Far * 1.5) return c;
                float d1 = Eye(uv + px * float2(1, 0)), d2 = Eye(uv - px * float2(1, 0)), d3 = Eye(uv + px * float2(0, 1)), d4 = Eye(uv - px * float2(0, 1));
                float3 n = SampleSceneNormals(uv), n1 = SampleSceneNormals(uv + px * float2(1, 0)), n3 = SampleSceneNormals(uv + px * float2(0, 1));
                float bend = abs(d1 + d2 - 2 * d) + abs(d3 + d4 - 2 * d); // 평평한 바닥이 비스듬히 보여도 0에 가깝다
                float edge = smoothstep(0.03, 0.11, bend / max(d, 0.5)); edge = max(edge, 0.7 * smoothstep(0.5, 1.1, (1 - dot(n, n1)) + (1 - dot(n, n3))));
                edge *= _Strength * saturate(1.5 - d / _Far);
                c.rgb = lerp(c.rgb, c.rgb * 0.12 + _Ink.rgb * 0.5, edge); return c;
            }
            ENDHLSL
        }
    }
}
