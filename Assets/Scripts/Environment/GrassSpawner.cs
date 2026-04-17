using UnityEngine;

// Dispersa hierba directamente sobre el Terrain activo de la escena
// No necesita raycasts — usa los datos del Terrain para posición y pendiente
// Coloca este script en el GrassManager
public class GrassSpawner : MonoBehaviour
{
    [Header("Prefab")]
    [SerializeField] private GameObject _prefabHierba;

    [Header("Cantidad y Densidad")]
    [SerializeField] private int _cantidadHierba = 1000;

    [Header("Variación de Tamaño")]
    [SerializeField] private float _escalaMinima = 0.6f;
    [SerializeField] private float _escalaMaxima = 1.4f;

    [Header("Filtros de Terreno")]
    [SerializeField] private float _pendienteMaxima = 28f; // No poner hierba en pendientes muy empinadas
    [SerializeField] private float _alturaMaxima = 500f;   // No poner hierba por encima de esta altura Y

    private void Start()
    {
        GenerarHierba();
    }

    private void GenerarHierba()
    {
        if (_prefabHierba == null)
        {
            Debug.LogWarning("GrassSpawner: Falta asignar el Prefab Hierba.");
            return;
        }

        // Buscamos el Terrain activo en la escena automáticamente
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null)
        {
            Debug.LogError("GrassSpawner: No se encontró un Terrain en la escena.");
            return;
        }

        TerrainData datos        = terrain.terrainData;
        Vector3 posicionTerrain  = terrain.transform.position;
        Vector3 tamanoTerrain    = datos.size;

        // Contenedor para mantener la jerarquía ordenada
        GameObject contenedor = new GameObject("Hierba_Generada");
        contenedor.transform.parent = transform;

        // Calculamos el espaciado para cubrir todo el terrain uniformemente
        float espaciado = Mathf.Sqrt((tamanoTerrain.x * tamanoTerrain.z) / _cantidadHierba);

        int generadas  = 0;
        int filtradas  = 0;

        for (float x = 0; x < tamanoTerrain.x; x += espaciado)
        {
            for (float z = 0; z < tamanoTerrain.z; z += espaciado)
            {
                // Posición aleatoria dentro de la celda para que no quede cuadriculado
                float rx = x + Random.Range(0f, espaciado * 0.9f);
                float rz = z + Random.Range(0f, espaciado * 0.9f);

                // Nos aseguramos de no salir del terrain
                rx = Mathf.Clamp(rx, 0f, tamanoTerrain.x);
                rz = Mathf.Clamp(rz, 0f, tamanoTerrain.z);

                // Coordenadas normalizadas (0 a 1) para muestrear el terrain
                float nx = rx / tamanoTerrain.x;
                float nz = rz / tamanoTerrain.z;

                // Obtenemos la normal del terreno en ese punto para calcular la pendiente
                Vector3 normal       = datos.GetInterpolatedNormal(nx, nz);
                float anguloPendiente = Vector3.Angle(normal, Vector3.up);

                // Filtramos pendientes muy empinadas (montañas, paredes)
                if (anguloPendiente > _pendienteMaxima)
                {
                    filtradas++;
                    continue;
                }

                // Obtenemos la altura exacta del terrain en ese punto
                float alturaY = terrain.SampleHeight(new Vector3(
                    posicionTerrain.x + rx, 0, posicionTerrain.z + rz
                )) + posicionTerrain.y;

                // Filtramos zonas demasiado altas
                if (alturaY > _alturaMaxima)
                {
                    filtradas++;
                    continue;
                }

                // Posición final de la mata de hierba
                Vector3 posicion    = new Vector3(posicionTerrain.x + rx, alturaY, posicionTerrain.z + rz);
                Quaternion rotacion = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                float escala        = Random.Range(_escalaMinima, _escalaMaxima);

                GameObject mata = Instantiate(_prefabHierba, posicion, rotacion, contenedor.transform);
                mata.transform.localScale = Vector3.one * escala;
                generadas++;
            }
        }

        Debug.Log($"GrassSpawner: {generadas} matas generadas, {filtradas} filtradas por pendiente/altura.");
    }

    // Muestra el Terrain en verde en el editor (solo en Scene view)
    private void OnDrawGizmosSelected()
    {
        Terrain t = Terrain.activeTerrain;
        if (t == null) return;

        Gizmos.color = new Color(0.2f, 0.8f, 0.2f, 0.3f);
        Vector3 centro = t.transform.position + t.terrainData.size * 0.5f;
        Gizmos.DrawWireCube(centro, t.terrainData.size);
    }
}
