using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

// Pinta hierba automáticamente en todo el Terrain evitando pendientes empinadas
// IMPORTANTE: Este script debe estar en el mismo GameObject que el Terrain
public class GrassPainter : MonoBehaviour
{
    [Header("Configuración de Hierba")]
    [SerializeField] private int _indiceCapa = 0;
    [SerializeField] private int _densidad = 10;

    [Header("Filtro de Pendiente")]
    [SerializeField] private float _pendienteMaxima = 25f;

    [ContextMenu("Pintar Hierba Ahora")]
    public void PintarHierba()
    {
        Terrain terrain = GetComponent<Terrain>();

        if (terrain == null)
        {
            Debug.LogError("GrassPainter: El script debe estar en el GameObject del Terrain.");
            return;
        }

        TerrainData datos = terrain.terrainData;
        int resolucion    = datos.detailResolution;

        // Información de diagnóstico
        Debug.Log($"Terrain encontrado. Resolución: {resolucion} | Capas de detalle: {datos.detailPrototypes.Length}");

        if (datos.detailPrototypes.Length == 0)
        {
            Debug.LogError("GrassPainter: No hay ninguna capa de detalle. Ve a Paint Details → Edit Details → Add Detail Mesh primero.");
            return;
        }

        if (_indiceCapa >= datos.detailPrototypes.Length)
        {
            Debug.LogError($"GrassPainter: La capa {_indiceCapa} no existe. Solo hay {datos.detailPrototypes.Length} capa(s).");
            return;
        }

        if (resolucion == 0)
        {
            Debug.LogError("GrassPainter: La resolución del Terrain es 0. Ve a Terrain Settings y configura Detail Resolution.");
            return;
        }

        // Creamos el mapa de densidad
        int[,] mapa = new int[resolucion, resolucion];
        int pintadas = 0;

        for (int z = 0; z < resolucion; z++)
        {
            for (int x = 0; x < resolucion; x++)
            {
                float nx = (float)x / (resolucion - 1);
                float nz = (float)z / (resolucion - 1);

                Vector3 normal        = datos.GetInterpolatedNormal(nx, nz);
                float anguloPendiente = Vector3.Angle(normal, Vector3.up);

                if (anguloPendiente <= _pendienteMaxima)
                {
                    mapa[z, x] = _densidad;
                    pintadas++;
                }
                else
                {
                    mapa[z, x] = 0;
                }
            }
        }

        // Aplicamos el mapa y refrescamos el Terrain
        datos.SetDetailLayer(0, 0, _indiceCapa, mapa);
        terrain.Flush();

        // Marcamos como modificado en el editor para que guarde los cambios
        #if UNITY_EDITOR
        EditorUtility.SetDirty(datos);
        EditorUtility.SetDirty(terrain);
        #endif

        Debug.Log($"GrassPainter: Listo. {pintadas} celdas pintadas de {resolucion * resolucion} totales.");
    }

    [ContextMenu("Borrar Toda la Hierba")]
    public void BorrarHierba()
    {
        Terrain terrain = GetComponent<Terrain>();
        if (terrain == null) return;

        TerrainData datos  = terrain.terrainData;
        int resolucion     = datos.detailResolution;
        int[,] mapaVacio   = new int[resolucion, resolucion];

        datos.SetDetailLayer(0, 0, _indiceCapa, mapaVacio);
        terrain.Flush();

        #if UNITY_EDITOR
        EditorUtility.SetDirty(datos);
        #endif

        Debug.Log("GrassPainter: Hierba borrada.");
    }
}
