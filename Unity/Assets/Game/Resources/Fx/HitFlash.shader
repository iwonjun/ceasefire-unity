Shader "Ceasefire/HitFlash"
{
    Properties { _BaseColor("Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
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
            half4 frag(F i) : SV_Target { float k = 0.22 + 0.78 * (1 - saturate(dot(normalize(i.n), normalize(i.v)))); return half4(_BaseColor.rgb * k, 1); }
            ENDHLSL
        }
    }
}
