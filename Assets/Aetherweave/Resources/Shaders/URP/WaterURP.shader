// The 3D Lodge's water under URP (made by RenderKit.Water). Three layers of ripple normals drift along _Flow so
// the lake visibly moves; a gentle swell lifts the surface; the scene behind is refracted (camera opaque texture)
// and fades to the deep colour with depth (camera depth texture); foam rings the walls, posts, islets and hulls;
// the sky cubemap (RenderKit.SetReflection, _AwSkyCube) is reflected with Fresnel; the sun or moon leaves a glint
// path; the main light's shadows darken it. Needs URP (Aetherweave > Graphics > Switch to URP).
Shader "Aetherweave/WaterURP"
{
    Properties
    {
        [MainTexture] _BaseMap ("Painted pattern", 2D) = "white" {}
        [MainColor] _BaseColor ("Pattern tint", Color) = (1,1,1,1)
        _Shallow ("Shallow colour", Color) = (0.28,0.7,0.66,1)
        _Deep ("Deep colour", Color) = (0.05,0.24,0.3,1)
        _NormalA ("Ripple normals", 2D) = "bump" {}
        _Foam ("Foam noise", 2D) = "black" {}
        _Flow ("Flow (world x, z in m/s)", Vector) = (0.06,0.14,0,0)
        _WaveScale ("Ripple size (m)", Float) = 6
        _Calm ("Calm (1 = still pool)", Range(0,1)) = 0
        _DepthFade ("Depth to full colour (m)", Float) = 2.2
        _FoamDist ("Shore foam width (m)", Float) = 0.45
        _Refract ("Refraction (0/1)", Float) = 1
        _Distort ("Refraction distortion", Float) = 0.03
        _Gloss ("Glint sharpness", Float) = 700
        _ReflectStrength ("Reflection", Range(0,1)) = 0.9
        _PatternStrength ("Painted pattern amount", Range(0,1)) = 0.3
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        LOD 300

        Pass
        {
            Name "WaterForward"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalA); SAMPLER(sampler_NormalA);
            TEXTURE2D(_Foam); SAMPLER(sampler_Foam);
            TEXTURECUBE(_AwSkyCube); SAMPLER(sampler_AwSkyCube);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor, _Shallow, _Deep;
                float4 _Flow;
                float _WaveScale, _Calm, _DepthFade, _FoamDist, _Refract, _Distort, _Gloss, _ReflectStrength, _PatternStrength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float t = _Time.y;
                // a slow swell (two crossing waves), flattened in still pools
                ws.y += (sin(ws.x * 0.31 + t * 0.85) + 0.8 * sin(ws.z * 0.23 - t * 0.65)) * 0.035 * (1.0 - _Calm);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half2 Ripple(float2 uv)
            {
                half4 n = SAMPLE_TEXTURE2D(_NormalA, sampler_NormalA, uv);
                return n.rg * 2.0 - 1.0;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 p = i.positionWS.xz / max(_WaveScale, 0.1);
                float2 f = _Flow.xy / max(_WaveScale, 0.1);
                // three ripple layers: the main current, a finer cross-chop, and a long slow swell
                half2 n1 = Ripple(p + f * t);
                half2 n2 = Ripple(p * 2.1 + float2(0.37, 0.11) + float2(f.y, -f.x) * t * 0.7);
                half2 n3 = Ripple(p * 0.33 - f * t * 0.45);
                half2 nxy = (n1 * 0.55 + n2 * 0.35 + n3 * 0.7) * lerp(1.0, 0.3, _Calm);
                half3 N = normalize(half3(nxy.x, 1.0, nxy.y));
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);

                // how deep the water is here: the scene's depth behind the surface minus the surface's own
                float2 suv = i.screenPos.xy / i.screenPos.w;
                float surfEye = i.screenPos.w;
                float sceneEye = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float depth = max(0.0, sceneEye - surfEye);
                half deepT = saturate(depth / max(_DepthFade, 0.01));

                // light
                Light L = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half shadow = lerp(0.45, 1.0, L.shadowAttenuation);
                half3 amb = SampleSH(N);
                half wrap = saturate(dot(half3(0, 1, 0), L.direction)) * 0.5 + 0.5;

                // the water's own colour (shallow to deep, with the painted tile showing through), lit
                half3 painted = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv + nxy * 0.03 + f * t * 0.5).rgb * _BaseColor.rgb;
                half3 body = lerp(_Shallow.rgb, _Deep.rgb, deepT);
                body = lerp(body, painted * lerp(1.0, 0.55, deepT), _PatternStrength);
                half3 bodyLit = body * (amb + L.color * wrap * shadow * 0.7);

                // what's under the surface, bent by the ripples and tinted by the water
                half3 col = bodyLit;
                half alpha = lerp(0.55, 0.96, deepT);
                if (_Refract > 0.5)
                {
                    float2 ruv = suv + nxy * _Distort * saturate(depth * 0.8);
                    float rEye = LinearEyeDepth(SampleSceneDepth(ruv), _ZBufferParams);
                    if (rEye < surfEye) ruv = suv;   // don't pull in things standing in front of the water
                    half3 under = SampleSceneColor(ruv) * lerp(half3(1, 1, 1), _Shallow.rgb * 1.6, 0.45);
                    col = lerp(under, bodyLit, saturate(deepT * 0.9 + 0.1));
                    alpha = 1.0;
                }

                // sky reflection (Fresnel) and the sun's glint path
                half NdotV = saturate(dot(N, V));
                half fres = 0.02 + 0.98 * pow(1.0 - NdotV, 5.0);
                float3 R = reflect(-V, N); R.y = abs(R.y);
                half3 sky = SAMPLE_TEXTURECUBE_LOD(_AwSkyCube, sampler_AwSkyCube, R, 1.0).rgb;
                col = lerp(col, sky * lerp(0.75, 1.0, shadow), saturate(fres * _ReflectStrength + 0.05));
                float3 H = normalize(L.direction + V);
                half nh = saturate(dot(N, H));
                col += L.color * (pow(nh, _Gloss) * 5.0 + pow(nh, _Gloss * 0.06) * 0.18) * L.shadowAttenuation;

                // foam where the water meets walls, posts and hulls
                half foamN = SAMPLE_TEXTURE2D(_Foam, sampler_Foam, i.positionWS.xz * 0.55 + f * t * 3.0 + nxy * 0.08).r;
                half edge = 1.0 - saturate(depth / max(_FoamDist, 0.01));
                half foam = smoothstep(0.42, 0.75, edge * (0.55 + foamN * 0.9));
                col = lerp(col, (amb + L.color * shadow) * 0.92, foam * 0.85);

                col = MixFog(col, i.fogFactor);
                alpha *= saturate(depth / 0.05);   // soft line where it meets the shore
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
