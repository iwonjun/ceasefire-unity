Shader "Ceasefire/Rim"
{
    // 어두운 전장에서 기체가 받는 달빛. 달을 보는 쪽 가장자리에만 원래 재질 위에 더해서 그린다
    Properties { _BaseColor("Color", Color) = (1,1,1,1) _From("From", Vector) = (0,1,0,0) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" }
        Pass
        {
            Blend One One ZWrite Off ZTest LEqual Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _From;
            CBUFFER_END
            struct V { float4 at : POSITION; float3 n : NORMAL; };
            struct F { float4 at : SV_POSITION; float3 n : TEXCOORD0; float3 v : TEXCOORD1; };
            F vert(V i) { F o; float3 w = TransformObjectToWorld(i.at.xyz); o.at = TransformWorldToHClip(w); o.n = TransformObjectToWorldNormal(i.n); o.v = GetWorldSpaceViewDir(w); return o; }
            half4 frag(F i) : SV_Target { float3 n = normalize(i.n); float k = 1 - saturate(dot(n, normalize(i.v))), m = saturate(dot(n, _From.xyz) * 0.7 + 0.3); k = 0.05 + 0.1 * m + 0.85 * k * k * sqrt(k) * m * m; return half4(_BaseColor.rgb * k, 0); }
            ENDHLSL
        }
    }
}
