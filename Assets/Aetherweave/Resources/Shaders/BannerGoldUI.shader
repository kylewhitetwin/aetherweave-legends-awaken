// The Ultimate banner's gold: jewels (the cool parts of the picture) take his element's colour, and a glint runs across. Also draws
// gold lettering (font textures). Honours UI masks (stencil). Plain unlit pass: works in the built-in pipeline and in URP.
Shader "Aetherweave/BannerGoldUI"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Gem ("Jewel colour", Color) = (0,1,1,1)
        _GlintX ("Glint, across the canvas", Float) = -99999
        _GlintW ("Glint width", Float) = 60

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
            fixed4 _TextureSampleAdd, _Gem;
            float _GlintX, _GlintW;

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float at : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; o.at = v.vertex.x + v.vertex.y * 0.45; return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                half4 t = tex2D(_MainTex, i.uv) + _TextureSampleAdd;
                half lum = max(t.r, max(t.g, t.b)), cool = saturate((min(t.g, t.b) - t.r) * 5.0);
                t.rgb = lerp(t.rgb, saturate(_Gem.rgb * lum * 1.15 + saturate(lum - 0.72) * 1.1), cool);
                half4 c = t * i.color;
                float d = (i.at - _GlintX) / _GlintW;
                half g = exp(-d * d) * 0.75;
                c.rgb = saturate(c.rgb + c.rgb * g + half3(1.0, 0.93, 0.72) * g * 0.55 * lum);
                return c;
            }
            ENDCG
        }
    }
}
