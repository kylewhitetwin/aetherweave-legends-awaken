// What the battle places' two surface shaders share (StageGround, StageLit): soft noise, drifting cloud shade, the ground's
// stones under sand, and the weather on walls. Plain maths only, so the preview tool draws with this same file.
#ifndef AW_STAGE_CORE
#define AW_STAGE_CORE

float AwHash(float2 p) { p = frac(p * float2(0.1031, 0.1137)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
float AwNoise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(AwHash(i), AwHash(i + float2(1, 0)), f.x), lerp(AwHash(i + float2(0, 1)), AwHash(i + float2(1, 1)), f.x), f.y);
}
float AwNoise3(float2 p) { return AwNoise(p) * 0.55 + AwNoise(p * 2.13 + 7.1) * 0.29 + AwNoise(p * 4.41 + 3.7) * 0.16; }

// how much sun gets past the clouds: cloud = amount, size (m), drift x and z (m a second)
float AwCloud(float3 w, float t, float4 cloud)
{
    float n = AwNoise3((w.xz + cloud.zw * t) / max(cloud.y, 1.0));
    return 1.0 - cloud.x * smoothstep(0.46, 0.66, n);
}

// The ground. stoneC and stoneB: the paving twice, the second turned and larger so it doesn't repeat; sand: the loose earth;
// paint: baked light, sand 0..1, wet 0..1. mood: how calm the stones are, the sand's size of patches, colour change, unused.
float3 AwGround(float3 stoneA, float3 stoneB, float3 sand, float3 w, float3 paint, float3 sandTint, float4 mood, out float sandy, out float wet)
{
    float big = AwNoise3(w.xz * 0.16 + 4.0), mid = AwNoise3(w.xz * 0.62), fine = AwNoise(w.xz * 3.7);
    float3 stone = lerp(stoneA, stoneB, smoothstep(0.47, 0.55, AwNoise3(w.xz * 0.21 + 11.0)));
    float h = dot(stone, float3(0.33, 0.45, 0.22));
    float3 mean = float3(0.50, 0.45, 0.36);
    stone = lerp(stone, mean * (0.62 + 0.76 * h / 0.45), mood.x);
    stone *= lerp(float3(0.84, 0.86, 0.93), float3(1.12, 1.06, 0.95), lerp(0.5, big, mood.z));
    // sand lies in the joints first, then over the low stones
    float lie = paint.y * 1.25 + (mid - 0.5) * 1.5 + (fine - 0.5) * 0.35 - 0.46;
    sandy = smoothstep(0.0, 0.42, lie - h * 0.95 + 0.26);
    // the earth has pebbles, scuffs and darker trodden patches of its own
    float peb = AwNoise(w.xz * 13.0), scuff = AwNoise(float2(w.x * 1.2 - w.z * 2.6, w.z * 7.5 + w.x * 4.3));
    float3 earth = sand * sandTint * (0.70 + 0.50 * big) * (0.84 + 0.32 * mid) * (0.90 + 0.2 * scuff);
    earth *= 1.0 - 0.30 * smoothstep(0.78, 0.90, peb); earth += 0.07 * smoothstep(0.80, 0.94, AwNoise(w.xz * 11.0 + 31.0));
    float3 c = lerp(stone, earth, sandy * 0.94);
    // a thin dust over what's left
    c = lerp(c, sandTint * 0.78, 0.16 * saturate(paint.y * 1.4));
    wet = smoothstep(0.47, 0.70, paint.z * 0.85 + (mid - 0.5) * 0.9 + (0.5 - h) * 0.25);
    float damp = smoothstep(0.24, 0.56, paint.z * 0.85 + (mid - 0.5) * 0.9);
    c *= lerp(1.0, 0.62, damp);
    return c;
}

// The weather on things that stand: age = grime height (m), its strength, colour change, streaks
float3 AwWeather(float3 c, float3 w, float3 n, float4 age, float3 grime)
{
    float2 along = float2(w.x * 0.87 - w.z * 0.5, w.z * 0.87 + w.x * 0.5);
    float flat_ = abs(n.y), side = 1.0 - flat_;
    float big = AwNoise3(along * 0.33 + w.y * 0.21), mid = AwNoise3(float2(along.x + along.y, w.y) * 1.3);
    c *= lerp(float3(1, 1, 1), lerp(float3(0.80, 0.82, 0.90), float3(1.13, 1.06, 0.95), big), age.z);
    float foot = saturate(1.0 - (w.y + (mid - 0.5) * 1.1) / max(age.x, 0.01)) * side;
    c = lerp(c, c * grime, foot * age.y);
    float run = smoothstep(0.56, 0.86, AwNoise(float2((along.x + along.y) * 4.6, w.y * 0.5))) * side;
    c *= 1.0 - run * age.w;
    c *= 1.0 - (1.0 - smoothstep(0.30, 0.52, mid)) * age.w * 0.7;
    // wet and green under the street's edge
    c = lerp(c, c * float3(0.50, 0.60, 0.42), saturate(-w.y * 2.2) * side);
    return c;
}

// shade gathers where a wall meets the street
float AwFoot(float3 w, float3 n) { return lerp(1.0, lerp(0.58, 1.0, smoothstep(-0.05, 0.85, w.y)), 1.0 - abs(n.y)); }

// Air between us and a thing: far away it loses contrast and colour, and mist lies low. mist = top (m), strength, where it starts (m from
// the camera), unused; tint = its colour, w = how strongly distance tells
float3 AwAir(float3 c, float3 w, float3 eye, float t, float4 mist, float4 tint)
{
    float d = length(eye - w);
    float away = saturate((d - 27.0) / 34.0) * tint.w;
    float g = dot(c, float3(0.33, 0.45, 0.22));
    c = lerp(c, lerp(float3(g, g, g), c, 0.45) * 0.55 + tint.rgb * 0.38, away * 0.72);
    float low = saturate((mist.x - w.y) / max(mist.x + 0.5, 0.1)) * saturate((d - mist.z) / 14.0);
    float drift = AwNoise3((w.xz + float2(t * 0.42, t * 0.16)) / 5.5);
    return lerp(c, tint.rgb, saturate(mist.y * low * (0.25 + 1.3 * drift)));
}
// how much softer a far thing's picture is (mip levels)
float AwSoft(float3 w, float3 eye, float far_) { return saturate((length(eye - w) - 27.0) / 34.0) * 2.4 * far_; }

// Leaves move in the wind: nothing at the foot of a leaf (uv.y 0), most at its tip
float3 AwWind(float3 w, float tip, float amount, float t)
{
    return float3(sin(t * 1.7 + w.x * 0.9 + w.z * 0.6) + 0.5 * sin(t * 3.9 + w.x * 2.3), 0.30 * sin(t * 2.6 + w.z * 1.7), 0.6 * sin(t * 1.3 + w.z * 1.1 + w.x * 0.4)) * (tip * amount * 0.055);
}

// One fire's light on a surface: f = where it burns, w = how strong (0 = none). It flickers; k tells the fires apart.
float AwFire(float3 w, float3 n, float t, float4 f, float k)
{
    float3 d = f.xyz - w; float l = length(d);
    float a = saturate(1.0 - l / (4.2 + 2.2 * f.w)); a *= a;
    float turned = saturate(dot(n, d / max(l, 0.01)) * 0.62 + 0.38);
    return f.w * a * turned * (0.88 + 0.12 * sin(t * (7.3 + k) + k * 2.1) * sin(t * (4.1 + k * 0.7)));
}
float3 AwFires(float3 w, float3 n, float t, float4 a, float4 b, float4 c, float4 d, float4 e, float4 f, float3 tint)
{
    if (a.w <= 0.0) return float3(0, 0, 0);
    return tint * 1.9 * (AwFire(w, n, t, a, 0.0) + AwFire(w, n, t, b, 1.0) + AwFire(w, n, t, c, 2.0) + AwFire(w, n, t, d, 3.0) + AwFire(w, n, t, e, 4.0) + AwFire(w, n, t, f, 5.0));
}

// Still water that moves a little: the sky in it, the dark bank close to the edge, sparkles where the sun catches. paint: light, near a bank.
float3 AwWater(float3 w, float t, float3 V, float3 L, float3 sun, float3 deep, float3 zenith, float3 horizon, float3 bank, float4 paint)
{
    float2 p = w.xz * 1.15; float e = 0.12; float2 a = float2(t * 0.22, t * 0.13), b = float2(-t * 0.17, t * 0.24);
    float h0 = AwNoise(p * float2(0.9, 1.7) + a) + 0.55 * AwNoise(p * 2.7 + b);
    float hx = AwNoise((p + float2(e, 0)) * float2(0.9, 1.7) + a) + 0.55 * AwNoise((p + float2(e, 0)) * 2.7 + b);
    float hz = AwNoise((p + float2(0, e)) * float2(0.9, 1.7) + a) + 0.55 * AwNoise((p + float2(0, e)) * 2.7 + b);
    float3 n = normalize(float3((h0 - hx) * 0.55, 1.0, (h0 - hz) * 0.55));
    float3 R = reflect(-V, n);
    float3 sky = lerp(horizon, zenith, saturate(R.y * 2.3 - 0.05 + (h0 - 0.75) * 0.6));
    float near_ = smoothstep(0.15, 0.95, paint.g + (h0 - 0.75) * 0.5);
    sky = lerp(sky, bank * (0.75 + 0.5 * h0), near_ * 0.85);
    float face = 1.0 - saturate(dot(n, V));
    float3 c = lerp(deep * (0.8 + 0.4 * h0), sky, 0.30 + 0.58 * face * face * face);
    c *= paint.r;
    float spark = smoothstep(0.80, 0.93, AwNoise(w.xz * 5.2 + a * 3.0)) * smoothstep(0.52, 0.80, AwNoise(w.xz * 1.3 - b * 2.0));
    float3 H = normalize(V + L);
    return c + sun * (spark * 0.55 * (1.0 - near_) + pow(saturate(dot(n, H)), 90.0) * 0.8);
}
#endif
