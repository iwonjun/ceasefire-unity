Shader "Ceasefire/Rim"
{
    // 어두운 전장에서 기체의 가장자리를 밝힌다. 원래 재질 위에 더해서 그린다
    Properties { _BaseColor("Color", Color) = (1,1,1,1) }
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
            float4 _BaseColor;
            CBUFFER_END
            struct V { float4 at : POSITION; float3 n : NORMAL; };
            struct F { float4 at : SV_POSITION; float3 n : TEXCOORD0; float3 v : TEXCOORD1; };
            F vert(V i) { F o; float3 w = TransformObjectToWorld(i.at.xyz); o.at = TransformWorldToHClip(w); o.n = TransformObjectToWorldNormal(i.n); o.v = GetWorldSpaceViewDir(w); return o; }
            half4 frag(F i) : SV_Target { float k = 1 - saturate(dot(normalize(i.n), normalize(i.v))); k = 0.06 + 0.94 * k * k * sqrt(k); return half4(_BaseColor.rgb * k, 0); }
            ENDHLSL
        }
    }
}
