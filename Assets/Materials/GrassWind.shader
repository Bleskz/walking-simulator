Shader "Custom/URP/GrassWind"
{
    Properties
    {
        _MainTex ("Textura de Hierba (con alpha)", 2D) = "white" {}
        _ColorBase ("Color Base (raiz)", Color) = (0.05, 0.25, 0.02, 1)
        _ColorPunta ("Color Punta", Color) = (0.25, 0.55, 0.08, 1)
        _AlphaCutoff ("Corte de Transparencia", Range(0, 1)) = 0.3
        _VientoVelocidad ("Velocidad del Viento", Float) = 1.5
        _VientoFuerza ("Fuerza del Viento", Float) = 0.12
        _VientoTurbulencia ("Turbulencia", Float) = 1.0
    }

    SubShader
    {
        // Tags necesarios para URP con transparencia tipo "cutout"
        Tags
        {
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
            "RenderPipeline" = "UniversalPipeline"
        }

        // Cull Off hace que la hierba se vea desde los dos lados
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_instancing  // Activa el soporte de GPU Instancing

            // Includes del pipeline URP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // --- Estructura de datos de entrada (por vértice) ---
            struct Atributos
            {
                float4 posicion : POSITION;  // Posición del vértice
                float2 uv       : TEXCOORD0; // Coordenadas de textura
                float3 normal   : NORMAL;    // Normal del vértice
                UNITY_VERTEX_INPUT_INSTANCE_ID // Necesario para GPU Instancing
            };

            // --- Estructura de datos de salida (hacia el fragmento) ---
            struct Variantes
            {
                float4 posicionClip  : SV_POSITION;
                float2 uv            : TEXCOORD0;
                float3 normalMundo   : TEXCOORD1;
                float3 posicionMundo : TEXCOORD2;
                float  altura        : TEXCOORD3; // Qué tan arriba está el vértice (0=base, 1=punta)
            };

            // --- Texturas y variables del material ---
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4  _ColorBase;
                half4  _ColorPunta;
                half   _AlphaCutoff;
                float  _VientoVelocidad;
                float  _VientoFuerza;
                float  _VientoTurbulencia;
            CBUFFER_END

            // --- Vertex Shader: calcula la posición con viento ---
            Variantes vert(Atributos entrada)
            {
                Variantes salida;

                // Configuración necesaria para que funcione GPU Instancing
                UNITY_SETUP_INSTANCE_ID(entrada);

                // UV.y va de 0 (base de la hoja) a 1 (punta)
                // Usamos esto para que la base no se mueva y la punta sí
                float altura = entrada.uv.y;

                // Tiempo animado para el viento
                float t = _Time.y * _VientoVelocidad;

                // Ola principal: movimiento suave de lado a lado
                float ola1 = sin(t + entrada.posicion.x * 0.8 * _VientoTurbulencia)
                           * _VientoFuerza;

                // Ola secundaria: movimiento en profundidad, más sutil
                float ola2 = sin(t * 0.7 + entrada.posicion.z * 0.8 * _VientoTurbulencia)
                           * _VientoFuerza * 0.6;

                // Ola terciaria: pequeña vibración rápida para naturalidad
                float ola3 = sin(t * 2.3 + entrada.posicion.x * 2.0)
                           * _VientoFuerza * 0.15;

                // Aplicamos el viento, escalado por la altura (base fija, punta libre)
                float4 posConViento = entrada.posicion;
                posConViento.x += (ola1 + ola3) * altura;
                posConViento.z += ola2 * altura;

                // Convertimos al espacio de clip (pantalla)
                salida.posicionClip  = TransformObjectToHClip(posConViento.xyz);
                salida.uv            = TRANSFORM_TEX(entrada.uv, _MainTex);
                salida.normalMundo   = TransformObjectToWorldNormal(entrada.normal);
                salida.posicionMundo = TransformObjectToWorld(posConViento.xyz);
                salida.altura        = altura;

                return salida;
            }

            // --- Fragment Shader: calcula el color final del píxel ---
            half4 frag(Variantes entrada) : SV_Target
            {
                // Muestreamos la textura de hierba
                half4 textura = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, entrada.uv);

                // Eliminamos los píxeles muy transparentes (forma la silueta de la hoja)
                clip(textura.a - _AlphaCutoff);

                // Mezclamos el color de la raíz con el color de la punta según la altura
                // Esto da un degradado verde oscuro (abajo) → verde claro (arriba)
                half4 colorHierba = lerp(_ColorBase, _ColorPunta, entrada.altura);
                colorHierba *= textura; // Combinamos con la textura

                // Obtenemos la luz principal de la escena (sol/directional light)
                Light luzPrincipal = GetMainLight(TransformWorldToShadowCoord(entrada.posicionMundo));

                // Calculamos iluminación difusa (cuánto le da el sol a esa cara)
                float difusa = saturate(dot(normalize(entrada.normalMundo), luzPrincipal.direction));

                // Mezclamos luz directa con luz ambiental mínima (para que no quede negro)
                float iluminacion = difusa * 0.7 + 0.3;

                colorHierba.rgb *= luzPrincipal.color * iluminacion * luzPrincipal.shadowAttenuation;

                return colorHierba;
            }
            ENDHLSL
        }
    }

    // Si el shader falla, Unity usa el shader de error por defecto
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
