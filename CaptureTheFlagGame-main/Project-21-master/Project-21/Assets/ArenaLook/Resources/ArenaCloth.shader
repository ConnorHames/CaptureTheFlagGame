Shader "Arena/Cloth"
{
    Properties
    {
        _Color ("Colour", Color) = (1,0,0,1)
        _Wave ("Wave size", Float) = 0.16
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert addshadow
        #pragma target 3.0
        fixed4 _Color;
        float _Wave;
        struct Input { float2 clothUV; float fold; };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float2 uv = v.texcoord.xy;
            float t = _Time.y * 5.0 + unity_ObjectToWorld._m23 * 0.7;
            float phase = uv.x * 7.5 - t + uv.y * 1.2;
            float amp = _Wave * smoothstep(0.0, 0.6, uv.x);
            v.vertex.x += sin(phase) * amp + sin(phase * 1.9 + 1.0) * amp * 0.3;
            v.vertex.y -= uv.x * uv.x * 0.06 + sin(t * 0.5 + uv.x * 3.0) * 0.03 * uv.x;
            o.fold = cos(phase);
            o.clothUV = uv;
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            float2 uv = IN.clothUV;
            float3 c = _Color.rgb;
            // Pale chevron plus a darker hem
            float chevron = uv.x - 0.30 - abs(uv.y - 0.5) * -0.55;
            float mark = step(0.0, chevron) * step(chevron, 0.13);
            c = lerp(c, float3(0.96, 0.94, 0.88), mark);
            float hem = min(min(uv.x * 1.5, (1 - uv.x) * 1.5), min(uv.y, 1 - uv.y));
            c *= hem < 0.05 ? 0.68 : 1.0;
            c *= 0.84 + 0.24 * IN.fold;
            o.Albedo = c;
            o.Emission = c * 0.18;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
