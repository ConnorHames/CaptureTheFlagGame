Shader "Arena/Wet Asphalt"
{
    // Weathered wet asphalt for the Built-in pipeline. For flat ground: it maps textures from
    // above in world space. Relief is parallax occlusion mapping; puddles mirror the arena.
    Properties
    {
        [NoScaleOffset] _BaseMap ("Albedo", 2D) = "gray" {}
        [NoScaleOffset][Normal] _NormalMap ("Normal", 2D) = "bump" {}
        [NoScaleOffset] _HeightMap ("Height", 2D) = "white" {}
        [NoScaleOffset] _MaskMap ("Mask (metal, AO, detail, smoothness)", 2D) = "white" {}
        [NoScaleOffset] _NoiseTex ("Noise", 2D) = "gray" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _TileMetres ("Metres per tile", Float) = 2.5
        [Header(Relief)]
        _POMAmplitude ("Depth, as a share of one tile", Range(0, 0.03)) = 0.0036
        _NormalStrength ("Normal strength", Range(0, 2)) = 1
        _MinSteps ("Fewest steps", Range(4, 32)) = 8
        _MaxSteps ("Most steps", Range(8, 64)) = 28
        _FadeDistance ("Relief ends at (metres)", Float) = 14
        [Header(Detail)]
        _StoneDensity ("Fine stones per tile", Float) = 420
        _GrainDensity ("Grain per tile", Float) = 1300
        _GrainStrength ("Grain strength", Range(0, 1)) = 0.22
        _MacroSize ("Variation size (metres)", Float) = 9
        _MacroStrength ("Variation strength", Range(0, 1)) = 0.5
        [Header(Water)]
        _Wetness ("Wetness", Range(0, 1)) = 0.55
        _PuddleLevel ("Puddle level", Range(0, 1)) = 0.46
        _PuddleSoftness ("Puddle edge softness", Range(0.01, 0.5)) = 0.10
        [Header(Arena paint)]
        [Toggle] _Lines ("Court lines and team zones", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }

        CGPROGRAM
        #pragma surface surf Wet fullforwardshadows nolightmap nodynlightmap nodirlightmap nometa exclude_path:deferred exclude_path:prepass
        #pragma target 3.5
        #include "ArenaCore.cginc"

        #define WA_TEX sampler2D
        #define WA_SAMPLER float
        #define WA_GRAD(t, s, uv, dx, dy) tex2Dgrad(t, uv, dx, dy)
        #define WA_TAP(t, s, uv) tex2D(t, uv)
        #include "WetAsphalt.hlsl"

        sampler2D _BaseMap, _NormalMap, _HeightMap, _MaskMap, _NoiseTex;
        sampler2D _ArenaReflection;
        float _ArenaReflectionOn;
        fixed4 _Color;
        float _TileMetres, _POMAmplitude, _NormalStrength, _MinSteps, _MaxSteps, _FadeDistance;
        float _StoneDensity, _GrainDensity, _GrainStrength, _MacroSize, _MacroStrength;
        float _Wetness, _PuddleLevel, _PuddleSoftness, _Lines;

        struct Input { float3 worldPos; float3 worldNormal; };

        struct WetOut
        {
            half3 Albedo;
            half3 Normal;
            half3 Bent;
            half3 Emission;
            half3 F0;
            half Rough;
            half Specular;
            half Gloss;
            half Alpha;
        };

        // GGX highlight with a Schlick fresnel
        half4 LightingWet(WetOut s, half3 lightDir, half3 viewDir, half atten)
        {
            float3 h = normalize(lightDir + viewDir);
            float nl = saturate(dot(s.Bent, lightDir));
            float nh = saturate(dot(s.Bent, h));
            float lh = saturate(dot(lightDir, h));
            float a = max(s.Rough * s.Rough, 0.004);
            float a2 = a * a;
            float d = nh * nh * (a2 - 1) + 1;
            float spec = a2 / (4 * d * d * max(0.1, lh * lh) * (a + 0.5));
            float3 f = s.F0 + (1 - s.F0) * pow(1 - lh, 5);
            half4 c;
            c.rgb = (s.Albedo + min(spec, 12) * f) * _LightColor0.rgb * (nl * atten);
            c.a = 1;
            return c;
        }

        void surf(Input IN, inout WetOut o)
        {
            float3 wp = IN.worldPos;
            float3 toCam = _WorldSpaceCameraPos - wp;
            float dist = length(toCam);
            float3 view = toCam / dist;

            // Seen from above: tangent = world X, bitangent = world Z, normal = up
            float2 uv = wp.xz / _TileMetres;
            float2 dx = ddx(uv), dy = ddy(uv);
            float2 puv;
            float height;
            WetAsphaltPOM_float(_HeightMap, 0, uv, view.xzy, _POMAmplitude, _MinSteps, _MaxSteps, dist, _FadeDistance, puv, height);

            float3 albedo = tex2Dgrad(_BaseMap, puv, dx, dy).rgb * _Color.rgb;
            float4 mask = tex2Dgrad(_MaskMap, puv, dx, dy);
            float3 n = UnpackNormal(tex2Dgrad(_NormalMap, puv, dx, dy));
            n = normalize(float3(n.xy * _NormalStrength, max(n.z, 0.05)));

            // Painted markings, worn off the high stones
            if (_Lines > 0)
            {
                float2 g = wp.xz;
                float3 team = ArenaTeam(g.x);
                float zone = smoothstep(49.9, 50.1, abs(g.x));
                float l = ArenaLine(g.x, 0.14);
                l = max(l, ArenaLine(length(g) - 34, 0.14));
                l = max(l, ArenaLine(abs(g.x) - 50, 0.18));
                float flag = min(length(g - float2(78.1, 0)), length(g - float2(-82.5, 0)));
                l = max(l, max(ArenaLine(flag - 6.5, 0.16), ArenaLine(flag - 7.1, 0.07)));
                float worn = tex2D(_NoiseTex, g / 7.0).r;
                float keep = smoothstep(0.30, 0.52, worn * 0.7 + (1 - height) * 0.35);
                albedo = lerp(albedo, albedo * (0.45 + 1.15 * team), zone * 0.70);
                float paint = l * keep;
                albedo = lerp(albedo, team * (0.60 + 0.35 * mask.g), paint * 0.92);
                mask.a = lerp(mask.a, 0.45, paint);
            }

            float metallic, smooth, ao;
            float3 c, nts;
            WetAsphaltSurface_float(albedo, n, mask, height, puv, wp, IN.worldNormal,
                _StoneDensity, _GrainDensity, _GrainStrength, _MacroSize, _MacroStrength,
                _Wetness, _PuddleLevel, _PuddleSoftness, c, nts, metallic, smooth, ao);
            float3 N = normalize(float3(nts.x, nts.z, nts.y));
            float rough = 1 - smooth;

            // Reflection: the real scene from the mirror camera, blurred by roughness.
            // Without one (Scene view) fall back to the sky.
            float3 r = reflect(-view, N);
            r.y = abs(r.y);
            float3 refl = ArenaSky(_NoiseTex, r, normalize(_WorldSpaceLightPos0.xyz), _Time.y);
            refl = lerp(refl, float3(0.62, 0.72, 0.82), saturate(rough * 1.6));
            if (_ArenaReflectionOn > 0.5)
            {
                float4 sp = ComputeScreenPos(mul(UNITY_MATRIX_VP, float4(wp, 1)));
                float2 suv = sp.xy / sp.w + N.xz * float2(0.10, 0.16);
                refl = tex2Dlod(_ArenaReflection, float4(suv, 0, min(rough * 9, 6))).rgb;
            }
            float3 f0 = lerp(0.04, c, metallic);
            float nv = saturate(dot(N, view));
            float3 fres = f0 + (max(smooth, f0) - f0) * pow(1 - nv, 5);

            o.Albedo = c * (1 - metallic) * ao;
            o.Bent = N;
            o.Rough = rough;
            o.F0 = f0;
            // Gamma-space project: lift the reflection so puddles read as they would in linear
            o.Emission = refl * saturate(sqrt(fres) * 0.95 - 0.10) * ao * (0.25 + 0.75 * smooth);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
