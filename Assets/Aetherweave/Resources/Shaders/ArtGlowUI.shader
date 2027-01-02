// A soft light round a cut-out picture on the UI: the picture's outline, blurred, in one colour (the Ultimate banner).
// Honours UI masks (stencil). Plain unlit pass: works in the built-in pipeline and in URP.
Shader "Aetherweave/ArtGlowUI"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Spread ("Spread, in picture sizes", Float) = 0.012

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
            fixed4 _Color;
            float _Spread;

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color * _Color; return o;
            }

            half A (float2 uv) { float2 inside = step(0.0, uv) * step(uv, 1.0); return tex2D(_MainTex, uv).a * inside.x * inside.y; }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 r = float2(_Spread * _MainTex_TexelSize.w * _MainTex_TexelSize.x, _Spread);   // the same width across as up
                half a = A(i.uv) * 2.0;
                a += A(i.uv + float2(r.x, 0)) + A(i.uv - float2(r.x, 0)) + A(i.uv + float2(0, r.y)) + A(i.uv - float2(0, r.y));
                a += A(i.uv + r * 0.7) + A(i.uv - r * 0.7) + A(i.uv + float2(r.x, -r.y) * 0.7) + A(i.uv - float2(r.x, -r.y) * 0.7);
                a += (A(i.uv + float2(r.x, 0) * 1.9) + A(i.uv - float2(r.x, 0) * 1.9) + A(i.uv + float2(0, r.y) * 1.9) + A(i.uv - float2(0, r.y) * 1.9)) * 0.5;
                return fixed4(i.color.rgb, i.color.a * saturate(a / 12.0 * 1.35));
            }
            ENDCG
        }
    }
}
