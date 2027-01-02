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
        // the battle place's light (StagePlace.LightsFighters); all off by default
        _Rim ("Edge the sun lights (rgb, a amount)", Color) = (1,1,1,0)
        _RimStep ("Toward the sun, in picture sizes", Vector) = (0,0,0,0)
        _Shade ("The side away from the sun (rgb, a amount)", Color) = (1,1,1,0)
        // the Threadbound (BattleShadows.cs): the hero as a shadow, his edge and a soft halo in this colour; a = how much (0: as he is)
        _Bound ("Threadbound (rgb edge, a amount)", Color) = (0.62,0.36,1,0)
        _Soft ("Soft outline (cast shadows)", Range(0,0.05)) = 0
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
            fixed4 _Rim, _Shade;
            float4 _RimStep;
            float _Soft;
            fixed4 _Bound;

            half Near (float2 uv, float r)
            {
                float d = r * 0.7071;
                return (tex2D(_MainTex, uv + float2(r, 0)).a + tex2D(_MainTex, uv - float2(r, 0)).a + tex2D(_MainTex, uv + float2(0, r)).a + tex2D(_MainTex, uv - float2(0, r)).a
                    + tex2D(_MainTex, uv + float2(d, d)).a + tex2D(_MainTex, uv - float2(d, d)).a + tex2D(_MainTex, uv + float2(d, -d)).a + tex2D(_MainTex, uv - float2(d, -d)).a) * 0.125;
            }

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
                if (_Soft > 0.0)
                    c.a = (c.a * 2.0 + tex2D(_MainTex, i.uv + float2(_Soft, 0)).a + tex2D(_MainTex, i.uv - float2(_Soft, 0)).a
                        + tex2D(_MainTex, i.uv + float2(0, _Soft)).a + tex2D(_MainTex, i.uv - float2(0, _Soft)).a) / 6.0;
                half g = dot(c.rgb, half3(0.3, 0.59, 0.11));
                c.rgb = lerp(half3(g, g, g) * half3(0.92, 0.95, 1.05), c.rgb, _Sat);
                if (_Shade.a + _Rim.a > 0.0)
                {
                    half away = saturate((i.uv.x - 0.5) * 1.5 * _RimStep.z + (0.42 - i.uv.y) * 1.1);
                    half edge = (1.0 - tex2D(_MainTex, i.uv + _RimStep.xy).a) * smoothstep(0.5, 1.0, c.a);
                    half lum = dot(c.rgb, half3(0.33, 0.33, 0.33));
                    c.rgb = c.rgb * lerp(half3(1,1,1), _Shade.rgb, _Shade.a * away) + _Rim.rgb * (_Rim.a * edge * (0.35 + lum));
                }
                if (_Bound.a > 0.0)
                {
                    // violet all through, with a pale edge: his dark heroes must never look like their shadows (Kyle, 2 Jan 2027: B)
                    half near = Near(i.uv, 0.0085), line_ = saturate((1.0 - near) * 2.2) * smoothstep(0.5, 1.0, c.a);
                    half3 dark = half3(0.17, 0.09, 0.36) + pow(saturate((g - 0.06) * 1.25), 1.25) * half3(0.62, 0.46, 0.86);
                    dark = lerp(dark * 0.86 + c.rgb * 0.14, lerp(_Bound.rgb, half3(1,1,1), 0.65), line_ * 0.9);
                    half halo = Near(i.uv, 0.013) * 0.5 + Near(i.uv, 0.032) * 0.35;
                    half3 b = lerp(_Bound.rgb, dark, c.a);
                    c.rgb = lerp(c.rgb, b, _Bound.a);
                    c.a = saturate(c.a + halo * 1.15 * (1.0 - c.a) * _Bound.a);
                }
                c.rgb = lerp(c.rgb, _Flash.rgb, saturate(_Flash.a + _Silhouette));
                c *= _Color;
                return c;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
