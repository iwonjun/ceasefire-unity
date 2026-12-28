// 같은 자리에서 만든 그림 두 장을 부분마다 바꾼다. 창문이 하나씩, 계기판의 등이 한 묶음씩 꺼진다
Shader "Ceasefire/StillMix"
{
    Properties { _MainTex ("지금 그림", 2D) = "white" {} _Next ("바뀔 그림", 2D) = "black" {} _All ("전체", Range(0, 1)) = 0 _Soft ("가장자리", Float) = 0.012 }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Next; float _All, _Soft; int _Count; float4 _Spots[32]; float _Level[32]; // 가운데 x, y와 반 너비, 반 높이. 그림 안의 자리(0~1)
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            float4 frag (v2f i) : SV_Target
            {
                float k = _All; for (int n = 0; n < _Count; n++) { float2 d = max(abs(i.uv - _Spots[n].xy) - _Spots[n].zw, 0) * float2(1.78, 1); k = max(k, _Level[n] * (1 - smoothstep(0, _Soft, length(d)))); }
                float3 c = lerp(tex2D(_MainTex, i.uv).rgb, tex2D(_Next, i.uv).rgb, k); return float4(c * i.color.rgb, i.color.a);
            }
            ENDCG
        }
    }
}
