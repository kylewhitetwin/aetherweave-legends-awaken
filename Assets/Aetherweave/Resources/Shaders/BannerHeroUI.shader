// The hero in the Ultimate banner: his own picture, with a lit edge from the sun-stone behind him and the band's colour gathering in
// his lower half. Honours UI masks (stencil). Plain unlit pass: works in the built-in pipeline and in URP.
Shader "Aetherweave/BannerHeroUI"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Rim ("Lit edge", Color) = (1,1,1,1)
        _Deep ("Shade below", Color) = (0,0,0,1)
        _Spread ("Edge width, in picture heights", Float) = 0.008

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Rim, _Deep;
            float _Spread;

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }

            half A (float2 uv) { float2 inside = step(0.0, uv) * step(uv, 1.0); return tex2D(_MainTex, uv).a * inside.x * inside.y; }

            fixed4 frag (v2f i) : SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv) * i.color;
                float2 r = float2(_Spread * _MainTex_TexelSize.w * _MainTex_TexelSize.x, _Spread);   // the same width across as up
                half a = A(i.uv + float2(r.x, 0)) + A(i.uv - float2(r.x, 0)) + A(i.uv + float2(0, r.y)) + A(i.uv - float2(0, r.y));
                a += A(i.uv + r * 0.7) + A(i.uv - r * 0.7) + A(i.uv + float2(r.x, -r.y) * 0.7) + A(i.uv - float2(r.x, -r.y) * 0.7);
                half edge = saturate((1.0 - a / 8.0) * 1.9);
                c.rgb = lerp(c.rgb, _Rim.rgb, edge * 0.58);
                half low = pow(saturate((0.66 - i.uv.y) / 0.30), 1.4) * 0.55;
                c.rgb = lerp(c.rgb, _Deep.rgb, low);
                c.rgb = saturate((c.rgb - 0.5) * 1.06 + 0.515);
                return c;
            }
            ENDCG
        }
    }
}
