// Small living lights on the story's 3D world, all in one draw: glows, flames, embers, smoke and sunbeams. Each is a card that turns to the camera
// and moves by the clock, so nothing is computed on the phone's main processor (CampaignWorldAir.cs)
Shader "Aetherweave/WorldSpark"
{
    Properties { }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "WorldMap.cginc"
            // vertex: where it starts; color: its light, a = how much it covers what is behind (0 = pure light)
            // card: corner x, y (-1..1), size, how tall; go: kind (0 glow, 1 rising, 2 beam), speed, phase, how high it goes; way: drift x, drift z, wobble, how much it swells
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 card : TEXCOORD0; float4 go : TEXCOORD1; float4 way : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float3 uv : TEXCOORD0; float2 paper : TEXCOORD1; };
            float4 _Grow;
            v2f vert (appdata v)
            {
                v2f o; float t = _Air.w, s = v.card.z, bright = 1; float3 at = v.vertex.xyz;
                if (v.go.x < 0.5) bright = 0.78 + 0.22 * sin(t * v.go.y + v.go.z);
                else if (v.go.x < 1.5)
                {
                    float q = frac(t * v.go.y + v.go.z);
                    at += float3(v.way.x * q + v.way.z * sin(t * 2.3 + v.go.z * 40) * q, v.go.w * q, v.way.y * q);
                    s *= 1 + v.way.w * q;
                    bright = smoothstep(0, 0.12, q) * pow(1 - q, 1.2);
                }
                else bright = 0.7 + 0.3 * sin(t * v.go.y + v.go.z);
                float k = Stands(v.vertex.xz);
                float big = v.go.x > 1.5 ? 1 : lerp(1, _Grow.x, 0.8);
                at.y = 0.012 + at.y * k * big;
                float2 corner = v.card.xy * s * big;
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                float3 p = v.go.x > 1.5 ? at + float3(corner.x + v.way.x * v.card.w * (v.card.y * 0.5 + 0.5), v.card.w * (v.card.y * 0.5 + 0.5) * k, v.way.y * v.card.w * (v.card.y * 0.5 + 0.5))
                                        : at + (right * corner.x + up * corner.y * v.card.w);   // the world is only ever scaled evenly, so the camera's own directions serve
                o.pos = UnityObjectToClipPos(float4(p, 1));
                o.color = v.color * bright * smoothstep(0.2, 0.8, k);
                o.uv = float3(v.card.xy, v.go.x);
                o.paper = OnPaper(p.xz);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                clip(InWindow(i.paper));
                float a = i.uv.z > 1.5 ? pow(saturate(1 - abs(i.uv.x)), 1.4) * smoothstep(1, 0.1, i.uv.y) * smoothstep(-1, -0.75, i.uv.y) : saturate(1 - dot(i.uv.xy, i.uv.xy));
                a *= i.uv.z > 1.5 ? 1 : a;
                return i.color * a;
            }
            ENDCG
        }
    }
}
