// The painted ground of the story's 3D world (CampaignWorldModel.cs): light and shadows are in the picture. Lands not reached yet are bare paper with a pencil coast.
Shader "Aetherweave/WorldGround"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} _Paper ("Paper", 2D) = "white" {} _Sketch ("Sketch", 2D) = "black" {} _Tint ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Cull Off ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "WorldMap.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; float2 paper : TEXCOORD2; fixed shade : TEXCOORD3; };
            sampler2D _MainTex, _Paper, _Sketch; fixed4 _Tint;
            v2f vert (appdata v)
            {
                v2f o; float4 at = v.vertex; float2 xz = at.xz;
                at.y = 0.009 + at.y * Stands(xz);
                o.pos = UnityObjectToClipPos(at); o.uv = v.uv; o.world = WorldUV(xz); o.paper = OnPaper(xz); o.shade = CloudShade(xz);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                clip(InWindow(i.paper));
                fixed3 c = tex2D(_MainTex, i.uv).rgb * i.shade;
                fixed blank = tex2D(_Blank, i.world).r;
                fixed3 paper = tex2D(_Paper, i.world * float2(9, 6)).rgb;
                paper = lerp(paper, fixed3(0.38, 0.35, 0.33), tex2D(_Sketch, i.world).r * 0.6);
                return fixed4(lerp(c, paper, blank) * _Tint.rgb, 1);
            }
            ENDCG
        }
    }
}
