Shader "Ceasefire/Surface"
{
    Properties
    {
        [NoScaleOffset] _SurfA("Surface A", 2DArray) = "" {} [NoScaleOffset] _SurfB("Surface B", 2DArray) = "" {}
        [NoScaleOffset] _Atlas("Atlas", 2D) = "white" {} [NoScaleOffset] _AtlasB("Atlas B", 2D) = "gray" {}
        _BaseColor("Color", Color) = (1,1,1,1) _Glow("Glow", Float) = 0 _Cull("Cull", Float) = 2 _Src("Src", Float) = 1 _Dst("Dst", Float) = 0 _ZW("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" }
        HLSLINCLUDE
        #pragma target 4.5
        #pragma shader_feature_local _CUT
        #include "Surface.hlsl"
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float2 lm : TEXCOORD1; float2 st : TEXCOORD3; float4 ex : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Slim { float4 positionCS : SV_POSITION; float3 n : TEXCOORD0; float3 p : TEXCOORD1;
        #ifdef _CUT
            float2 st : TEXCOORD2; nointerpolation half mode : TEXCOORD3; half size : TEXCOORD4; half len : TEXCOORD5;
        #endif
            UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
        void SlimCut(Slim i)
        {
            See(i.p, i.positionCS.xy);
        #ifdef _CUT
            float3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.p); float2 m = i.st * i.size; float3 dpx = ddx(i.p), dpy = ddy(i.p); float2 dx = ddx(m), dy = ddy(m); float3 T = normalize(cross(dpy, n) * dx.x + cross(n, dpx) * dy.x), S = normalize(cross(dpy, n) * dx.y + cross(n, dpx) * dy.y); half shade = 1; Cut(m, i.mode, i.len, v, n, T, S, shade);
        #endif
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode" = "UniversalForward" } Blend [_Src] [_Dst] ZWrite [_ZW] Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _GLASS
            #pragma shader_feature_local_fragment _CLEARCOAT
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
            #include "WetMirror.hlsl"
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float3 p : TEXCOORD0; float3 n : TEXCOORD1; float4 uv : TEXCOORD2; half4 tint : TEXCOORD3; nointerpolation half4 kind : TEXCOORD4; half2 ao : TEXCOORD5; half fog : TEXCOORD6; half3 vertexSH : TEXCOORD7;
            #ifdef USE_APV_PROBE_OCCLUSION
                float4 probeOcclusion : TEXCOORD8;
            #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.p); o.n = TransformObjectToWorldNormal(v.normalOS); o.uv = float4(v.uv, v.st); o.tint = half4(SRGBToLinear(v.color.rgb), v.color.a); o.kind = v.ex; o.ao = v.ex.zw; o.fog = 0;
                OUTPUT_SH4(o.p, o.n, GetWorldSpaceNormalizeViewDir(o.p), o.vertexSH, o.probeOcclusion); return o;
            }
            half4 Frag(Varyings i, bool face : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); See(i.p, i.positionCS.xy);
                SurfaceIn q; q.p = i.p; q.n = i.n; q.uv = i.uv.xy; q.st = i.uv.zw; q.tint = i.tint; q.ex = half4(i.kind.xy, i.ao); q.view = GetWorldSpaceNormalizeViewDir(i.p);
            #ifdef _CUT
                if (!face && q.ex.y < 4.5) q.n = -q.n; half shade = 1; bool leafy = q.ex.y > 4.5; { float3 n = normalize(q.n); float2 m = q.st * SURFACE_LAYERS[(int)(q.ex.x + 0.5)].x; float3 dpx = ddx(q.p), dpy = ddy(q.p); float2 dx = ddx(m), dy = ddy(m); float3 T = normalize(cross(dpy, n) * dx.x + cross(n, dpx) * dy.x), S = normalize(cross(dpy, n) * dx.y + cross(n, dpx) * dy.y); Cut(m, q.ex.y, q.ex.w, q.view, n, T, S, shade); } q.ex.y = 0; if (leafy) { q.ex.w = 0; float lump = MapNoise(q.p.xz * 3.1 + q.p.y) * 0.6 + MapNoise(q.p.xz * 9.7) * 0.4; float cover = saturate(q.tint.a * (face ? 1 : 0.15) * 1.7 - 0.25 - lump * 0.7 + (_MapSnow > 0.1 ? _MapSnow * 0.5 : 0)); q.tint.rgb = lerp(q.tint.rgb, half3(0.55, 0.60, 0.68), smoothstep(0.0, 0.35, cover)); q.tint.a = 0.1; }
            #endif
                SurfaceOut k = Shade(q);
            #ifdef _CUT
                k.albedo *= shade; k.ao *= shade;
            #endif
                SurfaceData s = (SurfaceData)0; s.albedo = k.albedo; s.metallic = k.metal; s.smoothness = 1 - k.rough; s.occlusion = k.ao; s.emission = k.emission; s.normalTS = half3(0, 0, 1); s.alpha = 1;
            #ifdef _CLEARCOAT
                s.clearCoatMask = k.coat * 0.85; s.clearCoatSmoothness = 0.9;
            #endif
                InputData d = (InputData)0; d.positionWS = i.p; d.normalWS = k.n; d.viewDirectionWS = q.view; d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); d.fogCoord = InitializeInputDataFog(float4(i.p, 1), i.fog);
            #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                d.shadowCoord = TransformWorldToShadowCoord(i.p);
            #endif
            #if defined(_DBUFFER)
                ApplyDecalToSurfaceData(i.positionCS, s, d);
            #endif
            #if defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
                d.bakedGI = SAMPLE_GI(i.vertexSH, GetAbsolutePositionWS(i.p), d.normalWS, d.viewDirectionWS, i.positionCS.xy, i.probeOcclusion, d.shadowMask);
            #else
                d.bakedGI = SampleSHPixel(i.vertexSH, d.normalWS); d.shadowMask = half4(1, 1, 1, 1);
            #endif
                if (_SurfDebug > 0.5) { float4 L = SURFACE_LAYERS[(int)(q.ex.x + 0.5)]; return half4(_SurfDebug < 1.5 ? q.tint.rgb : _SurfDebug < 2.5 ? half3(q.ex.x / 27, q.ex.y / 3, q.ex.z) : _SurfDebug < 3.5 ? k.albedo : _SurfDebug < 4.5 ? d.normalWS * 0.5 + 0.5 : _SurfDebug < 5.5 ? half3(k.rough, k.metal, k.ao) : half3(L.x / 8, L.y, L.z), 1); }
                half4 c = UniversalFragmentPBR(d, s); d.positionCS = i.positionCS; c.rgb += WetMirror(d, s, i.n);
            #ifdef _GLASS
                half f = pow(1 - saturate(dot(d.normalWS, d.viewDirectionWS)), 4); c.a = saturate(0.30 + 0.5 * f + k.rough * 0.5); c.rgb = MixFog(c.rgb, d.fogCoord); return c;
            #endif
                return half4(MixFog(c.rgb, d.fogCoord), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            Slim Vert(Attributes v)
            {
                Slim o = (Slim)0; UNITY_SETUP_INSTANCE_ID(v); float3 p = TransformObjectToWorld(v.positionOS.xyz), n = TransformObjectToWorldNormal(v.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - p);
            #else
                float3 l = _LightDirection;
            #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, l))); o.n = n; o.p = p;
            #ifdef _CUT
                o.st = v.st; o.mode = v.ex.y; o.len = v.ex.w; o.size = SURFACE_LAYERS[(int)(v.ex.x + 0.5)].x;
            #endif
                return o;
            }
            half4 Frag(Slim i) : SV_Target
            {
            #ifdef _CUT
                float2 m = i.st * i.size; if (i.mode < 3.5) clip(max(step(frac(m.y / 0.034), 0.3), step(frac(m.x / 0.1), 0.1)) - 0.5); else clip(0.12 - min(frac((m.x + m.y) / 0.085), frac((m.x - m.y) / 0.085)));
            #endif
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" } ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            Slim Vert(Attributes v)
            {
                Slim o = (Slim)0; UNITY_SETUP_INSTANCE_ID(v); float3 p = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(p); o.n = TransformObjectToWorldNormal(v.normalOS); o.p = p;
            #ifdef _CUT
                o.st = v.st; o.mode = v.ex.y; o.len = v.ex.w; o.size = SURFACE_LAYERS[(int)(v.ex.x + 0.5)].x;
            #endif
                return o;
            }
            half Frag(Slim i) : SV_Target { SlimCut(i); return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" } ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            Slim Vert(Attributes v)
            {
                Slim o = (Slim)0; UNITY_SETUP_INSTANCE_ID(v); float3 p = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(p); o.n = TransformObjectToWorldNormal(v.normalOS); o.p = p;
            #ifdef _CUT
                o.st = v.st; o.mode = v.ex.y; o.len = v.ex.w; o.size = SURFACE_LAYERS[(int)(v.ex.x + 0.5)].x;
            #endif
                return o;
            }
            half4 Frag(Slim i, bool face : SV_IsFrontFace) : SV_Target { SlimCut(i); return half4(normalize(i.n) * (face ? 1 : -1), 0); }
            ENDHLSL
        }
        Pass // 움직이는 버스와 화물차의 속도. 모션 블러가 쓴다
        {
            Name "MotionVectors" Tags { "LightMode" = "MotionVectors" } ColorMask RG Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"
            struct Moved { Slim s; float4 now : TEXCOORD6; float4 old : TEXCOORD7; };
            Moved Vert(Attributes v)
            {
                Moved o = (Moved)0; UNITY_SETUP_INSTANCE_ID(v); float3 p = TransformObjectToWorld(v.positionOS.xyz); o.s.positionCS = TransformWorldToHClip(p); o.s.n = TransformObjectToWorldNormal(v.normalOS); o.s.p = p;
                o.now = mul(_NonJitteredViewProjMatrix, float4(p, 1)); o.old = mul(_PrevViewProjMatrix, mul(UNITY_PREV_MATRIX_M, float4(v.positionOS.xyz, 1)));
            #ifdef _CUT
                o.s.st = v.st; o.s.mode = v.ex.y; o.s.len = v.ex.w; o.s.size = SURFACE_LAYERS[(int)(v.ex.x + 0.5)].x;
            #endif
                return o;
            }
            float4 Frag(Moved i) : SV_Target { SlimCut(i.s); return float4(CalcNdcMotionVectorFromCsPositions(i.now, i.old), 0, 0); }
            ENDHLSL
        }
    }
}
