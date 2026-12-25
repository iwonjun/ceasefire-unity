Shader "Ceasefire/NightSky"
{
    Properties { _Low("Low", Color) = (0.07,0.09,0.13,1) _High("High", Color) = (0.015,0.02,0.035,1) _Glow("Horizon glow", Color) = (0.2,0.11,0.06,1) }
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
            half4 _Low, _High, _Glow;
            struct A { float4 p : POSITION; }; struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            V Vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.d = i.p.xyz; return o; }
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(Hash(i), Hash(i+float2(1,0)), f.x), lerp(Hash(i+float2(0,1)), Hash(i+1), f.x), f.y); }
            half4 Frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float h = saturate(d.y); half3 c = lerp(_Low.rgb, _High.rgb, pow(h, 0.5));
                float2 q = d.xz / (h + 0.18) * 1.4 + _Time.y * 0.006; float n = Noise(q) * 0.55 + Noise(q * 2.3) * 0.3 + Noise(q * 5.1) * 0.15;
                c += _Low.rgb * (smoothstep(0.42, 0.85, n) * 0.55) * smoothstep(0, 0.2, h);
                c += _Glow.rgb * pow(saturate(1 - abs(d.y) * 3.5), 3) * saturate(dot(normalize(d.xz), normalize(float2(-0.3, 1))) * 0.6 + 0.4); // 북쪽 멀리 타는 빛
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
