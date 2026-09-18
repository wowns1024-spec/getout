Shader "GetOut/SafeHighlightXray"
{
    Properties
    {
        _Color ("Outline Color", Color) = (1.0, 0.82, 0.15, 0.9)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.5
        _PulseSpeed ("Pulse Speed", Float) = 2
        _PulseAmount ("Pulse Amount", Range(0, 1)) = 0.3
        _MinAlpha ("Min Alpha", Range(0, 1)) = 0.25
    }
    SubShader
    {
        // 벽 뒤에서도 보여야 하는 표시 전용 레이어라 깊이 테스트를 끈다(항상 통과) —
        // 실제 지오메트리가 아니라 "집주인만 보는 위치 정보"다.
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+400" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "XrayOutline"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _RimPower;
                float _PulseSpeed;
                float _PulseAmount;
                float _MinAlpha;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
            };

            Varyings Vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs vpi = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = vpi.positionCS;
                OUT.positionWS = vpi.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            float4 Frag(Varyings IN) : SV_Target
            {
                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float ndotv = saturate(dot(normalize(IN.normalWS), viewDir));
                float rim = pow(1.0 - ndotv, _RimPower);

                float pulse = sin(_Time.y * _PulseSpeed) * 0.5 + 0.5;
                float alpha = lerp(_MinAlpha, 1.0, rim);
                alpha *= lerp(1.0 - _PulseAmount, 1.0, pulse);

                return float4(_Color.rgb, saturate(alpha * _Color.a));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
