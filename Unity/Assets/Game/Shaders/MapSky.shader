// 전장 맵의 하늘: 해나 달, 지평선 빛, 구름, 별. 값은 생성기의 look에서 온다
Shader "Ceasefire/MapSky"
{
    Properties
    {
        _High("High", Color) = (0.3,0.4,0.55,1) _Low("Low", Color) = (0.7,0.74,0.78,1) _Ground("Ground", Color) = (0.4,0.4,0.4,1) _Glow("Glow", Color) = (1,0.8,0.5,1) _Cloud("Cloud", Color) = (0.7,0.7,0.7,1) _Disc("Disc", Color) = (1,1,1,1)
        _GlowDir("Glow direction", Vector) = (0,0,1,0) _SunDir("Sun direction", Vector) = (0,1,0,0) _GlowPower("Glow power", Float) = 0.5 _Clouds("Cloud cover", Range(0,1)) = 0.4 _Stars("Stars", Range(0,1)) = 0 _SunSize("Sun size", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _High, _Low, _Ground, _Glow, _Cloud, _Disc; float4 _GlowDir, _SunDir; float _GlowPower, _Clouds, _Stars, _SunSize;
            CBUFFER_END
            struct A { float4 p : POSITION; }; struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            V Vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.d = i.p.xyz; return o; }
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(Hash(i), Hash(i+float2(1,0)), f.x), lerp(Hash(i+float2(0,1)), Hash(i+1), f.x), f.y); }
            float Fbm(float2 p) { float s = 0, a = 0.5; for (int i = 0; i < 5; i++) { s += Noise(p) * a; p = p * 2.03 + 17.1; a *= 0.5; } return s; }
            half4 Frag(V i) : SV_Target
            {
                float3 d = normalize(i.d), sun = normalize(_SunDir.xyz); float h = saturate(d.y), toSun = saturate(dot(d, sun)); half3 c = lerp(_Low.rgb, _High.rgb, pow(h, 0.55));
                float side = saturate(dot(normalize(d.xz + 1e-5), normalize(_GlowDir.xz + 1e-5)) * 0.5 + 0.5); float glow = pow(saturate(1 - abs(d.y) * 1.9), 3) * pow(side, 3) + pow(toSun, 24) * 0.5; c += _Glow.rgb * glow * _GlowPower;
                if (_Stars > 0 && d.y > 0) { float2 q = d.xz / (h + 0.35) * 90; float2 k = floor(q); float r = Hash(k); float2 o = frac(q) - 0.5 - (float2(Hash(k + 7.3), Hash(k + 3.1)) - 0.5) * 0.6; c += smoothstep(0.16, 0.02, length(o)) * step(0.93, r) * (r - 0.92) * 11 * _Stars * smoothstep(0.02, 0.3, h) * half3(0.85, 0.92, 1); }
                float disc = smoothstep(0.99990 - 0.00035 * _SunSize, 0.99996 - 0.00022 * _SunSize, dot(d, sun)); c += _Disc.rgb * disc * 2.2;
                float2 q = d.xz / (h + 0.16) * 0.9 + _Time.y * 0.0035; float n = Fbm(q + Fbm(q * 0.7 + 3.7) * 0.8); float cover = smoothstep(0.86 - _Clouds * 0.62, 1.08 - _Clouds * 0.55, n + 0.12) * smoothstep(-0.02, 0.14, d.y);
                half3 cloud = _Cloud.rgb * lerp(0.72, 1.12, Fbm(q * 1.7 + 9.2)) + _Glow.rgb * _GlowPower * (pow(side, 4) * 0.35 * (1 - h) + pow(toSun, 6) * 0.3); c = lerp(c, cloud, saturate(cover) * 0.92);
                half3 haze = unity_FogColor.rgb; c = lerp(c, haze, smoothstep(0.10, 0.0, d.y) * 0.65); c = lerp(c, lerp(haze, _Ground.rgb, smoothstep(-0.25, -0.7, d.y)), smoothstep(0.01, -0.03, d.y)); return half4(c, 1); // 지평선은 안개에 잠긴다
            }
            ENDHLSL
        }
    }
}
