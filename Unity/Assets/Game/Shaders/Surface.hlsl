// 전장과 정비고의 실사 표면. 정점이 재질 층과 바탕색을 들고 있고, 여기서 무늬, 벗겨진 도장, 녹, 때, 비, 눈을 입힌다.
// 층 순서와 성질은 SurfaceLayers.hlsl(SurfaceArrays.cs가 만든다)에 있다.
#ifndef CEASEFIRE_SURFACE
#define CEASEFIRE_SURFACE
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "SurfaceLayers.hlsl"
CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor; float _Glow, _Cull;
CBUFFER_END
TEXTURE2D_ARRAY(_SurfA); TEXTURE2D_ARRAY(_SurfB); SAMPLER(sampler_SurfA);
TEXTURE2D(_Atlas); TEXTURE2D(_AtlasB); SAMPLER(sampler_Atlas);
float _SurfDebug; // 1 바탕색 2 층 3 색 4 노멀 5 거칠기·금속·그늘 (Snapshot에서 확인할 때만)
float _MapSnow, _MapWet, _MapCover; float4 _MapArea; // 장면 전체 값. MapWeather가 넣는다
TEXTURE2D(_MapTop); SAMPLER(sampler_MapTop);          // 위에서 내려다본 가장 높은 면의 높이(미터)

float MapHash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float MapNoise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(MapHash(i), MapHash(i + float2(1, 0)), f.x), lerp(MapHash(i + float2(0, 1)), MapHash(i + 1), f.x), f.y); }
float MapOpen(float3 p)
{
    if (_MapCover < 0.5) return 1; p.xz += (float2(MapNoise(p.xz * 0.9), MapNoise(p.xz * 0.9 + 31)) - 0.5) * 1.6; float2 uv = (p.xz - _MapArea.xy) * _MapArea.zw; if (any(uv < 0) || any(uv > 1)) return 1; float s = 0; float2 o = _MapArea.zw * 0.7;
    s += SAMPLE_TEXTURE2D_LOD(_MapTop, sampler_MapTop, uv + float2(o.x, o.y), 0).r < p.y + 0.45; s += SAMPLE_TEXTURE2D_LOD(_MapTop, sampler_MapTop, uv + float2(-o.x, o.y), 0).r < p.y + 0.45;
    s += SAMPLE_TEXTURE2D_LOD(_MapTop, sampler_MapTop, uv + float2(o.x, -o.y), 0).r < p.y + 0.45; s += SAMPLE_TEXTURE2D_LOD(_MapTop, sampler_MapTop, uv - o, 0).r < p.y + 0.45; return s * 0.25;
}

// 눈의 잔물결. 칸 경계에서 기울기가 꺾이지 않는 부드러운 잡음의 기울기를 준다. MapNoise로 하면 옆에서 비춘 빛에 바둑판이 보인다
float2 MapSlope(float2 p)
{
    float2 i = floor(p), f = p - i, u = f * f * f * (f * (f * 6 - 15) + 10), du = 30 * f * f * (f * (f - 2) + 1); float2 a, b, c, d; sincos(6.2832 * MapHash(i), a.x, a.y); sincos(6.2832 * MapHash(i + float2(1, 0)), b.x, b.y); sincos(6.2832 * MapHash(i + float2(0, 1)), c.x, c.y); sincos(6.2832 * MapHash(i + 1), d.x, d.y);
    float va = dot(a, f), vb = dot(b, f - float2(1, 0)), vc = dot(c, f - float2(0, 1)), vd = dot(d, f - 1); return a + u.x * (b - a) + u.y * (c - a) + u.x * u.y * (a - b - c + d) + du * (u.yx * (va - vb - vc + vd) + float2(vb, vc) - va);
}
float2 SnowSlope(float2 p) // 바람에 물결친 눈. 바람은 맵의 가로세로와 어긋나게 분다
{
    const float2x2 wind = float2x2(0.857, 0.515, -0.515, 0.857), cross_ = float2x2(0.292, -0.956, 0.956, 0.292); const float2 k = float2(0.13, 0.31), m = float2(0.47, 0.83); float2 q = mul(wind, p), r = mul(cross_, p); q += MapSlope(p * 0.045 + 5) * 3;
    return mul(MapSlope(q * k) * k, wind) * 0.62 + mul(MapSlope(r * m + 17) * m, cross_) * 0.10;
}
/// 위가 트인 정도. 둘레 1.3m를 여덟 곳에서 보고 칸 사이를 이어, 구조물 둘레의 눈이 계단처럼 끊기지 않는다
float MapTap(float2 uv, float y, float2 size) { float2 s = uv * size - 0.5, f = frac(s); float4 h = saturate((y + 0.45 - GATHER_RED_TEXTURE2D(_MapTop, sampler_MapTop, (floor(s) + 1) / size)) * 5 + 0.5); return lerp(lerp(h.w, h.z, f.x), lerp(h.x, h.y, f.x), f.y); }
float MapOpenSoft(float3 p)
{
    if (_MapCover < 0.5) return 1; float2 uv = (p.xz - _MapArea.xy) * _MapArea.zw; if (any(uv < 0) || any(uv > 1)) return 1; float2 size; _MapTop.GetDimensions(size.x, size.y); const float2 at[8] = { float2(0.35, 0.12), float2(-0.2, 0.42), float2(-0.55, -0.25), float2(0.18, -0.62), float2(0.86, 0.5), float2(-0.62, 0.88), float2(-1.05, -0.55), float2(0.72, -1.02) };
    float s = 0; for (int i = 0; i < 8; i++) s += MapTap(uv + at[i] * _MapArea.zw, p.y, size); return s * 0.125;
}

struct SurfaceIn { float3 p, n; float2 uv, st; half4 tint; half4 ex; float3 view; }; // ex: 층, 방식, 그늘, 녹
struct SurfaceOut { half3 albedo, emission; half metal, rough, ao, coat; float3 n; }; // coat: 도장 위의 투명한 막

// 화면 미분으로 탄젠트를 만든다. 정점 탄젠트가 필요 없고 좌우가 뒤집힌 무늬도 맞는다
float3 Bend(float3 n, float3 dpx, float3 dpy, float2 dx, float2 dy, float2 t)
{
    float3 a = cross(dpy, n), b = cross(n, dpx); float3 T = a * dx.x + b * dy.x, B = a * dx.y + b * dy.y; float k = max(dot(T, T), dot(B, B)); if (k < 1e-20) return n; k = rsqrt(k);
    float s = dot(cross(dpx, dpy), n) < 0 ? -1 : 1; return T * (k * s * t.x) + B * (k * s * t.y);
}
#define LAYER_A(st, dx, dy) SAMPLE_TEXTURE2D_ARRAY_GRAD(_SurfA, sampler_SurfA, st, layer, dx, dy)
#define LAYER_B(st, dx, dy) SAMPLE_TEXTURE2D_ARRAY_GRAD(_SurfB, sampler_SurfA, st, layer, dx, dy)

SurfaceOut Shade(SurfaceIn i)
{
    SurfaceOut o; int layer = (int)(i.ex.x + 0.5), mode = (int)(i.ex.y + 0.5); bool art = mode == 9; if (art) mode = 1; /* 이미 낡게 그린 소품 그림. 셰이더가 또 낡게 하지 않는다 */ float4 info = SURFACE_LAYERS[layer]; // 크기, 금속, 도장, 줄눈
    float3 p = i.p, n = normalize(i.n), dpx = ddx(p), dpy = ddy(p); half4 A, B; float3 bend; float far = saturate(length(p - _WorldSpaceCameraPos) / 70);
    float2 dx = ddx(i.st), dy = ddy(i.st), ux = ddx(i.uv), uy = ddy(i.uv); float2 macro;
    UNITY_BRANCH if (mode == 2 || mode == 5 || mode == 8) // 세 방향 투영: 넓은 바닥, 바위, 둥근 관
    {
        float3 q = p / info.x, qx = dpx / info.x, qy = dpy / info.x, w = pow(abs(n), 5); w /= w.x + w.y + w.z; w = max(0, w - 0.06); w /= w.x + w.y + w.z; A = 0; B = 0; bend = 0;
        UNITY_BRANCH if (w.x > 0) { float s = n.x < 0 ? -1 : 1; float2 t = float2(-q.z * s, -q.y); float2 a = float2(-qx.z * s, -qx.y), b = float2(-qy.z * s, -qy.y); half4 c = LAYER_A(t, a, b), d = LAYER_B(t, a, b); A += c * w.x; B += d * w.x; d.xy = d.xy * 2 - 1; bend += w.x * float3(0, d.y, -d.x * s); }
        UNITY_BRANCH if (w.y > 0) { float2 t = float2(q.x, -q.z); float2 a = float2(qx.x, -qx.z), b = float2(qy.x, -qy.z); half4 c = LAYER_A(t, a, b), d = LAYER_B(t, a, b); A += c * w.y; B += d * w.y; d.xy = d.xy * 2 - 1; bend += w.y * float3(d.x, 0, d.y); }
        UNITY_BRANCH if (w.z > 0) { float s = n.z < 0 ? -1 : 1; float2 t = float2(q.x * s, -q.y); float2 a = float2(qx.x * s, -qx.y), b = float2(qy.x * s, -qy.y); half4 c = LAYER_A(t, a, b), d = LAYER_B(t, a, b); A += c * w.z; B += d * w.z; d.xy = d.xy * 2 - 1; bend += w.z * float3(d.x * s, d.y, 0); }
        macro = (abs(n.y) > 0.6 ? q.xz : float2(q.x + q.z, q.y)) * 0.173; dx = (abs(n.y) > 0.6 ? qx.xz : float2(qx.x + qx.z, qx.y)) * 0.173; dy = (abs(n.y) > 0.6 ? qy.xz : float2(qy.x + qy.z, qy.y)) * 0.173;
    }
    else { A = LAYER_A(i.st, dx, dy); B = LAYER_B(i.st, dx, dy); float2 t = B.xy * 2 - 1; bend = Bend(n, dpx, dpy, dx, dy, float2(t.x, -t.y)); macro = i.st * 0.173 + p.xz * 0.013; dx *= 0.173; dy *= 0.173; }
    half big = LAYER_A(macro, dx, dy).g * 2; float broad = MapNoise(p.xz * 0.11 + p.y * 0.07) * 0.6 + MapNoise(p.xz * 0.37 + p.y * 0.23) * 0.4; // 되풀이가 눈에 띄지 않게 넓은 얼룩을 섞는다
    half3 tone = A.rgb * 2 * lerp(1, big, 0.45) * lerp(0.86, 1.12, broad); half3 base = i.tint.rgb * _BaseColor.rgb; half metal = info.y, rough = B.b, ao = B.a * i.ex.z; half wear = i.tint.a; float3 bumped = n + bend;
    half3 glow = 0; half pic = 0; float grain = fwidth(A.a);
    UNITY_BRANCH if (mode == 1) // 간판, 창문처럼 그림이 있는 칸
    {
        half4 c = SAMPLE_TEXTURE2D_GRAD(_Atlas, sampler_Atlas, i.uv, ux, uy), d = SAMPLE_TEXTURE2D_GRAD(_AtlasB, sampler_Atlas, i.uv, ux, uy); base *= c.rgb; tone = lerp(1, tone, 0.75); pic = 1; half shine = saturate((0.45 - d.b) * 4); rough = lerp(max(rough, d.b), d.b, shine); metal = d.a; tone = lerp(tone, 1, shine * 0.7); if (art) { shine = 1; rough = d.b; tone = 1; }
        bumped = n + bend * (art ? 0 : 1 - shine * 0.8) + Bend(n, dpx, dpy, ux, uy, d.xy * 2 - 1); wear *= 1 - shine; glow = c.rgb;
    }
    half3 albedo = base * tone; half coat = info.z > 0 && info.z < 1.5 && pic < 0.5 ? 1 : 0;
    if (info.w > 0) albedo = lerp(albedo, half3(0.30, 0.29, 0.27) * tone, A.a * 0.85); // 줄눈
    UNITY_BRANCH if (mode == 8 && i.ex.w > 0.01 && n.y > 0.3) // 바위와 자갈 위에 앉은 모래: 오목한 데부터 덮는다
    {
        float sz = SURFACE_LAYERS[18].x; float2 g = float2(p.x, -p.z) / sz, gx = float2(dpx.x, -dpx.z) / sz, gy = float2(dpy.x, -dpy.z) / sz; half4 sa = SAMPLE_TEXTURE2D_ARRAY_GRAD(_SurfA, sampler_SurfA, g, 18, gx, gy), sb = SAMPLE_TEXTURE2D_ARRAY_GRAD(_SurfB, sampler_SurfA, g, 18, gx, gy); float fine = MapNoise(p.xz * 2.3) * 0.6 + MapNoise(p.xz * 7.1) * 0.4;
        half k = smoothstep(0.36, 0.66, i.ex.w + (fine - 0.5) * 0.45 + (0.78 - B.a) * 0.6 + (broad - 0.5) * 0.3) * saturate(i.ex.w * 5) * smoothstep(0.32, 0.62, n.y); float2 sn = sb.xy * 2 - 1;
        albedo = lerp(albedo, half3(0.521, 0.381, 0.216) * sa.rgb * 2 * lerp(0.86, 1.12, broad), k); rough = lerp(rough, sb.b, k); ao = lerp(ao, i.ex.z, k * 0.8); bumped = lerp(bumped, n + float3(sn.x, 0, sn.y), k); metal *= 1 - k;
    }
    // 벗겨진 도장: 모서리와 긁힌 자리부터 쇠가 드러나고 녹이 번진다
    if (info.z > 0 && _Glow <= 0 && mode != 5 && !art)
    {
        bool lane = info.z > 1.5; float spot = MapNoise(p.xz * 1.3 + p.y * 1.9) * MapNoise(p.zy * 0.45 + p.x * 0.31 + 7), edge = wear * wear, th = lane ? 0.16 + 0.42 * broad + 0.3 * edge : 0.05 + 0.62 * edge * smoothstep(0.05, 0.6, spot) + 0.12 * (broad - 0.4) * i.ex.w; float k = max(grain * 0.8, 0.025) + far * 0.1; half chip = smoothstep(th + k, th - k, A.a), halo = smoothstep(th + 0.16, th, A.a) * (1 - chip);
        half old = saturate(i.ex.w * 1.35 - 0.25 + (big - 1) * 1.4 + (broad - 0.5) * 0.8); half3 under = lerp(half3(0.36, 0.36, 0.36), lerp(half3(0.115, 0.05, 0.026), half3(0.26, 0.115, 0.045), saturate(big - 0.5)), old) * tone;
        if (lane) { under = lerp(half3(0.075, 0.076, 0.08), half3(0.27, 0.27, 0.255), i.ex.w) * tone; old = 1; halo = 0; } albedo = lerp(albedo, albedo * lerp(half3(0.8, 0.8, 0.8), half3(0.62, 0.42, 0.30), old), halo * 0.75); albedo = lerp(albedo, under, chip); metal = lerp(metal, 1 - old, chip); rough = lerp(rough, lerp(0.42, lane ? 0.8 : 0.88, old), chip); ao *= 1 - 0.25 * halo; coat *= (1 - chip) * (1 - 0.7 * halo);
    }
    else { albedo *= 1 + 0.16 * wear * wear * (1 - metal); rough = saturate(rough + 0.06 * wear); }
    // 때: 바닥 가까이 튄 흙과 벽을 타고 흐른 자국
    float side = saturate(1 - abs(n.y) * 1.4); if (side > 0.01 && pic < 0.5 || mode == 1)
    {
        float h = dot(p.xz, normalize(float2(-n.z, n.x) + 1e-4)); half low = saturate(1 - p.y / 1.5) * saturate(p.y * 4 + 1); low *= low * (0.35 + 0.65 * MapNoise(float2(h * 1.7, p.y * 2.3))); half run = smoothstep(0.55, 0.95, MapNoise(float2(h * 5.1, p.y * 0.27)) * 0.65 + MapNoise(float2(h * 17, p.y * 0.8)) * 0.35);
        half dirt = side * saturate(low * 0.75 + run * 0.30 * (1 - metal * 0.5)) * (art ? 0.3 : 1); albedo = lerp(albedo, half3(0.105, 0.092, 0.075), dirt * 0.72); rough = lerp(rough, 0.88, dirt * 0.8); metal *= 1 - dirt * 0.8; coat *= 1 - dirt;
    }
    else if (n.y > 0.7) {
        UNITY_BRANCH if (layer == 4 || layer == 6 || (layer >= 13 && layer <= 15)) // 넓은 바닥: 오래 밟히고 젖었다 마른 얼룩, 기름 자국
        {
            float g0 = MapNoise(p.xz * 0.051 + 3.7) * 0.6 + MapNoise(p.xz * 0.19 + 11) * 0.4, g1 = MapNoise(p.xz * 0.83 + 31) * 0.7 + MapNoise(p.xz * 2.9) * 0.3; half stain = smoothstep(0.40, 0.78, g0 + (g1 - 0.5) * 0.22), oil = smoothstep(0.74, 0.86, g1) * smoothstep(0.35, 0.6, g0);
            albedo *= lerp(half3(1.03, 1.03, 1.03), half3(0.66, 0.645, 0.62), stain); albedo *= 1 - 0.27 * oil; rough = lerp(rough, 0.5, oil * 0.5); albedo = lerp(albedo, half3(0.17, 0.155, 0.13), saturate((0.62 - B.a) * 1.6) * (0.25 + 0.5 * stain) * 0.6);
        }
        half dust = smoothstep(0.45, 0.9, broad) * 0.16; half film = metal * (0.45 + 0.4 * broad); metal -= film; albedo = lerp(albedo, albedo * 0.35 + 0.012, film); rough = lerp(rough, 0.72, film * 0.6); albedo = lerp(albedo, half3(0.20, 0.185, 0.16), dust); rough = lerp(rough, 0.9, dust); } // 밟고 다니는 쇠판은 먼지막 때문에 하늘을 그대로 비추지 않는다
    float3 nn = normalize(bumped);
    // 비와 눈
    bool drift = mode == 5; UNITY_BRANCH if (_MapSnow + _MapWet + (drift ? 1 : 0) > 0.01 && n.y > 0.05)
    {
        float open = MapOpenSoft(p), fine = MapNoise(p.xz * 1.9) * 0.6 + MapNoise(p.xz * 5.3) * 0.4; float wet = _MapWet * open * smoothstep(0.3, 0.8, n.y), dip = (0.5 - B.a) * 0.10, pool = wet * smoothstep(0.50, 0.66, broad + (fine - 0.5) * 0.10 + dip) * smoothstep(0.985, 0.999, n.y);
        half damp = min(1, wet * 1.4) * smoothstep(0.72 - _MapWet, 1.02 - _MapWet, broad + (fine - 0.5) * 0.25), soak = damp * (1 - metal); /* 비가 약하면 군데군데만 젖는다 */ albedo *= lerp(1, 0.50, soak * 0.9); rough = lerp(rough, n.y > 0.8 ? 0.13 + 0.08 * rough : rough * 0.38 + 0.06, damp * 0.92); /* 젖은 길은 0.2 안팎 */ rough = lerp(rough, 0.03, pool); metal *= 1 - pool; ao = lerp(ao, 1, pool); nn = normalize(lerp(nn, n, pool * 0.97));
        float amount = drift ? max(_MapSnow, i.ex.w) : _MapSnow; float snow = smoothstep(0.22, 0.78, open + (fine - 0.5) * 0.35 * (1 - abs(open * 2 - 1))) * smoothstep(0.78 - 0.5 * amount, 1.02 - 0.42 * amount, n.y + (fine - 0.5) * 0.35 + (broad - 0.5) * 0.45 * (1.15 - amount) + (B.a - 0.8) * 0.25) * saturate(amount * 1.6);
        float2 sg = float2(p.x, -p.z) / 5, sx = float2(dpx.x, -dpx.z) / 5, sy = float2(dpy.x, -dpy.z) / 5; half4 sa = SAMPLE_TEXTURE2D_ARRAY_GRAD(_SurfA, sampler_SurfA, sg, 20, sx, sy), sb = SAMPLE_TEXTURE2D_ARRAY_GRAD(_SurfB, sampler_SurfA, sg, 20, sx, sy); float2 sn = sb.xy * 2 - 1;
        albedo = lerp(albedo, half3(0.74, 0.79, 0.86) * sa.rgb * 2 * lerp(0.92, 1.04, fine), snow); rough = lerp(rough, sb.b, snow); metal *= 1 - snow; glow *= 1 - snow; coat *= 1 - snow; ao = lerp(ao, 1, snow); float2 slope = SnowSlope(p.xz); nn = normalize(lerp(nn, n + float3(sn.x * 0.35 - slope.x, 0, sn.y * 0.35 - slope.y), snow)); // 바람에 물결친 눈
    }
    // 멀리서 반짝이는 점을 줄인다
    float3 vx = ddx(nn), vy = ddy(nn); float var = min(0.5 * (dot(vx, vx) + dot(vy, vy)), 0.22); rough = sqrt(saturate(rough * rough + var));
    if (layer == 25 && pic < 0.5) ao *= 0.6; // 창유리 뒤는 어두운 방이라 하늘을 절반만 비춘다
    o.albedo = saturate(albedo); o.metal = metal; o.rough = clamp(rough, 0.03, 1); o.ao = ao; o.coat = coat; o.n = nn; o.emission = _Glow > 0 ? (pic > 0.5 ? glow : i.tint.rgb) * _Glow : 0; return o;
}

// 카메라와 내 기체 사이, 조준선의 앞부분을 가린 것을 점으로 솎아 낸다. 값은 CameraRig가 넣는다. 세기가 0이면 아무것도 하지 않는다.
// 기체보다 먼 것과 발밑은 그대로 둔다. 그림자도 그대로라서 벽이 사라진 것처럼 보이지 않는다. 탄은 원래대로 막힌다
float4 _SeeEye;  // xyz 카메라, w 이 높이보다 낮은 것은 솎지 않는다
float4 _SeeBody; // xyz 내 기체의 가슴, w 세기
float4 _SeeAim;  // xyz 조준선에서 기체 옆을 지나는 자리, w 세기
half SeeTube(float3 p, float4 to, float2 r, float stop)
{
    float3 a = to.xyz - _SeeEye.xyz; float L = length(a); a /= max(L, 1e-3); float t = dot(p - _SeeEye.xyz, a); if (t > L - stop) return 0; t = max(t, 0); float w = lerp(r.x, r.y, saturate(t / max(L, 1e-3)));
    return to.w * smoothstep(w, w * 0.62, length(p - _SeeEye.xyz - a * t)) * smoothstep(0, 0.6, L - stop - t);
}
void See(float3 p, float2 px)
{
    if (_SeeBody.w + _SeeAim.w < 0.01 || p.y < _SeeEye.w || any(abs(_WorldSpaceCameraPos - _SeeEye.xyz) > 0.05)) return; // 물웅덩이에 비친 모습은 그대로 둔다
    half k = max(SeeTube(p, _SeeBody, float2(0.9, 1.9), 1.7), SeeTube(p, _SeeAim, float2(0.7, 0.9), 0.4)); if (k <= 0) return;
    uint2 q = uint2(px) & 3; const half4x4 bayer = half4x4(0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5); clip((bayer[q.y][q.x] + 0.5) / 16 - k * 0.9); // 열에 하나쯤은 남겨 무엇이 있는지 알게 한다
}

// ---- 뚫린 면(_Cut): 철망 발판과 울타리. 막대 두께만큼 옆에서 보면 막혀 보인다
#ifdef _CUT
half Bars(float x, float shift, float gap, float w) { float a = x / gap, b = (x + shift) / gap, h = w / gap * 0.5; float lo = min(a, b), hi = max(a, b); float f = fwidth(a) * 0.5; float near = abs(frac(lo + 0.5) - 0.5), over = ceil(lo + h) <= hi + h ? 1 : 0; return max(over, smoothstep(h + f, h - f, near)); }
// 침엽 가지 한 장: 가운데 줄기에서 잔가지가 비스듬히 나고 바늘잎이 붙는다. L은 가지 길이(미터)
half Spray(float2 m, float L, float w, inout half shade)
{
    float v = m.y / L, x = abs(m.x), reach = L * (0.62 * (1 - v) + 0.05), gap = 0.085 + 0.03 * L * 0.2, s = m.y - x * 0.85; float id = floor(s / gap), f = frac(s / gap) - 0.5, r = MapHash(float2(id, m.x > 0 ? 3.7 : 9.1)); reach *= 0.72 + 0.42 * r;
    float t = x / max(reach, 1e-3), band = (0.40 + 0.16 * r) * (1 - t * t * 0.75), needle = abs(frac((m.y + x * 1.6) / 0.011) - 0.5) * 2; float d = band - abs(f) - 0.16 * needle * saturate(1 - w / 0.006); d = lerp(d, 0.42 - t * 0.5 - 0.14 * r, smoothstep(0.02, 0.07, w)); shade *= 0.72 + 0.5 * t; float stem = (0.010 + 0.012 * (1 - v)) - x;
    return max(t < 1 && s > -gap && v < 1.02 ? saturate(d * gap / max(w, 1e-4) + 0.5) : 0, saturate(stem / max(w, 1e-4) + 0.5));
}
// 넓은잎 한 무리: 칸마다 잎 하나를 돌려 놓고 둥글게 오려 낸다
half Leaves(float2 m, float R, float w, inout half shade)
{
    float g = 0.105; float2 c = m / g, b = floor(c); half best = 0; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
    {
        float2 q = b + float2(i, j); float h = MapHash(q + 3.3), k = MapHash(q.yx + 17.1); float2 o = (q + 0.5 + (float2(h, k) - 0.5) * 0.7); if (length(o * g) > R * (0.80 + 0.25 * k)) continue; float a = h * 6.283; float2 d = c - o; d = float2(d.x * cos(a) + d.y * sin(a), d.y * cos(a) - d.x * sin(a)); float e = 1 - (abs(d.x) / 0.34 * (1 + d.y * 0.6) + d.y * d.y / 0.46); e = saturate(e * g * 0.4 / max(w, 1e-4) + 0.5); if (e > best) { best = e; shade = (0.72 + 0.56 * k) * (1 - 0.25 * smoothstep(0.05, 0, abs(d.x)) * step(w, 0.01)); }
    }
    return lerp(best, step(length(m), R * 0.82), smoothstep(0.035, 0.09, w));
}
half Blades(float2 m, float H, float w, inout half shade)
{
    float g = 0.022, b = floor(m.x / g); half best = 0; float y = m.y / H; for (int i = -2; i <= 2; i++) { float h = MapHash(float2(b + i, 5.3)), k = MapHash(float2(b + i, 11.9)); float x = (b + i + 0.5 + (h - 0.5)) * g + (k - 0.5) * 0.16 * y * y, top = 0.45 + 0.55 * h; float e = 0.0075 * (1 - y / top) + 0.001 - abs(m.x - x); if (y < top) best = max(best, saturate(e / max(w, 1e-4) + 0.5)); } shade = 0.55 + 0.6 * saturate(y); return best;
}
void Cut(float2 m, half mode, float len, float3 view, float3 n, float3 T, float3 S, inout half shade)
{
    float w = max(fwidth(m.x), fwidth(m.y)); half a; if (mode > 4.5) { a = mode < 5.5 ? Spray(m, len, w, shade) : mode < 6.5 ? Leaves(m, len, w, shade) : Blades(m, len, w, shade); clip(a - 0.45); return; } float c = max(0.12, abs(dot(view, n))); float2 lean = float2(dot(view, T), dot(view, S)) / c * -0.03;
    if (mode < 3.5) { a = max(Bars(m.y, lean.y, 0.034, 0.005), Bars(m.x, lean.x * 0.25, 0.10, 0.006)); a = max(a, smoothstep(0.011, 0.022, w)); shade = lerp(1, 0.42, smoothstep(0.004, 0.02, w)); }
    else { float2 r = float2(m.x + m.y, m.x - m.y); a = max(Bars(r.x, 0, 0.085, 0.006 + w * 0.5), Bars(r.y, 0, 0.085, 0.006 + w * 0.5)); float fade = smoothstep(0.018, 0.05, w); if (fade > 0) { shade = 1; } }
    clip(a - 0.5);
}
#endif
#endif
