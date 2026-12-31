// Shared look code for the arena shaders. Plain maths only, no Unity-specific calls.
#ifndef ARENA_CORE
#define ARENA_CORE

#ifndef ARENA_LOD
#define ARENA_LOD(t, uv) tex2Dlod(t, float4(uv, 0.0, 0.0))
#endif

float2 ArenaMirror(float2 uv) { return abs(frac(uv * 0.5) * 2.0 - 1.0); }

float3 ArenaTri(sampler2D tex, float3 p, float3 w, float tile)
{
    float3 c = float3(0.0, 0.0, 0.0);
    c += tex2D(tex, ArenaMirror(p.zy / tile)).rgb * w.x;
    c += tex2D(tex, ArenaMirror(p.xz / tile)).rgb * w.y;
    c += tex2D(tex, ArenaMirror(p.xy / tile)).rgb * w.z;
    return c;
}

float3 ArenaTeam(float x)
{
    float3 red = float3(0.90, 0.20, 0.16);
    float3 blue = float3(0.13, 0.42, 0.93);
    float3 mid = float3(0.93, 0.88, 0.76);
    return lerp(lerp(blue, mid, smoothstep(-48.0, -44.0, x)), red, smoothstep(44.0, 48.0, x));
}

float ArenaLine(float d, float halfWidth)
{
    float aa = fwidth(d) + 0.0001;
    return 1.0 - smoothstep(halfWidth - aa, halfWidth + aa, abs(d));
}

struct ArenaIn
{
    float3 p;        // object space position in metres
    float3 n;        // object space normal
    float3 size;     // object size in metres
    float3 wp;       // world position
    float3 wn;       // world normal
};
struct ArenaMat
{
    float3 tint;
    float tile;
    float edge;       // frame width in metres, 0 = off
    float3 edgeTint;
    float brace;      // crate style diagonal
    float stripe;     // team coloured cap on tall walls
    float lines;      // painted court markings on the big floor
    float cover;      // how much of the top uses the cover texture
    float coverTile;
};

// rgb = colour, a = height used for bump
float4 ArenaSurface(sampler2D mainTex, sampler2D coverTex, sampler2D noiseTex, ArenaIn i, ArenaMat m)
{
    float3 w = pow(abs(i.n), float3(8.0, 8.0, 8.0));
    w /= (w.x + w.y + w.z);

    float3 col = ArenaTri(mainTex, i.p, w, m.tile);
    float h = dot(col, float3(0.33, 0.34, 0.33));
    col *= m.tint;

    // Large soft variation so long walls and floors don't look flat
    float blotch = ArenaTri(noiseTex, i.wp, w, 23.0).r;
    col *= 0.87 + 0.26 * blotch;

    // Boxes: raised frame, groove and a worn, lighter edge
    if (m.edge > 0.0)
    {
        float3 d3 = i.size * 0.5 - abs(i.p) + w * 1000.0;
        float d = min(d3.x, min(d3.y, d3.z));
        float3 s3 = i.size + w * 1000.0;
        float t = min(m.edge, 0.22 * min(s3.x, min(s3.y, s3.z)));
        float aa = fwidth(d) + 0.0005;
        float frame = 1.0 - smoothstep(t - aa, t + aa, d);

        if (m.brace > 0.0)
        {
            // Two in-plane coordinates of this face, -1..1
            float3 q = i.p / (i.size * 0.5);
            float2 f = q.zy * w.x + q.xz * w.y + q.xy * w.z;
            float boxy = step(max(i.size.x, max(i.size.y, i.size.z)), 5.0) * step(1.2, min(i.size.x, i.size.z));
            float b = abs(f.x - f.y) * min(i.size.x, i.size.z) * 0.35;
            float ba = fwidth(b) + 0.0005;
            float brace = (1.0 - smoothstep(t * 0.55 - ba, t * 0.55 + ba, b)) * boxy;
            float shade = (1.0 - smoothstep(0.0, 0.10, b - t * 0.55)) * (1.0 - brace) * (1.0 - frame) * boxy;
            col *= 1.0 - 0.45 * shade;
            frame = max(frame, brace);
        }

        col = lerp(col, (col * 0.45 + h * 0.55) * m.edgeTint, frame);
        h = lerp(h * 0.7, h * 0.5 + 0.5, frame);
        float groove = smoothstep(t, t + min(0.01, t * 0.1), d) * (1.0 - smoothstep(t + 0.01, t + 0.01 + min(0.10, t * 0.8), d));
        col *= 1.0 - 0.45 * groove;
        float worn = (1.0 - smoothstep(0.0, min(0.035, t * 0.5) + aa, d)) * (0.35 + 0.65 * blotch);
        col += worn * 0.22;
    }

    // Tall walls get a painted cap in the colour of the half they stand in
    if (m.stripe > 0.0 && i.size.y > 5.0 && i.size.y < 9.0)
    {
        float top = i.size.y * 0.5 - i.p.y;
        float aa2 = fwidth(top) + 0.001;
        float side = 1.0 - w.y;
        float cap = (1.0 - smoothstep(0.42 - aa2, 0.42 + aa2, top)) * side + w.y * step(top, 0.1);
        float thin = ArenaLine(top - 0.62, 0.05) * side;
        float mark = saturate(cap + thin) * (0.72 + 0.28 * smoothstep(0.25, 0.5, blotch));
        col = lerp(col, ArenaTeam(i.wp.x) * (0.75 + 0.5 * h), mark * m.stripe);
    }

    // Painted court on the main floor
    if (m.lines > 0.0 && i.size.x > 100.0)
    {
        float2 g = i.wp.xz;
        float3 team = ArenaTeam(i.wp.x);
        float zone = smoothstep(49.9, 50.1, abs(g.x));
        col = lerp(col, col * (0.50 + 0.85 * team), zone * 0.62);
        float l = ArenaLine(g.x, 0.14);
        l = max(l, ArenaLine(length(g) - 34.0, 0.14));
        l = max(l, ArenaLine(abs(g.x) - 50.0, 0.18));
        float2 toRed = g - float2(78.1, 0.0);
        float2 toBlue = g - float2(-82.5, 0.0);
        float flag = min(length(toRed), length(toBlue));
        l = max(l, max(ArenaLine(flag - 6.5, 0.16), ArenaLine(flag - 7.1, 0.07)));
        float wear = smoothstep(0.25, 0.55, blotch * 0.6 + h * 0.6);
        col = lerp(col, team * 0.95, l * wear * 0.85);
    }

    // Grass or moss settling on anything that faces up
    if (m.cover > 0.0)
    {
        float up = i.wn.y + (blotch - 0.5) * 0.45;
        float k = smoothstep(1.0 - m.cover, 1.12 - m.cover, up);
        float3 top3 = tex2D(coverTex, i.wp.xz / m.coverTile).rgb;
        top3 *= float3(0.92, 0.86, 0.95) * (0.66 + 0.52 * tex2D(noiseTex, i.wp.xz / 31.0).g);
        // Darker lip where the grass hangs over the edge
        col *= 1.0 - 0.35 * smoothstep(0.55 - m.cover * 0.5, 1.0 - m.cover, up) * (1.0 - k);
        col = lerp(col, top3, k);
        h = lerp(h, dot(top3, float3(0.33, 0.34, 0.33)), k);
    }

    // Soft contact shade towards the foot of upright faces
    float foot = i.p.y + i.size.y * 0.5;
    float shadeAmt = (1.0 - smoothstep(0.0, min(1.6, i.size.y * 0.6), foot)) * (1.0 - abs(i.wn.y));
    col *= 1.0 - 0.38 * shadeAmt;

    return float4(col, h);
}

float3 ArenaSky(sampler2D noiseTex, float3 dir, float3 sun, float t)
{
    float y = dir.y;
    float3 zenith = float3(0.16, 0.40, 0.72);
    float3 middle = float3(0.45, 0.70, 0.90);
    float3 horizon = float3(0.93, 0.89, 0.80);
    float3 c = lerp(horizon, middle, smoothstep(0.0, 0.22, y));
    c = lerp(c, zenith, smoothstep(0.15, 0.85, y));

    float s = saturate(dot(dir, sun));
    c += float3(1.0, 0.80, 0.50) * (pow(s, 6.0) * 0.16 + pow(s, 60.0) * 0.30);
    c += float3(1.0, 0.95, 0.80) * smoothstep(0.9992, 0.9996, s) * 1.6;

    if (y > 0.01)
    {
        float2 uv = dir.xz / (y + 0.12);
        float2 drift = float2(t * 0.0030, t * 0.0012);
        float n = tex2D(noiseTex, uv * 0.045 + drift).r * 0.60
                + tex2D(noiseTex, uv * 0.130 + drift * 1.7).g * 0.28
                + tex2D(noiseTex, uv * 0.420 + drift * 2.6).b * 0.12;
        float cover = smoothstep(0.50, 0.70, n) * smoothstep(0.02, 0.16, y);
        float thick = smoothstep(0.52, 0.86, n);
        float3 cloud = lerp(float3(1.0, 0.98, 0.94), float3(0.70, 0.76, 0.84), thick);
        cloud += float3(0.35, 0.24, 0.10) * pow(s, 5.0);
        c = lerp(c, cloud, cover * 0.90);
    }

    // Two ranges of distant hills
    float a = atan2(dir.z, dir.x) / 6.2831853;
    float far1 = 0.050 + 0.085 * ARENA_LOD(noiseTex, float2(a * 3.0, 0.13)).r + 0.012 * ARENA_LOD(noiseTex, float2(a * 17.0, 0.61)).g;
    float near1 = 0.012 + 0.075 * ARENA_LOD(noiseTex, float2(a * 5.0 + 0.4, 0.77)).r + 0.012 * ARENA_LOD(noiseTex, float2(a * 31.0, 0.29)).g;
    float e = 0.0016;
    c = lerp(c, float3(0.60, 0.73, 0.82), 1.0 - smoothstep(far1 - e, far1 + e, y));
    c = lerp(c, float3(0.42, 0.58, 0.60), 1.0 - smoothstep(near1 - e, near1 + e, y));
    // Mist sitting in the valley, so looking down from a height stays airy
    c = lerp(c, float3(0.72, 0.84, 0.92), 0.92 * (1.0 - smoothstep(-0.02, 0.075, y)));
    return c;
}

float3 ArenaWaterNormal(sampler2D noiseTex, float2 g, float t)
{
    float e = 0.12;
    float2 a = g / 17.0 + float2(t * 0.020, t * 0.012);
    float2 b = g / 6.3 + float2(-t * 0.030, t * 0.022);
    float h0 = tex2D(noiseTex, a).r + 0.45 * tex2D(noiseTex, b).g;
    float hx = tex2D(noiseTex, a + float2(e / 17.0, 0.0)).r + 0.45 * tex2D(noiseTex, b + float2(e / 6.3, 0.0)).g;
    float hz = tex2D(noiseTex, a + float2(0.0, e / 17.0)).r + 0.45 * tex2D(noiseTex, b + float2(0.0, e / 6.3)).g;
    return normalize(float3((h0 - hx) * 2.6, 1.0, (h0 - hz) * 2.6));
}

// depth = metres of water behind the surface along the view ray
float3 ArenaWater(sampler2D noiseTex, float3 wp, float3 view, float3 sun, float depth, float t)
{
    float3 n = ArenaWaterNormal(noiseTex, wp.xz, t);
    float3 shallow = float3(0.24, 0.74, 0.72);
    float3 deep = float3(0.03, 0.30, 0.46);
    float3 c = lerp(shallow, deep, smoothstep(0.0, 4.5, depth));
    float swell = tex2D(noiseTex, wp.xz / 41.0 + float2(t * 0.004, 0.0)).b;
    c *= 0.82 + 0.36 * swell;

    float3 r = reflect(-view, n);
    r.y = abs(r.y);
    float fres = 0.04 + 0.70 * pow(1.0 - saturate(dot(n, view)), 4.0);
    float3 sky = lerp(float3(0.90, 0.88, 0.82), float3(0.35, 0.62, 0.86), smoothstep(0.0, 0.5, r.y));
    c = lerp(c, sky, fres);
    c += float3(1.0, 0.92, 0.72) * pow(saturate(dot(r, sun)), 220.0) * 1.5;

    float ripple = tex2D(noiseTex, wp.xz / 3.1 + float2(t * 0.03, -t * 0.02)).r;
    float band = depth + ripple * 0.55 - 0.18 + 0.10 * sin(t * 1.3);
    float foam = 1.0 - smoothstep(0.30, 0.48, band);
    foam = max(foam, 0.45 * (1.0 - smoothstep(0.0, 0.08, abs(band - 0.85))) * step(0.42, ripple));
    c = lerp(c, float3(0.95, 0.98, 0.97), saturate(foam) * 0.88);
    return c;
}
#endif
