Shader "Custom/ToonJellyGreenBubbles"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        _Color ("Object Color", Color) = (0.15, 0.75, 0.45, 1)
        _ShadowColor ("Shadow Color", Color) = (0.05, 0.35, 0.2, 1)
        _OutlineColor ("Outline Color", Color) = (0, 0, 0, 1)
        _OutlineWidth ("Outline Width", Range(0.001, 0.05)) = 0.015
        _Steps ("Lighting Steps", Range(2,5)) = 3
        
        [Header(Global Jelly Settings)]
        _JellySpeed ("Jelly Speed", Float) = 5.0
        _JellyFrequency ("Jelly Frequency", Float) = 4.0
        _JellyAmplitude ("Jelly Amplitude", Range(0, 0.5)) = 0.08

        [Header(Green Transparency and Bubbles)]
        _GreenThreshold ("Green Sensitivity", Range(0.0, 1.0)) = 0.15
        _GreenSmoothness ("Green Smoothness", Range(0.01, 0.5)) = 0.1
        _GreenAlpha ("Green Transparency", Range(0.05, 1.0)) = 0.45
        _BubbleColor ("Bubble Color", Color) = (0.8, 1.0, 0.85, 1.0)
        _BubbleScale ("Bubble Density", Float) = 6.0
        _BubbleSpeed ("Bubble Rise Speed", Float) = 1.5
        _BubbleSize ("Bubble Size", Range(0.05, 0.45)) = 0.22
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _Color;
            float4 _ShadowColor;
            float4 _OutlineColor;
            float _OutlineWidth;
            float _Steps;
            float _JellySpeed;
            float _JellyFrequency;
            float _JellyAmplitude;
            float _GreenThreshold;
            float _GreenSmoothness;
            float _GreenAlpha;
            float4 _BubbleColor;
            float _BubbleScale;
            float _BubbleSpeed;
            float _BubbleSize;
        CBUFFER_END

        float3 ApplyGlobalJelly(float3 posOS)
        {
            float time = _Time.y * _JellySpeed;
            float waveX = sin(time + posOS.y * _JellyFrequency) * _JellyAmplitude;
            float waveY = cos(time * 1.1 + posOS.x * _JellyFrequency) * (_JellyAmplitude * 0.5);
            float waveZ = sin(time * 0.9 + posOS.y * _JellyFrequency) * _JellyAmplitude;
            return posOS + float3(waveX, waveY, waveZ);
        }

        float2 Hash22(float2 p)
        {
            p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
            return frac(sin(p) * 43758.5453);
        }

        float CalculateBubbles2D(float2 coord, bool riseY)
        {
            float2 bubbleUV = coord * _BubbleScale;
            if (riseY)
            {
                // Resta en Y para que las burbujas suban hacia arriba
                bubbleUV.y -= _Time.y * _BubbleSpeed;
            }

            float2 cellID = floor(bubbleUV);
            float2 cellLocal = frac(bubbleUV) - 0.5;
            float bubbles = 0.0;

            for (int y = -1; y <= 1; y++)
            {
                for (int x = -1; x <= 1; x++)
                {
                    float2 neighbor = float2(x, y);
                    float2 rnd = Hash22(cellID + neighbor);

                    float2 offset = (rnd - 0.5) * 0.65;
                    offset.x += sin(_Time.y * 2.0 + rnd.y * 6.28) * 0.1;

                    float dist = length(cellLocal - neighbor - offset);
                    float radius = _BubbleSize * (0.5 + 0.5 * rnd.x);

                    float circle = 1.0 - smoothstep(radius - 0.03, radius, dist);
                    float hole = 1.0 - smoothstep(radius * 0.4, radius * 0.5, dist);

                    bubbles = max(bubbles, circle - (hole * 0.4));
                }
            }
            return saturate(bubbles);
        }

        // Proyección Triplanar en Espacio Mundial (World Space)
        float CalculateBubblesTriplanarWS(float3 posWS, float3 normalWS)
        {
            float3 blend = abs(normalize(normalWS));
            blend = pow(blend, 4.0);
            blend /= (blend.x + blend.y + blend.z);

            // Ejes laterales en el mundo: Y siempre es la vertical (arriba)
            float bX = CalculateBubbles2D(posWS.zy, true);
            float bZ = CalculateBubbles2D(posWS.xy, true);
            // Superficies horizontales (arriba/abajo)
            float bY = CalculateBubbles2D(posWS.xz, false);

            return bX * blend.x + bY * blend.y + bZ * blend.z;
        }
        ENDHLSL

        // 1. PASE DE PROFUNDIDAD
        Pass
        {
            Name "DepthPrepass"
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 jellyPos = ApplyGlobalJelly(IN.positionOS.xyz);
                OUT.positionHCS = TransformObjectToHClip(jellyPos);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        // 2. OUTLINE PASS
        Pass
        {
            Name "Outline"
            Cull Front
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 jellyPos = ApplyGlobalJelly(IN.positionOS.xyz);
                float3 position = jellyPos + IN.normalOS * _OutlineWidth;
                OUT.positionHCS = TransformObjectToHClip(position);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }

        // 3. TOON + TRANSPARENCY + BUBBLES PASS
        Pass
        {
            Name "Toon"
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 jellyPos = ApplyGlobalJelly(IN.positionOS.xyz);
                VertexPositionInputs pos = GetVertexPositionInputs(jellyPos);

                OUT.positionHCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 normal = normalize(IN.normalWS);
                Light mainLight = GetMainLight();

                float NdotL = saturate(dot(normal, mainLight.direction));
                float toon = floor(NdotL * _Steps) / (_Steps - 1);
                float3 lighting = lerp(_ShadowColor.rgb, _Color.rgb, saturate(toon));

                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);

                half4 albedo = tex * _Color;
                float greenDominance = albedo.g - max(albedo.r, albedo.b);
                float greenMask = smoothstep(_GreenThreshold, _GreenThreshold + _GreenSmoothness, greenDominance);

                // Usamos positionWS y normalWS para que siempre suban hacia arriba en el mundo
                float bubbleMask = CalculateBubblesTriplanarWS(IN.positionWS, normal) * greenMask;

                float3 baseColor = tex.rgb * lighting;
                float3 finalColor = lerp(baseColor, _BubbleColor.rgb, bubbleMask * _BubbleColor.a);

                float targetAlpha = lerp(1.0, _GreenAlpha, greenMask);
                targetAlpha = max(targetAlpha, bubbleMask * 0.85);

                return half4(finalColor, albedo.a * targetAlpha);
            }
            ENDHLSL
        }
    }
}
