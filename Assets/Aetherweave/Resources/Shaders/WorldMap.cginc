// What the pieces of the story's 3D world share (Scripts/Runtime/Screens/CampaignWorldModel.cs): where a point lies on the paper,
// how the land folds near the paper's edge and rises behind the unrolling roll, and which lands are not reached yet.
#ifndef AETHERWEAVE_WORLDMAP
#define AETHERWEAVE_WORLDMAP
#include "UnityCG.cginc"
float4 _View;   // the view's centre x, z; its scale; how far the roll has raised the land
float4 _Win;    // the window's half width, half height, its right edge while unrolling, the fold band
float4 _Air;    // cloud shadow: how dark, and how far the wind has carried it (x, z); w: time
sampler2D _Blank, _Noise;   // how unreached each part of the world is; soft noise that repeats
#define WORLD float2(64, 40)
float2 WorldUV(float2 xz) { return xz / WORLD + 0.5; }
float2 OnPaper(float2 xz) { return (xz - _View.xy) * _View.z; }
float InWindow(float2 p) { return min(min(p.x + _Win.x, _Win.z - p.x), min(p.y + _Win.y, _Win.y - p.y)); }
float Reached(float2 xz) { return 1 - tex2Dlod(_Blank, float4(WorldUV(xz), 0, 0)).r; }
// how much of its height a point keeps: 0 at the paper's edge, before the roll has passed, and where the story hasn't been
float Stands(float2 xz)
{
    float2 p = OnPaper(xz);
    float k = smoothstep(0, 1, saturate(InWindow(p) / _Win.w));
    float up = smoothstep(0, 1, saturate((_View.w - p.x - 0.35) / 1.9));
    return k * (up + sin(up * 3.14159) * 0.08) * saturate(Reached(xz) * 2 - 1);
}
float CloudShade(float2 xz) { return 1 - _Air.x * smoothstep(0.5, 0.72, tex2Dlod(_Noise, float4((xz + _Air.yz) * 0.042, 0, 0)).r); }
#endif
