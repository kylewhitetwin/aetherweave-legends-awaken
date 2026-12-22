// Chibi battle sprites: unlit, alpha-blended, with a hit flash (lerp toward _Flash.rgb by _Flash.a) and
// desaturation (_Sat 1 = full colour, 0 = grey). Replaces the old _flash/_grey texture copies.
// Plain unlit pass: works in the built-in pipeline and in URP (drawn as SRPDefaultUnlit).
Shader "Aetherweave/ChibiSprite"
{
    Properties
    {
        _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Flash ("Flash (rgb colour, a amount)", Color) = (1,1,1,0)
        _Sat ("Saturation", Range(0,1)) = 1
        _Silhouette ("Silhouette only (smear ghosts)", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _Flash;
            half _Sat;
            half _Silhouette;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                half g = dot(c.rgb, half3(0.3, 0.59, 0.11));
                c.rgb = lerp(half3(g, g, g) * half3(0.92, 0.95, 1.05), c.rgb, _Sat);
                c.rgb = lerp(c.rgb, _Flash.rgb, saturate(_Flash.a + _Silhouette));
                c *= _Color;
                return c;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
