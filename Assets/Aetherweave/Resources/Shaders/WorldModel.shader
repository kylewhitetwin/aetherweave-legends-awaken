// The buildings, trees and bridges of the story's 3D world (CampaignWorldModel.cs): light baked into their colours (half = 1), stuff from a
// texture array. Each corner knows the middle of what it belongs to: zoomed out, a city grows round its middle so it still reads, and most trees shrink away.
Shader "Aetherweave/WorldModel"
{
    Properties { _Stuff ("Stuff", 2DArray) = "" {} _Tint ("Tint", Color) = (1,1,1,1) _Loose ("A single piece that moves", Float) = 0 }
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
            #include "WorldMap.cginc"
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float3 uv : TEXCOORD0; float4 foot : TEXCOORD1; };   // foot: middle x, z, its ground, kind
            struct v2f { float4 pos : SV_POSITION; fixed3 color : COLOR; float3 uv : TEXCOORD0; float3 paper : TEXCOORD1; };
            UNITY_DECLARE_TEX2DARRAY(_Stuff);
            float4 _Grow;   // how big each kind stands now: landmarks, trees that stay, the other trees, bridges
            fixed4 _Tint; float _Loose;
            v2f vert (appdata v)
            {
                v2f o; float4 at = v.vertex;
                if (_Loose > 0.5)
                {
                    float2 w = mul(unity_ObjectToWorld, at).xz;
                    o.pos = UnityObjectToClipPos(at); o.paper = float3(w, 1); o.color = v.color.rgb * 2 * _Tint.rgb * CloudShade(w / _View.z + _View.xy); o.uv = v.uv;
                    return o;
                }
                float g = v.foot.w < 0.5 ? _Grow.x : v.foot.w < 1.5 ? _Grow.y : v.foot.w < 2.5 ? _Grow.z : v.foot.w < 3.5 ? _Grow.w : 1;
                float2 xz = v.foot.xy + (at.xz - v.foot.xy) * g;
                float k = Stands(xz) * saturate(Reached(v.foot.xy) * 2 - 1);
                at = float4(xz.x, 0.009 + (v.foot.z + (at.y - v.foot.z) * g) * k, xz.y, 1);
                o.pos = UnityObjectToClipPos(at);
                o.color = v.color.rgb * 2 * _Tint.rgb * CloudShade(xz);
                o.uv = v.uv;
                o.paper = float3(OnPaper(xz), k * (g > 0.02 ? 1 : 0));
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                clip(min(InWindow(i.paper.xy), i.paper.z - 0.12));
                return fixed4(UNITY_SAMPLE_TEX2DARRAY(_Stuff, i.uv).rgb * i.color, 1);
            }
            ENDCG
        }
    }
}
