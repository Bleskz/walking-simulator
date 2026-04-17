using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
#endif

/// <summary>
/// Pobla el terreno con vegetación de forma aleatoria y reproducible.
/// Usá el ContextMenu "Regenerate Vegetation" en el Inspector (sin entrar en Play Mode).
/// Los árboles quedan guardados en la escena como hijos del objeto "Vegetation".
/// </summary>
public class VegetationSpawner : MonoBehaviour
{
    [Header("Prefabs de Árboles")]
    [SerializeField] private List<GameObject> treePrefabs = new List<GameObject>();

    [Header("Configuración de Cantidad")]
    [SerializeField] private int treeCount = 80;
    [SerializeField] private int seed = 42;

    [Header("Zona de Exclusión (spawn del jugador)")]
    [SerializeField] private Transform playerSpawnPoint;
    [SerializeField] private float exclusionRadius = 15f;

    [Header("Límite de Altura")]
    [SerializeField] private float alturaMaxima = 40f;  // No se spawnean árboles por encima de este valor Y
    [SerializeField] private float alturaMinima = 0f;   // Opcional: excluir zonas muy bajas (agua, etc.)

    [Header("Escala Aleatoria")]
    [SerializeField] private float minScale = 0.7f;
    [SerializeField] private float maxScale = 1.4f;

    // Nombre del GameObject padre que agrupa todos los árboles
    private const string VEGETATION_PARENT_NAME = "Vegetation";

    // -------------------------------------------------------------------------
    // CONTEXT MENU — Se llama desde el botón derecho en el componente del Inspector
    // -------------------------------------------------------------------------

    /// <summary>
    /// Borra la vegetación existente y genera una nueva distribución.
    /// Funciona en Edit Mode (sin Play Mode). Usa la semilla para reproducibilidad.
    /// </summary>
    [ContextMenu("Regenerate Vegetation")]
    public void RegenerateVegetation()
    {
        // Validar que hay prefabs asignados
        if (treePrefabs == null || treePrefabs.Count == 0)
        {
            Debug.LogWarning("[VegetationSpawner] Asigná al menos un prefab de árbol en el Inspector.");
            return;
        }

        // Validar que existe un terreno en la escena
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null)
        {
            Debug.LogWarning("[VegetationSpawner] No se encontró ningún Terrain activo en la escena.");
            return;
        }

        // Limpiar vegetación anterior antes de generar
        LimpiarVegetacion();

        // Obtener o crear el objeto padre "Vegetation"
        GameObject vegetationParent = ObtenerOCrearPadre();

        // Inicializar semilla para resultados reproducibles
        Random.InitState(seed);

        // Obtener los límites del terreno
        TerrainData terrainData = terrain.terrainData;
        Vector3 terrainPos = terrain.transform.position;
        float anchoTerreno = terrainData.size.x;
        float largoTerreno = terrainData.size.z;

        // Centro de exclusión: punto de spawn del jugador o el origen si no está asignado
        Vector3 centroExclusion = playerSpawnPoint != null
            ? playerSpawnPoint.position
            : Vector3.zero;

        int arbolesCreados = 0;
        int intentosMaximos = treeCount * 15; // Límite para evitar bucle infinito
        int intentos = 0;

        // Generar árboles hasta completar la cantidad pedida
        while (arbolesCreados < treeCount && intentos < intentosMaximos)
        {
            intentos++;

            // Posición aleatoria dentro del terreno
            float posX = terrainPos.x + Random.Range(0f, anchoTerreno);
            float posZ = terrainPos.z + Random.Range(0f, largoTerreno);
            Vector3 posCandidata = new Vector3(posX, 0f, posZ);

            // Descartar si está dentro del radio de exclusión del jugador
            float distanciaAlSpawn = Vector2.Distance(
                new Vector2(posCandidata.x, posCandidata.z),
                new Vector2(centroExclusion.x, centroExclusion.z)
            );

            if (distanciaAlSpawn < exclusionRadius)
                continue;

            // Ajustar la altura Y al terreno en esa posición
            float altura = terrain.SampleHeight(posCandidata);
            posCandidata.y = altura;

            // Descartar si la altura supera el límite (zonas de montaña)
            if (altura > alturaMaxima || altura < alturaMinima)
                continue;

            // Elegir un prefab al azar de la lista
            GameObject prefabElegido = treePrefabs[Random.Range(0, treePrefabs.Count)];
            if (prefabElegido == null)
                continue;

            // Escala uniforme aleatoria entre min y max
            float escala = Random.Range(minScale, maxScale);

            // Rotación aleatoria solo en el eje Y (los árboles siempre apuntan hacia arriba)
            Quaternion rotacion = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            // Instanciar el árbol
            GameObject arbol = InstanciarArbol(prefabElegido, posCandidata, rotacion, vegetationParent.transform);
            arbol.transform.localScale = Vector3.one * escala;
            arbol.name = $"Tree_{arbolesCreados:D3}";

            arbolesCreados++;
        }

        Debug.Log($"[VegetationSpawner] Vegetación generada: {arbolesCreados} árboles " +
                  $"(semilla: {seed}, intentos: {intentos}).");

        // Marcar la escena como modificada para que Unity guarde los árboles
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
#endif
    }

    /// <summary>
    /// Elimina todos los árboles generados (borra el objeto "Vegetation" completo).
    /// </summary>
    [ContextMenu("Clear Vegetation")]
    public void LimpiarVegetacion()
    {
        GameObject padreExistente = GameObject.Find(VEGETATION_PARENT_NAME);
        if (padreExistente == null)
            return;

#if UNITY_EDITOR
        // En Edit Mode hay que usar DestroyImmediate en lugar de Destroy
        if (!Application.isPlaying)
        {
            DestroyImmediate(padreExistente);
            return;
        }
#endif
        Destroy(padreExistente);
    }

    // -------------------------------------------------------------------------
    // MÉTODOS PRIVADOS
    // -------------------------------------------------------------------------

    /// <summary>
    /// Busca el objeto "Vegetation" en la jerarquía. Si no existe, lo crea.
    /// </summary>
    private GameObject ObtenerOCrearPadre()
    {
        GameObject padre = GameObject.Find(VEGETATION_PARENT_NAME);

        if (padre == null)
        {
            padre = new GameObject(VEGETATION_PARENT_NAME);
            Debug.Log("[VegetationSpawner] Se creó el objeto 'Vegetation' en la jerarquía.");
        }

        return padre;
    }

    /// <summary>
    /// Instancia un árbol. En Edit Mode usa PrefabUtility para mantener
    /// el vínculo con el prefab original; en Play Mode usa Instantiate normal.
    /// </summary>
    private GameObject InstanciarArbol(GameObject prefab, Vector3 posicion,
                                       Quaternion rotacion, Transform padre)
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            // PrefabUtility conserva la conexión con el prefab en la escena
            GameObject arbol = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
            arbol.transform.SetPositionAndRotation(posicion, rotacion);
            return arbol;
        }
#endif
        return Instantiate(prefab, posicion, rotacion, padre);
    }

    // -------------------------------------------------------------------------
    // GIZMOS — Muestra el radio de exclusión en la vista de la escena
    // -------------------------------------------------------------------------

    private void OnDrawGizmosSelected()
    {
        // Dibujar el radio de exclusión alrededor del spawn del jugador
        Vector3 centro = playerSpawnPoint != null ? playerSpawnPoint.position : Vector3.zero;
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.4f);
        Gizmos.DrawSphere(centro, exclusionRadius);
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 1f);
        Gizmos.DrawWireSphere(centro, exclusionRadius);
    }
}
