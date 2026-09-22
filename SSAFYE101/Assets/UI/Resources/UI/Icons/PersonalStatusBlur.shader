Shader "GetOut/UI/PersonalStatusBlur"
{
    Properties { _MainTex ("World frame", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float4 _MainTex_TexelSize;
        fixed4 blur(v2f_img i, float2 axis)
        {
            float2 step=axis*_MainTex_TexelSize.xy;
            float4 c=0; float total=0;
            // 연속된 저해상도 픽셀을 샘플링해 얇은 물체의 반복 잔상을 피한다.
            [unroll] for (int offset=-6;offset<=6;offset++)
            {
                float weight=exp(-float(offset*offset)/18);
                c+=tex2D(_MainTex,i.uv+step*offset)*weight; total+=weight;
            }
            return c/total;
        }
        fixed4 horizontal(v2f_img i):SV_Target { return blur(i,float2(1,0)); }
        fixed4 vertical(v2f_img i):SV_Target { return blur(i,float2(0,1)); }
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment horizontal
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment vertical
            ENDCG
        }
    }
}
