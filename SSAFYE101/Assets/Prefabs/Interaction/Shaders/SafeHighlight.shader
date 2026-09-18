// 금고 강조 — 집주인 화면에서만 켜지는 셸 아웃라인 (S15P21E101-455).
//
// <b>셸 방식이다.</b> 원본 메시를 법선 방향으로 조금 부풀려 앞면을 버리고(Cull Front) 뒷면만 그린다.
// 그래서 원본이 눈에 보일 때는 <b>테두리</b>만 삐져나오고, 원본이 벽에 가려지면 셸 전체가
// <b>실루엣</b>으로 남는다 — 한 패스로 두 가지가 다 나온다.
//
// <b>ZTest Always 가 「벽 너머」다.</b> 깊이 검사를 끄므로 무엇에 가려져도 그려진다.
// 집주인은 자기 집이라 금고 위치를 늘 아는 쪽이 맞다는 결정(사용자 2026-09-18).
//
// ZWrite 는 끈다 — 이 셸이 깊이를 남기면 뒤에 그려질 것들이 금고 모양으로 잘려 나간다.
Shader "GetOut/SafeHighlight"
{
    Properties
    {
        _Color("Color", Color) = (1, 0.78, 0.25, 0.85)
        // 부풀리는 두께(오브젝트 공간). 금고 스케일이 곱해지므로 프리팹에서 눈으로 맞춘다.
        _Thickness("Thickness", Float) = 0.02
    }

    SubShader
    {
        // Overlay 큐 — 불투명·반투명이 다 그려진 뒤에 얹는다.
        Tags { "RenderType" = "Transparent" "Queue" = "Overlay" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Shell"
            Cull Front
            ZTest Always
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            // SRP Batcher 호환 — 재질 프로퍼티는 이 버퍼 안에 있어야 한다.
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float  _Thickness;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 inflated = IN.positionOS.xyz + normalize(IN.normalOS) * _Thickness;
                OUT.positionCS = TransformObjectToHClip(inflated);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                return half4(_Color.rgb, _Color.a);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
