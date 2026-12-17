Shader "Custom/ToonJellyGreenBubbles"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        _Color ("Object Color", Color) = (1,1,1,1)
        _ShadowColor ("Shadow Color", Color) = (0.3,0.3,0.3,1)
        _OutlineColor ("Outline Color", Color) = (0,0,0,1)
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
        _BubbleScale ("Bubble Density", Float) = 12.0
        _BubbleSpeed ("Bubble Rise Speed", Float) = 1.5
        _BubbleSize ("Bubble Size", Range(0.05, 0.45)) = 0.22
    }

    SubShader
    {
        // Cambiamos a Transparent para permitir la opacidad en las zonas verdes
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

        // Gelatina aplicada a TODO el objeto
        float3 ApplyGlobalJelly(float3 posOS)
        {
            float time = _Time.y * _JellySpeed;
            float waveX = sin(time + posOS.y * _JellyFrequency) * _JellyAmplitude;
            float waveY = cos(time * 1.1 + posOS.x * _JellyFrequency) * (_JellyAmplitude * 0.5);
            float waveZ = sin(time * 0.9 + posOS.y * _JellyFrequency) * _JellyAmplitude;

            return posOS + float3(waveX, waveY, waveZ);
        }

        // Ruido pseudoaleatorio para las burbujas
        float2 Hash22(float2 p)
        {
            p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
            return frac(sin(p) * 43758.5453);
        }

        // Generador procedural de burbujas tipo Toon subiendo
        float CalculateBubbles(float2 uv)
        {
            // Desplazamos las coordenadas hacia arriba con el tiempo
            float2 bubbleUV = uv * _BubbleScale;
            bubbleUV.y -= _Time.y * _BubbleSpeed;

            float2 cellID = floor(bubbleUV);
            float2 cellLocal = frac(bubbleUV) - 0.5;

            float bubbles = 0.0;

            // Revisamos la celda actual y las vecinas para evitar cortes en los bordes
            for (int y = -1; y <= 1; y++)
            {
                for (int x = -1; x <= 1; x++)
                {
                    float2 neighbor = float2(x, y);
                    float2 rnd = Hash22(cellID + neighbor);
                    
                    // Posición aleatoria dentro de la celda + ligero bamboleo horizontal
                    float2 offset = (rnd - 0.5) * 0.65;
                    offset.x += sin(_Time.y * 2.0 + rnd.y * 6.28) * 0.1;

                    float dist = length(cellLocal - neighbor - offset);
                    // Tamaño ligeramente variado por burbuja
                    float radius = _BubbleSize * (0.5 + 0.5 * rnd.x);

                    // Borde duro estilo Toon para la burbuja
                    float circle = 1.0 - smoothstep(radius - 0.03, radius, dist);
                    // Brillo interior opcional para que parezca esfera
                    float hole = 1.0 - smoothstep(radius * 0.4, radius * 0.5, dist);
                    
                    bubbles = max(bubbles, circle - (hole * 0.4));
                }
            }
            return saturate(bubbles);
        }
        ENDHLSL

        // 1. PASE DE PROFUNDIDAD (Evita que las partes transparentes se solapen mal entre sí)
        Pass
        {
            Name "DepthPrepass"
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionHCS : SV_POSITION; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 jellyPos = ApplyGlobalJelly(IN.positionOS.xyz);
                OUT.positionHCS = TransformObjectToHClip(jellyPos);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target { return 0; }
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
                
                // Detectar máscara verde por píxel
                float greenDominance = tex.g - max(tex.r, tex.b);
                float greenMask = smoothstep(_GreenThreshold, _GreenThreshold + _GreenSmoothness, greenDominance);

                // Calcular burbujas y limitarlas solo a la zona verde
                float bubbleMask = CalculateBubbles(IN.uv) * greenMask;

                // Color base iluminado
                float3 baseColor = tex.rgb * lighting;
                // Mezclamos el color base con el brillo de las burbujas
                float3 finalColor = lerp(baseColor, _BubbleColor.rgb, bubbleMask * _BubbleColor.a);

                // Transparencia: opaco (1.0) en zonas normales, _GreenAlpha en zonas verdes
                // Las burbujas son un poco más opacas que la gelatina para destacar
                float targetAlpha = lerp(1.0, _GreenAlpha, greenMask);
                targetAlpha = max(targetAlpha, bubbleMask * 0.85);

                return half4(finalColor, tex.a * _Color.a * targetAlpha);
            }
            ENDHLSL
        }
    }
}
