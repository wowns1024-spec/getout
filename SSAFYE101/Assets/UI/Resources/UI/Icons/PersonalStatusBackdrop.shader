Shader "GetOut/UI/PersonalStatusBackdrop"
{
    Properties
    {
        [PerRendererData] _MainTex ("World frame", 2D) = "black" {}
        _Effect ("Sleep or vignette", Float) = 1
        _HasWorld ("World frame available", Float) = 0
        _Intensity ("Presentation fade", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Effect, _HasWorld, _Intensity;
            v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
            float3 displayColor(float3 c)
            {
                #ifndef UNITY_COLORSPACE_GAMMA
                return GammaToLinearSpace(c);
                #else
                return c;
                #endif
            }
            fixed4 frag(v2f i):SV_Target
            {
                float2 q=abs(i.uv-.5)*2;
                float edge=smoothstep(.34,1,pow(q.x,2)+pow(q.y,2));
                if (_Effect > 1.5) return fixed4(displayColor(float3(.075,.082,.09)),edge*.48*_Intensity);
                float lids=smoothstep(.25,1,q.y);
                if (_HasWorld < .5) return fixed4(displayColor(float3(.04,.055,.09)),(.28+edge*.35+lids*.18)*_Intensity);
                // 월드 텍스처만 흐리게 처리한다. HUD는 별도 Canvas에서 선명하게 렌더한다.
                float3 blurred=tex2D(_MainTex,i.uv).rgb;
                blurred=lerp(blurred,displayColor(float3(.025,.038,.068)),.33+edge*.3+lids*.18);
                return fixed4(blurred,_Intensity)*i.color;
            }
            ENDCG
        }
    }
}
