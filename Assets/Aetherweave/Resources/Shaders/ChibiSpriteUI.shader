// Chibi battle sprites in the UI (2D battle): Unity's UI/Default (stencil masking, RectMask2D clipping, vertex colour)
// plus the chibi hit flash and grey-out of Aetherweave/ChibiSprite: lerp toward _Flash.rgb by _Flash.a, and
// desaturate by _Sat (1 = full colour, 0 = grey).
Shader "Aetherweave/ChibiSpriteUI"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Flash ("Flash (rgb colour, a amount)", Color) = (1,1,1,0)
        _Sat ("Saturation", Range(0,1)) = 1
        _Bound ("Threadbound (rgb edge, a amount): as in ChibiSprite", Color) = (0.62,0.36,1,0)

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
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
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 world : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _Flash;
            half _Sat;
            fixed4 _Bound;

            half Near (float2 uv, float r)
            {
                float d = r * 0.7071;
                return (tex2D(_MainTex, uv + float2(r, 0)).a + tex2D(_MainTex, uv - float2(r, 0)).a + tex2D(_MainTex, uv + float2(0, r)).a + tex2D(_MainTex, uv - float2(0, r)).a
                    + tex2D(_MainTex, uv + float2(d, d)).a + tex2D(_MainTex, uv - float2(d, d)).a + tex2D(_MainTex, uv + float2(d, -d)).a + tex2D(_MainTex, uv - float2(d, -d)).a) * 0.125;
            }
            float4 _ClipRect;

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world = v.vertex;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                half g = dot(c.rgb, half3(0.3, 0.59, 0.11));
                c.rgb = lerp(half3(g, g, g) * half3(0.92, 0.95, 1.05), c.rgb, _Sat);
                if (_Bound.a > 0.0)
                {
                    half line_ = saturate((1.0 - Near(i.uv, 0.011)) * 2.0) * smoothstep(0.5, 1.0, c.a);   // drawn small here, so the edge is wider
                    half3 dark = half3(0.15, 0.08, 0.32) + pow(saturate((g - 0.06) * 1.25), 1.25) * half3(0.50, 0.37, 0.74);
                    dark = lerp(dark * 0.86 + c.rgb * 0.14, lerp(_Bound.rgb, half3(1,1,1), 0.55), line_ * 0.8);
                    half halo = Near(i.uv, 0.02) * 0.5 + Near(i.uv, 0.04) * 0.35;
                    c.rgb = lerp(c.rgb, lerp(_Bound.rgb, dark, c.a), _Bound.a); c.a = saturate(c.a + halo * 0.8 * (1.0 - c.a) * _Bound.a);
                }
                c.rgb = lerp(c.rgb, _Flash.rgb, saturate(_Flash.a));
                c *= i.color;
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.world.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a - 0.001);
                #endif
                return c;
            }
            ENDCG
        }
    }
    Fallback "UI/Default"
}
