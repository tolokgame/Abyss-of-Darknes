Shader "Abyss/Flashlight Note"
{
    Properties
    {
        _MainTex ("Font Atlas", 2D) = "white" {}
        _FaceColor ("Face Color", Color) = (1, 1, 1, 1)
        _FaceDilate ("Face Dilate", Range(-1, 1)) = 0
        _OutlineColor ("Outline Color", Color) = (0, 0, 0, 1)
        _OutlineWidth ("Outline Width", Range(0, 1)) = 0
        _OutlineSoftness ("Outline Softness", Range(0, 1)) = 0
        _WeightNormal ("Normal Weight", Float) = 0
        _WeightBold ("Bold Weight", Float) = 0.5
        _ScaleRatioA ("Scale Ratio A", Float) = 1
        _ScaleRatioB ("Scale Ratio B", Float) = 1
        _ScaleRatioC ("Scale Ratio C", Float) = 1
        _GradientScale ("Gradient Scale", Float) = 5
        _TextureWidth ("Texture Width", Float) = 512
        _TextureHeight ("Texture Height", Float) = 512
        _ScaleX ("Scale X", Float) = 1
        _ScaleY ("Scale Y", Float) = 1
        _PerspectiveFilter ("Perspective Correction", Range(0, 1)) = 0.875
        _Sharpness ("Sharpness", Float) = 0
        _ShaderFlags ("Flags", Float) = 0
        _VertexOffsetX ("Vertex Offset X", Float) = 0
        _VertexOffsetY ("Vertex Offset Y", Float) = 0
        [HideInInspector] _NoteFlashlightCount ("Flashlight Count", Float) = 0
        [HideInInspector] _NoteVisibleColor ("Visible Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _NoteBeamSoftness ("Beam Softness", Float) = 1
        [HideInInspector] _NoteRevealEnabled ("Reveal Enabled", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "FlashlightNote"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _FaceColor;
                half4 _OutlineColor;
                half4 _NoteVisibleColor;
                float _FaceDilate;
                float _OutlineWidth;
                float _OutlineSoftness;
                float _WeightNormal;
                float _WeightBold;
                float _ScaleRatioA;
                float _Sharpness;
                float _VertexOffsetX;
                float _VertexOffsetY;
                float _NoteBeamSoftness;
                float _NoteRevealEnabled;
                float _NoteFlashlightCount;
                float4 _NoteFlashlightPositions[8];
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float4 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float weight : TEXCOORD3;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                input.positionOS.xy += float2(_VertexOffsetX, _VertexOffsetY);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv.xy;
                output.color = input.color;
                float bold = step(input.uv.w, 0.0);
                output.weight = (lerp(_WeightNormal, _WeightBold, bold) * 0.25 + _FaceDilate) * _ScaleRatioA * 0.5;
                return output;
            }

            half FlashlightVisibility(uint lightIndex, float3 positionWS, half3 normalWS)
            {
                #if USE_CLUSTER_LIGHT_LOOP
                    int dataIndex = lightIndex;
                #else
                    int dataIndex = GetPerObjectLightIndex(lightIndex);
                #endif

                // Match registered flashlights to URP's current per-camera light indices.
                // Other spotlights and ambient lighting must not reveal hidden notes.
                #if USE_STRUCTURED_BUFFER_FOR_LIGHT_DATA
                    float4 lightPosition = _AdditionalLightsBuffer[dataIndex].position;
                #else
                    float4 lightPosition = _AdditionalLightsPosition[dataIndex];
                #endif

                if (lightPosition.w == 0.0)
                    return 0.0h;

                for (int i = 0; i < _NoteFlashlightCount; i++)
                {
                    float3 difference = lightPosition.xyz - _NoteFlashlightPositions[i].xyz;
                    if (dot(difference, difference) > 0.000001)
                        continue;

                    Light light = GetAdditionalLight(lightIndex, positionWS, half4(1, 1, 1, 1));
                    if (dot(normalWS, light.direction) <= 0.0h)
                        return 0.0h;

                    float3 offset = lightPosition.xyz - positionWS;
                    // Remove inverse-square dimming while retaining URP's cone and range fade.
                    float beam = saturate(light.distanceAttenuation * dot(offset, offset));
                    beam = smoothstep(0.0, max(_NoteBeamSoftness, 0.0001), beam);
                    return beam * light.shadowAttenuation;
                }

                return 0.0h;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float distance = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                float smoothing = max(fwidth(distance) / max(1.0 + _Sharpness, 0.01), 0.0001);
                smoothing += _OutlineSoftness * _ScaleRatioA * 0.5;
                float threshold = 0.5 - input.weight;
                float outline = _OutlineWidth * _ScaleRatioA * 0.5;
                half face = smoothstep(threshold + outline - smoothing, threshold + outline + smoothing, distance);
                half coverage = smoothstep(threshold - outline - smoothing, threshold - outline + smoothing, distance);
                clip(coverage - 0.0001);
                half4 outlineColor = _OutlineColor;
                outlineColor.a *= input.color.a;
                half4 color = lerp(outlineColor, _FaceColor * input.color, outline > 0.0 ? face : 1.0);
                color *= _NoteVisibleColor;
                color.a *= coverage;

                // The material stays readable while placing notes in the Editor.
                // The component enables the reveal mask in Awake, including when it starts disabled.
                if (_NoteRevealEnabled < 0.5)
                {
                    color.rgb *= color.a;
                    return color;
                }

                if (_NoteFlashlightCount < 0.5)
                    return half4(0, 0, 0, 0);

                half visibility = 0;
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                half3 normalWS = normalize(input.normalWS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    visibility = max(visibility, FlashlightVisibility(lightIndex, input.positionWS, normalWS));
                LIGHT_LOOP_END

                color.a *= visibility;
                color.rgb *= color.a;
                return color;
            }
            ENDHLSL
        }
    }
}
