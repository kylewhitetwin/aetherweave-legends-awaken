// The council table's fire bowls (CampaignMapTable.cs): tongues of flame on a card, light added to what's behind
Shader "Aetherweave/Fire"
{
    Properties { _MainTex ("Unused", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float seed : TEXCOORD1; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; float3 w = mul(unity_ObjectToWorld, float4(0,0,0,1)).xyz; o.seed = frac(w.x * 0.37 + w.z * 0.71) * 20; return o; }
            float hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise (float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x), lerp(hash(i + float2(0,1)), hash(i + float2(1,1)), f.x), f.y); }
            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y; float2 p = i.uv; float x = (p.x - 0.5) * 2;
                float2 q = float2(x * 2.2 + i.seed, p.y * 2.6 - fmod(t * 1.7, 200));
                float n = noise(q) * 0.6 + noise(q * 2.1 + 7) * 0.3 + noise(q * 4.3) * 0.1;
                x += (n - 0.5) * 1.1 * p.y;
                float wide = 0.62 * sqrt(saturate(p.y * 7)) * pow(saturate(1 - p.y), 0.75);          // broad at the bowl, to a tip
                float body = saturate((wide * (0.62 + n * 0.75) - abs(x)) * 4.5) * saturate((1.02 - p.y * (1.55 - n)) * 3);
                float heat = saturate(body * (1.25 - p.y * 0.75) * (0.55 + n));
                float3 c = lerp(float3(0.75, 0.10, 0.01), float3(1, 0.46, 0.06), saturate(heat * 1.7));
                c = lerp(c, float3(1, 0.88, 0.48), saturate(heat * 2 - 1.05));
                float a = saturate(body * 1.6);
                return fixed4(c * a, a * 0.75);
            }
            ENDCG
        }
    }
}
