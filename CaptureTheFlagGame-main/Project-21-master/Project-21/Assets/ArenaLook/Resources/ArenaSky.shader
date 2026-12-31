Shader "Arena/Sky"
{
    Properties
    {
        [NoScaleOffset] _NoiseTex ("Noise", 2D) = "gray" {}
        _SunDir ("Direction to the sun", Vector) = (0.32, 0.77, -0.56, 0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "ArenaCore.cginc"
            sampler2D _NoiseTex;
            float4 _SunDir;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                return float4(ArenaSky(_NoiseTex, normalize(i.dir), normalize(_SunDir.xyz), _Time.y), 1);
            }
            ENDCG
        }
    }
}
