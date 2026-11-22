Shader "IntoTheVoid/World Space Tiled Lit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [Normal] _NormalMap ("Normal Map", 2D) = "bump" {}
        [Toggle(_NORMALMAP)] _EnableNormalMap ("Enable Normal Map", Float) = 0
        [MainColor] _BaseColor ("Base Color", Color) = (1,1,1,1)
        _Tiling ("Texture Scale (World Units)", Float) = 1
        _Rotation ("Texture Rotation", Range(0,360)) = 0
        _BlendSharpness ("Projection Blend Sharpness", Range(1,16)) = 4
        _NormalStrength ("Normal Strength", Range(0,2)) = 0.7
        _Smoothness ("Smoothness", Range(0,1)) = 0.35
        _Metallic ("Metallic", Range(0,1)) = 0
        _OcclusionStrength ("Occlusion Strength", Range(0,1)) = 1
        _AmbientStrength ("Ambient Light Strength", Range(0,2)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            Blend One Zero

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local_fragment _NORMALMAP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ _MIXED_LIGHTING_SUBTRACTIVE
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _NormalMap_ST;
                half4 _BaseColor;
                half _Tiling;
                half _Rotation;
                half _BlendSharpness;
                half _NormalStrength;
                half _Smoothness;
                half _Metallic;
                half _OcclusionStrength;
                half _AmbientStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 staticLightmapUV : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 3);
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            half3 SampleTriplanar(float3 positionWS, half3 normalWS)
            {
                float3 coordinates = positionWS / max(_Tiling, 0.0001);
                half sine = sin(radians(_Rotation));
                half cosine = cos(radians(_Rotation));

                half3 weights = pow(abs(normalWS), _BlendSharpness);
                weights /= max(weights.x + weights.y + weights.z, 0.0001);

                float2 xUV = coordinates.zy;
                float2 yUV = coordinates.xz;
                float2 zUV = coordinates.xy;
                xUV = float2(xUV.x * cosine - xUV.y * sine, xUV.x * sine + xUV.y * cosine);
                yUV = float2(yUV.x * cosine - yUV.y * sine, yUV.x * sine + yUV.y * cosine);
                zUV = float2(zUV.x * cosine - zUV.y * sine, zUV.x * sine + zUV.y * cosine);

                half3 xProjection = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, xUV).rgb;
                half3 yProjection = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, yUV).rgb;
                half3 zProjection = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, zUV).rgb;

                return xProjection * weights.x + yProjection * weights.y + zProjection * weights.z;
            }

            half3 SampleTriplanarNormal(float3 positionWS, half3 normalWS)
            {
                float3 coordinates = positionWS / max(_Tiling, 0.0001);
                half sine = sin(radians(_Rotation));
                half cosine = cos(radians(_Rotation));

                half3 weights = pow(abs(normalWS), _BlendSharpness);
                weights /= max(weights.x + weights.y + weights.z, 0.0001);

                float2 xUV = coordinates.zy;
                float2 yUV = coordinates.xz;
                float2 zUV = coordinates.xy;
                xUV = float2(xUV.x * cosine - xUV.y * sine, xUV.x * sine + xUV.y * cosine);
                yUV = float2(yUV.x * cosine - yUV.y * sine, yUV.x * sine + yUV.y * cosine);
                zUV = float2(zUV.x * cosine - zUV.y * sine, zUV.x * sine + zUV.y * cosine);

                half3 xNormal = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, xUV), _NormalStrength);
                half3 yNormal = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, yUV), _NormalStrength);
                half3 zNormal = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, zUV), _NormalStrength);

                half3 xWorldNormal = half3(xNormal.z, xNormal.y, xNormal.x);
                half3 yWorldNormal = half3(yNormal.x, yNormal.z, yNormal.y);
                half3 zWorldNormal = zNormal;
                return normalize(xWorldNormal * weights.x + yWorldNormal * weights.y + zWorldNormal * weights.z);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                ZERO_INITIALIZE(Varyings, output);
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.normalWS = NormalizeNormalPerVertex(normalInputs.normalWS);
                output.fogFactor = ComputeFogFactor(positionInputs.positionCS.z);

                OUTPUT_LIGHTMAP_UV(input.staticLightmapUV, unity_LightmapST, output.staticLightmapUV);
#if defined(OUTPUT_SH)
                OUTPUT_SH(output.normalWS, output.vertexSH);
#elif !defined(LIGHTMAP_ON)
                output.vertexSH = SampleSH(output.normalWS);
#endif
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half3 normalWS = NormalizeNormalPerPixel(input.normalWS);
#if defined(_NORMALMAP)
                normalWS = SampleTriplanarNormal(input.positionWS, normalWS);
#endif
                half3 albedo = SampleTriplanar(input.positionWS, normalWS) * _BaseColor.rgb;

                InputData lightingInput = (InputData)0;
                lightingInput.positionWS = input.positionWS;
                lightingInput.positionCS = input.positionCS;
                lightingInput.normalWS = normalWS;
                lightingInput.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                lightingInput.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                lightingInput.fogCoord = input.fogFactor;
                lightingInput.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
#if defined(LIGHTMAP_ON)
                lightingInput.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.vertexSH, normalWS);
                lightingInput.shadowMask = SAMPLE_SHADOWMASK(input.staticLightmapUV);
#else
                lightingInput.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.vertexSH, normalWS) * _AmbientStrength;
                lightingInput.shadowMask = half4(1, 1, 1, 1);
#endif

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.alpha = 1;
                surface.metallic = _Metallic;
                surface.smoothness = _Smoothness;
                surface.occlusion = _OcclusionStrength;

                half4 color = UniversalFragmentPBR(lightingInput, surface);
                color.rgb = MixFog(color.rgb, input.fogFactor);
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vertMeta
            #pragma fragment fragMeta

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _NormalMap_ST;
                half4 _BaseColor;
                half _Tiling;
                half _Rotation;
                half _BlendSharpness;
                half _NormalStrength;
                half _Smoothness;
                half _Metallic;
                half _OcclusionStrength;
                half _AmbientStrength;
            CBUFFER_END

            struct MetaAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                float2 uv2 : TEXCOORD2;
            };

            struct MetaVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
            };

            half3 SampleTriplanar(float3 positionWS, half3 normalWS)
            {
                float3 coordinates = positionWS / max(_Tiling, 0.0001);
                half sine = sin(radians(_Rotation));
                half cosine = cos(radians(_Rotation));

                half3 weights = pow(abs(normalWS), _BlendSharpness);
                weights /= max(weights.x + weights.y + weights.z, 0.0001);

                float2 xUV = coordinates.zy;
                float2 yUV = coordinates.xz;
                float2 zUV = coordinates.xy;
                xUV = float2(xUV.x * cosine - xUV.y * sine, xUV.x * sine + xUV.y * cosine);
                yUV = float2(yUV.x * cosine - yUV.y * sine, yUV.x * sine + yUV.y * cosine);
                zUV = float2(zUV.x * cosine - zUV.y * sine, zUV.x * sine + zUV.y * cosine);

                half3 xProjection = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, xUV).rgb;
                half3 yProjection = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, yUV).rgb;
                half3 zProjection = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, zUV).rgb;

                return xProjection * weights.x + yProjection * weights.y + zProjection * weights.z;
            }

            MetaVaryings vertMeta(MetaAttributes input)
            {
                MetaVaryings output;
                output.positionCS = MetaVertexPosition(input.positionOS, input.uv1, input.uv2, unity_LightmapST, unity_DynamicLightmapST);
                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionWS = positionInputs.positionWS;
                output.normalWS = GetVertexNormalInputs(input.normalOS).normalWS;
                return output;
            }

            half4 fragMeta(MetaVaryings input) : SV_Target
            {
                half3 normalWS = normalize(input.normalWS);
                MetaInput meta = (MetaInput)0;
                meta.Albedo = SampleTriplanar(input.positionWS, normalWS) * _BaseColor.rgb;
                meta.Emission = half3(0, 0, 0);
                return MetaFragment(meta);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
