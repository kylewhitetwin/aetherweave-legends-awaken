// Water in a battle place under URP: it mirrors the sky and the banks, moves, sparkles in the sun, and mist lies on it. Painted into the mesh:
// red = baked light, green = how near a bank. _P0 deep colour, _P1 zenith, _P3 what the bank mirrors. Made by StagePlace.WaterMat.
Shader "Aetherweave/StageWater"
{
    Properties
    {
        [MainTexture] _BaseMap ("Surface", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        [Normal] _BumpMap ("Normals", 2D) = "bump" {}
        _BumpScale ("Normal strength", Float) = 1
        _Tex2 ("Loose earth (ground)", 2D) = "white" {}
        _P0 ("Ground: calm stones, unused, colour change, unused", Vector) = (0,0,0,0)
        _P1 ("Sand colour", Vector) = (1,1,1,1)
        _P2 ("Clouds: amount, size, drift x, drift z", Vector) = (0,20,0,0)
        _P3 ("Shade tint (rgb)", Vector) = (1,1,1,1)
        _P4 ("Mist: top, strength, start, light through leaves", Vector) = (0,0,0,0)
        _P5 ("Mist colour, distance", Vector) = (1,1,1,0)
        [Enum(Off,0,Front,1,Back,2)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "StageCore.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; float4 _BaseColor; float _BumpScale; float4 _P0, _P1, _P2, _P3, _P4, _P5; float _Cull;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_Tex2); SAMPLER(sampler_Tex2);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2;
                float4 color : TEXCOORD3; float fogFactor : TEXCOORD4;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.color = v.color;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // the painted bumps, laid along the surface without mesh tangents
            float3 Bumped(float3 n, float3 w, float2 uv, float amount)
            {
                float3 b = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), amount);
                float3 dx = ddx(w), dy = ddy(w); float2 du = ddx(uv), dv = ddy(uv);
                float3 T = dx * dv.y - dy * du.y, B = dy * du.x - dx * dv.x;
                float m = max(length(T), length(B));
                if (m < 1e-9) return n;
                return normalize(T / m * b.x + B / m * b.y + n * b.z);
            }

            float3 Shine(float3 albedo, float3 n, float3 flatN, float3 w, float baked, float hold, float4 cs, float wet)
            {
                Light L = GetMainLight(TransformWorldToShadowCoord(w));
                float ao = 1.0;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(cs)).indirectAmbientOcclusion;
                #endif
                float sun = saturate(dot(n, L.direction)) * L.shadowAttenuation * AwCloud(w, _Time.y, _P2);
                float3 light = max(SampleSH(n), 0.0) * _P3.rgb * baked * ao + L.color * sun * lerp(1.0, baked, hold);
                float3 c = albedo * light;
                if (wet > 0.001)
                {
                    float3 V = normalize(GetCameraPositionWS() - w), H = normalize(V + L.direction);
                    float face = 1.0 - saturate(dot(flatN, V));
                    // what stands beyond is mirrored: light between dark, running toward us
                    float between = AwNoise(float2(w.x * 1.9 - w.z * 1.1, (w.z * 1.9 + w.x * 1.1) * 0.35)) * 0.7 + AwNoise(w.xz * 2.7 + _Time.y * 0.25) * 0.3;
                    c = lerp(c, unity_FogColor.rgb * baked * lerp(0.42, 1.12, between), wet * (0.30 + 0.60 * face * face * face));
                    c += L.color * sun * wet * pow(saturate(dot(flatN, H)), 180.0) * 0.7;
                }
                return c;
            }

            half4 frag (Varyings i) : SV_Target
            {
                Light L = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 V = normalize(GetCameraPositionWS() - i.positionWS);
                float sun = lerp(0.35, 1.0, L.shadowAttenuation) * AwCloud(i.positionWS, _Time.y, _P2);
                float3 c = AwWater(i.positionWS, _Time.y, V, L.direction, L.color * sun, _P0.rgb, _P1.rgb, unity_FogColor.rgb, _P3.rgb, i.color) * lerp(0.72, 1.0, sun);
                c = AwAir(c, i.positionWS, GetCameraPositionWS(), _Time.y, _P4, _P5);
                return half4(MixFog(c, i.fogFactor), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(v.normalOS), _LightDirection)));
                return o;
            }
            half4 frag (Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings vert (Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); return o; }
            half frag (Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings vert (Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 frag (Varyings i) : SV_Target { return half4(SafeNormalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
    FallBack Off
}
