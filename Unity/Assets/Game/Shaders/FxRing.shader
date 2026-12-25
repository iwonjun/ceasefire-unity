Shader "Ceasefire/FxRing"
{
    Properties { [HDR] _BaseColor("Color", Color) = (1,0.3,0.2,1) _Fill("Fill", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _BaseColor; float _Fill; CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            V Vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv * 2 - 1; return o; }
            half4 Frag(V i) : SV_Target
            {
                float r = length(i.uv), w = fwidth(r) * 1.5;
                float edge = smoothstep(0.9 - w, 0.9, r) * (1 - smoothstep(1 - w, 1, r));
                float inner = (1 - smoothstep(_Fill * 0.9 - w, _Fill * 0.9, r)) * 0.28;
                float tick = step(0.6, r) * (1 - step(0.86, r)) * step(abs(frac(atan2(i.uv.y, i.uv.x) / 6.2832 * 4 + 0.5) - 0.5), 0.012) ;
                half4 c = _BaseColor; c.a *= saturate(max(max(edge, inner), tick)); return c;
            }
            ENDHLSL
        }
    }
}
