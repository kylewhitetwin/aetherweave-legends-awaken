// Things that stand in a battle place under URP: the surface times the colour painted into the mesh (alpha = baked light), grime at
// the foot, rain streaks, cloud shade, the sun's shadows. Made by StagePlace.WornMat.
Shader "Aetherweave/StageLit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Surface", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        [Normal] _BumpMap ("Normals", 2D) = "bump" {}
        _BumpScale ("Normal strength", Float) = 1
        _Tex2 ("Loose earth (ground)", 2D) = "white" {}
        _P0 ("Age: grime height, strength, colour change, streaks", Vector) = (0,0,0,0)
        _P1 ("Grime colour", Vector) = (1,1,1,1)
        _P2 ("Clouds: amount, size, drift x, drift z", Vector) = (0,20,0,0)
        _P3 ("Shade tint (rgb)", Vector) = (1,1,1,1)
        _P4 ("Mist: top, strength, start, light through leaves", Vector) = (0,0,0,0)
        _P5 ("Mist colour, distance", Vector) = (1,1,1,0)
        _FT ("Firelight colour", Vector) = (1,0.5,0.19,0)
        _F0 ("Fire 1: where, strength", Vector) = (0,0,0,0)
        _F1 ("Fire 2: where, strength", Vector) = (0,0,0,0)
        _F2 ("Fire 3: where, strength", Vector) = (0,0,0,0)
        _F3 ("Fire 4: where, strength", Vector) = (0,0,0,0)
        _F4 ("Fire 5: where, strength", Vector) = (0,0,0,0)
        _F5 ("Fire 6: where, strength", Vector) = (0,0,0,0)
        _Wind ("Wind in modelled leaves", Float) = 0
        _Cutoff ("Cut-out (leaves)", Range(0,1)) = 0.45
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
        #pragma multi_compile_local _ _CUT
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; float4 _BaseColor; float _BumpScale; float4 _P0, _P1, _P2, _P3, _P4, _P5, _F0, _F1, _F2, _F3, _F4, _F5, _FT; float _Cull, _Cutoff, _Wind;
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
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionWS += AwWind(o.positionWS, v.uv.y, _Wind, _Time.y);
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
                light += AwFires(w, n, _Time.y, _F0, _F1, _F2, _F3, _F4, _F5, _FT.rgb) * lerp(1.0, baked, 0.6) * ao;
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

            half4 frag (Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 flatN = SafeNormalize(i.normalWS) * (front ? 1.0 : -1.0);
                float4 tex = SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, i.uv, AwSoft(i.positionWS, GetCameraPositionWS(), _P5.w));
                #if defined(_CUT)
                clip(tex.a - _Cutoff);
                flatN = SafeNormalize(i.normalWS);      // a leaf is lit the same on both sides
                #endif
                float3 albedo = tex.rgb * _BaseColor.rgb * i.color.rgb;
                albedo = AwWeather(albedo, i.positionWS, flatN, _P0, _P1.rgb);
                float3 n = Bumped(flatN, i.positionWS, i.uv, _BumpScale);
                float3 c = Shine(albedo, n, flatN, i.positionWS, i.color.a * AwFoot(i.positionWS, flatN), 0.45, i.positionCS, 0.0);
                #if defined(_CUT)
                // the sun shines through leaves from behind
                Light S = GetMainLight();
                c += albedo * S.color * (_P4.w * i.color.a * AwCloud(i.positionWS, _Time.y, _P2) * (0.35 + 0.65 * saturate(-dot(flatN, S.direction))));
                #endif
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
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(v.positionOS.xyz); w += AwWind(w, v.uv.y, _Wind, _Time.y);
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(v.normalOS), _LightDirection)));
                o.uv = v.uv;
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                #if defined(_CUT)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff);
                #endif
                return 0;
            }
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
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert (Attributes v) { Varyings o; float3 w = TransformObjectToWorld(v.positionOS.xyz); w += AwWind(w, v.uv.y, _Wind, _Time.y); o.positionCS = TransformWorldToHClip(w); o.uv = v.uv; return o; }
            half frag (Varyings i) : SV_Target
            {
                #if defined(_CUT)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff);
                #endif
                return i.positionCS.z;
            }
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
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; };
            Varyings vert (Attributes v) { Varyings o; float3 w = TransformObjectToWorld(v.positionOS.xyz); w += AwWind(w, v.uv.y, _Wind, _Time.y); o.positionCS = TransformWorldToHClip(w); o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.uv = v.uv; return o; }
            half4 frag (Varyings i) : SV_Target
            {
                #if defined(_CUT)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff);
                #endif
                return half4(SafeNormalize(i.normalWS), 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
