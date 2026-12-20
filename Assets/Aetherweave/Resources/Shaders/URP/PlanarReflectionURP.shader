// The battle prototype's reflecting floors and water under URP: the same inputs as Aetherweave/PlanarReflection
// (a lit, textured surface mixed with the mirrored scene in _ReflTex, looked up by screen position and wobbled by
// _Ripple), lit by the main light with shadows, the ambient probe and up to 8 point lights (braziers, hit flashes).
Shader "Aetherweave/PlanarReflectionURP"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        _ReflTex ("Reflection", 2D) = "black" {}
        _Strength ("Reflection strength", Range(0,1)) = 0.3
        _Ripple ("Ripple", Range(0,0.05)) = 0
        _RippleScale ("Ripple scale", Float) = 1.5
        _Deep ("Deep colour (alpha = amount)", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_ReflTex); SAMPLER(sampler_ReflTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _BaseColor; half _Strength, _Ripple, _RippleScale; half4 _Deep;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 screenPos : TEXCOORD1;
                float3 positionWS : TEXCOORD2; half3 normalWS : TEXCOORD3; float fogFactor : TEXCOORD4;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                half4 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                base.rgb = lerp(base.rgb, _Deep.rgb, _Deep.a);
                Light L = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 light = SampleSH(n) + L.color * saturate(dot(n, L.direction)) * L.shadowAttenuation;
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint li = 0u; li < count; li++)
                {
                    Light a = GetAdditionalLight(li, i.positionWS);
                    light += a.color * a.distanceAttenuation * saturate(dot(n, a.direction)) * (1.0 - _Strength * 0.5);
                }
                #endif
                half3 lit = base.rgb * light;
                float2 w = i.positionWS.xz * _RippleScale;
                float t = _Time.y;
                float2 off = float2(sin(w.x * 1.7 + t * 1.3) + sin(w.y * 2.3 - t * 0.9), cos(w.y * 1.9 + t * 1.1) + sin(w.x * 2.1 + t * 0.7)) * _Ripple;
                half3 refl = SAMPLE_TEXTURE2D(_ReflTex, sampler_ReflTex, i.screenPos.xy / i.screenPos.w + off).rgb;
                half3 col = lerp(lit, refl, _Strength);
                col = MixFog(col, i.fogFactor);
                return half4(col, 1);
            }
            ENDHLSL
        }

        // shadows cast by the floor are not needed; depth so post-processing and the water can see it
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings vert (Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); return o; }
            half frag (Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
