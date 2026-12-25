Shader "Ceasefire/CallScreen"
{
    // 정비고 단말에 뜨는 통화 화면
    Properties { _MainTex("Face", 2D) = "black" {} _Back("Back", Color) = (0.02,0.09,0.12,1) _Power("Power", Float) = 1 _Frame("Frame", Vector) = (0.5,0.8,0.34,1.46) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial) float4 _MainTex_ST; half4 _Back; float4 _Frame; float _Power; CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; }; struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            V Vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; return o; }
            half4 Frag(V i) : SV_Target
            {
                float tear = step(0.985, frac(sin(floor(_Time.y * 9) * 91.7) * 437.5)) * 0.02 * step(0.5, frac(i.uv.y * 7)); float2 q = (i.uv - 0.5) * float2(1.5625, 1); // 화면 5.0×3.2
                float2 f = float2(_Frame.x + q.x * _Frame.z * _Frame.w + tear, _Frame.y + q.y * _Frame.z); half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, f) * step(0, f.x) * step(f.x, 1) * step(f.y, 1);
                half3 c = lerp(_Back.rgb * (1.2 - length(q)), t.rgb * half3(0.72, 0.95, 1.02), t.a); c *= 0.86 + 0.14 * sin(i.uv.y * 420); c += half3(0.02, 0.08, 0.1) * smoothstep(0.96, 1, frac(i.uv.y - _Time.y * 0.12));
                float2 e = abs(i.uv - 0.5) * 2; c *= 1 - pow(max(e.x, e.y), 8) * 0.6; return half4(c * _Power, 1);
            }
            ENDHLSL
        }
    }
}
