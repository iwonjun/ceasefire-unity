Shader "Ceasefire/FxWeather"
{
    // 빗줄기와 눈송이. MapWeather가 넣은 높이 지도보다 아래(지붕 밑)에서는 그리지 않는다
    Properties { [HDR] _BaseColor("Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _BaseColor; CBUFFER_END
            float _MapCover; float4 _MapArea; TEXTURE2D(_MapTop); SAMPLER(sampler_MapTop);
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; float fog : TEXCOORD1; float eye : TEXCOORD2; float3 w : TEXCOORD3; };
            V Vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.c = i.c * _BaseColor; o.uv = i.uv; o.fog = ComputeFogFactor(o.p.z); o.eye = -TransformWorldToView(o.w).z; return o; }
            half4 Frag(V i) : SV_Target
            {
                if (_MapCover > 0.5) { float2 uv = (i.w.xz - _MapArea.xy) * _MapArea.zw; if (all(uv > 0) && all(uv < 1) && SAMPLE_TEXTURE2D_LOD(_MapTop, sampler_MapTop, uv, 0).r > i.w.y + 0.3) discard; }
                float2 q = i.uv * 2 - 1; float a = saturate(1 - dot(q, q)); a *= a;
                float scene = LinearEyeDepth(SampleSceneDepth(i.p.xy / _ScaledScreenParams.xy), _ZBufferParams); a *= saturate((scene - i.eye) * 1.2) * saturate(i.eye * 0.6 - 0.4);
                half4 c = i.c; c.a *= a; c.rgb = MixFog(c.rgb, i.fog); return c;
            }
            ENDHLSL
        }
    }
}
