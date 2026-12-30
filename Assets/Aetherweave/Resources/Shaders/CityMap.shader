// The story's 3D city (Scripts/Runtime/Screens/CampaignCityModel.cs): light baked into its colours (half = 1), stuff from a texture
// array; each corner folds down with its building's foot near the paper's edge, and stands up behind the unrolling roll.
Shader "Aetherweave/CityMap"
{
    Properties { _Stuff ("Stuff", 2DArray) = "" {} _Tint ("Tint", Color) = (1,1,1,1) }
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
            #pragma require 2darray
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float3 uv : TEXCOORD0; float2 foot : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; fixed3 color : COLOR; float3 uv : TEXCOORD0; float2 paper : TEXCOORD1; };
            UNITY_DECLARE_TEX2DARRAY(_Stuff);
            float4 _View;   // the view's centre x, z; its scale; how far the roll has raised the land
            float4 _Win;    // the window's half width, half height, its right edge while unrolling, the fold band
            fixed4 _Tint;
            v2f vert (appdata v)
            {
                v2f o;
                float2 p = (v.foot - _View.xy) * _View.z;
                float inside = min(min(p.x + _Win.x, _Win.z - p.x), min(p.y + _Win.y, _Win.y - p.y));
                float k = smoothstep(0, 1, saturate(inside / _Win.w));
                float up = smoothstep(0, 1, saturate((_View.w - p.x - 0.35) / 1.9));
                float4 at = v.vertex;
                at.y *= k * (up + sin(up * 3.14159) * 0.12);
                o.pos = UnityObjectToClipPos(at);
                o.color = v.color.rgb * 2 * _Tint.rgb;
                o.uv = v.uv;
                o.paper = (v.vertex.xz - _View.xy) * _View.z;
                if (k * up < 0.15) { o.paper = float2(9999, 9999); at.y = 0; o.pos = UnityObjectToClipPos(at); }   // nearly flat: gone, the painting shows
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                clip(min(min(i.paper.x + _Win.x, _Win.z - i.paper.x), min(i.paper.y + _Win.y, _Win.y - i.paper.y)));
                return fixed4(UNITY_SAMPLE_TEX2DARRAY(_Stuff, i.uv).rgb * i.color, 1);
            }
            ENDCG
        }
    }
}
