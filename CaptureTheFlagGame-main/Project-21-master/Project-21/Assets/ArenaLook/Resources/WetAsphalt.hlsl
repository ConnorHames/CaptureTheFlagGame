#ifndef WET_ASPHALT_INCLUDED
#define WET_ASPHALT_INCLUDED

// Weathered wet asphalt for URP Shader Graph (Custom Function nodes, Type = File, Precision = Single).
//   Node 1: WetAsphaltPOM      parallax occlusion mapping
//   Node 2: WetAsphaltSurface  micro-detail, macro variation, wetness, puddles
// Fragment stage only (uses derivatives).

// Shader Graph supplies these types. Other shaders (Built-in pipeline) define WA_TEX,
// WA_SAMPLER, WA_GRAD and WA_TAP before including this file.
#ifndef WA_TEX
#define WA_TEX UnityTexture2D
#define WA_SAMPLER UnitySamplerState
#define WA_GRAD(t, s, uv, dx, dy) SAMPLE_TEXTURE2D_GRAD(t.tex, s.samplerstate, uv, dx, dy)
#define WA_TAP(t, s, uv) SAMPLE_TEXTURE2D(t.tex, s.samplerstate, uv)
#endif

// ------------------------------------------------------------------ noise

// Sine-free hashes: stable across GPUs, no banding at large coordinates
float WA_Hash12(float2 p)
{
    float3 p3 = frac(p.xyx * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float2 WA_Hash22(float2 p)
{
    float3 p3 = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.xx + p3.yz) * p3.zy);
}

// Value noise with analytic derivatives. x = value 0..1, yz = d/dx, d/dy
float3 WA_NoiseD(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    float2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
    float2 du = 30.0 * f * f * (f * (f - 2.0) + 1.0);
    float a = WA_Hash12(i);
    float b = WA_Hash12(i + float2(1.0, 0.0));
    float c = WA_Hash12(i + float2(0.0, 1.0));
    float d = WA_Hash12(i + float2(1.0, 1.0));
    float k = a - b - c + d;
    return float3(a + (b - a) * u.x + (c - a) * u.y + k * u.x * u.y,
                  du * (float2(b - a, c - a) + k * u.yx));
}

// Rotated fBm carrying derivatives. An octave fades out before it gets smaller than
// a pixel (footprint = pixel size in noise units), so it never shimmers.
// x = value 0..1, yz = gradient
float3 WA_FbmD(float2 p, float footprint, int octaves)
{
    float value = 0.0;
    float2 grad = float2(0.0, 0.0);
    float amp = 0.5;
    float total = 0.0;
    float freq = 1.0;
    float2 cs = float2(1.0, 0.0);              // accumulated rotation (cos, sin)
    for (int o = 0; o < octaves; o++)
    {
        float2 q = float2(cs.x * p.x - cs.y * p.y, cs.y * p.x + cs.x * p.y) * freq;
        float keep = 1.0 - smoothstep(0.25, 0.75, footprint * freq);
        float3 n = WA_NoiseD(q + float(o) * 17.17);
        value += amp * lerp(0.5, n.x, keep);
        // Rotate the gradient back into the space of p
        grad += amp * freq * keep * float2(cs.x * n.y + cs.y * n.z, -cs.y * n.y + cs.x * n.z);
        total += amp;
        amp *= 0.5;
        freq *= 2.03;
        cs = float2(cs.x * 0.8 - cs.y * 0.6, cs.x * 0.6 + cs.y * 0.8);
    }
    return float3(value, grad) / total;
}

// Aggregate stones. x = distance to nearest stone centre, y = per-stone random,
// zw = vector from the stone centre to this point
float4 WA_Stones(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    float best = 8.0;
    float id = 0.0;
    float2 toPoint = float2(0.0, 0.0);
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            float2 cell = float2(float(x), float(y));
            float2 h = WA_Hash22(i + cell);
            float2 d = f - cell - (0.15 + 0.7 * h);
            float dd = dot(d, d);
            if (dd < best) { best = dd; id = h.x; toPoint = d; }
        }
    }
    return float4(sqrt(best), id, toPoint);
}

// ------------------------------------------------------------------ node 1: POM

// Amplitude is the depth in UV units: depth in metres / metres covered by one tile.
void WetAsphaltPOM_float(
    WA_TEX HeightMap, WA_SAMPLER Sampler, float2 UV, float3 ViewDirTS,
    float Amplitude, float MinSteps, float MaxSteps, float CameraDistance, float FadeDistance,
    out float2 ParallaxUV, out float Height)
{
    // Derivatives of the unshifted UV, or mip selection breaks inside the loop
    float2 dx = ddx(UV);
    float2 dy = ddy(UV);
    float fade = 1.0 - smoothstep(FadeDistance * 0.6, FadeDistance, CameraDistance);
    ParallaxUV = UV;

    if (fade > 0.0 && Amplitude > 0.0)
    {
        float3 v = normalize(ViewDirTS);
        float nv = max(v.z, 0.15);             // limits smearing at grazing angles
        int steps = int(clamp(lerp(MaxSteps, MinSteps, nv), 4.0, 64.0));
        float layer = 1.0 / float(steps);
        float2 stepUV = -v.xy / nv * Amplitude * fade * layer;

        float2 uv = UV;
        float rayDepth = 0.0;
        float depth = 1.0 - WA_GRAD(HeightMap, Sampler, uv, dx, dy).r;
        float prevDepth = depth;
        for (int s = 0; s < steps; s++)
        {
            if (rayDepth >= depth) break;
            prevDepth = depth;
            uv += stepUV;
            rayDepth += layer;
            depth = 1.0 - WA_GRAD(HeightMap, Sampler, uv, dx, dy).r;
        }
        // Where the ray crossed the surface between the last two layers
        float after = rayDepth - depth;
        float before = prevDepth - (rayDepth - layer);
        float back = rayDepth > 0.0 ? saturate(after / max(after + before, 0.0001)) : 0.0;
        ParallaxUV = uv - stepUV * back;
    }
    Height = WA_GRAD(HeightMap, Sampler, ParallaxUV, dx, dy).r;
}

// ------------------------------------------------------------------ node 2: surface

void WetAsphaltSurface_float(
    float3 Albedo, float3 NormalTS, float4 Mask, float Height,
    float2 UV, float3 PositionWS, float3 NormalWS,
    float StoneDensity, float GrainDensity, float GrainStrength,
    float MacroSize, float MacroStrength,
    float Wetness, float PuddleLevel, float PuddleSoftness,
    out float3 OutAlbedo, out float3 OutNormalTS,
    out float OutMetallic, out float OutSmoothness, out float OutAO)
{
    // --- Macro variation in world space: hides the texture's repeat
    float2 macroP = PositionWS.xz / max(MacroSize, 0.01);
    float macro = WA_FbmD(macroP, 0.0, 3).x;
    float macroSigned = (macro - 0.5) * 2.0 * MacroStrength;

    // --- Micro grain in UV space, so its gradient is already in tangent space
    float2 grainP = UV * GrainDensity;
    float2 grainFw = fwidth(grainP);
    float3 grain = WA_FbmD(grainP, max(grainFw.x, grainFw.y), 3);

    float2 stoneP = UV * StoneDensity;
    float2 stoneFw = fwidth(stoneP);
    float stoneKeep = 1.0 - smoothstep(0.2, 0.7, max(stoneFw.x, stoneFw.y));
    float4 stone = float4(0.4, 0.5, 0.0, 0.0);
    if (stoneKeep > 0.0) stone = WA_Stones(stoneP);
    float binder = smoothstep(0.35, 0.65, stone.x) * stoneKeep;   // tar between stones
    float tone = (stone.y - 0.5) * stoneKeep;

    // --- Water: fills from the lowest point of the height map upwards
    float upward = smoothstep(0.70, 0.95, NormalWS.y);
    float level = PuddleLevel + (macro - 0.5) * 1.2;
    float puddle = smoothstep(0.0, max(PuddleSoftness, 0.001), level - Height) * upward * step(0.0001, PuddleLevel);
    float damp = saturate(max(Wetness, puddle));

    // --- Colour. Wet pores trap light, so rough porous asphalt darkens most
    float drySmooth = Mask.a;
    float3 c = Albedo * (1.0 + macroSigned * 0.45);
    c *= 1.0 + tone * 0.50 - binder * 0.28 + (grain.x - 0.5) * 0.25;
    float porosity = saturate((1.0 - drySmooth) * 1.25 - 0.25) * (1.0 - Mask.r);
    c *= lerp(1.0, 0.38, damp * porosity);

    // --- Normal: add slopes (partial derivative blend), then flatten under water
    float2 baseSlope = NormalTS.xy / max(NormalTS.z, 0.05);
    float2 microSlope = -grain.yz * GrainStrength
                      + stone.zw * stoneKeep * GrainStrength * 0.8;
    float film = lerp(1.0, 0.45, damp);            // a thin film softens the grain
    float2 slope = (baseSlope + microSlope * film) * (1.0 - puddle);

    // --- Smoothness. Grain lost to distance comes back as roughness
    float lost = 1.0 - stoneKeep;
    float dry = saturate(drySmooth + macroSigned * 0.10 + tone * 0.12 - lost * GrainStrength * 0.10);
    float wet = lerp(dry, max(dry, 0.78 - lost * 0.08), damp);

    OutAlbedo = max(c, 0.0);
    OutNormalTS = normalize(float3(slope, 1.0));
    OutMetallic = Mask.r * (1.0 - puddle);
    OutSmoothness = lerp(wet, 0.96, puddle);
    OutAO = lerp(Mask.g * (1.0 - binder * 0.15), 1.0, puddle);
}

// ------------------------------------------------------------------ optional node: triplanar

// For cliffs or meshes without good UVs. Three taps; use instead of the UV samples,
// not together with POM. Blend = 4 to 8.
void WetAsphaltTriplanar_float(
    WA_TEX Tex, WA_SAMPLER Sampler, float3 PositionWS, float3 NormalWS,
    float MetresPerTile, float Blend, out float4 Color)
{
    float3 p = PositionWS / max(MetresPerTile, 0.001);
    float3 w = pow(abs(NormalWS), float3(Blend, Blend, Blend));
    w /= max(w.x + w.y + w.z, 0.0001);
    Color = WA_TAP(Tex, Sampler, p.zy) * w.x
          + WA_TAP(Tex, Sampler, p.xz) * w.y
          + WA_TAP(Tex, Sampler, p.xy) * w.z;
}

#endif
