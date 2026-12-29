Shader "Game/StylizedLit"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (0.75, 0.62, 0.48, 1)
        _LowColor("Low Tint (near ground)", Color) = (0.8, 0.75, 0.75, 1)
        _LowHeight("Low Tint Height", Float) = 2
        _TopColor("Top Cover Color", Color) = (0.42, 0.47, 0.27, 1)
        _TopAmount("Top Cover Amount", Range(0, 1)) = 0
        _BlotchScale("Paint Blotch Scale", Float) = 0.6
        _BlotchStrength("Paint Blotch Strength", Range(0, 1)) = 0.12
        _TileSize("Floor Tile Size (0 = off)", Float) = 0
        _TileContrast("Floor Tile Contrast", Range(0, 1)) = 0.12
        _Gloss("Gloss", Range(0, 1)) = 0
        [HDR] _EmissionColor("Emission", Color) = (0, 0, 0, 0)
        _Fade("Fade", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _LowColor, _TopColor, _EmissionColor;
            float _LowHeight, _BlotchScale, _TileSize;
            half _TopAmount, _BlotchStrength, _TileContrast, _Gloss, _Fade;
        CBUFFER_END

        void DitherFade(float4 positionCS)
        {
            clip(_Fade - InterleavedGradientNoise(positionCS.xy, 0) * 0.998 - 0.001);
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fog : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float Hash(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1137, 0.1379)); // Different per axis, or the pattern mirrors.
                p += dot(p, p.yzx + 19.19);
                return frac((p.x + p.y) * p.z);
            }

            float Noise(float3 x)
            {
                float3 i = floor(x), f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1,0,0)), f.x), lerp(Hash(i + float3(0,1,0)), Hash(i + float3(1,1,0)), f.x), f.y),
                    lerp(lerp(Hash(i + float3(0,0,1)), Hash(i + float3(1,0,1)), f.x), lerp(Hash(i + float3(0,1,1)), Hash(i + float3(1,1,1)), f.x), f.y), f.z);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half3 Surface(float3 p, half3 n)
            {
                half3 color = _BaseColor.rgb;
                if (_TileSize > 0 && n.y > 0.7)
                {
                    float2 uv = p.xz / _TileSize;
                    float2 cell = floor(uv);
                    float checker = fmod(abs(cell.x + cell.y), 2.0) * 2.0 - 1.0;
                    float variation = Hash(float3(cell, 3.7)) * 2.0 - 1.0;
                    color *= 1.0 + _TileContrast * (checker * 0.75 + variation * 0.45);
                    float2 edge = abs(frac(uv) - 0.5);
                    float grout = smoothstep(0.482, 0.496, max(edge.x, edge.y));
                    color *= 1.0 - grout * 0.22;
                }
                float blotch = Noise(p * _BlotchScale) * 0.65 + Noise(p * _BlotchScale * 3.1) * 0.35;
                color *= 1.0 + (blotch - 0.5) * 2.0 * _BlotchStrength;
                color *= lerp(_LowColor.rgb, 1.0, saturate(p.y / max(_LowHeight, 0.01)));
                float cover = smoothstep(0.45, 0.75, n.y + (blotch - 0.5) * 0.9) * smoothstep(1.0 - _TopAmount, 1.25 - _TopAmount, blotch + 0.25);
                return lerp(color, _TopColor.rgb * (0.8 + blotch * 0.4), cover * step(0.001, _TopAmount));
            }

            half3 LightContribution(Light light, half3 n, half3 view, half3 albedo)
            {
                // Narrow soft ramp: broad flat lit and shaded shapes.
                half ramp = smoothstep(0.0, 0.45, dot(n, light.direction));
                half attenuation = light.distanceAttenuation * light.shadowAttenuation;
                half3 lit = albedo * light.color * ramp * attenuation;
                half highlight = pow(saturate(dot(n, normalize(light.direction + view))), 40.0) * _Gloss;
                return lit + light.color * highlight * attenuation * ramp;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                DitherFade(i.positionCS);
                half3 n = normalize(i.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 albedo = Surface(i.positionWS, n);
                float2 screenUV = GetNormalizedScreenSpaceUV(i.positionCS);
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(screenUV);

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                float4 shadowCoord = ComputeScreenPos(TransformWorldToHClip(i.positionWS));
                #else
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                #endif
                Light sun = GetMainLight(shadowCoord, i.positionWS, half4(1, 1, 1, 1));
                half3 color = albedo * SampleSH(n) * ao.indirectAmbientOcclusion;
                color += LightContribution(sun, n, view, albedo) * ao.directAmbientOcclusion;

                #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = screenUV;
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    color += LightContribution(GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1)), n, view, albedo);
                LIGHT_LOOP_END
                #endif

                color += _EmissionColor.rgb;
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };

            float4 Vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 direction = normalize(_LightPosition - positionWS);
                #else
                float3 direction = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, TransformObjectToWorldNormal(v.normalOS), direction));
                return ApplyShadowClamping(positionCS);
            }
            half4 Frag() : SV_Target { return 0; } // Faded walls keep their shadow.
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformObjectToHClip(v.positionOS.xyz); }
            half Frag(float4 positionCS : SV_POSITION) : SV_Target { DitherFade(positionCS); return positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { DitherFade(i.positionCS); return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
