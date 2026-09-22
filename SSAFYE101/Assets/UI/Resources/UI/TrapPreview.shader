Shader "GetOut/UI/TrapPreview"
{
    Properties
    {
        _Color("Color", Color) = (0.3,0.8,0.5,0.3)
        _Edge("Edge", Float) = 0
        [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
        _Badge("Badge", Float) = 0
        _OutlineColor("Outline Color", Color) = (0.106,0.133,0.188,1)
        [Enum(UnityEngine.Rendering.CompareFunction)] _DepthTest("Depth Test", Float) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest [_DepthTest]
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; half4 color : COLOR; };
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _Edge;
            float4 _ClipPlane;
            float _ClipEnabled;
            float _Badge;
            float4 _OutlineColor;
            CBUFFER_END
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv; o.color = v.color;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                if (_Badge > 0.5)
                {
                    half4 icon = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Color * i.color;
                    // 48px 표식에서 약 1.5px 테두리. 녹색 고스트 위에서도 원본 체크 형태를 보존한다.
                    float2 d = float2(1.5 / 48.0, 0);
                    half outline = max(max(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + d.xy).a,
                        SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv - d.xy).a),
                        max(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + d.yx).a,
                        SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv - d.yx).a));
                    half alpha = max(icon.a, outline * _OutlineColor.a);
                    return half4(lerp(_OutlineColor.rgb, icon.rgb, icon.a / max(alpha, 0.0001)), alpha);
                }
                if (_ClipEnabled > 0.5) clip(dot(_ClipPlane.xyz, i.positionWS) + _ClipPlane.w);
                half edge = pow(1 - abs(dot(normalize(i.normalWS), GetWorldSpaceNormalizeViewDir(i.positionWS))), 3);
                return half4(_Color.rgb, saturate(_Color.a + edge * _Edge));
            }
            ENDHLSL
        }
    }
}
