Shader "Ceasefire/FxGlow"
{
    // 입자와 빛줄기. 텍스처 없이 UV만으로 부드러운 모양을 만든다. _Shape: 0 원, 1 가로로 긴 선, 2 연기, 3 조각, 4 싸움터의 연기와 증기(밤에는 어둡다), 5 불꽃과 분사
    Properties { [HDR] _BaseColor("Color", Color) = (1,1,1,1) _Shape("Shape", Float) = 0 [Enum(UnityEngine.Rendering.BlendMode)] _Src("Src", Float) = 5 [Enum(UnityEngine.Rendering.BlendMode)] _Dst("Dst", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend [_Src] [_Dst], Zero One
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _BaseColor; float _Shape, _Src, _Dst; CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; float fog : TEXCOORD1; float eye : TEXCOORD2; float3 w : TEXCOORD3; };
            V Vert(A i) { V o; float3 w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(w); o.c = i.c * _BaseColor; o.uv = i.uv; o.fog = ComputeFogFactor(o.p.z); o.eye = -TransformWorldToView(w).z; o.w = w; return o; }
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(Hash(i), Hash(i+float2(1,0)), f.x), lerp(Hash(i+float2(0,1)), Hash(i+1), f.x), f.y); }
            half4 Frag(V i) : SV_Target
            {
                float2 q = i.uv * 2 - 1; float a;
                if (_Shape < 0.5) { a = saturate(1 - dot(q, q)); a *= a; }
                else if (_Shape < 1.5) { a = saturate(1 - abs(q.y)); a = a * a * (3 - 2 * a) * saturate(i.eye * 0.45 - 0.5); } // 카메라 코앞을 지나는 빛줄기가 화면을 덮지 않게 한다
                else if (_Shape < 2.5) { a = saturate(1 - dot(q, q)); a *= smoothstep(0.1, 0.8, Noise(i.uv * 4 + i.c.r * 13) * 0.6 + a * 0.7); }
                else if (_Shape < 3.5) a = step(max(abs(q.x), abs(q.y)), 0.8);
                else if (_Shape > 4.5)
                {
                    // 가장자리가 찢긴 불길. 밝은 심이 있고 사라질수록 구멍이 커진다
                    float2 s = float2(i.w.x + i.w.z * 0.7, i.w.y - _Time.y * 2.5); float n = Noise(i.uv * 3 + s * 0.4) * 0.5 + Noise(s * 2.6) * 0.5; a = saturate(1 - dot(q, q)); a = a * a * smoothstep(0.35, 0.95, n + a * 0.55 - (1 - saturate(i.c.a)) * 0.35);
                }
                else
                {
                    // 무늬를 세상 좌표에 두어 여러 덩이가 한 구름으로 이어진다
                    float2 s = float2(i.w.x + i.w.z * 0.7, i.w.y - _Time.y * 0.3); float n = Noise(i.uv * 2.2 + s * 0.2) * 0.45 + Noise(s * 1.4) * 0.35 + Noise(s * 3.3) * 0.2; a = saturate(1 - dot(q, q)); a = a * a * smoothstep(0.3, 0.75, n * 0.85 + a * 0.22);
                    half3 day = SampleSH(half3(0, 1, 0)) + GetMainLight().color * 0.4; i.c.rgb *= lerp(0.3, 1, saturate(dot(day, half3(0.3, 0.59, 0.11))));
                }
                if (_Shape < 0.5 || _Shape > 3.5 || (_Shape > 1.5 && _Shape < 2.5))
                {
                    float scene = LinearEyeDepth(SampleSceneDepth(i.p.xy / _ScaledScreenParams.xy), _ZBufferParams); a *= saturate((scene - i.eye) * 1.2) * saturate(i.eye * 0.6 - 0.4);
                }
                half4 c = i.c; c.a *= a;
                if (_Dst < 1.5) c.a *= saturate(ComputeFogIntensity(i.fog)); else c.rgb = MixFog(c.rgb, i.fog);
                return c;
            }
            ENDHLSL
        }
    }
}
