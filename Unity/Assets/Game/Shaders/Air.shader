// 바닥에 깔리는 안개와 빛줄기. 0 절반 크기로 모으기, 1 깊이를 보며 펴서 얹기
Shader "Ceasefire/Air"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" } ZTest Always ZWrite Off Cull Off
        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        float4 _AirFog, _AirMore, _AirTint, _AirTexel; // 진하기, 바닥, 1/높이, 빛줄기 | 가장 짙을 때, 끝 거리
        struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
        V Vert(uint id : SV_VertexID) { V o; o.p = GetFullScreenTriangleVertexPosition(id); o.uv = GetFullScreenTriangleTexCoord(id); return o; }
        ENDHLSL
        Pass
        {
            Name "March"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
            float4 Frag(V i) : SV_Target
            {
                float raw = SampleSceneDepth(i.uv); float3 at = ComputeWorldSpacePosition(i.uv, raw, UNITY_MATRIX_I_VP), eye = _WorldSpaceCameraPos, d = at - eye; float far = length(d); d /= max(far, 1e-4);
            #if UNITY_REVERSED_Z
                bool sky = raw < 1e-7;
            #else
                bool sky = raw > 0.9999999;
            #endif
                if (sky) far = _AirMore.y; far = min(far, _AirMore.y);
                Light sun = GetMainLight(); float c = dot(d, sun.direction), g = 0.76; float ahead = (1 - g * g) / pow(max(1 + g * g - 2 * g * c, 1e-3), 1.5); // 해를 바라볼수록 밝다
                float3 beam = sun.color * (0.10 + 0.16 * min(ahead, 9)) * _AirFog.w, around = _AirTint.rgb;
                const int N = 28; float jitter = InterleavedGradientNoise(i.p.xy, 0), left = 1, before = 0; float3 sum = 0;
                for (int k = 0; k < N; k++)
                {
                    float a = (k + 1.0) / N, end = far * a * (0.35 + 0.65 * a), step = end - before, t = before + step * jitter; before = end; float3 p = eye + d * t; // 가까운 곳을 촘촘히 본다
                    float dense = _AirFog.x * exp(-max(0, p.y - _AirFog.y) * _AirFog.z); if (dense < 1e-5) continue;
                    dense *= 0.55 + 0.9 * Noise(p.xz * 0.045 + p.y * 0.06 + _Time.y * 0.03); // 고르지 않게 흘러간다
                    float lit = MainLightRealtimeShadow(TransformWorldToShadowCoord(p)); float keep = exp(-dense * step); sum += left * (1 - keep) * (around + beam * lit); left *= keep;
                }
                float cover = 1 - left, most = _AirMore.x; if (cover > most) { sum *= most / cover; left = 1 - most; } return float4(sum, left);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Blend" Blend One SrcAlpha, Zero One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            TEXTURE2D(_AirTex);
            float4 Frag(V i) : SV_Target
            {
                float z = LinearEyeDepth(SampleSceneDepth(i.uv), _ZBufferParams), all = 1e-4; float4 sum = SAMPLE_TEXTURE2D_LOD(_AirTex, sampler_LinearClamp, i.uv, 0) * 1e-4;
                for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) // 5칸짜리 흔들림 무늬를 지우되 물건의 가장자리는 넘지 않는다
                {
                    float2 uv = i.uv + float2(x, y) * _AirTexel.xy; float o = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams), w = exp(-0.22 * (x * x + y * y)) * exp(-abs(o - z) / (0.04 * z + 0.05)); sum += SAMPLE_TEXTURE2D_LOD(_AirTex, sampler_PointClamp, uv, 0) * w; all += w;
                }
                return sum / all;
            }
            ENDHLSL
        }
    }
}
