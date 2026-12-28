// 젖은 바닥에 실제 장면을 비춘다. 미리 구운 반사를 빼고 그 자리에 뒤집어 그린 그림을 넣는다. 거칠수록 흐린 단계를 쓴다
#ifndef CEASEFIRE_WET_MIRROR
#define CEASEFIRE_WET_MIRROR
TEXTURE2D(_WetMirror); SAMPLER(sampler_WetMirror); float4 _WetMirrorAt; // 바닥 높이, 세기, 가장 흐린 단계
half3 WetMirror(InputData d, SurfaceData s, float3 face)
{
    UNITY_BRANCH if (_WetMirrorAt.y <= 0 || abs(d.positionWS.y - _WetMirrorAt.x) > 0.4 || s.smoothness < 0.4) return 0;
    half rough = 1 - s.smoothness, k = _WetMirrorAt.y * smoothstep(0.4, 0.15, abs(d.positionWS.y - _WetMirrorAt.x)) * smoothstep(0.96, 0.995, normalize(face).y) * smoothstep(0.55, 0.28, rough); if (k <= 0) return 0;
    BRDFData b; InitializeBRDFData(s, b); half3 v = d.viewDirectionWS; half f = Pow4(1 - saturate(dot(d.normalWS, v)));
    float2 uv = d.normalizedScreenSpaceUV + d.normalWS.xz * float2(0.05, 0.08); float lod = saturate((rough - 0.03) * 2.6) * _WetMirrorAt.z, tall = rough * 0.16; half3 seen = 0; float turn = InterleavedGradientNoise(d.positionCS.xy, 0) - 0.5, sum = 0;
    for (int i = -3; i <= 3; i++) { float t = (i + turn) / 3, w = exp(-1.6 * t * t); float3 one = SAMPLE_TEXTURE2D_LOD(_WetMirror, sampler_WetMirror, uv + float2(t * t * t * 0.12, t) * tall, max(0, lod - 0.8)).rgb; w /= 1 + 0.25 * Max3(one.r, one.g, one.b); seen += one * w; sum += w; } seen /= sum; // 젖은 길의 불빛은 보는 쪽으로 길게 늘어진다. 아주 밝은 점은 눌러서 반짝이지 않게 한다
    half3 baked = GlossyEnvironmentReflection(reflect(-v, d.normalWS), d.positionWS, b.perceptualRoughness, 1, d.normalizedScreenSpaceUV); return (seen - baked) * EnvironmentBRDFSpecular(b, f) * s.occlusion * k;
}
#endif
