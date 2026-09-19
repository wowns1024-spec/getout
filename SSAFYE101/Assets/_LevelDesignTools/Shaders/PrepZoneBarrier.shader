Shader "GetOut/PrepZoneBarrier"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.35, 0.55, 0.95, 0.35)
        _RimColor ("Rim Color", Color) = (0.75, 0.9, 1.0, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3
        _WaveFrequency ("Wave Frequency", Float) = 6
        _WaveSpeed ("Wave Speed", Float) = 1.2
        _WaveAmplitude ("Wave Amplitude", Range(0, 1)) = 0.35
        _ScrollSpeed ("Scroll Speed", Float) = 0.4
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _RimColor;
                float _RimPower;
                float _WaveFrequency;
                float _WaveSpeed;
                float _WaveAmplitude;
                float _ScrollSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float2 uv          : TEXCOORD2;
            };

            Varyings Vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs vpi = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = vpi.positionCS;
                OUT.positionWS = vpi.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                return OUT;
            }

            float4 Frag(Varyings IN) : SV_Target
            {
                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float ndotv = saturate(dot(normalize(IN.normalWS), viewDir));
                float rim = pow(1.0 - ndotv, _RimPower);

                float t = _Time.y;
                // 두 방향의 사인파를 겹쳐 물결치는 간섭무늬를 흉내낸다(텍스처 없이).
                float wave = sin(IN.uv.y * _WaveFrequency + t * _WaveSpeed)
                           + sin(IN.uv.x * _WaveFrequency * 0.7 - t * _WaveSpeed * 0.8);
                wave = wave * 0.25 + 0.5; // 0..1 근사

                float scroll = frac(IN.uv.y * 2.0 - t * _ScrollSpeed);

                float pattern = saturate(wave * _WaveAmplitude + (1.0 - _WaveAmplitude));
                float alpha = saturate(_BaseColor.a * pattern + rim * _RimColor.a);
                float3 color = lerp(_BaseColor.rgb, _RimColor.rgb, rim);
                color = lerp(color, _RimColor.rgb, scroll * 0.15 * wave);

                return float4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
