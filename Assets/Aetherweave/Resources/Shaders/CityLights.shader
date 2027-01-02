// Lamplight over the Hearth's city map after dark (CampaignMapHearth.cs): soft discs that face the camera and add their light, in one
// draw. They fade out at the paper's edge like the buildings. No lights and no texture.
Shader "Aetherweave/CityLights"
{
    Properties { _Color ("Colour", Color) = (1,0.62,0.28,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always Blend One One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; };   // where it is; corner x, y, size, its own time
            struct v2f { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; };
            float4 _View, _Win; fixed4 _Color; float _Now;
            v2f vert (appdata v)
            {
                v2f o;
                float2 p = (v.vertex.xz - _View.xy) * _View.z;
                float inside = min(min(p.x + _Win.x, _Win.z - p.x), min(p.y + _Win.y, _Win.y - p.y));
                float show = smoothstep(0.2, 1, saturate(inside / _Win.w));
                float scale = length(float3(unity_ObjectToWorld[0].x, unity_ObjectToWorld[1].x, unity_ObjectToWorld[2].x));
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                float3 wp = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz + (right * v.uv.x + up * v.uv.y) * v.uv.z * scale;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1));
                if (show < 0.01) o.pos = float4(2, 2, 2, 1);
                o.uv = float3(v.uv.xy, show * (0.9 + 0.1 * sin(_Now * (2 + v.uv.w * 2) + v.uv.w * 40)));
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float d = saturate(1 - dot(i.uv.xy, i.uv.xy));
                return fixed4(_Color.rgb * (d * d * 0.55 + pow(d, 14) * 0.5) * i.uv.z, 1);
            }
            ENDCG
        }
    }
}
