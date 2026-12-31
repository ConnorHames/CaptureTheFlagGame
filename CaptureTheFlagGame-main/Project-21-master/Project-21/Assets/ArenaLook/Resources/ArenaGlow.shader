Shader "Arena/Glow"
{
    // Additive light shapes: 0 line, 1 dot, 2 ring, 3 beam
    Properties
    {
        [HDR] _Color ("Colour", Color) = (1,1,1,1)
        _Shape ("Shape", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Color;
            float _Shape;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float2 c = i.uv * 2 - 1;
                float r = length(c);
                float a;
                if (_Shape < 0.5) { a = saturate(1 - abs(c.y)); a = a * a; }
                else if (_Shape < 1.5) { a = saturate(1 - r); a = a * a; }
                else if (_Shape < 2.5) { a = saturate(1 - abs(r - 0.82) / 0.07) + 0.35 * saturate(1 - r) + 0.25 * saturate(1 - abs(r - 0.62) / 0.03); }
                else { a = saturate(1 - i.uv.y); a = a * a * saturate(1 - abs(c.x)); }
                return half4(i.color.rgb * (i.color.a * a), 1);
            }
            ENDCG
        }
    }
}
