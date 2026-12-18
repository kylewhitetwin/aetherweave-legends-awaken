// Floors and water for the Battle Simulation Prototype: a lit, textured surface mixed with a mirror image of the
// scene. The mirror image is rendered by Battle3DScreen into _ReflTex from a camera flipped under the floor, and
// is looked up by screen position. _Ripple wobbles the lookup for water. Kept in Resources so builds include it.
Shader "Aetherweave/PlanarReflection"
{
    Properties
    {
        _MainTex ("Base", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _ReflTex ("Reflection", 2D) = "black" {}
        _Strength ("Reflection strength", Range(0,1)) = 0.3
        _Ripple ("Ripple", Range(0,0.05)) = 0
        _RippleScale ("Ripple scale", Float) = 1.5
        _Deep ("Deep colour (alpha = amount)", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _MainTex; float4 _MainTex_ST; fixed4 _Color;
            sampler2D _ReflTex; half _Strength, _Ripple, _RippleScale; fixed4 _Deep;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 scr : TEXCOORD1;
                float3 wpos : TEXCOORD2;
                half3 diff : TEXCOORD3;
                UNITY_FOG_COORDS(4)
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.scr = ComputeScreenPos(o.pos);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                half3 n = UnityObjectToWorldNormal(v.normal);
                half nl = max(0, dot(n, _WorldSpaceLightPos0.xyz));
                o.diff = nl * _LightColor0.rgb + ShadeSH9(half4(n, 1));
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 base = tex2D(_MainTex, i.uv) * _Color;
                base.rgb = lerp(base.rgb, _Deep.rgb, _Deep.a);
                base.rgb *= i.diff;
                float2 w = i.wpos.xz * _RippleScale;
                float t = _Time.y;
                float2 off = float2(sin(w.x * 1.7 + t * 1.3) + sin(w.y * 2.3 - t * 0.9),
                                    cos(w.y * 1.9 + t * 1.1) + sin(w.x * 2.1 + t * 0.7)) * _Ripple;
                float2 suv = i.scr.xy / i.scr.w + off;
                fixed4 refl = tex2D(_ReflTex, suv);
                fixed4 col;
                col.rgb = lerp(base.rgb, refl.rgb, _Strength);
                col.a = 1;
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }

        // point lights (braziers, hit flashes) add their light to the surface
        Pass
        {
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            sampler2D _MainTex; float4 _MainTex_ST; fixed4 _Color; half _Strength;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 wpos : TEXCOORD1;
                half3 n : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_LIGHT_ATTENUATION(atten, 0, i.wpos);
                float3 L = normalize(_WorldSpaceLightPos0.xyz - i.wpos * _WorldSpaceLightPos0.w);
                half nl = max(0, dot(normalize(i.n), L));
                fixed4 c = tex2D(_MainTex, i.uv) * _Color;
                c.rgb *= _LightColor0.rgb * nl * atten * (1 - _Strength * 0.5);
                c.a = 0;
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, fixed4(0,0,0,0));
                return c;
            }
            ENDCG
        }
    }
    Fallback "Legacy Shaders/Diffuse"
}
