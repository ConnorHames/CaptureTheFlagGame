Shader "Arena/Surface"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Colour", Color) = (1,1,1,1)
        _Bright ("Brightness", Range(0.2, 3)) = 1
        _Tile ("Texture size in metres", Float) = 4
        _Bump ("Bump", Range(0, 0.2)) = 0.05
        _Gloss ("Shine", Range(0, 1)) = 0.12
        [HDR] _Emission ("Glow", Color) = (0,0,0,1)
        [Header(Box frame)]
        _Edge ("Frame width in metres (0 is off)", Float) = 0
        _EdgeTint ("Frame colour", Color) = (1,1,1,1)
        [Toggle] _Brace ("Crate brace", Float) = 0
        [Header(Arena paint)]
        [Toggle] _Stripe ("Team coloured wall tops", Float) = 0
        [Toggle] _Lines ("Court lines on the main floor", Float) = 0
        [Header(Grass)]
        _CoverTex ("Grass texture", 2D) = "white" {}
        _Cover ("Grass amount", Range(0, 0.9)) = 0
        _CoverTile ("Grass size in metres", Float) = 5
        [NoScaleOffset] _NoiseTex ("Noise", 2D) = "gray" {}
    }
    SubShader
    {
        // The frame maths needs each object's own scale, so objects must not be merged
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Arena fullforwardshadows vertex:vert nolightmap nodynlightmap nodirlightmap nometa exclude_path:deferred exclude_path:prepass
        #pragma target 3.0
        #include "ArenaCore.cginc"

        sampler2D _MainTex, _CoverTex, _NoiseTex;
        fixed4 _Color, _EdgeTint;
        half4 _Emission;
        float _Bright, _Tile, _Bump, _Gloss, _Edge, _Brace, _Stripe, _Lines, _Cover, _CoverTile;

        struct Input
        {
            float3 objPos;
            float3 objNrm;
            float3 worldPos;
        };

        struct ArenaOut
        {
            half3 Albedo;
            half3 Normal;
            half3 Bent;
            half3 Emission;
            half Gloss;
            half Specular;
            half Alpha;
        };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.objPos = v.vertex.xyz;
            o.objNrm = v.normal;
        }

        half4 LightingArena(ArenaOut s, half3 lightDir, half3 viewDir, half atten)
        {
            half ndl = saturate(dot(s.Bent, lightDir));
            half3 h = normalize(lightDir + viewDir);
            half spec = pow(saturate(dot(s.Bent, h)), exp2(s.Gloss * 8 + 2)) * s.Gloss * 0.6;
            half4 c;
            c.rgb = (s.Albedo + spec) * _LightColor0.rgb * (ndl * atten);
            c.a = 1;
            return c;
        }

        void surf(Input IN, inout ArenaOut o)
        {
            ArenaIn i;
            i.size = float3(length(unity_ObjectToWorld._m00_m10_m20),
                            length(unity_ObjectToWorld._m01_m11_m21),
                            length(unity_ObjectToWorld._m02_m12_m22));
            i.p = IN.objPos * i.size;
            i.n = normalize(IN.objNrm / i.size);
            i.wp = IN.worldPos;
            i.wn = UnityObjectToWorldNormal(IN.objNrm);

            ArenaMat m;
            m.tint = _Color.rgb * _Bright;
            m.tile = _Tile;
            m.edge = _Edge;
            m.edgeTint = _EdgeTint.rgb;
            m.brace = _Brace;
            m.stripe = _Stripe;
            m.lines = _Lines;
            m.cover = _Cover;
            m.coverTile = _CoverTile;
            float4 c = ArenaSurface(_MainTex, _CoverTex, _NoiseTex, i, m);

            // Bump from the texture's own light and dark, fading out with distance
            float3 toCam = _WorldSpaceCameraPos - i.wp;
            float dist = length(toCam);
            float3 dx = ddx(i.wp), dy = ddy(i.wp);
            float3 r1 = cross(dy, i.wn), r2 = cross(i.wn, dx);
            float det = dot(dx, r1);
            float3 g = (det < 0 ? -1 : 1) * (ddx(c.a) * r1 + ddy(c.a) * r2);
            float k = _Bump * (1 - smoothstep(10, 45, dist));
            float3 bent = abs(det) * i.wn - k * g;
            bent = normalize(bent + i.wn * 1e-9);

            o.Albedo = c.rgb;
            o.Bent = bent;
            o.Gloss = _Gloss;
            o.Alpha = 1;
            float rim = pow(1 - saturate(dot(bent, toCam / dist)), 4);
            o.Emission = _Emission.rgb + rim * _Gloss * float3(0.25, 0.31, 0.375);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
