// 전장 맵 표면: 하늘이 보이는 자리에만 눈이 쌓이고 물이 고인다. 값은 MapWeather가 장면마다 넣는다
float _MapSnow, _MapWet, _MapCover; float4 _MapArea; // 장면 전체 값. 재질 값이 아니다
TEXTURE2D(_MapTop); SAMPLER(sampler_MapTop);          // 위에서 내려다본 가장 높은 면의 높이(미터)

float MapHash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float MapNoise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(MapHash(i), MapHash(i + float2(1, 0)), f.x), lerp(MapHash(i + float2(0, 1)), MapHash(i + 1), f.x), f.y); }
float MapOpen(float3 p)
{
    if (_MapCover < 0.5) return 1; float2 uv = (p.xz - _MapArea.xy) * _MapArea.zw; if (any(uv < 0) || any(uv > 1)) return 1; float s = 0; float2 o = _MapArea.zw * 0.45;
    s += SAMPLE_TEXTURE2D_LOD(_MapTop, sampler_MapTop, uv + float2(o.x, o.y), 0).r < p.y + 0.45; s += SAMPLE_TEXTURE2D_LOD(_MapTop, sampler_MapTop, uv + float2(-o.x, o.y), 0).r < p.y + 0.45;
    s += SAMPLE_TEXTURE2D_LOD(_MapTop, sampler_MapTop, uv + float2(o.x, -o.y), 0).r < p.y + 0.45; s += SAMPLE_TEXTURE2D_LOD(_MapTop, sampler_MapTop, uv - o, 0).r < p.y + 0.45; return s * 0.25;
}
void MapFragment(Varyings input, out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    SurfaceData s; InitializeStandardLitSurfaceData(input.uv, s);
    InputData d; InitializeInputData(input, s.normalTS, d);
    float3 p = input.positionWS; float3 n = normalize(input.normalWS); float big = MapNoise(p.xz * 0.11) * 0.6 + MapNoise(p.xz * 0.37) * 0.4;
    s.albedo *= lerp(0.93, 1.05, big); // 넓은 바닥의 되풀이 무늬를 흐린다
    if (_MapSnow + _MapWet > 0.01 && n.y > 0.05)
    {
        float open = MapOpen(p), fine = MapNoise(p.xz * 1.9) * 0.6 + MapNoise(p.xz * 5.3) * 0.4;
        float wet = _MapWet * open * smoothstep(0.3, 0.8, n.y), pool = wet * smoothstep(0.52, 0.72, big + (fine - 0.5) * 0.12) * smoothstep(0.985, 0.999, n.y);
        s.albedo *= lerp(1, 0.52, wet * 0.9); s.smoothness = lerp(s.smoothness, 0.72, wet * 0.75); s.smoothness = lerp(s.smoothness, 0.95, pool); s.metallic *= 1 - pool; s.occlusion = 1; d.normalWS = normalize(lerp(d.normalWS, n, pool));
        float snow = open * smoothstep(0.78 - 0.5 * _MapSnow, 1.02 - 0.42 * _MapSnow, n.y + (fine - 0.5) * 0.35 + (big - 0.5) * 0.45 * (1.15 - _MapSnow)) * saturate(_MapSnow * 1.6);
        s.albedo = lerp(s.albedo, half3(0.80, 0.85, 0.92) * lerp(0.93, 1.03, fine), snow); s.smoothness = lerp(s.smoothness, 0.3, snow); s.metallic *= 1 - snow; s.emission *= 1 - snow; d.normalWS = normalize(lerp(d.normalWS, n + float3(fine - 0.5, 0, big - 0.5) * 0.18, snow * 0.85));
    }
#if defined(_DBUFFER)
    ApplyDecalToSurfaceData(input.positionCS, s, d);
#endif
    InitializeBakedGIData(input, d);
    half4 c = UniversalFragmentPBR(d, s); c.rgb = MixFog(c.rgb, d.fogCoord); outColor = half4(c.rgb, 1);
#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}
