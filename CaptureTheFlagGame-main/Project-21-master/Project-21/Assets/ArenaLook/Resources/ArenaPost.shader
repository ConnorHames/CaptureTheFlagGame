Shader "Hidden/Arena/Post"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _BloomTex;
    float4 _MainTex_TexelSize, _MainTex_ST;
    float _Hurt;

    float4 Box(float2 uv, float d)
    {
        float4 o = _MainTex_TexelSize.xyxy * float4(-d, -d, d, d);
        return 0.25 * (tex2D(_MainTex, uv + o.xy) + tex2D(_MainTex, uv + o.zy) + tex2D(_MainTex, uv + o.xw) + tex2D(_MainTex, uv + o.zw));
    }
    float4 fragBright(v2f_img i) : SV_Target
    {
        float3 c = min(Box(i.uv, 1).rgb, 6);
        float b = max(c.r, max(c.g, c.b));
        return float4(c * saturate((b - 0.98) / max(b, 0.001) * 1.6), 1);
    }
    float4 fragDown(v2f_img i) : SV_Target { return Box(i.uv, 1); }
    float4 fragUp(v2f_img i) : SV_Target { return Box(i.uv, 0.5); }
    float4 fragFinal(v2f_img i) : SV_Target
    {
        float2 uv = i.uv;
        float3 c = tex2D(_MainTex, uv).rgb;
        float2 buv = uv;
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0) buv.y = 1 - buv.y;
        #endif
        c += tex2D(_BloomTex, buv).rgb * 0.35;
        float l = dot(c, float3(0.3, 0.59, 0.11));
        c = lerp(l.xxx, c, 1.10);
        c = c / (1 + max(c - 0.8, 0) * 0.55);
        c = saturate(c);
        c = lerp(c, c * c * (3 - 2 * c), 0.22);
        float2 v = uv - 0.5;
        float r = dot(v, v);
        c *= 1 - r * 0.42;
        c = lerp(c, float3(0.70, 0.04, 0.02), saturate(r * 2.4 - 0.12) * _Hurt);
        return float4(c, 1);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragBright
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragDown
            ENDCG }
        Pass { Blend One One CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragUp
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragFinal
            ENDCG }
    }
}
