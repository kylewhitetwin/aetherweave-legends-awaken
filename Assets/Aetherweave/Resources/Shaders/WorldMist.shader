// Mist, cloud and dust on the story's 3D world: flat sheets at a few heights whose holes and wisps drift at their own speeds, thinning softly where they meet the ground (CampaignWorldAir.cs)
Shader "Aetherweave/WorldMist"
{
    Properties { _Land ("Land heights", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "WorldMap.cginc"
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float4 wind : TEXCOORD0; float4 kind : TEXCOORD1; };   // wind: x, z, how wide the wisps lie, how fine; kind: from, to (what of the noise shows), softness, phase
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float4 uv : TEXCOORD0; float4 at : TEXCOORD1; float4 kind : TEXCOORD2; };
            sampler2D _Land;
            v2f vert (appdata v)
            {
                v2f o; float4 at = v.vertex; float k = Stands(at.xz);
                float2 xz = at.xz, n = float2(xz.x * v.wind.z, xz.y), w = v.wind.xy * _Air.w + v.kind.w;
                o.at = float4(OnPaper(xz), at.y, k);
                at.y = 0.012 + at.y * k;
                o.pos = UnityObjectToClipPos(at);
                o.color = v.color;
                o.uv = float4((n - w) * v.wind.w, (n - float2(w.x * 1.9 + 3, -w.y * 1.4)) * v.wind.w * 2.3);
                o.kind = float4(v.kind.xyz, 0); o.kind.w = 0;
                o.color.rgb *= 1;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                clip(InWindow(i.at.xy));
                float q = tex2D(_Noise, i.uv.xy).r * 0.62 + tex2D(_Noise, i.uv.zw).g * 0.38;
                float2 world = i.at.xy / _View.z + _View.xy;
                float ground = tex2D(_Land, WorldUV(world)).r * 2.55;
                float a = i.color.a * smoothstep(i.kind.x, i.kind.y, q) * saturate((i.at.z - ground) / i.kind.z) * smoothstep(0.15, 0.7, i.at.w);
                return fixed4(i.color.rgb, a);
            }
            ENDCG
        }
    }
}
