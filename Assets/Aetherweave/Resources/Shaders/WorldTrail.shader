// The story's trail on the 3D world's roads and seas: footprints and brushed dashes lying on the ground (CampaignWorldAir.cs)
Shader "Aetherweave/WorldTrail"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Offset -1, -1 Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "WorldMap.cginc"
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float2 paper : TEXCOORD1; };
            sampler2D _MainTex;
            v2f vert (appdata v)
            {
                v2f o; float4 at = v.vertex; float k = Stands(at.xz);
                at.y = 0.02 + at.y * k; o.pos = UnityObjectToClipPos(at);
                o.color = v.color; o.color.a *= smoothstep(0.3, 0.8, k); o.uv = v.uv; o.paper = OnPaper(at.xz);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { clip(InWindow(i.paper)); return tex2D(_MainTex, i.uv) * i.color; }
            ENDCG
        }
    }
}
