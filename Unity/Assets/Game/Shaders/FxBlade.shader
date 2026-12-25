Shader "Ceasefire/FxBlade"
{
    // 빔 날을 감싸는 빛. 눈을 마주 보는 가운데는 진하고 옆으로 돌아가는 가장자리는 옅어져 윤곽이 부드럽다
    Properties { [HDR] _BaseColor("Color", Color) = (1,1,1,1) _Soft("Soft", Float) = 1.6 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend One One, Zero One
            ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _BaseColor; float _Soft; CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 p : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; float fog : TEXCOORD2; };
            V Vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.fog = ComputeFogFactor(o.p.z); return o; }
            half4 Frag(V i) : SV_Target
            {
                float a = pow(saturate(dot(normalize(i.n), normalize(GetWorldSpaceViewDir(i.w)))), _Soft); return half4(_BaseColor.rgb * a * saturate(ComputeFogIntensity(i.fog)), 0);
            }
            ENDHLSL
        }
    }
}
