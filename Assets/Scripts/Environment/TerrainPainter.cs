// TerrainPainter.cs
// Script de editor para pintar automáticamente el Terrain según la pendiente del terreno.
// Se ejecuta desde el menú Tools > Paint Terrain de Unity.
// IMPORTANTE: Este script solo funciona en el Editor, no en el juego final.

#if UNITY_EDITOR

using UnityEngine;
using UnityEditor;

namespace WalkingSimulator.Environment
{
    public class TerrainPainter : MonoBehaviour
    {
        // ─────────────────────────────────────────────
        // Configuración de ángulos de transición
        // ─────────────────────────────────────────────

        [Header("Ángulos de Transición (grados)")]

        [SerializeField]
        [Tooltip("Hasta este ángulo se pinta hierba (Capa 0)")]
        public float grassMaxAngle = 15f;

        [SerializeField]
        [Tooltip("Desde grassMaxAngle hasta este ángulo se pinta tierra (Capa 1)")]
        public float dirtMaxAngle = 35f;

        // Por encima de dirtMaxAngle se pinta roca (Capa 2)

        [Header("Suavizado de Transiciones")]

        [SerializeField]
        [Tooltip("Cuántos grados dura la mezcla entre hierba y tierra")]
        public float grassToDirtBlend = 5f;

        [SerializeField]
        [Tooltip("Cuántos grados dura la mezcla entre tierra y roca")]
        public float dirtToRockBlend = 5f;

        // ─────────────────────────────────────────────
        // Método principal: se llama desde el menú de Unity
        // ─────────────────────────────────────────────

        /// <summary>
        /// Pinta el Terrain seleccionado en la escena según la pendiente de cada punto.
        /// Acceder desde: Tools > Paint Terrain
        /// </summary>
        [MenuItem("Tools/Paint Terrain")]
        public static void PaintTerrainFromMenu()
        {
            // Busca el Terrain activo en la escena
            Terrain terrain = FindObjectOfType<Terrain>();

            if (terrain == null)
            {
                Debug.LogError("[TerrainPainter] No se encontró ningún Terrain en la escena. " +
                               "Asegurate de tener un GameObject con componente Terrain.");
                EditorUtility.DisplayDialog("Error", "No se encontró ningún Terrain en la escena.", "OK");
                return;
            }

            // Verifica que el terrain tenga al menos 3 capas de textura asignadas
            TerrainData terrainData = terrain.terrainData;
            if (terrainData.terrainLayers == null || terrainData.terrainLayers.Length < 3)
            {
                Debug.LogError("[TerrainPainter] El Terrain necesita al menos 3 capas de textura (Terrain Layers). " +
                               "Agregalas desde el componente Terrain > Paint Texture antes de correr este script.");
                EditorUtility.DisplayDialog(
                    "Faltan capas de textura",
                    "El Terrain necesita 3 capas de textura:\n" +
                    "  Capa 0: Hierba\n" +
                    "  Capa 1: Tierra\n" +
                    "  Capa 2: Roca\n\n" +
                    "Agregálas desde Terrain > Paint Texture antes de continuar.",
                    "OK"
                );
                return;
            }

            // Lee los valores configurables del componente si existe en escena,
            // o usa los valores por defecto si no hay instancia.
            TerrainPainter painter = FindObjectOfType<TerrainPainter>();
            float grassMax   = painter != null ? painter.grassMaxAngle    : 15f;
            float dirtMax    = painter != null ? painter.dirtMaxAngle     : 35f;
            float blendGrass = painter != null ? painter.grassToDirtBlend : 5f;
            float blendDirt  = painter != null ? painter.dirtToRockBlend  : 5f;

            // Ejecuta el pintado con los parámetros obtenidos
            PaintTerrain(terrainData, grassMax, dirtMax, blendGrass, blendDirt);

            Debug.Log("[TerrainPainter] ¡Terrain pintado con éxito!");
        }

        // ─────────────────────────────────────────────
        // Lógica de pintado
        // ─────────────────────────────────────────────

        /// <summary>
        /// Recorre cada punto del alphamap del terreno, calcula la pendiente
        /// con GetSteepness() y asigna pesos a cada capa de textura.
        /// </summary>
        private static void PaintTerrain(
            TerrainData data,
            float grassMax,
            float dirtMax,
            float blendGrass,
            float blendDirt)
        {
            // Resolución del alphamap (cuántos puntos de textura tiene el terrain)
            int alphaWidth  = data.alphamapWidth;
            int alphaHeight = data.alphamapHeight;
            int layerCount  = data.terrainLayers.Length;

            // Array 3D: [y, x, capa] — así lo espera Unity
            float[,,] alphaMaps = new float[alphaHeight, alphaWidth, layerCount];

            // Barra de progreso en el editor para terrains grandes
            int total = alphaWidth * alphaHeight;
            int processed = 0;

            for (int y = 0; y < alphaHeight; y++)
            {
                for (int x = 0; x < alphaWidth; x++)
                {
                    // Muestra progreso cada 5000 puntos para no bloquear el editor
                    if (processed % 5000 == 0)
                    {
                        float progress = (float)processed / total;
                        EditorUtility.DisplayProgressBar(
                            "Pintando Terrain...",
                            $"Procesando punto {processed}/{total}",
                            progress
                        );
                    }

                    // Convierte coordenadas del alphamap a coordenadas normalizadas (0-1)
                    // para poder consultar la pendiente en ese punto
                    float normalX = (float)x / (alphaWidth  - 1);
                    float normalY = (float)y / (alphaHeight - 1);

                    // GetSteepness devuelve la inclinación en grados en ese punto del terrain
                    float steepness = data.GetSteepness(normalX, normalY);

                    // Calcula el peso de cada capa según la pendiente con transiciones suaves
                    float grassWeight = 0f;
                    float dirtWeight  = 0f;
                    float rockWeight  = 0f;

                    CalculateWeights(
                        steepness,
                        grassMax, dirtMax,
                        blendGrass, blendDirt,
                        out grassWeight, out dirtWeight, out rockWeight
                    );

                    // Asigna los pesos al array
                    // Capa 0 = hierba, Capa 1 = tierra, Capa 2 = roca
                    alphaMaps[y, x, 0] = grassWeight;
                    alphaMaps[y, x, 1] = dirtWeight;
                    alphaMaps[y, x, 2] = rockWeight;

                    // Si hay más capas adicionales, las dejamos en 0
                    for (int l = 3; l < layerCount; l++)
                        alphaMaps[y, x, l] = 0f;

                    processed++;
                }
            }

            // Cierra la barra de progreso
            EditorUtility.ClearProgressBar();

            // Aplica el alphamap al terreno — este es el paso que realmente lo pinta
            data.SetAlphamaps(0, 0, alphaMaps);

            // Marca el asset como modificado para que Unity lo guarde
            EditorUtility.SetDirty(data);
        }

        /// <summary>
        /// Dado un ángulo de pendiente, calcula cuánto de cada textura corresponde.
        /// Usa Mathf.InverseLerp para hacer transiciones suaves en los bordes.
        /// Los tres pesos siempre suman 1.
        /// </summary>
        private static void CalculateWeights(
            float steepness,
            float grassMax, float dirtMax,
            float blendGrass, float blendDirt,
            out float grass, out float dirt, out float rock)
        {
            // Zona de pura hierba: debajo del rango de mezcla
            if (steepness < grassMax - blendGrass)
            {
                grass = 1f; dirt = 0f; rock = 0f;
                return;
            }

            // Zona de pura roca: por encima del rango de mezcla superior
            if (steepness > dirtMax + blendDirt)
            {
                grass = 0f; dirt = 0f; rock = 1f;
                return;
            }

            // Zona de mezcla entre hierba y tierra
            if (steepness <= grassMax + blendGrass)
            {
                // t = 0 significa pura hierba, t = 1 significa pura tierra
                float t = Mathf.InverseLerp(grassMax - blendGrass, grassMax + blendGrass, steepness);
                grass = 1f - t;
                dirt  = t;
                rock  = 0f;
                return;
            }

            // Zona de mezcla entre tierra y roca
            if (steepness <= dirtMax + blendDirt)
            {
                float t = Mathf.InverseLerp(dirtMax - blendDirt, dirtMax + blendDirt, steepness);
                grass = 0f;
                dirt  = 1f - t;
                rock  = t;
                return;
            }

            // Fallback: tierra pura (zona entre los dos rangos de mezcla)
            grass = 0f; dirt = 1f; rock = 0f;
        }
    }
}

#endif
