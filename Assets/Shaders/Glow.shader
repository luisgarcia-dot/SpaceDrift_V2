Shader "Custom/SimpleGlowParticle"
{
    Properties
    {
        [HDR] _GlowColor ("Glow Color", Color) = (2, 0.2, 0.2, 1)
        _GlowIntensity ("Glow Intensity", Range(0, 10)) = 2.0
    }

    SubShader
    {
        // Cambiamos a Transparent para permitir el desvanecimiento
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }

        Pass
        {
            Name "SimpleGlowParticle"
            Tags { "LightMode"="UniversalForward" }

            // Activamos la mezcla transparente estándar y desactivamos escritura en profundidad
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _GlowColor;
                float _GlowIntensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR; // Recibe el color y el Alpha de la partícula
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float4 color : COLOR;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.color = IN.color; // Pasamos los datos de la partícula al fragmento
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Multiplicamos el brillo por el color de la partícula
                float3 finalColor = _GlowColor.rgb * _GlowIntensity * IN.color.rgb;
                
                // Multiplicamos el Alpha del material por el Alpha de la partícula
                float finalAlpha = _GlowColor.a * IN.color.a;

                return half4(finalColor, finalAlpha);
            }
            ENDHLSL
        }
    }
}
