// Flames and smoke over Tonatitlan in Chapter XI (CampaignCitySiege.cs): one mesh of cards that turn to the camera, drawn in one go.
// The sheet (Tools/art/city3d/fire_tex.py) has four tongues of flame over four puffs of smoke. No lights; the glow is baked into the city.
Shader "Aetherweave/CityFire"
{
    Properties { _MainTex ("Flames and smoke", 2D) = "black" {} _Smoke ("Smoke", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float4 foot : TEXCOORD1; };   // where it burns; corner x, y, width, height; foot x, z, puff (0: a flame), its own time
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float2 k : TEXCOORD1; };
            sampler2D _MainTex; float4 _View, _Win; float _Smoke, _Now;
            v2f vert (appdata v)
            {
                v2f o;
                float2 p = (v.foot.xy - _View.xy) * _View.z;
                float inside = min(min(p.x + _Win.x, _Win.z - p.x), min(p.y + _Win.y, _Win.y - p.y));
                float show = smoothstep(0.45, 0.95, saturate(inside / _Win.w)) * smoothstep(0.5, 1, saturate((_View.w - p.x - 0.35) / 1.9));
                float scale = length(float3(unity_ObjectToWorld[0].x, unity_ObjectToWorld[1].x, unity_ObjectToWorld[2].x));
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                float w = v.uv.z, h = v.uv.w, alpha = show, seed = v.foot.w;
                float3 at = v.vertex.xyz;
                float frame, next, cross;
                if (v.foot.z > 0.5)
                {
                    float t = frac(seed + _Now * 0.045);                       // rises, spreads, thins and starts again
                    at += float3(0.22, 1, 0.5) * (t * 4.1 * h);
                    w *= 0.75 + t * 2.3; h *= 0.75 + t * 2.0;
                    alpha *= smoothstep(0, 0.16, t) * (1 - t) * 0.92 * _Smoke;
                    frame = floor(frac(seed * 7.31) * 4); next = frame; cross = 0;
                }
                else
                {
                    float f = _Now * 6.5 + seed * 40; frame = fmod(floor(f), 4); next = fmod(floor(f) + 1, 4); cross = smoothstep(0, 1, frac(f));
                    h *= 1 + 0.12 * sin(_Now * 9 + seed * 50);
                    up = normalize(up + float3(0, 0.55, 0));
                }
                float3 wp = mul(unity_ObjectToWorld, float4(at, 1)).xyz + (right * (v.uv.x * 0.5 * w) + up * ((v.uv.y - (v.foot.z > 0.5 ? 0.5 : 0)) * h)) * scale;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1));
                if (alpha < 0.01) o.pos = float4(2, 2, 2, 1);                  // folded away
                float row = v.foot.z > 0.5 ? 0 : 0.5, cx = (v.uv.x * 0.5 * 0.97 + 0.5) * 0.25, cy = (v.uv.y * 0.97 + 0.015) * 0.5 + row;
                o.uv = float4(frame * 0.25 + cx, cy, next * 0.25 + cx, cy);
                o.k = float2(alpha, cross);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = lerp(tex2D(_MainTex, i.uv.xy), tex2D(_MainTex, i.uv.zw), i.k.y);
                return fixed4(c.rgb, c.a * i.k.x);
            }
            ENDCG
        }
    }
}
